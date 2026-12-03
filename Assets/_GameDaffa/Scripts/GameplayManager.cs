
using UnityEngine;

public class GameplayManager : MonoBehaviour
{
    [Header("Halaman Petunjuk")]
    public GameObject backgroundPetunjuk;
    public GameObject bubbleContainer;
    public GameObject tombolKerang;

    [Header("Halaman Gameplay")]
    public GameObject gameplayPanel;

    void Start()
    {
        // Tampilan awal
        backgroundPetunjuk.SetActive(true);
        bubbleContainer.SetActive(true);
        tombolKerang.SetActive(true);

        // Gameplay disembunyikan
        gameplayPanel.SetActive(false);
    }

    public void PlayGame()
    {
        // Hilangkan halaman petunjuk
        backgroundPetunjuk.SetActive(false);
        bubbleContainer.SetActive(false);
        tombolKerang.SetActive(false);

        // Tampilkan gameplay
        gameplayPanel.SetActive(true);
    }
}
