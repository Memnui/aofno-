using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections;

/// <summary>
/// UI менеджер осмотра предметов.
/// Плавно выкатывает панель с текстом, поддерживает несколько плашек.
///
/// НАСТРОЙКА В UNITY:
///  1) Создай в Canvas структуру:
///     InspectPanel (RectTransform — этот скрипт)
///     ├─ Background (Image — фон плашки)
///     ├─ ItemImage  (Image — спрайт предмета, необязательно)
///     ├─ TitleText  (TextMeshProUGUI — заголовок)
///     ├─ PageText   (TextMeshProUGUI — текст страницы)
///     └─ HintText   (TextMeshProUGUI — подсказка "E — далее / закрыть")
///  2) InspectPanel сделай неактивным по умолчанию.
///  3) Настрой SlideOffset — откуда выезжает панель
///     (например 400 = справа, -400 = слева, снизу — менять Y).
/// </summary>
public class ItemInspectUI : MonoBehaviour
{
    public static ItemInspectUI Instance { get; private set; }

    [Header("UI элементы")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private Image itemImage;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI pageText;
    [SerializeField] private TextMeshProUGUI hintText;

    [Header("Анимация")]
    [Tooltip("Смещение панели когда скрыта (например X=400 = справа за экраном)")]
    [SerializeField] private Vector2 slideOffset = new Vector2(400f, 0f);
    [SerializeField] private float slideDuration = 0.25f;

    [Header("Подсказки")]
    [SerializeField] private string hintNext = "E — далее";
    [SerializeField] private string hintClose = "E — закрыть";

    private string[] _pages;
    private int _currentPage;
    private System.Action _onClose;
    private Coroutine _slideCoroutine;
    private Vector2 _shownPos;
    private bool _isVisible;

    private void Awake()
    {
        Instance = this;

        if (panel == null) panel = GetComponent<RectTransform>();
        _shownPos = panel.anchoredPosition;
        panel.anchoredPosition = _shownPos + slideOffset;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!_isVisible) return;

        if (Keyboard.current != null && Keyboard.current[Key.E].wasPressedThisFrame)
        {
            if (_currentPage < _pages.Length - 1)
                ShowPage(++_currentPage);
            else
                Hide();
        }
    }

    public void Show(ItemInspect item, System.Action onClose)
    {
        string[] pages = item.pages != null && item.pages.Length > 0
            ? item.pages
            : new string[] { "" };
        ShowInternal(item.itemTitle, pages, item.itemSprite, onClose);
    }

    /// <summary>
    /// Показывает текст для предмета, который уже виден прямо в мире
    /// (после того как камера подъехала к нему) — без иконки в панели,
    /// сам предмет на экране и есть "картинка".
    /// </summary>
    public void ShowWorldText(string title, string[] pages, System.Action onClose)
    {
        string[] safePages = pages != null && pages.Length > 0
            ? pages
            : new string[] { "" };
        ShowInternal(title, safePages, null, onClose);
    }

    private void ShowInternal(string title, string[] pages, Sprite sprite, System.Action onClose)
    {
        _pages = pages;
        _currentPage = 0;
        _onClose = onClose;
        _isVisible = true;

        if (titleText != null)
        {
            titleText.text = title;
            titleText.gameObject.SetActive(!string.IsNullOrEmpty(title));
        }

        if (itemImage != null)
        {
            itemImage.sprite = sprite;
            itemImage.gameObject.SetActive(sprite != null);
        }

        ShowPage(0);

        gameObject.SetActive(true);
        if (_slideCoroutine != null) StopCoroutine(_slideCoroutine);
        _slideCoroutine = StartCoroutine(Slide(_shownPos + slideOffset, _shownPos));
    }

    public void Hide()
    {
        if (!_isVisible) return;
        _isVisible = false;

        if (_slideCoroutine != null) StopCoroutine(_slideCoroutine);
        _slideCoroutine = StartCoroutine(Slide(_shownPos, _shownPos + slideOffset, () =>
        {
            gameObject.SetActive(false);
            _onClose?.Invoke();
        }));
    }

    private void ShowPage(int index)
    {
        if (pageText != null)
            pageText.text = _pages[index];

        if (hintText != null)
            hintText.text = index < _pages.Length - 1 ? hintNext : hintClose;
    }

    private IEnumerator Slide(Vector2 from, Vector2 to, System.Action onDone = null)
    {
        float elapsed = 0f;
        panel.anchoredPosition = from;

        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            // Плавное замедление в конце (ease-out)
            t = 1f - (1f - t) * (1f - t);
            panel.anchoredPosition = Vector2.Lerp(from, to, t);
            yield return null;
        }

        panel.anchoredPosition = to;
        onDone?.Invoke();
    }
}