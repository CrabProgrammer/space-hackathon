using UnityEngine;

/// <summary>
/// Категории уровней
/// </summary>
public enum LevelCategoryType
{
    Uncategorized,
    Labyrinths,
    Turrets,
    Robots,
    Fire
}

/// <summary>
/// Компонент для указания категории уровня.
/// Добавьте этот компонент к корневому объекту префаба уровня.
/// </summary>
public class LevelCategory : MonoBehaviour
{
    [Header("Category")]
    [Tooltip("Категория уровня")]
    public LevelCategoryType category = LevelCategoryType.Uncategorized;

    /// <summary>
    /// Получить название категории в виде строки
    /// </summary>
    public string GetCategoryName()
    {
        return category.ToString();
    }
}
