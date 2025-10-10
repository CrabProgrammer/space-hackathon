using UnityEngine;
using UnityEngine.SceneManagement;

public class LaserProjectile : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 15f; // Скорость полёта лазера

    [Header("Lifetime")]
    [SerializeField] private float lifetime = 5f; // Время жизни лазера (секунды)
    [SerializeField] private float reloadDelay = 1f; // Задержка перед перезагрузкой при попадании

    private float spawnTime;
    private bool isReloading = false;

    // Установить скорость лазера (вызывается турелью)
    public void SetSpeed(float newSpeed)
    {
        speed = newSpeed;
    }

    void Start()
    {
        spawnTime = Time.time;

        // ОПТИМИЗАЦИЯ: Используем TryGetComponent для более быстрой проверки
        // Находим все коллайдеры в дочерних объектах и на самом объекте
        Collider[] childColliders = GetComponentsInChildren<Collider>(true);

        foreach (Collider col in childColliders)
        {
            // TryGetComponent быстрее чем GetComponent + null check
            if (!col.TryGetComponent<LaserCollisionForwarder>(out var existingForwarder))
            {
                // Добавляем компонент-передатчик столкновений
                LaserCollisionForwarder forwarder = col.gameObject.AddComponent<LaserCollisionForwarder>();
                forwarder.parentLaser = this;
            }
            else
            {
                // Обновляем ссылку на родительский лазер если forwarder уже есть
                existingForwarder.parentLaser = this;
            }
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
            if (!isReloading)
            {
                Debug.Log("Игрок получил урон от лазера!");
                isReloading = true;

                // Включаем анимацию смерти у игрока
                Animator playerAnimator = other.GetComponentInChildren<Animator>();
                if (playerAnimator != null)
                {
                    int isMovingHash = Animator.StringToHash("IsMoving");
                    int isFallingHash = Animator.StringToHash("IsFalling");
                    playerAnimator.SetBool(isMovingHash, false);
                    playerAnimator.SetBool(isFallingHash, true);
                }

                StartCoroutine(ReloadSceneAfterDelay());
            }
            return;
        }

        // Уничтожаем лазер при любом столкновении
        Destroy(gameObject);
    }

    // Корутина для перезагрузки с задержкой
    System.Collections.IEnumerator ReloadSceneAfterDelay()
    {
        // Ждём заданное время
        yield return new WaitForSeconds(reloadDelay);

        // Перезагружаем сцену
        ReloadScene();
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

    void OnCollisionEnter(Collision collision)
    {
        if (parentLaser != null)
        {
            parentLaser.OnChildCollision(collision.collider);
        }
    }
}
