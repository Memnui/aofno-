using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class ButtonSlideAnimation : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Настройки выезжающего спрайта")]
    [Tooltip("Перетащи сюда RectTransform спрайта, который должен выезжать")]
    public RectTransform slidingSprite;

    [Tooltip("Позиция спрайта, когда он спрятан за кнопкой")]
    public Vector2 hiddenPosition;

    [Tooltip("Позиция спрайта, когда он выехал")]
    public Vector2 shownPosition;

    [Tooltip("Скорость анимации выезда и появления")]
    public float animationSpeed = 10f;

    private Coroutine animationCoroutine;
    private CanvasGroup canvasGroup;

    void Start()
    {
        if (slidingSprite != null)
        {
            // Устанавливаем спрайт в спрятанную позицию
            slidingSprite.anchoredPosition = hiddenPosition;

            // Пытаемся получить компонент CanvasGroup на спрайте
            canvasGroup = slidingSprite.GetComponent<CanvasGroup>();

            // Если его нет — скрипт заботливо добавит его сам
            if (canvasGroup == null)
            {
                canvasGroup = slidingSprite.gameObject.AddComponent<CanvasGroup>();
            }

            // Делаем спрайт полностью невидимым при старте игры
            canvasGroup.alpha = 0f;

            // Отключаем блокировку лучей, чтобы невидимый спрайт не перекрывал клики
            canvasGroup.blocksRaycasts = false;
        }
    }

    // Срабатывает, когда мышка НАВОДИТСЯ на кнопку
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (slidingSprite == null || canvasGroup == null) return;

        if (animationCoroutine != null) StopCoroutine(animationCoroutine);

        // Запускаем корутину: двигаем в shownPosition и делаем альфу (непрозрачность) = 1
        animationCoroutine = StartCoroutine(AnimateSprite(shownPosition, 1f));
    }

    // Срабатывает, когда мышка УХОДИТ с кнопки
    public void OnPointerExit(PointerEventData eventData)
    {
        if (slidingSprite == null || canvasGroup == null) return;

        if (animationCoroutine != null) StopCoroutine(animationCoroutine);

        // Запускаем корутину: двигаем в hiddenPosition и делаем альфу = 0
        animationCoroutine = StartCoroutine(AnimateSprite(hiddenPosition, 0f));
    }

    // Общая корутина для движения и изменения прозрачности
    private IEnumerator AnimateSprite(Vector2 targetPos, float targetAlpha)
    {
        // Выполняем цикл, пока спрайт не достигнет нужной позиции ИЛИ нужной прозрачности
        while (Vector2.Distance(slidingSprite.anchoredPosition, targetPos) > 0.1f ||
               Mathf.Abs(canvasGroup.alpha - targetAlpha) > 0.01f)
        {
            // Плавное движение
            slidingSprite.anchoredPosition = Vector2.Lerp(slidingSprite.anchoredPosition, targetPos, animationSpeed * Time.deltaTime);

            // Плавное изменение прозрачности
            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, animationSpeed * Time.deltaTime);

            yield return null;
        }

        // Точная установка значений в самом конце, чтобы избежать микро-погрешностей
        slidingSprite.anchoredPosition = targetPos;
        canvasGroup.alpha = targetAlpha;
    }
}