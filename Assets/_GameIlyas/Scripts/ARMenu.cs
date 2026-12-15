using UnityEngine;

public class ARMenu : MonoBehaviour
{
    [Header("Menu")]
    [SerializeField] private GameObject menuPanel;

    [Header("Tampil saat AR berjalan (joystick, tombol Lompat, Dance, Menu)")]
    [SerializeField] private GameObject[] controls;

    private bool menuVisible;

    private void Start()
    {
        ShowMenu(true);
    }

    private void Update()
    {
        // Escape: kembali ke menu (saat di menu tidak melakukan apa-apa)
        if (Input.GetKeyDown(KeyCode.Escape) && !menuVisible)
            ShowMenu(true);
    }

    // Tombol MULAI
    public void StartAR()
    {
        ShowMenu(false);
    }

    // Tombol MENU (pojok kiri atas)
    public void BackToMenu()
    {
        ShowMenu(true);
    }

    // Tombol KELUAR
    public void QuitApp()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ShowMenu(bool show)
    {
        menuVisible = show;

        if (menuPanel != null) menuPanel.SetActive(show);

        foreach (GameObject c in controls)
            if (c != null) c.SetActive(!show);
    }
}