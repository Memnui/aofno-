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

    [Header("Интерфейс и Вид от 1-го лица")]
    [SerializeField] private GameObject wardrobeUIOverlay; // Canvas с черной маской
    [SerializeField] private float hidingCamSize = 1.5f;   // Приближение камеры в шкафу
    [SerializeField] private float normalCamSize = 5f;     // Стандартный размер камеры
    [SerializeField] private float lookSpeed = 3f;         // Скорость поворота головы на A/D
    [SerializeField] private float maxLookOffset = 1.2f;   // Максимальный сдвиг взгляда влево/вправо

    [Header("Звуки")]
    [SerializeField] private AudioClip barricadeSound;
    [SerializeField] private AudioClip breakSound;
    [Range(0, 1)][SerializeField] private float volume = 1f;

    [Header("Настройки лома и досок")]
    [SerializeField] private ItemData boardItemData;
    [SerializeField] private GameObject itemPickupPrefab;
    [SerializeField] private Transform boardDropPoint;

    [Header("Камера (Анимация перехода)")]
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

    // Флаги и переменные состояния
    private bool _playerInRange;
    private bool _isOccupied;
    private float _cooldownTimer;
    private bool _isCameraTransitioning;
    private float _currentLookOffset = 0f;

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

        if (_mainCamera != null && normalCamSize <= 0)
        {
            normalCamSize = _mainCamera.orthographicSize;
        }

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

            return;
        }

        // ЛОГИКА СНАРУЖИ
        if (_playerInRange && !_isOccupied)
        {
            // Поставить доску
            if (keyboard[barricadeKey].wasPressedThisFrame && _cooldownTimer <= 0)
                TryBarricade();

            // Залезть в шкаф (только если не заколочено)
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
        _currentLookOffset = 0f;

        if (_playerController != null) _playerController.ForceStop();

        // Отключаем внешнее управление камерой
        if (SmoothCamera2D.Instance != null) SmoothCamera2D.Instance.enabled = false;

        // Скрываем игрока
        _player.transform.position = transform.position;
        if (_playerSpriteRenderer != null) _playerSpriteRenderer.enabled = false;
        if (_playerCollider != null) _playerCollider.enabled = false;

        // Скрываем спрайт шкафа
        if (_spriteRenderer != null) _spriteRenderer.enabled = false;

        // Включаем маску UI
        if (wardrobeUIOverlay != null) wardrobeUIOverlay.SetActive(true);

        StartCoroutine(MoveCameraToSpot());
    }

    private void ExitHidingSpot()
    {
        _isOccupied = false;
        _cooldownTimer = interactionCooldown;

        // Выключаем UI маску
        if (wardrobeUIOverlay != null) wardrobeUIOverlay.SetActive(false);

        // Возвращаем позицию и видимость игрока
        _player.transform.position = (exitPoint != null) ? exitPoint.position : transform.position + Vector3.down;
        if (_playerSpriteRenderer != null) _playerSpriteRenderer.enabled = true;
        if (_playerCollider != null) _playerCollider.enabled = true;

        if (_playerController != null) _playerController.ExitHiding();

        // Возвращаем размер камеры к нормальному
        if (_mainCamera != null) _mainCamera.orthographicSize = normalCamSize;

        // Возвращаем контроль камере
        if (SmoothCamera2D.Instance != null)
        {
            SmoothCamera2D.Instance.enabled = true;
            SmoothCamera2D.Instance.ExitHidingMode();
        }

        // Проявляем шкаф обратно
        RefreshSprite();
    }

    private IEnumerator MoveCameraToSpot()
    {
        _isCameraTransitioning = true;
        Vector3 startPos = _mainCamera.transform.position;
        Vector3 endPos = new Vector3(transform.position.x, transform.position.y, startPos.z);
        float startSize = _mainCamera.orthographicSize;

        float elapsed = 0;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, elapsed / transitionDuration);

            _mainCamera.transform.position = Vector3.Lerp(startPos, endPos, t);
            _mainCamera.orthographicSize = Mathf.Lerp(startSize, hidingCamSize, t);
            yield return null;
        }

        _mainCamera.transform.position = endPos;
        _mainCamera.orthographicSize = hidingCamSize;
        _isCameraTransitioning = false;
    }

    // --- ОСМОТР НА A / D ИЗНУТРИ ШКАФА ---
    void LateUpdate()
    {
        if (!_isOccupied || _isCameraTransitioning || _mainCamera == null) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // Считываем нажатие A/D или стрелок влево/вправо
        float inputX = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) inputX -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) inputX += 1f;

        // Изменяем сдвиг взгляда
        _currentLookOffset += inputX * lookSpeed * Time.deltaTime;
        _currentLookOffset = Mathf.Clamp(_currentLookOffset, -maxLookOffset, maxLookOffset);

        // Обновляем позицию камеры относительно центра шкафа
        float cameraZ = _mainCamera.transform.position.z;
        Vector3 targetPos = new Vector3(transform.position.x + _currentLookOffset, transform.position.y, cameraZ);
        _mainCamera.transform.position = targetPos;
    }

    private void RefreshSprite()
    {
        if (_spriteRenderer == null) return;

        // Если игрок внутри, шкаф скрыт полностью
        if (_isOccupied)
        {
            _spriteRenderer.enabled = false;
            return;
        }

        _spriteRenderer.enabled = true;
        if (isBarricaded) _spriteRenderer.sprite = barricadedSprite;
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