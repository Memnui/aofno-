using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class TrashBin : MonoBehaviour
{
    [Header("Спрайты")]
    public Sprite emptySprite;
    public Sprite fullSprite;
    public Sprite occupiedSprite;

    [Header("Хранение")]
    public int maxSlots = 4;
    [SerializeField] private List<ItemData> storedItems = new List<ItemData>();

    [Header("Скрытность")]
    public Transform exitPoint;
    public float maxPeekDistance = 4f;
    public float cameraReturnSpeed = 3f;
    public float transitionDuration = 0.2f;

    private SpriteRenderer _sr;
    private bool _isOccupied;
    private Player _playerController;
    private GameObject _playerObj;
    private Camera _mainCamera;

    void Start()
    {
        _sr = GetComponent<SpriteRenderer>();
        _mainCamera = Camera.main;
        UpdateVisuals();
    }

    void Update()
    {
        if (_isOccupied) HandlePeeking();

        // Логика прятания на Space остается здесь, так как Player её не перехватывает
        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame && !PauseMenu.IsGamePaused)
        {
            if (_isOccupied) ExitHiding();
            else if (_playerController != null) EnterHiding();
        }
    }

    // Эти методы теперь вызываются ИЗ СКРИПТА PLAYER
    public void TryPutItem()
    {
        if (storedItems.Count >= maxSlots) return;

        ItemData item = _playerController.GetCurrentSelectedItem();
        if (item != null)
        {
            storedItems.Add(item);
            _playerController.RemoveItemFromInventory(_playerController.GetSelectedSlotIndex());
            UpdateVisuals();
        }
    }

    public void TryTakeItem()
    {
        if (storedItems.Count == 0 || !_playerController.HasFreeSlot()) return;

        int lastIndex = storedItems.Count - 1;
        ItemData item = storedItems[lastIndex];

        if (_playerController.AddItemToInventory(item))
        {
            storedItems.RemoveAt(lastIndex);
            UpdateVisuals();
        }
    }

    public bool IsOccupied() => _isOccupied;

    private void UpdateVisuals()
    {
        if (_isOccupied) _sr.sprite = occupiedSprite;
        else if (storedItems.Count >= maxSlots) _sr.sprite = fullSprite;
        else _sr.sprite = emptySprite;
    }

    // --- Логика камеры и прятания (без изменений) ---
    private void EnterHiding()
    {
        _isOccupied = true;
        _playerController.ForceStop();
        if (SmoothCamera2D.Instance != null) SmoothCamera2D.Instance.enabled = false;
        _playerObj.transform.position = transform.position;
        _playerObj.GetComponent<SpriteRenderer>().enabled = false;
        _playerObj.GetComponent<Collider2D>().enabled = false;
        UpdateVisuals();
    }

    private void ExitHiding()
    {
        _isOccupied = false;
        _playerObj.transform.position = exitPoint.position;
        _playerObj.GetComponent<SpriteRenderer>().enabled = true;
        _playerObj.GetComponent<Collider2D>().enabled = true;
        _playerController.ExitHiding();
        if (SmoothCamera2D.Instance != null) SmoothCamera2D.Instance.enabled = true;
        UpdateVisuals();
    }

    private void HandlePeeking() { /* твой код LateUpdate или Update для камеры */ }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) { _playerObj = other.gameObject; _playerController = other.GetComponent<Player>(); }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !_isOccupied) { _playerController = null; }
    }
}