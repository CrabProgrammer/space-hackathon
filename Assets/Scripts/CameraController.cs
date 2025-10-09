using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target; // Ссылка на игрока

    [Header("Camera Movement")]
    [SerializeField] private float autoMoveSpeed = 1f; // Постоянная скорость движения камеры вперёд

    [Header("Follow Settings")]
    [SerializeField] private float followSmoothX = 5f; // Скорость следования за игроком по X (влево-вправо)
    [SerializeField] private bool followPlayerX = true; // Следовать за игроком по X
    [SerializeField] private bool followPlayerZ = false; // Следовать за игроком по Z (обычно false для Crossy Road)

    private Vector3 offset; // Смещение камеры, вычисляется автоматически при старте
    private Vector3 velocity = Vector3.zero;

    void Start()
    {
        // Вычисляем смещение камеры относительно игрока при старте
        if (target != null)
        {
            offset = transform.position - target.position;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Постоянное движение камеры вперёд
        transform.position += Vector3.forward * autoMoveSpeed * Time.deltaTime;

        // Следование за игроком
        Vector3 currentPos = transform.position;
        Vector3 targetPos = currentPos;

        if (followPlayerX)
        {
            // Плавно следуем за игроком по X (влево-вправо)
            targetPos.x = Mathf.Lerp(currentPos.x, target.position.x + offset.x, followSmoothX * Time.deltaTime);
        }

        if (followPlayerZ)
        {
            // Опционально: следуем за игроком по Z (обычно отключено)
            targetPos.z = target.position.z + offset.z;
        }

        transform.position = targetPos;
    }

    // Установить цель для камеры
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    // Установить скорость автоматического движения
    public void SetAutoMoveSpeed(float speed)
    {
        autoMoveSpeed = speed;
    }

    // Получить текущую позицию Z камеры (полезно для проверки границ)
    public float GetCameraZ()
    {
        return transform.position.z;
    }
}
