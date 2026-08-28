using UnityEngine;
using UnityEngine.UI; // Обязательно для работы с компонентом Image

[RequireComponent(typeof(Image))]
public class LocalizedImage : MonoBehaviour
{
    [Tooltip("Уникальный ID, используемый в LanguageManager для спрайтов (например, 'flag_icon').")]
    public string keyID;

    private Image _imageComponent;

    void Awake()
    {
        _imageComponent = GetComponent<Image>();
    }

    void Start()
    {
        // Подписываемся на событие смены языка в Start()
        if (LanguageManager.Instance != null)
        {
            LanguageManager.Instance.OnLanguageChanged += UpdateImage;
        }
        else
        {
            Debug.LogError("LanguageManager не найден! Убедитесь, что он прикреплен к объекту в первой сцене.");
        }

        // Обновляем спрайт при первом запуске
        UpdateImage();
    }

    void OnDestroy()
    {
        // Отписываемся от события
        if (LanguageManager.Instance != null)
        {
            LanguageManager.Instance.OnLanguageChanged -= UpdateImage;
        }
    }

    /// <summary>
    /// Обновляет компонент Image, запрашивая спрайт у Менеджера.
    /// </summary>
    public void UpdateImage()
    {
        if (_imageComponent == null || string.IsNullOrEmpty(keyID)) return;

        if (LanguageManager.Instance != null)
        {
            // Запрашиваем спрайт у LanguageManager по Key ID
            Sprite translatedSprite = LanguageManager.Instance.GetSpriteTranslation(keyID);

            if (translatedSprite != null)
            {
                _imageComponent.sprite = translatedSprite;
            }
        }
    }
}