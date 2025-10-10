using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Panels (ноды меню)")]
    [Tooltip("Главное меню (кнопки Start, Options, Credits, Exit)")]
    public GameObject panelMain;

    [Tooltip("Панель с настройками (Options)")]
    public GameObject panelOptions;

    [Tooltip("Панель с авторами (Credits)")]
    public GameObject panelCredits;

    [Header("Scenes")]
    [Tooltip("Имя сцены загрузочного экрана (LoadingScreen)")]
    public string loadingSceneName = "LoadingScreen";

    [Tooltip("Имя игровой сцены (GameScene)")]
    public string gameSceneName = "GameScene";

    private Dictionary<string, GameObject> panels;
    public void OnOptionsClicked() => ShowPanel("options_root");

    public void OnCreditsClicked() => ShowPanel("credits_root");

    public void OnBackClicked() => ShowPanel("menu_root");

    public void OnExitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    void Awake()
    {
        // Собираем все панели в словарь для удобства
        panels = new Dictionary<string, GameObject>()
        {
            { "menu_root", panelMain },
            { "options_root", panelOptions },
            { "credits_root", panelCredits }
        };

        ShowPanel("menu_root"); // При запуске показываем главное меню
    }

    /// <summary>
    /// Показывает нужную панель, скрывая остальные.
    /// </summary>
    public void ShowPanel(string id)
    {
        foreach (var kvp in panels)
        {
            if (kvp.Value != null)
                kvp.Value.SetActive(kvp.Key == id);
        }
    }

    // === Методы для кнопок ===

    public void OnStartClicked()
    {
        if (!string.IsNullOrEmpty(loadingSceneName))
            SceneManager.LoadScene(loadingSceneName);
        else
            SceneManager.LoadScene(gameSceneName);
    }

    public void OnCreditsTap()
    {
        panelCredits.SetActive(false);
        panelMain.SetActive(true);
    }

}
