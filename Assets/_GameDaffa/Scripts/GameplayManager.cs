using UnityEngine;

public class GameplayManager : MonoBehaviour
{
    public static bool StartDirectlyAfterReload = false;

    [Header("Halaman Petunjuk")]
    public GameObject backgroundPetunjuk;
    public GameObject bubbleContainer;
    public GameObject tombolKerang;

    [Header("Halaman Gameplay")]
    public GameObject gameplayPanel;
    public GameObject lifeContainer;

    [Header("Background Music")]
    [Tooltip("Audio Source untuk musik halaman petunjuk.")]
    public AudioSource petunjukBGM;

    [Tooltip("Audio Source untuk musik halaman gameplay.")]
    public AudioSource gameplayBGM;

    private void Start()
    {
        // Hentikan seluruh aktivitas gameplay.
        Time.timeScale = 0f;

        // Hentikan kedua musik sebelum menentukan halaman awal.
        if (petunjukBGM != null)
            petunjukBGM.Stop();

        if (gameplayBGM != null)
            gameplayBGM.Stop();

        // Aktifkan halaman petunjuk.
        backgroundPetunjuk.SetActive(true);
        bubbleContainer.SetActive(true);
        tombolKerang.SetActive(true);

        // Sembunyikan halaman gameplay.
        gameplayPanel.SetActive(false);
        lifeContainer.SetActive(false);

        if (StartDirectlyAfterReload)
        {
            StartDirectlyAfterReload = false;
            StartGameplay(false);
        }
        else
        {
            PlayPetunjukMusic();
        }
    }

    private void PlayPetunjukMusic()
    {
        if (petunjukBGM != null)
        {
            petunjukBGM.Play();
            Debug.Log("BGM PETUNJUK DIMULAI!");
        }
    }

    private void StopPetunjukMusic()
    {
        if (petunjukBGM != null)
        {
            petunjukBGM.Stop();
            Debug.Log("BGM PETUNJUK DIHENTIKAN!");
        }
    }

    private void PlayGameplayMusic()
    {
        if (gameplayBGM != null)
        {
            gameplayBGM.Play();
            Debug.Log("BGM GAMEPLAY DIMULAI!");
        }
    }

    public void StopGameplayMusic()
    {
        if (gameplayBGM != null)
        {
            gameplayBGM.Stop();
            Debug.Log("BGM GAMEPLAY DIHENTIKAN!");
        }
    }

    // Dipanggil ketika tombol PLAY ditekan.
    public void PlayGame()
    {
        StartGameplay(true);
    }

    // Mengatur perpindahan dari petunjuk ke gameplay.
    private void StartGameplay(bool playButtonSFX)
    {
        // Aktifkan kembali waktu permainan.
        Time.timeScale = 1f;

        // Putar suara tombol PLAY hanya jika benar-benar ditekan.
        if (playButtonSFX && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonSound();
        }

        // Hentikan musik halaman petunjuk.
        StopPetunjukMusic();

        // Sembunyikan halaman petunjuk.
        backgroundPetunjuk.SetActive(false);
        bubbleContainer.SetActive(false);
        tombolKerang.SetActive(false);

        // Tampilkan halaman gameplay.
        gameplayPanel.SetActive(true);
        lifeContainer.SetActive(true);

        // Mulai musik gameplay.
        PlayGameplayMusic();

        Debug.Log("PERMAINAN DIMULAI!");
    }
}