using UnityEngine;

// Просто маркер-компонент для стены
// Весь физический блок — через Collider2D на том же объекте
[RequireComponent(typeof(Collider2D))]
public class Wall : MonoBehaviour
{
    // Стена ничего не делает сама по себе —
    // она просто имеет Collider2D (не триггер) и спрайт.
    // Можно расширить: тип материала, звук шагов рядом и т.д.

    private void Awake()
    {
        var col = GetComponent<Collider2D>();
        col.isTrigger = false; // Убеждаемся что не триггер
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.5f, 0.3f, 0.1f, 0.5f);
        var col = GetComponent<Collider2D>();
        if (col != null)
            Gizmos.DrawCube(transform.position, transform.localScale);
    }
#endif
}