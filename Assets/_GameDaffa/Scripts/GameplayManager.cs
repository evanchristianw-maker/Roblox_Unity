
using UnityEngine;

public class GameplayManager : MonoBehaviour
{
    // Menentukan apakah permainan langsung dimulai setelah Restart.
    public static bool StartDirectlyAfterReload = false;

    // Menyimpan status apakah gameplay sedang berjalan.
    // Bisa dibaca script lain, tetapi diubah melalui method khusus.
    public static bool IsGameplayStarted { get; private set; }


    [Header("Halaman Petunjuk")]

    [Tooltip("Background halaman petunjuk.")]
    public GameObject backgroundPetunjuk;

    [Tooltip("Container gelembung pada halaman petunjuk.")]
    public GameObject bubbleContainer;

    [Tooltip("Tombol PLAY pada halaman petunjuk.")]
    public GameObject tombolKerang;


    [Header("Halaman Gameplay")]

    [Tooltip("Panel utama gameplay.")]
    public GameObject gameplayPanel;

    [Tooltip("Container tampilan nyawa Player.")]
    public GameObject lifeContainer;


    [Header("Background Music")]

    [Tooltip("Audio Source musik halaman petunjuk.")]
    public AudioSource petunjukBGM;

    [Tooltip("Audio Source musik gameplay.")]
    public AudioSource gameplayBGM;


    private void Start()
    {
        // Memastikan gameplay belum berjalan saat Scene dibuka.
        IsGameplayStarted = false;

        // Menghentikan aktivitas berbasis waktu.
        Time.timeScale = 0f;

        // Menghentikan kedua musik sebelum menentukan halaman awal.
        if (petunjukBGM != null)
            petunjukBGM.Stop();

        if (gameplayBGM != null)
            gameplayBGM.Stop();


        // Menampilkan halaman petunjuk.
        backgroundPetunjuk.SetActive(true);
        bubbleContainer.SetActive(true);
        tombolKerang.SetActive(true);

        // Menyembunyikan halaman gameplay.
        gameplayPanel.SetActive(false);
        lifeContainer.SetActive(false);


        // Jika permainan dimulai ulang, langsung masuk gameplay.
        if (StartDirectlyAfterReload)
        {
            StartDirectlyAfterReload = false;
            StartGameplay(false);
        }
        else
        {
            // Memutar musik halaman petunjuk.
            PlayPetunjukMusic();
        }
    }


    // Mengubah status gameplay dari script lain.
    public static void SetGameplayStarted(bool status)
    {
        IsGameplayStarted = status;

        Debug.Log(
            status
            ? "STATUS GAMEPLAY: BERJALAN"
            : "STATUS GAMEPLAY: BERHENTI"
        );
    }


    // Memutar musik halaman petunjuk.
    private void PlayPetunjukMusic()
    {
        if (petunjukBGM != null)
        {
            petunjukBGM.Play();
            Debug.Log("BGM PETUNJUK DIMULAI!");
        }
    }


    // Menghentikan musik halaman petunjuk.
    private void StopPetunjukMusic()
    {
        if (petunjukBGM != null)
        {
            petunjukBGM.Stop();
            Debug.Log("BGM PETUNJUK DIHENTIKAN!");
        }
    }


    // Memutar musik gameplay.
    private void PlayGameplayMusic()
    {
        if (gameplayBGM != null)
        {
            gameplayBGM.Play();
            Debug.Log("BGM GAMEPLAY DIMULAI!");
        }
    }


    // Menghentikan musik gameplay.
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
        // Mencegah gameplay dimulai berulang kali.
        if (IsGameplayStarted)
            return;

        StartGameplay(true);
    }


    // Mengatur perpindahan dari halaman petunjuk ke gameplay.
    private void StartGameplay(bool playButtonSFX)
    {
        // Menandakan bahwa gameplay sudah dimulai.
        SetGameplayStarted(true);

        // Mengaktifkan kembali waktu permainan.
        Time.timeScale = 1f;


        // Memutar suara tombol PLAY jika benar-benar ditekan.
        if (playButtonSFX && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonSound();
        }


        // Menghentikan musik halaman petunjuk.
        StopPetunjukMusic();

        // Menyembunyikan halaman petunjuk.
        backgroundPetunjuk.SetActive(false);
        bubbleContainer.SetActive(false);
        tombolKerang.SetActive(false);

        // Menampilkan halaman gameplay.
        gameplayPanel.SetActive(true);
        lifeContainer.SetActive(true);

        // Memulai musik gameplay.
        PlayGameplayMusic();

        Debug.Log("PERMAINAN DIMULAI!");
    }
}
