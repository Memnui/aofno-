using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Вешается на предмет, который можно осмотреть.
/// При нажатии E рядом — выкатывается панель с текстом.
/// </summary>
public class ItemInspect : MonoBehaviour
{
    [Header("Текст осмотра")]
    [Tooltip("Одна или несколько плашек текста (как диалог)")]
    [TextArea(2, 5)]
    public string[] pages;

    [Header("Заголовок (необязательно)")]
    public string itemTitle = "";

    [Header("Спрайт предмета на панели (необязательно)")]
    public Sprite itemSprite;

    private bool playerNearby;
    private bool isInspecting;
    private float cooldown;

    private void Update()
    {
        if (!playerNearby) return;
        if (cooldown > 0) { cooldown -= Time.deltaTime; return; }

        if (Keyboard.current != null && Keyboard.current[Key.E].wasPressedThisFrame)
        {
            if (!isInspecting)
            {
                isInspecting = true;
                ItemInspectUI.Instance?.Show(this, () => {
                    isInspecting = false;
                });
            }
            cooldown = 0.3f;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player")) playerNearby = true;
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;
        playerNearby = false;
        if (isInspecting)
        {
            isInspecting = false;
            ItemInspectUI.Instance?.Hide();
        }
    }
}