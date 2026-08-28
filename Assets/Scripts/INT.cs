using UnityEngine;

public class InteractableBase : MonoBehaviour
{
    [Header("Настройки подсказки")]
    public InteractionHint hint;
    public string actionText = "Взаимодействовать [E]";

    [Tooltip("Смещение подсказки относительно центра объекта")]
    public Vector2 hintOffset = new Vector2(0, 1.2f);

    protected virtual void Start()
    {
        if (hint != null)
        {
            hint.SetText(actionText);
            // Устанавливаем кастомные координаты при старте
            hint.transform.localPosition = new Vector3(hintOffset.x, hintOffset.y, 0);
        }
    }

    // Метод для обновления текста в процессе игры (например, для дверей)
    public void UpdateHint(string newText)
    {
        actionText = newText;
        if (hint != null) hint.SetText(newText);
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) InteractionManager.Instance.RegisterTarget(this);
    }

    protected virtual void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) InteractionManager.Instance.UnregisterTarget(this);
    }

    // Для удобства настройки в редакторе (чтобы видеть изменения сразу)
    protected virtual void OnValidate()
    {
        if (hint != null)
        {
            hint.transform.localPosition = new Vector3(hintOffset.x, hintOffset.y, 0);
        }
    }
}