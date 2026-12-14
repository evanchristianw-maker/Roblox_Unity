using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class FishEating : MonoBehaviour
{
    [Header("Score Settings")]
    [Tooltip("Skor pemain saat ini.")]
    public int score = 0;

    [Tooltip("Poin yang diperoleh ketika memakan ikan biru.")]
    public int blueFishScore = 50;

    [Tooltip("Poin yang diperoleh ketika memakan ikan hijau.")]
    public int greenFishScore = 100;

    [Tooltip("Target skor untuk memenangkan permainan.")]
    public int winScore = 1000;

    [Header("Score UI")]
    [Tooltip("Text untuk menampilkan skor pemain.")]
    public TMP_Text scoreText;

    [Header("Eating Effect")]
    [Tooltip("Prefab efek gelembung ketika ikan dimakan.")]
    public GameObject eatEffectPrefab;

    [Tooltip("Durasi tampilan efek gelembung.")]
    public float effectDuration = 1.5f;

    [Header("Win Settings")]
    [Tooltip("Panel yang ditampilkan ketika pemain menang.")]
    public GameObject winPanel;

    private bool gameWon = false;

    // Menyimpan ikan yang sudah dimakan beserta posisi awalnya.
    private Dictionary<GameObject, Vector3> eatenFish =
        new Dictionary<GameObject, Vector3>();

    private void Start()
    {
        // Memastikan waktu permainan berjalan normal.
        Time.timeScale = 1f;

        // Mengatur skor dan status kemenangan ke kondisi awal.
        score = 0;
        gameWon = false;

        // Memperbarui tampilan skor.
        UpdateScoreUI();

        // Menyembunyikan Win Panel ketika permainan dimulai.
        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }
    }

    // Mendeteksi ketika Player menyentuh ikan.
    private void OnTriggerEnter2D(Collider2D other)
    {
        // Mengabaikan tabrakan jika permainan sudah dimenangkan.
        if (gameWon)
            return;

        // Memeriksa jenis ikan berdasarkan Tag.
        if (other.CompareTag("FishBlue"))
        {
            EatFish(other.gameObject, blueFishScore);
        }
        else if (other.CompareTag("FishGreen"))
        {
            EatFish(other.gameObject, greenFishScore);
        }
    }

    // Memproses ikan yang dimakan oleh Player.
    private void EatFish(GameObject fish, int points)
    {
        if (gameWon || fish == null)
            return;

        // Menambahkan poin berdasarkan jenis ikan.
        score += points;

        Debug.Log("SCORE BERTAMBAH: " + score);

        // Memperbarui tampilan skor.
        UpdateScoreUI();

        // Memainkan SFX ketika Player memakan ikan.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEatFishSound();
        }

        // Menampilkan efek gelembung pada posisi ikan.
        if (eatEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                eatEffectPrefab,
                fish.transform.position,
                Quaternion.identity
            );

            // Menghapus efek setelah durasi yang ditentukan.
            Destroy(effect, effectDuration);
        }

        // Menyimpan posisi awal ikan sebelum disembunyikan.
        if (!eatenFish.ContainsKey(fish))
        {
            eatenFish.Add(fish, fish.transform.position);
        }

        // Menyembunyikan ikan tanpa menghapusnya secara permanen.
        fish.SetActive(false);

        // Memeriksa apakah skor sudah mencapai target kemenangan.
        if (score >= winScore)
        {
            WinGame();
        }
    }

    // Memperbarui tampilan skor pada UI.
    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = "SCORE : " + score;
        }
    }

    // Mengatur ulang permainan ketika Player tertangkap predator.
    public void ResetAfterCaught()
    {
        // Mengaktifkan kembali waktu permainan.
        Time.timeScale = 1f;

        // Mengatur ulang skor dan status kemenangan.
        score = 0;
        gameWon = false;

        // Memperbarui tampilan skor.
        UpdateScoreUI();

        // Menyembunyikan Win Panel.
        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }

        // Mengaktifkan kembali semua ikan yang sebelumnya dimakan.
        foreach (KeyValuePair<GameObject, Vector3> fishData in eatenFish)
        {
            GameObject fish = fishData.Key;

            if (fish != null)
            {
                // Mengembalikan posisi ikan ke posisi awal.
                fish.transform.position = fishData.Value;

                // Mengaktifkan kembali ikan.
                fish.SetActive(true);
            }
        }

        // Mengosongkan daftar ikan yang sudah dimakan.
        eatenFish.Clear();

        Debug.Log("SCORE RESET DAN SEMUA IKAN MINI DIMUNCULKAN KEMBALI!");
    }

    // Menjalankan kondisi kemenangan.
    private void WinGame()
    {
        if (gameWon)
            return;

        gameWon = true;

        Debug.Log("SELAMAT! KAMU MENANG!");

        // Memainkan SFX ketika pemain berhasil menang.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayVictorySound();
        }

        // Menghentikan BGM gameplay.
        GameplayManager gameplayManager =
            FindObjectOfType<GameplayManager>();

        if (gameplayManager != null)
        {
            gameplayManager.StopGameplayMusic();
        }

        // Menampilkan Win Panel.
        if (winPanel != null)
        {
            winPanel.SetActive(true);
        }

        // Menghentikan seluruh aktivitas permainan.
        Time.timeScale = 0f;

        Debug.Log("PERMAINAN SELESAI!");
    }
}