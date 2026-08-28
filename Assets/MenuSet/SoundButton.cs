using UnityEngine;
using UnityEngine.EventSystems;

// Этот атрибут автоматически добавит компонент AudioSource на объект
[RequireComponent(typeof(AudioSource))]
public class ButtonSound : MonoBehaviour, IPointerClickHandler
{
    [Header("Настройки звука")]
    [Tooltip("Звук, который будет играть при нажатии")]
    public AudioClip clickSound;

    private AudioSource audioSource;

    void Start()
    {
        // Получаем компонент AudioSource и настраиваем его
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false; // Чтобы звук не играл сам по себе при старте
    }

    // Срабатывает при КЛИКЕ на кнопку
    public void OnPointerClick(PointerEventData eventData)
    {
        if (clickSound != null && audioSource != null)
        {
            // Воспроизводим звук один раз
            audioSource.PlayOneShot(clickSound);
        }
    }
}