using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;

public class Game : MonoBehaviour
{
    // ===== COMPUTER =====
    [SerializeField] private GameObject carPrefab;
    [SerializeField] private float[] lanes;
    [SerializeField] private float speed = 2f;
    [SerializeField] private float spawnEvery = 1f; // Temps à attendre entre chaque apparition de voiture
    [SerializeField] private float carSpeed = 8f;
    [SerializeField] private int score;
    [SerializeField] private int highscore;
    [SerializeField] private TMP_Text scoreUI;
    [SerializeField] private TMP_Text highscoreUI;
    [SerializeField] private GameObject gameoverUI;
    [SerializeField] private GameObject hiddenRestartButton;
    [SerializeField] private GameObject pressUI;
    [SerializeField] private GameObject pauseUI;
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private GameObject backgroundUI;
    private int lastLaneIndex = -1; // Index en cours du tableau lanes[] (-1 -> aucune voie n'est utilisé au lancement)
    private float nextSpawnTime; // Stock le temps à attendre avant la prochaine apparition de voiture
    private float lastPosition;
    private float timer;
    private float gameoverTimer;
    private float pressUILoop = 0.5f;
    private bool isDead;
    private bool isPaused;
    private List<GameObject> cars = new List<GameObject>();
    private Vector3 start;

    // ===== MOBILE =====
    private Vector2 touchStartPos;
    private float minSwipeDistance = 50f; // Distance minimale en pixels pour valider un swipe

    void Start()
    {   // Position de départ du joueur (x = 0, y = 0, z = 0)
        start = transform.position;

        // == Gestion apparition de voiture ==
        nextSpawnTime = spawnEvery;

        // == Pause & Death screen
        isPaused = false;
        isDead = false;
        pauseUI.SetActive(false);

        // == Score ==
        score = 0;
        lastPosition = start.z; // Précédente position du joueur (z = 0 au démarrage) (permet de comptabiliser uniquement un pas vers l'avant pour le score)
        highscore = PlayerPrefs.GetInt("Highscore", 0); // Sauvegarde du score au départ du jeu
        UpScoreUI(score);
        UpHighscoreUI(highscore);

        // == Game Over ==
        gameoverUI.SetActive(false); // Menu gameover désactivé au démarrage
        pressUI.SetActive(false);
    }

    void Update()
    { // Si joueur mort, 0 déplacement autorisé
        if (isDead)
        {
            gameoverTimer += Time.unscaledDeltaTime; // Timer go
            if (gameoverTimer > pressUILoop) // Si Timer supérieur à pressUIloop
            {
                if (pressUI != null)
                {
                    gameoverTimer -= pressUILoop; // Reset Timer
                    pressUI.SetActive(!pressUI.activeSelf); // Affichage / désaffichage de pressUI (LOOP)
                }
            }
            // Si espace détecté
            if (Input.GetKeyDown(KeyCode.Space))
            {
                ExitGameover();
            }
        }
        else if (isPaused)
        {
            pauseButton.SetActive(false);
            return;
        }
        else
        {
            // ===== Déplacement au clavier =====
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Z))
            {
                transform.position += new Vector3(0f, 0f, speed);
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            {
                transform.position -= new Vector3(0f, 0f, speed);
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Q))
            {
                transform.position -= new Vector3(speed, 0f, 0f);
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            {
                transform.position += new Vector3(speed, 0f, 0f);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Pause();
            }

            // ===== Déplacement smartphone =====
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
                            else transform.position -= new Vector3(0f, 0f, speed);
                        }
                    }
                }
            }
        }

        // ===== RESPONSIVE SCREEN FOR MOBILE =====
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

        // ===== CONDITION DE SCORE =====
        if (transform.position.z > lastPosition) // Si la position.z du joueur est supérieur à sa précédente position
        {
            UpScore();                          // Augmentation du score
        }

        // ===== CONDITION DE VICTOIRE =====
        if (transform.position.z >= 10f)        // Si le joueur atteint la fin du niveau (voie 10)
        {
            transform.position = start;         // C'est gagné : Réapparition au point de départ
        }

        // ===== CREATION DU TIMER =====
        timer += Time.deltaTime;

        // =====
        if (timer >= nextSpawnTime)             // Si le chronomètre atteint la valeur de nextSpawnTime (1 au départ (voir fonction Start() ))
        {
            timer = 0f; // Remis à zéro du chrono
            nextSpawnTime = Random.Range(spawnEvery * 0.6f, spawnEvery * 1.5f); // Redéfinition du prochain délais à attendre pour l'apparition d'une voiture
            SpawnCar();
        }
        // ===== + direction et vitesse aux voitures + comparaison : distance (joueur <--> voiture) pour détecter collision. Condition de distance pour destruction VH
        for (int i = cars.Count - 1; i >= 0; i--)
        {
            Transform car = cars[i].transform;
            car.position += Vector3.right * carSpeed * Time.deltaTime;

            // ===== CONDITION DE MORT =====
            if (Mathf.Abs(car.position.x - transform.position.x) < 1.5f && Mathf.Abs(car.position.z - transform.position.z) < 1.5f)
            {
                GameOver();
            }
            // ===== CONDITION DE DISPARITION DES VOITURES
            if (car.position.x > 15f)
            {
                Destroy(cars[i]);
                cars.RemoveAt(i);
            }
        }
    }
    // ===== FONCTION APPARITION DES VOITURES =====
    void SpawnCar()
    {
        if (lanes == null || lanes.Length == 0 || carPrefab == null) return;

        // ===== EVITE L'APPARITION DE VOITURE SUR LA MEME LIGNE =====
        int index = Random.Range(0, lanes.Length);
        if (lanes.Length > 1 && index == lastLaneIndex)
        {   // Décale l'index d'apparition des voitures sur l'axe x d'une case (+ 1) si il y a au moins 2 voies ET si la voie est la même que la précédente
            index = (index + 1) % lanes.Length;  // L'opérateur modulo (% lanes.Length) fait revenir à 0 si on dépasse la fin du tableau (par exemple (2 + 1) % 3 = 0)
        }
        lastLaneIndex = index;

        Vector3 spawnPosition = new Vector3(Random.Range(-15f, -20f), 0.5f, lanes[index]);
        GameObject car = Instantiate(carPrefab, spawnPosition, Quaternion.identity);
        cars.Add(car);
    }
    // ===== FONCTION AUGMENTATION DU SCORE =====
    void UpScore()
    {
        lastPosition = transform.position.z; // La précédente position devient la position actuelle
        score += Mathf.RoundToInt(speed); // Score augmente de speed (+2 float arrondi en +2 int)
        UpScoreUI(score);

        if (score > highscore)
        {
            highscore = score;
            PlayerPrefs.SetInt("Highscore", highscore);
            PlayerPrefs.Save();
            UpHighscoreUI(highscore);
        }
    }
    // ===== FONCTION MISE A JOUR DU SCORE SUR L'INTERFACE DE JEU =====
    void UpScoreUI(int score)
    {
        if (scoreUI != null)
        {
            scoreUI.text = score.ToString();
        }
    }
    // ===== FONCTION MISE A JOUR DU HIGHSCORE SUR L'INTERFACE DE JEU =====
    void UpHighscoreUI(int highscore)
    {
        if (highscoreUI != null)
        {
            highscoreUI.text = highscore.ToString();
        }
    }

    void ResetScore()
    {
        score = 0;
        lastPosition = start.z;
        UpScoreUI(score);
    }

    void GameOver()
    {
        pauseButton.SetActive(false);
        transform.position = start;
        if (isPaused) return;
        isDead = true;
        if (isDead)
        {
            Time.timeScale = 0;
            gameoverUI.SetActive(true);
            backgroundUI.SetActive(true);
            hiddenRestartButton.SetActive(true);
        }
        else
        {
            Time.timeScale = 1;
            gameoverUI.SetActive(false);
            backgroundUI.SetActive(false);
            hiddenRestartButton.SetActive(false);
        }
    }

    public void ExitGameover()
    {
        ResetScore(); // Score à 0,
        Time.timeScale = 1; // Relance du temps
        gameoverUI.SetActive(false); // Désactivation menu gameover
        pressUI.SetActive(false);
        backgroundUI.SetActive(false);
        isDead = false;
        pauseButton.SetActive(true);
    }

    public void Pause()
    {
        if (isDead) return;
        isPaused = !isPaused;
        if (isPaused)
        {
            pauseUI.SetActive(!pauseUI.activeSelf);
            Time.timeScale = 0;
        }
        else
        {
            pauseUI.SetActive(false);
            Time.timeScale = 1;
        }
    }

    public void ResumeGame()
    {
        if (isPaused)
        {
            pauseUI.SetActive(false);
            pauseButton.SetActive(true);
            Time.timeScale = 1;
            isPaused = false;
        }
    }

    public void QuitGame()
    {
        Time.timeScale = 1;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
    }
}
