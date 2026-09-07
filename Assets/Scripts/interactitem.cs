using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class DraggableItem : MonoBehaviour
{
    private Rigidbody2D _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.freezeRotation = true;

        // Сильное сопротивление качению, чтобы комод не скользил по инерции как по льду
        _rb.linearDamping = 15f;

        // По умолчанию намертво зафиксирован
        _rb.bodyType = RigidbodyType2D.Kinematic;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Если в зону комода вошел игрок (проверяем наличие скрипта Player)
        if (other.TryGetComponent<Player>(out _))
        {
            _rb.bodyType = RigidbodyType2D.Dynamic; // Разрешаем физике толкать предмет
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        // Когда игрок отходит
        if (other.TryGetComponent<Player>(out _))
        {
            _rb.linearVelocity = Vector2.zero; // Гасим остаточную скорость
            _rb.angularVelocity = 0f;
            _rb.bodyType = RigidbodyType2D.Kinematic; // Снова замораживаем
        }
    }
}