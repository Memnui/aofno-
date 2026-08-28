using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

public class MainMenuCamera : MonoBehaviour
{
    [Header("Движение камеры")]
    [Tooltip("Максимальное смещение камеры (не на кнопке)")]
    [SerializeField] private float maxOffsetDefault = 0.2f;
    [Tooltip("Максимальное смещение камеры (на кнопке — чуть больше)")]
    [SerializeField] private float maxOffsetHover = 0.35f;
    [Tooltip("Скорость следования (не на кнопке — медленнее)")]
    [SerializeField] private float followSpeedDefault = 1.5f;
    [Tooltip("Скорость следования (на кнопке — быстрее)")]
    [SerializeField] private float followSpeedHover = 4f;

    [Header("Приближение при наведении")]
    [Tooltip("Размер ортографической камеры по умолчанию")]
    [SerializeField] private float defaultOrthSize = 5f;
    [Tooltip("Размер ортографической камеры при наведении на кнопку (меньше = приближение)")]
    [SerializeField] private float hoverOrthSize = 4.7f;
    [Tooltip("Скорость изменения зума")]
    [SerializeField] private float zoomSpeed = 3f;

    [Header("Затемнение")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 0.6f;

    [Header("Звук кнопки")]
    [SerializeField] private AudioClip buttonClickSound;
    [Range(0f, 1f)][SerializeField] private float clickVolume = 1f;

    [Header("Кнопки меню")]
    [SerializeField] private Button[] menuButtons;

    private Vector3 originPosition;
    private Vector3 targetOffset;
    private bool cursorOnButton;
    private Camera cam;
    private AudioSource audioSource;
    private bool isTransitioning;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        originPosition = transform.position;

        if (cam != null)
            cam.orthographicSize = defaultOrthSize;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        if (fadeImage != null)
        {
            Color c = fadeImage.color;
            c.a = 0f;
            fadeImage.color = c;
            fadeImage.gameObject.SetActive(false);
        }

        BindButtons();
    }

    private void BindButtons()
    {
        foreach (var btn in menuButtons)
        {
            if (btn == null) continue;

            var trigger = btn.gameObject.GetComponent<EventTrigger>();
            if (trigger == null)
                trigger = btn.gameObject.AddComponent<EventTrigger>();

            var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enterEntry.callback.AddListener(_ => cursorOnButton = true);
            trigger.triggers.Add(enterEntry);

            var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exitEntry.callback.AddListener(_ => cursorOnButton = false);
            trigger.triggers.Add(exitEntry);
        }
    }

    private void Update()
    {
        if (isTransitioning) return;

        // Всегда следим за курсором — только с разной силой и скоростью
        Vector3 screenCenter = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
        Vector3 delta = Input.mousePosition - screenCenter;

        float maxOffset = cursorOnButton ? maxOffsetHover : maxOffsetDefault;
        float followSpeed = cursorOnButton ? followSpeedHover : followSpeedDefault;

        float tx = Mathf.Clamp(delta.x / (Screen.width * 0.5f), -1f, 1f) * maxOffset;
        float ty = Mathf.Clamp(delta.y / (Screen.height * 0.5f), -1f, 1f) * maxOffset;

        targetOffset = new Vector3(tx, ty, 0f);

        Vector3 desired = originPosition + targetOffset;
        transform.position = Vector3.Lerp(transform.position, desired, followSpeed * Time.deltaTime);

        // Зум
        if (cam != null)
        {
            float targetSize = cursorOnButton ? hoverOrthSize : defaultOrthSize;
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, zoomSpeed * Time.deltaTime);
        }
    }

    public void OnMenuButtonClick(System.Action onComplete)
    {
        if (isTransitioning) return;
        StartCoroutine(ButtonClickRoutine(onComplete));
    }

    private IEnumerator ButtonClickRoutine(System.Action onComplete)
    {
        isTransitioning = true;

        if (buttonClickSound != null && audioSource != null)
            audioSource.PlayOneShot(buttonClickSound, clickVolume);

        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            Color c = fadeImage.color;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                c.a = Mathf.Clamp01(elapsed / fadeDuration);
                fadeImage.color = c;
                yield return null;
            }

            c.a = 1f;
            fadeImage.color = c;
        }

        onComplete?.Invoke();
    }

    public void FadeIn()
    {
        StartCoroutine(FadeInRoutine());
    }

    private IEnumerator FadeInRoutine()
    {
        if (fadeImage == null) yield break;

        fadeImage.gameObject.SetActive(true);
        Color c = fadeImage.color;
        c.a = 1f;
        fadeImage.color = c;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Clamp01(1f - elapsed / fadeDuration);
            fadeImage.color = c;
            yield return null;
        }

        c.a = 0f;
        fadeImage.color = c;
        fadeImage.gameObject.SetActive(false);
        isTransitioning = false;
    }
}