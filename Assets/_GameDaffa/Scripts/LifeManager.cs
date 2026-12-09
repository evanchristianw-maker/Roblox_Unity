
using UnityEngine;
using UnityEngine.UI;

public class LifeManager : MonoBehaviour
{
    [Header("Heart Settings")]
    public Image[] hearts;
    public Sprite heartFull;
    public Sprite heartEmpty;

    private int currentLives;

    void Start()
    {
        currentLives = hearts.Length;
        UpdateHearts();
    }

    public void TakeDamage()
    {
        if (currentLives <= 0) return;

        currentLives--;
        UpdateHearts();

        Debug.Log("Nyawa tersisa: " + currentLives);

        if (currentLives <= 0)
        {
            Debug.Log("GAME OVER!");
        }
    }

    void UpdateHearts()
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].sprite = i < currentLives
                ? heartFull
                : heartEmpty;
        }
    }
}
