using System.Collections.Generic;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    [Header("Level Settings")]
    [SerializeField] private float levelLength = 20f; // Длина одного уровня по оси Z
    [SerializeField] private int initialLevelsCount = 6; // Количество случайных уровней на старте (после стартового). Далее генерируются бесконечно
    [SerializeField] private float spawnDistanceAhead = 80f; // Расстояние впереди игрока для спавна новых уровней (должно быть > 3-4 длин уровня)
    [SerializeField] private float deleteDistanceBehind = 40f; // Расстояние позади игрока для удаления старых уровней

    [Header("Category Settings")]
    [SerializeField] private int maxConsecutiveSameCategory = 2; // Максимальное количество уровней одной категории подряд

    [Header("References")]
    [SerializeField] private Transform player; // Ссылка на игрока (используется для генерации и удаления уровней)

    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = true; // Показывать debug информацию

    // Класс для хранения информации об уровне
    private class LevelInfo
    {
        public GameObject prefab;
        public string category;

        public LevelInfo(GameObject prefab, string category)
        {
            this.prefab = prefab;
            this.category = category;
        }
    }

    // Автоматически загружаемые префабы уровней
    private GameObject startZonePrefab;
    private List<LevelInfo> levelInfos = new List<LevelInfo>();
    private Dictionary<string, List<LevelInfo>> levelsByCategory = new Dictionary<string, List<LevelInfo>>();

    // Активные уровни в сцене
    private List<GameObject> activeLevels = new List<GameObject>();

    // История последних созданных категорий (для отслеживания повторений)
    private Queue<string> recentCategories = new Queue<string>();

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

        // Запускаем корутину для управления уровнями
        StartCoroutine(LevelManagementCoroutine());
    }

    /// <summary>
    /// Корутина для периодической проверки спавна и очистки уровней.
    /// Вызывается 5 раз в секунду вместо каждого кадра для оптимизации.
    /// </summary>
    private System.Collections.IEnumerator LevelManagementCoroutine()
    {
        WaitForSeconds delay = new WaitForSeconds(0.2f); // Кэшируем для избежания GC

        while (true)
        {
            // Проверяем нужно ли создать новый уровень
            CheckAndSpawnNewLevel();

            // Удаляем старые уровни вне зоны видимости
            CleanupOldLevels();

            yield return delay;
        }
    }

    /// <summary>
    /// Автоматически загружает все префабы уровней из папки Assets/Resources/Prefabs/LevelPrefab
    /// Определяет категорию по пути к файлу (Fire, Labyrinths, Turrets и т.д.)
    /// </summary>
    private void LoadLevelPrefabs()
    {
        // Загружаем все префабы из папки Resources/Prefabs/LevelPrefab (включая подпапки)
        GameObject[] allPrefabs = Resources.LoadAll<GameObject>("Prefabs/LevelPrefab");

        if (allPrefabs.Length == 0)
        {
            return;
        }

        foreach (GameObject prefab in allPrefabs)
        {
            if (prefab.name == "StartZonePrefab")
            {
                startZonePrefab = prefab;
            }
            else
            {
                // Определяем категорию из компонента LevelCategory или из имени папки
                string category = GetCategoryFromPrefab(prefab);

                LevelInfo levelInfo = new LevelInfo(prefab, category);
                levelInfos.Add(levelInfo);

                // Добавляем в словарь по категориям
                if (!levelsByCategory.ContainsKey(category))
                {
                    levelsByCategory[category] = new List<LevelInfo>();
                }
                levelsByCategory[category].Add(levelInfo);
            }
        }
    }

    /// <summary>
    /// Получает категорию префаба из компонента LevelCategory
    /// </summary>
    private string GetCategoryFromPrefab(GameObject prefab)
    {
        // Проверяем наличие компонента LevelCategory
        LevelCategory levelCategory = prefab.GetComponent<LevelCategory>();
        if (levelCategory != null)
        {
            return levelCategory.GetCategoryName();
        }

        // Если компонента нет - возвращаем Uncategorized
        return "Uncategorized";
    }

    /// <summary>
    /// Генерирует начальные уровни на старте игры.
    /// После этого уровни продолжают генерироваться бесконечно в методе CheckAndSpawnNewLevel()
    /// </summary>
    private void GenerateInitialLevels()
    {
        if (startZonePrefab == null || levelInfos.Count == 0)
        {
            return;
        }

        // 1. Генерируем стартовый уровень (только один раз за всю игру)
        SpawnLevel(startZonePrefab, nextLevelZPosition);
        nextLevelZPosition += levelLength;

        // 2. Генерируем начальные случайные уровни с учётом категорий
        for (int i = 0; i < initialLevelsCount; i++)
        {
            LevelInfo levelInfo = GetRandomLevelInfo();
            if (levelInfo != null)
            {
                SpawnLevel(levelInfo.prefab, nextLevelZPosition);
                nextLevelZPosition += levelLength;
            }
        }
    }

    /// <summary>
    /// Проверяет нужно ли создать новый уровень.
    /// Вызывается каждый кадр в Update() и генерирует уровни БЕСКОНЕЧНО по мере движения игрока.
    /// </summary>
    private void CheckAndSpawnNewLevel()
    {
        if (player == null || levelInfos.Count == 0) return;

        // Проверяем расстояние до следующей точки спавна относительно ИГРОКА
        float playerZ = player.position.z;

        // Генерируем уровни в цикле, пока игрок достаточно близко
        // Это гарантирует что даже при быстром движении уровни успеют создаться
        int spawnedCount = 0;
        int maxSpawnPerFrame = 5; // Максимум уровней за один кадр (защита от бесконечного цикла)

        while (playerZ + spawnDistanceAhead >= nextLevelZPosition && spawnedCount < maxSpawnPerFrame)
        {
            // Генерируем случайный уровень с учётом категорий (StartZonePrefab никогда не попадает сюда)
            LevelInfo levelInfo = GetRandomLevelInfo();
            if (levelInfo != null)
            {
                SpawnLevel(levelInfo.prefab, nextLevelZPosition);
                nextLevelZPosition += levelLength;
                spawnedCount++;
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
                return;
            }
        }

        Vector3 spawnPosition = new Vector3(0f, 0f, zPosition);
        GameObject level = Instantiate(prefab, spawnPosition, Quaternion.identity, transform);
        level.name = $"{prefab.name}_Z{zPosition:F0}";
        activeLevels.Add(level);
    }

    // Кэшированный список для избежания GC аллокаций при фильтрации
    private List<LevelInfo> cachedAvailableLevels = new List<LevelInfo>();

    /// <summary>
    /// Возвращает случайный LevelInfo с учётом ограничений по категориям.
    /// Не допускает более maxConsecutiveSameCategory уровней одной категории подряд.
    /// Оптимизирован: убраны LINQ операции, используется кэшированный список.
    /// </summary>
    private LevelInfo GetRandomLevelInfo()
    {
        if (levelInfos.Count == 0) return null;

        // Определяем запрещённую категорию (если достигнут лимит повторений)
        string forbiddenCategory = null;
        if (recentCategories.Count >= maxConsecutiveSameCategory)
        {
            // Проверяем, все ли последние N категорий одинаковые (без LINQ)
            string firstCategory = null;
            bool allSame = true;

            foreach (string cat in recentCategories)
            {
                if (firstCategory == null)
                {
                    firstCategory = cat;
                }
                else if (cat != firstCategory)
                {
                    allSame = false;
                    break;
                }
            }

            if (allSame)
            {
                forbiddenCategory = firstCategory;
            }
        }

        // Фильтруем доступные уровни (без LINQ)
        cachedAvailableLevels.Clear();

        if (forbiddenCategory != null)
        {
            // Ручная фильтрация вместо Where().ToList()
            for (int i = 0; i < levelInfos.Count; i++)
            {
                if (levelInfos[i].category != forbiddenCategory)
                {
                    cachedAvailableLevels.Add(levelInfos[i]);
                }
            }

            if (cachedAvailableLevels.Count == 0)
            {
                // Если все уровни из запрещённой категории, всё равно берём из неё
                cachedAvailableLevels.AddRange(levelInfos);
            }
        }
        else
        {
            cachedAvailableLevels.AddRange(levelInfos);
        }

        // Выбираем случайный уровень из доступных
        int randomIndex = Random.Range(0, cachedAvailableLevels.Count);
        LevelInfo selectedLevel = cachedAvailableLevels[randomIndex];

        // Обновляем историю категорий
        recentCategories.Enqueue(selectedLevel.category);
        if (recentCategories.Count > maxConsecutiveSameCategory)
        {
            recentCategories.Dequeue();
        }

        return selectedLevel;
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
    public void SetMaxConsecutiveSameCategory(int max) => maxConsecutiveSameCategory = Mathf.Max(1, max);
}
