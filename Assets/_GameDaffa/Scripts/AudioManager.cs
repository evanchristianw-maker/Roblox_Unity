using UnityEngine;

// Script pusat untuk mengatur semua efek suara di dalam game.
public class AudioManager : MonoBehaviour
{
    // Instance statis (Singleton) agar script lain bisa memanggilnya
    // lewat AudioManager.Instance.
    public static AudioManager Instance;

    [Header("Audio Source")]
    [Tooltip("Audio Source khusus untuk memainkan seluruh efek suara.")]
    public AudioSource sfxSource;

    [Header("Button Sounds")]
    [Tooltip("Suara ketika tombol PLAY ditekan.")]
    public AudioClip buttonPlaySFX;

    [Tooltip("Suara ketika tombol RESTART ditekan.")]
    public AudioClip buttonRestartSFX;

    [Tooltip("Suara ketika tombol EXIT ditekan.")]
    public AudioClip buttonExitSFX;

    [Header("Gameplay Sounds")]
    [Tooltip("Suara ketika Player memakan ikan.")]
    public AudioClip eatFishSFX;

    [Tooltip("Suara ketika permainan berakhir karena kalah.")]
    public AudioClip gameOverSFX;

    [Tooltip("Suara ketika Player kehilangan nyawa.")]
    public AudioClip loseLifeSFX;

    [Tooltip("Suara ketika Magic Shield diaktifkan.")]
    public AudioClip magicShieldSFX;

    [Tooltip("Suara ketika Player tertangkap predator.")]
    public AudioClip playerCaughtSFX;

    [Tooltip("Suara ketika Player mengambil Speed Boost.")]
    public AudioClip speedBoostSFX;

    [Tooltip("Suara ketika Player berhasil menang.")]
    public AudioClip victorySFX;

    // Dipanggil sekali saat objek dimuat, sebelum Start.
    private void Awake()
    {
        // Menetapkan AudioManager sebagai pengelola audio utama.
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            // Mencegah adanya AudioManager ganda.
            Destroy(gameObject);
            return;
        }
    }

    // Memainkan efek suara berdasarkan AudioClip.
    public void PlaySFX(AudioClip clip)
    {
        // Batalkan jika AudioClip atau AudioSource belum diatur.
        if (clip == null || sfxSource == null)
            return;

        // PlayOneShot memungkinkan beberapa suara diputar bertumpuk
        // tanpa memotong suara yang sedang berjalan.
        sfxSource.PlayOneShot(clip);
    }

    // Memainkan suara ketika tombol PLAY ditekan.
    public void PlayButtonSound()
    {
        PlaySFX(buttonPlaySFX);
    }

    // Memainkan suara ketika tombol RESTART ditekan.
    public void PlayRestartSound()
    {
        PlaySFX(buttonRestartSFX);
    }

    // Memainkan suara ketika tombol EXIT ditekan.
    public void PlayExitSound()
    {
        PlaySFX(buttonExitSFX);
    }

    // Memainkan suara ketika Player memakan ikan.
    public void PlayEatFishSound()
    {
        PlaySFX(eatFishSFX);
    }

    // Memainkan suara ketika permainan berakhir.
    public void PlayGameOverSound()
    {
        PlaySFX(gameOverSFX);
    }

    // Memainkan suara ketika Player kehilangan nyawa.
    public void PlayLoseLifeSound()
    {
        PlaySFX(loseLifeSFX);
    }

    // Memainkan suara ketika Magic Shield aktif.
    public void PlayMagicShieldSound()
    {
        PlaySFX(magicShieldSFX);
    }

    // Memainkan suara ketika Player tertangkap predator.
    public void PlayPlayerCaughtSound()
    {
        PlaySFX(playerCaughtSFX);
    }

    // Memainkan suara ketika Speed Boost diambil.
    public void PlaySpeedBoostSound()
    {
        PlaySFX(speedBoostSFX);
    }

    // Memainkan suara ketika Player menang.
    public void PlayVictorySound()
    {
        PlaySFX(victorySFX);
    }
}