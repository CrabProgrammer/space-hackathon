using System.Collections.Generic;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    [Header("Level Settings")]
    [SerializeField] private float levelLength = 20f; // Длина одного уровня по оси Z
    [SerializeField] private int initialLevelsCount = 6; // Количество случайных уровней на старте (после стартового). Далее генерируются бесконечно
    [SerializeField] private float spawnDistanceAhead = 80f; // Расстояние впереди камеры для спавна новых уровней (должно быть > 3-4 длин уровня)
    [SerializeField] private float deleteDistanceBehind = 40f; // Расстояние позади камеры для удаления старых уровней

    [Header("References")]
    [SerializeField] private Transform player; // Ссылка на игрока (используется для генерации и удаления уровней)

    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = true; // Показывать debug информацию

    // Автоматически загружаемые префабы уровней
    private GameObject startZonePrefab;
    private List<GameObject> levelPrefabs = new List<GameObject>();

    // Активные уровни в сцене
    private List<GameObject> activeLevels = new List<GameObject>();

    // Позиция следующего уровня
    private float nextLevelZPosition = 0f;

    private void Awake()
    {
        // Автоматически загружаем все префабы уровней из папки
        LoadLevelPrefabs();
    }

    private void Start()
    {
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag("Player")?.transform;

            if (player == null)
            {
                Debug.LogError("LevelManager: Игрок не найден! Добавьте тег 'Player' к объекту игрока или установите ссылку вручную.");
            }
        }

        // Генерируем начальные уровни
        GenerateInitialLevels();
    }

    private void Update()
    {
        // Проверяем нужно ли создать новый уровень
        CheckAndSpawnNewLevel();

        // Удаляем старые уровни вне зоны видимости
        CleanupOldLevels();
    }

    /// <summary>
    /// Автоматически загружает все префабы уровней из папки Assets/Resources/Prefabs/LevelPrefab
    /// </summary>
    private void LoadLevelPrefabs()
    {
        // Загружаем все префабы из папки Resources/Prefabs/LevelPrefab
        // Важно: префабы должны быть в папке Resources для динамической загрузки
        GameObject[] allPrefabs = Resources.LoadAll<GameObject>("Prefabs/LevelPrefab");

        if (allPrefabs.Length == 0)
        {
            Debug.LogWarning("LevelManager: Не найдено префабов уровней в Resources/Prefabs/LevelPrefab. Убедитесь, что папка существует в Resources.");
            return;
        }

        foreach (GameObject prefab in allPrefabs)
        {
            if (prefab.name == "StartZonePrefab")
            {
                startZonePrefab = prefab;
                if (showDebugInfo)
                    Debug.Log($"LevelManager: Загружен стартовый уровень - {prefab.name}");
            }
            else
            {
                levelPrefabs.Add(prefab);
                if (showDebugInfo)
                    Debug.Log($"LevelManager: Загружен уровень - {prefab.name}");
            }
        }

        if (startZonePrefab == null)
        {
            Debug.LogError("LevelManager: StartZonePrefab не найден!");
        }

        if (levelPrefabs.Count == 0)
        {
            Debug.LogError("LevelManager: Не найдено префабов уровней (кроме стартового)!");
        }
    }

    /// <summary>
    /// Генерирует начальные уровни на старте игры.
    /// После этого уровни продолжают генерироваться бесконечно в методе CheckAndSpawnNewLevel()
    /// </summary>
    private void GenerateInitialLevels()
    {
        if (startZonePrefab == null || levelPrefabs.Count == 0)
        {
            Debug.LogError("LevelManager: Невозможно сгенерировать уровни - префабы не загружены!");
            return;
        }

        // 1. Генерируем стартовый уровень (только один раз за всю игру)
        SpawnLevel(startZonePrefab, nextLevelZPosition);
        nextLevelZPosition += levelLength;

        // 2. Генерируем начальные случайные уровни
        for (int i = 0; i < initialLevelsCount; i++)
        {
            GameObject randomPrefab = GetRandomLevelPrefab();
            SpawnLevel(randomPrefab, nextLevelZPosition);
            nextLevelZPosition += levelLength;
        }

        if (showDebugInfo)
        {
            Debug.Log($"LevelManager: Сгенерировано {activeLevels.Count} уровней на старте. Дальше уровни будут генерироваться бесконечно.");
        }
    }

    /// <summary>
    /// Проверяет нужно ли создать новый уровень.
    /// Вызывается каждый кадр в Update() и генерирует уровни БЕСКОНЕЧНО по мере движения игрока.
    /// </summary>
    private void CheckAndSpawnNewLevel()
    {
        if (player == null || levelPrefabs.Count == 0) return;

        // Проверяем расстояние до следующей точки спавна относительно ИГРОКА
        float playerZ = player.position.z;
        float distanceToNextLevel = nextLevelZPosition - playerZ;

        if (showDebugInfo && Time.frameCount % 60 == 0) // Логируем каждую секунду (примерно)
        {
            Debug.Log($"LevelManager Debug: Игрок Z={playerZ:F1}, Следующий уровень на Z={nextLevelZPosition:F1}, Расстояние={distanceToNextLevel:F1}, Порог спавна={spawnDistanceAhead}, Активных уровней={activeLevels.Count}");
        }

        // Генерируем уровни в цикле, пока игрок достаточно близко
        // Это гарантирует что даже при быстром движении уровни успеют создаться
        int spawnedCount = 0;
        int maxSpawnPerFrame = 5; // Максимум уровней за один кадр (защита от бесконечного цикла)

        while (playerZ + spawnDistanceAhead >= nextLevelZPosition && spawnedCount < maxSpawnPerFrame)
        {
            // Генерируем случайный уровень (StartZonePrefab никогда не попадает сюда)
            GameObject randomPrefab = GetRandomLevelPrefab();
            SpawnLevel(randomPrefab, nextLevelZPosition);
            nextLevelZPosition += levelLength;
            spawnedCount++;

            if (showDebugInfo)
            {
                Debug.Log($"LevelManager: Создан новый уровень #{spawnedCount}! Следующий будет на позиции Z={nextLevelZPosition}, Активных уровней={activeLevels.Count}");
            }
        }
    }

    /// <summary>
    /// Удаляет старые уровни, которые вышли за пределы видимости относительно ИГРОКА
    /// </summary>
    private void CleanupOldLevels()
    {
        if (player == null) return;

        float playerZ = player.position.z;

        // Проходим по всем активным уровням и удаляем те, что позади игрока
        for (int i = activeLevels.Count - 1; i >= 0; i--)
        {
            if (activeLevels[i] != null)
            {
                float levelZ = activeLevels[i].transform.position.z;
                float levelEndZ = levelZ + levelLength; // Конец уровня

                // Если уровень полностью позади игрока на достаточном расстоянии - удаляем
                if (levelEndZ < playerZ - deleteDistanceBehind)
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"LevelManager: Удален уровень {activeLevels[i].name} на позиции Z={levelZ}. Игрок на Z={playerZ:F1}. Активных уровней осталось: {activeLevels.Count - 1}");
                    }

                    Destroy(activeLevels[i]);
                    activeLevels.RemoveAt(i);
                }
            }
            else
            {
                // Если объект был удален извне - просто убираем из списка
                activeLevels.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Создает уровень на указанной позиции
    /// </summary>
    private void SpawnLevel(GameObject prefab, float zPosition)
    {
        if (prefab == null) return;

        // Проверяем, нет ли уже уровня на этой позиции
        foreach (GameObject existingLevel in activeLevels)
        {
            if (existingLevel != null && Mathf.Approximately(existingLevel.transform.position.z, zPosition))
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning($"LevelManager: Уровень на позиции Z={zPosition} уже существует! Пропускаем спавн.");
                }
                return;
            }
        }

        Vector3 spawnPosition = new Vector3(0f, 0f, zPosition);
        GameObject level = Instantiate(prefab, spawnPosition, Quaternion.identity, transform);
        level.name = $"{prefab.name}_Z{zPosition:F0}";
        activeLevels.Add(level);

        if (showDebugInfo)
        {
            Debug.Log($"LevelManager: Создан уровень {level.name} на позиции Z={zPosition}. Всего активных уровней: {activeLevels.Count}");
        }
    }

    /// <summary>
    /// Возвращает случайный префаб уровня (кроме стартового)
    /// </summary>
    private GameObject GetRandomLevelPrefab()
    {
        if (levelPrefabs.Count == 0) return null;

        int randomIndex = Random.Range(0, levelPrefabs.Count);
        return levelPrefabs[randomIndex];
    }

    // Debug визуализация в редакторе
    private void OnDrawGizmos()
    {
        if (!showDebugInfo) return;

        if (player != null)
        {
            float playerZ = player.position.z;

            // Зона спавна (зеленая) - впереди игрока
            Gizmos.color = Color.green;
            Vector3 spawnZoneCenter = new Vector3(0f, 2f, playerZ + spawnDistanceAhead);
            Gizmos.DrawWireCube(spawnZoneCenter, new Vector3(10f, 5f, 2f));

            // Зона удаления (красная) - позади игрока
            Gizmos.color = Color.red;
            Vector3 deleteZoneCenter = new Vector3(0f, 2f, playerZ - deleteDistanceBehind);
            Gizmos.DrawWireCube(deleteZoneCenter, new Vector3(10f, 5f, 2f));

            // Позиция игрока (желтая)
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(new Vector3(0f, 1f, playerZ), 2f);
        }

        // Показываем позицию следующего уровня (синяя)
        Gizmos.color = Color.cyan;
        Vector3 nextLevelPos = new Vector3(0f, 0f, nextLevelZPosition);
        Gizmos.DrawWireCube(nextLevelPos, new Vector3(8f, 3f, 1f));

        // Показываем все активные уровни (белые рамки)
        Gizmos.color = Color.white;
        foreach (GameObject level in activeLevels)
        {
            if (level != null)
            {
                Vector3 levelCenter = level.transform.position + new Vector3(0f, 1f, levelLength / 2f);
                Gizmos.DrawWireCube(levelCenter, new Vector3(10f, 2f, levelLength));
            }
        }
    }

    // Публичные методы для внешнего управления
    public int GetActiveLevelsCount() => activeLevels.Count;
    public float GetNextLevelPosition() => nextLevelZPosition;
    public void SetLevelLength(float length) => levelLength = length;
}
