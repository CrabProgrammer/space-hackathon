using UnityEngine;

public class RobotActivationTrigger : MonoBehaviour
{
    [Header("Trigger Settings")]
    [SerializeField] private bool activateOnce = true; // Активировать роботов только один раз
    [SerializeField] private string playerTag = "Player"; // Тег игрока

    private bool hasActivated = false;

    void OnTriggerEnter(Collider other)
    {
        // Проверяем, что это игрок
        if (other.CompareTag(playerTag))
        {
            // Если уже активировали и нужно активировать только один раз - выходим
            if (hasActivated && activateOnce)
            {
                return;
            }

            ActivateRobots();
            hasActivated = true;

            Debug.Log($"Игрок вошёл в зону активации роботов: {gameObject.name}");
        }
    }

    void ActivateRobots()
    {
        // Находим всех роботов в родительском объекте или его детях
        RobotController[] robots = GetComponentsInParent<RobotController>(true);

        if (robots.Length == 0)
        {
            // Если не нашли в родителе, ищем в том же объекте и детях
            robots = transform.parent != null
                ? transform.parent.GetComponentsInChildren<RobotController>(true)
                : GetComponentsInChildren<RobotController>(true);
        }

        int activatedCount = 0;
        foreach (RobotController robot in robots)
        {
            robot.Activate();
            activatedCount++;
        }

        Debug.Log($"Активировано {activatedCount} роботов через триггер {gameObject.name}");
    }

    // Визуализация триггерной зоны
    void OnDrawGizmos()
    {
        Gizmos.color = hasActivated ? Color.gray : Color.yellow;

        // Рисуем границы триггера
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            if (col is BoxCollider boxCollider)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawWireCube(boxCollider.center, boxCollider.size);
            }
            else if (col is SphereCollider sphereCollider)
            {
                Gizmos.DrawWireSphere(transform.position + sphereCollider.center, sphereCollider.radius);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = hasActivated ? new Color(0.5f, 0.5f, 0.5f, 0.3f) : new Color(1f, 1f, 0f, 0.3f);

        // Рисуем заполненную область триггера
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            if (col is BoxCollider boxCollider)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawCube(boxCollider.center, boxCollider.size);
            }
            else if (col is SphereCollider sphereCollider)
            {
                Gizmos.DrawSphere(transform.position + sphereCollider.center, sphereCollider.radius);
            }
        }
    }
}
