using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class Game : MonoBehaviour
{
    private class CarEntry
    {
        public GameObject obj;
        public float speed;
        public bool isBus;
    }

    private class RoadLane
    {
        public GameObject rowObject;
        public float z;
        public int direction; // 1 = gauche -> droite, -1 = droite -> gauche
        public float baseLaneSpeed;
        public float spawnTimer;
        public float nextSpawnDelay;
        public List<CarEntry> laneCars = new List<CarEntry>();
    }

    // ===== COMPUTER =====
    [SerializeField] private GameObject carPrefab;
    [SerializeField] private GameObject busPrefab;
    [SerializeField] private bool invertVehiclesYaw = true;
    [SerializeField][Range(0f, 1f)] private float busChance = 0.25f;
    [SerializeField] private float minBusGapX = 9.5f;
    [SerializeField]
    private Color[] carColors = new Color[]
    {
        new Color(0.85f, 0.2f, 0.2f),   // Rouge
        new Color(0.2f, 0.45f, 0.85f),  // Bleu
        new Color(0.95f, 0.75f, 0.15f), // Jaune
        new Color(0.92f, 0.92f, 0.94f), // Blanc
        new Color(0.25f, 0.7f, 0.35f),  // Vert
        new Color(0.95f, 0.5f, 0.15f)   // Orange
    };
    [SerializeField] private float speed = 2f;
    [SerializeField] private float stepCooldown = 0.08f;
    [SerializeField] private float hopHeight = 0.55f;
    [SerializeField] private float hopDuration = 0.12f;
    [SerializeField] private float turnSpeed = 18f;
    [SerializeField] private float spawnEvery = 2.2f;
    [SerializeField] private float carSpeed = 6.5f;
    [SerializeField] private float minCarSpeedMult = 0.75f;
    [SerializeField] private float maxCarSpeedMult = 1.35f;
    [SerializeField] private float minCarGapX = 6.5f;
    [SerializeField] private int maxCarsPerLane = 3;
    [SerializeField] private float difficultyDistance = 120f;
    [SerializeField] private int score;
    [SerializeField] private int highscore;
    [SerializeField] private GameObject grass;
    [SerializeField] private GameObject road;
    [SerializeField] private int rowsAhead = 15;
    [SerializeField] private float despawnBehindDistance = 12f;
    [SerializeField] private int rowsBehindStart = 3;
    [SerializeField] private int maxBackwardSteps = 2;
    [SerializeField] private float followSmooth = 8f;

    [Header("Camera Auto-Scroll")]
    [SerializeField] private bool autoAdvanceCamera = true;
    [SerializeField] private float cameraAdvanceSpeed = 1.15f;
    [SerializeField] private float maxCameraSpeedBoost = 1.45f;
    [SerializeField] private bool gameOverWhenLeftBehind = true;
    [SerializeField] private float behindGameOverMargin = 3.5f;

    private float minAllowedZ;
    private float nextStepTime;
    private float cameraAnchorZ;

    // ===== AUDIO =====
    [Header("Audio")]
    [SerializeField] private AudioClip ambientClip;
    [SerializeField][Range(0f, 1f)] private float ambientVolume = 0.35f;
    [SerializeField] private AudioClip musicClip;
    [SerializeField][Range(0f, 1f)] private float musicVolume = 0.18f;
    [SerializeField] private AudioClip stepCoinClip;
    [SerializeField][Range(0f, 1f)] private float stepCoinVolume = 0.45f;
    [SerializeField][Range(0f, 0.25f)] private float stepCoinPitchJitter = 0.06f;
    [SerializeField] private AudioClip vehicleImpactClip;
    [SerializeField][Range(0f, 1f)] private float vehicleImpactVolume = 0.85f;
    [SerializeField] private AudioClip gameOverMusicClip;
    [SerializeField][Range(0f, 1f)] private float gameOverMusicVolume = 0.55f;
    [SerializeField] private bool duckLoopsOnPauseOrGameOver = true;

    private AudioSource ambientSource;
    private AudioSource musicSource;
    private AudioSource sfxSource;
    private AudioSource gameOverMusicSource;

    private Vector3 gridPos;
    private float hopTimer;
    private bool isHopping;
    private Quaternion targetRot;

    private float nextRowZ = 0f;
    private List<GameObject> grassRows = new List<GameObject>();
    private List<RoadLane> roadLanes = new List<RoadLane>();
    private MaterialPropertyBlock carPropBlock;

    [SerializeField] private TMP_Text scoreUI;
    [SerializeField] private TMP_Text highscoreUI;
    [SerializeField] private GameObject gameoverUI;
    [SerializeField] private GameObject hiddenRestartButton;
    [SerializeField] private GameObject pressUI;
    [SerializeField] private GameObject pauseUI;
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private GameObject backgroundUI;

    private float lastPosition;
    private float gameoverTimer;
    private float deadInputCooldown;
    private float pressUILoop = 0.5f;
    private bool isDead;
    private bool isPaused;
    private Vector3 start;
    private Quaternion startRot;
    private Vector3 camOffset;

    // ===== MOBILE =====
    private Vector2 touchStartPos;
    private float minSwipeDistance = 50f;

    void Start()
    {
        carPropBlock = new MaterialPropertyBlock();
        SetupAudioSources();

        start = transform.position;
        startRot = transform.rotation;
        targetRot = startRot;
        gridPos = start;
        cameraAnchorZ = start.z;
        isHopping = false;
        hopTimer = 0f;
        minAllowedZ = start.z;
        nextStepTime = 0f;

        BuildInitialTerrain();

        isPaused = false;
        isDead = false;
        Time.timeScale = 1f;
        if (pauseUI != null) pauseUI.SetActive(false);
        if (pauseButton != null) pauseButton.SetActive(true);

        score = 0;
        lastPosition = start.z;
        highscore = PlayerPrefs.GetInt("Highscore", 0);
        UpScoreUI(score);
        UpHighscoreUI(highscore);

        if (gameoverUI != null) gameoverUI.SetActive(false);
        if (hiddenRestartButton != null) hiddenRestartButton.SetActive(false);
        if (pressUI != null) pressUI.SetActive(false);
        if (backgroundUI != null) backgroundUI.SetActive(false);

        if (Camera.main != null)
        {
            camOffset = Camera.main.transform.position - start;
        }

        StartLoopingAudio();
    }

    private void SetupAudioSources()
    {
        ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.playOnAwake = false;
        ambientSource.loop = true;
        ambientSource.spatialBlend = 0f;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;

        gameOverMusicSource = gameObject.AddComponent<AudioSource>();
        gameOverMusicSource.playOnAwake = false;
        gameOverMusicSource.loop = false;
        gameOverMusicSource.spatialBlend = 0f;
    }

    private void StartLoopingAudio()
    {
        if (ambientSource != null)
        {
            ambientSource.clip = ambientClip;
            ambientSource.volume = ambientVolume;
            if (ambientClip != null && !ambientSource.isPlaying)
            {
                ambientSource.Play();
            }
        }

        if (musicSource != null)
        {
            musicSource.clip = musicClip;
            musicSource.volume = musicVolume;
            if (musicClip != null && !musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }
    }

    private void PlayStepCoinSound()
    {
        if (sfxSource == null || stepCoinClip == null) return;

        float originalPitch = sfxSource.pitch;
        sfxSource.pitch = 1f + Random.Range(-stepCoinPitchJitter, stepCoinPitchJitter);
        sfxSource.PlayOneShot(stepCoinClip, stepCoinVolume);
        sfxSource.pitch = originalPitch;
    }

    private void PlayGameOverOneShotMusic()
    {
        if (gameOverMusicSource == null || gameOverMusicClip == null) return;
        gameOverMusicSource.Stop();
        gameOverMusicSource.PlayOneShot(gameOverMusicClip, gameOverMusicVolume);
    }

    private void StopGameOverOneShotMusic()
    {
        if (gameOverMusicSource != null && gameOverMusicSource.isPlaying)
        {
            gameOverMusicSource.Stop();
        }
    }

    private void UpdateAudioState(bool activeGameplay)
    {
        if (!duckLoopsOnPauseOrGameOver)
        {
            if (ambientSource != null) ambientSource.volume = ambientVolume;
            if (musicSource != null) musicSource.volume = musicVolume;
            return;
        }

        float mult = activeGameplay ? 1f : 0.2f;
        if (ambientSource != null) ambientSource.volume = ambientVolume * mult;
        if (musicSource != null) musicSource.volume = musicVolume * mult;
    }

    void Update()
    {
        if (isDead)
        {
            gameoverTimer += Time.unscaledDeltaTime;
            deadInputCooldown = Mathf.Max(0f, deadInputCooldown - Time.unscaledDeltaTime);

            if (gameoverTimer > pressUILoop)
            {
                if (pressUI != null)
                {
                    gameoverTimer -= pressUILoop;
                    pressUI.SetActive(!pressUI.activeSelf);
                }
            }

            if (deadInputCooldown <= 0f && (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)))
            {
                ExitGameover();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Pause();
        }

        if (isPaused) return;

        HandleInput();
        ClampPlayerX();
        UpdateHopAndRotation();

        if (gridPos.z > lastPosition)
        {
            UpScore();
        }

        UpdateCameraAdvance();
        UpdateTerrain();
        UpdateTraffic();

        if (gridPos.z > start.z)
        {
            minAllowedZ = Mathf.Max(start.z, gridPos.z - (maxBackwardSteps * speed));
        }
    }

    private void UpdateCameraAdvance()
    {
        if (!autoAdvanceCamera)
        {
            cameraAnchorZ = Mathf.Max(cameraAnchorZ, gridPos.z);
            return;
        }

        float diff = GetDifficulty();
        float speedMult = Mathf.Lerp(1f, maxCameraSpeedBoost, diff);
        cameraAnchorZ += cameraAdvanceSpeed * speedMult * Time.deltaTime;

        // Si le joueur avance plus vite que l'avancée automatique, la caméra suit son avancée
        if (gridPos.z > cameraAnchorZ)
        {
            cameraAnchorZ = gridPos.z;
        }

        if (gameOverWhenLeftBehind && gridPos.z < cameraAnchorZ - behindGameOverMargin)
        {
            GameOver(false);
        }
    }

    void LateUpdate()
    {
        if (Camera.main == null || isDead) return;

        Transform cam = Camera.main.transform;
        float referenceZ = autoAdvanceCamera ? cameraAnchorZ : Mathf.Max(cameraAnchorZ, gridPos.z);
        float targetZ = referenceZ + camOffset.z;
        Vector3 desiredPos = new Vector3(cam.position.x, cam.position.y, targetZ);
        cam.position = Vector3.Lerp(cam.position, desiredPos, followSmooth * Time.deltaTime);
    }

    private void StepTo(Vector3 targetGridPos, Vector3 moveDir)
    {
        gridPos = targetGridPos;
        isHopping = true;
        hopTimer = 0f;

        if (moveDir.sqrMagnitude > 0.001f)
        {
            targetRot = Quaternion.LookRotation(moveDir.normalized, Vector3.up);
        }

        PlayStepCoinSound();
    }

    private void UpdateHopAndRotation()
    {
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);

        if (!isHopping)
        {
            transform.position = gridPos;
            return;
        }

        hopTimer += Time.deltaTime;
        float duration = Mathf.Max(0.01f, hopDuration);
        float t = Mathf.Clamp01(hopTimer / duration);

        float yArc = 4f * hopHeight * t * (1f - t);
        transform.position = new Vector3(gridPos.x, gridPos.y + yArc, gridPos.z);

        if (t >= 1f)
        {
            isHopping = false;
            transform.position = gridPos;
        }
    }

    private float GetDifficulty()
    {
        if (difficultyDistance <= 0.01f) return 1f;
        float progress = Mathf.Max(0f, gridPos.z - start.z);
        return Mathf.Clamp01(progress / difficultyDistance);
    }

    private void BuildInitialTerrain()
    {
        for (int i = 0; i < grassRows.Count; i++)
        {
            if (grassRows[i] != null) Destroy(grassRows[i]);
        }
        grassRows.Clear();

        for (int i = 0; i < roadLanes.Count; i++)
        {
            CleanupRoadLane(roadLanes[i]);
        }
        roadLanes.Clear();

        for (int i = rowsBehindStart; i > 0; i--)
        {
            float zPos = start.z - (i * speed);
            if (grass != null)
            {
                GameObject grassRow = Instantiate(grass, new Vector3(0f, 0f, zPos), Quaternion.identity);
                grassRows.Add(grassRow);
            }
        }

        nextRowZ = start.z;
        for (int i = 0; i < 3; i++)
        {
            SpawnRow(true);
        }

        UpdateTerrain();
        PopulateInitialTraffic();
    }

    private void PopulateInitialTraffic()
    {
        if (carPrefab == null && busPrefab == null) return;

        float diff = GetDifficulty();
        float laneMinMult = Mathf.Lerp(0.6f, 1.0f, diff);
        float laneMaxMult = Mathf.Lerp(0.85f, 1.45f, diff);

        for (int l = 0; l < roadLanes.Count; l++)
        {
            RoadLane lane = roadLanes[l];
            int initialCount = Random.Range(1, Mathf.Max(2, maxCarsPerLane));

            for (int c = 0; c < initialCount; c++)
            {
                bool spawnBus = ShouldSpawnBus();
                float requiredGap = spawnBus ? minBusGapX : minCarGapX;
                float candidateX = Random.Range(-11f, 11f);

                if (Mathf.Abs(candidateX - start.x) < (spawnBus ? 4.8f : 3.2f))
                {
                    candidateX += candidateX >= start.x ? 5.0f : -5.0f;
                }

                bool tooClose = false;
                for (int k = 0; k < lane.laneCars.Count; k++)
                {
                    CarEntry existing = lane.laneCars[k];
                    if (existing.obj != null)
                    {
                        float pairGap = Mathf.Max(requiredGap, existing.isBus ? minBusGapX : minCarGapX);
                        if (Mathf.Abs(existing.obj.transform.position.x - candidateX) < pairGap)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                }

                if (tooClose) continue;

                float individualSpeed = lane.baseLaneSpeed * Random.Range(laneMinMult, laneMaxMult);
                if (spawnBus) individualSpeed *= 0.85f;
                SpawnVehicleEntry(lane, candidateX, individualSpeed, spawnBus);
            }
        }
    }

    private bool ShouldSpawnBus()
    {
        if (busPrefab == null) return false;
        if (carPrefab == null) return true;
        return Random.value < busChance;
    }

    private bool CanStepNow()
    {
        if (Time.time < nextStepTime) return false;
        nextStepTime = Time.time + stepCooldown;
        return true;
    }

    private void HandleInput()
    {
        // ===== CLAVIER =====
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Z))
        {
            if (CanStepNow())
            {
                StepTo(gridPos + new Vector3(0f, 0f, speed), Vector3.forward);
            }
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
        {
            if (CanStepNow())
            {
                float targetBackZ = gridPos.z - speed;
                if (targetBackZ >= minAllowedZ)
                {
                    StepTo(new Vector3(gridPos.x, gridPos.y, targetBackZ), Vector3.back);
                }
            }
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Q))
        {
            if (CanStepNow())
            {
                StepTo(gridPos - new Vector3(speed, 0f, 0f), Vector3.left);
            }
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
        {
            if (CanStepNow())
            {
                StepTo(gridPos + new Vector3(speed, 0f, 0f), Vector3.right);
            }
        }

        // ===== MOBILE (SWIPE) =====
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                touchStartPos = touch.position;
            }
            else if (touch.phase == TouchPhase.Ended)
            {
                Vector2 delta = touch.position - touchStartPos;
                if (delta.magnitude >= minSwipeDistance && CanStepNow())
                {
                    if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    {
                        if (delta.x > 0) StepTo(gridPos + new Vector3(speed, 0f, 0f), Vector3.right);
                        else StepTo(gridPos - new Vector3(speed, 0f, 0f), Vector3.left);
                    }
                    else
                    {
                        if (delta.y > 0) StepTo(gridPos + new Vector3(0f, 0f, speed), Vector3.forward);
                        else
                        {
                            float targetBackZ = gridPos.z - speed;
                            if (targetBackZ >= minAllowedZ)
                            {
                                StepTo(new Vector3(gridPos.x, gridPos.y, targetBackZ), Vector3.back);
                            }
                        }
                    }
                }
            }
        }
    }

    private void ClampPlayerX()
    {
        float minX = -4f;
        float maxX = 4f;
        Camera cam = Camera.main;

        if (cam != null)
        {
            float dist = Mathf.Abs(gridPos.z - cam.transform.position.z);
            float leftVisibleX = cam.ViewportToWorldPoint(new Vector3(0.08f, 0.5f, dist)).x;
            float rightVisibleX = cam.ViewportToWorldPoint(new Vector3(0.92f, 0.5f, dist)).x;

            minX = Mathf.Max(minX, leftVisibleX);
            maxX = Mathf.Min(maxX, rightVisibleX);
        }

        gridPos.x = Mathf.Clamp(gridPos.x, minX, maxX);
        if (!isHopping)
        {
            transform.position = gridPos;
        }
    }

    private void SpawnRow(bool forceGrass)
    {
        float diff = GetDifficulty();
        float grassChance = Mathf.Lerp(0.55f, 0.22f, diff);
        bool isGrass = forceGrass || Random.value < grassChance;
        GameObject prefab = isGrass ? grass : road;

        if (prefab != null)
        {
            GameObject row = Instantiate(prefab, new Vector3(0f, 0f, nextRowZ), Quaternion.identity);

            if (isGrass)
            {
                grassRows.Add(row);
            }
            else
            {
                float delayMult = Mathf.Lerp(1.35f, 0.7f, diff);

                RoadLane lane = new RoadLane
                {
                    rowObject = row,
                    z = nextRowZ,
                    direction = Random.value < 0.5f ? 1 : -1,
                    baseLaneSpeed = carSpeed,
                    spawnTimer = Random.Range(0f, spawnEvery * 0.5f),
                    nextSpawnDelay = spawnEvery * delayMult * Random.Range(0.85f, 1.25f)
                };
                roadLanes.Add(lane);
            }
        }

        nextRowZ += speed;
    }

    private void UpdateTerrain()
    {
        float frontierZ = Mathf.Max(gridPos.z, cameraAnchorZ);
        while (nextRowZ < frontierZ + (rowsAhead * speed))
        {
            SpawnRow(false);
        }

        float cleanupZ = Mathf.Min(gridPos.z, cameraAnchorZ) - despawnBehindDistance;

        while (grassRows.Count > 0 && grassRows[0].transform.position.z < cleanupZ)
        {
            Destroy(grassRows[0]);
            grassRows.RemoveAt(0);
        }

        while (roadLanes.Count > 0 && roadLanes[0].z < cleanupZ)
        {
            CleanupRoadLane(roadLanes[0]);
            roadLanes.RemoveAt(0);
        }
    }

    private void CleanupRoadLane(RoadLane lane)
    {
        for (int i = lane.laneCars.Count - 1; i >= 0; i--)
        {
            if (lane.laneCars[i].obj != null)
            {
                Destroy(lane.laneCars[i].obj);
            }
        }
        lane.laneCars.Clear();

        if (lane.rowObject != null)
        {
            Destroy(lane.rowObject);
        }
    }

    private void UpdateTraffic()
    {
        if (carPrefab == null && busPrefab == null) return;

        float diff = GetDifficulty();
        int activeMaxCars = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(2f, maxCarsPerLane, diff)));
        float delayMult = Mathf.Lerp(1.35f, 0.7f, diff);

        for (int l = 0; l < roadLanes.Count; l++)
        {
            RoadLane lane = roadLanes[l];

            lane.spawnTimer += Time.deltaTime;
            if (lane.spawnTimer >= lane.nextSpawnDelay)
            {
                lane.spawnTimer = 0f;
                lane.nextSpawnDelay = spawnEvery * delayMult * Random.Range(0.85f, 1.25f);

                if (lane.laneCars.Count < activeMaxCars)
                {
                    TrySpawnCarOnLane(lane, diff);
                }
            }

            for (int i = lane.laneCars.Count - 1; i >= 0; i--)
            {
                CarEntry entry = lane.laneCars[i];
                if (entry.obj == null)
                {
                    lane.laneCars.RemoveAt(i);
                    continue;
                }

                Transform car = entry.obj.transform;
                float effectiveSpeed = entry.speed;

                for (int j = 0; j < lane.laneCars.Count; j++)
                {
                    if (i == j || lane.laneCars[j].obj == null) continue;

                    float otherX = lane.laneCars[j].obj.transform.position.x;
                    float deltaAhead = (otherX - car.position.x) * lane.direction;
                    float gapLimit = (entry.isBus || lane.laneCars[j].isBus) ? minBusGapX * 0.7f : minCarGapX * 0.65f;

                    if (deltaAhead > 0f && deltaAhead < gapLimit)
                    {
                        effectiveSpeed = Mathf.Min(effectiveSpeed, lane.laneCars[j].speed);
                    }
                }

                car.position += Vector3.right * lane.direction * effectiveSpeed * Time.deltaTime;

                float hitX = entry.isBus ? 2.4f : 1.35f;
                if (Mathf.Abs(car.position.x - gridPos.x) < hitX &&
                    Mathf.Abs(car.position.z - gridPos.z) < 1.35f)
                {
                    GameOver(true);
                    return;
                }

                bool outOfBounds = (lane.direction == 1 && car.position.x > 16f) ||
                                   (lane.direction == -1 && car.position.x < -16f);

                if (outOfBounds)
                {
                    Destroy(entry.obj);
                    lane.laneCars.RemoveAt(i);
                }
            }
        }
    }

    private void TrySpawnCarOnLane(RoadLane lane, float diff)
    {
        bool spawnBus = ShouldSpawnBus();
        float spawnX = lane.direction == 1 ? -15f : 15f;
        float gapNeeded = spawnBus ? minBusGapX : minCarGapX;

        for (int i = 0; i < lane.laneCars.Count; i++)
        {
            CarEntry existing = lane.laneCars[i];
            if (existing.obj == null) continue;

            float pairGap = Mathf.Max(gapNeeded, existing.isBus ? minBusGapX : minCarGapX);
            if (Mathf.Abs(existing.obj.transform.position.x - spawnX) < pairGap)
            {
                return;
            }
        }

        float diffSpeedBoost = Mathf.Lerp(0.85f, 1.35f, diff);
        float individualSpeed = lane.baseLaneSpeed *
            Random.Range(minCarSpeedMult, maxCarSpeedMult) * diffSpeedBoost;
        if (spawnBus) individualSpeed *= 0.85f;

        SpawnVehicleEntry(lane, spawnX, individualSpeed, spawnBus);
    }

    private void SpawnVehicleEntry(RoadLane lane, float spawnX, float carSpeedValue, bool isBus)
    {
        GameObject prefabToUse = (isBus && busPrefab != null) ? busPrefab : carPrefab;
        if (prefabToUse == null) return;

        float yPos = isBus ? 1.14f : 0.9f;
        Vector3 spawnPos = new Vector3(spawnX, yPos, lane.z);

        float yawRight = invertVehiclesYaw ? 180f : 0f;
        float yawLeft = invertVehiclesYaw ? 0f : 180f;
        Quaternion rot = lane.direction == 1
            ? Quaternion.Euler(0f, yawRight, 0f)
            : Quaternion.Euler(0f, yawLeft, 0f);

        GameObject vehicle = Instantiate(prefabToUse, spawnPos, rot);
        ApplyRandomCarColor(vehicle);
        lane.laneCars.Add(new CarEntry { obj = vehicle, speed = carSpeedValue, isBus = isBus });
    }

    private void ApplyRandomCarColor(GameObject carObj)
    {
        if (carObj == null || carColors == null || carColors.Length == 0) return;

        Color chosenColor = carColors[Random.Range(0, carColors.Length)];
        Renderer[] renderers = carObj.GetComponentsInChildren<Renderer>();

        if (carPropBlock == null) carPropBlock = new MaterialPropertyBlock();

        foreach (Renderer rend in renderers)
        {
            if (rend == null) continue;

            bool isRootCar = rend.gameObject == carObj;
            bool isBody = rend.gameObject.name.ToLower().StartsWith("body");

            if (!isRootCar && !isBody) continue;

            rend.GetPropertyBlock(carPropBlock);
            if (rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_BaseColor"))
            {
                carPropBlock.SetColor("_BaseColor", chosenColor);
            }
            else
            {
                carPropBlock.SetColor("_Color", chosenColor);
            }
            rend.SetPropertyBlock(carPropBlock);
        }
    }

    private void UpScore()
    {
        lastPosition = gridPos.z;
        score += Mathf.RoundToInt(speed);
        UpScoreUI(score);

        if (score > highscore)
        {
            highscore = score;
            PlayerPrefs.SetInt("Highscore", highscore);
            PlayerPrefs.Save();
            UpHighscoreUI(highscore);
        }
    }

    private void ResetScore()
    {
        score = 0;
        lastPosition = start.z;
        UpScoreUI(score);
    }

    private void UpScoreUI(int score)
    {
        if (scoreUI != null)
        {
            scoreUI.text = score.ToString();
        }
    }

    private void UpHighscoreUI(int highscore)
    {
        if (highscoreUI != null)
        {
            highscoreUI.text = highscore.ToString();
        }
    }

    private void GameOver(bool playImpactSound)
    {
        if (pauseButton != null) pauseButton.SetActive(false);
        gridPos = start;
        cameraAnchorZ = start.z;
        isHopping = false;
        hopTimer = 0f;
        targetRot = startRot;
        transform.SetPositionAndRotation(start, startRot);

        if (isPaused) return;
        isDead = true;
        gameoverTimer = 0f;
        deadInputCooldown = 0.15f;

        if (playImpactSound && sfxSource != null && vehicleImpactClip != null)
        {
            sfxSource.PlayOneShot(vehicleImpactClip, vehicleImpactVolume);
        }

        PlayGameOverOneShotMusic();
        UpdateAudioState(false);

        Time.timeScale = 0f;
        if (gameoverUI != null) gameoverUI.SetActive(true);
        if (backgroundUI != null) backgroundUI.SetActive(true);
        if (hiddenRestartButton != null) hiddenRestartButton.SetActive(true);
    }

    public void ExitGameover()
    {
        StopGameOverOneShotMusic();
        ResetScore();
        minAllowedZ = start.z;
        nextStepTime = 0f;
        gridPos = start;
        cameraAnchorZ = start.z;
        isHopping = false;
        hopTimer = 0f;
        targetRot = startRot;
        transform.SetPositionAndRotation(start, startRot);
        BuildInitialTerrain();

        if (Camera.main != null)
        {
            Camera.main.transform.position = new Vector3(
                Camera.main.transform.position.x,
                Camera.main.transform.position.y,
                start.z + camOffset.z
            );
        }

        isPaused = false;
        Time.timeScale = 1f;
        UpdateAudioState(true);

        if (gameoverUI != null) gameoverUI.SetActive(false);
        if (hiddenRestartButton != null) hiddenRestartButton.SetActive(false);
        if (pressUI != null) pressUI.SetActive(false);
        if (backgroundUI != null) backgroundUI.SetActive(false);
        isDead = false;
        if (pauseButton != null) pauseButton.SetActive(true);
    }

    public void Pause()
    {
        if (isDead) return;
        isPaused = !isPaused;

        if (isPaused)
        {
            if (pauseUI != null) pauseUI.SetActive(true);
            if (pauseButton != null) pauseButton.SetActive(false);
            Time.timeScale = 0f;
            UpdateAudioState(false);
        }
        else
        {
            if (pauseUI != null) pauseUI.SetActive(false);
            if (pauseButton != null) pauseButton.SetActive(true);
            Time.timeScale = 1f;
            UpdateAudioState(true);
        }
    }

    public void ResumeGame()
    {
        if (isPaused)
        {
            if (pauseUI != null) pauseUI.SetActive(false);
            if (pauseButton != null) pauseButton.SetActive(true);
            Time.timeScale = 1f;
            isPaused = false;
            UpdateAudioState(true);
        }
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}