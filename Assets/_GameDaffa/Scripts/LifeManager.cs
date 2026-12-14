using UnityEngine;
using UnityEngine.UI;

public class LifeManager : MonoBehaviour
{
    [Header("Heart Settings")]
    public Image[] hearts;
    public Sprite heartFull;
    public Sprite heartEmpty;

    [Header("Lose Settings")]
    public GameObject losePanel;

    private int currentLives;
    private bool isGameOver = false;

    private void Start()
    {
        Time.timeScale = 1f;

        currentLives = hearts.Length;
        isGameOver = false;

        UpdateHearts();

        if (losePanel != null)
            losePanel.SetActive(false);
    }

    public void TakeDamage()
    {
        if (isGameOver || currentLives <= 0)
            return;

        currentLives--;

        UpdateHearts();

        Debug.Log("NYAWA TERSISA: " + currentLives);

        if (currentLives <= 0)
            GameOver();
    }

    private void UpdateHearts()
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] != null)
            {
                hearts[i].sprite =
                    i < currentLives ? heartFull : heartEmpty;
            }
        }
    }

    private void GameOver()
    {
        if (isGameOver)
            return;

        isGameOver = true;

        Debug.Log("GAME OVER! PERMAINAN SELESAI!");

        // Putar suara ketika Player mengalami Game Over.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayGameOverSound();
        }

        // Hentikan musik gameplay.
        GameplayManager gameplayManager =
            FindObjectOfType<GameplayManager>();

        if (gameplayManager != null)
        {
            gameplayManager.StopGameplayMusic();
        }

        // Tampilkan Lose Panel.
        if (losePanel != null)
            losePanel.SetActive(true);

        // Hentikan seluruh aktivitas berbasis waktu.
        Time.timeScale = 0f;
    }
}