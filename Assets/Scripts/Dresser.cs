using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class Dresser : MonoBehaviour
{
    [Header("Содержимое")]
    public ItemData[] slots = new ItemData[6];

    [Header("Взаимодействие")]
    public float interactionDistance = 2f;
    public Key openKey = Key.Space;
    public Key closeKey = Key.Escape;

    [Header("UI")]
    public GameObject dresserPanel;
    public Canvas dresserCanvas;
    public Image[] slotBackgrounds;
    public Image[] slotIcons;
    public TextMeshProUGUI[] slotNames;
    public Sprite slotSprite;

    [Header("Позиция панели")]
    public Vector3 panelOffset = new Vector3(0, 1.5f, 0);

    [Header("Анимация слайда")]
    [Tooltip("Смещение панели когда скрыта (например X=400 = справа, Y=-300 = снизу)")]
    public Vector2 slideOffset = new Vector2(0f, -300f);
    [Tooltip("Длительность анимации выезда/заезда")]
    public float slideDuration = 0.25f;

    [Header("Анимация слотов")]
    public float hoverScale = 1.2f;
    public float hoverSpeed = 10f;
    public Texture2D handCursor;
    public Texture2D arrowCursor;

    [Header("Автозакрытие")]
    public float autoCloseDistance = 4f;

    [Header("Звуки")]
    public AudioClip openSound;
    public AudioClip closeSound;
    public AudioClip takeItemSound;
    public AudioClip putItemSound;

    [Header("Запрещённые предметы")]
    public string[] forbiddenItemIds = { "box", "tv" };

    public static bool AnyDresserOpen { get; private set; }
    public bool IsOpen => _isOpen;

    private Player _player;
    private Camera _mainCamera;
    private AudioSource _audioSource;
    private bool _isOpen;
    private float _interactionCooldown;

    private int _hoveredDresserSlot = -1;
    private int _hoveredInventorySlot = -1;
    private float[] _dresserSlotScales;
    private float[] _inventorySlotScales;
    private Vector3[] _dresserSlotOriginalScales;
    private Vector3[] _inventorySlotOriginalScales;

    private RectTransform _panelRect;
    private Vector2 _panelShownPos;
    private Coroutine _slideCoroutine;

    private void Start()
    {
        _player = GameObject.FindGameObjectWithTag("Player")?.GetComponent<Player>();
        _mainCamera = Camera.main;
        _audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();

        if (dresserPanel != null)
        {
            _panelRect = dresserPanel.GetComponent<RectTransform>();
            if (_panelRect != null)
                _panelShownPos = _panelRect.anchoredPosition;
            dresserPanel.SetActive(false);
        }

        if (dresserCanvas)
        {
            dresserCanvas.renderMode = RenderMode.WorldSpace;
            dresserCanvas.worldCamera = _mainCamera;
        }

        InitializeScales();
        ValidateSlots();
    }

    private void InitializeScales()
    {
        int count = slotBackgrounds.Length;
        _dresserSlotScales = new float[count];
        _dresserSlotOriginalScales = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            _dresserSlotScales[i] = 1f;
            _dresserSlotOriginalScales[i] = slotBackgrounds[i]
                ? slotBackgrounds[i].rectTransform.localScale : Vector3.one;
        }
    }

    private void Update()
    {
        if (!_player) return;
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (_interactionCooldown > 0f) _interactionCooldown -= Time.deltaTime;

        if (_isOpen)
        {
            UpdatePanelPosition();
            UpdateHover();
            UpdateSlotAnimations();

            if (Vector2.Distance(_player.transform.position, transform.position) > autoCloseDistance)
            { CloseDresser(); return; }

            if (_interactionCooldown <= 0f &&
               (keyboard[closeKey].wasPressedThisFrame || keyboard[openKey].wasPressedThisFrame))
            { CloseDresser(); _interactionCooldown = 0.3f; return; }

            HandleMouseClick();
        }
        else
        {
            if (AnyDresserOpen || !keyboard[openKey].wasPressedThisFrame || _interactionCooldown > 0f) return;
            if (_player.IsInDialogue || _player.IsHiding || PauseMenu.IsGamePaused) return;
            if (Vector2.Distance(_player.transform.position, transform.position) <= interactionDistance)
            { OpenDresser(); _interactionCooldown = 0.3f; }
        }
    }

    private void UpdatePanelPosition()
    {
        if (dresserCanvas) dresserCanvas.transform.position = transform.position + panelOffset;
    }

    private void UpdateHover()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;
        Vector2 mousePos = mouse.position.ReadValue();

        if (float.IsNaN(mousePos.x) || float.IsNaN(mousePos.y))
        {
            _hoveredDresserSlot = -1; _hoveredInventorySlot = -1;
            UpdateCursor(false, false); return;
        }

        bool isOverDresser = false, isOverInventory = false;
        _hoveredDresserSlot = FindHoveredSlot(slotBackgrounds, mousePos, _mainCamera, out isOverDresser, slots.Length);

        Image[] invSlots = _player.slotBackgrounds;
        if (invSlots != null)
        {
            EnsureInventoryScales(invSlots.Length);
            _hoveredInventorySlot = FindHoveredSlot(invSlots, mousePos, null, out isOverInventory, invSlots.Length);
        }
        UpdateCursor(isOverDresser, isOverInventory);
    }

    private int FindHoveredSlot(Image[] slots, Vector2 mousePos, Camera camera, out bool isOver, int maxCount)
    {
        isOver = false;
        for (int i = 0; i < slots.Length && i < maxCount; i++)
        {
            if (!slots[i]) continue;
            if (RectTransformUtility.RectangleContainsScreenPoint(slots[i].rectTransform, mousePos, camera))
            { isOver = true; return i; }
        }
        return -1;
    }

    private void EnsureInventoryScales(int count)
    {
        if (_inventorySlotScales?.Length == count) return;
        _inventorySlotScales = new float[count];
        _inventorySlotOriginalScales = new Vector3[count];
        Image[] invSlots = _player.slotBackgrounds;
        for (int i = 0; i < count; i++)
        {
            _inventorySlotScales[i] = 1f;
            _inventorySlotOriginalScales[i] = invSlots[i] ? invSlots[i].rectTransform.localScale : Vector3.one;
        }
    }

    private void UpdateCursor(bool isOverDresser, bool isOverInventory)
    {
        if (isOverDresser && _hoveredDresserSlot >= 0 && slots[_hoveredDresserSlot] != null)
            Cursor.SetCursor(handCursor, Vector2.zero, CursorMode.Auto);
        else if (isOverInventory && _hoveredInventorySlot >= 0 && _player.GetInventorySlot(_hoveredInventorySlot) != null)
            Cursor.SetCursor(arrowCursor, new Vector2(16, 16), CursorMode.Auto);
        else
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }

    private void UpdateSlotAnimations()
    {
        float speed = hoverSpeed * Time.deltaTime;
        AnimateSlots(slotBackgrounds, _dresserSlotScales, _dresserSlotOriginalScales, _hoveredDresserSlot, speed);
        Image[] invSlots = _player.slotBackgrounds;
        if (invSlots != null && _inventorySlotScales != null)
            AnimateSlots(invSlots, _inventorySlotScales, _inventorySlotOriginalScales, _hoveredInventorySlot, speed);
    }

    private void AnimateSlots(Image[] slots, float[] scales, Vector3[] originalScales, int hoveredIndex, float speed)
    {
        for (int i = 0; i < slots.Length && i < scales.Length; i++)
        {
            if (!slots[i]) continue;
            scales[i] = Mathf.Lerp(scales[i], i == hoveredIndex ? hoverScale : 1f, speed);
            slots[i].rectTransform.localScale = originalScales[i] * scales[i];
        }
    }

    private void ResetAllScales()
    {
        ResetScaleArray(slotBackgrounds, _dresserSlotScales, _dresserSlotOriginalScales);
        ResetScaleArray(_player.slotBackgrounds, _inventorySlotScales, _inventorySlotOriginalScales);
        _hoveredDresserSlot = -1; _hoveredInventorySlot = -1;
    }

    private void ResetScaleArray(Image[] slots, float[] scales, Vector3[] originalScales)
    {
        if (slots == null || scales == null || originalScales == null) return;
        for (int i = 0; i < slots.Length && i < scales.Length; i++)
        {
            if (!slots[i]) continue;
            slots[i].rectTransform.localScale = originalScales[i];
            scales[i] = 1f;
        }
    }

    private void OpenDresser()
    {
        _isOpen = true;
        AnyDresserOpen = true;
        dresserPanel?.SetActive(true);
        UpdatePanelPosition();
        RefreshUI();
        PlaySound(openSound);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;

        if (_slideCoroutine != null) StopCoroutine(_slideCoroutine);
        _slideCoroutine = StartCoroutine(SlidePanel(_panelShownPos + slideOffset, _panelShownPos));
    }

    public void CloseDresser()
    {
        _isOpen = false;
        AnyDresserOpen = false;
        ResetAllScales();
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        PlaySound(closeSound);

        if (_slideCoroutine != null) StopCoroutine(_slideCoroutine);
        _slideCoroutine = StartCoroutine(SlidePanel(
            _panelShownPos,
            _panelShownPos + slideOffset,
            () => dresserPanel?.SetActive(false)));
    }

    private IEnumerator SlidePanel(Vector2 from, Vector2 to, System.Action onDone = null)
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

    private void HandleMouseClick()
    {
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;
        if (_hoveredDresserSlot >= 0) TryTakeItem(_hoveredDresserSlot);
        else if (_hoveredInventorySlot >= 0) TryPutItem(_hoveredInventorySlot);
    }

    private void TryTakeItem(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= slots.Length || slots[slotIndex] == null) return;
        if (!_player.HasFreeSlot()) return;
        if (_player.AddItemToInventory(slots[slotIndex]))
        {
            slots[slotIndex] = null;
            RefreshUI();
            PlaySound(takeItemSound);
        }
    }

    private void TryPutItem(int inventorySlotIndex)
    {
        ItemData item = _player.GetInventorySlot(inventorySlotIndex);
        if (item == null || IsItemForbidden(item)) return;
        int freeSlot = FindFreeSlot();
        if (freeSlot == -1) return;
        slots[freeSlot] = item;
        _player.RemoveItemFromInventory(inventorySlotIndex);
        RefreshUI();
        PlaySound(putItemSound);
    }

    private int FindFreeSlot()
    {
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] == null) return i;
        return -1;
    }

    private bool IsItemForbidden(ItemData item)
    {
        foreach (string forbidden in forbiddenItemIds)
            if (item.itemId == forbidden) return true;
        return false;
    }

    private void RefreshUI()
    {
        for (int i = 0; i < slotBackgrounds.Length && i < slots.Length; i++)
        {
            if (slotBackgrounds[i] && slotSprite) slotBackgrounds[i].sprite = slotSprite;

            if (i < slotIcons.Length && slotIcons[i])
            {
                slotIcons[i].enabled = slots[i] != null;
                if (slots[i] != null) { slotIcons[i].sprite = slots[i].icon; slotIcons[i].color = Color.white; }
            }

            if (slotNames != null && i < slotNames.Length && slotNames[i])
            {
                slotNames[i].enabled = slots[i] != null && !string.IsNullOrEmpty(slots[i].displayName);
                slotNames[i].text = slots[i]?.displayName ?? "";
            }
        }
    }

    private void ValidateSlots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null && IsItemForbidden(slots[i]))
            {
                Debug.LogWarning($"[Dresser] '{slots[i].displayName}' запрещён! Удалён из слота {i}");
                slots[i] = null;
            }
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip && _audioSource) _audioSource.PlayOneShot(clip);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, autoCloseDistance);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position + panelOffset, new Vector3(2f, 1f, 0f));
    }
#endif
}