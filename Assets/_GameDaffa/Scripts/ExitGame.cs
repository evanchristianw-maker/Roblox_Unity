using System.Collections;
using UnityEngine;

// Library khusus Unity Editor, hanya disertakan saat dijalankan di Editor.
#if UNITY_EDITOR
using UnityEditor;
#endif

// Script untuk keluar dari permainan setelah suara tombol EXIT selesai diputar.
public class ExitGame : MonoBehaviour
{
    private bool isExiting = false; // Penanda apakah proses keluar sedang berjalan.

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

    // Coroutine: memutar suara, menunggu, lalu keluar.
    private IEnumerator QuitAfterSound()
    {
        // Lama waktu tunggu (detik), tetap 0 jika suara tidak tersedia.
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
        // Memakai waktu nyata agar tetap berjalan meskipun Time.timeScale = 0.
        yield return new WaitForSecondsRealtime(soundDuration);

        // Mengembalikan waktu permainan ke kondisi normal.
        Time.timeScale = 1f;

        // Keluar dari permainan.
#if UNITY_EDITOR
        // Di Unity Editor: hentikan Play Mode.
        EditorApplication.isPlaying = false;
#else
        // Di hasil build: tutup aplikasi.
        Application.Quit();
#endif
    }
}