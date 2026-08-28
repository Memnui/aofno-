using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems; // Обязательно для обработки событий UI

// Скрипт должен быть прикреплен к объекту кнопки (Image)
public class ButtonHoverSpriteSwap : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Настройки Спрайтов")]
    [Tooltip("Изображение кнопки (компонент Image).")]
    public Image buttonImage;

    [Tooltip("Спрайт по умолчанию (когда курсор отведен).")]
    public Sprite defaultSprite;

    [Tooltip("Спрайт, который будет показан при наведении курсора.")]
    public Sprite hoverSprite;

    void Start()
    {
        if (buttonImage == null)
        {
            buttonImage = GetComponent<Image>();
        }

        // Устанавливаем спрайт по умолчанию, если он не установлен
        if (defaultSprite == null && buttonImage != null)
        {
            defaultSprite = buttonImage.sprite;
        }

        if (buttonImage == null || hoverSprite == null)
        {
            Debug.LogError("ButtonImage или HoverSprite не установлены на объекте " + gameObject.name);
        }
    }

    // Вызывается, когда курсор входит в область кнопки
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (buttonImage != null && hoverSprite != null)
        {
            buttonImage.sprite = hoverSprite;
        }
    }

    // Вызывается, когда курсор покидает область кнопки
    public void OnPointerExit(PointerEventData eventData)
    {
        if (buttonImage != null && defaultSprite != null)
        {
            buttonImage.sprite = defaultSprite;
        }
    }
}