using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class LoadingScreen : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Имя сцены, которую грузим. Оставь пустым, чтобы грузить GameScene.")]
    public string sceneToLoad = "GameScene"; // можно задать в инспекторе

    [Header("UI")]
    public Slider progressBar;    // Прогресс-бар (Slider)
    public TMP_Text percentText;  // Текст процентов: "0%..100%"
    public TMP_Text dotsText;     // "Загрузка..." с бегущими точками (опционально)

    [Header("Feel")]
    public float minShowTime = 0.8f; // Чтобы экран не мигал на быстрых загрузках
    public float smoothSpeed = 6f;   // Плавность роста процентов

    void Start()
    {
        if (string.IsNullOrEmpty(sceneToLoad))
            sceneToLoad = "GameScene";

        if (dotsText) StartCoroutine(AnimateDots());
        StartCoroutine(LoadAsync(sceneToLoad));
    }

    IEnumerator LoadAsync(string targetScene)
    {
        float startTime = Time.time;

        AsyncOperation operation = SceneManager.LoadSceneAsync(targetScene);
        operation.allowSceneActivation = false;

        float uiProgress = 0f; // То, что показываем (сглажено)
        while (!operation.isDone)
        {
            // operation.progress 0..0.9 до активации
            float real = Mathf.Clamp01(operation.progress / 0.9f);

            // Плавное подтягивание UI к реальному прогрессу
            uiProgress = Mathf.Lerp(uiProgress, real, Time.deltaTime * smoothSpeed);

            // Обновляем UI
            if (progressBar) progressBar.value = uiProgress;
            if (percentText) percentText.text = Mathf.Clamp(Mathf.RoundToInt(uiProgress * 100f), 0, 99) + "%";

            // Когда всё загружено
            if (real >= 0.999f)
            {
                // Красиво дотягиваем до 100%
                while (uiProgress < 0.999f)
                {
                    uiProgress = Mathf.Lerp(uiProgress, 1f, Time.deltaTime * smoothSpeed);
                    if (progressBar) progressBar.value = uiProgress;
                    if (percentText) percentText.text = Mathf.RoundToInt(uiProgress * 100f) + "%";
                    yield return null;
                }

                // Минимальное время показа
                float elapsed = Time.time - startTime;
                if (elapsed < minShowTime)
                    yield return new WaitForSeconds(minShowTime - elapsed);

                if (progressBar) progressBar.value = 1f;
                if (percentText) percentText.text = "100%";

                operation.allowSceneActivation = true; // Входим в целевую сцену
            }

            yield return null;
        }
    }

    IEnumerator AnimateDots()
    {
        string baseText = "LOADING";
        int i = 0;
        while (true)
        {
            dotsText.text = baseText + new string('.', i % 4); // 0..3 точки
            i++;
            yield return new WaitForSeconds(0.25f);
        }
    }
}
