using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(AudioSource))]
public class ImpactObject : MonoBehaviour
{
    [Header("Визуал")]
    [SerializeField] private Sprite brokenSprite;
    private Sprite _originalSprite;

    [Header("Настройки физики")]
    [SerializeField] private float impactForceThreshold = 4.5f;

    [Header("Звук")]
    [SerializeField] private AudioClip impactSound; // Звук при столкновении

    private Rigidbody2D _rb;
    private SpriteRenderer _sr;
    private AudioSource _audioSource;
    private bool _isBroken = false;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _sr = GetComponent<SpriteRenderer>();
        _audioSource = GetComponent<AudioSource>();

        // Запоминаем изначальный (целый) спрайт при старте игры
        _originalSprite = _sr.sprite;

        // Делаем объект полностью неподвижным (игрок будет упираться в него как в стену)
        _rb.freezeRotation = true;
        _rb.bodyType = RigidbodyType2D.Kinematic;
    }

    private void OnEnable()
    {
        // Этот метод срабатывает каждый раз, когда объект появляется в мире.
        // Когда игрок выбрасывает предмет из инвентаря (SetActive(true)), 
        // предмет снова становится "целым".
        if (_originalSprite != null)
        {
            _sr.sprite = _originalSprite;
        }
        _isBroken = false;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Проверяем, что врезался именно игрок
        if (collision.gameObject.TryGetComponent<Player>(out _))
        {
            // Проигрываем звук при ЛЮБОМ сильном столкновении, 
            // либо можно убрать проверку скорости, чтобы звук был при любом касании
            if (collision.relativeVelocity.magnitude >= impactForceThreshold)
            {
                if (!_isBroken)
                {
                    BreakObject();
                }
                else if (impactSound != null)
                {
                    // Если предмет уже сломан, но мы в него снова влетели — просто играем звук
                    _audioSource.PlayOneShot(impactSound);
                }
            }
        }
    }

    private void BreakObject()
    {
        _isBroken = true;

        // Меняем спрайт
        if (brokenSprite != null)
        {
            _sr.sprite = brokenSprite;
        }

        // Издаем звук
        if (impactSound != null)
        {
            _audioSource.PlayOneShot(impactSound);
        }
    }
}