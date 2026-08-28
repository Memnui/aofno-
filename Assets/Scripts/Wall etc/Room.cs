using UnityEngine;
using System.Collections;

/// <summary>
/// Вешается на SpriteRenderer тумана каждой комнаты.
/// IndoorDoor вызывает Show()/Hide() при проходе игрока.
/// </summary>
public class RoomFog : MonoBehaviour
{
    [SerializeField] private float fadeDuration = 0.35f;
    [SerializeField] private bool visibleAtStart = false;

    private SpriteRenderer _sr;
    private Coroutine _fadeCoroutine;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        SetAlpha(visibleAtStart ? 0f : 1f);
    }

    /// <summary>Убрать туман (комната открывается).</summary>
    public void Show()
    {
        FadeTo(0f);
    }

    /// <summary>Показать туман (комната скрывается).</summary>
    public void Hide()
    {
        FadeTo(1f);
    }

    private void FadeTo(float target)
    {
        if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
        _fadeCoroutine = StartCoroutine(FadeRoutine(target));
    }

    private IEnumerator FadeRoutine(float to)
    {
        float from = _sr.color.a;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            Color c = _sr.color;
            c.a = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / fadeDuration));
            _sr.color = c;
            yield return null;
        }
        Color final = _sr.color;
        final.a = to;
        _sr.color = final;
    }

    public void SetAlpha(float a)
    {
        if (_sr == null) return;
        Color c = _sr.color;
        c.a = a;
        _sr.color = c;
    }
}