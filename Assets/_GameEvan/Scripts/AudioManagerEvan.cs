using UnityEngine;

public class AudioManagerEvan : MonoBehaviour
{
    public static AudioManagerEvan Instance { get; private set; }

    [Header("Audio Sources (Otomatis dibuat jika kosong)")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;
    public AudioSource urgentTickSource;

    [Header("Volume Mixing")]
    [Range(0f, 1f)] public float menuBgmVolume = 0.45f;
    [Range(0f, 1f)] public float gameplayBgmVolume = 0.35f;
    [Range(0f, 1f)] public float sfxVolume = 1.0f;

    [Header("Background Music (BGM)")]
    public AudioClip bgmMenu;
    public AudioClip bgmGameplay;

    [Header("SFX Gameplay & Fisika Bola")]
    public AudioClip sfxShoot;
    public AudioClip sfxRimHit;
    public AudioClip sfxScoreNormal;
    public AudioClip sfxCombo2x;
    public AudioClip sfxOnFire3x;

    [Header("SFX Timer & Ending")]
    public AudioClip sfxCountdownBeep;
    public AudioClip sfxWhistle;
    public AudioClip sfxTickUrgent;
    public AudioClip sfxWin;
    public AudioClip sfxLoseBuzzer;

    [Header("SFX UI")]
    public AudioClip sfxButtonClick;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (bgmSource == null)
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
        }

        if (urgentTickSource == null)
        {
            urgentTickSource = gameObject.AddComponent<AudioSource>();
            urgentTickSource.loop = true;
            urgentTickSource.playOnAwake = false;
        }
    }

    public void PlayMenuBGM()
    {
        StopUrgentTick();
        PlayBGM(bgmMenu, menuBgmVolume);
    }

    public void PlayGameplayBGM()
    {
        PlayBGM(bgmGameplay, gameplayBgmVolume);
    }

    private void PlayBGM(AudioClip clip, float volume)
    {
        if (bgmSource == null || clip == null) return;

        if (bgmSource.clip == clip && bgmSource.isPlaying)
        {
            bgmSource.volume = volume;
            return;
        }

        bgmSource.Stop();
        bgmSource.clip = clip;
        bgmSource.volume = volume;
        bgmSource.loop = true;
        bgmSource.Play();
    }

    public void PauseBGM()
    {
        if (bgmSource != null && bgmSource.isPlaying)
            bgmSource.Pause();
        if (urgentTickSource != null && urgentTickSource.isPlaying)
            urgentTickSource.Pause();
    }

    public void ResumeBGM()
    {
        if (bgmSource != null && bgmSource.clip != null)
            bgmSource.UnPause();
        if (urgentTickSource != null && urgentTickSource.clip != null)
            urgentTickSource.UnPause();
    }

    public void StopAllBGM()
    {
        if (bgmSource != null) bgmSource.Stop();
        StopUrgentTick();
    }

    public void StartUrgentTick()
    {
        if (urgentTickSource == null || sfxTickUrgent == null) return;
        if (urgentTickSource.isPlaying) return;

        urgentTickSource.clip = sfxTickUrgent;
        urgentTickSource.volume = sfxVolume * 0.85f;
        urgentTickSource.loop = true;
        urgentTickSource.Play();
    }

    public void StopUrgentTick()
    {
        if (urgentTickSource != null && urgentTickSource.isPlaying)
            urgentTickSource.Stop();
    }

    public void PlayShoot() => PlayOneShot(sfxShoot, 0.85f);
    public void PlayRimHit(float intensity = 1f) => PlayOneShot(sfxRimHit, Mathf.Clamp01(intensity));
    public void PlayScoreNormal() => PlayOneShot(sfxScoreNormal, 1f);
    public void PlayCombo2x() => PlayOneShot(sfxCombo2x, 1f);
    public void PlayOnFire3x() => PlayOneShot(sfxOnFire3x, 1f);
    public void PlayCountdownBeep() => PlayOneShot(sfxCountdownBeep, 0.9f);
    public void PlayWhistle() => PlayOneShot(sfxWhistle, 1f);
    public void PlayWin() => PlayOneShot(sfxWin, 1f);
    public void PlayLoseBuzzer() => PlayOneShot(sfxLoseBuzzer, 1f);
    public void PlayButtonClick() => PlayOneShot(sfxButtonClick, 0.9f);

    private void PlayOneShot(AudioClip clip, float scale)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume * scale);
    }
}
