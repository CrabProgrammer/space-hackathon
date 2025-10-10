using System.Collections.Generic;
using UnityEngine;

public class AsteroidGenerator : MonoBehaviour
{
    [Header("Generation Settings")]
    [SerializeField] private GameObject[] asteroidPrefabs; // Массив префабов астероидов для случайного выбора
    [SerializeField] private int initialObjectsCount = 5; // Количество объектов на старте
    [SerializeField] private float spawnInterval = 2f; // Интервал создания новых объектов (секунды)
    [SerializeField] private float minScale = 0.8f; // Минимальный масштаб астероида
    [SerializeField] private float maxScale = 1f; // Максимальный масштаб астероида (не больше 1x1x1)

    [Header("Spawn Position")]
    [SerializeField] private Vector3 spawnPosition = new Vector3(-10f, 0f, 0f); // Начальная позиция спавна
    [SerializeField] private float spawnOffsetY = 0f; // Смещение по Y для каждого нового объекта
    [SerializeField] private float spawnOffsetZ = 0f; // Смещение по Z для каждого нового объекта

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 2f; // Базовая скорость движения по X
    [SerializeField] private float speedVariation = 0.5f; // Вариация скорости для каждого астероида
    [SerializeField] private Vector3 moveDirection = Vector3.right; // Направление движения (по умолчанию вправо)
    [SerializeField] private bool preventOvertaking = true; // Предотвращать обгон (медленнее = чаще спавн)

    [Header("Despawn Settings")]
    [SerializeField] private float despawnX = 10f; // X координата, на которой объект удаляется
    [SerializeField] private bool useDespawn = true; // Использовать автоматическое удаление

    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = false; // Показывать отладочную информацию

    private List<GameObject> activeObjects = new List<GameObject>();
    private Dictionary<GameObject, float> objectSpeeds = new Dictionary<GameObject, float>(); // Скорость каждого астероида
    private float spawnTimer = 0f;
    private int objectCounter = 0;
    private float lastSpawnedSpeed = 0f; // Скорость последнего созданного астероида

    private void Start()
    {
        // Создаём начальные объекты
        for (int i = 0; i < initialObjectsCount; i++)
        {
            Vector3 position = spawnPosition + new Vector3(0f, spawnOffsetY * i, spawnOffsetZ * i);
            SpawnObject(position);
        }
    }

    private void Update()
    {
        // Таймер для создания новых объектов
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            SpawnObject(spawnPosition);
            spawnTimer = 0f;
        }

        // Перемещаем все активные объекты
        MoveObjects();

        // Удаляем объекты, вышедшие за границу
        if (useDespawn)
        {
            CleanupObjects();
        }
    }

    /// <summary>
    /// Создаёт новый астероид
    /// </summary>
    private void SpawnObject(Vector3 position)
    {
        GameObject asteroid = null;

        // Проверяем наличие префабов
        if (asteroidPrefabs != null && asteroidPrefabs.Length > 0)
        {
            // Пытаемся найти валидный префаб
            GameObject prefab = null;
            int attempts = 0;
            while (prefab == null && attempts < asteroidPrefabs.Length)
            {
                int randomIndex = Random.Range(0, asteroidPrefabs.Length);
                if (asteroidPrefabs[randomIndex] != null)
                {
                    prefab = asteroidPrefabs[randomIndex];
                    break;
                }
                attempts++;
            }

            if (prefab != null)
            {
                // Создаём со случайным поворотом
                Quaternion randomRotation = Quaternion.Euler(
                    Random.Range(0f, 360f),
                    Random.Range(0f, 360f),
                    Random.Range(0f, 360f)
                );
                asteroid = Instantiate(prefab, position, randomRotation, transform);

                // Применяем случайный масштаб
                float randomScale = Random.Range(minScale, maxScale);
                asteroid.transform.localScale = Vector3.one * randomScale;
            }
        }

        // Если не удалось создать из префаба - НЕ создаём ничего, просто возвращаемся
        if (asteroid == null)
        {
            if (showDebugInfo)
            {
                Debug.LogWarning($"AsteroidGenerator: Не удалось создать астероид - префабы не указаны или null");
            }
            return;
        }

        asteroid.name = $"Asteroid_{objectCounter++}";

        // Определяем скорость этого астероида с учётом защиты от обгона
        float asteroidSpeed = CalculateAsteroidSpeed();

        activeObjects.Add(asteroid);
        objectSpeeds[asteroid] = asteroidSpeed;

        if (showDebugInfo)
        {
            Debug.Log($"AsteroidGenerator: Создан астероид {asteroid.name} на позиции {position} со скоростью {asteroidSpeed:F2}");
        }
    }

    /// <summary>
    /// Вычисляет скорость для нового астероида, предотвращая обгон предыдущего
    /// </summary>
    private float CalculateAsteroidSpeed()
    {
        // Базовая случайная скорость
        float newSpeed = moveSpeed + Random.Range(-speedVariation, speedVariation);

        // Если включена защита от обгона и был предыдущий астероид
        if (preventOvertaking && lastSpawnedSpeed > 0f)
        {
            // Новый астероид не должен быть быстрее предыдущего
            // (иначе догонит, т.к. стартует позже с той же позиции)
            newSpeed = Mathf.Min(newSpeed, lastSpawnedSpeed * 0.95f); // На 5% медленнее максимум
        }

        // Сохраняем для следующего астероида
        lastSpawnedSpeed = newSpeed;

        return Mathf.Max(0.5f, newSpeed); // Минимум 0.5 чтобы не застревали
    }

    /// <summary>
    /// Перемещает все активные объекты с их индивидуальной скоростью
    /// </summary>
    private void MoveObjects()
    {
        foreach (GameObject obj in activeObjects)
        {
            if (obj != null && objectSpeeds.ContainsKey(obj))
            {
                // Перемещаем объект с его индивидуальной скоростью только по оси X
                float speed = objectSpeeds[obj];
                Vector3 movement = new Vector3(moveDirection.x, 0f, 0f).normalized * speed * Time.deltaTime;
                obj.transform.position += movement;
            }
        }
    }

    /// <summary>
    /// Удаляет объекты, вышедшие за границу по X
    /// </summary>
    private void CleanupObjects()
    {
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            if (activeObjects[i] != null)
            {
                float objX = activeObjects[i].transform.position.x;

                // Проверяем в зависимости от направления движения
                bool shouldDespawn = false;
                if (moveDirection.x > 0) // Движемся вправо
                {
                    shouldDespawn = objX > despawnX;
                }
                else if (moveDirection.x < 0) // Движемся влево
                {
                    shouldDespawn = objX < despawnX;
                }

                if (shouldDespawn)
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"AsteroidGenerator: Удалён астероид {activeObjects[i].name} на X={objX:F1}");
                    }

                    objectSpeeds.Remove(activeObjects[i]);
                    Destroy(activeObjects[i]);
                    activeObjects.RemoveAt(i);
                }
            }
            else
            {
                // Объект был удалён извне
                objectSpeeds.Remove(activeObjects[i]);
                activeObjects.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Визуализация зоны спавна и удаления в редакторе
    /// </summary>
    private void OnDrawGizmos()
    {
        if (!showDebugInfo) return;

        // Зона спавна (зелёная)
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(spawnPosition, 0.5f);

        // Линия движения (жёлтая)
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(spawnPosition, moveDirection.normalized * Mathf.Abs(despawnX - spawnPosition.x));

        // Зона удаления (красная)
        Gizmos.color = Color.red;
        Vector3 despawnPosition = new Vector3(despawnX, spawnPosition.y, spawnPosition.z);
        Gizmos.DrawWireSphere(despawnPosition, 0.5f);
    }

    // Публичные методы для внешнего управления
    public int GetActiveObjectsCount() => activeObjects.Count;
    public void SetMoveSpeed(float speed) => moveSpeed = speed;
    public void SetSpawnInterval(float interval) => spawnInterval = Mathf.Max(0.1f, interval);
    public void SpawnObjectManually() => SpawnObject(spawnPosition);
    public void ClearAllObjects()
    {
        foreach (GameObject obj in activeObjects)
        {
            if (obj != null)
            {
                Destroy(obj);
            }
        }
        activeObjects.Clear();
        objectSpeeds.Clear();
    }
}
