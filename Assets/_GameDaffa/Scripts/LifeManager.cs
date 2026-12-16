using UnityEngine;
using UnityEngine.UI;

// Script untuk mengatur nyawa Player, tampilan hati, dan kondisi Game Over.
public class LifeManager : MonoBehaviour
{
    [Header("Heart Settings")]
    public Image[] hearts;    // Daftar gambar hati di UI (jumlahnya = jumlah nyawa).
    public Sprite heartFull;  // Sprite hati penuh (nyawa masih ada).
    public Sprite heartEmpty; // Sprite hati kosong (nyawa sudah hilang).

    [Header("Lose Settings")]
    public GameObject losePanel; // Panel yang ditampilkan saat kalah.

    private int currentLives;        // Sisa nyawa saat ini.
    private bool isGameOver = false; // Penanda apakah permainan sudah berakhir.

    // Dipanggil sekali sebelum Update pertama.
    private void Start()
    {
        // Mengatur waktu permainan ke kecepatan normal.
        Time.timeScale = 1f;

        // Nyawa awal disamakan dengan jumlah gambar hati.
        currentLives = hearts.Length;
        isGameOver = false;

        // Perbarui tampilan hati.
        UpdateHearts();

        // Sembunyikan Lose Panel saat permainan dimulai.
        if (losePanel != null)
            losePanel.SetActive(false);
    }

    // Dipanggil ketika Player menerima serangan.
    public void TakeDamage()
    {
        // Abaikan jika permainan sudah berakhir atau nyawa sudah habis.
        if (isGameOver || currentLives <= 0)
            return;

        // Kurangi satu nyawa.
        currentLives--;

        UpdateHearts();

        Debug.Log("NYAWA TERSISA: " + currentLives);

        // Jika nyawa habis, jalankan Game Over.
        if (currentLives <= 0)
            GameOver();
    }

    // Memperbarui gambar hati sesuai sisa nyawa.
    private void UpdateHearts()
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] != null)
            {
                // Indeks di bawah sisa nyawa = hati penuh, selebihnya kosong.
                hearts[i].sprite =
                    i < currentLives ? heartFull : heartEmpty;
            }
        }
    }

    // Menjalankan kondisi kalah.
    private void GameOver()
    {
        // Mencegah Game Over dijalankan lebih dari sekali.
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