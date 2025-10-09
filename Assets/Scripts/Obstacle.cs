using UnityEngine;

public class Obstacle : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2f;

    private void Update()
    {
        // Движение справа налево (перпендикулярно ground по оси X)
        transform.Translate(Vector3.left * moveSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Здесь можно добавить логику столкновения с игроком
            Debug.Log("Player hit obstacle!");
        }
    }
}
