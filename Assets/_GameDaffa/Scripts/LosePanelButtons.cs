using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LosePanelButtons : MonoBehaviour
{
    private bool isProcessing = false;

    // Menjalankan ulang permainan ketika tombol Restart ditekan.
    public void RestartGame()
    {
        if (isProcessing)
            return;

        StartCoroutine(RestartGameProcess());
    }

    // Mengatur proses Restart agar SFX selesai dimainkan sebelum scene dimuat ulang.
    private IEnumerator RestartGameProcess()
    {
        isProcessing = true;

        Debug.Log("PEMAIN MEMILIH RESTART DARI LOSE PANEL!");

        // Memainkan efek suara tombol Restart.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayRestartSound();

            // Menunggu sesuai durasi SFX Restart.
            if (AudioManager.Instance.buttonRestartSFX != null)
            {
                yield return new WaitForSecondsRealtime(
                    AudioManager.Instance.buttonRestartSFX.length
                );
            }
        }

        // Mengembalikan waktu permainan ke kondisi normal.
        Time.timeScale = 1f;

        // Memberi tanda agar permainan langsung masuk ke gameplay.
        GameplayManager.StartDirectlyAfterReload = true;

        // Memuat ulang scene yang sedang dimainkan.
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    // Menutup permainan ketika tombol Exit ditekan.
    public void ExitGame()
    {
        if (isProcessing)
            return;

        StartCoroutine(ExitGameProcess());
    }

    // Mengatur proses Exit agar SFX selesai dimainkan sebelum aplikasi ditutup.
    private IEnumerator ExitGameProcess()
    {
        isProcessing = true;

        Debug.Log("PEMAIN MEMILIH EXIT DARI LOSE PANEL!");

        // Memainkan efek suara tombol Exit.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayExitSound();

            // Menunggu sesuai durasi SFX Exit.
            if (AudioManager.Instance.buttonExitSFX != null)
            {
                yield return new WaitForSecondsRealtime(
                    AudioManager.Instance.buttonExitSFX.length
                );
            }
        }

        // Mengembalikan waktu permainan ke kondisi normal.
        Time.timeScale = 1f;

        // Menutup aplikasi.
        Application.Quit();

#if UNITY_EDITOR
        // Menghentikan Play Mode ketika dijalankan di Unity Editor.
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}