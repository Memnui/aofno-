using UnityEngine;

public class AlarmClock : MonoBehaviour
{
    public static AlarmClock Instance;

    [Header("Звук")]
    public AudioSource audioSource;
    public AudioClip alarmSound;

    [Header("Управление")]
    public float interactionRange = 2f;
    public KeyCode stopKey = KeyCode.E;

    private bool _isRinging = false;
    private bool _playerInRange = false;

    private void Awake() => Instance = this;

    private void Update()
    {
        // Выключаем будильник, если он звенит и мы рядом
        if (_isRinging && _playerInRange && Input.GetKeyDown(stopKey))
        {
            StopAlarm();
        }
    }

    public void StartAlarm()
    {
        _isRinging = true;
        if (audioSource != null && alarmSound != null)
        {
            audioSource.clip = alarmSound;
            audioSource.loop = true;
            audioSource.Play();
        }
    }

    public void StopAlarm()
    {
        _isRinging = false;
        if (audioSource != null) audioSource.Stop();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) _playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) _playerInRange = false;
    }
}