using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class TrashBin : MonoBehaviour
{
    [Header("Спрайты")]
    public Sprite emptySprite;
    public Sprite fullSprite;

    [Header("Хранилище")]
    public int maxSlots = 4;
    [SerializeField] private List<ItemData> storedItems = new List<ItemData>();

    [Header("UI панель")]
    [Tooltip("Корневой объект панели мусорки")]
    public GameObject binPanel;
    [Tooltip("Слоты — Image[] для фона каждого слота")]
    public Image[] slotBackgrounds;
    [Tooltip("Иконки предметов в слотах")]
    public Image[] slotIcons;
    [Tooltip("Названия предметов в слотах (необязательно)")]
    public TextMeshProUGUI[] slotNames;
    [Tooltip("Спрайт пустого слота")]
    public Sprite emptySlotSprite;

    [Header("Анимация слайда")]
    [Tooltip("Смещение панели когда скрыта (например X=400 = справа)")]
    public Vector2 slideOffset = new Vector2(-400f, 0f);
    public float slideDuration = 0.25f;

    [Header("Анимация слотов")]
    public float hoverScale = 1.15f;
    public float hoverSpeed = 10f;

    [Header("Управление")]
    public Key interactKey = Key.F;
    public Key throwKey = Key.Q;

    [Header("Звуки")]
    public AudioClip openSound;
    public AudioClip closeSound;
    public AudioClip putSound;
    public AudioClip takeSound;

    private SpriteRenderer _sr;
    private AudioSource _audioSource;
    private Player _playerController;
    private bool _playerNearby;
    private bool _isOpen;
    private float _cooldown;

    private RectTransform _panelRect;
    private Vector2 _panelShownPos;
    private Coroutine _slideCoroutine;
    private Camera _mainCamera;

    private float[] _slotScales;
    private Vector3[] _slotOriginalScales;
    private int _hoveredSlot = -1;

    private void Start()
    {
        _sr = GetComponent<SpriteRenderer>();
        _mainCamera = Camera.main;
        _audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();

        if (binPanel != null)
        {
            _panelRect = binPanel.GetComponent<RectTransform>();
            if (_panelRect != null)
                _panelShownPos = _panelRect.anchoredPosition;
            binPanel.SetActive(false);
        }

        InitSlotScales();
        UpdateVisuals();
    }

    private void InitSlotScales()
    {
        int count = slotBackgrounds != null ? slotBackgrounds.Length : 0;
        _slotScales = new float[count];
        _slotOriginalScales = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            _slotScales[i] = 1f;
            _slotOriginalScales[i] = slotBackgrounds[i] != null
                ? slotBackgrounds[i].rectTransform.localScale : Vector3.one;
        }
    }

    private void Update()
    {
        if (!_playerNearby || _playerController == null) return;
        if (_cooldown > 0) { _cooldown -= Time.deltaTime; return; }

        var kb = Keyboard.current;
        if (kb == null || PauseMenu.IsGamePaused) return;

        // F — открыть/закрыть панель
        if (kb[interactKey].wasPressedThisFrame)
        {
            if (_isOpen) ClosePanel();
            else OpenPanel();
            _cooldown = 0.3f;
        }

        // Q — выбросить текущий предмет в мусорку (даже без открытой панели)
        if (kb[throwKey].wasPressedThisFrame)
        {
            TryPutItem();
            _cooldown = 0.2f;
        }

        if (_isOpen)
        {
            UpdateHover();
            UpdateSlotAnimations();
            HandleMouseClick();
        }
    }

    private void OpenPanel()
    {
        _isOpen = true;
        binPanel?.SetActive(true);
        RefreshUI();
        PlaySound(openSound);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;

        if (_slideCoroutine != null) StopCoroutine(_slideCoroutine);
        _slideCoroutine = StartCoroutine(Slide(_panelShownPos + slideOffset, _panelShownPos));
    }

    private void ClosePanel()
    {
        _isOpen = false;
        PlaySound(closeSound);
        ResetSlotScales();

        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);

        if (_slideCoroutine != null) StopCoroutine(_slideCoroutine);
        _slideCoroutine = StartCoroutine(Slide(
            _panelShownPos,
            _panelShownPos + slideOffset,
            () => binPanel?.SetActive(false)));
    }

    private IEnumerator Slide(Vector2 from, Vector2 to, System.Action onDone = null)
    {
        if (_panelRect == null) { onDone?.Invoke(); yield break; }

        float elapsed = 0f;
        _panelRect.anchoredPosition = from;

        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            t = 1f - (1f - t) * (1f - t); // ease-out
            _panelRect.anchoredPosition = Vector2.Lerp(from, to, t);
            yield return null;
        }

        _panelRect.anchoredPosition = to;
        onDone?.Invoke();
    }

    // ── Взаимодействие со слотами ──────────────────────────────

    private void TryPutItem()
    {
        if (storedItems.Count >= maxSlots) return;

        ItemData item = _playerController.GetCurrentSelectedItem();
        if (item == null) return;

        storedItems.Add(item);
        _playerController.RemoveItemFromInventory(_playerController.GetSelectedSlotIndex());
        PlaySound(putSound);
        RefreshUI();
        UpdateVisuals();
    }

    private void TryTakeItem(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= storedItems.Count) return;
        if (!_playerController.HasFreeSlot()) return;

        ItemData item = storedItems[slotIndex];
        if (_playerController.AddItemToInventory(item))
        {
            storedItems.RemoveAt(slotIndex);
            PlaySound(takeSound);
            RefreshUI();
            UpdateVisuals();
        }
    }

    // ── Hover и клик ──────────────────────────────────────────

    private void UpdateHover()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 mousePos = mouse.position.ReadValue();
        if (float.IsNaN(mousePos.x) || float.IsNaN(mousePos.y)) return;

        _hoveredSlot = -1;
        for (int i = 0; i < slotBackgrounds.Length; i++)
        {
            if (slotBackgrounds[i] == null) continue;
            if (RectTransformUtility.RectangleContainsScreenPoint(
                slotBackgrounds[i].rectTransform, mousePos, null))
            {
                _hoveredSlot = i;
                break;
            }
        }

        // Меняем курсор если наведён на заполненный слот
        bool overItem = _hoveredSlot >= 0 && _hoveredSlot < storedItems.Count;
        Cursor.SetCursor(overItem ? null : null, Vector2.zero, CursorMode.Auto);
    }

    private void UpdateSlotAnimations()
    {
        float speed = hoverSpeed * Time.deltaTime;
        for (int i = 0; i < slotBackgrounds.Length && i < _slotScales.Length; i++)
        {
            if (slotBackgrounds[i] == null) continue;
            float target = i == _hoveredSlot ? hoverScale : 1f;
            _slotScales[i] = Mathf.Lerp(_slotScales[i], target, speed);
            slotBackgrounds[i].rectTransform.localScale = _slotOriginalScales[i] * _slotScales[i];
        }
    }

    private void HandleMouseClick()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        if (_hoveredSlot >= 0 && _hoveredSlot < storedItems.Count)
            TryTakeItem(_hoveredSlot);
    }

    private void ResetSlotScales()
    {
        for (int i = 0; i < slotBackgrounds.Length && i < _slotScales.Length; i++)
        {
            if (slotBackgrounds[i] == null) continue;
            slotBackgrounds[i].rectTransform.localScale = _slotOriginalScales[i];
            _slotScales[i] = 1f;
        }
        _hoveredSlot = -1;
    }

    // ── UI ────────────────────────────────────────────────────

    private void RefreshUI()
    {
        for (int i = 0; i < slotBackgrounds.Length; i++)
        {
            bool hasItem = i < storedItems.Count;

            if (slotIcons != null && i < slotIcons.Length && slotIcons[i] != null)
            {
                slotIcons[i].enabled = hasItem;
                if (hasItem)
                {
                    slotIcons[i].sprite = storedItems[i].icon;
                    slotIcons[i].color = Color.white;
                }
            }

            if (slotNames != null && i < slotNames.Length && slotNames[i] != null)
            {
                slotNames[i].enabled = hasItem;
                slotNames[i].text = hasItem ? storedItems[i].displayName : "";
            }
        }
    }

    private void UpdateVisuals()
    {
        if (_sr == null) return;
        _sr.sprite = storedItems.Count >= maxSlots ? fullSprite : emptySprite;
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && _audioSource != null) _audioSource.PlayOneShot(clip);
    }

    // ── Триггеры ──────────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerNearby = true;
        _playerController = other.GetComponent<Player>();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerNearby = false;
        if (_isOpen) ClosePanel();
        _playerController = null;
    }
}