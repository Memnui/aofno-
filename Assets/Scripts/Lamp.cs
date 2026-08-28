using UnityEngine;
using UnityEngine.Rendering.Universal; // Обязательно для работы с Light 2D

public class StreetLamp : MonoBehaviour
{
    [Header("Ссылки")]
    public Light2D lampLight;           // Сама лампочка (Point Light 2D)
    public SpriteRenderer lampSprite;    // Спрайт фонаря (чтобы менять его на "светящийся")

    [Header("Настройки спрайтов")]
    public Sprite offSprite;            // Обычный спрайт столба
    public Sprite onSprite;             // Спрайт столба с включенным плафоном

    [Header("Расписание")]
    public int turnOnHour = 18;         // Час включения (18:00)
    public int turnOffHour = 2;         // Час выключения (2:00)

    private bool _isOn = false;

    private void Start()
    {
        // Если забыли назначить в инспекторе, пытаемся найти сами
        if (lampLight == null) lampLight = GetComponentInChildren<Light2D>();
        if (lampSprite == null) lampSprite = GetComponent<SpriteRenderer>();

        // Начальная проверка
        UpdateLampState(true);
    }

    private void Update()
    {
        if (DayNightSystem.Instance == null) return;

        UpdateLampState(false);
    }

    private void UpdateLampState(bool forceUpdate)
    {
        int currentHour = DayNightSystem.Instance.Hours;
        bool shouldBeOn = false;

        // Логика проверки времени (учитываем переход через полночь)
        if (turnOnHour > turnOffHour)
        {
            // Пример: с 18 до 2 (через 0:00)
            shouldBeOn = (currentHour >= turnOnHour || currentHour < turnOffHour);
        }
        else
        {
            // Пример: с 6 до 10 (внутри одного дня)
            shouldBeOn = (currentHour >= turnOnHour && currentHour < turnOffHour);
        }

        // Чтобы не дергать компоненты каждый кадр, меняем только если состояние изменилось
        if (shouldBeOn != _isOn || forceUpdate)
        {
            _isOn = shouldBeOn;

            if (lampLight != null)
                lampLight.enabled = _isOn;

            if (lampSprite != null)
                lampSprite.sprite = _isOn ? onSprite : offSprite;

            Debug.Log($"[Lamp] Фонарь {(_isOn ? "включен" : "выключен")}");
        }
    }
}