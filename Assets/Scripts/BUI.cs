using UnityEngine;
using UnityEngine.EventSystems;

public class ChoiceButtonUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float hoverScale = 1.1f;
    [SerializeField] private float animationSpeed = 10f;

    private Vector3 _originalScale;
    private Vector3 _targetScale;

    void Awake()
    {
        _originalScale = transform.localScale;
        _targetScale = _originalScale;
    }

    void OnEnable()
    {
        transform.localScale = _originalScale;
        _targetScale = _originalScale;
    }

    void Update()
    {
        // Плавное изменение размера
        transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * animationSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _targetScale = _originalScale * hoverScale;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _targetScale = _originalScale;
    }
}