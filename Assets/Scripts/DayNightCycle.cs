using UnityEngine;
using UnityEngine.Rendering.Universal;
using TMPro;

public class DayNightSystem : MonoBehaviour
{
    public static DayNightSystem Instance;

    [Header("Настройки света")]
    public Light2D globalLight;
    public Color[] hourlyColors = new Color[24]; // Цвет для каждого часа (0-23)

    [Header("Настройки времени")]
    public float timeSpeed = 100f; // Скорость времени
    public int startHour = 8;     // Начальный час
    public bool is24HourFormat = false; // false = 12-часовой (без минут), true = 24-часовой (с минутами)

    [Header("UI Элементы")]
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI dateText;
    public TextMeshProUGUI periodText;

    private float _totalSeconds;
    private int _daysPassed = 1;

    // Свойства для доступа из внешних скриптов
    public int Hours { get; private set; }
    public int Minutes { get; private set; }
    public int DaysCount => _daysPassed;
    public string CurrentPeriodName { get; private set; }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        _totalSeconds = startHour * 3600;
    }

    private void Update()
    {
        _totalSeconds += Time.deltaTime * timeSpeed;

        UpdateCalculations();
        UpdateVisuals();
        UpdateUI();
    }

    public void AddSeconds(float seconds)
    {
        _totalSeconds += seconds;
        UpdateCalculations();
        UpdateVisuals();
        UpdateUI();
    }

    // --- МЕТОДЫ ДЛЯ КНОПОК UI ---

    // Вызов 1-й кнопкой
    public void Set12HourFormat()
    {
        is24HourFormat = false;
        UpdateUI();
    }

    // Вызов 2-й кнопкой
    public void Set24HourFormat()
    {
        is24HourFormat = true;
        UpdateUI();
    }

    // Переключатель для одной кнопки
    public void ToggleTimeFormat()
    {
        is24HourFormat = !is24HourFormat;
        UpdateUI();
    }

    public void UpdateCalculations()
    {
        int totalIntSeconds = Mathf.FloorToInt(_totalSeconds);

        Minutes = (totalIntSeconds / 60) % 60;
        Hours = (totalIntSeconds / 3600) % 24;
        _daysPassed = (totalIntSeconds / 86400) + 1;

        CurrentPeriodName = GetPeriodOfDay(Hours);
    }

    private string GetPeriodOfDay(int hour)
    {
        if (hour >= 4 && hour < 6) return "Рассвет";
        if (hour >= 6 && hour < 12) return "Утро";
        if (hour >= 12 && hour < 17) return "День";
        if (hour >= 17 && hour < 20) return "Вечер";
        if (hour >= 20 && hour < 22) return "Закат";
        return "Ночь";
    }

    public void UpdateVisuals()
    {
        if (globalLight == null || hourlyColors.Length < 24) return;

        int currentHourIndex = Hours;
        int nextHourIndex = (Hours + 1) % 24;

        float t = Minutes / 60f;
        globalLight.color = Color.Lerp(hourlyColors[currentHourIndex], hourlyColors[nextHourIndex], t);
    }

    public void UpdateUI()
    {
        if (timeText != null)
        {
            if (is24HourFormat)
            {
                // Формат 24H с минутами: 14:05
                timeText.text = string.Format("{0:00}:{1:00}", Hours, Minutes);
            }
            else
            {
                // Формат 12H без минут: 02 PM
                string amPm = Hours >= 12 ? "PM" : "AM";
                int displayHour = Hours % 12;
                if (displayHour == 0) displayHour = 12;

                timeText.text = string.Format("{0:00} {1}", displayHour, amPm);
            }
        }

        if (dateText != null)
            dateText.text = "День: " + _daysPassed;

        if (periodText != null)
            periodText.text = CurrentPeriodName;
    }
}