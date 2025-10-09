using UnityEngine;
using System.Collections.Generic;

public class CorridorTurretSpawner : MonoBehaviour
{
    [Header("Corridor Settings")]
    [SerializeField] private int corridorWidth = 9; // Ширина коридора в клетках
    [SerializeField] private int corridorLength = 8; // Длина коридора в клетках
    [SerializeField] private float cellSize = 1f; // Размер одной клетки

    [Header("Turret Settings")]
    [SerializeField] private GameObject turretPrefab; // Префаб турели
    [SerializeField] private int minTurrets = 4; // Минимальное количество турелей
    [SerializeField] [Range(0f, 1f)] private float turretSpawnChance = 0.6f; // Вероятность спавна турели в ряду
    [SerializeField] private Vector3 turretOffset = Vector3.zero; // Смещение турелей от стены

    [Header("Debug")]
    [SerializeField] private bool spawnOnStart = true; // Спавнить при старте
    [SerializeField] private bool clearOnSpawn = true; // Очистить старые турели перед спавном

    private List<GameObject> spawnedTurrets = new List<GameObject>();

    void Start()
    {
        if (spawnOnStart)
        {
            SpawnTurrets();
        }
    }

    [ContextMenu("Spawn Turrets")]
    public void SpawnTurrets()
    {
        if (turretPrefab == null)
        {
            Debug.LogWarning("Turret Prefab не установлен!");
            return;
        }

        if (clearOnSpawn)
        {
            ClearTurrets();
        }

        // Вычисляем начальную позицию (центр коридора)
        Vector3 startPos = transform.position;
        float halfWidth = (corridorWidth - 1) * cellSize * 0.5f;
        float halfLength = (corridorLength - 1) * cellSize * 0.5f;

        // Используем HashSet для гарантированной уникальности рядов
        HashSet<int> usedRows = new HashSet<int>();
        List<(int row, int side)> turretPositions = new List<(int, int)>();

        // Проходим по каждому ряду (по длине коридора)
        for (int row = 0; row < corridorLength; row++)
        {
            // Случайно решаем, будет ли турель в этом ряду
            if (Random.value <= turretSpawnChance)
            {
                // Случайно выбираем сторону: 0 = лево, 1 = право
                int side = Random.Range(0, 2);
                turretPositions.Add((row, side));
                usedRows.Add(row);
            }
        }

        // Гарантируем минимальное количество турелей
        while (turretPositions.Count < minTurrets && turretPositions.Count < corridorLength)
        {
            // Находим ряды без турелей
            List<int> emptyRows = new List<int>();
            for (int row = 0; row < corridorLength; row++)
            {
                if (!usedRows.Contains(row))
                {
                    emptyRows.Add(row);
                }
            }

            if (emptyRows.Count == 0) break;

            // Выбираем случайный пустой ряд и добавляем турель
            int randomRow = emptyRows[Random.Range(0, emptyRows.Count)];
            int side = Random.Range(0, 2);
            turretPositions.Add((randomRow, side));
            usedRows.Add(randomRow);
        }

        // Спавним турели
        foreach (var (row, side) in turretPositions)
        {
            float xPos = side == 0 ? -halfWidth : halfWidth;
            float zPos = -halfLength + row * cellSize;
            Vector3 pos = startPos + new Vector3(xPos, 0, zPos) + turretOffset;

            // Поворот: левая стена смотрит вправо (90°), правая стена смотрит влево (-90°)
            Quaternion rotation = side == 0 ? Quaternion.Euler(0, 90, 0) : Quaternion.Euler(0, -90, 0);

            SpawnTurret(pos, rotation);
        }

        Debug.Log($"Заспавнено {spawnedTurrets.Count} турелей");
    }

    private void SpawnTurret(Vector3 position, Quaternion rotation)
    {
        GameObject turret = Instantiate(turretPrefab, position, rotation, transform);
        spawnedTurrets.Add(turret);
    }

    [ContextMenu("Clear Turrets")]
    public void ClearTurrets()
    {
        foreach (GameObject turret in spawnedTurrets)
        {
            if (turret != null)
            {
#if UNITY_EDITOR
                if (Application.isPlaying)
                    Destroy(turret);
                else
                    DestroyImmediate(turret);
#else
                Destroy(turret);
#endif
            }
        }
        spawnedTurrets.Clear();
    }

    // Визуализация в редакторе
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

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

        // Рисуем возможные позиции турелей на стенах
        Gizmos.color = Color.red;

        for (int row = 0; row < corridorLength; row++)
        {
            // Левая стена
            Vector3 leftPos = startPos + new Vector3(-halfWidth, 0, -halfLength + row * cellSize) + turretOffset;
            Gizmos.DrawWireCube(leftPos, Vector3.one * 0.3f);

            // Правая стена
            Vector3 rightPos = startPos + new Vector3(halfWidth, 0, -halfLength + row * cellSize) + turretOffset;
            Gizmos.DrawWireCube(rightPos, Vector3.one * 0.3f);
        }

        // Рисуем заспавненные турели зелёным
        Gizmos.color = Color.green;
        foreach (GameObject turret in spawnedTurrets)
        {
            if (turret != null)
            {
                Gizmos.DrawWireSphere(turret.transform.position, 0.4f);
            }
        }
    }
}
