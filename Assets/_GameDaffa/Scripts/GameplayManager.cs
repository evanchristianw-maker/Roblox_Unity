
using UnityEngine;

public class GameplayManager : MonoBehaviour
{
    [Header("Halaman Petunjuk")]
    public GameObject backgroundPetunjuk;
    public GameObject bubbleContainer;
    public GameObject tombolKerang;

    [Header("Halaman Gameplay")]
    public GameObject gameplayPanel;
    public GameObject lifeContainer;

    void Start()
    {
        // Tampilan awal: halaman petunjuk
        backgroundPetunjuk.SetActive(true);
        bubbleContainer.SetActive(true);
        tombolKerang.SetActive(true);

        // Gameplay dan nyawa disembunyikan
        gameplayPanel.SetActive(false);
        lifeContainer.SetActive(false);
    }

    public void PlayGame()
    {
        // Hilangkan halaman petunjuk
        backgroundPetunjuk.SetActive(false);
        bubbleContainer.SetActive(false);
        tombolKerang.SetActive(false);

        // Tampilkan gameplay dan nyawa
        gameplayPanel.SetActive(true);
        lifeContainer.SetActive(true);
    }
}
