
using UnityEngine;

public class FishEating : MonoBehaviour
{
    [Header("Score Settings")]
    public int score = 0;

    public int blueFishScore = 10;
    public int greenFishScore = 20;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("FishBlue"))
        {
            score += blueFishScore;
            Debug.Log("Memakan ikan biru! Score: " + score);
            Destroy(other.gameObject);
        }
        else if (other.CompareTag("FishGreen"))
        {
            score += greenFishScore;
            Debug.Log("Memakan ikan hijau! Score: " + score);
            Destroy(other.gameObject);
        }
    }
}
