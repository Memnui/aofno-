using UnityEngine;

/// <summary>
/// Глобальный менеджер теней по времени суток.
/// Вычисляет параметры тени и раздаёт их всем FakeShadow в сцене.
/// Вешается на любой постоянный GameObject (GameManager и т.п.).
/// </summary>
public class DayNightShadowController : MonoBehaviour
{
    public static DayNightShadowController Instance { get; private set; }

    [Header("Ссылка на систему времени")]
    [SerializeField] private DayNightSystem dayNightSystem;

    [Header("Направление тени (смещение по X)")]
    [Tooltip("Смещение тени в 6:00 (восход, длинная вправо)")]
    [SerializeField] private float offsetXSunrise = 0.5f;
    [Tooltip("Смещение тени в 12:00 (полдень, почти нет)")]
    [SerializeField] private float offsetXNoon = 0.05f;
    [Tooltip("Смещение тени в 20:00 (закат, длинная влево)")]
    [SerializeField] private float offsetXSunset = -0.5f;

    [Header("Длина тени (масштаб по Y)")]
    [Tooltip("Масштаб тени в восход/закат (длинная)")]
    [SerializeField] private float scaleYSunrise = 1.8f;
    [Tooltip("Масштаб тени в полдень (короткая)")]
    [SerializeField] private float scaleYNoon = 0.5f;

    [Header("Прозрачность тени")]
    [SerializeField] private float alphaDaytime = 0.45f;
    [SerializeField] private float alphaGolden = 0.35f;
    [SerializeField] private float alphaNight = 0f;

    // Публичные — FakeShadow читает каждый кадр
    public float ShadowOffsetX { get; private set; }
    public float ShadowOffsetY { get; private set; } = -0.1f;
    public float ShadowScaleY { get; private set; }
    public float ShadowAlpha { get; private set; }

    private void Awake()
    {
        Instance = this;
        if (dayNightSystem == null)
            dayNightSystem = FindAnyObjectByType<DayNightSystem>();
    }

    private void Update()
    {
        if (dayNightSystem == null) return;

        float h = dayNightSystem.Hours + dayNightSystem.Minutes / 60f;

        ShadowOffsetX = CalcOffsetX(h);
        ShadowScaleY = CalcScaleY(h);
        ShadowAlpha = CalcAlpha(h);
    }

    private float CalcOffsetX(float h)
    {
        if (h >= 6f && h <= 12f)
            return Mathf.Lerp(offsetXSunrise, offsetXNoon, Mathf.InverseLerp(6f, 12f, h));
        if (h > 12f && h <= 20f)
            return Mathf.Lerp(offsetXNoon, offsetXSunset, Mathf.InverseLerp(12f, 20f, h));
        return offsetXNoon;
    }

    private float CalcScaleY(float h)
    {
        if (h >= 6f && h <= 12f)
            return Mathf.Lerp(scaleYSunrise, scaleYNoon, Mathf.InverseLerp(6f, 12f, h));
        if (h > 12f && h <= 20f)
            return Mathf.Lerp(scaleYNoon, scaleYSunrise, Mathf.InverseLerp(12f, 20f, h));
        return 0f;
    }

    private float CalcAlpha(float h)
    {
        if (h >= 9f && h <= 16f) return alphaDaytime;
        if ((h >= 6f && h < 9f) || (h > 16f && h <= 20f)) return alphaGolden;
        return alphaNight;
    }
}