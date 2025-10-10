using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class FireHazard : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private string playerTag = "Player"; // Тег игрока
    [SerializeField] private float reloadDelay = 1f; // Задержка перед перезагрузкой сцены

    private bool isTriggered = false;

    void OnTriggerEnter(Collider other)
    {
        // Проверяем, что это игрок и ещё не сработало
        if (!isTriggered && other.CompareTag(playerTag))
        {
            isTriggered = true;
            Debug.Log($"Игрок наступил на огонь! Перезагрузка через {reloadDelay} сек...");
            StartCoroutine(ReloadSceneAfterDelay());
        }
    }

    private IEnumerator ReloadSceneAfterDelay()
    {
        // Ждём заданное время
        yield return new WaitForSeconds(reloadDelay);

        // Перезагружаем сцену
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    // Визуализация в редакторе
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);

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
