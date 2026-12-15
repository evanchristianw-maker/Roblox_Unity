
using System.Collections;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class ExitGame : MonoBehaviour
{
    private bool isExiting = false;

    // Dipanggil ketika tombol EXIT ditekan.
    public void QuitGame()
    {
        // Mencegah tombol EXIT ditekan berkali-kali.
        if (isExiting)
            return;

        isExiting = true;

        // Menjalankan proses keluar setelah suara selesai.
        StartCoroutine(QuitAfterSound());
    }

    private IEnumerator QuitAfterSound()
    {
        float soundDuration = 0f;

        // Memainkan efek suara EXIT.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayExitSound();

            // Mengambil durasi suara EXIT.
            if (AudioManager.Instance.buttonExitSFX != null)
            {
                soundDuration =
                    AudioManager.Instance.buttonExitSFX.length;
            }
        }

        // Menunggu sampai suara selesai diputar.
        yield return new WaitForSecondsRealtime(soundDuration);

        // Mengembalikan waktu permainan ke kondisi normal.
        Time.timeScale = 1f;

        // Keluar dari permainan.
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
