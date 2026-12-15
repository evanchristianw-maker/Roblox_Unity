using UnityEngine;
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

    [Header("Referensi UI Gambar / Banner")]
    public GameObject onFireBannerObj;
    public GameObject comboX2BadgeObj;
    public GameObject gameOverPanel;
    public GameObject youWinBannerObj;
    public GameObject timesUpBannerObj;

    private int score = 0;
    private int streak = 0;
    private float timeLeft;
    private bool isPlaying = false;
    private Vector3 initialSpawnPos;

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
    }

    private void Start()
    {
        StartNewGame();
    }

    private void Update()
    {
        if (!isPlaying) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            UpdateTimerUI();
            EndGame();
            return;
        }

        UpdateTimerUI();
    }

    public void StartNewGame()
    {
        score = 0;
        streak = 0;
        timeLeft = startDuration;
        isPlaying = true;

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (onFireBannerObj != null) onFireBannerObj.SetActive(false);
        if (comboX2BadgeObj != null) comboX2BadgeObj.SetActive(false);
        if (statusText != null) statusText.gameObject.SetActive(true);

        if (ballSlingshot != null)
        {
            ballSlingshot.canShoot = true;
            ballSlingshot.SetSpawnPosition(initialSpawnPos);
            ballSlingshot.ResetBall(false);
        }

        UpdateBallVisual();
        UpdateScoreUI();
        UpdateTimerUI();
        SetStatus($"TARGET: {targetWinScore} PTS", Color.white);
    }

    private void OnGoalScored()
    {
        if (!isPlaying) return;

        streak++;
        int comboMult = streak >= 3 ? 3 : (streak == 2 ? 2 : 1);

        // Terkunci 1 poin dasar per gol (mengabaikan override Inspector lama), dikali combo streak
        int gainedPoints = 1 * comboMult;
        score += gainedPoints;

        float addedTime = streak >= 3 ? bonusTimeOnFire : bonusTimeNormal;
        timeLeft += addedTime;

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
            SetStatus($"+{gainedPoints} PTS (+{addedTime}s)", new Color(1f, 0.35f, 0.1f));
        else if (streak == 2)
            SetStatus($"+{gainedPoints} PTS (+{addedTime}s)", new Color(1f, 0.8f, 0.1f));
        else
            SetStatus($"+{gainedPoints} PTS (+{addedTime}s)", Color.green);
    }

    private void OnBallMissed()
    {
        if (!isPlaying) return;

        if (streak > 0)
            SetStatus("STREAK PUTUS!", Color.gray);

        streak = 0;
        if (onFireBannerObj != null) onFireBannerObj.SetActive(false);
        if (comboX2BadgeObj != null) comboX2BadgeObj.SetActive(false);
        UpdateBallVisual();
    }

    private void EndGame()
    {
        isPlaying = false;
        streak = 0;

        if (ballSlingshot != null)
            ballSlingshot.canShoot = false;

        if (onFireBannerObj != null) onFireBannerObj.SetActive(false);
        if (comboX2BadgeObj != null) comboX2BadgeObj.SetActive(false);
        if (statusText != null) statusText.gameObject.SetActive(false);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            bool isWin = score >= targetWinScore;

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

    private void SetStatus(string msg, Color col)
    {
        if (statusText == null) return;
        statusText.text = msg;
        statusText.color = col;
    }
}