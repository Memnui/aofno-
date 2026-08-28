using UnityEngine;
using UnityEngine.UI;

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

    private RectTransform _fillRect;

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
    }

    private void Start()
    {
        if (_fillRect != null)
        {
            ConfigureFillAnchors();
            _fillRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, fillHeight);

            Debug.Log($"[StaminaBar] Fill configured: width={fillMaxWidth}, height={fillHeight}, offset={fillOffset}, direction={fillDirection}");
        }
    }

    private void ConfigureFillAnchors()
    {
        switch (fillDirection)
        {
            case FillDirection.LeftToRight:
                // Якорь слева, растёт вправо
                _fillRect.anchorMin = new Vector2(0, 0.5f);
                _fillRect.anchorMax = new Vector2(0, 0.5f);
                _fillRect.pivot = new Vector2(0, 0.5f);
                _fillRect.anchoredPosition = fillOffset;
                break;

            case FillDirection.RightToLeft:
                // Якорь справа, растёт влево
                _fillRect.anchorMin = new Vector2(1, 0.5f);
                _fillRect.anchorMax = new Vector2(1, 0.5f);
                _fillRect.pivot = new Vector2(1, 0.5f);
                _fillRect.anchoredPosition = new Vector2(-fillOffset.x, fillOffset.y);
                break;

            case FillDirection.Center:
                // Якорь по центру, растёт в обе стороны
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
    }
}