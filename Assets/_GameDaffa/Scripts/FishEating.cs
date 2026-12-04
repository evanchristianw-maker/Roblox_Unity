
using UnityEngine;

public class FishEating : MonoBehaviour
{
    [Header("Score Settings")]
    public int score = 0;
    public int blueFishScore = 50;
    public int greenFishScore = 100;
    public int winScore = 1000;

    [Header("Eating Effect")]
    public GameObject eatEffectPrefab;
    public float effectDuration = 1.5f;

    [Header("Win Settings")]
    public GameObject winPanel;

    private bool gameWon = false;

    void Start()
    {
        score = 0;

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

        // Efek gelembung
        if (eatEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                eatEffectPrefab,
                fish.transform.position,
                Quaternion.identity
            );

            Destroy(effect, effectDuration);
        }

        Destroy(fish);

        // Periksa kemenangan
        if (score >= winScore)
        {
            WinGame();
        }
    }

    private void WinGame()
    {
        gameWon = true;

        Debug.Log("SELAMAT! KAMU MENANG!");

        if (winPanel != null)
            winPanel.SetActive(true);
    }
}
