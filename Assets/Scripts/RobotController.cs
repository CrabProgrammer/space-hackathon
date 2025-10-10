using UnityEngine;

public class RobotController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveDistance = 1f; // Размер одного шага
    [SerializeField] private float moveSpeed = 5f; // Скорость перемещения
    [SerializeField] private float moveDelay = 0.5f; // Задержка между шагами

    [Header("Rotation Settings")]
    [SerializeField] private float rotationSpeed = 360f; // Скорость поворота

    [Header("Collision Detection")]
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private float checkRadius = 0.4f;
    [SerializeField] private float groundCheckDistance = 1f;

    [Header("Player Collision")]
    [SerializeField] private string playerTag = "Player"; // Тег игрока
    [SerializeField] private float reloadDelay = 1f; // Задержка перед перезагрузкой

    private bool hasKilledPlayer = false;

    // Состояние движения
    private enum MovementPhase { HorizontalMovement, Turning, VerticalMovement, Stuck }
    private MovementPhase currentPhase = MovementPhase.HorizontalMovement;

    private Vector3 initialDirection; // Направление к центру коридора
    private int stepsToCenter; // Количество шагов до центра
    private int stepsTaken = 0;

    private Vector3 targetPosition;
    private Vector3 startPosition;
    private Quaternion targetRotation;
    private bool isMoving = false;
    private bool isRotating = false;
    private float moveProgress = 0f;
    private float startY;
    private float nextMoveTime = 0f;

    private bool isActivated = false; // Робот активирован игроком

    // Кэш для Physics.Raycast - оптимизация
    private float lastGroundCheckTime = 0f;
    private const float groundCheckInterval = 0.15f; // Проверяем землю ~6-7 раз в секунду
    private bool cachedHasGround = true;

    public void Initialize(Vector3 direction, int steps)
    {
        initialDirection = direction;
        stepsToCenter = steps;
        targetRotation = transform.rotation;
        startY = transform.position.y;
        moveProgress = 1f;
        isActivated = false; // Робот не активирован при спавне
    }

    // Активировать робота (вызывается триггером)
    public void Activate()
    {
        if (!isActivated)
        {
            isActivated = true;
            nextMoveTime = Time.time + moveDelay;
        }
    }

    void Start()
    {
        targetPosition = transform.position;
        startPosition = transform.position;
        startY = transform.position.y;
        moveProgress = 1f;
    }

    void Update()
    {
        // Если робот не активирован, не двигаемся
        if (!isActivated)
        {
            return;
        }

        // Обработка поворота
        if (isRotating)
        {
            RotateToTarget();
            return;
        }

        // Обработка движения
        if (isMoving)
        {
            MoveToTarget();
            return;
        }

        // Проверка падения (оптимизирована: кэш с интервалом)
        if (Time.time - lastGroundCheckTime >= groundCheckInterval)
        {
            cachedHasGround = Physics.Raycast(transform.position, Vector3.down, groundCheckDistance);
            lastGroundCheckTime = Time.time;
        }

        if (!cachedHasGround)
        {
            // Робот упал, уничтожаем его
            Destroy(gameObject);
            return;
        }

        // Логика следующего шага
        if (Time.time >= nextMoveTime && !isMoving && !isRotating)
        {
            switch (currentPhase)
            {
                case MovementPhase.HorizontalMovement:
                    if (stepsTaken < stepsToCenter)
                    {
                        TryMoveInDirection(initialDirection);
                    }
                    else
                    {
                        // Достигли центра, поворачиваемся на юг
                        currentPhase = MovementPhase.Turning;
                        StartTurning(Vector3.back); // Юг = -Z
                    }
                    break;

                case MovementPhase.Turning:
                    // Поворот обрабатывается в RotateToTarget
                    break;

                case MovementPhase.VerticalMovement:
                    // Идём на юг пока не упадём или не упрёмся
                    TryMoveInDirection(Vector3.back);
                    break;

                case MovementPhase.Stuck:
                    // Робот застрял, уничтожаем его
                    Destroy(gameObject);
                    break;
            }
        }
    }

    void TryMoveInDirection(Vector3 direction)
    {
        // Проверяем, стоим ли мы на земле
        if (!Physics.Raycast(transform.position, Vector3.down, groundCheckDistance))
        {
            // В воздухе, не можем двигаться
            currentPhase = MovementPhase.Stuck;
            return;
        }

        // Вычисляем целевую позицию
        Vector3 potentialPosition = transform.position + direction * moveDistance;

        // Проверяем препятствие
        if (Physics.CheckSphere(potentialPosition, checkRadius, obstacleLayer))
        {
            // Упёрлись в препятствие
            currentPhase = MovementPhase.Stuck;
            return;
        }

        // Начинаем движение
        startPosition = transform.position;
        targetPosition = potentialPosition;
        moveProgress = 0f;
        isMoving = true;
        stepsTaken++;
    }

    void MoveToTarget()
    {
        float distance = moveSpeed * Time.deltaTime;
        float totalDistance = Vector3.Distance(startPosition, targetPosition);

        if (totalDistance > 0)
        {
            moveProgress += distance / totalDistance;
            moveProgress = Mathf.Clamp01(moveProgress);
        }

        Vector3 newPosition = Vector3.Lerp(startPosition, targetPosition, moveProgress);

        transform.position = newPosition;

        // Проверяем завершение движения
        if (moveProgress >= 1f)
        {
            transform.position = targetPosition;
            transform.position = new Vector3(transform.position.x, startY, transform.position.z);
            isMoving = false;
            nextMoveTime = Time.time + moveDelay;
        }
    }

    void StartTurning(Vector3 direction)
    {
        targetRotation = Quaternion.LookRotation(direction);

        // Если поворот незначительный, пропускаем фазу поворота
        if (Quaternion.Angle(transform.rotation, targetRotation) < 5f)
        {
            transform.rotation = targetRotation;
            currentPhase = MovementPhase.VerticalMovement;
            nextMoveTime = Time.time + moveDelay;
        }
        else
        {
            isRotating = true;
        }
    }

    void RotateToTarget()
    {
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

        if (Quaternion.Angle(transform.rotation, targetRotation) < 0.1f)
        {
            transform.rotation = targetRotation;
            isRotating = false;
            currentPhase = MovementPhase.VerticalMovement;
            nextMoveTime = Time.time + moveDelay;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        // Проверяем столкновение с игроком
        if (!hasKilledPlayer && collision.gameObject.CompareTag(playerTag))
        {
            hasKilledPlayer = true;
            Debug.Log("Игрок получил урон от робота!");
            StartCoroutine(ReloadSceneAfterDelay());
        }
    }

    void OnTriggerEnter(Collider other)
    {
        // Проверяем столкновение с игроком через триггер
        if (!hasKilledPlayer && other.CompareTag(playerTag))
        {
            hasKilledPlayer = true;
            Debug.Log("Игрок получил урон от робота!");
            // Включаем анимацию смерти у игрока
            Animator playerAnimator = other.GetComponentInChildren<Animator>();
            if (playerAnimator != null)
            {
                int isMovingHash = Animator.StringToHash("IsMoving");
                int isFallingHash = Animator.StringToHash("IsFalling");
                playerAnimator.SetBool(isMovingHash, false);
                playerAnimator.SetBool(isFallingHash, true);
            }

            StartCoroutine(ReloadSceneAfterDelay());
        }
    }

    private System.Collections.IEnumerator ReloadSceneAfterDelay()
    {
        // Ждём заданное время
        yield return new WaitForSeconds(reloadDelay);

        // Перезагружаем сцену
        UnityEngine.SceneManagement.Scene currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        UnityEngine.SceneManagement.SceneManager.LoadScene(currentScene.name);
    }

    void OnDrawGizmosSelected()
    {
        // Визуализация проверки препятствий
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, checkRadius);

        // Визуализация проверки земли
        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, Vector3.down * groundCheckDistance);
    }
}
