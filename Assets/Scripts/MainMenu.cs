using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void StartGame()
    {
        SceneManager.LoadScene("LoadingScreen");
    }

    public void OpenOptions()
    {
        // Открой окно с настройками
        Debug.Log("Options menu opened");
    }

    public void OpenCredits()
    {
        // Открой окно с авторами
        Debug.Log("Credits opened");
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game");
        Application.Quit();
    }
}
