using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class Game : MonoBehaviour
{
    private class RoadLane
    {
        public GameObject rowObject;
        public float z;
        public int direction; // 1 = gauche -> droite, -1 = droite -> gauche
        public float laneSpeed;
        public float spawnTimer;
        public float nextSpawnDelay;
        public List<GameObject> laneCars = new List<GameObject>();
    }

    // ===== COMPUTER =====
    [SerializeField] private GameObject carPrefab;
    [SerializeField] private float speed = 2f;
    [SerializeField] private float spawnEvery = 2.2f;
    [SerializeField] private float carSpeed = 6.5f;
    [SerializeField] private float minCarGapX = 6.5f;
    [SerializeField] private int maxCarsPerLane = 3;
    [SerializeField] private int score;
    [SerializeField] private int highscore;
    [SerializeField] private GameObject grass;
    [SerializeField] private GameObject road;
    [SerializeField] private int rowsAhead = 15;
    [SerializeField] private float despawnBehindDistance = 12f;
    [SerializeField] private int rowsBehindStart = 3;
    [SerializeField] private int maxBackwardSteps = 2;
    [SerializeField] private float followSmooth = 8f;
    private float minAllowedZ;

    private float nextRowZ = 0f;
    private List<GameObject> grassRows = new List<GameObject>();
    private List<RoadLane> roadLanes = new List<RoadLane>();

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
    private float pressUILoop = 0.5f;
    private bool isDead;
    private bool isPaused;
    private Vector3 start;
    private Vector3 camOffset;

    // ===== MOBILE =====
    private Vector2 touchStartPos;
    private float minSwipeDistance = 50f;

    void Start()
    {
        start = transform.position;
        minAllowedZ = start.z;

        // Génère d'abord les bandes d'herbe derrière le point de départ
        for (int i = rowsBehindStart; i > 0; i--)
        {
            float zPos = start.z - (i * speed);
            GameObject grassRow = Instantiate(grass, new Vector3(0f, 0f, zPos), Quaternion.identity);
            grassRows.Add(grassRow);
        }

        // 3 premières lignes en herbe pour un départ safe
        for (int i = 0; i < 3; i++)
        {
            SpawnRow(true);
        }

        UpdateTerrain();

        isPaused = false;
        isDead = false;
        if (pauseUI != null) pauseUI.SetActive(false);

        score = 0;
        lastPosition = start.z;
        highscore = PlayerPrefs.GetInt("Highscore", 0);
        UpScoreUI(score);
        UpHighscoreUI(highscore);

        if (gameoverUI != null) gameoverUI.SetActive(false);
        if (pressUI != null) pressUI.SetActive(false);

        if (Camera.main != null)
        {
            camOffset = Camera.main.transform.position - transform.position;
        }
    }

    void Update()
    {
        if (isDead)
        {
            gameoverTimer += Time.unscaledDeltaTime;
            if (gameoverTimer > pressUILoop)
            {
                if (pressUI != null)
                {
                    gameoverTimer -= pressUILoop;
                    pressUI.SetActive(!pressUI.activeSelf);
                }
            }

            if (Input.GetKeyDown(KeyCode.Space))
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

        if (transform.position.z > lastPosition)
        {
            UpScore();
        }

        UpdateTerrain();
        UpdateTraffic();

        if (transform.position.z > start.z)
        {
            minAllowedZ = Mathf.Max(start.z, transform.position.z - (maxBackwardSteps * speed));
        }
    }

    void LateUpdate()
    {
        if (Camera.main == null || isDead) return;

        Transform cam = Camera.main.transform;
        float targetZ = transform.position.z + camOffset.z;
        Vector3 desiredPos = new Vector3(cam.position.x, cam.position.y, targetZ);
        cam.position = Vector3.Lerp(cam.position, desiredPos, followSmooth * Time.deltaTime);
    }

    private void HandleInput()
    {
        // ===== CLAVIER =====
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Z))
        {
            transform.position += new Vector3(0f, 0f, speed);
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
        {
            float targetBackZ = transform.position.z - speed;
            if (targetBackZ >= minAllowedZ)
            {
                transform.position = new Vector3(transform.position.x, transform.position.y, targetBackZ);
            }
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Q))
        {
            transform.position -= new Vector3(speed, 0f, 0f);
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
        {
            transform.position += new Vector3(speed, 0f, 0f);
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
                if (delta.magnitude >= minSwipeDistance)
                {
                    if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    {
                        if (delta.x > 0) transform.position += new Vector3(speed, 0f, 0f);
                        else transform.position -= new Vector3(speed, 0f, 0f);
                    }
                    else
                    {
                        if (delta.y > 0) transform.position += new Vector3(0f, 0f, speed);
                        else
                        {
                            float targetBackZ = transform.position.z - speed;
                            if (targetBackZ >= minAllowedZ)
                            {
                                transform.position = new Vector3(transform.position.x, transform.position.y, targetBackZ);
                            }
                        }
                    }
                }
            }
        }
    }

    private void ClampPlayerX()
    {
        Vector3 currentPosition = transform.position;
        float minX = -4f;
        float maxX = 4f;
        Camera cam = Camera.main;

        if (cam != null)
        {
            float dist = Mathf.Abs(currentPosition.z - cam.transform.position.z);
            float leftVisibleX = cam.ViewportToWorldPoint(new Vector3(0.08f, 0.5f, dist)).x;
            float rightVisibleX = cam.ViewportToWorldPoint(new Vector3(0.92f, 0.5f, dist)).x;

            minX = Mathf.Max(minX, leftVisibleX);
            maxX = Mathf.Min(maxX, rightVisibleX);
        }

        currentPosition.x = Mathf.Clamp(currentPosition.x, minX, maxX);
        transform.position = currentPosition;
    }

    private void SpawnRow(bool forceGrass)
    {
        bool isGrass = forceGrass || Random.value < 0.4f;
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
                RoadLane lane = new RoadLane
                {
                    rowObject = row,
                    z = nextRowZ,
                    direction = Random.value < 0.5f ? 1 : -1,
                    laneSpeed = carSpeed * Random.Range(0.65f, 1.05f),
                    spawnTimer = Random.Range(0f, spawnEvery * 0.8f),
                    nextSpawnDelay = Random.Range(spawnEvery * 0.85f, spawnEvery * 1.45f)
                };
                roadLanes.Add(lane);
            }
        }

        nextRowZ += speed;
    }

    private void UpdateTerrain()
    {
        while (nextRowZ < transform.position.z + (rowsAhead * speed))
        {
            SpawnRow(false);
        }

        float cleanupZ = transform.position.z - despawnBehindDistance;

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
            if (lane.laneCars[i] != null)
            {
                Destroy(lane.laneCars[i]);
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
        if (carPrefab == null) return;

        for (int l = 0; l < roadLanes.Count; l++)
        {
            RoadLane lane = roadLanes[l];

            // Apparition contrôlée : limite par voie + écart minimum en X
            lane.spawnTimer += Time.deltaTime;
            if (lane.spawnTimer >= lane.nextSpawnDelay)
            {
                lane.spawnTimer = 0f;
                lane.nextSpawnDelay = Random.Range(spawnEvery * 0.85f, spawnEvery * 1.45f);

                if (lane.laneCars.Count < maxCarsPerLane)
                {
                    TrySpawnCarOnLane(lane);
                }
            }

            // Déplacement + collision + nettoyage des voitures de cette voie
            for (int i = lane.laneCars.Count - 1; i >= 0; i--)
            {
                GameObject carObj = lane.laneCars[i];
                if (carObj == null)
                {
                    lane.laneCars.RemoveAt(i);
                    continue;
                }

                Transform car = carObj.transform;
                car.position += Vector3.right * lane.direction * lane.laneSpeed * Time.deltaTime;

                if (Mathf.Abs(car.position.x - transform.position.x) < 1.35f &&
                    Mathf.Abs(car.position.z - transform.position.z) < 1.35f)
                {
                    GameOver();
                    return;
                }

                bool outOfBounds = (lane.direction == 1 && car.position.x > 16f) ||
                                   (lane.direction == -1 && car.position.x < -16f);

                if (outOfBounds)
                {
                    Destroy(carObj);
                    lane.laneCars.RemoveAt(i);
                }
            }
        }
    }

    private void TrySpawnCarOnLane(RoadLane lane)
    {
        float spawnX = lane.direction == 1 ? -15f : 15f;

        // Vérifie qu'aucune voiture déjà présente sur cette voie n'est trop près du spawn
        for (int i = 0; i < lane.laneCars.Count; i++)
        {
            GameObject existing = lane.laneCars[i];
            if (existing == null) continue;

            if (Mathf.Abs(existing.transform.position.x - spawnX) < minCarGapX)
            {
                return;
            }
        }

        Vector3 spawnPos = new Vector3(spawnX, 0.5f, lane.z);
        Quaternion rot = lane.direction == 1
            ? Quaternion.identity
            : Quaternion.Euler(0f, 180f, 0f);

        GameObject car = Instantiate(carPrefab, spawnPos, rot);
        lane.laneCars.Add(car);
    }

    private void UpScore()
    {
        lastPosition = transform.position.z;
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

    private void GameOver()
    {
        if (pauseButton != null) pauseButton.SetActive(false);
        transform.position = start;

        if (isPaused) return;
        isDead = true;

        Time.timeScale = 0f;
        if (gameoverUI != null) gameoverUI.SetActive(true);
        if (backgroundUI != null) backgroundUI.SetActive(true);
        if (hiddenRestartButton != null) hiddenRestartButton.SetActive(true);
    }

    public void ExitGameover()
    {
        ResetScore();
        Time.timeScale = 1f;
        if (gameoverUI != null) gameoverUI.SetActive(false);
        if (pressUI != null) pressUI.SetActive(false);
        if (backgroundUI != null) backgroundUI.SetActive(false);
        isDead = false;
        if (pauseButton != null) pauseButton.SetActive(true);
        minAllowedZ = start.z;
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
        }
        else
        {
            if (pauseUI != null) pauseUI.SetActive(false);
            if (pauseButton != null) pauseButton.SetActive(true);
            Time.timeScale = 1f;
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