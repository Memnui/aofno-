using UnityEngine;
using UnityEngine.Rendering.Universal;
using TMPro;

public class DayNightSystem : MonoBehaviour
{
    public static DayNightSystem Instance;

    [Header("Настройки света")]
    public Light2D globalLight;
    public Color[] hourlyColors = new Color[24]; // Цвет для каждого часа (0-23)

    [Header("Параметры времени")]
    public float timeSpeed = 100f; // Скорость времени
    public int startHour = 8;     // Час начала игры

    [Header("UI элементы")]
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI dateText;

    private float _totalSeconds;
    private int _daysPassed = 1;

    // Свойства для доступа из других скриптов
    public int Hours { get; private set; }
    public int Minutes { get; private set; }
    public int DaysCount => _daysPassed; // Публичный доступ к номеру дня

    private void Awake()
    {
        if (Instance == null) Instance = this;
        // Устанавливаем начальное время
        _totalSeconds = startHour * 3600;
    }

    private void Update()
    {
        // Обычное течение времени
        _totalSeconds += Time.deltaTime * timeSpeed;

        UpdateCalculations();
        UpdateVisuals();
        UpdateUI();
    }

    // Метод для плавного прибавления времени (вызывается из Bed.cs во время сна)
    public void AddSeconds(float seconds)
    {
        _totalSeconds += seconds;
        UpdateCalculations();
        UpdateVisuals();
        UpdateUI();
    }

    public void UpdateCalculations()
    {
        int totalIntSeconds = Mathf.FloorToInt(_totalSeconds);

        // Расчет минут (0-59)
        Minutes = (totalIntSeconds / 60) % 60;

        // Расчет часов (0-23)
        Hours = (totalIntSeconds / 3600) % 24;

        // Расчет прошедших дней (делим общее время на количество секунд в сутках)
        // 86400 секунд = 24 часа * 60 минут * 60 секунд
        _daysPassed = (totalIntSeconds / 86400) + 1;
    }

    public void UpdateVisuals()
    {
        if (globalLight == null || hourlyColors.Length < 24) return;

        int currentHourIndex = Hours;
        int nextHourIndex = (Hours + 1) % 24;

        // Плавный переход цвета между текущим и следующим часом
        float t = Minutes / 60f;
        globalLight.color = Color.Lerp(hourlyColors[currentHourIndex], hourlyColors[nextHourIndex], t);
    }

    public void UpdateUI()
    {
        // Обновление часов 00:00
        if (timeText != null)
            timeText.text = string.Format("{0:00}:{1:00}", Hours, Minutes);

        // Обновление номера дня
        if (dateText != null)
            dateText.text = "День: " + _daysPassed;
    }
}