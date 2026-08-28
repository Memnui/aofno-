using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Фейковый шкаф — визуально как обычный HidingSpot, но по умолчанию не прячет игрока,
/// а даёт физически пройти сквозь него в потайной коридор.
///
/// ТРИ СОСТОЯНИЯ:
///  - Closed  — шкаф закрыт, физически блокирует проход (обычная стена).
///  - Open    — шкаф открыт, дверной проём проходим, игрок может пройти сквозь.
///  - Occupied — игрок остановился внутри проёма и закрыл шкаф за собой:
///               ведёт себя как настоящий шкаф-прятка (игрок скрыт, чтобы выйти — Space).
///
/// НАСТРОЙКА КОЛЛАЙДЕРОВ (ВАЖНО, чтобы был проходим только проём, а не весь шкаф):
///   1) Триггер (Is Trigger = true) на этом объекте — зона обнаружения игрока для Space.
///      Можно сделать пошире, чтобы Space срабатывал на подходе.
///   2) "Door Collider" (Is Trigger = false) — солид-коллайдер РАЗМЕРОМ РОВНО С ДВЕРНОЙ
///      ПРОЁМ (не со весь шкаф). Назначь его в поле Passage Collider — именно этот
///      коллайдер скрипт включает/выключает.
///   3) Если у шкафа есть "рама" по бокам, которая должна ВСЕГДА оставаться твёрдой —
///      добавь под неё ОТДЕЛЬНЫЕ Collider2D (можно на дочерних GameObject) и НЕ
///      назначай их в Passage Collider. Скрипт их вообще не трогает, они остаются
///      сплошными в любом состоянии шкафа.
/// </summary>
public class FakeHidingSpot : MonoBehaviour
{
    [Header("Спрайты")]
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private Sprite occupiedSprite; // если пусто — используется closedSprite

    [Header("Точка выхода (для Occupied-режима)")]
    [SerializeField] private Transform exitPoint;

    [Header("Управление")]
    [SerializeField] private Key interactKey = Key.Space;
    [SerializeField] private float interactionCooldown = 0.5f;

    [Header("Проход (только дверной проём!)")]
    [Tooltip("Солид-коллайдер РАЗМЕРОМ С ДВЕРНОЙ ПРОЁМ, который блокирует проход, " +
             "пока шкаф закрыт. НЕ должен покрывать весь шкаф целиком.")]
    [SerializeField] private Collider2D passageCollider;

    [Header("Звуки")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [Range(0f, 1f)][SerializeField] private float volume = 1f;

    [Header("Переоткрытие")]
    [Tooltip("Можно ли закрыть шкаф обратно повторным нажатием Space, когда он открыт и пуст.")]
    [SerializeField] private bool allowClosing = true;

    private SpriteRenderer _spriteRenderer;
    private AudioSource _audioSource;

    private bool _playerInRange;
    private bool _isOpen;
    private bool _isOccupied;
    private float _cooldownTimer;

    private GameObject _player;
    private Player _playerController;
    private SpriteRenderer _playerSpriteRenderer;
    private Collider2D _playerCollider;

    public bool IsOpen => _isOpen;
    public bool IsOccupied => _isOccupied;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();

        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.spatialBlend = 1f;
            _audioSource.playOnAwake = false;
        }

        if (passageCollider == null)
        {
            var colliders = GetComponents<Collider2D>();
            foreach (var col in colliders)
            {
                if (!col.isTrigger)
                {
                    passageCollider = col;
                    break;
                }
            }

            if (passageCollider == null)
                Debug.LogWarning($"[FakeHidingSpot] На объекте '{name}' не найден солид-коллайдер (Is Trigger = false). Добавь его размером ровно с дверной проём и назначь в поле Passage Collider.");
        }
    }

    private void Start()
    {
        if (exitPoint == null)
        {
            exitPoint = new GameObject("ExitPoint").transform;
            exitPoint.parent = transform;
            exitPoint.localPosition = new Vector3(0, -1f, 0);
        }

        RefreshVisuals();
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (_cooldownTimer > 0)
            _cooldownTimer -= Time.deltaTime;

        // ── Игрок спрятан внутри — единственное доступное действие: выйти ──
        if (_isOccupied)
        {
            if (keyboard[interactKey].wasPressedThisFrame && _cooldownTimer <= 0)
                ExitOccupiedMode();
            return;
        }

        if (!_playerInRange) return;

        if (keyboard[interactKey].wasPressedThisFrame && _cooldownTimer <= 0)
        {
            if (!_isOpen)
                Open();
            else if (allowClosing)
                TryClose();
        }
    }

    private void Open()
    {
        _isOpen = true;
        _cooldownTimer = interactionCooldown;

        if (passageCollider != null)
            passageCollider.enabled = false;

        PlaySound(openSound);
        RefreshVisuals();
    }

    /// <summary>
    /// Попытка закрыть открытый шкаф. Если игрок физически стоит в проёме —
    /// вместо блокировки коллайдером (что вытолкнуло бы игрока физикой)
    /// переключаемся в режим "игрок спрятался внутри".
    /// </summary>
    private void TryClose()
    {
        _cooldownTimer = interactionCooldown;

        if (IsPlayerInsidePassage())
            EnterOccupiedMode();
        else
            Close();
    }

    private void Close()
    {
        _isOpen = false;

        if (passageCollider != null)
            passageCollider.enabled = true;

        PlaySound(closeSound);
        RefreshVisuals();
    }

    private bool IsPlayerInsidePassage()
    {
        if (_player == null || passageCollider == null) return false;
        return passageCollider.bounds.Contains(_player.transform.position);
    }

    private void EnterOccupiedMode()
    {
        _isOccupied = true;
        _isOpen = false;

        if (_playerController != null)
        {
            _playerController.ForceStop();
            _player.transform.position = transform.position;
        }

        if (_playerSpriteRenderer != null) _playerSpriteRenderer.enabled = false;
        if (_playerCollider != null) _playerCollider.enabled = false;

        // Дверной проём снова "запечатан" — снаружи шкаф выглядит обычным закрытым
        if (passageCollider != null)
            passageCollider.enabled = true;

        PlaySound(closeSound);
        RefreshVisuals();
    }

    private void ExitOccupiedMode()
    {
        _isOccupied = false;
        _cooldownTimer = interactionCooldown;

        if (_player != null)
            _player.transform.position = (exitPoint != null) ? exitPoint.position : transform.position + Vector3.down;

        if (_playerSpriteRenderer != null) _playerSpriteRenderer.enabled = true;
        if (_playerCollider != null) _playerCollider.enabled = true;

        if (_playerController != null) _playerController.ExitHiding();

        RefreshVisuals();
    }

    private void RefreshVisuals()
    {
        if (_spriteRenderer == null) return;

        if (_isOccupied)
            _spriteRenderer.sprite = occupiedSprite != null ? occupiedSprite : closedSprite;
        else
            _spriteRenderer.sprite = _isOpen ? openSprite : closedSprite;
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && _audioSource != null)
            _audioSource.PlayOneShot(clip, volume);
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
        // Не теряем ссылки на игрока, пока он спрятан внутри (как и в HidingSpot)
        if (other.CompareTag("Player") && !_isOccupied)
            _playerInRange = false;
    }
}