using UnityEngine;

// Теперь требуем SpriteRenderer, Collider2D, AudioSource и ManualSpriteAnimator
[RequireComponent(typeof(Collider2D), typeof(AudioSource), typeof(ManualSpriteAnimator))]
public class NonCollectibleInteractive : MonoBehaviour
{
    [Header("Настройки Рандомного Звука")]
    [Tooltip("Массив аудиоклипов. Один из них будет выбран и проигран при каждом входе.")]
    public AudioClip[] interactionSounds;

    // Компоненты получаем в Awake
    private AudioSource _audioSource;
    private ManualSpriteAnimator _spriteAnimator;

    void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _spriteAnimator = GetComponent<ManualSpriteAnimator>();

        // Проверка: должен быть триггером
        Collider2D col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger)
        {
            Debug.LogError("Collider на " + gameObject.name + " должен быть установлен как Is Trigger!");
        }
        if (_spriteAnimator == null)
        {
            Debug.LogError("Ошибка: Не найден компонент ManualSpriteAnimator.");
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Срабатывает при каждом входе игрока
        if (other.CompareTag("Player"))
        {
            // 1. Запуск Непрерывной Анимации
            if (_spriteAnimator != null)
            {
                // Запускаем анимацию, которая теперь будет зациклена
                _spriteAnimator.PlayAnimationContinuous();
            }

            // 2. Рандомный Звук
            if (_audioSource != null && interactionSounds.Length > 0)
            {
                // Выбираем случайный индекс из массива
                int randomIndex = Random.Range(0, interactionSounds.Length);

                // Проигрываем выбранный клип
                _audioSource.PlayOneShot(interactionSounds[randomIndex]);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        // Останавливает анимацию при выходе игрока
        if (other.CompareTag("Player"))
        {
            if (_spriteAnimator != null)
            {
                _spriteAnimator.StopAnimationAndReset();
            }
        }
    }
}