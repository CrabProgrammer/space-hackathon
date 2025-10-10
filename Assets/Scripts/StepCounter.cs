using UnityEngine;
using TMPro;

public class StepCounter : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private TextMeshProUGUI stepText;

    private float startZPosition;
    private float maxZPosition;
    private int steps;

    private void Start()
    {
        if (player != null)
        {
            startZPosition = player.position.z;
            maxZPosition = player.position.z;
        }

        steps = 0;
        UpdateStepText();
    }

    private void Update()
    {
        if (player == null)
            return;

        float currentZ = player.position.z;

        // Обновляем максимальную позицию только если игрок продвинулся вперёд
        if (currentZ > maxZPosition)
        {
            maxZPosition = currentZ;
        }

        // Считаем шаги от стартовой позиции до максимальной достигнутой
        steps = Mathf.FloorToInt(maxZPosition - startZPosition);

        UpdateStepText();
    }

    private void UpdateStepText()
    {
        if (stepText != null)
        {
            stepText.text = $"Steps: {steps}";
        }
    }
}
