using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [System.Serializable]
    public class ObstacleVariant
    {
        public GameObject prefab;
        [Range(0f, 1f)] public float spawnChance = 0.33f;
    }

    [SerializeField] private ObstacleVariant[] obstacleVariants;
    [SerializeField] private Transform player;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float spawnInterval = 3f;
    [SerializeField] private float spawnDistanceAhead = 20f; // Расстояние впереди игрока для спавна
    [SerializeField] private float spawnOffsetX = 15f; // Смещение по X справа от ground для спавна
    [SerializeField] private int initialObstacleCount = 5; // Количество препятствий при старте

    private float spawnTimer;

    private void Start()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        // Спавн начальных препятствий в поле видимости
        for (int i = 0; i < initialObstacleCount; i++)
        {
            float zOffset = (i + 1) * (spawnDistanceAhead / initialObstacleCount);
            SpawnObstacle(zOffset);
        }
    }

    private void Update()
    {
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= spawnInterval)
        {
            SpawnObstacle();
            spawnTimer = 0f;
        }

        // Уничтожение препятствий, которые вышли за пределы видимости
        CleanupObstacles();
    }

    private void SpawnObstacle(float additionalZOffset = 0f)
    {
        if (obstacleVariants == null || obstacleVariants.Length == 0 || player == null)
            return;

        // Выбираем случайный вариант препятствия
        ObstacleVariant selectedVariant = GetRandomObstacleVariant();

        if (selectedVariant == null || selectedVariant.prefab == null)
            return;

        // Позиция спавна: справа за пределами ground, на той же высоте что и игрок
        Vector3 spawnPosition = new Vector3(
            spawnOffsetX,
            player.position.y,
            player.position.z + spawnDistanceAhead + additionalZOffset
        );

        Instantiate(selectedVariant.prefab, spawnPosition, Quaternion.identity);
    }

    private ObstacleVariant GetRandomObstacleVariant()
    {
        float totalChance = 0f;
        foreach (var variant in obstacleVariants)
        {
            totalChance += variant.spawnChance;
        }

        float randomValue = Random.Range(0f, totalChance);
        float currentChance = 0f;

        foreach (var variant in obstacleVariants)
        {
            currentChance += variant.spawnChance;
            if (randomValue <= currentChance)
            {
                return variant;
            }
        }

        return obstacleVariants[0];
    }

    private void CleanupObstacles()
    {
        GameObject[] obstacles = GameObject.FindGameObjectsWithTag("Obstacle");

        foreach (GameObject obstacle in obstacles)
        {
            // Уничтожаем препятствия, которые остались позади игрока или ушли далеко влево
            if (obstacle.transform.position.z < player.position.z - 10f ||
                obstacle.transform.position.x < -spawnOffsetX - 5f)
            {
                Destroy(obstacle);
            }
        }
    }
}
