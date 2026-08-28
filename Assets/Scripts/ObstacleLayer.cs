using UnityEngine;

public class ObstacleLayer : MonoBehaviour
{
    // Этот скрипт служит только меткой. 
    // Главное, чтобы у объекта был установлен Sorting Layer (например, ForegroundObstacles)
    // и отсутствовал скрипт, позволяющий его подобрать.

    [Header("Слой перекрытия")]
    [Tooltip("Неподбираемые предметы должны находиться на более высоком Sorting Layer.")]
    public int sortingOrder = 10;

    void Start()
    {
        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            // Устанавливаем высокий порядок сортировки, чтобы гарантировать перекрытие
            renderer.sortingOrder = sortingOrder;
        }
    }
}