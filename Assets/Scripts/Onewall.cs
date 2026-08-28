using UnityEngine;

public class SmoothOneWay : MonoBehaviour
{
    private Collider2D _wallCollider;
    private Collider2D _playerCollider;

    [Header("Настройка стороны")]
    public Vector2 solidDirection = Vector2.down; // В какую сторону стена "твердая"

    void Start()
    {
        _wallCollider = GetComponent<Collider2D>();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) _playerCollider = player.GetComponent<Collider2D>();
    }

    void Update()
    {
        if (_playerCollider == null) return;

        // Вектор от стены к игроку
        Vector2 relativePos = (Vector2)_playerCollider.transform.position - (Vector2)transform.position;

        // Проверка: находится ли игрок со стороны "прохода"
        // Если скалярное произведение отрицательное, значит игрок сзади
        bool isBehind = Vector2.Dot(relativePos, solidDirection) < -0.1f;

        // Вместо выключения коллайдера, мы говорим физике игнорировать столкновения
        // Это не вызывает эффекта "выталкивания"
        Physics2D.IgnoreCollision(_playerCollider, _wallCollider, isBehind);
    }
}