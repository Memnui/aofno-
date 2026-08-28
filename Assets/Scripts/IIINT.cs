using UnityEngine;
using TMPro;
using System.Collections;

public class InteractionHint : MonoBehaviour
{
    [Header("Компоненты")]
    public CanvasGroup canvasGroup;
    public TextMeshProUGUI hintTMP;
    public float fadeSpeed = 8f;

    private Coroutine _fadeCoroutine;

    private void Awake()
    {
        if (canvasGroup != null) canvasGroup.alpha = 0;
    }

    public void SetText(string text)
    {
        if (hintTMP != null) hintTMP.text = text;
    }

    public void Show() => StartFade(1f);
    public void Hide() => StartFade(0f);

    private void StartFade(float target)
    {
        if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
        if (gameObject.activeInHierarchy)
            _fadeCoroutine = StartCoroutine(FadeRoutine(target));
    }

    private IEnumerator FadeRoutine(float target)
    {
        while (!Mathf.Approximately(canvasGroup.alpha, target))
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, target, Time.unscaledDeltaTime * fadeSpeed);
            yield return null;
        }
        canvasGroup.alpha = target;
    }
}