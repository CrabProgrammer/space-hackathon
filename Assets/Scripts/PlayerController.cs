using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class PlayerController : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioClip stepSound;  // звук шага
    [SerializeField] private float stepVolume = 1f; // громкость (0–1)
    [SerializeField] private AudioClip deathSound;   // звук смерти
    [SerializeField] private float deathVolume = 1f; // громкость

    [Header("Movement Settings")]
    [SerializeField] private float moveDistance = 1f; // Размер одного блока
    [SerializeField] private float moveSpeed = 10f; // Скорость перемещения

    [Header("Rotation Settings")]
    [SerializeField] private bool rotateOnMove = true; // Поворачивать персонажа при движении
    [SerializeField] private float rotationSpeed = 720f; // Скорость поворота (градусов в секунду)
    [SerializeField] private bool rotateBeforeMove = true; // Сначала повернуться, потом двигаться

    [Header("Jump Settings")]
    [SerializeField] private bool jumpOnMove = true; // Подпрыгивать при движении
    [SerializeField] private float jumpHeight = 0.3f; // Высота прыжка
    [SerializeField] private AnimationCurve jumpCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // Кривая прыжка

    [Header("Collision Detection")]
    [SerializeField] private LayerMask obstacleLayer; // Слой для стен/препятствий
    [SerializeField] private float checkRadius = 0.4f; // Радиус проверки препятствий
    [SerializeField] private float groundCheckDistance = 1f; // Расстояние проверки земли вниз
    [SerializeField] private float fallThreshold = -5f; // На какой высоте считаем что упали
    [SerializeField] private float reloadDelay = 1f; // Задержка перед перезагрузкой (секунды)

    [Header("Swipe Settings")]
    [SerializeField] private float minSwipeDistance = 50f; // Минимальное расстояние для распознавания свайпа (в пикселях)

    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    // [ANIM] --- ссылки и хэши аниматора
    [Header("Animation")]
    [SerializeField] private Animator animator;
    private int isMovingHash;
    private int isFallingHash;

    private InputAction moveAction;
    private Vector3 targetPosition;
    private Vector3 startPosition;
    private Quaternion targetRotation;
    private bool isMoving = false;
    private bool isRotating = false;
    private Vector2 lastMoveInput;
    private float moveProgress = 0f; // Прогресс движения от 0 до 1
    private float startY; // Начальная высота
    private bool isFalling = false; // Флаг падения

    // Для обработки свайпов
    private Vector2 startTouchPosition;
    private bool isSwiping = false;

    private PauseUIController pauseController;

    // Кэш для Physics.Raycast результатов - оптимизация
    private float lastGroundCheckTime = 0f;
    private const float groundCheckInterval = 0.1f; // Проверяем землю 10 раз в секунду вместо каждого кадра
    private bool cachedHasGround = true;

    // [ANIM] Инициализация аниматора и хэшей
    void Awake()
    {
        if (!animator) animator = GetComponentInChildren<Animator>();
        isMovingHash = Animator.StringToHash("IsMoving");
        isFallingHash = Animator.StringToHash("IsFalling");
    }

    void OnEnable()
    {
        // Включаем Enhanced Touch
        EnhancedTouchSupport.Enable();

        // Получаем действие Move из Input Actions
        if (inputActions != null)
        {
            moveAction = inputActions.FindActionMap("Player").FindAction("Move");
            moveAction.Enable();
            moveAction.performed += OnMovePerformed;
        }
    }

    void OnDisable()
    {
        // Отключаем Enhanced Touch
        EnhancedTouchSupport.Disable();

        // Отписываемся от событий
        if (moveAction != null)
        {
            moveAction.performed -= OnMovePerformed;
            moveAction.Disable();
        }
    }

    void Start()
    {
        pauseController = FindFirstObjectByType<PauseUIController>();
        targetPosition = transform.position;
        startPosition = transform.position;
        targetRotation = transform.rotation;
        startY = transform.position.y;
        moveProgress = 1f; // Ensure no jump animation on start
    }

    void Update()
    {
        if (pauseController != null && pauseController.IsInputBlocked())
            return;

        HandleTouchInput();

        if (isRotating)
        {
            RotateToTarget();
        }
        else if (isMoving)
        {
            MoveToTarget();
        }

        // Всегда проверяем, не упали ли мы (даже во время движения)
        CheckForFall();
    }

    // Обработка клавиатурного ввода через Input System
    private void OnMovePerformed(InputAction.CallbackContext context)
    {
        if (isMoving) return;

        Vector2 input = context.ReadValue<Vector2>();

        // Определяем дискретное направление (одно движение за нажатие)
        if (Mathf.Abs(input.x) > Mathf.Abs(input.y))
        {
            // Горизонтальное движение
            if (input.x > 0.5f)
                MovePlayer(Vector3.right);
            else if (input.x < -0.5f)
                MovePlayer(Vector3.left);
        }
        else
        {
            // Вертикальное движение
            if (input.y > 0.5f)
                MovePlayer(Vector3.forward);
            else if (input.y < -0.5f)
                MovePlayer(Vector3.back);
        }
    }

    // Обработка свайпов на мобильных устройствах
    void HandleTouchInput()
    {
        if (isMoving) return;

        // Используем Enhanced Touch API
        if (Touch.activeTouches.Count > 0)
        {
            Touch touch = Touch.activeTouches[0];

            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                startTouchPosition = touch.screenPosition;
                isSwiping = true;
            }
            else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended && isSwiping)
            {
                Vector2 endTouchPosition = touch.screenPosition;
                DetectSwipe(endTouchPosition);
                isSwiping = false;
            }
        }
        }

    void DetectSwipe(Vector2 endPosition)
    {
        Vector2 swipeDelta = endPosition - startTouchPosition;

        // Если свайп короткий - это тап, двигаем вперёд
        if (swipeDelta.magnitude < minSwipeDistance)
        {
            MovePlayer(Vector3.forward);
            return;
        }

        // Нормализуем направление
        swipeDelta.Normalize();

        // Определяем направление свайпа
        if (Mathf.Abs(swipeDelta.x) > Mathf.Abs(swipeDelta.y))
        {
            // Горизонтальный свайп
            if (swipeDelta.x > 0)
                MovePlayer(Vector3.right);
            else
                MovePlayer(Vector3.left);
        }
        else
        {
            // Вертикальный свайп
            if (swipeDelta.y > 0)
                MovePlayer(Vector3.forward);
            else
                MovePlayer(Vector3.back);
        }
    }

    void MovePlayer(Vector3 direction)
    {
        if (isMoving || isRotating) return;

        // Проверяем, есть ли земля ПОД ТЕКУЩЕЙ позицией игрока
        if (!Physics.Raycast(transform.position, Vector3.down, groundCheckDistance))
        {
            Debug.Log("Движение заблокировано: персонаж в воздухе");
            return; // Не двигаемся, если уже в воздухе
        }

        // Вычисляем новую целевую позицию
        Vector3 potentialPosition = transform.position + direction * moveDistance;

        // Проверяем, нет ли препятствия в целевой позиции
        if (Physics.CheckSphere(potentialPosition, checkRadius, obstacleLayer))
        {
            return; // Не двигаемся, если есть препятствие
        }

        if (AudioManager.Instance && stepSound)
        {
            AudioManager.Instance.uiSfxSource.PlayOneShot(stepSound, stepVolume);
        }
        // Сохраняем начальную позицию и сбрасываем прогресс
        startPosition = transform.position;
        moveProgress = 0f;
        targetPosition = potentialPosition;

        // Устанавливаем целевой поворот в направлении движения
        if (rotateOnMove && direction != Vector3.zero)
        {
            targetRotation = Quaternion.LookRotation(direction);

            // Если нужно сначала повернуться, запускаем поворот
            if (rotateBeforeMove && Quaternion.Angle(transform.rotation, targetRotation) > 1f)
            {
                isRotating = true;
                return;
            }
        }

        // Сразу начинаем движение
        isMoving = true;

        // [ANIM] Включаем «идём»
        if (animator) animator.SetBool(isMovingHash, true);
    }

    void RotateToTarget()
    {
        // Плавно поворачиваем игрока к целевому направлению на месте
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

        // Проверяем, завершён ли поворот
        if (Quaternion.Angle(transform.rotation, targetRotation) < 0.1f)
        {
            transform.rotation = targetRotation;
            isRotating = false;

            // Обновляем начальную позицию перед началом движения
            startPosition = transform.position;
            moveProgress = 0f;

            isMoving = true; // Начинаем движение после завершения поворота

            // [ANIM] Включаем «идём» после доворота
            if (animator) animator.SetBool(isMovingHash, true);
        }
    }

    void MoveToTarget()
    {
        // Вычисляем расстояние для текущего кадра
        float distance = moveSpeed * Time.deltaTime;
        float totalDistance = Vector3.Distance(startPosition, targetPosition);

        // Обновляем прогресс движения
        if (totalDistance > 0)
        {
            moveProgress += distance / totalDistance;
            moveProgress = Mathf.Clamp01(moveProgress);
        }

        // Плавно перемещаем игрока к целевой позиции
        Vector3 newPosition = Vector3.Lerp(startPosition, targetPosition, moveProgress);

        // Добавляем прыжок
        if (jumpOnMove)
        {
            float jumpOffset = jumpCurve.Evaluate(moveProgress) * jumpHeight;
            newPosition.y = startY + jumpOffset;
        }

        transform.position = newPosition;

        // Если rotateBeforeMove выключен, поворачиваем во время движения
        if (rotateOnMove && !rotateBeforeMove)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // Проверяем, достигли ли мы цели
        if (moveProgress >= 1f)
        {
            transform.position = targetPosition;
            transform.position = new Vector3(transform.position.x, startY, transform.position.z);
            isMoving = false;

            // [ANIM] Остановились — выключаем «идём»
            if (animator) animator.SetBool(isMovingHash, false);
        }
    }

    // Проверка падения (оптимизирована: кэшированные проверки земли)
    void CheckForFall()
    {
        if (isFalling) return; // Уже падаем, не проверяем снова

        // Обновляем кэш земли с интервалом, а не каждый кадр
        if (Time.time - lastGroundCheckTime >= groundCheckInterval)
        {
            cachedHasGround = Physics.Raycast(transform.position, Vector3.down, groundCheckDistance);
            lastGroundCheckTime = Time.time;
        }

        // Если нет земли или упали ниже порога - запускаем процесс перезагрузки
        if (!cachedHasGround || transform.position.y < fallThreshold)
        {
            Debug.Log("Игрок получил урон от падения!");

            if (AudioManager.Instance && deathSound)
            {
                AudioManager.Instance.uiSfxSource.PlayOneShot(deathSound, deathVolume);
            }

            isFalling = true;

            // [ANIM] Включаем анимацию падения и гарантированно выключаем «идём»
            if (animator)
            {
                animator.SetBool(isMovingHash, false);
                animator.SetBool(isFallingHash, true);
            }

            StartCoroutine(ShowDeathWindowAfterDelay());
        }
    }

    // Корутина для показа окна смерти с задержкой
    System.Collections.IEnumerator ShowDeathWindowAfterDelay()
    {
        // Ждём заданное время (для проигрывания анимации)
        yield return new WaitForSeconds(reloadDelay);

        // Показываем окно смерти
        if (pauseController != null)
        {
            pauseController.ShowDeathWindow();
        }
    }

    // Опциональный метод для проверки границ
    public void SetBounds(float minX, float maxX, float minZ, float maxZ)
    {
        Vector3 clampedPosition = transform.position;
        clampedPosition.x = Mathf.Clamp(clampedPosition.x, minX, maxX);
        clampedPosition.z = Mathf.Clamp(clampedPosition.z, minZ, maxZ);
        transform.position = clampedPosition;
        targetPosition = clampedPosition;
    }

    // Визуализация проверок в редакторе
    void OnDrawGizmosSelected()
    {
        // Рисуем сферу проверки препятствий
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, checkRadius);

        // Рисуем луч проверки земли
        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, Vector3.down * groundCheckDistance);
    }


}
