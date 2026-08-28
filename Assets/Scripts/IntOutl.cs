using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class ItemInteraction : MonoBehaviour
{
    [Header("Обнаружение игрока")]
    public float detectionRadius = 2f;

    [Header("Обводка")]
    public Color outlineColor = Color.yellow;
    public float outlineWidth = 0.15f;

    [Header("Анимация обводки")]
    public float fadeSpeed = 8f;
    public float pulseSpeed = 3f;
    public float pulseAmount = 0.08f;

    [Header("Звуки")]
    public AudioClip pickupSound;
    public AudioClip dropSound;
    [Range(0f, 1f)]
    public float soundVolume = 0.7f;

    // Приватные переменные
    private Transform _player;
    private GameObject _outlineObject;
    private SpriteRenderer _outlineRenderer;
    private SpriteRenderer _mainRenderer;
    private AudioSource _audioSource;

    private float _currentAlpha = 0f;
    private float _pulseTimer = 0f;
    private bool _isPlayerNear = false;

    private void Awake()
    {
        _mainRenderer = GetComponent<SpriteRenderer>();

        // Создаем AudioSource для звуков
        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.spatialBlend = 1f; // 3D звук
        _audioSource.minDistance = 1f;
        _audioSource.maxDistance = 10f;

        CreateOutline();
    }

    private void Start()
    {
        _player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (_player == null)
        {
            Debug.LogWarning("[ItemInteraction] Игрок с тегом 'Player' не найден!");
        }
    }

    private void CreateOutline()
    {
        if (_mainRenderer == null) return;

        _outlineObject = new GameObject("Outline");
        _outlineObject.transform.SetParent(transform);
        _outlineObject.transform.localPosition = Vector3.zero;
        _outlineObject.transform.localRotation = Quaternion.identity;
        _outlineObject.transform.localScale = Vector3.one * (1f + outlineWidth);

        _outlineRenderer = _outlineObject.AddComponent<SpriteRenderer>();
        _outlineRenderer.sprite = _mainRenderer.sprite;
        _outlineRenderer.sortingLayerName = _mainRenderer.sortingLayerName;
        _outlineRenderer.sortingOrder = _mainRenderer.sortingOrder - 1;

        // Начинаем с прозрачной обводки
        Color c = outlineColor;
        c.a = 0f;
        _outlineRenderer.color = c;
    }

    private void Update()
    {
        if (_player == null || _outlineObject == null) return;

        // Проверяем расстояние до игрока
        float distance = Vector3.Distance(transform.position, _player.position);
        _isPlayerNear = distance <= detectionRadius;

        // Плавное изменение прозрачности
        float targetAlpha = _isPlayerNear ? 1f : 0f;
        _currentAlpha = Mathf.MoveTowards(_currentAlpha, targetAlpha, Time.deltaTime * fadeSpeed);

        // Пульсация размера
        if (_isPlayerNear)
        {
            _pulseTimer += Time.deltaTime * pulseSpeed;
            float pulse = 1f + Mathf.Sin(_pulseTimer) * pulseAmount;
            _outlineObject.transform.localScale = Vector3.one * (1f + outlineWidth) * pulse;
        }
        else
        {
            _outlineObject.transform.localScale = Vector3.one * (1f + outlineWidth);
            _pulseTimer = 0f;
        }

        // Применяем цвет с прозрачностью
        Color c = outlineColor;
        c.a = _currentAlpha;
        _outlineRenderer.color = c;
    }

    // ПУБЛИЧНЫЕ МЕТОДЫ ДЛЯ ВЫЗОВА ИЗ PLAYER.CS

    /// <summary>
    /// Проигрывает звук подбора предмета
    /// </summary>
    public void PlayPickupSound()
    {
        if (pickupSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(pickupSound, soundVolume);
        }
    }

    /// <summary>
    /// Проигрывает звук выброса предмета
    /// </summary>
    public void PlayDropSound()
    {
        if (dropSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(dropSound, soundVolume);
        }
    }

    /// <summary>
    /// Показать обводку принудительно
    /// </summary>
    public void ShowOutline()
    {
        _isPlayerNear = true;
    }

    /// <summary>
    /// Скрыть обводку принудительно
    /// </summary>
    public void HideOutline()
    {
        _isPlayerNear = false;
    }

    private void OnDestroy()
    {
        if (_outlineObject != null)
            Destroy(_outlineObject);
    }

    // Визуализация радиуса обнаружения в редакторе
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}