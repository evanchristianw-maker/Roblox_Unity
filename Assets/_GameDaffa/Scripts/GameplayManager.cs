using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Script pusat untuk mengatur alur permainan:
// halaman petunjuk, gameplay, musik, tombol EXIT, dan RESTART.
public class GameplayManager : MonoBehaviour
{
    // Menentukan apakah permainan langsung dimulai setelah Scene di-reload.
    // Digunakan oleh tombol Restart agar permainan langsung masuk gameplay.
    // Karena static, nilainya tetap tersimpan saat Scene dimuat ulang.
    public static bool StartDirectlyAfterReload = false;

    // Menyimpan status apakah gameplay sedang berjalan.
    // Dapat dibaca script lain melalui properti ini.
    public static bool IsGameplayStarted { get; private set; }


    [Header("HALAMAN PETUNJUK")]

    [Tooltip("Background utama halaman petunjuk.")]
    public GameObject backgroundPetunjuk;

    [Tooltip("Container gelembung pada halaman petunjuk.")]
    public GameObject bubbleContainer;

    [Tooltip("Tombol PLAY pada halaman petunjuk.")]
    public GameObject tombolKerang;

    [Tooltip("Tombol EXIT menuju Main Menu Utama pada halaman petunjuk.")]
    public GameObject tombolExitToMainMenu;


    [Header("HALAMAN GAMEPLAY")]

    [Tooltip("Panel utama yang berisi tampilan gameplay.")]
    public GameObject gameplayPanel;

    [Tooltip("Container tampilan nyawa Player.")]
    public GameObject lifeContainer;

    [Tooltip("Tombol EXIT pada tampilan gameplay.")]
    public GameObject tombolExitGameplay;


    [Header("PANEL WIN")]

    [Tooltip("Tombol EXIT pada panel kemenangan.")]
    public GameObject tombolExitWin;


    [Header("PANEL LOSE")]

    [Tooltip("Tombol EXIT pada panel kekalahan.")]
    public GameObject tombolExitLose;


    [Header("BACKGROUND MUSIC")]

    [Tooltip("Audio Source musik halaman petunjuk.")]
    public AudioSource petunjukBGM;

    [Tooltip("Audio Source musik gameplay.")]
    public AudioSource gameplayBGM;


    [Header("PENGATURAN EXIT")]

    [Tooltip("Waktu tunggu agar suara EXIT selesai sebelum Scene dimuat.")]
    public float exitSoundDuration = 0.5f;


    [Header("PENGATURAN MAIN MENU")]

    [Tooltip("Nama Scene Main Menu utama.")]
    public string mainMenuSceneName = "MainMenu";


    // Mencegah proses Exit dan Restart berjalan bersamaan.
    private bool isProcessingTransition = false;


    // Dipanggil sekali sebelum Update pertama.
    private void Start()
    {
        // Memastikan gameplay berhenti saat Scene pertama kali disiapkan.
        SetGameplayStarted(false);

        // Membekukan waktu sementara halaman awal disiapkan.
        Time.timeScale = 0f;

        // Menghentikan BGM sebelumnya.
        StopPetunjukMusic();
        StopGameplayMusic();

        // Memastikan seluruh tombol EXIT aktif.
        ActivateExitButtons();

        // Menampilkan halaman petunjuk.
        ShowInstructionPage();

        // Memeriksa apakah Scene dimuat ulang melalui tombol Restart.
        if (StartDirectlyAfterReload)
        {
            // Mengembalikan flag agar tidak memengaruhi reload berikutnya.
            StartDirectlyAfterReload = false;

            // Langsung memulai gameplay dari kondisi awal.
            // Nilai false berarti suara tombol PLAY tidak diputar.
            StartGameplay(false);
        }
        else
        {
            // Memutar musik halaman petunjuk.
            PlayPetunjukMusic();
        }
    }


    // Mengubah status gameplay agar dapat digunakan script lain.
    public static void SetGameplayStarted(bool status)
    {
        IsGameplayStarted = status;

        // Menampilkan status terbaru di Console Unity.
        Debug.Log(
            status
                ? "STATUS GAMEPLAY: BERJALAN"
                : "STATUS GAMEPLAY: BERHENTI"
        );
    }


    // Memastikan seluruh tombol EXIT dalam keadaan aktif.
    private void ActivateExitButtons()
    {
        if (tombolExitToMainMenu != null)
            tombolExitToMainMenu.SetActive(true);

        if (tombolExitGameplay != null)
            tombolExitGameplay.SetActive(true);

        if (tombolExitWin != null)
            tombolExitWin.SetActive(true);

        if (tombolExitLose != null)
            tombolExitLose.SetActive(true);
    }


    // Menampilkan halaman petunjuk dan menyembunyikan gameplay.
    private void ShowInstructionPage()
    {
        if (backgroundPetunjuk != null)
            backgroundPetunjuk.SetActive(true);

        if (bubbleContainer != null)
            bubbleContainer.SetActive(true);

        if (tombolKerang != null)
            tombolKerang.SetActive(true);

        if (tombolExitToMainMenu != null)
            tombolExitToMainMenu.SetActive(true);

        if (gameplayPanel != null)
            gameplayPanel.SetActive(false);

        if (lifeContainer != null)
            lifeContainer.SetActive(false);
    }


    // Menyembunyikan halaman petunjuk dan menampilkan gameplay.
    private void ShowGameplayPage()
    {
        if (backgroundPetunjuk != null)
            backgroundPetunjuk.SetActive(false);

        if (bubbleContainer != null)
            bubbleContainer.SetActive(false);

        if (tombolKerang != null)
            tombolKerang.SetActive(false);

        if (tombolExitToMainMenu != null)
            tombolExitToMainMenu.SetActive(false);

        if (gameplayPanel != null)
            gameplayPanel.SetActive(true);

        if (lifeContainer != null)
            lifeContainer.SetActive(true);
    }


    // Memutar musik halaman petunjuk.
    private void PlayPetunjukMusic()
    {
        // Hanya diputar jika belum berjalan, agar tidak mengulang dari awal.
        if (petunjukBGM != null && !petunjukBGM.isPlaying)
        {
            petunjukBGM.Play();
            Debug.Log("BGM PETUNJUK DIMULAI!");
        }
    }


    // Menghentikan musik halaman petunjuk saja.
    private void StopPetunjukMusic()
    {
        if (petunjukBGM != null)
            petunjukBGM.Stop();
    }


    // Memutar musik gameplay.
    private void PlayGameplayMusic()
    {
        if (gameplayBGM != null && !gameplayBGM.isPlaying)
        {
            gameplayBGM.Play();
            Debug.Log("BGM GAMEPLAY DIMULAI!");
        }
    }


    // Menghentikan musik gameplay saja.
    // Audio efek lainnya tidak ikut dihentikan.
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
        // Abaikan jika game sudah berjalan atau sedang berpindah Scene.
        if (IsGameplayStarted || isProcessingTransition)
            return;

        StartGameplay(true);
    }


    // Mengatur perpindahan dari halaman petunjuk ke gameplay.
    private void StartGameplay(bool playButtonSFX)
    {
        // Menandakan bahwa gameplay sedang berjalan.
        SetGameplayStarted(true);

        // Mengaktifkan waktu permainan.
        Time.timeScale = 1f;

        // Memainkan suara tombol PLAY.
        if (playButtonSFX && AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonSound();

        // Menghentikan musik petunjuk.
        StopPetunjukMusic();

        // Menampilkan halaman gameplay.
        ShowGameplayPage();

        // Memulai musik gameplay.
        PlayGameplayMusic();

        Debug.Log("PERMAINAN DIMULAI!");
    }


    // EXIT MENU LAMA

    // Mengembalikan pemain ke halaman petunjuk dalam kondisi awal.
    // Fungsi ini tetap tersedia untuk tombol EXIT yang lama.
    public void ReturnToMainMenu()
    {
        if (isProcessingTransition)
            return;

        StartCoroutine(ReturnToMainMenuRoutine());
    }


    // Menjalankan proses EXIT dan memuat ulang Scene aktif.
    private IEnumerator ReturnToMainMenuRoutine()
    {
        isProcessingTransition = true;

        // Memastikan reload berikutnya tidak langsung memulai gameplay.
        StartDirectlyAfterReload = false;

        // Menghentikan status gameplay.
        SetGameplayStarted(false);

        // Menghentikan BGM gameplay.
        StopGameplayMusic();

        // Memainkan suara EXIT.
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExitSound();

        // Membekukan waktu permainan.
        Time.timeScale = 0f;

        // Memberi waktu agar suara EXIT terdengar.
        // Memakai waktu nyata karena Time.timeScale = 0.
        yield return new WaitForSecondsRealtime(exitSoundDuration);

        Debug.Log("KEMBALI KE HALAMAN PETUNJUK.");

        // Memuat ulang Scene aktif.
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }


    // EXIT MENU UTAMA

    // Dipanggil oleh tombol BTN_ExitToMainMenu.
    // Mengarahkan pemain langsung ke Scene MainMenu.
    public void GoToMainMenu()
    {
        if (isProcessingTransition)
            return;

        StartCoroutine(GoToMainMenuRoutine());
    }


    // Menjalankan proses perpindahan menuju Main Menu.
    private IEnumerator GoToMainMenuRoutine()
    {
        isProcessingTransition = true;

        // Memastikan Scene berikutnya tidak langsung memulai gameplay.
        StartDirectlyAfterReload = false;

        // Menghentikan status gameplay.
        SetGameplayStarted(false);

        // Menghentikan musik gameplay dan musik petunjuk.
        StopGameplayMusic();
        StopPetunjukMusic();

        // Memainkan suara EXIT.
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExitSound();

        // Membekukan gameplay.
        Time.timeScale = 0f;

        // Menunggu agar suara EXIT selesai.
        yield return new WaitForSecondsRealtime(exitSoundDuration);

        Debug.Log("BERPINDAH KE MAIN MENU UTAMA.");

        // Memastikan waktu kembali normal sebelum membuka Main Menu.
        Time.timeScale = 1f;

        // Memuat Scene MainMenu.
        // Scene tersebut harus terdaftar di Build Settings.
        SceneManager.LoadScene(mainMenuSceneName);
    }


    // RESTART GAME

    // Dipanggil oleh tombol RESTART pada panel Win dan Lose.
    // Memulai ulang permainan dari kondisi awal tanpa kembali ke petunjuk.
    public void RestartGame()
    {
        if (isProcessingTransition)
            return;

        isProcessingTransition = true;

        // Memberi tanda agar Scene langsung masuk gameplay setelah reload.
        StartDirectlyAfterReload = true;

        // Menghentikan status gameplay sementara.
        SetGameplayStarted(false);

        // Mengaktifkan waktu sebelum memuat ulang Scene.
        Time.timeScale = 1f;

        // Menghentikan BGM sebelumnya.
        StopGameplayMusic();
        StopPetunjukMusic();

        Debug.Log("RESTART GAME: MEMULAI DARI AWAL.");

        // Memuat ulang Scene aktif.
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}