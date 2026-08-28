using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// Добавьте этот скрипт к любому элементу UI, который должен плавно исчезать во время диалога.
[RequireComponent(typeof(CanvasGroup))]
public class UIImageController : MonoBehaviour
{
    // === КОНСТАНТЫ ПЛАВНОГО ПЕРЕХОДА ===
    private const float FADE_DURATION = 0.4f;
    private const float TARGET_ALPHA_VISIBLE = 1.0f;
    private const float TARGET_ALPHA_HIDDEN = 0.0f;

    [Tooltip("CanvasGroup, который будет контролировать прозрачность.")]
    private CanvasGroup controlledCanvasGroup;

    private bool initialVisibilityState = true;

    void Awake()
    {
        controlledCanvasGroup = GetComponent<CanvasGroup>();
        if (controlledCanvasGroup == null)
        {
            Debug.LogError("UIImageController требует CanvasGroup на этом объекте!");
            enabled = false;
            return;
        }

        // Сохраняем начальное состояние
        controlledCanvasGroup.alpha = TARGET_ALPHA_VISIBLE;
        initialVisibilityState = (controlledCanvasGroup.alpha > 0.01f);
    }

    /// <summary>
    /// Запускает плавное исчезновение UI-элемента.
    /// </summary>
    public void HideSmoothly()
    {
        if (controlledCanvasGroup == null) return;

        // === ИСПРАВЛЕНИЕ ОШИБКИ ===
        // Если объект уже выключен (неактивен в иерархии), мы не можем запустить корутину.
        // Просто сразу ставим прозрачность на 0 и выходим.
        if (!gameObject.activeInHierarchy)
        {
            controlledCanvasGroup.alpha = TARGET_ALPHA_HIDDEN;
            controlledCanvasGroup.blocksRaycasts = false;
            return;
        }

        // Блокируем клики немедленно
        controlledCanvasGroup.blocksRaycasts = false;

        StopAllCoroutines();
        StartCoroutine(FadeCanvasGroup(TARGET_ALPHA_HIDDEN));
    }

    /// <summary>
    /// Запускает плавное появление UI-элемента.
    /// </summary>
    public void ShowSmoothly()
    {
        if (controlledCanvasGroup == null) return;

        if (initialVisibilityState)
        {
            // === ИСПРАВЛЕНИЕ ОШИБКИ ===
            // Перед запуском корутины обязательно включаем объект,
            // иначе получим ту же ошибку при попытке показать его.
            gameObject.SetActive(true);

            StopAllCoroutines();
            StartCoroutine(FadeInAndEnableInteractions());
        }
    }

    /// <summary>
    /// Корутина для плавного изменения прозрачности.
    /// </summary>
    private IEnumerator FadeCanvasGroup(float endAlpha)
    {
        float startAlpha = controlledCanvasGroup.alpha;
        float time = 0;

        while (time < FADE_DURATION)
        {
            time += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, endAlpha, time / FADE_DURATION);
            controlledCanvasGroup.alpha = alpha;
            yield return null;
        }
        controlledCanvasGroup.alpha = endAlpha;
    }

    /// <summary>
    /// Корутина для плавного появления и включения интерактивности.
    /// </summary>
    private IEnumerator FadeInAndEnableInteractions()
    {
        // 1. Ждем завершения плавного появления
        yield return StartCoroutine(FadeCanvasGroup(TARGET_ALPHA_VISIBLE));

        // 2. Включаем интерактивность и рэйкасты
        controlledCanvasGroup.blocksRaycasts = true;
        controlledCanvasGroup.interactable = true;
    }
}