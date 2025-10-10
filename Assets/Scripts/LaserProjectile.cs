using UnityEngine;
using UnityEngine.SceneManagement;

public class LaserProjectile : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 15f; // Скорость полёта лазера

    [Header("Lifetime")]
    [SerializeField] private float lifetime = 5f; // Время жизни лазера (секунды)

    private float spawnTime;

    // Установить скорость лазера (вызывается турелью)
    public void SetSpeed(float newSpeed)
    {
        speed = newSpeed;
    }

    void Start()
    {
        spawnTime = Time.time;

        // Находим все коллайдеры в дочерних объектах и добавляем к ним обработчик
        Collider[] childColliders = GetComponentsInChildren<Collider>();
        foreach (Collider col in childColliders)
        {
            // Добавляем компонент-передатчик столкновений
            LaserCollisionForwarder forwarder = col.gameObject.AddComponent<LaserCollisionForwarder>();
            forwarder.parentLaser = this;
        }
    }

    // Обработка столкновения (вызывается из дочернего объекта)
    public void OnChildCollision(Collider other)
    {
        // Игнорируем столкновение с турелями
        if (other.CompareTag("Turret"))
        {
            return;
        }

        // Проверяем столкновение с игроком
        if (other.CompareTag("Player"))
        {
            Debug.Log("Лазер попал в игрока! Перезагрузка сцены...");
            ReloadScene();
            return;
        }

        // Уничтожаем лазер при любом столкновении
        Destroy(gameObject);
    }

    void Update()
    {
        // Движение вперёд
        transform.position += transform.forward * speed * Time.deltaTime;

        // Уничтожаем лазер по истечении времени жизни
        if (Time.time - spawnTime >= lifetime)
        {
            Destroy(gameObject);
        }
    }


    private void ReloadScene()
    {
        // Получаем текущую активную сцену и перезагружаем её
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }
}

// Вспомогательный класс для перенаправления столкновений с дочернего объекта
public class LaserCollisionForwarder : MonoBehaviour
{
    [HideInInspector]
    public LaserProjectile parentLaser;

    void OnTriggerEnter(Collider other)
    {
        if (parentLaser != null)
        {
            parentLaser.OnChildCollision(other);
        }
    }
}
