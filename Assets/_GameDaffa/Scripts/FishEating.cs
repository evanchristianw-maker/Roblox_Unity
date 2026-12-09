
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class FishEating : MonoBehaviour
{
    [Header("Score Settings")]
    public int score = 0;
    public int blueFishScore = 50;
    public int greenFishScore = 100;
    public int winScore = 1000;

    [Header("Score UI")]
    public TMP_Text scoreText;

    [Header("Eating Effect")]
    public GameObject eatEffectPrefab;
    public float effectDuration = 1.5f;

    [Header("Win Settings")]
    public GameObject winPanel;

    private bool gameWon = false;

    // Menyimpan ikan yang sudah dimakan beserta posisi awalnya.
    private Dictionary<GameObject, Vector3> eatenFish =
        new Dictionary<GameObject, Vector3>();

    void Start()
    {
        // Pastikan permainan berjalan normal saat dimulai.
        Time.timeScale = 1f;

        score = 0;
        gameWon = false;
        UpdateScoreUI();

        if (winPanel != null)
            winPanel.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (gameWon)
            return;

        if (other.CompareTag("FishBlue"))
        {
            EatFish(other.gameObject, blueFishScore);
        }
        else if (other.CompareTag("FishGreen"))
        {
            EatFish(other.gameObject, greenFishScore);
        }
    }

    private void EatFish(GameObject fish, int points)
    {
        if (gameWon)
            return;

        score += points;

        Debug.Log("Score: " + score);

        UpdateScoreUI();

        if (eatEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                eatEffectPrefab,
                fish.transform.position,
                Quaternion.identity
            );

            Destroy(effect, effectDuration);
        }

        // Simpan posisi awal ikan sebelum disembunyikan.
        if (!eatenFish.ContainsKey(fish))
        {
            eatenFish.Add(fish, fish.transform.position);
        }

        // Sembunyikan ikan, jangan hapus permanen.
        fish.SetActive(false);

        if (score >= winScore)
        {
            WinGame();
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = "SCORE : " + score;
        }
    }

    public void ResetAfterCaught()
    {
        // Pastikan permainan berjalan normal kembali.
        Time.timeScale = 1f;

        // Reset score.
        score = 0;
        gameWon = false;
        UpdateScoreUI();

        if (winPanel != null)
            winPanel.SetActive(false);

        // Munculkan kembali semua ikan yang sudah dimakan.
        foreach (KeyValuePair<GameObject, Vector3> fishData in eatenFish)
        {
            GameObject fish = fishData.Key;

            if (fish != null)
            {
                fish.transform.position = fishData.Value;
                fish.SetActive(true);
            }
        }

        eatenFish.Clear();

        Debug.Log("SCORE RESET DAN SEMUA IKAN MINI DIMUNCULKAN KEMBALI!");
    }

    private void WinGame()
    {
        gameWon = true;

        Debug.Log("SELAMAT! KAMU MENANG!");

        if (winPanel != null)
            winPanel.SetActive(true);

        // Hentikan seluruh aktivitas permainan.
        Time.timeScale = 0f;

        Debug.Log("PERMAINAN SELESAI!");
    }
}
