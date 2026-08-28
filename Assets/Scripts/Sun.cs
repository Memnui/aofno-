using UnityEngine;
using UnityEngine.Rendering.Universal;

public class SunShadowController : MonoBehaviour
{
    [Header("Ссылки")]
    public Light2D sunLight;          // Твой источник света (Point Light 2D)
    public Transform playerTransform; // Для того чтобы солнце следовало за игроком

    [Header("Настройки орбиты")]
    public float arcRadius = 15f;     // Радиус дуги солнца
    public float heightOffset = 2f;   // Насколько высоко солнце над игроком

    [Header("Интенсивность")]
    public float maxIntensity = 1.2f; // Яркость днем
    public AnimationCurve intensityCurve; // Кривая яркости (0 ночью, 1 днем)

    private void Start()
    {
        if (sunLight == null) sunLight = GetComponent<Light2D>();
        if (playerTransform == null) playerTransform = GameObject.FindGameObjectWithTag("Player").transform;
    }

    private void LateUpdate()
    {
        if (DayNightSystem.Instance == null || playerTransform == null) return;

        UpdateSunPosition();
    }

    private void UpdateSunPosition()
    {
        // Получаем время в формате от 0 до 1 (0:00 = 0, 12:00 = 0.5, 24:00 = 1.0)
        // Рассчитываем исходя из текущих часов и минут
        float currentTime01 = (DayNightSystem.Instance.Hours * 3600f + DayNightSystem.Instance.Minutes * 60f) / 86400f;

        // 1. РАССЧИТЫВАЕМ ПОЗИЦИЮ (Солнце идет с востока на запад)
        // Мы используем угол от 180 до 0 градусов для светового дня
        float angle = Mathf.Lerp(200f, -20f, currentTime01);
        float radian = angle * Mathf.Deg2Rad;

        float x = Mathf.Cos(radian) * arcRadius;
        float y = Mathf.Sin(radian) * arcRadius;

        // Солнце должно двигаться вместе с камерой/игроком, чтобы тени были везде одинаковыми
        transform.position = playerTransform.position + new Vector3(x, y + heightOffset, 0);

        // 2. РАССЧИТЫВАЕМ ИНТЕНСИВНОСТЬ
        // Солнце светит только с 6:00 до 18:00 (примерно)
        float currentIntensity = intensityCurve.Evaluate(currentTime01);
        sunLight.intensity = currentIntensity * maxIntensity;

        // 3. ЦВЕТ (Опционально)
        // Можно добавить градиент для рассвета/заката
    }
}