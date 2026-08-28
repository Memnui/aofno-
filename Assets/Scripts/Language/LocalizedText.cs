using UnityEngine;
using TMPro; // Используем TextMeshPro
using System;

// Гарантируем, что компонент TextMeshProUGUI существует
[RequireComponent(typeof(TextMeshProUGUI))]
public class LocalizedText : MonoBehaviour
{
    [Tooltip("Уникальный ID, используемый в LanguageManager.")]
    public string keyID;

    private TextMeshProUGUI _textComponent;

    void Awake()
    {
        // 1. Получаем компонент TMP сразу в Awake
        _textComponent = GetComponent<TextMeshProUGUI>();
    }

    void Start()
    {
        // 2. ✅ Подписываемся на событие в Start()
        // Это гарантирует, что LanguageManager.Awake() (Singleton) уже выполнился.
        if (LanguageManager.Instance != null)
        {
            LanguageManager.Instance.OnLanguageChanged += UpdateText;
        }
        else
        {
            // Эта ошибка теперь указывает на то, что LanguageManager отсутствует в сцене
            Debug.LogError("LanguageManager не найден! Убедитесь, что он прикреплен к объекту в первой сцене.");
        }

        // 3. Обновляем текст при первом запуске
        UpdateText();
    }

    void OnDestroy()
    {
        // 4. Отписываемся от события при уничтожении объекта
        if (LanguageManager.Instance != null)
        {
            LanguageManager.Instance.OnLanguageChanged -= UpdateText;
        }
    }

    /// <summary>
    /// Обновляет текстовое поле, запрашивая перевод у Менеджера.
    /// </summary>
    public void UpdateText()
    {
        if (_textComponent == null || string.IsNullOrEmpty(keyID)) return;

        if (LanguageManager.Instance != null)
        {
            _textComponent.text = LanguageManager.Instance.GetTranslation(keyID);
        }
    }
}