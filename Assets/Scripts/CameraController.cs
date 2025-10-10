using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target; // Ссылка на игрока

    [Header("Auto Movement")]
    [SerializeField] private bool autoMoveForward = true; // Автоматическое движение вперёд
    [SerializeField] private float autoMoveSpeed = 1f; // Постоянная скорость движения камеры вперёд

    [Header("Follow Settings")]
    [SerializeField] private bool followPlayerX = true; // Следовать за игроком по X (влево-вправо)
    [SerializeField] private bool followPlayerZ = true; // Следовать за игроком по Z (вперёд-назад)
    [SerializeField] private bool followPlayerY = false; // Следовать за игроком по Y (вверх-вниз)

    [Header("Smooth Settings")]
    [SerializeField] private bool useSmoothFollowX = false; // Плавное следование по X
    [SerializeField] private float smoothSpeedX = 10f; // Скорость сглаживания по X

    private Vector3 offset; // Смещение камеры, вычисляется автоматически при старте
    private float baseAutoMoveZ; // Базовая позиция для автоматического движения

    void Start()
    {
        // Вычисляем и сохраняем смещение камеры относительно игрока при старте
        if (target != null)
        {
            offset = transform.position - target.position;
            baseAutoMoveZ = transform.position.z;
            Debug.Log($"CameraController: Начальное смещение камеры = {offset}");
        }
        else
        {
            Debug.LogWarning("CameraController: Цель (игрок) не установлена!");
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Автоматическое движение вперёд
        if (autoMoveForward)
        {
            baseAutoMoveZ += autoMoveSpeed * Time.deltaTime;
        }

        // Вычисляем желаемую позицию камеры
        Vector3 newPosition = transform.position;

        // Следование по X (влево-вправо)
        if (followPlayerX)
        {
            float desiredX = target.position.x + offset.x;

            if (useSmoothFollowX)
            {
                newPosition.x = Mathf.Lerp(transform.position.x, desiredX, smoothSpeedX * Time.deltaTime);
            }
            else
            {
                newPosition.x = desiredX;
            }
        }

        // Следование по Y (вверх-вниз)
        if (followPlayerY)
        {
            newPosition.y = target.position.y + offset.y;
        }

        // Следование по Z (вперёд-назад)
        if (followPlayerZ)
        {
            // Камера следует за игроком, НО не медленнее чем автоматическое движение
            float playerDesiredZ = target.position.z + offset.z;
            float autoDesiredZ = baseAutoMoveZ;

            // Берём максимум из двух - либо следуем за игроком, либо движемся автоматически
            newPosition.z = Mathf.Max(playerDesiredZ, autoDesiredZ);

            // Обновляем базовую позицию, чтобы она не отставала от игрока
            if (playerDesiredZ > autoDesiredZ)
            {
                baseAutoMoveZ = playerDesiredZ;
            }
        }
        else if (autoMoveForward)
        {
            // Если не следуем за игроком по Z, просто движемся автоматически
            newPosition.z = baseAutoMoveZ;
        }

        transform.position = newPosition;
    }

    // Установить цель для камеры
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target != null)
        {
            offset = transform.position - target.position;
        }
    }

    // Установить смещение вручную
    public void SetOffset(Vector3 newOffset)
    {
        offset = newOffset;
    }

    // Получить текущее смещение
    public Vector3 GetOffset()
    {
        return offset;
    }

    // Установить скорость автоматического движения
    public void SetAutoMoveSpeed(float speed)
    {
        autoMoveSpeed = speed;
    }

    // Получить текущую позицию Z камеры
    public float GetCameraZ()
    {
        return transform.position.z;
    }
}
