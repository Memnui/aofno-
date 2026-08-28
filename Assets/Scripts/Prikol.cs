using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class ProgressIndicator : MonoBehaviour
{
    public static ProgressIndicator Instance;

    [Header("Ссылки на UI")]
    public CanvasGroup canvasGroup;
    public Image fillImage; // Сама полоска (Image Type должен быть Filled)

    [Header("Настройки")]
    public float fadeSpeed = 8f;
    public float smoothSpeed = 10f; // Скорость сглаживания самой полоски

    private float _targetProgress = 0f;
    private Coroutine _fadeCoroutine;

    private void Awake()
    {
        Instance = this;
        if (canvasGroup != null) canvasGroup.alpha = 0;
        if (fillImage != null) fillImage.fillAmount = 0;
    }

    private void Update()
    {
        if (fillImage == null) return;

        // Плавное заполнение "как в стамине"
        fillImage.fillAmount = Mathf.Lerp(fillImage.fillAmount, _targetProgress, Time.deltaTime * smoothSpeed);
    }

    public void Show()
    {
        _targetProgress = 0;
        if (fillImage != null) fillImage.fillAmount = 0;
        StartFade(1f);
    }

    public void Hide()
    {
        StartFade(0f);
    }

    public void UpdateProgress(float value)
    {
        _targetProgress = Mathf.Clamp01(value);
    }

    private void StartFade(float target)
    {
        if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
        _fadeCoroutine = StartCoroutine(FadeRoutine(target));
    }

    private IEnumerator FadeRoutine(float target)
    {
        while (!Mathf.Approximately(canvasGroup.alpha, target))
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, target, Time.unscaledDeltaTime * fadeSpeed);
            yield return null;
        }
    }
}