using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

/// <summary>
/// Осмотр предмета прямо в мире (картина, записка на стене и т.п.).
/// Работает ТЕМ ЖЕ способом, что и диалог с NPC: камера просто начинает
/// следить за точкой осмотра вместо игрока (через EnterFocusZoom/ExitFocusZoom),
/// и остаётся там пока явно не будет возвращена — это гарантирует, что камера
/// не "сбежит" раньше времени, пока не закроется текст.
///
/// НАСТРОЙКА В UNITY:
///  1) На предмет (например картину) добавь BoxCollider2D (Is Trigger = true).
///  2) Позицию камеры при осмотре можно задать ДВУМЯ способами:
///     A) Transform — создай дочерний пустой GameObject "FocusPoint" рядом
///        с предметом, перетащи его в поле Focus Point (Use Manual Coordinates
///        должен быть выключен).
///     B) Координаты — включи Use Manual Coordinates и впиши X/Y прямо
///        в поле Focus Coordinates (относительно предмета или абсолютные).
///  3) Добавь этот скрипт, заполни Pages текстом.
/// </summary>
public class WorldItemInspect : MonoBehaviour
{
    [Header("Текст")]
    [TextArea(2, 5)]
    public string[] pages;
    public string itemTitle = "";

    [Header("Камера")]
    public bool useManualCoordinates = false;
    public Transform focusPoint;
    public Vector2 focusCoordinates = Vector2.zero;
    public bool coordinatesAreRelative = true;
    [Tooltip("Размер камеры (зум) во время осмотра — меньше = ближе")]
    public float focusZoom = 3f;
    [Tooltip("Примерное время, за которое камера долетает до точки (для паузы перед показом текста)")]
    public float cameraSettleTime = 0.5f;

    private bool playerNearby;
    private bool isInspecting;
    private float cooldown;

    private Player player;
    private SpriteRenderer playerSprite; // Ссылка на спрайт игрока для изменения прозрачности
    private Transform _anchor; // используется только в режиме координат

    private void Awake()
    {
        player = FindAnyObjectByType<Player>();

        // Получаем SpriteRenderer игрока для управления невидимостью
        if (player != null)
        {
            playerSprite = player.GetComponent<SpriteRenderer>();
        }

        if (useManualCoordinates)
        {
            GameObject anchorObj = new GameObject(name + "_FocusAnchor");
            _anchor = anchorObj.transform;
        }
    }

    private void Update()
    {
        if (cooldown > 0) cooldown -= Time.deltaTime;

        if (!playerNearby || isInspecting) return;
        if (cooldown > 0) return;

        if (Keyboard.current != null && Keyboard.current[Key.E].wasPressedThisFrame)
        {
            StartCoroutine(InspectRoutine());
            cooldown = 0.3f;
        }
    }

    /// <summary>Возвращает Transform, за которым должна следить камера.</summary>
    private Transform GetFocusTarget()
    {
        if (useManualCoordinates && _anchor != null)
        {
            _anchor.position = coordinatesAreRelative
                ? transform.position + new Vector3(focusCoordinates.x, focusCoordinates.y, 0f)
                : new Vector3(focusCoordinates.x, focusCoordinates.y, 0f);
            return _anchor;
        }

        return focusPoint != null ? focusPoint : transform;
    }

    private IEnumerator InspectRoutine()
    {
        isInspecting = true;

        if (player != null)
        {
            player.isMovementLocked = true;
        }

        // Камера переключается на точку осмотра, а игрок плавно исчезает
        if (SmoothCamera2D.Instance != null)
        {
            SmoothCamera2D.Instance.EnterFocusZoom(GetFocusTarget(), focusZoom);
            StartCoroutine(FadePlayerAlpha(0f, cameraSettleTime)); // Плавное исчезновение
            yield return new WaitForSeconds(cameraSettleTime);
        }

        // Показываем текст и ждём, пока игрок его не закроет (последняя страница → E)
        bool closed = false;
        if (ItemInspectUI.Instance != null)
            ItemInspectUI.Instance.ShowWorldText(itemTitle, pages, () => closed = true);
        else
            closed = true;

        while (!closed) yield return null;

        // Камера возвращается к игроку, а игрок плавно появляется
        if (SmoothCamera2D.Instance != null)
        {
            SmoothCamera2D.Instance.ExitFocusZoom();
            StartCoroutine(FadePlayerAlpha(1f, cameraSettleTime)); // Плавное появление
            yield return new WaitForSeconds(cameraSettleTime);
        }

        if (player != null)
        {
            player.isMovementLocked = false;
        }
        isInspecting = false;
    }

    /// <summary>Корутина для плавного изменения прозрачности игрока</summary>
    private IEnumerator FadePlayerAlpha(float targetAlpha, float duration)
    {
        if (playerSprite == null) yield break;

        Color startColor = playerSprite.color;
        float startAlpha = startColor.a;
        float timeElapsed = 0f;

        while (timeElapsed < duration)
        {
            timeElapsed += Time.deltaTime;
            float newAlpha = Mathf.Lerp(startAlpha, targetAlpha, timeElapsed / duration);
            playerSprite.color = new Color(startColor.r, startColor.g, startColor.b, newAlpha);
            yield return null;
        }

        // Гарантируем точное финальное значение
        playerSprite.color = new Color(startColor.r, startColor.g, startColor.b, targetAlpha);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player")) playerNearby = true;
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;
        playerNearby = false;

        if (isInspecting)
        {
            StopAllCoroutines(); // Остановит и осмотр, и корутину фейда, если она работала
            isInspecting = false;

            if (ItemInspectUI.Instance != null) ItemInspectUI.Instance.Hide();
            if (SmoothCamera2D.Instance != null) SmoothCamera2D.Instance.ExitFocusZoom();

            if (player != null)
            {
                player.isMovementLocked = false;

                // Моментально возвращаем видимость, если игрок ушел (или его толкнули) во время осмотра
                if (playerSprite != null)
                {
                    Color c = playerSprite.color;
                    playerSprite.color = new Color(c.r, c.g, c.b, 1f);
                }
            }
        }
    }

    private void OnDestroy()
    {
        if (_anchor != null) Destroy(_anchor.gameObject);
    }
}