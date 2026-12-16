using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private Text scoreText;
    [SerializeField] private Text highScoreText;
    [SerializeField] private Text finalScoreText;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject pauseButton;

    [Header("Referensi")]
    [SerializeField] private PlayerController player;

    [Header("Navigasi")]
    [Tooltip("Nama scene tampilan 4 game (harus sama persis dengan nama file scene)")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private const string HighScoreKey = "AstroDodge_HighScore";

    private float score;
    private int highScore;

    public bool IsStarted { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsGameOver { get; private set; }
    public float PlayTime { get; private set; }

    private void Awake()
    {
        Instance = this;
        // Kalau ada menu awal, game menunggu. Kalau tidak ada, langsung jalan.
        Time.timeScale = startPanel != null ? 0f : 1f;
        IsStarted = startPanel == null;
    }

    private void Start()
    {
        highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        Show(gameOverPanel, false);
        Show(pausePanel, false);
        Show(startPanel, !IsStarted);
        Show(pauseButton, IsStarted);
        UpdateUI();
    }

    private void Update()
    {
        // Menunggu di menu awal
        if (!IsStarted)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                StartGame();
            return;
        }

        if (IsGameOver)
        {
            if (Input.GetKeyDown(KeyCode.R)) RestartGame();
            return;
        }

        if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))
            TogglePause();

        if (IsPaused) return;

        PlayTime += Time.deltaTime;
        score += Time.deltaTime * 10f;
        UpdateUI();
    }

    // Dipanggil tombol MULAI (atau tekan Enter / Spasi)
    public void StartGame()
    {
        if (IsStarted) return;
        IsStarted = true;
        Show(startPanel, false);
        Show(pauseButton, true);
        Time.timeScale = 1f;
    }

    // Dipanggil tombol PAUSE dan LANJUT (atau tekan P / Escape)
    public void TogglePause()
    {
        if (!IsStarted || IsGameOver) return;

        IsPaused = !IsPaused;
        Show(pausePanel, IsPaused);
        Time.timeScale = IsPaused ? 0f : 1f;
    }

    public void AddScore(int amount)
    {
        if (!IsGameOver) score += amount;
    }

    public void GameOver()
    {
        if (IsGameOver) return;
        IsGameOver = true;
        IsPaused = false;

        int finalScore = Mathf.FloorToInt(score);
        if (finalScore > highScore)
        {
            highScore = finalScore;
            PlayerPrefs.SetInt(HighScoreKey, highScore);
            PlayerPrefs.Save();
        }

        if (finalScoreText != null)
            finalScoreText.text = "SCORE: " + finalScore + "\nBEST: " + highScore;

        Show(pausePanel, false);
        Show(pauseButton, false);
        Show(gameOverPanel, true);

        UpdateUI();
        Time.timeScale = 0f;
    }

    // Dipanggil tombol RESTART (atau tekan R)
    public void RestartGame()
    {
        ResetRound();
        Show(pauseButton, true);
        Time.timeScale = 1f;
    }

    // Dipanggil tombol MENU: kembali ke layar ASTRO DODGE
    public void BackToMenu()
    {
        ResetRound();
        IsStarted = false;
        Show(pauseButton, false);
        Show(startPanel, true);
        Time.timeScale = 0f;
    }

    // Dipanggil tombol KELUAR: kembali ke tampilan 4 game (aplikasi tidak ditutup)
    public void QuitGame()
    {
        ExitToHub();
    }

    public void ExitToHub()
    {
        // Penting: kembalikan waktu ke normal sebelum pindah scene
        Time.timeScale = 1f;

        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError("Scene '" + mainMenuSceneName + "' belum ada di Build Settings, atau namanya salah. " +
                           "Buka File > Build Settings dan pastikan scene itu ada dan tercentang.");
            return;
        }

        SceneManager.LoadScene(mainMenuSceneName);
    }

    // Bersihkan meteor, reset pesawat dan skor
    private void ResetRound()
    {
        foreach (Asteroid a in FindObjectsOfType<Asteroid>())
            Destroy(a.gameObject);

        if (player != null) player.ResetPlayer();

        score = 0f;
        PlayTime = 0f;
        IsGameOver = false;
        IsPaused = false;

        Show(gameOverPanel, false);
        Show(pausePanel, false);
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (scoreText != null) scoreText.text = "SCORE: " + Mathf.FloorToInt(score);
        if (highScoreText != null) highScoreText.text = "BEST: " + highScore;
    }

    private void Show(GameObject obj, bool value)
    {
        if (obj != null) obj.SetActive(value);
    }
}