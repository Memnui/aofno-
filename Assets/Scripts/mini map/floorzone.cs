using UnityEngine;

/// <summary>
/// Вешается на GameObject с триггером — невидимая зона этажа.
/// Когда игрок входит в неё, система знает на каком этаже он находится.
///
/// НАСТРОЙКА В UNITY:
///  1) Создай пустой GameObject на каждый этаж/территорию.
///  2) Добавь BoxCollider2D (Is Trigger = true) — охватывает всю площадь этажа.
///  3) Добавь этот скрипт.
///  4) Укажи Floor Index (0 = первый этаж, 1 = второй и т.д.)
///  5) Убедись, что этот индекс совпадает с floorIndex в MinimapData.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class FloorZone : MonoBehaviour
{
    [Tooltip("Индекс этажа: 0 = первый, 1 = второй и т.д.")]
    public int floorIndex = 0;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

#if UNITY_EDITOR
    [ContextMenu("Скопировать границы в MinimapData")]
    private void CopyBoundsToMinimapData()
    {
        var col = GetComponent<Collider2D>();
        if (col == null) return;

        Bounds b = col.bounds;
        Debug.Log($"worldMinX: {b.min.x}  worldMaxX: {b.max.x}\n" +
                  $"worldMinY: {b.min.y}  worldMaxY: {b.max.y}");
    }
#endif

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            FloorTracker.CurrentFloorIndex = floorIndex;
        }
    }
}