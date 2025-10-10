using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Компонент для автоматического создания генераторов астероидов по краям уровня.
/// Добавьте этот компонент на корневой объект префаба уровня.
/// </summary>
public class LevelAsteroidSpawner : MonoBehaviour
{
    [Header("Level Settings")]
    [SerializeField] private float levelLength = 20f; // Длина уровня по оси Z
    [SerializeField] private float levelWidth = 10f; // Ширина уровня (расстояние от центра до края)
    [SerializeField] private float cellSize = 1f; // Размер одной клетки по Z

    [Header("Spawn Settings")]
    [SerializeField] private int minGenerators = 1; // Минимальное количество генераторов
    [SerializeField] [Range(0f, 1f)] private float generatorSpawnChance = 0.3f; // Вероятность спавна генератора в ряду
    [SerializeField] private float spawnOffsetFromEdge = 15f; // Расстояние от края уровня (чтобы не было видно в камеру)
    [SerializeField] private float spawnHeightOffset = 1.5f; // Смещение высоты от Y позиции уровня

    [Header("Asteroid Settings")]
    [SerializeField] private GameObject[] asteroidPrefabs; // Массив префабов астероидов для случайного выбора
    [SerializeField] private float minAsteroidScale = 0.8f; // Минимальный масштаб астероида
    [SerializeField] private float maxAsteroidScale = 1f; // Максимальный масштаб астероида (не больше 1x1x1)
    [SerializeField] private float minAsteroidSpeed = 2f; // Минимальная скорость астероидов
    [SerializeField] private float maxAsteroidSpeed = 4f; // Максимальная скорость астероидов
    [SerializeField] private float minSpawnInterval = 5f; // Минимальный интервал между спавнами (секунды)
    [SerializeField] private float maxSpawnInterval = 10f; // Максимальный интервал между спавнами (секунды)

    [Header("Debug")]
    [SerializeField] private bool showDebugGizmos = true;
    [SerializeField] private bool spawnOnStart = true;

    private List<GameObject> spawnedGenerators = new List<GameObject>();

    private void Start()
    {
        if (spawnOnStart)
        {
            SetupAsteroidGenerators();
        }
    }

    /// <summary>
    /// Создаёт генераторы астероидов по краям уровня
    /// </summary>
    [ContextMenu("Setup Asteroid Generators")]
    public void SetupAsteroidGenerators()
    {
        ClearGenerators();

        // Вычисляем количество рядов на основе длины уровня
        int rows = Mathf.FloorToInt(levelLength / cellSize);

        // Словарь для отслеживания какая сторона занята в каждом ряду (если занята)
        // -1 = свободен, 0 = занят левый, 1 = занят правый
        Dictionary<int, int> rowOccupancy = new Dictionary<int, int>();
        List<(int row, int side)> generatorPositions = new List<(int, int)>();

        // Проходим по каждому ряду
        for (int row = 0; row < rows; row++)
        {
            // Случайно решаем, будет ли генератор в этом ряду
            if (Random.value <= generatorSpawnChance)
            {
                // Случайно выбираем сторону: 0 = лево, 1 = право
                int side = Random.Range(0, 2);
                generatorPositions.Add((row, side));
                rowOccupancy[row] = side;
            }
        }

        // Гарантируем минимальное количество генераторов
        while (generatorPositions.Count < minGenerators && generatorPositions.Count < rows)
        {
            // Находим ряды без генераторов
            List<int> emptyRows = new List<int>();
            for (int row = 0; row < rows; row++)
            {
                if (!rowOccupancy.ContainsKey(row))
                {
                    emptyRows.Add(row);
                }
            }

            if (emptyRows.Count == 0) break;

            // Выбираем случайный пустой ряд и добавляем генератор
            int randomRow = emptyRows[Random.Range(0, emptyRows.Count)];
            int side = Random.Range(0, 2);
            generatorPositions.Add((randomRow, side));
            rowOccupancy[randomRow] = side;
        }

        // В каждом ряду может быть только ОДИН генератор (уже гарантировано логикой выше)
        // Словарь rowOccupancy хранит только одну сторону для каждого ряда

        // Создаём генераторы
        foreach (var (row, side) in generatorPositions)
        {
            // Вычисляем позицию
            // levelWidth - это расстояние от центра до края, поэтому умножаем на 2 чтобы получить полную ширину
            // и затем добавляем offset за пределы уровня
            float halfWidth = levelWidth;
            float xPos = side == 0
                ? transform.position.x - halfWidth - spawnOffsetFromEdge
                : transform.position.x + halfWidth + spawnOffsetFromEdge;
            // Смещаем назад на половину длины уровня
            float zPos = transform.position.z - (levelLength / 2f) + row * cellSize;
            float yPos = transform.position.y + spawnHeightOffset;

            Vector3 position = new Vector3(xPos, yPos, zPos);

            // Направление: лево -> право, право -> лево
            Vector3 direction = side == 0 ? Vector3.right : Vector3.left;

            CreateAsteroidGenerator(position, direction, side == 0 ? "Left" : "Right", row);
        }

        Debug.Log($"Создано {spawnedGenerators.Count} генераторов астероидов");
    }

    /// <summary>
    /// Создаёт один генератор астероидов
    /// </summary>
    private void CreateAsteroidGenerator(Vector3 position, Vector3 moveDirection, string sideName, int index)
    {
        // Создаём пустой GameObject для генератора
        GameObject generatorObj = new GameObject($"AsteroidGenerator_{sideName}_{index}");
        generatorObj.transform.SetParent(transform);
        generatorObj.transform.position = position;

        // Добавляем компонент AsteroidGenerator
        AsteroidGenerator generator = generatorObj.AddComponent<AsteroidGenerator>();

        // Настраиваем генератор через рефлексию (т.к. поля private serialized)
        SetGeneratorField(generator, "asteroidPrefabs", asteroidPrefabs);
        SetGeneratorField(generator, "initialObjectsCount", 0); // Не создаём на старте

        // Случайный интервал спавна для этого генератора
        float randomInterval = Random.Range(minSpawnInterval, maxSpawnInterval);
        SetGeneratorField(generator, "spawnInterval", randomInterval);

        SetGeneratorField(generator, "minScale", minAsteroidScale);
        SetGeneratorField(generator, "maxScale", maxAsteroidScale);

        SetGeneratorField(generator, "spawnPosition", position);
        SetGeneratorField(generator, "spawnOffsetY", 0f);
        SetGeneratorField(generator, "spawnOffsetZ", 0f);

        // Случайная скорость из диапазона
        float randomSpeed = Random.Range(minAsteroidSpeed, maxAsteroidSpeed);
        SetGeneratorField(generator, "moveSpeed", randomSpeed);
        SetGeneratorField(generator, "moveDirection", moveDirection);

        // Настраиваем despawn в зависимости от направления
        float despawnX = moveDirection.x > 0 ? levelWidth + spawnOffsetFromEdge : -levelWidth - spawnOffsetFromEdge;
        SetGeneratorField(generator, "despawnX", despawnX);
        SetGeneratorField(generator, "useDespawn", true);

        SetGeneratorField(generator, "showDebugInfo", false);

        spawnedGenerators.Add(generatorObj);

        if (showDebugGizmos)
        {
            Debug.Log($"LevelAsteroidSpawner: Создан генератор {generatorObj.name} на позиции {position}, направление: {moveDirection}");
        }
    }

    /// <summary>
    /// Устанавливает значение приватного serialized поля через рефлексию
    /// </summary>
    private void SetGeneratorField(AsteroidGenerator generator, string fieldName, object value)
    {
        var field = typeof(AsteroidGenerator).GetField(fieldName,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        if (field != null)
        {
            field.SetValue(generator, value);
        }
        else
        {
            Debug.LogWarning($"LevelAsteroidSpawner: Поле '{fieldName}' не найдено в AsteroidGenerator");
        }
    }

    [ContextMenu("Clear Generators")]
    public void ClearGenerators()
    {
        foreach (GameObject generator in spawnedGenerators)
        {
            if (generator != null)
            {
#if UNITY_EDITOR
                if (Application.isPlaying)
                    Destroy(generator);
                else
                    DestroyImmediate(generator);
#else
                Destroy(generator);
#endif
            }
        }
        spawnedGenerators.Clear();
    }

    /// <summary>
    /// Визуализация зон спавна в редакторе
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos) return;

        int rows = Mathf.FloorToInt(levelLength / cellSize);
        float spawnY = transform.position.y + spawnHeightOffset;

        // Границы уровня (белые) - центр на transform.position, размер levelLength
        Gizmos.color = Color.white;
        float halfLength = levelLength / 2f;
        Vector3 levelStart = new Vector3(transform.position.x, transform.position.y, transform.position.z - halfLength);
        Vector3 levelEnd = new Vector3(transform.position.x, transform.position.y, transform.position.z + halfLength);
        Vector3 levelCenter = transform.position; // Центр уровня = transform.position
        Gizmos.DrawWireCube(levelCenter, new Vector3(levelWidth * 2f, 0.1f, levelLength));

        // Возможные позиции генераторов (жёлтые)
        Gizmos.color = Color.yellow;
        float halfWidth = levelWidth;
        for (int row = 0; row < rows; row++)
        {
            // Смещаем назад на половину длины уровня
            float zPos = transform.position.z - halfLength + row * cellSize;

            // Левая позиция
            Vector3 leftPos = new Vector3(transform.position.x - halfWidth - spawnOffsetFromEdge, spawnY, zPos);
            Gizmos.DrawWireCube(leftPos, Vector3.one * 0.5f);

            // Правая позиция
            Vector3 rightPos = new Vector3(transform.position.x + halfWidth + spawnOffsetFromEdge, spawnY, zPos);
            Gizmos.DrawWireCube(rightPos, Vector3.one * 0.5f);
        }

        // Заспавненные генераторы (зелёные)
        Gizmos.color = Color.green;
        foreach (GameObject generator in spawnedGenerators)
        {
            if (generator != null)
            {
                Gizmos.DrawWireSphere(generator.transform.position, 0.7f);
            }
        }
    }
}
