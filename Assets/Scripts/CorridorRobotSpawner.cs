using UnityEngine;
using System.Collections.Generic;

public class CorridorRobotSpawner : MonoBehaviour
{
    [Header("Corridor Settings")]
    [SerializeField] private int corridorWidth = 9; // Ширина коридора в клетках
    [SerializeField] private int corridorLength = 8; // Длина коридора в клетках
    [SerializeField] private float cellSize = 1f; // Размер одной клетки

    [Header("Robot Settings")]
    [SerializeField] private GameObject robotPrefab;
    [SerializeField] private int minRobots = 2; // Минимальное количество роботов
    [SerializeField] [Range(0f, 1f)] private float robotSpawnChance = 0.3f; // Вероятность спавна робота в ряду
    [SerializeField] private Vector3 robotOffset = Vector3.zero; // Смещение роботов от стены
    [SerializeField] private int minStepsToCenter = 1; // Минимум шагов к центру
    [SerializeField] private int maxStepsToCenter = 4; // Максимум шагов к центру

    [Header("Spawn Positions")]
    [SerializeField] private bool spawnOnLeftSide = true;
    [SerializeField] private bool spawnOnRightSide = true;

    [Header("Activation Trigger")]
    [SerializeField] private bool createActivationTrigger = true; // Создавать триггер активации
    [SerializeField] private float triggerZOffset = -2f; // Смещение триггера по Z от начала коридора
    [SerializeField] private Vector3 triggerSize = new Vector3(9f, 3f, 1f); // Размер триггера

    [Header("Debug")]
    [SerializeField] private bool spawnOnStart = true; // Спавнить при старте
    [SerializeField] private bool clearOnSpawn = true; // Очистить старых роботов перед спавном

    private List<GameObject> spawnedRobots = new List<GameObject>();
    private GameObject activationTrigger;

    void Start()
    {
        if (spawnOnStart)
        {
            SpawnRobots();
        }
    }

    [ContextMenu("Spawn Robots")]
    public void SpawnRobots()
    {
        if (robotPrefab == null)
        {
            Debug.LogWarning("Robot Prefab не установлен!");
            return;
        }

        if (clearOnSpawn)
        {
            ClearRobots();
        }

        // Вычисляем начальную позицию (центр коридора)
        Vector3 startPos = transform.position;
        float halfWidth = (corridorWidth - 1) * cellSize * 0.5f;
        float halfLength = (corridorLength - 1) * cellSize * 0.5f;

        // Используем HashSet для гарантированной уникальности рядов
        HashSet<int> usedRows = new HashSet<int>();
        List<(int row, int side)> robotPositions = new List<(int, int)>();

        // Проходим по каждому ряду (по длине коридора)
        for (int row = 0; row < corridorLength; row++)
        {
            // Случайно решаем, будет ли робот в этом ряду
            if (Random.value <= robotSpawnChance)
            {
                // Определяем доступные стороны
                List<int> availableSides = new List<int>();
                if (spawnOnLeftSide) availableSides.Add(0);
                if (spawnOnRightSide) availableSides.Add(1);

                if (availableSides.Count > 0)
                {
                    // Случайно выбираем сторону: 0 = лево, 1 = право
                    int side = availableSides[Random.Range(0, availableSides.Count)];
                    robotPositions.Add((row, side));
                    usedRows.Add(row);
                }
            }
        }

        // Гарантируем минимальное количество роботов
        while (robotPositions.Count < minRobots && robotPositions.Count < corridorLength)
        {
            // Находим ряды без роботов
            List<int> emptyRows = new List<int>();
            for (int row = 0; row < corridorLength; row++)
            {
                if (!usedRows.Contains(row))
                {
                    emptyRows.Add(row);
                }
            }

            if (emptyRows.Count == 0) break;

            // Выбираем случайный пустой ряд и добавляем робота
            int randomRow = emptyRows[Random.Range(0, emptyRows.Count)];

            List<int> availableSides = new List<int>();
            if (spawnOnLeftSide) availableSides.Add(0);
            if (spawnOnRightSide) availableSides.Add(1);

            if (availableSides.Count > 0)
            {
                int side = availableSides[Random.Range(0, availableSides.Count)];
                robotPositions.Add((randomRow, side));
                usedRows.Add(randomRow);
            }
        }

        // Спавним роботов
        foreach (var (row, side) in robotPositions)
        {
            float xPos = side == 0 ? -halfWidth - cellSize : halfWidth + cellSize;
            float zPos = -halfLength + row * cellSize;
            Vector3 pos = startPos + new Vector3(xPos, 0, zPos) + robotOffset;

            // Поворот: левая сторона смотрит вправо (90°), правая сторона смотрит влево (-90°)
            Quaternion rotation = side == 0 ? Quaternion.Euler(0, 90, 0) : Quaternion.Euler(0, -90, 0);

            // Направление движения
            Vector3 moveDirection = side == 0 ? Vector3.right : Vector3.left;

            // Случайное количество шагов к центру
            int targetSteps = Random.Range(minStepsToCenter, maxStepsToCenter + 1);

            SpawnRobot(pos, rotation, moveDirection, targetSteps);
        }

        Debug.Log($"Заспавнено {spawnedRobots.Count} роботов");

        // Создаём триггер активации
        if (createActivationTrigger)
        {
            CreateActivationTrigger();
        }
    }

    private void SpawnRobot(Vector3 position, Quaternion rotation, Vector3 direction, int steps)
    {
        GameObject robot = Instantiate(robotPrefab, position, rotation, transform);
        spawnedRobots.Add(robot);

        // Настраиваем контроллер робота
        RobotController robotController = robot.GetComponent<RobotController>();
        if (robotController != null)
        {
            robotController.Initialize(direction, steps);
        }

        Debug.Log($"Робот заспавнился на позиции {position} с {steps} шагами к центру, направление: {direction}");
    }

    private void CreateActivationTrigger()
    {
        // Удаляем старый триггер если есть
        if (activationTrigger != null)
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
                Destroy(activationTrigger);
            else
                DestroyImmediate(activationTrigger);
#else
            Destroy(activationTrigger);
#endif
        }

        // Создаём новый триггер
        activationTrigger = new GameObject("RobotActivationTrigger");
        activationTrigger.transform.SetParent(transform);

        Vector3 startPos = transform.position;
        float halfLength = (corridorLength - 1) * cellSize * 0.5f;

        // Позиция триггера - перед началом коридора
        Vector3 triggerPosition = startPos + new Vector3(0, triggerSize.y / 2f, -halfLength + triggerZOffset);
        activationTrigger.transform.position = triggerPosition;

        // Добавляем BoxCollider как триггер
        BoxCollider triggerCollider = activationTrigger.AddComponent<BoxCollider>();
        triggerCollider.isTrigger = true;
        triggerCollider.size = triggerSize;

        // Добавляем скрипт активации
        activationTrigger.AddComponent<RobotActivationTrigger>();

        Debug.Log($"Создан триггер активации роботов на позиции {triggerPosition}");
    }

    [ContextMenu("Clear Robots")]
    public void ClearRobots()
    {
        foreach (GameObject robot in spawnedRobots)
        {
            if (robot != null)
            {
#if UNITY_EDITOR
                if (Application.isPlaying)
                    Destroy(robot);
                else
                    DestroyImmediate(robot);
#else
                Destroy(robot);
#endif
            }
        }
        spawnedRobots.Clear();

        // Удаляем триггер
        if (activationTrigger != null)
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
                Destroy(activationTrigger);
            else
                DestroyImmediate(activationTrigger);
#else
            Destroy(activationTrigger);
#endif
            activationTrigger = null;
        }
    }

    // Визуализация в редакторе
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Vector3 startPos = transform.position;
        float halfWidth = (corridorWidth - 1) * cellSize * 0.5f;
        float halfLength = (corridorLength - 1) * cellSize * 0.5f;

        // Рисуем границы коридора
        Vector3 corner1 = startPos + new Vector3(-halfWidth, 0, -halfLength);
        Vector3 corner2 = startPos + new Vector3(halfWidth, 0, -halfLength);
        Vector3 corner3 = startPos + new Vector3(halfWidth, 0, halfLength);
        Vector3 corner4 = startPos + new Vector3(-halfWidth, 0, halfLength);

        Gizmos.DrawLine(corner1, corner2);
        Gizmos.DrawLine(corner2, corner3);
        Gizmos.DrawLine(corner3, corner4);
        Gizmos.DrawLine(corner4, corner1);

        // Рисуем возможные позиции роботов
        Gizmos.color = Color.blue;

        for (int row = 0; row < corridorLength; row++)
        {
            float zPos = -halfLength + row * cellSize;

            // Левая сторона
            if (spawnOnLeftSide)
            {
                Vector3 leftPos = startPos + new Vector3(-halfWidth - cellSize, 0, zPos) + robotOffset;
                Gizmos.DrawWireCube(leftPos, Vector3.one * 0.3f);
            }

            // Правая сторона
            if (spawnOnRightSide)
            {
                Vector3 rightPos = startPos + new Vector3(halfWidth + cellSize, 0, zPos) + robotOffset;
                Gizmos.DrawWireCube(rightPos, Vector3.one * 0.3f);
            }
        }

        // Рисуем заспавненных роботов зелёным
        Gizmos.color = Color.green;
        foreach (GameObject robot in spawnedRobots)
        {
            if (robot != null)
            {
                Gizmos.DrawWireSphere(robot.transform.position, 0.4f);
            }
        }

        // Рисуем зону триггера активации
        if (createActivationTrigger)
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.5f);
            Vector3 triggerPosition = startPos + new Vector3(0, triggerSize.y / 2f, -halfLength + triggerZOffset);
            Gizmos.DrawWireCube(triggerPosition, triggerSize);
        }
    }
}
