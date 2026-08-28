using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class PanelAnimator : MonoBehaviour
{
    public enum AnimationType
    {
        SlideAndFade,
        FadeOnly
    }

    [Header("Настройки Анимации")]
    public AnimationType currentAnimationType = AnimationType.SlideAndFade;
    public float animationSpeed = 10f;

    [Header("Настройки Позиции")]
    public Vector3 startPosition;
    public Vector3 endPosition;

    private CanvasGroup _canvasGroup;
    private Vector3 _targetPosition;
    private bool _isOpen = false;

    public bool IsOpen => _isOpen;

    void Awake()
    {
        // ❗ Убедимся, что компонент CanvasGroup всегда получен здесь.
        _canvasGroup = GetComponent<CanvasGroup>();

        InitializePanelState();
    }

    void InitializePanelState()
    {
        // Это необходимо, чтобы избежать ошибки, если Awake вызван повторно
        if (_canvasGroup == null)
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        // Установка начальных состояний
        if (currentAnimationType == AnimationType.FadeOnly)
        {
            transform.localPosition = endPosition;
            _targetPosition = endPosition;
        }
        else
        {
            transform.localPosition = startPosition;
            _targetPosition = startPosition;
        }

        _canvasGroup.alpha = 0f;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;

        // gameObject.SetActive(false); // Мы полагаемся на PauseController, который включает/выключает объект.
    }

    void Update()
    {
        // 🚨 ОТЛАДКА: Проверьте консоль. Если это сообщение не появляется, 
        // Update() не работает, и проблема в компиляции или активности родительского объекта.
        // Debug.Log("PanelAnimator Update Running: " + gameObject.name);

        // Safety Check: Если по какой-то причине CanvasGroup отсутствует или скрипт сбойнул
        if (_canvasGroup == null) return;

        float delta = Time.unscaledDeltaTime * animationSpeed;
        float targetAlpha = _isOpen ? 1f : 0f;

        // 1. Плавное движение панели (Slide)
        if (currentAnimationType == AnimationType.SlideAndFade)
        {
            transform.localPosition = Vector3.Lerp(
                transform.localPosition,
                _targetPosition,
                delta
            );
        }

        // 2. Плавное проявление/затухание (Fade)
        _canvasGroup.alpha = Mathf.Lerp(
            _canvasGroup.alpha,
            targetAlpha,
            delta
        );

        // 3. Отключение объекта после завершения (для оптимизации)
        if (!_isOpen && _canvasGroup.alpha < 0.01f)
        {
            if (currentAnimationType == AnimationType.FadeOnly ||
                Vector3.Distance(transform.localPosition, startPosition) < 0.1f)
            {
                gameObject.SetActive(false);
            }
        }
    }

    // ... (Методы OpenPanel и ClosePanel остаются без изменений)

    public void OpenPanel()
    {
        if (_isOpen) return;

        _isOpen = true;
        gameObject.SetActive(true); // Включаем объект, чтобы Update заработал
        _canvasGroup.interactable = true;
        _canvasGroup.blocksRaycasts = true;
        _targetPosition = endPosition;
    }

    public void ClosePanel()
    {
        if (!_isOpen) return;

        _isOpen = false;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;

        if (currentAnimationType == AnimationType.SlideAndFade)
        {
            _targetPosition = startPosition;
        }
    }
}