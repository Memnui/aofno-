using UnityEngine;

public class TVInteractable : MonoBehaviour
{
    public ItemData tvData;
    private bool _canInteract = false;

    void Update()
    {
        if (_canInteract && Input.GetKeyDown(KeyCode.F))
        {
            Debug.Log("[TV] Нажата клавиша F"); // ПРОВЕРКА 1

            if (tvData == null)
            {
                Debug.LogError("[TV] Ошибка: В скрипт TVInteractable не вставлен ItemData!");
                return;
            }

            if (!tvData.isTV)
            {
                Debug.LogError("[TV] Ошибка: В ItemData не стоит галочка isTV!");
                return;
            }

            Player p = Object.FindFirstObjectByType<Player>();
            if (p != null)
            {
                Debug.Log("[TV] Игрок найден, запускаем StartDialogueState");
                p.StartDialogueState();
                TVManager.Instance.StartTV(tvData.broadcasts);
            }
            else
            {
                Debug.LogError("[TV] Ошибка: Игрок на сцене не найден!");
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("[TV] Игрок подошел к телевизору");
            _canInteract = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("[TV] Игрок отошел от телевизора");
            _canInteract = false;
        }
    }
}