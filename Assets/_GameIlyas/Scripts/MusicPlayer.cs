using UnityEngine;

public class MusicPlayer : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioClip music;
    [SerializeField] private AudioClip gameOverSound;
    [SerializeField] private AudioClip restartSound;

    [Header("Volume")]
    [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private bool wasGameOver;

    private void Awake()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.playOnAwake = false;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        if (music != null) musicSource.Play();
    }

    private void Update()
    {
        if (GameManager.Instance == null) return;

        bool isOver = GameManager.Instance.IsGameOver;

        if (isOver && !wasGameOver)
        {
            // Baru saja Game Over
            musicSource.Pause();
            if (gameOverSound != null)
                sfxSource.PlayOneShot(gameOverSound, sfxVolume);
        }
        else if (!isOver && wasGameOver)
        {
            // Baru saja Restart
            if (restartSound != null)
                sfxSource.PlayOneShot(restartSound, sfxVolume);

            musicSource.volume = musicVolume;
            musicSource.Stop();
            musicSource.Play(); // musik mulai dari awal
        }

        wasGameOver = isOver;
    }
}