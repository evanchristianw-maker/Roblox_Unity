
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    public void OpenAquaFrenzy()
    {
        SceneManager.LoadScene("AquaFrenzy");
    }

    public void OpenAstroDodge()
    {
        SceneManager.LoadScene("AstroDodge");
    }

    public void OpenBilliard()
    {
        SceneManager.LoadScene("Billiard2D");
    }

    public void OpenStreetBasketball()
    {
        SceneManager.LoadScene("StreetBasketball23");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
