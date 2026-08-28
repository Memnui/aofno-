using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class RCCarController : MonoBehaviour
{
    [Header("Спрайты выключенной машинки")]
    public Sprite offSprite;

    [Header("Спрайты включённой машинки")]
    public Sprite onUp;
    public Sprite onDown;
    public Sprite onLeft;
    public Sprite onRight;
    public Sprite onUpLeft;
    public Sprite onUpRight;
    public Sprite onDownLeft;
    public Sprite onDownRight;

    [Header("Движение")]
    public float moveSpeed = 3f;

    [Header("Физика")]
    public PhysicsMaterial2D carPhysicsMaterial;

    private Rigidbody2D _rb;
    private SpriteRenderer _sr;
    private Collider2D _physicsCollider;
    private Vector2 _moveInput;
    private Vector2 _lastDir = Vector2.down;
    private bool _isConnected = false;
    private bool _isControlled = false;

    public bool IsConnected => _isConnected;
    public bool IsControlled => _isControlled;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _sr = GetComponent<SpriteRenderer>();

        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // Находим физический коллайдер (не триггер) на этом объекте
        Collider2D[] colliders = GetComponents<Collider2D>();
        foreach (var col in colliders)
        {
            if (!col.isTrigger)
            {
                _physicsCollider = col;
                break;
            }
        }

        // Если физического коллайдера нет — добавляем
        if (_physicsCollider == null)
        {
            var box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = false;
            _physicsCollider = box;
            Debug.Log("[RCCar] Автоматически добавлен физический BoxCollider2D");
        }

        if (offSprite != null)
            _sr.sprite = offSprite;
    }

    public void Connect()
    {
        _isConnected = true;
        UpdateSprite();
    }

    public void Disconnect()
    {
        _isConnected = false;
        _isControlled = false;
        _moveInput = Vector2.zero;
        _rb.linearVelocity = Vector2.zero;
        if (offSprite != null)
            _sr.sprite = offSprite;
    }

    public void StartControl()
    {
        if (!_isConnected) return;
        _isControlled = true;
    }

    public void StopControl()
    {
        _isControlled = false;
        _moveInput = Vector2.zero;
        _rb.linearVelocity = Vector2.zero;
    }

    private void Update()
    {
        if (!_isControlled) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        float x = 0f;
        float y = 0f;

        if (keyboard[Key.A].isPressed || keyboard[Key.LeftArrow].isPressed) x -= 1f;
        if (keyboard[Key.D].isPressed || keyboard[Key.RightArrow].isPressed) x += 1f;
        if (keyboard[Key.W].isPressed || keyboard[Key.UpArrow].isPressed) y += 1f;
        if (keyboard[Key.S].isPressed || keyboard[Key.DownArrow].isPressed) y -= 1f;

        _moveInput = new Vector2(x, y).normalized;

        if (_moveInput.sqrMagnitude > 0.01f)
        {
            _lastDir = _moveInput;
            UpdateSprite();
        }
    }

    private void FixedUpdate()
    {
        if (!_isControlled)
        {
            _rb.linearVelocity = Vector2.zero;
            return;
        }

        _rb.linearVelocity = _moveInput * moveSpeed;
    }

    private void UpdateSprite()
    {
        if (!_isConnected) return;

        float x = _lastDir.x;
        float y = _lastDir.y;

        Sprite spriteToSet = null;

        if (x > 0.1f && y > 0.1f) spriteToSet = onUpRight;
        else if (x < -0.1f && y > 0.1f) spriteToSet = onUpLeft;
        else if (x > 0.1f && y < -0.1f) spriteToSet = onDownRight;
        else if (x < -0.1f && y < -0.1f) spriteToSet = onDownLeft;
        else if (x > 0.1f) spriteToSet = onRight;
        else if (x < -0.1f) spriteToSet = onLeft;
        else if (y > 0.1f) spriteToSet = onUp;
        else if (y < -0.1f) spriteToSet = onDown;

        if (spriteToSet != null)
            _sr.sprite = spriteToSet;
        else if (onDown != null)
            _sr.sprite = onDown;
    }
}