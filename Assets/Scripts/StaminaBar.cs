using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class StaminaBar : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Image fillImage;

    [Header("Размеры Fill (в пикселях)")]
    [SerializeField] private float fillMaxWidth = 196f;
    [SerializeField] private float fillHeight = 16f;
    [SerializeField] private Vector2 fillOffset = new Vector2(2f, 0f);

    [Header("Направление")]
    [SerializeField] private FillDirection fillDirection = FillDirection.LeftToRight;

    [Header("Плавное появление / исчезновение")]
    [SerializeField] private float fadeSpeed = 4f;   // Скорость проявляния и исчезновения
    [SerializeField] private float hideDelay = 0.8f; // Задержка перед скрытием после полного заполнения

    private RectTransform _fillRect;
    private CanvasGroup _canvasGroup;
    private float _targetAlpha = 0f;
    private float _hideTimer = 0f;
    private bool _isFull = true;

    public enum FillDirection
    {
        LeftToRight,   // Уменьшается справа (стандартно)
        RightToLeft,   // Уменьшается слева
        Center         // Уменьшается с обеих сторон
    }

    private void Awake()
    {
        if (fillImage != null)
            _fillRect = fillImage.GetComponent<RectTransform>();

        _canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        if (_fillRect != null)
        {
            ConfigureFillAnchors();
            _fillRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, fillHeight);
        }

        // При старте игры стамина заполнена и скрыта
        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 0f;
            _targetAlpha = 0f;
        }
    }

    private void Update()
    {
        if (_canvasGroup == null) return;

        // Если стамина заполнена — отсчитываем задержку перед плавным исчезновением
        if (_isFull && _targetAlpha > 0f)
        {
            if (_hideTimer > 0f)
            {
                _hideTimer -= Time.deltaTime;
            }
            else
            {
                _targetAlpha = 0f;
            }
        }

        // Плавная интерполяция прозрачности
        if (!Mathf.Approximately(_canvasGroup.alpha, _targetAlpha))
        {
            _canvasGroup.alpha = Mathf.MoveTowards(_canvasGroup.alpha, _targetAlpha, fadeSpeed * Time.deltaTime);
        }
    }

    private void ConfigureFillAnchors()
    {
        switch (fillDirection)
        {
            case FillDirection.LeftToRight:
                _fillRect.anchorMin = new Vector2(0, 0.5f);
                _fillRect.anchorMax = new Vector2(0, 0.5f);
                _fillRect.pivot = new Vector2(0, 0.5f);
                _fillRect.anchoredPosition = fillOffset;
                break;

            case FillDirection.RightToLeft:
                _fillRect.anchorMin = new Vector2(1, 0.5f);
                _fillRect.anchorMax = new Vector2(1, 0.5f);
                _fillRect.pivot = new Vector2(1, 0.5f);
                _fillRect.anchoredPosition = new Vector2(-fillOffset.x, fillOffset.y);
                break;

            case FillDirection.Center:
                _fillRect.anchorMin = new Vector2(0.5f, 0.5f);
                _fillRect.anchorMax = new Vector2(0.5f, 0.5f);
                _fillRect.pivot = new Vector2(0.5f, 0.5f);
                _fillRect.anchoredPosition = new Vector2(0, fillOffset.y);
                break;
        }
    }

    public void SetMaxStamina(float maxStamina)
    {
        if (_fillRect != null)
        {
            _fillRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, fillMaxWidth);
        }
    }

    public void SetStamina(float currentStamina, float maxStamina)
    {
        if (_fillRect == null) return;

        float ratio = Mathf.Clamp01(currentStamina / maxStamina);
        float width = fillMaxWidth * ratio;

        _fillRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);

        // Если стамина тратится/не полная — мгновенно включаем видимость (начнется плавная проявляемость)
        if (ratio < 0.999f)
        {
            _isFull = false;
            _targetAlpha = 1f;
        }
        else
        {
            // Как только стамина заполнилась до 100% — запускаем таймер перед скрытием
            if (!_isFull)
            {
                _isFull = true;
                _hideTimer = hideDelay;
            }
        }
    }
}