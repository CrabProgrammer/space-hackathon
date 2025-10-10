using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;

public class PauseUIController : MonoBehaviour
{
    [Header("Roots")]
    public GameObject panelRoot;     // окно паузы (панель с кнопками)
    public GameObject optionsRoot;   // подменю Options (можно оставить пустым)
    public GameObject deathRoot;     // окно смерти (death_window)

    [Header("Buttons")]
    public Button openUIButton;      // твоя кнопка, что открывает паузу
    public Button continue_btn;
    public Button restart_btn;
    public Button options_btn;
    public Button exit_btn;
    public Button back_btn;

    [Header("Scenes")]
    public string mainMenuScene = "MainMenu";     // куда уйдём по Exit
    public string loadingScene = "";             // если хочешь грузить через LoadingScreen (иначе оставь пустым)

    [Header("SFX (опционально)")]
    public AudioClip click; // звук клика (если пусто, AudioManager возьмёт дефолт)

    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    private InputAction pauseAction;
    private bool inputBlockedThisFrame;


    public bool IsPaused { get; private set; }
    public void __TestLog() { Debug.Log("[PauseUI] click"); }
    void Awake()
    {
        // Стартовое состояние
        if (panelRoot) panelRoot.SetActive(false);
        if (optionsRoot) optionsRoot.SetActive(false);
        if (deathRoot) deathRoot.SetActive(false);
        if (back_btn) back_btn.onClick.AddListener(CloseOptions);

        // Привязка кнопок
        if (openUIButton) openUIButton.onClick.AddListener(OpenPause);

        if (continue_btn) continue_btn.onClick.AddListener(Resume);
        if (restart_btn) restart_btn.onClick.AddListener(Restart);
        if (options_btn) options_btn.onClick.AddListener(ToggleOptions);
        if (exit_btn) exit_btn.onClick.AddListener(ExitToMainMenu);
    }

    void OnEnable()
    {
        // Настройка Input System для кнопки Escape/Pause
        if (inputActions != null)
        {
            // Пытаемся найти действие "Pause" или "Cancel" в UI action map
            var uiActionMap = inputActions.FindActionMap("UI");
            if (uiActionMap != null)
            {
                pauseAction = uiActionMap.FindAction("Cancel");
                if (pauseAction == null)
                {
                    // Если нет Cancel, пробуем найти Pause
                    pauseAction = uiActionMap.FindAction("Pause");
                }
            }

            // Если не нашли в UI, создадим простую проверку через Keyboard
            if (pauseAction == null)
            {
                pauseAction = new InputAction("Pause", binding: "<Keyboard>/escape");
                pauseAction.AddBinding("<Keyboard>/pause");
            }

            pauseAction.Enable();
            pauseAction.performed += OnPausePerformed;
        }
    }

    void OnDisable()
    {
        if (pauseAction != null)
        {
            pauseAction.performed -= OnPausePerformed;
            pauseAction.Disable();
        }
    }
    public void CloseOptions()
    {
        if (!optionsRoot) return;

        // Закрываем окно опций
        optionsRoot.SetActive(false);

        // Показываем меню паузы обратно
        if (panelRoot) panelRoot.SetActive(true);

        // Проигрываем звук клика, если нужно
        if (AudioManager.Instance)
            AudioManager.Instance.PlayUiClick(click);
    }
    private void OnPausePerformed(InputAction.CallbackContext context)
    {
        if (!IsPaused)
        {
            OpenPause();
        }
        else if (optionsRoot && optionsRoot.activeSelf)
        {
            CloseOptions(); // вместо ToggleOptions()
        }
        else
        {
            Resume();
        }
    }

    // ---------- API ----------
    public void OpenPause()
    {
        // Если уже стоит пауза — повторное нажатие снимает её
        if (IsPaused)
        {
            Resume();
            return;
        }

        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = false; // чтобы клики звучали

        if (panelRoot) panelRoot.SetActive(true);
        if (optionsRoot) optionsRoot.SetActive(false);
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;

        if (panelRoot) panelRoot.SetActive(false);
        if (optionsRoot) optionsRoot.SetActive(false);

        Time.timeScale = 1f;

        // Блокируем игровой ввод на один кадр
        StartCoroutine(BlockInputForOneFrame());

        IEnumerator BlockInputForOneFrame()
        {
            inputBlockedThisFrame = true;
            yield return null; // ждём один кадр после снятия паузы
            inputBlockedThisFrame = false;
        }
    }
    public bool IsInputBlocked()
    {
        return inputBlockedThisFrame || IsPaused;
    }

    /// <summary>
    /// Показывает окно смерти вместо перезагрузки сцены
    /// </summary>
    public void ShowDeathWindow()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = false; // чтобы звуки UI работали

        // Скрываем окна паузы и опций
        if (panelRoot) panelRoot.SetActive(false);
        if (optionsRoot) optionsRoot.SetActive(false);

        // Показываем окно смерти
        if (deathRoot) deathRoot.SetActive(true);
    }

    public void ToggleOptions()
    {
        if (!optionsRoot) return;
        bool show = !optionsRoot.activeSelf;
        optionsRoot.SetActive(show);
        if (panelRoot) panelRoot.SetActive(!show);
    }

    public void Restart()
    {
        // чтобы звук не обрубился — звук → следующий кадр → загрузка
        ClickThen(() =>
        {
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(loadingScene))
            {
                // через сцену загрузки
                SceneManager.LoadScene(loadingScene);
                // если используешь свой Loader — замени на Loader.Load(SceneManager.GetActiveScene().name);
            }
            else
            {
                // мгновенный рестарт текущей сцены
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        });
    }

    public void ExitToMainMenu()
    {
        ClickThen(() =>
        {
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(loadingScene))
            {
                SceneManager.LoadScene(loadingScene);
                // или Loader.Load(mainMenuScene);
            }
            else
            {
                SceneManager.LoadScene(mainMenuScene);
            }
        });
    }

    // ---------- утилита: играет клик и выполняет действие на следующий кадр ----------
    void ClickThen(System.Action action)
    {
        if (AudioManager.Instance)
            AudioManager.Instance.PlayUiClick(click);
        StartCoroutine(InvokeNextFrame(action));
    }

    IEnumerator InvokeNextFrame(System.Action action)
    {
        yield return null; // дать звуку стартануть
        action?.Invoke();
    }
}
