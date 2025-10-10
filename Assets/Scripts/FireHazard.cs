using UnityEngine;
using System.Collections;

public class FireHazard : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private string playerTag = "Player"; // Тег игрока
    [SerializeField] private float deathDelay = 1f; // Задержка перед показом окна смерти

    private bool isTriggered = false;

    void OnTriggerEnter(Collider other)
    {
        // Проверяем, что это игрок и ещё не сработало
        if (!isTriggered && other.CompareTag(playerTag))
        {
            isTriggered = true;
            Debug.Log("Игрок получил урон от огня!");

            // Включаем анимацию смерти у игрока
            Animator playerAnimator = other.GetComponentInChildren<Animator>();
            if (playerAnimator != null)
            {
                int isMovingHash = Animator.StringToHash("IsMoving");
                int isFallingHash = Animator.StringToHash("IsFalling");
                playerAnimator.SetBool(isMovingHash, false);
                playerAnimator.SetBool(isFallingHash, true);
            }

            StartCoroutine(ShowDeathWindowAfterDelay());
        }
    }

    private IEnumerator ShowDeathWindowAfterDelay()
    {
        // Ждём заданное время (для проигрывания анимации)
        yield return new WaitForSeconds(deathDelay);

        // Показываем окно смерти
        PauseUIController pauseController = FindFirstObjectByType<PauseUIController>();
        if (pauseController != null)
        {
            pauseController.ShowDeathWindow();
        }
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
