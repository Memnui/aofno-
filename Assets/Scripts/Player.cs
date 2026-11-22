using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using TMPro;

[System.Serializable]
public struct SurfaceAudioGroup
{
    public SurfaceType surfaceType;
    public AudioClip[] walkSounds;
    public AudioClip[] runSounds;
    public AudioClip[] crouchSounds;
}

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
[RequireComponent(typeof(AudioSource))]
public class Player : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float boxMoveSpeed = 1.2f;

    [Header("Crouch")]
    [SerializeField] private Key crouchKey = Key.LeftCtrl;
    [SerializeField] private float crouchSpeed = 1.3f;
    [SerializeField] private Vector2 crouchColliderSize = new Vector2(0.5f, 0.4f);
    [SerializeField] private Vector2 crouchColliderOffset = new Vector2(0f, -0.1f);
    [SerializeField] private string crouchColliderLayer = "PlayerCrouch";

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaDrainRate = 25f;
    [SerializeField] private float staminaRechargeRate = 40f;
    [SerializeField] private float staminaRechargeDelay = 1.0f;
    [SerializeField] private float quickStaminaFillRate = 150f;
    [SerializeField] private StaminaBar staminaBar;
    [SerializeField] private MinimapUI minimapUI;

    [Header("Audio (Звуки шагов по поверхностям)")]
    [SerializeField] private SurfaceType defaultSurface = SurfaceType.Floor;
    [SerializeField] private List<SurfaceAudioGroup> surfaceAudioGroups = new List<SurfaceAudioGroup>();
    [SerializeField] private LayerMask surfaceLayerMask = ~0;

    [Header("Интервалы и громкость шагов")]
    [SerializeField] private float stepIntervalWalk = 0.5f;
    [SerializeField] private float stepIntervalRun = 0.3f;
    [SerializeField] private float stepIntervalCrouch = 0.7f;

    [Range(0f, 1f)][SerializeField] private float walkVolume = 0.5f;
    [Range(0f, 1f)][SerializeField] private float runVolume = 0.7f;
    [Range(0f, 1f)][SerializeField] private float crouchVolume = 0.2f;

    [Header("Tape Recorder")]
    [SerializeField][Range(0f, 1f)] private float inventoryTapeRecorderVolume = 0.35f;

    [Header("Sprites")]
    [SerializeField] private PlayerSprites defaultSprites;
    [SerializeField] private Sprite dialogueSprite;

    [Header("Interaction")]
    public Key interactKey = Key.E;
    public Key dropKey = Key.Q;
    public Key tapeRecorderToggleKey = Key.F;
    public float dropDistance = 1f;   // на каком расстоянии перед игроком появится предмет
    public float slotIdleTime = 3.0f;

    [Header("Inventory Data")]
    public Transform dropPoint;
    public GameObject worldItemPrefab;

    [Header("Перетаскивание предметов")]
    [SerializeField] private Key dragKey = Key.E;
    [SerializeField] private float dragSpeedMultiplier = 0.5f;

    private DraggableItem _currentDraggedItem;
    private DraggableItem _nearbyDraggableItem;

    [Header("Inventory Visuals")]
    public Image[] slotBackgrounds;
    public Image[] slotIcons;
    public TextMeshProUGUI[] slotNames;
    public Color normalTextColor = Color.white;
    public Color selectedTextColor = Color.yellow;
    public Sprite normalSlotSprite;
    public Sprite selectedSlotSprite;

    [Header("UI Dynamic Layout")]
    [SerializeField] private float targetSelectedScale = 1.3f;
    [SerializeField] private float pushApartDistance = 35f;
    [SerializeField] private float uiAnimationSpeed = 12f;
    public float fadeSpeed = 5f;

    [Header("Анимация иконки предмета")]
    [SerializeField] private float iconAnimDuration = 0.25f;
    [SerializeField] private float iconStartScale = 0.3f;
    [SerializeField] private float iconTargetScale = 1.0f;
    private Coroutine[] _iconAnimCoroutines;

    private Vector2[] _slotOriginalPositions;

    [Header("System")]
    public GameObject pauseMenuUI;
    public GameObject pauseOverlayObject;

    // ── Кэшированные компоненты ──
    private Rigidbody2D _rb;
    private SpriteRenderer _sr;
    private AudioSource _audioSource;
    private AudioSource _tapeRecorderAudioSource;
    private AudioSource _pickupAudioSource;   // отдельный источник для звука подбора, его никто не останавливает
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
    private bool _isInBox;
    private bool _isCrouching;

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
    private int _selectedSlotIndex = -1; // -1 означает, что ни один слот изначально не выбран

    // ── Взаимодействие ──
    private readonly List<ItemPickup> _itemsNearby = new List<ItemPickup>(10);
    private NPCDialogue _npcInRange;
    private HidingSpot _hidingSpotInRange;
    private Door _doorInRange;

    // ── Корутины ──
    private Coroutine _fadeCoroutine;
    private Coroutine _quickStaminaFillCoroutine;

    private IEnumerator PerformLongAction(float duration, System.Action onComplete)
    {
        isMovementLocked = true;
        _rb.linearVelocity = Vector2.zero;

        if (ProgressIndicator.Instance != null) ProgressIndicator.Instance.Show();

        float timer = 0;
        while (timer < duration)
        {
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
            Debug.LogWarning($"Player: слой '{crouchColliderLayer}' не найден. Создай его в Project Settings > Tags and Layers.");

        _tapeRecorderAudioSource = gameObject.AddComponent<AudioSource>();
        _tapeRecorderAudioSource.spatialBlend = 1f;
        _tapeRecorderAudioSource.minDistance = 1f;
        _tapeRecorderAudioSource.maxDistance = 15f;
        _tapeRecorderAudioSource.loop = true;
        _tapeRecorderAudioSource.playOnAwake = false;
        _tapeRecorderAudioSource.volume = inventoryTapeRecorderVolume;

        // Отдельный источник для звука подбора: его никто не останавливает
        _pickupAudioSource = gameObject.AddComponent<AudioSource>();
        _pickupAudioSource.spatialBlend = 0f;
        _pickupAudioSource.playOnAwake = false;
        _pickupAudioSource.loop = false;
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

        if (slotIcons != null)
        {
            _iconAnimCoroutines = new Coroutine[slotIcons.Length];
        }
    }

    private void InitializeStamina()
    {
        _currentStamina = maxStamina;
        _lastStaminaUI = _currentStamina;
    }

    private void Start()
    {
        if (slotBackgrounds != null && slotBackgrounds.Length > 0)
        {
            _slotOriginalPositions = new Vector2[slotBackgrounds.Length];
            for (int i = 0; i < slotBackgrounds.Length; i++)
            {
                if (slotBackgrounds[i] != null)
                {
                    _slotOriginalPositions[i] = slotBackgrounds[i].rectTransform.anchoredPosition;
                }
            }
        }

        // Изначально ни один слот не выбран
        _selectedSlotIndex = -1;
        ResetSlotTimer();
        UpdateAllSlotsVisuals();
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
            if (_audioSource.isPlaying) _audioSource.Stop();
            return;
        }

        float dt = Time.deltaTime;
        UpdateTimers(dt);
        UpdateInventoryDynamicUI(Time.unscaledDeltaTime);

        if (_isHiding)
        {
            if (_audioSource.isPlaying) _audioSource.Stop();
            UpdateStamina(false, false, dt);
            return;
        }

        if (isMovementLocked || _isInDialogue)
        {
            StopMovement();
            if (_audioSource.isPlaying) _audioSource.Stop();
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
        else
        {
            _stepTimer = 0f;
            if (_audioSource.isPlaying) _audioSource.Stop();

            if (_isCrouching)
            {
                UpdateSprite(_lastMoveDir.x, _lastMoveDir.y);
            }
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

        float currentSpeed = walkSpeed;
        if (_isInBox) currentSpeed = boxMoveSpeed;
        else if (_isCrouching) currentSpeed = crouchSpeed;
        else if (_isRunning) currentSpeed = runSpeed;

        currentSpeed *= _speedBoostMultiplier;

        if (_currentDraggedItem != null)
            currentSpeed *= dragSpeedMultiplier;

        _rb.linearVelocity = _moveInput * currentSpeed;
    }

    private void UpdateInventoryDynamicUI(float dt)
    {
        if (_slotOriginalPositions == null || _slotOriginalPositions.Length == 0) return;

        for (int i = 0; i < slotBackgrounds.Length; i++)
        {
            if (!slotBackgrounds[i]) continue;

            RectTransform rect = slotBackgrounds[i].rectTransform;

            Vector2 targetPos = _slotOriginalPositions[i];
            float targetScale = 1f;

            // Раздвигаем и масштабируем слоты только когда выбран какой-то конкретный слот
            if (!_isIdleMode && _selectedSlotIndex >= 0)
            {
                if (i == _selectedSlotIndex)
                {
                    targetScale = targetSelectedScale;
                }
                else
                {
                    if (i < _selectedSlotIndex)
                        targetPos.x -= pushApartDistance;
                    else if (i > _selectedSlotIndex)
                        targetPos.x += pushApartDistance;
                }
            }

            rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, targetPos, dt * uiAnimationSpeed);
            rect.localScale = Vector3.Lerp(rect.localScale, Vector3.one * targetScale, dt * uiAnimationSpeed);
        }
    }

    private void UpdateCrouch()
    {
        bool wantsCrouch = _keyboard[crouchKey].isPressed;

        if (_isInBox)
        {
            if (_isCrouching) SetCrouch(false);
            return;
        }

        if (wantsCrouch && _isRunning)
            _isRunning = false;

        if (wantsCrouch != _isCrouching)
            SetCrouch(wantsCrouch);
    }

    private void SetCrouch(bool state)
    {
        _isCrouching = state;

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

        if (_crouchLayer != -1)
            gameObject.layer = state ? _crouchLayer : _defaultLayer;

        UpdateSprite(_lastMoveDir.x, _lastMoveDir.y);
    }

    private void EnterBox(ItemData boxData)
    {
        if (_isInBox) return;

        if (_isCrouching) SetCrouch(false);

        _isInBox = true;
        _isRunning = false;

        if (boxData.boxSprite != null)
            _sr.sprite = boxData.boxSprite;

        if (SmoothCamera2D.Instance != null)
            SmoothCamera2D.Instance.SetBoxZoom(true);
    }

    public void ExitBox()
    {
        if (!_isInBox) return;
        _isInBox = false;

        if (SmoothCamera2D.Instance != null)
            SmoothCamera2D.Instance.SetBoxZoom(false);

        UpdateHeldItemSprites(GetCurrentSelectedItem());
    }

    public void SetPosition(Vector3 position)
    {
        transform.position = position;
        if (_rb != null)
        {
            _rb.position = position;
            _rb.linearVelocity = Vector2.zero;
            _rb.WakeUp();
        }
    }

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

            if (_tapeRecorderAudioSource != null && _tapeRecorderAudioSource.isPlaying)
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

    private void UpdateKeyList(UnityEngine.InputSystem.Controls.KeyControl keyControl, Key keyData, List<Key> list)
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
        bool runAttempt = _keyboard.leftShiftKey.isPressed || _keyboard.rightShiftKey.isPressed;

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

    private void UpdateStamina(bool isRunning, bool isMoving, float dt)
    {
        if (isRunning && isMoving)
        {
            _currentStamina = Mathf.Max(0f, _currentStamina - staminaDrainRate * dt);
            _rechargeTimer = staminaRechargeDelay;
        }
        else
        {
            if (_rechargeTimer > 0f)
            {
                _rechargeTimer -= dt;
            }
            else if (_currentStamina < maxStamina)
            {
                _currentStamina = Mathf.Min(maxStamina, _currentStamina + staminaRechargeRate * dt);
            }
        }

        if (staminaBar != null && Mathf.Abs(_currentStamina - _lastStaminaUI) > 0.01f)
        {
            staminaBar.SetStamina(_currentStamina, maxStamina);
            _lastStaminaUI = _currentStamina;
        }
    }

    private void StopMovement()
    {
        _isRunning = false;
        _moveInput = Vector2.zero;
        _horizontalKeys.Clear();
        _verticalKeys.Clear();
        _stepTimer = 0;
    }

    public ItemData GetInventorySlot(int index)
    {
        return (index >= 0 && index < _inventoryData.Length) ? _inventoryData[index] : null;
    }

    public bool HasFreeSlot()
    {
        for (int i = 0; i < _inventoryData.Length; i++)
            if (_inventoryData[i] == null) return true;
        return false;
    }

    private bool IsInventoryEmpty()
    {
        for (int i = 0; i < _inventoryData.Length; i++)
            if (_inventoryData[i] != null) return false;
        return true;
    }

    private void PlayPickupSound(ItemData item)
    {
        if (item == null || item.pickupSound == null) return;

        _pickupAudioSource.pitch = Random.Range(0.95f, 1.05f);
        _pickupAudioSource.PlayOneShot(item.pickupSound, 0.8f);
    }

    public bool AddItemToInventory(ItemData item)
    {
        if (item == null) return false;

        bool inventoryWasEmpty = IsInventoryEmpty();

        for (int i = 0; i < _inventoryData.Length; i++)
        {
            if (_inventoryData[i] != null) continue;
            _inventoryData[i] = item;

            PlayPickupSound(item);

            UpdateSlotIcon(i, animate: true);

            if (inventoryWasEmpty)
            {
                _selectedSlotIndex = -1;
                SelectSlot(i);
            }
            else if (i == _selectedSlotIndex)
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
        ItemData data = GetInventorySlot(index);
        if (index < 0 || index >= _inventoryData.Length || data == null) return false;

        _inventoryData[index] = null;

        if (index == _selectedSlotIndex)
        {
            UpdateHeldItemSprites(null);
            if (minimapUI != null)
                minimapUI.OnInventorySelectionChanged(null);
        }

        if (slotNames != null && index < slotNames.Length && slotNames[index] != null)
        {
            slotNames[index].enabled = false;
            slotNames[index].text = "";
        }

        if (_iconAnimCoroutines != null && _iconAnimCoroutines[index] != null)
        {
            StopCoroutine(_iconAnimCoroutines[index]);
            _iconAnimCoroutines[index] = null;
        }

        if (gameObject.activeInHierarchy && slotIcons != null && index < slotIcons.Length && slotIcons[index] != null && slotIcons[index].enabled)
        {
            _iconAnimCoroutines[index] = StartCoroutine(AnimateItemIconDisappear(index));
        }
        else if (slotIcons != null && index < slotIcons.Length && slotIcons[index] != null)
        {
            slotIcons[index].enabled = false;
            slotIcons[index].sprite = null;
        }

        return true;
    }

    public void ClearInventory()
    {
        for (int i = 0; i < _inventoryData.Length; i++)
            RemoveItemFromInventory(i);
    }

    public int InventorySize => _inventoryData.Length;
    public ItemData GetCurrentSelectedItem() => GetInventorySlot(_selectedSlotIndex);
    public int GetSelectedSlotIndex() => _selectedSlotIndex;

    private void EatItem(ItemData item, int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= _inventoryData.Length || _inventoryData[slotIndex] != item)
        {
            slotIndex = -1;
            for (int i = 0; i < _inventoryData.Length; i++)
            {
                if (_inventoryData[i] == item) { slotIndex = i; break; }
            }
        }

        if (slotIndex == -1) return;

        if (item.worldInstance != null)
        {
            Destroy(item.worldInstance);
            item.worldInstance = null;
        }

        if (item.eatSound != null)
            _audioSource.PlayOneShot(item.eatSound, 0.7f);

        RemoveItemFromInventory(slotIndex);

        if (item.staminaRestoreAmount > 0f && _currentStamina < maxStamina)
            FillStaminaSmoothly();

        ApplySpeedBoost(item.speedBoostMultiplier, item.speedBoostDuration);
    }

    private void FillStaminaSmoothly()
    {
        if (_quickStaminaFillCoroutine != null) StopCoroutine(_quickStaminaFillCoroutine);
        _quickStaminaFillCoroutine = StartCoroutine(QuickFillStaminaRoutine());
    }

    private IEnumerator QuickFillStaminaRoutine()
    {
        while (_currentStamina < maxStamina)
        {
            _currentStamina = Mathf.Min(maxStamina, _currentStamina + quickStaminaFillRate * Time.deltaTime);
            if (staminaBar) staminaBar.SetStamina(_currentStamina, maxStamina);
            yield return null;
        }
    }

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

    private void UpdateSlotIcon(int index, bool animate = false)
    {
        if (index < 0 || index >= slotIcons.Length || slotIcons[index] == null) return;

        ItemData data = _inventoryData[index];
        Image icon = slotIcons[index];
        icon.enabled = data != null;

        if (_iconAnimCoroutines != null && _iconAnimCoroutines[index] != null)
        {
            StopCoroutine(_iconAnimCoroutines[index]);
            _iconAnimCoroutines[index] = null;
        }

        if (data != null)
        {
            if (data.isTapeRecorder)
            {
                if (data.isPlaying && data.playingSprite != null)
                    icon.sprite = data.playingSprite;
                else if (data.insertedCassette != null && data.withCassetteSprite != null)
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

            if (animate && gameObject.activeInHierarchy)
            {
                _iconAnimCoroutines[index] = StartCoroutine(AnimateItemIconAppear(index));
            }
            else
            {
                icon.color = Color.white;
                icon.rectTransform.localScale = Vector3.one * iconTargetScale;
            }
        }
        else
        {
            icon.sprite = null;
            icon.color = Color.clear;
            icon.rectTransform.localScale = Vector3.one * iconTargetScale;
        }

        if (slotNames != null && index < slotNames.Length && slotNames[index] != null)
        {
            slotNames[index].enabled = data != null && !string.IsNullOrEmpty(data.displayName);
            slotNames[index].text = data?.displayName ?? "";

            bool isSelected = index == _selectedSlotIndex && _selectedSlotIndex >= 0 && !_isIdleMode;
            slotNames[index].color = isSelected ? selectedTextColor : normalTextColor;
        }
    }

    private IEnumerator AnimateItemIconAppear(int index)
    {
        if (index < 0 || index >= slotIcons.Length || slotIcons[index] == null) yield break;

        Image icon = slotIcons[index];
        RectTransform rect = icon.rectTransform;

        float elapsed = 0f;

        Color startColor = Color.white;
        startColor.a = 0f;
        icon.color = startColor;
        rect.localScale = Vector3.one * iconStartScale;

        while (elapsed < iconAnimDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / iconAnimDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            Color c = Color.white;
            c.a = Mathf.Lerp(0f, 1f, smoothT);
            icon.color = c;

            float currentScale = Mathf.Lerp(iconStartScale, iconTargetScale, smoothT);
            rect.localScale = Vector3.one * currentScale;

            yield return null;
        }

        icon.color = Color.white;
        rect.localScale = Vector3.one * iconTargetScale;
        _iconAnimCoroutines[index] = null;
    }

    private IEnumerator AnimateItemIconDisappear(int index)
    {
        if (index < 0 || index >= slotIcons.Length || slotIcons[index] == null) yield break;

        Image icon = slotIcons[index];
        RectTransform rect = icon.rectTransform;

        float elapsed = 0f;
        Color startColor = icon.color;
        float startAlpha = startColor.a;
        float startScale = rect.localScale.x;

        while (elapsed < iconAnimDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / iconAnimDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            Color c = startColor;
            c.a = Mathf.Lerp(startAlpha, 0f, smoothT);
            icon.color = c;

            float currentScale = Mathf.Lerp(startScale, iconStartScale, smoothT);
            rect.localScale = Vector3.one * currentScale;

            yield return null;
        }

        icon.enabled = false;
        icon.sprite = null;
        icon.color = Color.clear;
        rect.localScale = Vector3.one * iconTargetScale;
        _iconAnimCoroutines[index] = null;
    }

    private void RefreshInventoryUI()
    {
        for (int i = 0; i < slotIcons.Length; i++)
            UpdateSlotIcon(i, animate: false);
    }

    public void UpdateHeldItemSprites(ItemData item)
    {
        if (_isInBox) return;
        SetPlayerSprites(item?.overridePlayerSprites ?? defaultSprites);
    }

    private void SetPlayerSprites(PlayerSprites sprites)
    {
        if (sprites != null)
            _currentSprites = sprites;
    }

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
        if (_selectedSlotIndex < 0 || _selectedSlotIndex >= slotBackgrounds.Length)
        {
            UpdateAllSlotsVisuals();
            yield break;
        }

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
            bool isSelected = !_isIdleMode && _selectedSlotIndex >= 0 && i == _selectedSlotIndex;
            slotBackgrounds[i].sprite = isSelected ? selectedSlotSprite : normalSlotSprite;

            if (slotNames != null && i < slotNames.Length && slotNames[i] != null)
                slotNames[i].color = isSelected ? selectedTextColor : normalTextColor;
        }
    }

    public void DeselectSlot()
    {
        if (_selectedSlotIndex == -1) return;

        if (_isInBox) ExitBox();

        _selectedSlotIndex = -1;
        ResetSlotTimer();
        UpdateAllSlotsVisuals();

        UpdateHeldItemSprites(null);

        if (minimapUI != null)
            minimapUI.OnInventorySelectionChanged(null);
    }

    private void SelectSlot(int index)
    {
        if (index < 0 || index >= _inventoryData.Length) return;

        if (_selectedSlotIndex == index)
        {
            DeselectSlot();
            return;
        }

        if (_isInBox) ExitBox();

        _selectedSlotIndex = index;
        ResetSlotTimer();
        UpdateAllSlotsVisuals();

        UpdateHeldItemSprites(_inventoryData[index]);

        if (minimapUI != null)
            minimapUI.OnInventorySelectionChanged(_inventoryData[index]);
    }

    private void HandleInteractionInput()
    {
        if (_interactionCooldown > 0) return;

        if (_keyboard.digit1Key.wasPressedThisFrame) SelectSlot(0);
        else if (_keyboard.digit2Key.wasPressedThisFrame) SelectSlot(1);
        else if (_keyboard.digit3Key.wasPressedThisFrame) SelectSlot(2);
        else if (_keyboard.digit4Key.wasPressedThisFrame) SelectSlot(3);

        if (_keyboard[tapeRecorderToggleKey].wasPressedThisFrame)
        {
            ItemData currentItem = GetCurrentSelectedItem();

            if (currentItem != null && currentItem.isBox)
            {
                if (!_isInBox)
                {
                    if (!_isRunning)
                    {
                        EnterBox(currentItem);
                    }
                }
                else
                {
                    ExitBox();
                }

                _interactionCooldown = 0.3f;
                return;
            }

            if (currentItem != null && currentItem.isFood)
            {
                int slotToEat = _selectedSlotIndex;
                StartCoroutine(PerformLongAction(
                    currentItem.eatDuration,
                    () => EatItem(currentItem, slotToEat)));

                _interactionCooldown = 0.3f;
                return;
            }

            if (currentItem != null && currentItem.isCrowbar)
            {
                if (_hidingSpotInRange != null && _hidingSpotInRange.IsBarricaded)
                {
                    StartCoroutine(PerformLongAction(1.5f, () => _hidingSpotInRange.Unbarricade()));
                    _interactionCooldown = 0.3f;
                    return;
                }
                if (_doorInRange != null && _doorInRange.IsBarricaded)
                {
                    StartCoroutine(PerformLongAction(1.5f, () => _doorInRange.Unbarricade()));
                    _interactionCooldown = 0.3f;
                    return;
                }
            }

            if (currentItem != null && currentItem.isTablet) { _interactionCooldown = 0.3f; return; }

            if (_hidingSpotInRange != null)
            {
                bool hasBoard = currentItem != null && currentItem.isBoard;
                if (hasBoard || _hidingSpotInRange.IsBarricaded) { _interactionCooldown = 0.3f; return; }
            }

            if (_doorInRange != null && !_doorInRange.IsOpen && currentItem != null && currentItem.isBoard && !_doorInRange.IsBarricaded)
            {
                if (_doorInRange.TryBarricade(currentItem)) RemoveItemFromInventory(_selectedSlotIndex);
                _interactionCooldown = 0.3f;
                return;
            }

            HandleTapeRecorderToggle();
            _interactionCooldown = 0.3f;
        }

        if (_keyboard[interactKey].wasPressedThisFrame)
        {
            ResetSlotTimer();
            if (_npcInRange) { _npcInRange.StartDialogue(); _interactionCooldown = 0.5f; return; }
            TryPickupNearestItem();
        }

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

        if (currentItem.insertedCassette == null) return;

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

        UpdateSlotIcon(_selectedSlotIndex, animate: false);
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
        {
            if (_inventoryData[i] == null) { freeIndex = i; break; }
        }

        if (freeIndex == -1) return;

        // Запоминаем, был ли инвентарь пустым ДО добавления предмета
        bool inventoryWasEmpty = IsInventoryEmpty();

        if (item.itemData.isTapeRecorder)
        {
            var tr = item.GetComponent<TapeRecorderWorld>();
            if (tr != null)
            {
                if (item.itemData.isPlaying && item.itemData.insertedCassette != null)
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

        // Звук подбора для любого предмета
        PlayPickupSound(item.itemData);

        UpdateSlotIcon(freeIndex, animate: true);

        if (inventoryWasEmpty)
        {
            // Сбрасываем индекс, чтобы SelectSlot не снял выбор, если там был старый индекс
            _selectedSlotIndex = -1;
            SelectSlot(freeIndex);
        }
        else if (freeIndex == _selectedSlotIndex)
        {
            UpdateHeldItemSprites(_inventoryData[freeIndex]);
            if (minimapUI != null)
                minimapUI.OnInventorySelectionChanged(_inventoryData[freeIndex]);
        }

        _interactionCooldown = 0.2f;
    }

    private void TryDropItem()
    {
        ItemData item = GetCurrentSelectedItem();
        if (item == null) return;

        if (item.isBoard && _hidingSpotInRange != null && _hidingSpotInRange.IsBarricaded)
            return;

        // Направление, куда смотрит игрок (последнее направление движения)
        Vector2 facing = _lastMoveDir.sqrMagnitude > 0.01f ? _lastMoveDir.normalized : Vector2.down;

        Vector3 basePos = dropPoint ? dropPoint.position : transform.position;
        Vector3 dropPos = basePos + (Vector3)(facing * dropDistance);

        if (item.isTapeRecorder && item.isPlaying)
        {
            StartCoroutine(FadeOutInventoryTapeRecorder());
        }

        if (item.worldInstance)
        {
            item.worldInstance.transform.position = dropPos;
            item.worldInstance.SetActive(true);
            item.worldInstance.GetComponent<ItemPickup>()?.ResetPickup();
            item.worldInstance = null;
        }
        else if (item.customPrefab)
        {
            GameObject dropped = Instantiate(item.customPrefab, dropPos, Quaternion.identity);
            var pickup = dropped.GetComponent<ItemPickup>();
            if (pickup != null) { pickup.Init(item); pickup.isPickedUp = false; }
            item.worldInstance = dropped;
        }

        RemoveItemFromInventory(_selectedSlotIndex);
    }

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
        return _currentSprites.crouchDown;
    }

    private void HandleFootsteps(float dt)
    {
        _stepTimer -= dt;
        if (_stepTimer > 0) return;

        SurfaceType activeSurface = DetectCurrentSurface();
        SurfaceAudioGroup group = GetAudioGroup(activeSurface);

        AudioClip[] currentSounds = null;
        float currentVolume = walkVolume;

        if (_isCrouching)
        {
            currentSounds = group.crouchSounds;
            _stepTimer = stepIntervalCrouch;
            currentVolume = crouchVolume;
        }
        else if (_isRunning)
        {
            currentSounds = group.runSounds;
            _stepTimer = stepIntervalRun;
            currentVolume = runVolume;
        }
        else
        {
            currentSounds = group.walkSounds;
            _stepTimer = stepIntervalWalk;
            currentVolume = walkVolume;
        }

        if ((currentSounds == null || currentSounds.Length == 0) && activeSurface != defaultSurface)
        {
            SurfaceAudioGroup defaultGroup = GetAudioGroup(defaultSurface);
            currentSounds = _isCrouching ? defaultGroup.crouchSounds : (_isRunning ? defaultGroup.runSounds : defaultGroup.walkSounds);
        }

        if (currentSounds != null && currentSounds.Length > 0)
        {
            _audioSource.Stop();
            _audioSource.pitch = Random.Range(0.9f, 1.1f);
            AudioClip clipToPlay = currentSounds[Random.Range(0, currentSounds.Length)];
            _audioSource.PlayOneShot(clipToPlay, currentVolume);
        }
    }

    private SurfaceType DetectCurrentSurface()
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(transform.position, surfaceLayerMask);
        foreach (var hit in hits)
        {
            if (hit.TryGetComponent<GroundSurface>(out var surface))
            {
                return surface.surfaceType;
            }
        }
        return defaultSurface;
    }

    private SurfaceAudioGroup GetAudioGroup(SurfaceType type)
    {
        for (int i = 0; i < surfaceAudioGroups.Count; i++)
        {
            if (surfaceAudioGroups[i].surfaceType == type)
                return surfaceAudioGroups[i];
        }

        for (int i = 0; i < surfaceAudioGroups.Count; i++)
        {
            if (surfaceAudioGroups[i].surfaceType == defaultSurface)
                return surfaceAudioGroups[i];
        }

        return default;
    }

    private IEnumerator FadeOutInventoryTapeRecorder()
    {
        float duration = 0.15f;
        float startVol = _tapeRecorderAudioSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            _tapeRecorderAudioSource.volume = Mathf.Lerp(startVol, 0f, elapsed / duration);
            yield return null;
        }

        _tapeRecorderAudioSource.Stop();
        _tapeRecorderAudioSource.volume = inventoryTapeRecorderVolume;
    }

    private IEnumerator RestoreTapeRecorderPlayback(TapeRecorderWorld tr, float playbackTime)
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

    private void UpdateSortingOrder()
    {
        if (_sr != null)
            _sr.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100);
    }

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

    private void OnTriggerEnter2D(Collider2D other)
    {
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