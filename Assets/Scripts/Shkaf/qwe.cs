using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(AudioSource))]
public class HidingSpot : MonoBehaviour
{
    [Header("Спрайты")]
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite occupiedSprite;
    [SerializeField] private Sprite barricadedSprite;

    [Header("Точка выхода")]
    [SerializeField] private Transform exitPoint;

    [Header("Управление")]
    [SerializeField] private Key interactKey = Key.Space;
    [SerializeField] private Key barricadeKey = Key.F;
    [SerializeField] private float interactionCooldown = 0.5f;

    [Header("Звуки")]
    [SerializeField] private AudioClip barricadeSound;
    [SerializeField] private AudioClip breakSound;
    [Range(0, 1)][SerializeField] private float volume = 1f;

    [Header("Настройки лома и досок")]
    [SerializeField] private ItemData boardItemData;
    [SerializeField] private GameObject itemPickupPrefab;
    [SerializeField] private Transform boardDropPoint;

    [Header("Камера (Осмотр)")]
    [SerializeField] private float maxPeekDistance = 4f;
    [SerializeField] private float cameraReturnSpeed = 15f;
    [SerializeField] private float transitionDuration = 0.2f;

    public bool isBarricaded = false;
    public bool IsBarricaded => isBarricaded;

    // Компоненты
    private SpriteRenderer _spriteRenderer;
    private AudioSource _audioSource;
    private GameObject _player;
    private Player _playerController;
    private SpriteRenderer _playerSpriteRenderer;
    private Collider2D _playerCollider;
    private Camera _mainCamera;

    // Флаги
    private bool _playerInRange;
    private bool _isOccupied;
    private float _cooldownTimer;
    private bool _isPeeking;
    private bool _isCameraTransitioning;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.spatialBlend = 1f;
        _audioSource.playOnAwake = false;
    }

    void Start()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _mainCamera = Camera.main;

        if (exitPoint == null)
        {
            exitPoint = new GameObject("ExitPoint").transform;
            exitPoint.parent = transform;
            exitPoint.localPosition = new Vector3(0, -1f, 0);
        }
        RefreshSprite();
    }

    void Update()
    {
        if (Time.timeScale == 0f || _playerController == null) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (_cooldownTimer > 0) _cooldownTimer -= Time.deltaTime;

        // ЛОГИКА КОГДА ИГРОК ВНУТРИ
        if (_isOccupied)
        {
            if (keyboard[interactKey].wasPressedThisFrame && _cooldownTimer <= 0)
                ExitHidingSpot();

            // Чтение зажатия ЛКМ для осмотра
            if (Mouse.current != null)
                _isPeeking = Mouse.current.leftButton.isPressed;

            return;
        }

        // ЛОГИКА СНАРУЖИ
        if (_playerInRange && !_isOccupied)
        {
            // Поставить доску на F
            if (keyboard[barricadeKey].wasPressedThisFrame && _cooldownTimer <= 0)
                TryBarricade();

            // Залезть на Пробел (только если не заколочено)
            if (keyboard[interactKey].wasPressedThisFrame && _cooldownTimer <= 0 && !isBarricaded)
                EnterHidingSpot();
        }
    }

    // ВЫЗЫВАЕТСЯ ИЗ PLAYER.CS ПОСЛЕ ЗАПОЛНЕНИЯ ПОЛОСКИ
    public void Unbarricade()
    {
        isBarricaded = false;
        _cooldownTimer = interactionCooldown;
        PlaySound(breakSound);
        DropBoard();
        RefreshSprite();
    }

    private void TryBarricade()
    {
        ItemData item = _playerController.GetCurrentSelectedItem();
        if (item != null && item.isBoard)
        {
            isBarricaded = true;
            _playerController.RemoveItemFromInventory(_playerController.GetSelectedSlotIndex());
            _cooldownTimer = interactionCooldown;
            PlaySound(barricadeSound);
            RefreshSprite();
        }
    }

    private void EnterHidingSpot()
    {
        _isOccupied = true;
        _cooldownTimer = interactionCooldown;
        _isPeeking = false;

        if (_playerController != null) _playerController.ForceStop();

        // Отключаем скрипт плавной камеры, чтобы шкаф управлял камерой сам
        if (SmoothCamera2D.Instance != null) SmoothCamera2D.Instance.enabled = false;

        _player.transform.position = transform.position;
        if (_playerSpriteRenderer != null) _playerSpriteRenderer.enabled = false;
        if (_playerCollider != null) _playerCollider.enabled = false;

        StartCoroutine(MoveCameraToSpot());
        RefreshSprite();
    }

    private void ExitHidingSpot()
    {
        _isOccupied = false;
        _cooldownTimer = interactionCooldown;
        _isPeeking = false;

        _player.transform.position = (exitPoint != null) ? exitPoint.position : transform.position + Vector3.down;

        if (_playerSpriteRenderer != null) _playerSpriteRenderer.enabled = true;
        if (_playerCollider != null) _playerCollider.enabled = true;

        if (_playerController != null) _playerController.ExitHiding();

        // Возвращаем контроль камере
        if (SmoothCamera2D.Instance != null)
        {
            SmoothCamera2D.Instance.enabled = true;
            SmoothCamera2D.Instance.ExitHidingMode();
        }

        RefreshSprite();
    }

    private IEnumerator MoveCameraToSpot()
    {
        _isCameraTransitioning = true;
        Vector3 startPos = _mainCamera.transform.position;
        Vector3 endPos = new Vector3(transform.position.x, transform.position.y, startPos.z);
        float elapsed = 0;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            _mainCamera.transform.position = Vector3.Lerp(startPos, endPos, Mathf.SmoothStep(0, 1, elapsed / transitionDuration));
            yield return null;
        }
        _mainCamera.transform.position = endPos;
        _isCameraTransitioning = false;
    }

    // --- ВОТ ЭТОТ МЕТОД ОТВЕЧАЕТ ЗА ОСМОТР (ЛКМ) ---
    void LateUpdate()
    {
        if (!_isOccupied || _isCameraTransitioning || _mainCamera == null) return;

        float cameraZ = _mainCamera.transform.position.z;

        if (_isPeeking)
        {
            // Рассчитываем направление мыши относительно центра экрана
            Vector3 mouseScreen = Mouse.current.position.ReadValue();
            float screenX = (mouseScreen.x / Screen.width) * 2f - 1f;
            float screenY = (mouseScreen.y / Screen.height) * 2f - 1f;
            Vector2 direction = Vector2.ClampMagnitude(new Vector2(screenX, screenY), 1f);

            // Сдвигаем камеру в сторону мыши
            Vector3 targetPeekPos = new Vector3(
                transform.position.x + direction.x * maxPeekDistance,
                transform.position.y + direction.y * maxPeekDistance,
                cameraZ
            );
            _mainCamera.transform.position = targetPeekPos;
        }
        else
        {
            // Плавно возвращаем камеру в центр шкафа
            Vector3 centerPos = new Vector3(transform.position.x, transform.position.y, cameraZ);
            _mainCamera.transform.position = Vector3.Lerp(_mainCamera.transform.position, centerPos, cameraReturnSpeed * Time.deltaTime);
        }
    }

    private void RefreshSprite()
    {
        if (_spriteRenderer == null) return;
        if (isBarricaded) _spriteRenderer.sprite = barricadedSprite;
        else if (_isOccupied) _spriteRenderer.sprite = occupiedSprite;
        else _spriteRenderer.sprite = closedSprite;
    }

    private void DropBoard()
    {
        if (boardItemData != null && itemPickupPrefab != null)
        {
            Vector3 spawnPos = boardDropPoint != null ? boardDropPoint.position : transform.position + Vector3.down * 0.5f;
            GameObject droppedItem = Instantiate(itemPickupPrefab, spawnPos, Quaternion.identity);
            droppedItem.GetComponent<ItemPickup>()?.Init(boardItemData);
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && _audioSource != null) _audioSource.PlayOneShot(clip, volume);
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
        if (other.CompareTag("Player") && !_isOccupied) _playerInRange = false;
    }
}