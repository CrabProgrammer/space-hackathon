using UnityEngine;
using UnityEngine.SceneManagement;

public class CameraOutOfBoundsChecker : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Transform player;

    [Header("Settings")]
    [SerializeField] private float checkInterval = 0.2f; // Как часто проверять (секунды)
    [SerializeField] private float outOfBoundsDelay = 0.5f; // Задержка перед поражением (игрок должен быть вне экрана это время)
    [SerializeField] private float reloadDelay = 1f; // Задержка перед перезагрузкой сцены

    [Header("Viewport Bounds")]
    [SerializeField] private float marginX = 0.1f; // Допустимый запас по X (0.1 = 10% экрана за границей)
    [SerializeField] private float marginY = 0.1f; // Допустимый запас по Y

    private float outOfBoundsTimer = 0f;
    private bool isReloading = false;

    void Start()
    {
        // Находим камеру если не установлена
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        // Находим игрока если не установлен
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
        }

        // Запускаем корутину проверки
        StartCoroutine(CheckPlayerVisibilityRoutine());
    }

    /// <summary>
    /// Корутина для периодической проверки видимости игрока
    /// </summary>
    private System.Collections.IEnumerator CheckPlayerVisibilityRoutine()
    {
        WaitForSeconds wait = new WaitForSeconds(checkInterval);

        while (true)
        {
            yield return wait;

            if (mainCamera != null && player != null && !isReloading)
            {
                CheckPlayerVisibility();
            }
        }
    }

    /// <summary>
    /// Проверяет, виден ли игрок в viewport камеры
    /// </summary>
    private void CheckPlayerVisibility()
    {
        // Конвертируем позицию игрока в viewport координаты (0-1)
        Vector3 viewportPoint = mainCamera.WorldToViewportPoint(player.position);

        // Проверяем, находится ли игрок в пределах видимости с учётом запаса
        bool isVisible = viewportPoint.z > 0 && // Впереди камеры
                        viewportPoint.x >= -marginX &&
                        viewportPoint.x <= 1 + marginX &&
                        viewportPoint.y >= -marginY &&
                        viewportPoint.y <= 1 + marginY;

        if (!isVisible)
        {
            // Игрок вне экрана, увеличиваем таймер
            outOfBoundsTimer += checkInterval;

            // Если игрок был вне экрана достаточно долго - поражение
            if (outOfBoundsTimer >= outOfBoundsDelay)
            {
                OnPlayerOutOfBounds();
            }
        }
        else
        {
            // Игрок вернулся на экран, сбрасываем таймер
            outOfBoundsTimer = 0f;
        }
    }

    /// <summary>
    /// Вызывается когда игрок вышел за границы камеры
    /// </summary>
    private void OnPlayerOutOfBounds()
    {
        if (isReloading) return;

        isReloading = true;
        Debug.Log("Игрок получил урон от выхода за границы камеры!");
        StartCoroutine(ReloadSceneAfterDelay());
    }

    /// <summary>
    /// Корутина для перезагрузки сцены с задержкой
    /// </summary>
    private System.Collections.IEnumerator ReloadSceneAfterDelay()
    {
        yield return new WaitForSeconds(reloadDelay);

        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    // Визуализация в редакторе
    void OnDrawGizmos()
    {
        if (mainCamera == null || player == null) return;

        Vector3 viewportPoint = mainCamera.WorldToViewportPoint(player.position);

        // Рисуем границы viewport
        Gizmos.color = Color.yellow;

        // Преобразуем viewport границы в мировые координаты (примерно)
        Vector3 bottomLeft = mainCamera.ViewportToWorldPoint(new Vector3(0, 0, 10));
        Vector3 bottomRight = mainCamera.ViewportToWorldPoint(new Vector3(1, 0, 10));
        Vector3 topLeft = mainCamera.ViewportToWorldPoint(new Vector3(0, 1, 10));
        Vector3 topRight = mainCamera.ViewportToWorldPoint(new Vector3(1, 1, 10));

        Gizmos.DrawLine(bottomLeft, bottomRight);
        Gizmos.DrawLine(bottomRight, topRight);
        Gizmos.DrawLine(topRight, topLeft);
        Gizmos.DrawLine(topLeft, bottomLeft);

        // Рисуем индикатор видимости игрока
        bool isVisible = viewportPoint.z > 0 &&
                        viewportPoint.x >= -marginX &&
                        viewportPoint.x <= 1 + marginX &&
                        viewportPoint.y >= -marginY &&
                        viewportPoint.y <= 1 + marginY;

        Gizmos.color = isVisible ? Color.green : Color.red;
        Gizmos.DrawWireSphere(player.position, 0.5f);
    }
}
