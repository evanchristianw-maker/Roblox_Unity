using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManagerEvan : MonoBehaviour
{
    [Header("Referensi Objek")]
    public Basket_GoalTrigger goalTrigger;
    public BallSlingshot ballSlingshot;
    public SpriteRenderer ballSprite;

    [Header("Aturan Street Rush & Syarat Menang")]
    public float startDuration = 30f;
    public int targetWinScore = 20;
    public int basePoints = 1;
    public float bonusTimeNormal = 2f;
    public float bonusTimeOnFire = 3f;
    public float feverThreshold = 10f;

    [Header("Variasi Posisi Lempar (Local)")]
    public bool moveBallAfterGoal = true;
    public Vector2 minSpawnPos = new Vector2(-13.8f, -2.7f);
    public Vector2 maxSpawnPos = new Vector2(-8.2f, -1.6f);

    [Header("Warna Efek Bola")]
    public Color normalBallColor = Color.white;
    public Color streak2Color = new Color(1f, 0.65f, 0.1f, 1f);
    public Color onFireColor = new Color(1f, 0.25f, 0.1f, 1f);

    [Header("Referensi UI Teks (TextMeshPro)")]
    public TMP_Text scoreText;
    public TMP_Text timerText;
    public TMP_Text statusText;
    public TMP_Text finalScoreText;

    [Header("Referensi UI Gambar / Banner / Panel")]
    public GameObject startMenuPanel;
    public GameObject howToPlayPanel;
    public GameObject pausePanel;
    public GameObject pauseButtonObj;
    public GameObject onFireBannerObj;
    public GameObject comboX2BadgeObj;
    public GameObject gameOverPanel;
    public GameObject youWinBannerObj;
    public GameObject timesUpBannerObj;

    [Header("Referensi Countdown Sprite (3-2-1-GO)")]
    public Image countdownImage;
    public Sprite sprite3;
    public Sprite sprite2;
    public Sprite sprite1;
    public Sprite spriteGo;

    [Header("Navigasi Scene Utama")]
    public string mainHubSceneName = "MainHub";

    private int score = 0;
    private int streak = 0;
    private float timeLeft;
    private bool isPlaying = false;
    private bool isPaused = false;
    private Vector3 initialSpawnPos;
    private Coroutine statusCoroutine;

    private void Awake()
    {
        if (ballSlingshot != null)
        {
            initialSpawnPos = ballSlingshot.transform.localPosition;
            if (ballSprite == null)
                ballSprite = ballSlingshot.GetComponent<SpriteRenderer>();
        }
    }

    private void OnEnable()
    {
        if (goalTrigger != null) goalTrigger.onScore += OnGoalScored;
        if (ballSlingshot != null) ballSlingshot.onBallMissed += OnBallMissed;
    }

    private void OnDisable()
    {
        if (goalTrigger != null) goalTrigger.onScore -= OnGoalScored;
        if (ballSlingshot != null) ballSlingshot.onBallMissed -= OnBallMissed;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        if (startMenuPanel != null)
            ShowStartMenu();
        else
            StartNewGame();
    }

    private void Update()
    {
        // Tutup panduan jika tombol Esc ditekan saat HowToPlayPanel terbuka
        if (howToPlayPanel != null && howToPlayPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseHowToPlay();
            return;
        }

        // Shortcut tombol Esc untuk Pause dan Resume saat gameplay berjalan
        if (isPlaying && Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }

        if (!isPlaying || isPaused) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            UpdateTimerUI();
            EndGame();
            return;
        }

        // Kontrol detak jam darurat saat sisa waktu <= 10 detik
        if (AudioManagerEvan.Instance != null)
        {
            if (timeLeft <= feverThreshold)
                AudioManagerEvan.Instance.StartUrgentTick();
            else
                AudioManagerEvan.Instance.StopUrgentTick();
        }

        UpdateTimerUI();
    }

    public void OpenHowToPlay()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
    }

    public void CloseHowToPlay()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (!isPlaying && startMenuPanel != null) startMenuPanel.SetActive(true);
    }

    public void ShowStartMenu()
    {
        StopAllCoroutines();
        statusCoroutine = null;
        Time.timeScale = 1f;
        isPaused = false;
        isPlaying = false;
        score = 0;
        streak = 0;
        timeLeft = startDuration;

        AudioManagerEvan.Instance?.PlayMenuBGM();

        if (startMenuPanel != null) startMenuPanel.SetActive(true);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseButtonObj != null) pauseButtonObj.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (onFireBannerObj != null) onFireBannerObj.SetActive(false);
        if (comboX2BadgeObj != null) comboX2BadgeObj.SetActive(false);
        if (statusText != null) statusText.gameObject.SetActive(false);
        if (countdownImage != null) countdownImage.gameObject.SetActive(false);

        if (ballSlingshot != null)
        {
            ballSlingshot.canShoot = false;
            ballSlingshot.SetSpawnPosition(initialSpawnPos);
            ballSlingshot.ResetBall(false);
        }

        UpdateBallVisual();
        UpdateScoreUI();
        UpdateTimerUI();
    }

    public void StartNewGame()
    {
        StopAllCoroutines();
        statusCoroutine = null;
        Time.timeScale = 1f;
        isPaused = false;
        StartCoroutine(CountdownAndStartRoutine());
    }

    public void PauseGame()
    {
        if (!isPlaying || isPaused) return;

        isPaused = true;
        Time.timeScale = 0f;

        AudioManagerEvan.Instance?.PauseBGM();

        if (pausePanel != null) pausePanel.SetActive(true);
        if (pauseButtonObj != null) pauseButtonObj.SetActive(false);
        if (ballSlingshot != null) ballSlingshot.canShoot = false;
    }

    public void ResumeGame()
    {
        if (!isPaused) return;

        isPaused = false;
        Time.timeScale = 1f;

        AudioManagerEvan.Instance?.ResumeBGM();

        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseButtonObj != null) pauseButtonObj.SetActive(true);
        if (ballSlingshot != null && isPlaying) ballSlingshot.canShoot = true;
    }

    private IEnumerator CountdownAndStartRoutine()
    {
        isPlaying = false;
        score = 0;
        streak = 0;
        timeLeft = startDuration;

        AudioManagerEvan.Instance?.StopAllBGM();

        if (startMenuPanel != null) startMenuPanel.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseButtonObj != null) pauseButtonObj.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (onFireBannerObj != null) onFireBannerObj.SetActive(false);
        if (comboX2BadgeObj != null) comboX2BadgeObj.SetActive(false);
        if (statusText != null) statusText.gameObject.SetActive(false);

        if (ballSlingshot != null)
        {
            ballSlingshot.canShoot = false;
            ballSlingshot.SetSpawnPosition(initialSpawnPos);
            ballSlingshot.ResetBall(false);
        }

        UpdateBallVisual();
        UpdateScoreUI();
        UpdateTimerUI();

        if (countdownImage != null)
        {
            countdownImage.gameObject.SetActive(true);

            countdownImage.sprite = sprite3;
            AudioManagerEvan.Instance?.PlayCountdownBeep();
            yield return new WaitForSeconds(0.8f);

            countdownImage.sprite = sprite2;
            AudioManagerEvan.Instance?.PlayCountdownBeep();
            yield return new WaitForSeconds(0.8f);

            countdownImage.sprite = sprite1;
            AudioManagerEvan.Instance?.PlayCountdownBeep();
            yield return new WaitForSeconds(0.8f);

            countdownImage.sprite = spriteGo;
            AudioManagerEvan.Instance?.PlayWhistle();
            AudioManagerEvan.Instance?.PlayGameplayBGM();

            isPlaying = true;
            if (ballSlingshot != null) ballSlingshot.canShoot = true;
            if (pauseButtonObj != null) pauseButtonObj.SetActive(true);

            yield return new WaitForSeconds(0.55f);
            countdownImage.gameObject.SetActive(false);
        }
        else
        {
            AudioManagerEvan.Instance?.PlayWhistle();
            AudioManagerEvan.Instance?.PlayGameplayBGM();

            isPlaying = true;
            if (ballSlingshot != null) ballSlingshot.canShoot = true;
            if (pauseButtonObj != null) pauseButtonObj.SetActive(true);
        }
    }

    public void ExitToMainHub()
    {
        StopAllCoroutines();
        statusCoroutine = null;
        Time.timeScale = 1f;
        isPaused = false;

        AudioManagerEvan.Instance?.StopAllBGM();

        if (Application.CanStreamedLevelBeLoaded(mainHubSceneName))
            SceneManager.LoadScene(mainHubSceneName);
        else
            ShowStartMenu();
    }

    private void OnGoalScored()
    {
        if (!isPlaying || isPaused) return;

        streak++;
        int comboMult = streak >= 3 ? 3 : (streak == 2 ? 2 : 1);

        int gainedPoints = 1 * comboMult;
        score += gainedPoints;

        float addedTime = streak >= 3 ? bonusTimeOnFire : bonusTimeNormal;
        timeLeft += addedTime;

        // SFX Skor & Combo bertingkat
        if (streak >= 3)
            AudioManagerEvan.Instance?.PlayOnFire3x();
        else if (streak == 2)
            AudioManagerEvan.Instance?.PlayCombo2x();
        else
            AudioManagerEvan.Instance?.PlayScoreNormal();

        if (moveBallAfterGoal && ballSlingshot != null)
        {
            float rx = Random.Range(minSpawnPos.x, maxSpawnPos.x);
            float ry = Random.Range(minSpawnPos.y, maxSpawnPos.y);
            ballSlingshot.SetSpawnPosition(new Vector3(rx, ry, initialSpawnPos.z));
        }

        UpdateBallVisual();
        UpdateScoreUI();

        if (onFireBannerObj != null) onFireBannerObj.SetActive(streak >= 3);
        if (comboX2BadgeObj != null) comboX2BadgeObj.SetActive(streak == 2);

        if (streak >= 3)
            ShowTemporaryStatus($"+{gainedPoints} PTS (+{addedTime}s)", new Color(1f, 0.35f, 0.1f));
        else if (streak == 2)
            ShowTemporaryStatus($"+{gainedPoints} PTS (+{addedTime}s)", new Color(1f, 0.8f, 0.1f));
        else
            ShowTemporaryStatus($"+{gainedPoints} PTS (+{addedTime}s)", Color.green);
    }

    private void OnBallMissed()
    {
        if (!isPlaying || isPaused) return;

        if (streak > 0)
            ShowTemporaryStatus("STREAK PUTUS!", Color.gray);
        else
            ShowTemporaryStatus("MISS!", new Color(1f, 0.35f, 0.35f));

        streak = 0;
        if (onFireBannerObj != null) onFireBannerObj.SetActive(false);
        if (comboX2BadgeObj != null) comboX2BadgeObj.SetActive(false);
        UpdateBallVisual();
    }

    private void EndGame()
    {
        isPlaying = false;
        isPaused = false;
        streak = 0;

        if (statusCoroutine != null)
        {
            StopCoroutine(statusCoroutine);
            statusCoroutine = null;
        }

        AudioManagerEvan.Instance?.StopAllBGM();

        if (ballSlingshot != null)
            ballSlingshot.canShoot = false;

        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseButtonObj != null) pauseButtonObj.SetActive(false);
        if (onFireBannerObj != null) onFireBannerObj.SetActive(false);
        if (comboX2BadgeObj != null) comboX2BadgeObj.SetActive(false);
        if (statusText != null) statusText.gameObject.SetActive(false);
        if (countdownImage != null) countdownImage.gameObject.SetActive(false);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            bool isWin = score >= targetWinScore;

            if (isWin)
                AudioManagerEvan.Instance?.PlayWin();
            else
                AudioManagerEvan.Instance?.PlayLoseBuzzer();

            if (youWinBannerObj != null) youWinBannerObj.SetActive(isWin);
            if (timesUpBannerObj != null) timesUpBannerObj.SetActive(!isWin);

            if (finalScoreText != null)
                finalScoreText.text = $"SCORE: {score} / {targetWinScore}";
        }
    }

    private void UpdateBallVisual()
    {
        if (ballSprite == null) return;
        if (streak >= 3) ballSprite.color = onFireColor;
        else if (streak == 2) ballSprite.color = streak2Color;
        else ballSprite.color = normalBallColor;
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
            scoreText.text = $"{score} / {targetWinScore}";
    }

    private void UpdateTimerUI()
    {
        if (timerText == null) return;
        timerText.text = timeLeft.ToString("0.0") + "s";
        timerText.color = (timeLeft <= feverThreshold) ? new Color(1f, 0.25f, 0.2f) : Color.white;
    }

    private void ShowTemporaryStatus(string msg, Color col, float duration = 1.2f)
    {
        if (statusText == null) return;

        if (statusCoroutine != null)
            StopCoroutine(statusCoroutine);

        statusCoroutine = StartCoroutine(StatusPopupRoutine(msg, col, duration));
    }

    private IEnumerator StatusPopupRoutine(string msg, Color col, float duration)
    {
        statusText.gameObject.SetActive(true);
        statusText.text = msg;
        statusText.color = col;

        yield return new WaitForSeconds(duration);

        statusText.gameObject.SetActive(false);
        statusCoroutine = null;
    }
}
