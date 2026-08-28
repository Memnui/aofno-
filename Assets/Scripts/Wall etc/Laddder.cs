using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

/// <summary>
/// Лестница внутри дома — телепортирует игрока между этажами.
/// Каждый этаж — отдельная отдалённая территория (как разные дома на карте).
/// При нажатии F рядом со ступеньками — плавный быстрый переход на этаж выше или ниже.
///
/// НАСТРОЙКА В UNITY:
///  1) Нужно ДВОЕ таких объектов: один на первом этаже, второй на втором.
///     Они являются "парой" — один ведёт вверх, другой вниз.
///  2) На каждом:
///     - BoxCollider2D (Is Trigger = true) — зона взаимодействия.
///     - Спрайт ступенек.
///     - Этот скрипт.
///  3) В поле Exit Point назначь пустой GameObject, стоящий у подножия/вершины
///     ПАРНОЙ лестницы (т.е. точку появления игрока на другом этаже).
///  4) Direction:
///     - Up   — эта лестница ведёт НА этаж ВЫШЕ.
///     - Down — эта лестница ведёт НА этаж НИЖЕ.
///  5) Transition Duration — длительность затемнения экрана при переходе.
/// </summary>
public class IndoorStairs : MonoBehaviour
{
    public enum StairsDirection { Up, Down }

    [Header("Направление")]
    [SerializeField] private StairsDirection direction = StairsDirection.Up;

    [Header("Точка выхода (на другом этаже)")]
    [Tooltip("Пустой GameObject у подножия/вершины ПАРНОЙ лестницы")]
    [SerializeField] private Transform exitPoint;

    [Header("Переход")]
    [SerializeField] private float transitionDuration = 0.25f;
    [SerializeField] private CanvasGroup fadeCanvasGroup; // чёрный CanvasGroup на UI для затемнения

    [Header("Управление")]
    [SerializeField] private Key interactKey = Key.F;
    [SerializeField] private float interactionCooldown = 1f;

    [Header("Звук")]
    [SerializeField] private AudioClip stairsSound;
    [Range(0f, 1f)][SerializeField] private float volume = 1f;

    [Header("Камера")]
    [SerializeField] private SmoothCamera2D smoothCamera;

    private bool _playerInRange;
    private bool _isTransitioning;
    private float _cooldownTimer;
    private Player _playerController;
    private AudioSource _audio;

    private void Awake()
    {
        _audio = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        _audio.spatialBlend = 1f;

        if (smoothCamera == null)
            smoothCamera = FindAnyObjectByType<SmoothCamera2D>();
    }

    private void Update()
    {
        if (!_playerInRange || _isTransitioning) return;
        if (_cooldownTimer > 0) { _cooldownTimer -= Time.deltaTime; return; }

        if (Keyboard.current[interactKey].wasPressedThisFrame)
            StartCoroutine(DoTransition());
    }

    private IEnumerator DoTransition()
    {
        if (_playerController == null || exitPoint == null)
        {
            Debug.LogWarning("[IndoorStairs] Player или Exit Point не назначен!");
            yield break;
        }

        _isTransitioning = true;
        _playerController.isMovementLocked = true;

        if (stairsSound != null) _audio.PlayOneShot(stairsSound, volume);

        // Затемнение
        yield return StartCoroutine(Fade(0f, 1f));

        // Телепорт
        _playerController.SetPosition(exitPoint.position);

        // Небольшая пауза на чёрном экране для ощущения перехода
        yield return new WaitForSecondsRealtime(0.05f);

        // Осветление
        yield return StartCoroutine(Fade(1f, 0f));

        _playerController.isMovementLocked = false;
        _isTransitioning = false;
        _cooldownTimer = interactionCooldown;
    }

    private IEnumerator Fade(float from, float to)
    {
        if (fadeCanvasGroup == null)
        {
            // Нет CanvasGroup — просто ждём
            yield return new WaitForSecondsRealtime(transitionDuration);
            yield break;
        }

        fadeCanvasGroup.gameObject.SetActive(true);
        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(from, to, elapsed / transitionDuration);
            yield return null;
        }
        fadeCanvasGroup.alpha = to;

        if (to <= 0f) fadeCanvasGroup.gameObject.SetActive(false);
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
    }

    private void OnDrawGizmos()
    {
        if (exitPoint == null) return;
        Gizmos.color = direction == StairsDirection.Up ? Color.cyan : Color.yellow;
        Gizmos.DrawLine(transform.position, exitPoint.position);
        Gizmos.DrawWireSphere(exitPoint.position, 0.2f);
    }
}