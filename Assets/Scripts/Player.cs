using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using TMPro;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
[RequireComponent(typeof(AudioSource))]
public class Player : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float boxMoveSpeed = 1.2f; // Скорость в коробке

    [Header("Crouch")]
    [SerializeField] private Key crouchKey = Key.LeftCtrl;
    [SerializeField] private float crouchSpeed = 1.3f;
    [SerializeField] private Vector2 crouchColliderSize = new Vector2(0.5f, 0.4f);
    [SerializeField] private Vector2 crouchColliderOffset = new Vector2(0f, -0.1f);
    [SerializeField] private string crouchColliderLayer = "PlayerCrouch";

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaDrainRate = 25f;
    [SerializeField] private float staminaRechargeRate = 40f; // Больше не используется — регенерация теперь через quickStaminaFillRate (см. ниже). Оставлено, чтобы не потерять значение в старых сценах.
    [SerializeField] private float staminaRechargeDelay = 1.0f;
    [SerializeField] private float quickStaminaFillRate = 150f; // скорость плавного топ-апа до 100% (быстрее обычного restore)
    [SerializeField] private StaminaBar staminaBar;
    [SerializeField] private MinimapUI minimapUI;

    [Header("Audio")]
    [SerializeField] private AudioClip[] footstepSounds;
    [SerializeField] private float stepIntervalWalk = 0.5f;
    [SerializeField] private float stepIntervalRun = 0.3f;

    [Header("Tape Recorder")]
    [SerializeField][Range(0f, 1f)] private float inventoryTapeRecorderVolume = 0.35f;

    [Header("Sprites")]
    [SerializeField] private PlayerSprites defaultSprites;
    [SerializeField] private Sprite dialogueSprite;

    [Header("Interaction")]
    public Key interactKey = Key.E;
    public Key dropKey = Key.Q;
    public Key tapeRecorderToggleKey = Key.F;
    public float dropSpread = 1.5f;
    public float slotIdleTime = 3.0f;

    [Header("Inventory Data")]
    public Transform dropPoint;
    public GameObject worldItemPrefab;

    [Header("Перетаскивание предметов")]
    [SerializeField] private Key dragKey = Key.E;

    private DraggableItem _nearbyDraggableItem;

    [Header("Inventory Visuals")]
    public Image[] slotBackgrounds;
    public Image[] slotIcons;
    public TextMeshProUGUI[] slotNames;
    public Color normalTextColor = Color.white;
    public Color selectedTextColor = Color.yellow;
    public Sprite normalSlotSprite;
    public Sprite selectedSlotSprite;

    [Header("UI Animation")]
    public float slotAnimSpeed = 15f;
    public float slotAnimScale = 1.2f;
    public float fadeSpeed = 5f;

    [Header("System")]
    public GameObject pauseMenuUI;
    public GameObject pauseOverlayObject;

    // ── Кэшированные компоненты ──
    private Rigidbody2D _rb;
    private SpriteRenderer _sr;
    private AudioSource _audioSource;
    private AudioSource _tapeRecorderAudioSource;
    private Keyboard _keyboard;
    private Collider2D _collider;

    // ── Присед: сохранённые исходные параметры коллайдера ──
    private Vector2 _defaultColliderSize;
    private Vector2 _defaultColliderOffset;
    private int _defaultLayer;
    private int _crouchLayer;

    // ── Движение ──
    private Vector2 _moveInput;
    private Vector2 _lastMoveDir = Vector2.down;
    private readonly List<Key> _horizontalKeys = new List<Key>(4);
    private readonly List<Key> _verticalKeys = new List<Key>(4);

    // ── Состояния ──
    [HideInInspector] public bool isMovementLocked;
    private bool _isInDialogue;
    private bool _isHiding;
    private bool _isRunning;
    private bool _isExhausted;
    private bool _isIdleMode;
    private bool _isInBox; // Находится ли игрок в коробке
    private bool _isCrouching; // Находится ли игрок в приседе

    // ── Буст скорости от еды ──
    private float _speedBoostMultiplier = 1f;
    private Coroutine _speedBoostCoroutine;
    public float SpeedBoostMultiplier => _speedBoostMultiplier;
    public bool IsSpeedBoosted => _speedBoostMultiplier > 1f;

    public bool IsInDialogue => _isInDialogue;
    public bool IsHiding => _isHiding;
    public bool IsMovementLocked => isMovementLocked;
    public bool IsMoving => _moveInput.sqrMagnitude > 0.01f;
    public bool IsRunning => _isRunning;
    public bool IsInBox => _isInBox;
    public bool IsCrouching => _isCrouching;

    // ── Таймеры ──
    private float _interactionCooldown;
    private float _currentStamina;
    private float _lastStaminaUI;
    private float _rechargeTimer;
    private float _stepTimer;
    private float _slotIdleTimer;
    public float CurrentStamina => _currentStamina;

    // ── Спрайты ──
    private PlayerSprites _currentSprites;
    private Sprite _spriteBeforeDialogue;

    // ── Инвентарь ──
    private ItemData[] _inventoryData;
    private int _selectedSlotIndex;

    // ── Взаимодействие ──
    private readonly List<ItemPickup> _itemsNearby = new List<ItemPickup>(10);
    private NPCDialogue _npcInRange;
    private HidingSpot _hidingSpotInRange;
    private Door _doorInRange;

    // ── Корутины ──
    private Coroutine _fadeCoroutine;
    private Coroutine _slotAnimCoroutine;
    private IEnumerator PerformLongAction(float duration, System.Action onComplete)
    {
        isMovementLocked = true;
        _rb.linearVelocity = Vector2.zero;

        if (ProgressIndicator.Instance != null) ProgressIndicator.Instance.Show();

        float timer = 0;
        while (timer < duration)
        {
            // Прерывание, если игрок отпустил кнопку F
            if (!_keyboard[tapeRecorderToggleKey].isPressed)
            {
                if (ProgressIndicator.Instance != null) ProgressIndicator.Instance.Hide();
                isMovementLocked = false;
                yield break;
            }

            timer += Time.deltaTime;
            if (ProgressIndicator.Instance != null) ProgressIndicator.Instance.UpdateProgress(timer / duration);
            yield return null;
        }

        if (ProgressIndicator.Instance != null) ProgressIndicator.Instance.Hide();
        isMovementLocked = false;
        onComplete?.Invoke();
    }
    // ─────────────────────────────────────────────
    // AWAKE / START
    // ─────────────────────────────────────────────


    private void Awake()
    {
        CacheComponents();
        InitializePhysics();
        InitializeInventory();
        InitializeStamina();

        if (defaultSprites != null)
            _currentSprites = defaultSprites;

        Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 0;
    }

    private void CacheComponents()
    {
        _rb = GetComponent<Rigidbody2D>();
        _sr = GetComponent<SpriteRenderer>();
        _audioSource = GetComponent<AudioSource>();
        _collider = GetComponent<Collider2D>();

        // Присед — сохраняем исходные габариты коллайдера
        if (_collider is BoxCollider2D box)
        {
            _defaultColliderSize = box.size;
            _defaultColliderOffset = box.offset;
        }
        else if (_collider is CapsuleCollider2D cap)
        {
            _defaultColliderSize = cap.size;
            _defaultColliderOffset = cap.offset;
        }
        else
        {
            Debug.LogWarning("Player: коллайдер не BoxCollider2D и не CapsuleCollider2D — присед не сможет менять его размер.");
        }

        _defaultLayer = gameObject.layer;
        _crouchLayer = LayerMask.NameToLayer(crouchColliderLayer);
        if (_crouchLayer == -1)
            Debug.LogWarning($"Player: слой '{crouchColliderLayer}' не найден. Создай его в Project Settings > Tags and Layers, иначе присед будет работать только визуально, без прохождения через потайные стены.");

        _tapeRecorderAudioSource = gameObject.AddComponent<AudioSource>();
        _tapeRecorderAudioSource.spatialBlend = 1f;
        _tapeRecorderAudioSource.minDistance = 1f;
        _tapeRecorderAudioSource.maxDistance = 15f;
        _tapeRecorderAudioSource.loop = true;
        _tapeRecorderAudioSource.playOnAwake = false;
        _tapeRecorderAudioSource.volume = inventoryTapeRecorderVolume;
    }

    private void InitializePhysics()
    {
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void InitializeInventory()
    {
        int slotCount = slotBackgrounds?.Length ?? 4;
        _inventoryData = new ItemData[slotCount];
    }

    private void InitializeStamina()
    {
        _currentStamina = maxStamina;
        _lastStaminaUI = _currentStamina;
    }

    private void Start()
    {
        SelectSlot(0);
        ResetSlotTimer();
        RefreshInventoryUI();

        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
        if (pauseOverlayObject != null) pauseOverlayObject.SetActive(false);

        if (staminaBar)
        {
            staminaBar.SetMaxStamina(maxStamina);
            staminaBar.SetStamina(_currentStamina, maxStamina);
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
    }

    // ─────────────────────────────────────────────
    // UPDATE / FIXED UPDATE
    // ─────────────────────────────────────────────

    private void Update()
    {
        _keyboard = Keyboard.current;
        if (_keyboard == null) return;

        if (PauseMenu.IsGamePaused)
        {
            _horizontalKeys.Clear();
            _verticalKeys.Clear();
            _moveInput = Vector2.zero;
            _isRunning = false;
            return;
        }

        float dt = Time.deltaTime;
        UpdateTimers(dt);

        if (_isHiding)
        {
            UpdateStamina(false, false, dt);
            return;
        }

        if (isMovementLocked || _isInDialogue)
        {
            StopMovement();
            UpdateStamina(false, false, dt);
            return;
        }

        HandleMovementInput();
        UpdateRunning();
        UpdateCrouch();
        UpdateStamina(_isRunning, IsMoving, dt);

        if (IsMoving)
        {
            _lastMoveDir = _moveInput.normalized;
            UpdateSprite(_lastMoveDir.x, _lastMoveDir.y);
            HandleFootsteps(dt);
        }
        else if (_isCrouching)
        {
            // Обновляем сприт статичного приседа, даже если игрок стоит на месте
            UpdateSprite(_lastMoveDir.x, _lastMoveDir.y);
        }

        HandleInteractionInput();
        UpdateSortingOrder();
    }

    private void FixedUpdate()
    {
        if (_rb.bodyType != RigidbodyType2D.Dynamic) return;

        if (PauseMenu.IsGamePaused || isMovementLocked || _isInDialogue || _isHiding)
        {
            _rb.linearVelocity = Vector2.zero;
            return;
        }

        // Фрагмент из FixedUpdate()
        float currentSpeed = walkSpeed;
        if (_isInBox) currentSpeed = boxMoveSpeed;
        else if (_isCrouching) currentSpeed = crouchSpeed;
        else if (_isRunning) currentSpeed = runSpeed;


        currentSpeed *= _speedBoostMultiplier;
        _rb.linearVelocity = _moveInput * currentSpeed; _rb.linearVelocity = _moveInput * currentSpeed;
    }

    // ─────────────────────────────────────────────
    // ЛОГИКА ПРИСЕДА
    // ─────────────────────────────────────────────

    private void UpdateCrouch()
    {
        bool wantsCrouch = _keyboard[crouchKey].isPressed;

        // В коробке присед не действует — там своя логика
        if (_isInBox)
        {
            if (_isCrouching) SetCrouch(false);
            return;
        }

        // Присед отменяет бег
        if (wantsCrouch && _isRunning)
            _isRunning = false;

        if (wantsCrouch != _isCrouching)
            SetCrouch(wantsCrouch);
    }

    private void SetCrouch(bool state)
    {
        _isCrouching = state;

        // Коллайдер
        if (_collider is BoxCollider2D box)
        {
            box.size = state ? crouchColliderSize : _defaultColliderSize;
            box.offset = state ? crouchColliderOffset : _defaultColliderOffset;
        }
        else if (_collider is CapsuleCollider2D cap)
        {
            cap.size = state ? crouchColliderSize : _defaultColliderSize;
            cap.offset = state ? crouchColliderOffset : _defaultColliderOffset;
        }

        // Слой — для физического прохождения через потайные стены
        if (_crouchLayer != -1)
            gameObject.layer = state ? _crouchLayer : _defaultLayer;

        // Сразу обновляем спрайт под текущее направление
        UpdateSprite(_lastMoveDir.x, _lastMoveDir.y);
    }

    // ─────────────────────────────────────────────
    // ЛОГИКА КОРОБКИ
    // ─────────────────────────────────────────────

    private void EnterBox(ItemData boxData)
    {
        if (_isInBox) return;

        // На всякий случай выходим из приседа перед входом в коробку
        if (_isCrouching) SetCrouch(false);

        _isInBox = true;
        _isRunning = false;

        if (boxData.boxSprite != null)
            _sr.sprite = boxData.boxSprite;

        if (SmoothCamera2D.Instance != null)
            SmoothCamera2D.Instance.SetBoxZoom(true);

        Debug.Log("Игрок спрятался в коробку");
    }

    public void ExitBox()
    {
        if (!_isInBox) return;
        _isInBox = false;

        if (SmoothCamera2D.Instance != null)
            SmoothCamera2D.Instance.SetBoxZoom(false);

        // Обновляем визуализацию, чтобы вернуть обычный спрайт игрока
        UpdateHeldItemSprites(GetCurrentSelectedItem());

        Debug.Log("Игрок вылез из коробки");
    }

    // ─────────────────────────────────────────────
    // ПАУЗА
    // ─────────────────────────────────────────────

    public void OnGamePaused()
    {
        if (pauseMenuUI != null) pauseMenuUI.SetActive(true);
        if (pauseOverlayObject != null) pauseOverlayObject.SetActive(true);

        _horizontalKeys.Clear();
        _verticalKeys.Clear();
        _moveInput = Vector2.zero;
        _isRunning = false;

        PauseTapeRecorder();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
    }

    public void UnpauseFromMenu()
    {
        if (pauseOverlayObject != null) pauseOverlayObject.SetActive(false);
        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);

        _horizontalKeys.Clear();
        _verticalKeys.Clear();
        _moveInput = Vector2.zero;
        _isRunning = false;

        ResumeTapeRecorder();

        if (_rb != null)
        {
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.linearVelocity = Vector2.zero;
            _rb.WakeUp();
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
    }

    private void PauseTapeRecorder()
    {
        for (int i = 0; i < _inventoryData.Length; i++)
        {
            ItemData item = _inventoryData[i];
            if (item == null || !item.isTapeRecorder || !item.isPlaying) continue;

            if (_tapeRecorderAudioSource != null &&
                _tapeRecorderAudioSource.isPlaying)
                _tapeRecorderAudioSource.Pause();
            return;
        }
    }

    private void ResumeTapeRecorder()
    {
        for (int i = 0; i < _inventoryData.Length; i++)
        {
            ItemData item = _inventoryData[i];
            if (item == null || !item.isTapeRecorder || !item.isPlaying) continue;

            if (_tapeRecorderAudioSource != null)
                _tapeRecorderAudioSource.UnPause();
            return;
        }
    }

    // ─────────────────────────────────────────────
    // ТАЙМЕРЫ
    // ─────────────────────────────────────────────

    private void UpdateTimers(float dt)
    {
        if (_interactionCooldown > 0)
            _interactionCooldown -= dt;

        if (_slotIdleTimer > 0)
        {
            _slotIdleTimer -= dt;
            if (_slotIdleTimer <= 0 && !_isIdleMode)
            {
                if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = StartCoroutine(FadeToIdleAnimation());
            }
        }
    }

    // ─────────────────────────────────────────────
    // ДВИЖЕНИЕ
    // ─────────────────────────────────────────────

    private void HandleMovementInput()
    {
        _horizontalKeys.RemoveAll(k => !_keyboard[k].isPressed);
        _verticalKeys.RemoveAll(k => !_keyboard[k].isPressed);

        UpdateKeyList(_keyboard.aKey, Key.A, _horizontalKeys);
        UpdateKeyList(_keyboard.dKey, Key.D, _horizontalKeys);
        UpdateKeyList(_keyboard.leftArrowKey, Key.LeftArrow, _horizontalKeys);
        UpdateKeyList(_keyboard.rightArrowKey, Key.RightArrow, _horizontalKeys);
        UpdateKeyList(_keyboard.wKey, Key.W, _verticalKeys);
        UpdateKeyList(_keyboard.sKey, Key.S, _verticalKeys);
        UpdateKeyList(_keyboard.upArrowKey, Key.UpArrow, _verticalKeys);
        UpdateKeyList(_keyboard.downArrowKey, Key.DownArrow, _verticalKeys);

        float x = GetAxisFromKeys(_horizontalKeys, Key.D, Key.RightArrow);
        float y = GetAxisFromKeys(_verticalKeys, Key.W, Key.UpArrow);
        _moveInput = new Vector2(x, y).normalized;
    }

    private void UpdateKeyList(
        UnityEngine.InputSystem.Controls.KeyControl keyControl,
        Key keyData,
        List<Key> list)
    {
        if (keyControl.isPressed && !list.Contains(keyData))
            list.Add(keyData);
        else if (!keyControl.isPressed)
            list.Remove(keyData);
    }

    private float GetAxisFromKeys(List<Key> keys, Key positive1, Key positive2)
    {
        if (keys.Count == 0) return 0f;
        Key last = keys[keys.Count - 1];
        return (last == positive1 || last == positive2) ? 1f : -1f;
    }

    private void UpdateRunning()
    {
        bool runAttempt = _keyboard.leftShiftKey.isPressed ||
                          _keyboard.rightShiftKey.isPressed;

        // Если в коробке и нажал бег — вылезаем
        if (_isInBox && runAttempt && IsMoving)
        {
            ExitBox();
            return;
        }

        if (_currentStamina <= 0f && !_isExhausted)
        {
            _isExhausted = true;
            _rechargeTimer = staminaRechargeDelay;
        }
        else if (_isExhausted && _currentStamina > 10f)
        {
            _isExhausted = false;
        }

        _isRunning = runAttempt && IsMoving && !_isExhausted && !_isInBox && !_isCrouching;
    }

    private void StopMovement()
    {
        _isRunning = false;
        _moveInput = Vector2.zero;
        _horizontalKeys.Clear();
        _verticalKeys.Clear();
        _stepTimer = 0;
    }

    // ─────────────────────────────────────────────
    // ИНВЕНТАРЬ
    // ─────────────────────────────────────────────

    public ItemData GetInventorySlot(int index)
    {
        return (index >= 0 && index < _inventoryData.Length)
            ? _inventoryData[index]
            : null;
    }

    public bool HasFreeSlot()
    {
        for (int i = 0; i < _inventoryData.Length; i++)
            if (_inventoryData[i] == null) return true;
        return false;
    }

    public bool AddItemToInventory(ItemData item)
    {
        if (item == null) return false;
        for (int i = 0; i < _inventoryData.Length; i++)
        {
            if (_inventoryData[i] != null) continue;
            _inventoryData[i] = item;
            UpdateSlotIcon(i);
            if (i == _selectedSlotIndex)
            {
                UpdateHeldItemSprites(item);
                if (minimapUI != null)
                    minimapUI.OnInventorySelectionChanged(item);
            }
            return true;
        }
        return false;
    }

    public bool RemoveItemFromInventory(int index)
    {
        if (index < 0 || index >= _inventoryData.Length ||
            _inventoryData[index] == null) return false;

        _inventoryData[index] = null;
        UpdateSlotIcon(index);

        if (index == _selectedSlotIndex)
        {
            UpdateHeldItemSprites(null);
            if (minimapUI != null)
                minimapUI.OnInventorySelectionChanged(null);
        }

        return true;
    }

    /// <summary>Полностью очищает инвентарь (используется при загрузке сохранения).</summary>
    public void ClearInventory()
    {
        for (int i = 0; i < _inventoryData.Length; i++)
            RemoveItemFromInventory(i);
    }

    public int InventorySize => _inventoryData.Length;
    public ItemData GetCurrentSelectedItem() => GetInventorySlot(_selectedSlotIndex);
    public int GetSelectedSlotIndex() => _selectedSlotIndex;

    // ─────────────────────────────────────────────
    // ЕДА
    // ─────────────────────────────────────────────

    /// <summary>
    /// Съедает предмет: убирает из инвентаря и из мира, выдаёт временный буст скорости.
    /// Вызывается по завершении удержания F (см. PerformLongAction в HandleInteractionInput).
    /// </summary>
    private void EatItem(ItemData item, int slotIndex)
    {
        // Защита: если слот за время удержания F вдруг изменился
        // (например, предмет был удалён другим путём), ищем предмет заново.
        if (slotIndex < 0 || slotIndex >= _inventoryData.Length ||
            _inventoryData[slotIndex] != item)
        {
            slotIndex = -1;
            for (int i = 0; i < _inventoryData.Length; i++)
            {
                if (_inventoryData[i] == item) { slotIndex = i; break; }
            }
        }

        if (slotIndex == -1) return; // Предмета уже нет в инвентаре — есть нечего

        // Если у предмета был активный мировой инстанс (на всякий случай) — уничтожаем
        if (item.worldInstance != null)
        {
            Destroy(item.worldInstance);
            item.worldInstance = null;
        }

        if (item.eatSound != null)
            _audioSource.PlayOneShot(item.eatSound, 0.7f);

        RemoveItemFromInventory(slotIndex);

        // Если стамина не полная — плавно и быстро заливаем её до 100%
        if (item.staminaRestoreAmount > 0f && _currentStamina < maxStamina)
            FillStaminaSmoothly();

        ApplySpeedBoost(item.speedBoostMultiplier, item.speedBoostDuration);
    }

    /// <summary>
    /// Выдаёт временный множитель скорости. Повторный вызов перезаписывает
    /// текущий буст (не суммируется) — новая еда просто обновляет длительность/силу.
    /// </summary>
    public void ApplySpeedBoost(float multiplier, float duration)
    {
        if (_speedBoostCoroutine != null) StopCoroutine(_speedBoostCoroutine);
        _speedBoostCoroutine = StartCoroutine(SpeedBoostRoutine(multiplier, duration));
    }

    private IEnumerator SpeedBoostRoutine(float multiplier, float duration)
    {
        _speedBoostMultiplier = Mathf.Max(0.01f, multiplier);
        yield return new WaitForSeconds(duration);
        _speedBoostMultiplier = 1f;
        _speedBoostCoroutine = null;
    }

    private void UpdateSlotIcon(int index)
    {
        if (index < 0 || index >= slotIcons.Length ||
            slotIcons[index] == null) return;

        ItemData data = _inventoryData[index];
        Image icon = slotIcons[index];
        icon.enabled = data != null;

        if (data != null)
        {
            if (data.isTapeRecorder)
            {
                if (data.isPlaying && data.playingSprite != null)
                    icon.sprite = data.playingSprite;
                else if (data.insertedCassette != null &&
                         data.withCassetteSprite != null)
                    icon.sprite = data.withCassetteSprite;
                else if (data.emptySprite != null)
                    icon.sprite = data.emptySprite;
                else
                    icon.sprite = data.icon;
            }
            else
            {
                icon.sprite = data.icon;
            }
            icon.color = Color.white;
        }
        else
        {
            icon.sprite = null;
            icon.color = Color.clear;
        }

        if (slotNames != null && index < slotNames.Length &&
            slotNames[index] != null)
        {
            slotNames[index].enabled =
                data != null && !string.IsNullOrEmpty(data.displayName);
            slotNames[index].text = data?.displayName ?? "";
            bool isSelected = index == _selectedSlotIndex && !_isIdleMode;
            slotNames[index].color =
                isSelected ? selectedTextColor : normalTextColor;
        }
    }

    private void RefreshInventoryUI()
    {
        for (int i = 0; i < slotIcons.Length; i++)
            UpdateSlotIcon(i);
    }

    public void UpdateHeldItemSprites(ItemData item)
    {
        if (_isInBox) return;

        SetPlayerSprites(item?.overridePlayerSprites ?? defaultSprites);
    }


    // ─────────────────────────────────────────────
    // СЛОТЫ UI
    // ─────────────────────────────────────────────

    private void ResetSlotTimer()
    {
        _slotIdleTimer = slotIdleTime;
        if (!_isIdleMode) return;

        _isIdleMode = false;
        if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
        UpdateAllSlotsVisuals();
        foreach (var bg in slotBackgrounds)
            if (bg) bg.color = Color.white;
    }

    private IEnumerator FadeToIdleAnimation()
    {
        _isIdleMode = true;
        Image targetBg = slotBackgrounds[_selectedSlotIndex];
        if (!targetBg) yield break;

        yield return FadeAlpha(targetBg, 1f, 0f);
        UpdateAllSlotsVisuals();
        yield return FadeAlpha(targetBg, 0f, 1f);
        targetBg.color = Color.white;
    }

    private IEnumerator FadeAlpha(Image target, float from, float to)
    {
        float t = 0;
        Color c = target.color;
        while (t < 1)
        {
            t += Time.unscaledDeltaTime * fadeSpeed;
            c.a = Mathf.Lerp(from, to, t);
            target.color = c;
            yield return null;
        }
    }

    private void UpdateAllSlotsVisuals()
    {
        for (int i = 0; i < slotBackgrounds.Length; i++)
        {
            if (!slotBackgrounds[i]) continue;
            bool isSelected = !_isIdleMode && i == _selectedSlotIndex;
            slotBackgrounds[i].sprite =
                isSelected ? selectedSlotSprite : normalSlotSprite;
            slotBackgrounds[i].rectTransform.localScale = Vector3.one;

            if (slotNames != null && i < slotNames.Length &&
                slotNames[i] != null)
                slotNames[i].color =
                    isSelected ? selectedTextColor : normalTextColor;
        }
    }

    private void SelectSlot(int index)
    {
        if (index < 0 || index >= _inventoryData.Length ||
            _selectedSlotIndex == index) return;

        if (_isInBox) ExitBox(); // Вылезаем из коробки при смене слота

        _selectedSlotIndex = index;
        ResetSlotTimer();
        UpdateAllSlotsVisuals();

        if (_slotAnimCoroutine != null) StopCoroutine(_slotAnimCoroutine);
        _slotAnimCoroutine = StartCoroutine(
            PulseSlotAnimation(slotBackgrounds[index].rectTransform));

        UpdateHeldItemSprites(_inventoryData[index]);

        if (minimapUI != null)
            minimapUI.OnInventorySelectionChanged(_inventoryData[index]);
    }

    private IEnumerator PulseSlotAnimation(RectTransform target)
    {
        Vector3 original = Vector3.one;
        Vector3 peak = Vector3.one * slotAnimScale;
        float t = 0;

        while (t < 1)
        {
            t += Time.unscaledDeltaTime * slotAnimSpeed;
            target.localScale = Vector3.Lerp(original, peak, t);
            yield return null;
        }
        t = 0;
        while (t < 1)
        {
            t += Time.unscaledDeltaTime * slotAnimSpeed;
            target.localScale = Vector3.Lerp(peak, original, t);
            yield return null;
        }
        target.localScale = original;
    }

    // ─────────────────────────────────────────────
    // ВЗАИМОДЕЙСТВИЕ
    // ─────────────────────────────────────────────

    private void HandleInteractionInput()
    {
        if (_interactionCooldown > 0) return;

        // Выбор слота цифрами
        if (_keyboard.digit1Key.wasPressedThisFrame) SelectSlot(0);
        else if (_keyboard.digit2Key.wasPressedThisFrame) SelectSlot(1);
        else if (_keyboard.digit3Key.wasPressedThisFrame) SelectSlot(2);
        else if (_keyboard.digit4Key.wasPressedThisFrame) SelectSlot(3);

        // F — доска / магнитофон / КОРОБКА
        if (_keyboard[tapeRecorderToggleKey].wasPressedThisFrame)
        {
            ItemData currentItem = GetCurrentSelectedItem();

            // 1. КОРОБКА
            if (currentItem != null && currentItem.isBox)
            {
                if (!_isInBox)
                {
                    // ИСПРАВЛЕНИЕ: Заходим в коробку только если НЕ бежим в данный момент
                    if (!_isRunning)
                    {
                        EnterBox(currentItem);
                    }
                    else
                    {
                        Debug.Log("Нельзя спрятаться на бегу!");
                    }
                }
                else
                {
                    ExitBox();
                }

                _interactionCooldown = 0.3f;
                return;
            }

            // ЕДА: удержание F запускает индикатор прогресса, съедаем по завершению
            if (currentItem != null && currentItem.isFood)
            {
                int slotToEat = _selectedSlotIndex;
                StartCoroutine(PerformLongAction(
                    currentItem.eatDuration,
                    () => EatItem(currentItem, slotToEat)));

                _interactionCooldown = 0.3f;
                return;
            }


            // ЛОГИКА ЛОМА (Crowbar)
            if (currentItem != null && currentItem.isCrowbar)
            {
                // Шкаф
                if (_hidingSpotInRange != null && _hidingSpotInRange.IsBarricaded)
                {
                    StartCoroutine(PerformLongAction(1.5f, () => _hidingSpotInRange.Unbarricade()));
                    _interactionCooldown = 0.3f;
                    return;
                }
                // Дверь
                if (_doorInRange != null && _doorInRange.IsBarricaded)
                {
                    StartCoroutine(PerformLongAction(1.5f, () => _doorInRange.Unbarricade()));
                    _interactionCooldown = 0.3f;
                    return;
                }
            }

            // 2. Планшет
            if (currentItem != null && currentItem.isTablet) { _interactionCooldown = 0.3f; return; }

            // 3. Доска у шкафа
            if (_hidingSpotInRange != null)
            {
                bool hasBoard = currentItem != null && currentItem.isBoard;
                if (hasBoard || _hidingSpotInRange.IsBarricaded) { _interactionCooldown = 0.3f; return; }
            }

            // 4. Доска у двери
            if (_doorInRange != null && !_doorInRange.IsOpen && currentItem != null && currentItem.isBoard && !_doorInRange.IsBarricaded)
            {
                if (_doorInRange.TryBarricade(currentItem)) RemoveItemFromInventory(_selectedSlotIndex);
                _interactionCooldown = 0.3f;
                return;
            }

            HandleTapeRecorderToggle();
            _interactionCooldown = 0.3f;
        }

        // E — подобрать / диалог / мусорка
        if (_keyboard[interactKey].wasPressedThisFrame)
        {
            ResetSlotTimer();
            if (_npcInRange) { _npcInRange.StartDialogue(); _interactionCooldown = 0.5f; return; }
            TryPickupNearestItem();
        }

        // Q — выбросить / мусорка
        if (_keyboard[dropKey].wasPressedThisFrame)
        {
            if (_isInBox) ExitBox();
            ResetSlotTimer();
            TryDropItem();
            _interactionCooldown = 0.2f;
        }
    }

    private void HandleTapeRecorderToggle()
    {
        ItemData currentItem = GetCurrentSelectedItem();
        if (currentItem == null || !currentItem.isTapeRecorder) return;

        if (currentItem.insertedCassette == null)
        {
            Debug.Log("Нет кассеты в магнитофоне!");
            return;
        }

        if (currentItem.isPlaying)
        {
            _tapeRecorderAudioSource.Stop();
            currentItem.isPlaying = false;
        }
        else
        {
            _tapeRecorderAudioSource.clip = currentItem.insertedCassette.cassetteTape;
            _tapeRecorderAudioSource.volume = inventoryTapeRecorderVolume;
            _tapeRecorderAudioSource.Play();
            currentItem.isPlaying = true;
        }

        UpdateSlotIcon(_selectedSlotIndex);
    }

    private void TryPickupNearestItem()
    {
        _itemsNearby.RemoveAll(item => item == null);
        if (_itemsNearby.Count == 0) return;

        ItemPickup closest = null;
        float minDist = float.MaxValue;

        foreach (var item in _itemsNearby)
        {
            if (item.isPickedUp) continue;
            float dist = Vector3.Distance(transform.position, item.transform.position);
            if (dist < minDist) { minDist = dist; closest = item; }
        }

        if (closest) TryPickupItem(closest);
    }

    private void TryPickupItem(ItemPickup item)
    {
        if (item.isPickedUp || item.itemData == null) return;

        int freeIndex = -1;
        for (int i = 0; i < _inventoryData.Length; i++)
            if (_inventoryData[i] == null) { freeIndex = i; break; }

        if (freeIndex == -1) return;

        if (item.itemData.isTapeRecorder)
        {
            var tr = item.GetComponent<TapeRecorderWorld>();
            if (tr != null)
            {
                if (item.itemData.isPlaying &&
                    item.itemData.insertedCassette != null)
                {
                    float pt = tr.GetPlaybackTime();
                    _tapeRecorderAudioSource.clip = item.itemData.insertedCassette.cassetteTape;
                    _tapeRecorderAudioSource.time = pt;
                    _tapeRecorderAudioSource.volume = inventoryTapeRecorderVolume;
                    _tapeRecorderAudioSource.Play();
                    tr.FadeOutAndStop(0.15f);
                }
                tr.OnPickedUp();
            }
        }

        item.isPickedUp = true;
        _inventoryData[freeIndex] = item.itemData;
        item.itemData.worldInstance = item.gameObject;
        item.gameObject.SetActive(false);
        _itemsNearby.Remove(item);
        UpdateSlotIcon(freeIndex);

        if (freeIndex == _selectedSlotIndex)
            UpdateHeldItemSprites(_inventoryData[freeIndex]);

        _interactionCooldown = 0.2f;
    }

    private void TryDropItem()
    {
        ItemData item = GetCurrentSelectedItem();
        if (item == null) return;

        if (item.isBoard && _hidingSpotInRange != null &&
            _hidingSpotInRange.IsBarricaded)
        {
            Debug.Log("[Player] Нельзя выбросить доску — она подпирает шкаф!");
            return;
        }

        Vector3 dropPos = CalculateDropPosition();
        bool wasPlaying = false;
        float playbackTime = 0f;

        if (item.isTapeRecorder && item.isPlaying)
        {
            playbackTime = _tapeRecorderAudioSource.time;
            wasPlaying = true;
            StartCoroutine(FadeOutInventoryTapeRecorder());
        }

        if (item.worldInstance)
        {
            item.worldInstance.transform.position = dropPos;
            item.worldInstance.SetActive(true);
            item.worldInstance.GetComponent<ItemPickup>()?.ResetPickup();

            // Применяем направленный спрайт
            if (item.hasDirectionalSprites)
            {
                var sr = item.worldInstance.GetComponent<SpriteRenderer>();
                if (sr != null) sr.sprite = GetDirectionalSprite(item);
            }

            if (item.isTapeRecorder && wasPlaying)
            {
                var tr = item.worldInstance.GetComponent<TapeRecorderWorld>();
                if (tr != null)
                    StartCoroutine(RestoreTapeRecorderPlayback(tr, playbackTime));
            }
            item.worldInstance = null;
        }
        else if (item.customPrefab)
        {
            GameObject dropped = Instantiate(item.customPrefab, dropPos, Quaternion.identity);
            var pickup = dropped.GetComponent<ItemPickup>();
            if (pickup != null) { pickup.Init(item); pickup.isPickedUp = false; }

            // Применяем направленный спрайт
            if (item.hasDirectionalSprites)
            {
                var sr = dropped.GetComponent<SpriteRenderer>();
                if (sr != null) sr.sprite = GetDirectionalSprite(item);
            }

            if (item.isTapeRecorder)
            {
                var tr = dropped.GetComponent<TapeRecorderWorld>();
                if (tr != null)
                {
                    tr.tapeRecorderData = item;
                    if (wasPlaying)
                        StartCoroutine(RestoreTapeRecorderPlayback(tr, playbackTime));
                }
            }
            item.worldInstance = dropped;
        }

        RemoveItemFromInventory(_selectedSlotIndex);
    }

    private Vector3 CalculateDropPosition()
    {
        Vector3 basePos = dropPoint ? dropPoint.position : transform.position;
        Vector2 randomDir = Random.insideUnitCircle;
        if (randomDir.sqrMagnitude < 0.3f)
            randomDir = Random.insideUnitCircle.normalized * 0.5f;

        return basePos
            + new Vector3(_lastMoveDir.x * 0.5f, _lastMoveDir.y * 0.5f, 0f)
            + new Vector3(randomDir.x * dropSpread, randomDir.y * dropSpread, 0f);
    }

    /// <summary>
    /// Возвращает спрайт предмета по последнему направлению движения игрока.
    /// Использует 8 направлений: вниз, вниз-влево, влево, вверх-влево,
    /// вверх, вверх-вправо, вправо, вниз-вправо.
    /// </summary>
    private Sprite GetDirectionalSprite(ItemData item)
    {
        Vector2 dir = _lastMoveDir;

        // Если игрок не двигался — вниз по умолчанию
        if (dir.sqrMagnitude < 0.01f)
            return item.spriteDown != null ? item.spriteDown : item.worldSprite;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        // Приводим к [0, 360)
        if (angle < 0) angle += 360f;

        // Разбиваем круг на 8 секторов по 45° каждый.
        // Угол 0° = вправо, идём против часовой стрелки.
        // Сектор:       угол
        // Вправо        337.5 – 22.5
        // Вверх-вправо  22.5  – 67.5
        // Вверх         67.5  – 112.5
        // Вверх-влево   112.5 – 157.5
        // Влево         157.5 – 202.5
        // Вниз-влево    202.5 – 247.5
        // Вниз          247.5 – 292.5
        // Вниз-вправо   292.5 – 337.5

        Sprite result;

        if (angle >= 337.5f || angle < 22.5f)
            result = item.spriteRight;
        else if (angle < 67.5f)
            result = item.spriteUpRight;
        else if (angle < 112.5f)
            result = item.spriteUp;
        else if (angle < 157.5f)
            result = item.spriteUpLeft;
        else if (angle < 202.5f)
            result = item.spriteLeft;
        else if (angle < 247.5f)
            result = item.spriteDownLeft;
        else if (angle < 292.5f)
            result = item.spriteDown;
        else
            result = item.spriteDownRight;

        // Если нужный направленный спрайт не заполнен — фолбэк на worldSprite
        return result != null ? result : item.worldSprite;
    }

    // ─────────────────────────────────────────────
    // СТАМИНА
    // ─────────────────────────────────────────────

    private void UpdateStamina(bool shouldDrain, bool isMoving, float dt)
    {
        if (shouldDrain)
        {
            _rechargeTimer = staminaRechargeDelay;
            _currentStamina = Mathf.Max(0f, _currentStamina - staminaDrainRate * dt);
        }
        else
        {
            _rechargeTimer = isMoving
                ? _rechargeTimer - dt
                : Mathf.Max(0f, _rechargeTimer - dt);

            // Быстрая плавная дозарядка до 100%, как только истёк таймер задержки.
            // quickStaminaFillRate специально выше обычного staminaRechargeRate,
            // чтобы неполная стамина быстро подтягивалась к максимуму.
            if (_rechargeTimer <= 0f)
                _currentStamina = Mathf.MoveTowards(
                    _currentStamina, maxStamina, quickStaminaFillRate * dt);
        }

        if (staminaBar && Mathf.Abs(_currentStamina - _lastStaminaUI) > 0.1f)
        {
            staminaBar.SetStamina(_currentStamina, maxStamina);
            _lastStaminaUI = _currentStamina;
        }
    }

    public void SetStamina(float stamina)
    {
        _currentStamina = Mathf.Clamp(stamina, 0f, maxStamina);
        if (staminaBar) staminaBar.SetStamina(_currentStamina, maxStamina);
    }

    /// <summary>
    /// Телепортирует игрока в указанную позицию (используется при загрузке сохранения).
    /// Синхронизирует Rigidbody2D, чтобы физика не "откатила" позицию на следующем шаге.
    /// </summary>
    public void SetPosition(Vector3 position)
    {
        transform.position = position;
        if (_rb != null)
        {
            _rb.position = position;
            _rb.linearVelocity = Vector2.zero;
        }
    }

    /// <summary>
    /// Быстро и плавно доливает стамину до максимума (100%), в отличие
    /// от обычного медленного восстановления через staminaRechargeRate.
    /// Используется едой с staminaRestoreAmount > 0.
    /// </summary>
    private Coroutine _quickStaminaFillCoroutine;

    public void FillStaminaSmoothly()
    {
        if (_quickStaminaFillCoroutine != null) StopCoroutine(_quickStaminaFillCoroutine);
        _quickStaminaFillCoroutine = StartCoroutine(QuickStaminaFillRoutine());
    }

    private IEnumerator QuickStaminaFillRoutine()
    {
        while (_currentStamina < maxStamina)
        {
            _currentStamina = Mathf.MoveTowards(_currentStamina, maxStamina, quickStaminaFillRate * Time.deltaTime);

            if (staminaBar)
            {
                staminaBar.SetStamina(_currentStamina, maxStamina);
                _lastStaminaUI = _currentStamina;
            }

            yield return null;
        }

        _currentStamina = maxStamina;
        if (staminaBar) staminaBar.SetStamina(_currentStamina, maxStamina);
        _lastStaminaUI = _currentStamina;
        _quickStaminaFillCoroutine = null;
    }

    // ─────────────────────────────────────────────
    // ЗВУК
    // ─────────────────────────────────────────────

    private void HandleFootsteps(float dt)
    {
        _stepTimer -= dt;
        if (_stepTimer > 0) return;

        if (footstepSounds?.Length > 0)
        {
            _audioSource.pitch = Random.Range(0.9f, 1.1f);
            _audioSource.PlayOneShot(
                footstepSounds[Random.Range(0, footstepSounds.Length)], 0.5f);
        }

        _stepTimer = _isRunning ? stepIntervalRun : stepIntervalWalk;
    }

    private IEnumerator FadeOutInventoryTapeRecorder()
    {
        float duration = 0.15f;
        float startVol = _tapeRecorderAudioSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            _tapeRecorderAudioSource.volume =
                Mathf.Lerp(startVol, 0f, elapsed / duration);
            yield return null;
        }

        _tapeRecorderAudioSource.Stop();
        _tapeRecorderAudioSource.volume = inventoryTapeRecorderVolume;
    }

    private IEnumerator RestoreTapeRecorderPlayback(
        TapeRecorderWorld tr, float playbackTime)
    {
        yield return null;
        if (tr.tapeRecorderData?.insertedCassette == null) yield break;

        var source = tr.GetComponent<AudioSource>();
        if (source == null) yield break;

        source.clip = tr.tapeRecorderData.insertedCassette.cassetteTape;
        source.time = playbackTime;
        source.volume = 0f;
        source.Play();

        float duration = 0.15f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            source.volume = Mathf.Lerp(0f, 1f, elapsed / duration);
            yield return null;
        }
        source.volume = 1f;
    }

    // ─────────────────────────────────────────────
    // СПРАЙТЫ
    // ─────────────────────────────────────────────

    private void UpdateSprite(float x, float y)
    {
        if (_isInDialogue || _isHiding || _isInBox || !_currentSprites) return;

        Sprite sprite;
        if (_isCrouching)
            sprite = GetCrouchSprite(x, y);
        else
            sprite = _isRunning ? GetRunSprite(x, y) : GetWalkSprite(x, y);

        if (sprite) _sr.sprite = sprite;
    }

    private Sprite GetRunSprite(float x, float y)
    {
        if (x > 0.1f && y > 0.1f) return _currentSprites.runUpRight;
        if (x < -0.1f && y > 0.1f) return _currentSprites.runUpLeft;
        if (x > 0.1f && y < -0.1f) return _currentSprites.runDownRight;
        if (x < -0.1f && y < -0.1f) return _currentSprites.runDownLeft;
        if (x > 0.1f) return _currentSprites.runRight;
        if (x < -0.1f) return _currentSprites.runLeft;
        if (y > 0.1f) return _currentSprites.runUp;
        if (y < -0.1f) return _currentSprites.runDown;
        return null;
    }

    private Sprite GetWalkSprite(float x, float y)
    {
        if (x > 0.1f && y > 0.1f) return _currentSprites.walkUpRight;
        if (x < -0.1f && y > 0.1f) return _currentSprites.walkUpLeft;
        if (x > 0.1f && y < -0.1f) return _currentSprites.walkDownRight;
        if (x < -0.1f && y < -0.1f) return _currentSprites.walkDownLeft;
        if (x > 0.1f) return _currentSprites.walkRight;
        if (x < -0.1f) return _currentSprites.walkLeft;
        if (y > 0.1f) return _currentSprites.walkUp;
        if (y < -0.1f) return _currentSprites.walkDown;
        return null;
    }

    private Sprite GetCrouchSprite(float x, float y)
    {
        if (x > 0.1f && y > 0.1f) return _currentSprites.crouchUpRight;
        if (x < -0.1f && y > 0.1f) return _currentSprites.crouchUpLeft;
        if (x > 0.1f && y < -0.1f) return _currentSprites.crouchDownRight;
        if (x < -0.1f && y < -0.1f) return _currentSprites.crouchDownLeft;
        if (x > 0.1f) return _currentSprites.crouchRight;
        if (x < -0.1f) return _currentSprites.crouchLeft;
        if (y > 0.1f) return _currentSprites.crouchUp;
        if (y < -0.1f) return _currentSprites.crouchDown;
        return _currentSprites.crouchDown; // сприт "присел на месте", смотрит вниз по умолчанию
    }

    private void UpdateSortingOrder()
    {
        _sr.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100);
    }

    public void SetPlayerSprites(PlayerSprites newSprites)
    {
        _currentSprites = newSprites;
        UpdateSprite(_lastMoveDir.x, _lastMoveDir.y);
    }

    // ─────────────────────────────────────────────
    // СОСТОЯНИЯ
    // ─────────────────────────────────────────────

    public void StartDialogueState()
    {
        _isInDialogue = true;
        isMovementLocked = true;
        StopMovement();
        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;
        _spriteBeforeDialogue = _sr.sprite;
    }

    public void EndDialogueState()
    {
        _isInDialogue = false;
        isMovementLocked = false;
        _interactionCooldown = 0.5f;
        if (_spriteBeforeDialogue) _sr.sprite = _spriteBeforeDialogue;
        _rb.bodyType = RigidbodyType2D.Dynamic;
    }

    public void ForceStop()
    {
        _isHiding = true;
        isMovementLocked = true;
        StopMovement();
        _rb.linearVelocity = Vector2.zero;
        _rb.bodyType = RigidbodyType2D.Kinematic;
    }

    public void ExitHiding()
    {
        _isHiding = false;
        isMovementLocked = false;
        StopMovement();
        _rb.bodyType = RigidbodyType2D.Dynamic;
        _rb.WakeUp();
    }

    // ─────────────────────────────────────────────
    // ТРИГГЕРЫ
    // ─────────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        // --- ДОБАВИТЬ ПРОВЕРКУ ---
        if (other.TryGetComponent<DraggableItem>(out var dragItem))
            _nearbyDraggableItem = dragItem;
        // -------------------------

        var item = other.GetComponent<ItemPickup>();
        if (item && !_itemsNearby.Contains(item)) _itemsNearby.Add(item);

        var npc = other.GetComponent<NPCDialogue>();
        if (npc) _npcInRange = npc;

        var hidingSpot = other.GetComponent<HidingSpot>();
        if (hidingSpot) _hidingSpotInRange = hidingSpot;

        var door = other.GetComponent<Door>();
        if (door) _doorInRange = door;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        // --- ДОБАВИТЬ ПРОВЕРКУ ---
        if (other.TryGetComponent<DraggableItem>(out var dragItem) && _nearbyDraggableItem == dragItem)
            _nearbyDraggableItem = null;
        // -------------------------

        var item = other.GetComponent<ItemPickup>();
        if (item) _itemsNearby.Remove(item);

        var npc = other.GetComponent<NPCDialogue>();
        if (npc && _npcInRange == npc) _npcInRange = null;

        var hidingSpot = other.GetComponent<HidingSpot>();
        if (hidingSpot && _hidingSpotInRange == hidingSpot)
            _hidingSpotInRange = null;

        var door = other.GetComponent<Door>();
        if (door && _doorInRange == door) _doorInRange = null;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus) StopMovement();
    }
}