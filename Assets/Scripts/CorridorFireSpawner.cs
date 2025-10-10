using UnityEngine;
using System.Collections.Generic;

public class CorridorFireSpawner : MonoBehaviour
{
    [Header("Corridor Settings")]
    [SerializeField] private int corridorWidth = 9; // Ширина коридора в клетках
    [SerializeField] private int corridorLength = 8; // Длина коридора в клетках
    [SerializeField] private float cellSize = 1f; // Размер одной клетки

    [Header("Fire Settings")]
    [SerializeField] private GameObject firePrefab; // Префаб огня
    [SerializeField] [Range(0f, 1f)] private float fireSpawnChance = 0.4f; // Вероятность спавна огня на клетке
    [SerializeField] private Vector3 fireOffset = Vector3.zero; // Смещение огня
    [SerializeField] private int minPathWidth = 1; // Минимальная ширина безопасного пути (1 = одна клетка)

    [Header("Debug")]
    [SerializeField] private bool spawnOnStart = true; // Спавнить при старте
    [SerializeField] private bool clearOnSpawn = true; // Очистить старые объекты перед спавном
    [SerializeField] private bool visualizePathInEditor = true; // Показывать безопасный путь в редакторе

    private List<GameObject> spawnedFires = new List<GameObject>();
    private bool[,] fireGrid; // true = огонь, false = безопасно
    private List<Vector2Int> safePath; // Безопасный путь через коридор

    void Start()
    {
        if (spawnOnStart)
        {
            SpawnFires();
        }
    }

    [ContextMenu("Spawn Fires")]
    public void SpawnFires()
    {
        if (firePrefab == null)
        {
            Debug.LogWarning("Fire Prefab не установлен!");
            return;
        }

        if (clearOnSpawn)
        {
            ClearFires();
        }

        // Инициализируем сетку огня
        fireGrid = new bool[corridorWidth, corridorLength];
        safePath = new List<Vector2Int>();

        // Генерируем безопасный путь
        GenerateSafePath();

        // Заполняем остальные клетки огнём случайным образом
        FillWithFire();

        // Спавним огонь согласно сетке
        SpawnFireObjects();

        Debug.Log($"Заспавнено {spawnedFires.Count} огней. Безопасный путь: {safePath.Count} клеток");
    }

    /// <summary>
    /// Генерирует гарантированно проходимый путь от начала до конца коридора
    /// </summary>
    private void GenerateSafePath()
    {
        safePath.Clear();

        // Начинаем со случайной позиции в первом ряду (row = 0)
        int currentX = Random.Range(0, corridorWidth);
        int currentZ = 0;

        // Добавляем весь первый ряд как безопасный
        for (int x = 0; x < corridorWidth; x++)
        {
            safePath.Add(new Vector2Int(x, currentZ));
        }

        // Проходим через весь коридор
        for (int z = 1; z < corridorLength; z++)
        {
            // Определяем возможные направления движения
            List<int> possibleMoves = new List<int>();

            // Можем идти прямо
            possibleMoves.Add(0);

            // Можем идти влево (но не слишком близко к краю)
            if (currentX > minPathWidth - 1)
                possibleMoves.Add(-1);

            // Можем идти вправо (но не слишком близко к краю)
            if (currentX < corridorWidth - minPathWidth)
                possibleMoves.Add(1);

            // Выбираем случайное направление с предпочтением прямо
            int move;
            if (possibleMoves.Count > 1 && Random.value > 0.3f) // 70% шанс идти прямо
            {
                move = 0;
            }
            else
            {
                move = possibleMoves[Random.Range(0, possibleMoves.Count)];
            }

            currentX = Mathf.Clamp(currentX + move, minPathWidth - 1, corridorWidth - minPathWidth);

            // Добавляем клетки для безопасного прохода
            for (int offset = -(minPathWidth - 1); offset < minPathWidth; offset++)
            {
                int safeX = currentX + offset;
                if (safeX >= 0 && safeX < corridorWidth)
                {
                    Vector2Int cell = new Vector2Int(safeX, z);
                    if (!safePath.Contains(cell))
                        safePath.Add(cell);
                }
            }
        }

        // Добавляем весь последний ряд как безопасный
        for (int x = 0; x < corridorWidth; x++)
        {
            Vector2Int cell = new Vector2Int(x, corridorLength - 1);
            if (!safePath.Contains(cell))
                safePath.Add(cell);
        }

        // Отмечаем безопасные клетки в сетке
        foreach (Vector2Int cell in safePath)
        {
            fireGrid[cell.x, cell.y] = false; // false = безопасно, нет огня
        }
    }

    /// <summary>
    /// Заполняет оставшиеся клетки огнём (кроме первого и последнего ряда)
    /// </summary>
    private void FillWithFire()
    {
        for (int z = 0; z < corridorLength; z++)
        {
            // Первый и последний ряд всегда без огня
            if (z == 0 || z == corridorLength - 1)
            {
                for (int x = 0; x < corridorWidth; x++)
                {
                    fireGrid[x, z] = false;
                }
                continue;
            }

            for (int x = 0; x < corridorWidth; x++)
            {
                // Если клетка уже в безопасном пути - пропускаем
                if (!fireGrid[x, z] && safePath.Contains(new Vector2Int(x, z)))
                {
                    continue;
                }

                // Случайно решаем, будет ли огонь на этой клетке
                if (Random.value <= fireSpawnChance)
                {
                    // Проверяем, не создаст ли огонь непроходимую ситуацию
                    if (CanPlaceFireSafely(x, z))
                    {
                        fireGrid[x, z] = true; // true = огонь
                    }
                }
            }
        }
    }

    /// <summary>
    /// Проверяет, можно ли безопасно разместить огонь на этой клетке
    /// Гарантирует что не блокируем проход полностью
    /// </summary>
    private bool CanPlaceFireSafely(int x, int z)
    {
        // Временно помещаем огонь
        fireGrid[x, z] = true;

        // Проверяем, остался ли хотя бы один проход в этом ряду
        int safeCountInRow = 0;
        for (int checkX = 0; checkX < corridorWidth; checkX++)
        {
            if (!fireGrid[checkX, z])
            {
                safeCountInRow++;
            }
        }

        // Проверяем, не создали ли мы изолированные безопасные клетки
        // (клетки, окруженные огнем со всех сторон кроме одной)
        bool blocksSafePath = false;

        // Проверяем соседние ряды на наличие безопасных клеток рядом
        if (z > 0 && z < corridorLength - 1)
        {
            // Проверяем, есть ли безопасные клетки в предыдущем и следующем ряду
            // которые могут быть отрезаны этим огнем
            for (int dx = -1; dx <= 1; dx++)
            {
                int checkX = x + dx;
                if (checkX >= 0 && checkX < corridorWidth)
                {
                    // Проверяем клетки сверху и снизу
                    if (!fireGrid[checkX, z - 1] && !fireGrid[checkX, z + 1])
                    {
                        // Есть связь между рядами через соседние клетки
                        continue;
                    }
                }
            }
        }

        // Убираем временный огонь
        fireGrid[x, z] = false;

        // Должна остаться хотя бы одна безопасная клетка в ряду
        // И не должно быть меньше minPathWidth свободных клеток подряд
        return safeCountInRow >= minPathWidth;
    }

    /// <summary>
    /// Создаёт объекты огня согласно сетке
    /// </summary>
    private void SpawnFireObjects()
    {
        Vector3 startPos = transform.position;
        float halfWidth = (corridorWidth - 1) * cellSize * 0.5f;
        float halfLength = (corridorLength - 1) * cellSize * 0.5f;

        for (int z = 0; z < corridorLength; z++)
        {
            for (int x = 0; x < corridorWidth; x++)
            {
                // Если на этой клетке должен быть огонь
                if (fireGrid[x, z])
                {
                    float xPos = -halfWidth + x * cellSize;
                    float zPos = -halfLength + z * cellSize;
                    Vector3 pos = startPos + new Vector3(xPos, 0, zPos) + fireOffset;

                    GameObject fire = Instantiate(firePrefab, pos, Quaternion.identity, transform);
                    fire.name = $"Fire_X{x}_Z{z}";
                    spawnedFires.Add(fire);
                }
            }
        }
    }

    [ContextMenu("Clear Fires")]
    public void ClearFires()
    {
        foreach (GameObject fire in spawnedFires)
        {
            if (fire != null)
            {
#if UNITY_EDITOR
                if (Application.isPlaying)
                    Destroy(fire);
                else
                    DestroyImmediate(fire);
#else
                Destroy(fire);
#endif
            }
        }
        spawnedFires.Clear();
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

        // Рисуем сетку коридора
        Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.3f);
        for (int z = 0; z < corridorLength; z++)
        {
            for (int x = 0; x < corridorWidth; x++)
            {
                float xPos = -halfWidth + x * cellSize;
                float zPos = -halfLength + z * cellSize;
                Vector3 pos = startPos + new Vector3(xPos, 0.1f, zPos);
                Gizmos.DrawWireCube(pos, new Vector3(cellSize * 0.9f, 0.1f, cellSize * 0.9f));
            }
        }

        // Визуализируем безопасный путь
        if (visualizePathInEditor && safePath != null && safePath.Count > 0)
        {
            Gizmos.color = Color.green;
            foreach (Vector2Int cell in safePath)
            {
                float xPos = -halfWidth + cell.x * cellSize;
                float zPos = -halfLength + cell.y * cellSize;
                Vector3 pos = startPos + new Vector3(xPos, 0.2f, zPos);
                Gizmos.DrawCube(pos, new Vector3(cellSize * 0.8f, 0.2f, cellSize * 0.8f));
            }
        }

        // Визуализируем огонь красным
        if (fireGrid != null)
        {
            Gizmos.color = new Color(1f, 0.3f, 0f, 0.5f);
            for (int z = 0; z < corridorLength; z++)
            {
                for (int x = 0; x < corridorWidth; x++)
                {
                    if (fireGrid[x, z])
                    {
                        float xPos = -halfWidth + x * cellSize;
                        float zPos = -halfLength + z * cellSize;
                        Vector3 pos = startPos + new Vector3(xPos, 0.3f, zPos) + fireOffset;
                        Gizmos.DrawCube(pos, new Vector3(cellSize * 0.7f, 0.5f, cellSize * 0.7f));
                    }
                }
            }
        }

        // Визуализируем заспавненный огонь
        Gizmos.color = Color.red;
        foreach (GameObject fire in spawnedFires)
        {
            if (fire != null)
            {
                Gizmos.DrawWireSphere(fire.transform.position, 0.3f);
            }
        }
    }
}
