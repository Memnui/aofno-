using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// »нтерактивна€ телефонна€ будка.
/// F р€дом с будкой Ч вз€ть трубку (провод подключаетс€, у головы игрока
/// по€вл€етс€ спрайт трубки).
/// F р€дом с будкой повторно Ч положить трубку (ограничение снимаетс€).
/// </summary>
public class PhoneBoot : MonoBehaviour
{
    [SerializeField] private PhoneCord phoneCord;
    [SerializeField] private Transform phoneHoldPoint; // дочерний объект игрока со спрайтом трубки у головы

    private Transform player;
    private bool playerInRange;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        player = other.transform;
        playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;
    }

    private void Update()
    {
        if (!playerInRange || Keyboard.current == null) return;
        if (!Keyboard.current.fKey.wasPressedThisFrame) return;

        if (!phoneCord.IsActive)
        {
            phoneHoldPoint.gameObject.SetActive(true);
            phoneCord.PickUp(player, phoneHoldPoint);
        }
        else
        {
            phoneHoldPoint.gameObject.SetActive(false);
            phoneCord.HangUp();
        }
    }

    // защита от самопроизвольного отключени€ скрипта в Play Mode
    private void OnDisable()
    {
        if (Application.isPlaying && gameObject.activeInHierarchy)
            enabled = true;
    }
}