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

    [Header("Forward Jump Settings")]
    [SerializeField] private bool followPlayerForward = true; // Прыгать вперёд при движении игрока
    [SerializeField] [Range(0f, 1f)] private float forwardJumpAmount = 0.5f; // Насколько прыгает камера (0.5 = половина шага игрока)
    [SerializeField] private float forwardJumpSpeed = 10f; // Скорость прыжка камеры вперёд

    private Vector3 offset; // Смещение камеры, вычисляется автоматически при старте
    private float lastPlayerZ; // Последняя позиция игрока по Z
    private float targetCameraZ; // Целевая позиция камеры по Z

    void Start()
    {
        // Вычисляем смещение камеры относительно игрока при старте
        if (target != null)
        {
            offset = transform.position - target.position;
            lastPlayerZ = target.position.z;
        }

        targetCameraZ = transform.position.z;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Постоянное движение камеры вперёд
        targetCameraZ += autoMoveSpeed * Time.deltaTime;

        // Следование за игроком при движении вперёд
        if (followPlayerForward)
        {
            float playerZDelta = target.position.z - lastPlayerZ;
            if (Mathf.Abs(playerZDelta) > 0.01f)
            {
                // Прыгаем вперёд на долю от движения игрока
                targetCameraZ += playerZDelta * forwardJumpAmount;
                lastPlayerZ = target.position.z;
            }
        }

        // Плавно перемещаем камеру к целевой позиции по Z
        Vector3 currentPos = transform.position;
        currentPos.z = Mathf.Lerp(currentPos.z, targetCameraZ, forwardJumpSpeed * Time.deltaTime);

        if (followPlayerX)
        {
            // Плавно следуем за игроком по X (влево-вправо)
            currentPos.x = Mathf.Lerp(currentPos.x, target.position.x + offset.x, followSmoothX * Time.deltaTime);
        }

        transform.position = currentPos;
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
