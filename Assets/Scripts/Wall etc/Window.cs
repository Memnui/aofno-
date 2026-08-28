using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

/// <summary>
/// Окно — интерактивное, имеет два состояния: открыто и закрыто.
/// Логика:
///  - Первое нажатие F → открывает или закрывает окно (выводит подсказку).
///  - Второе нажатие F (только если окно ОТКРЫТО) → телепортирует игрока.
///  - Если окно ЗАКРЫТО → F ничего не делает.
///
/// НАСТРОЙКА В UNITY:
///  1) Создай GameObject "Window" со спрайтом.
///  2) Добавь BoxCollider2D (Is Trigger = true) — зона взаимодействия.
///  3) Создай две точки выхода:
///     - "ExitInside"  — куда попадает игрок при прыжке снаружи в дом.
///     - "ExitOutside" — куда попадает игрок при прыжке изнутри на улицу.
///  4) В Canvas с UI создай TextMeshProUGUI для подсказки:
///     - Создай новый Text (TextMeshProUGUI), размести в центре.
///     - Сделай его неактивным по умолчанию.
///     - Перетащи в поле Hint Text на скрипте Window.
///  5) Добавь этот скрипт на Window и назначь все поля.
/// </summary>
public class Window : MonoBehaviour
{
    [Header("Точки выхода")]
    [SerializeField] private Transform exitInsidePoint;
    [SerializeField] private Transform exitOutsidePoint;

    [Header("Спрайты")]
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;

    [Header("UI подсказка")]
    [Tooltip("TextMeshProUGUI объект в Canvas для вывода подсказки 'Окно открыто/закрыто'")]
    [SerializeField] private TextMeshProUGUI hintText;
    [SerializeField] private float hintShowDuration = 1.5f;

    [Header("Звуки")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [SerializeField] private AudioClip jumpSound;
    [Range(0f, 1f)][SerializeField] private float volume = 1f;

    [Header("Управление")]
    [SerializeField] private Key interactKey = Key.F;
    [SerializeField] private float interactionCooldown = 0.4f;
    [SerializeField] private bool startsOpen = false;

    [Header("Камера")]
    [Tooltip("SmoothCamera2D для переключения Indoor статуса")]
    [SerializeField] private SmoothCamera2D smoothCamera;

    private SpriteRenderer _sr;
    private AudioSource _audio;
    private bool _isOpen;
    private bool _playerInRange;
    private bool _playerIsInside;
    private float _cooldownTimer;
    private Player _playerController;
    private Coroutine _hintCoroutine;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _audio = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        _audio.spatialBlend = 1f;

        GetComponent<Collider2D>().isTrigger = true;

        if (smoothCamera == null)
            smoothCamera = FindAnyObjectByType<SmoothCamera2D>();
    }

    private void Start()
    {
        _isOpen = startsOpen;
        ApplyVisuals();
    }

    private void Update()
    {
        if (!_playerInRange || _playerController == null) return;
        if (_cooldownTimer > 0) { _cooldownTimer -= Time.deltaTime; return; }

        if (Keyboard.current[interactKey].wasPressedThisFrame)
        {
            if (_isOpen)
            {
                // Окно открыто — прыгаем через него
                Jump();
            }
            else
            {
                // Окно закрыто — открываем его
                OpenWindow();
            }

            _cooldownTimer = interactionCooldown;
        }
    }

    private void OpenWindow()
    {
        _isOpen = true;
        ApplyVisuals();
        PlaySound(openSound);
        ShowHint("Окно открыто");
    }

    private void CloseWindow()
    {
        _isOpen = false;
        ApplyVisuals();
        PlaySound(closeSound);
        ShowHint("Окно закрыто");
    }

    private void Jump()
    {
        if (_playerController == null) return;

        Transform target = _playerIsInside ? exitOutsidePoint : exitInsidePoint;
        if (target == null)
        {
            Debug.LogWarning("[Window] Точка выхода не назначена!");
            return;
        }

        PlaySound(jumpSound);

        _playerController.SetPosition(target.position);

        if (smoothCamera != null)
            smoothCamera.SetIndoorStatus(!_playerIsInside);

        _playerIsInside = !_playerIsInside;

        // После прыжка закрываем окно (игрок переместился, окно автоматически закрывается)
        CloseWindow();
    }

    private void ApplyVisuals()
    {
        if (_sr != null)
            _sr.sprite = _isOpen ? (openSprite != null ? openSprite : closedSprite) : closedSprite;
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && _audio != null)
            _audio.PlayOneShot(clip, volume);
    }

    private void ShowHint(string text)
    {
        if (hintText == null) return;

        if (_hintCoroutine != null) StopCoroutine(_hintCoroutine);
        _hintCoroutine = StartCoroutine(HintRoutine(text));
    }

    private IEnumerator HintRoutine(string text)
    {
        hintText.text = text;
        hintText.gameObject.SetActive(true);
        yield return new WaitForSeconds(hintShowDuration);
        hintText.gameObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = true;
        _playerController = other.GetComponent<Player>();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = false;

        if (_hintCoroutine != null)
        {
            StopCoroutine(_hintCoroutine);
            _hintCoroutine = null;
            if (hintText != null) hintText.gameObject.SetActive(false);
        }
    }

    /// <summary>Явно задать, с какой стороны находится игрок (если установить с кода).</summary>
    public void SetPlayerIsInside(bool inside) => _playerIsInside = inside;
}