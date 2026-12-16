using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Script untuk mengatur proses Player memakan ikan:
// penambahan skor, efek gelembung, respawn ikan, reset, dan kemenangan.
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

    [Tooltip("Durasi tampilan efek gelembung dalam detik.")]
    public float effectDuration = 1.5f;


    [Header("Fish Respawn Settings")]

    [Tooltip("Waktu tunggu sebelum ikan muncul kembali.")]
    public float respawnDelay = 2f;


    [Header("Win Settings")]

    [Tooltip("Panel yang ditampilkan ketika pemain menang.")]
    public GameObject winPanel;


    // Menandakan apakah permainan sudah dimenangkan.
    private bool gameWon = false;


    // Menyimpan ikan yang sedang menunggu respawn.
    // Key   = GameObject ikan.
    // Value = Posisi awal ikan.
    private Dictionary<GameObject, Vector3> eatenFish =
        new Dictionary<GameObject, Vector3>();


    // Dipanggil sekali sebelum Update pertama.
    private void Start()
    {
        // Mengatur skor awal.
        score = 0;

        // Mengatur status kemenangan.
        gameWon = false;

        // Memperbarui tampilan skor.
        UpdateScoreUI();

        // Menyembunyikan Win Panel saat permainan dimulai.
        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }

        // Jangan mengatur Time.timeScale di sini.
        // Pengaturan waktu permainan ditangani GameplayManager.
    }


    // Mendeteksi ketika Player menyentuh ikan.
    private void OnTriggerEnter2D(Collider2D other)
    {
        // Menghentikan proses makan ikan jika:
        // 1. Gameplay belum dimulai.
        // 2. Permainan sudah dimenangkan.
        // 3. Permainan sedang dijeda.
        if (!GameplayManager.IsGameplayStarted ||
            gameWon ||
            Time.timeScale == 0f)
        {
            return;
        }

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
        // Memastikan ikan valid dan belum sedang menunggu respawn.
        if (gameWon ||
            fish == null ||
            eatenFish.ContainsKey(fish))
        {
            return;
        }

        // Menambahkan poin sesuai jenis ikan.
        score += points;

        // Menampilkan skor terbaru di Console Unity.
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
            // Quaternion.identity berarti efek dibuat tanpa rotasi.
            GameObject effect = Instantiate(
                eatEffectPrefab,
                fish.transform.position,
                Quaternion.identity
            );

            // Menghapus efek setelah durasi selesai.
            Destroy(effect, effectDuration);
        }


        // Menyimpan posisi awal ikan sebelum disembunyikan.
        Vector3 originalPosition = fish.transform.position;

        // Mendaftarkan ikan ke daftar respawn.
        eatenFish.Add(fish, originalPosition);

        // Menyembunyikan ikan sementara tanpa menghapusnya.
        fish.SetActive(false);

        Debug.Log("IKAN DIMAKAN! MENUNGGU RESPAWN.");


        // Memeriksa apakah skor sudah mencapai target kemenangan.
        if (score >= winScore)
        {
            WinGame();
            return;
        }


        // Menjalankan proses respawn ikan.
        StartCoroutine(
            RespawnFish(fish, originalPosition)
        );
    }


    // Memunculkan kembali ikan setelah waktu tunggu selesai.
    private IEnumerator RespawnFish(
        GameObject fish,
        Vector3 originalPosition)
    {
        // Menunggu sesuai durasi respawn.
        // WaitForSeconds mengikuti Time.timeScale, jadi ikut berhenti saat jeda.
        yield return new WaitForSeconds(respawnDelay);


        // Tidak melakukan respawn jika permainan sudah selesai.
        if (gameWon ||
            !GameplayManager.IsGameplayStarted)
        {
            yield break;
        }


        // Memastikan objek ikan masih tersedia.
        if (fish != null)
        {
            // Mengembalikan ikan ke posisi awal.
            fish.transform.position = originalPosition;

            // Mengaktifkan kembali ikan.
            fish.SetActive(true);

            Debug.Log("IKAN MUNCUL KEMBALI!");
        }


        // Menghapus ikan dari daftar respawn.
        if (fish != null)
        {
            eatenFish.Remove(fish);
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


    // Mengatur ulang permainan ketika Player tertangkap Predator.
    public void ResetAfterCaught()
    {
        // Menghentikan seluruh coroutine respawn ikan.
        StopAllCoroutines();


        // Mengatur ulang skor.
        score = 0;

        // Mengatur ulang status kemenangan.
        gameWon = false;

        // Memperbarui tampilan skor.
        UpdateScoreUI();


        // Menyembunyikan Win Panel.
        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }


        // Mengaktifkan kembali semua ikan yang belum respawn.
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

        Debug.Log("SCORE RESET DAN SEMUA IKAN DIMUNCULKAN KEMBALI!");
    }


    // Menjalankan kondisi kemenangan.
    private void WinGame()
    {
        // Mencegah proses kemenangan berjalan berulang kali.
        if (gameWon)
            return;

        // Mengubah status permainan menjadi menang.
        gameWon = true;

        // Menghentikan seluruh proses respawn ikan.
        StopAllCoroutines();

        Debug.Log("SELAMAT! KAMU MENANG!");


        // Memainkan suara kemenangan.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayVictorySound();
        }


        // Menghentikan musik gameplay.
        // Mencari objek GameplayManager yang ada di scene.
        GameplayManager gameplayManager =
            FindObjectOfType<GameplayManager>();

        if (gameplayManager != null)
        {
            gameplayManager.StopGameplayMusic();
        }


        // Menandai bahwa gameplay sudah tidak berjalan.
        GameplayManager.SetGameplayStarted(false);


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