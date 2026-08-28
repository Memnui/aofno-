using UnityEngine;
using System.Collections;

[RequireComponent(typeof(SpriteRenderer))]
public class ManualSpriteAnimator : MonoBehaviour
{
    [Header("Настройки Анимации")]
    public Sprite[] sprites;
    public float delayPerFrame = 0.1f;

    [Tooltip("Стартовый спрайт, который будет показан после остановки анимации.")]
    public Sprite defaultSprite; // Новый спрайт для состояния покоя

    // Убрали 'loop' и 'playOnStart', т.к. управление теперь внешнее

    private SpriteRenderer _spriteRenderer;
    private int _currentFrameIndex = 0;
    private Coroutine _animationCoroutine;

    void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        // Если спрайта покоя нет, используем первый спрайт из массива
        if (defaultSprite == null && sprites.Length > 0)
        {
            defaultSprite = sprites[0];
        }
        _spriteRenderer.sprite = defaultSprite;
    }

    /// <summary>
    /// Запускает зацикленное воспроизведение анимации (используется NonCollectibleInteractive).
    /// </summary>
    public void PlayAnimationContinuous()
    {
        // Если анимация уже запущена, игнорируем или перезапускаем
        if (_animationCoroutine != null)
        {
            StopCoroutine(_animationCoroutine);
        }

        _currentFrameIndex = 0;
        _animationCoroutine = StartCoroutine(AnimateFramesLoop());
    }

    /// <summary>
    /// Останавливает анимацию и возвращает спрайт по умолчанию.
    /// </summary>
    public void StopAnimationAndReset()
    {
        if (_animationCoroutine != null)
        {
            StopCoroutine(_animationCoroutine);
            _animationCoroutine = null;
        }
        // Возвращаем спрайт к исходному состоянию
        if (_spriteRenderer != null && defaultSprite != null)
        {
            _spriteRenderer.sprite = defaultSprite;
        }
    }

    /// <summary>
    /// Корутина для непрерывной, зацикленной анимации.
    /// </summary>
    private IEnumerator AnimateFramesLoop()
    {
        if (sprites == null || sprites.Length == 0)
        {
            Debug.LogError("Массив спрайтов пуст! Невозможно запустить анимацию.");
            yield break;
        }

        while (true)
        {
            // Показываем текущий спрайт
            _spriteRenderer.sprite = sprites[_currentFrameIndex];

            // Ждем задержку
            yield return new WaitForSeconds(delayPerFrame);

            // Переходим к следующему кадру (циклично)
            _currentFrameIndex++;
            if (_currentFrameIndex >= sprites.Length)
            {
                _currentFrameIndex = 0; // Начинаем сначала
            }
        }
    }
}