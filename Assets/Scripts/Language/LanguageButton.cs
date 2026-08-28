using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class LanguageButton : MonoBehaviour
{
    [Tooltip("Язык, который будет установлен при нажатии на эту кнопку.")]
    public Language targetLanguage;

    private Button _button;

    void Awake()
    {
        _button = GetComponent<Button>();
        if (_button != null)
        {
            // Назначаем метод SetLanguage на событие нажатия кнопки
            _button.onClick.AddListener(OnLanguageButtonClicked);
        }
        else
        {
            Debug.LogError("На объекте нет компонента Button.");
        }
    }

    private void OnLanguageButtonClicked()
    {
        if (LanguageManager.Instance != null)
        {
            // Вызываем метод смены языка в менеджере
            LanguageManager.Instance.SetLanguage(targetLanguage);
        }
        else
        {
            Debug.LogError("LanguageManager не найден!");
        }
    }
}