using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(200)]
public class HidingBed : MonoBehaviour
{
    [Header("Спрайты")]
    [SerializeField] private Sprite normalBedSprite;     // Обычный вид кровати
    [SerializeField] private Sprite occupiedBedSprite;   // Вид, когда игрок внутри (опционально)

    [Header("Точки")]
    [SerializeField] private Transform exitPoint;        // Точка появления игрока при выходе

    [Header("Управление")]
    [SerializeField] private Key interactKey = Key.Space;
    [SerializeField] private float interactionCooldown = 0.5f;

    [Header("Камера (Осмотр)")]
    [SerializeField] private float maxPeekDistance = 4f;   // Радиус обзора камерой
    [SerializeField] private float cameraReturnSpeed = 3f; // Скорость возврата камеры

    // Компоненты
    private SpriteRenderer _spriteRenderer;
    private GameObject _player;
    private Player _playerController;
    private SpriteRenderer _playerSpriteRenderer;
    private Collider2D _playerCollider;
    private Camera _mainCamera;

    // Состояния
    private bool _playerInRange;
    private bool _isOccupied;
    private float _cooldownTimer;
    private bool _isPeeking;

    void Start()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _mainCamera = Camera.main;

        // Если точка выхода не назначена, создаем её автоматически
        if (exitPoint == null)
        {
            GameObject exit = new GameObject("ExitPoint");
            exit.transform.parent = transform;
            exit.transform.localPosition = new Vector3(0, -1f, 0);
            exitPoint = exit.transform;
        }

        RefreshSprite();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (_cooldownTimer > 0) _cooldownTimer -= Time.deltaTime;

        bool interactPressed = keyboard[interactKey].wasPressedThisFrame;

        if (_isOccupied)
        {
            // Выход из-под кровати
            if (interactPressed && _cooldownTimer <= 0)
            {
                ExitBed();
            }

            // Осмотр по зажатию ЛКМ
            var mouse = Mouse.current;
            if (mouse != null) _isPeeking = mouse.leftButton.isPressed;
        }
        else if (_playerInRange && interactPressed && _cooldownTimer <= 0)
        {
            // Вход под кровать
            EnterBed();
        }
    }

    private void EnterBed()
    {
        _isOccupied = true;
        _cooldownTimer = interactionCooldown;

        if (_playerController != null) _playerController.ForceStop();

        // Скрываем игрока и отключаем его колайдер
        _player.transform.position = transform.position;
        if (_playerSpriteRenderer != null) _playerSpriteRenderer.enabled = false;
        if (_playerCollider != null) _playerCollider.enabled = false;

        // Включаем режим скрытности для камеры (если есть SmoothCamera2D)
        if (SmoothCamera2D.Instance != null)
            SmoothCamera2D.Instance.EnterHidingMode(transform.position, maxPeekDistance, cameraReturnSpeed);

        RefreshSprite();
    }

    private void ExitBed()
    {
        _isOccupied = false;
        _cooldownTimer = interactionCooldown;

        // Возвращаем игрока в точку выхода
        _player.transform.position = exitPoint.position;
        if (_playerSpriteRenderer != null) _playerSpriteRenderer.enabled = true;
        if (_playerCollider != null) _playerCollider.enabled = true;

        if (_playerController != null) _playerController.ExitHiding();

        // Возвращаем камеру в обычный режим
        if (SmoothCamera2D.Instance != null)
            SmoothCamera2D.Instance.ExitHidingMode();

        RefreshSprite();
    }

    private void RefreshSprite()
    {
        if (_spriteRenderer == null) return;

        // Меняем спрайт в зависимости от того, занята кровать или нет
        if (_isOccupied && occupiedBedSprite != null)
            _spriteRenderer.sprite = occupiedBedSprite;
        else
            _spriteRenderer.sprite = normalBedSprite;
    }

    private void LateUpdate()
    {
        if (!_isOccupied || _mainCamera == null) return;

        float cameraZ = _mainCamera.transform.position.z;

        if (_isPeeking)
        {
            // Логика "выглядывания" за мышкой
            Vector3 mouseScreen = Mouse.current.position.ReadValue();
            float screenX = (mouseScreen.x / Screen.width) * 2f - 1f;
            float screenY = (mouseScreen.y / Screen.height) * 2f - 1f;

            Vector2 direction = Vector2.ClampMagnitude(new Vector2(screenX, screenY), 1f);
            Vector2 offset = direction * maxPeekDistance;

            _mainCamera.transform.position = new Vector3(
                transform.position.x + offset.x,
                transform.position.y + offset.y,
                cameraZ
            );
        }
        else
        {
            // Плавный возврат камеры к центру кровати
            Vector3 targetPos = new Vector3(transform.position.x, transform.position.y, cameraZ);
            _mainCamera.transform.position = Vector3.MoveTowards(
                _mainCamera.transform.position, targetPos, cameraReturnSpeed * Time.deltaTime);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerInRange = true;
            _player = other.gameObject;
            _playerController = _player.GetComponent<Player>();
            _playerSpriteRenderer = _player.GetComponent<SpriteRenderer>();
            _playerCollider = _player.GetComponent<Collider2D>();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !_isOccupied)
            _playerInRange = false;
    }

    private void OnDrawGizmosSelected()
    {
        // Отрисовка радиуса камеры в эдиторе
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, maxPeekDistance);

        if (exitPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(exitPoint.position, 0.2f);
        }
    }
}