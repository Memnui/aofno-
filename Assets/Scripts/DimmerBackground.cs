using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class BackgroundDimmer : MonoBehaviour
{
    [Header("За чем следить?")]
    [Tooltip("Перетащи сюда объект твоего Меню (панель с кнопками)")]
    public GameObject targetMenu;

    [Header("Настройки")]
    [Range(0f, 1f)]
    public float maxAlpha = 0.7f; // Насколько темно (0 - прозрачно, 1 - чернота)
    public float smoothSpeed = 10f; // Скорость затемнения

    private Image _dimImage;

    void Awake()
    {
        _dimImage = GetComponent<Image>();
        _dimImage.color = Color.black; // Гарантируем черный цвет

        // Сразу делаем прозрачным при старте
        SetAlpha(0f);
    }

    void Update()
    {
        if (targetMenu == null) return;

        // Определяем цель: если меню активно - темним, если нет - прозрачно
        float targetAlpha = targetMenu.activeInHierarchy ? maxAlpha : 0f;

        // Плавное изменение прозрачности
        float currentAlpha = _dimImage.color.a;
        float newAlpha = Mathf.Lerp(currentAlpha, targetAlpha, Time.unscaledDeltaTime * smoothSpeed);

        SetAlpha(newAlpha);
    }

    void SetAlpha(float alpha)
    {
        Color c = _dimImage.color;
        c.a = alpha;
        _dimImage.color = c;

        // Если почти прозрачный - выключаем перехват кликов, чтобы не мешал
        _dimImage.raycastTarget = alpha > 0.1f;
    }
}