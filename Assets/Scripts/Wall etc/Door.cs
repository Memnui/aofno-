using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Door : MonoBehaviour
{
    public enum DoorState { Closed, Open, Barricaded }

    [Header("Спрайты")]
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private Sprite barricadedSprite;

    [Header("Настройки")]
    [SerializeField] private float interactionCooldown = 0.5f;
    [SerializeField] private Key interactKey = Key.Space;
    [SerializeField] private Vector2 openOffset = new Vector2(0f, 1f);

    [Header("Звуки")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    private DoorState _state = DoorState.Closed;
    private SpriteRenderer _sr;
    private Collider2D _physicsCollider;
    private AudioSource _audio;
    private bool _playerInRange;
    private float _cooldownTimer;
    private Player _playerController;
    private ItemData _boardData;

    public DoorState State => _state;
    public bool IsBarricaded => _state == DoorState.Barricaded;
    public bool IsOpen => _state == DoorState.Open;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _audio = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
        var cols = GetComponents<Collider2D>();
        foreach (var c in cols) if (!c.isTrigger) { _physicsCollider = c; break; }
    }

    private void Start() => RefreshVisuals();

    private void Update()
    {
        if (Time.timeScale == 0f || !_playerInRange || _cooldownTimer > 0f) return;
        _cooldownTimer -= Time.deltaTime;

        if (Keyboard.current[interactKey].wasPressedThisFrame) HandleInteract();
    }

    private void HandleInteract()
    {
        if (_state == DoorState.Barricaded) TryUnbarricade(); // Ручное снятие (без лома)
        else if (_state == DoorState.Closed) Open();
        else if (_state == DoorState.Open) Close();
        _cooldownTimer = interactionCooldown;
    }

    public void Open()
    {
        if (_state == DoorState.Barricaded) return;
        _state = DoorState.Open;
        if (_physicsCollider != null) _physicsCollider.enabled = false;
        PlaySound(openSound);
        RefreshVisuals();
    }

    public void Close()
    {
        _state = DoorState.Closed;
        if (_physicsCollider != null) _physicsCollider.enabled = true;
        PlaySound(closeSound);
        RefreshVisuals();
    }

    public bool TryBarricade(ItemData board)
    {
        if (_state != DoorState.Closed || board == null || !board.isBoard) return false;
        _boardData = board;
        _state = DoorState.Barricaded;
        RefreshVisuals();
        return true;
    }

    // МЕТОД ДЛЯ ЛОМА
    public void Unbarricade()
    {
        _state = DoorState.Closed;
        _boardData = null; // При ломании доска просто исчезает (или можно добавить Drop)
        RefreshVisuals();
        Debug.Log("[Door] Разбаррикадировано ломом.");
    }

    private void TryUnbarricade()
    {
        if (_playerController == null) return;
        _state = DoorState.Closed;
        if (_boardData != null) { _playerController.AddItemToInventory(_boardData); _boardData = null; }
        RefreshVisuals();
    }

    private void RefreshVisuals()
    {
        if (_sr == null) return;
        _sr.transform.localPosition = Vector3.zero;
        if (_state == DoorState.Closed) _sr.sprite = closedSprite;
        else if (_state == DoorState.Barricaded) _sr.sprite = barricadedSprite ?? closedSprite;
        else { _sr.sprite = openSprite ?? closedSprite; _sr.transform.localPosition = (Vector3)openOffset; }
    }

    private void OnTriggerEnter2D(Collider2D other) { if (other.CompareTag("Player")) { _playerInRange = true; _playerController = other.GetComponent<Player>(); } }
    private void OnTriggerExit2D(Collider2D other) { if (other.CompareTag("Player")) { _playerInRange = false; _playerController = null; } }
    private void PlaySound(AudioClip clip) { if (clip != null) _audio.PlayOneShot(clip); }
}