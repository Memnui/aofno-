using UnityEngine;

public class ThoughtTrigger : MonoBehaviour
{
    [Header("Настройки мысли")]
    public DialogueChain thoughtChain; // Ассет диалога (монолога)
    public bool triggerOnce = true;    // Сработать только один раз?

    private bool _hasTriggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (triggerOnce && _hasTriggered) return;

            if (DialogueManager.Instance != null && thoughtChain != null)
            {
                _hasTriggered = true;
                // Используем созданный ранее метод для мыслей игрока
                DialogueManager.Instance.StartPlayerThought(thoughtChain);
            }
        }
    }
}