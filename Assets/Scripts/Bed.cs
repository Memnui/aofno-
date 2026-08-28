using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System.Collections;
using TMPro;

public class Bed : MonoBehaviour
{
    [Header("UI Сна (Обычный)")]
    public GameObject sleepUIPanel;
    public CanvasGroup sleepUICanvasGroup;
    public TMP_InputField hourInput;
    public TextMeshProUGUI errorText;
    public Button confirmSleepButton;
    public Button nextDaySleepButton;

    [Header("UI Нового Дня")]
    public TextMeshProUGUI dayTitleText;
    public CanvasGroup dayTitleCanvasGroup;

    [Header("Настройки")]
    public CanvasGroup fadeOverlay;
    public Transform sleepPoint;
    public float moveSpeed = 3f;
    public float timeAnimDuration = 2.5f;
    public int lateNightHour = 22;
    public int autoWakeUpHour = 8;

    [Header("Кошмары")]
    [Tooltip("Минимум часов сна для возможного кошмара")]
    public float minHoursForNightmare = 3f;
    [Tooltip("Шанс кошмара (0–1). 0.2 = 20%")]
    [Range(0f, 1f)]
    public float nightmareChance = 0.2f;
    [Tooltip("Видео кошмаров — каждый покажется только один раз за игру")]
    public VideoClip[] nightmareVideos;
    private readonly System.Collections.Generic.HashSet<int> _shownNightmares
        = new System.Collections.Generic.HashSet<int>();
    [Tooltip("RawImage на весь экран, на котором воспроизводится видео")]
    public RawImage nightmareVideoImage;
    [Tooltip("Панель кошмара (содержит видео + UI шкалы)")]
    public GameObject nightmarePanel;
    [Tooltip("Шкала заполнения (Image с типом Filled)")]
    public Image wakeBar;
    [Tooltip("Звук пробуждения из кошмара")]
    public AudioClip wakeSound;
    [Tooltip("За сколько секунд заполняется шкала одним нажатием Space")]
    public float barFillAmount = 0.12f;
    [Tooltip("Скорость спада шкалы в секунду")]
    public float barDrainSpeed = 0.18f;

    // ─────────────────────────────────────────────
    private bool _isPlayerNear;
    private GameObject _playerObject;
    private bool _isSleeping = false;
    private bool _isUIOpen = false;
    private Vector3 _originalPosition;

    private VideoPlayer _videoPlayer;
    private AudioSource _audioSource;
    private RenderTexture _renderTexture;

    void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
            _audioSource = gameObject.AddComponent<AudioSource>();

        // VideoPlayer на этом же объекте
        _videoPlayer = GetComponent<VideoPlayer>();
        if (_videoPlayer == null)
            _videoPlayer = gameObject.AddComponent<VideoPlayer>();

        _videoPlayer.playOnAwake = false;
        _videoPlayer.isLooping = true;
        _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        _videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        _videoPlayer.SetTargetAudioSource(0, _audioSource);
    }

    void Start()
    {
        if (sleepUIPanel != null) sleepUIPanel.SetActive(false);
        if (dayTitleCanvasGroup != null) dayTitleCanvasGroup.alpha = 0;
        if (nightmarePanel != null) nightmarePanel.SetActive(false);

        if (confirmSleepButton != null)
            confirmSleepButton.onClick.AddListener(OnConfirmSleep);
        if (nextDaySleepButton != null)
            nextDaySleepButton.onClick.AddListener(OnNextDaySleep);
        if (hourInput != null)
        {
            hourInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            hourInput.characterLimit = 2;
        }

        // Создаём RenderTexture под размер экрана
        _renderTexture = new RenderTexture(Screen.width, Screen.height, 0);
        _videoPlayer.targetTexture = _renderTexture;
        if (nightmareVideoImage != null)
            nightmareVideoImage.texture = _renderTexture;
    }

    private void Update()
    {
        if (_isSleeping) return;

        if (_isPlayerNear && Input.GetKeyDown(KeyCode.E))
        {
            bool dialogueActive = DialogueManager.Instance != null
                && DialogueManager.Instance.dialoguePanel.activeInHierarchy;
            if (!dialogueActive)
                StartCoroutine(ToggleSleepUI(!_isUIOpen));
        }

        if (_isUIOpen && Input.GetKeyDown(KeyCode.Escape))
            StartCoroutine(ToggleSleepUI(false));
    }

    private IEnumerator ToggleSleepUI(bool open)
    {
        _isUIOpen = open;

        if (open)
        {
            if (sleepUIPanel != null) sleepUIPanel.SetActive(true);
            if (errorText != null) errorText.text = "";
            if (hourInput != null) { hourInput.text = ""; hourInput.ActivateInputField(); }

            if (DayNightSystem.Instance != null && nextDaySleepButton != null)
            {
                int h = DayNightSystem.Instance.Hours;
                bool isLate = h >= lateNightHour || h < 4;
                nextDaySleepButton.gameObject.SetActive(isLate);
            }

            Player p = Object.FindFirstObjectByType<Player>();
            if (p != null) p.isMovementLocked = true;

            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        float targetAlpha = open ? 1f : 0f;
        if (sleepUICanvasGroup != null)
        {
            while (!Mathf.Approximately(sleepUICanvasGroup.alpha, targetAlpha))
            {
                sleepUICanvasGroup.alpha = Mathf.MoveTowards(
                    sleepUICanvasGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 5f);
                yield return null;
            }
        }

        if (!open)
        {
            if (sleepUIPanel != null) sleepUIPanel.SetActive(false);
            Player p = Object.FindFirstObjectByType<Player>();
            if (p != null) p.isMovementLocked = false;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.Confined;
        }
    }

    public void OnNextDaySleep()
    {
        StartCoroutine(ToggleSleepUI(false));
        StartCoroutine(SleepRoutine(autoWakeUpHour));
    }

    public void OnConfirmSleep()
    {
        if (hourInput == null || string.IsNullOrEmpty(hourInput.text)) return;
        if (!int.TryParse(hourInput.text, out int targetHour)) return;
        if (targetHour < 0 || targetHour > 23)
        {
            if (errorText != null) errorText.text = "От 0 до 23!";
            return;
        }
        StartCoroutine(ToggleSleepUI(false));
        StartCoroutine(SleepRoutine(targetHour));
    }

    // ─────────────────────────────────────────────
    // ОСНОВНОЙ СОН
    // ─────────────────────────────────────────────

    private IEnumerator SleepRoutine(int targetHour)
    {
        if (_playerObject == null)
            _playerObject = Object.FindFirstObjectByType<Player>()?.gameObject;
        if (_playerObject == null) yield break;

        _isSleeping = true;
        _originalPosition = _playerObject.transform.position;

        Player player = _playerObject.GetComponent<Player>();
        if (player != null) player.ForceStop();

        int dayBeforeSleep = DayNightSystem.Instance != null ? DayNightSystem.Instance.DaysCount : 1;

        // Считаем сколько часов будем спать (для шанса кошмара)
        float hoursToSleep = 0f;
        if (DayNightSystem.Instance != null)
        {
            int currentH = DayNightSystem.Instance.Hours;
            hoursToSleep = targetHour > currentH
                ? targetHour - currentH
                : (24 - currentH) + targetHour;
        }

        // Идём к кровати
        Vector3 targetSleepPos = sleepPoint != null ? sleepPoint.position : transform.position;
        while (Vector3.Distance(_playerObject.transform.position, targetSleepPos) > 0.1f)
        {
            _playerObject.transform.position = Vector3.MoveTowards(
                _playerObject.transform.position, targetSleepPos, moveSpeed * Time.deltaTime);
            yield return null;
        }

        // Затемнение
        yield return StartCoroutine(FadeOverlay(0f, 1f, 0.5f));

        // Прокрутка времени
        if (DayNightSystem.Instance != null)
        {
            float secondsInDay = 86400f;
            float currentTotal = DayNightSystem.Instance.Hours * 3600f
                               + DayNightSystem.Instance.Minutes * 60f;
            float targetTotal = targetHour * 3600f;
            float diff = targetTotal > currentTotal
                ? targetTotal - currentTotal
                : (secondsInDay - currentTotal) + targetTotal;

            float elapsed = 0f;
            while (elapsed < timeAnimDuration)
            {
                float step = diff / timeAnimDuration * Time.unscaledDeltaTime;
                DayNightSystem.Instance.AddSeconds(step);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        yield return null;

        // Кошмар?
        bool hasNightmare = nightmareVideos != null
            && nightmareVideos.Length > 0
            && nightmarePanel != null
            && hoursToSleep >= minHoursForNightmare
            && Random.value <= nightmareChance
            && _shownNightmares.Count < nightmareVideos.Length; // есть непоказанные

        if (hasNightmare)
        {
            yield return StartCoroutine(NightmareRoutine());
        }

        // Титры нового дня
        int currentDay = DayNightSystem.Instance != null ? DayNightSystem.Instance.DaysCount : 1;
        bool dayChanged = currentDay > dayBeforeSleep;

        if (dayChanged)
        {
            if (dayTitleText != null) dayTitleText.text = "День " + currentDay;
            yield return StartCoroutine(FadeCanvas(dayTitleCanvasGroup, 1f, 1f));
            yield return new WaitForSecondsRealtime(1.5f);
            yield return StartCoroutine(FadeCanvas(dayTitleCanvasGroup, 0f, 1f));
        }

        // Просветление
        yield return StartCoroutine(FadeOverlay(1f, 0f, 0.5f));

        // Возврат игрока
        while (Vector3.Distance(_playerObject.transform.position, _originalPosition) > 0.1f)
        {
            _playerObject.transform.position = Vector3.MoveTowards(
                _playerObject.transform.position, _originalPosition, moveSpeed * Time.deltaTime);
            yield return null;
        }

        if (player != null) player.ExitHiding();
        _isSleeping = false;
    }

    // ─────────────────────────────────────────────
    // КОШМАР
    // ─────────────────────────────────────────────

    private IEnumerator NightmareRoutine()
    {
        // Собираем индексы непоказанных кошмаров
        var available = new System.Collections.Generic.List<int>();
        for (int i = 0; i < nightmareVideos.Length; i++)
        {
            if (!_shownNightmares.Contains(i) && nightmareVideos[i] != null)
                available.Add(i);
        }

        if (available.Count == 0) yield break;

        // Выбираем случайный из непоказанных
        int chosenIndex = available[Random.Range(0, available.Count)];
        _shownNightmares.Add(chosenIndex); // помечаем как показанный

        _videoPlayer.clip = nightmareVideos[chosenIndex];
        _videoPlayer.Prepare();
        while (!_videoPlayer.isPrepared)
            yield return null;

        nightmarePanel.SetActive(true);
        _videoPlayer.Play();

        // Небольшое плавное появление видео
        if (nightmareVideoImage != null)
        {
            Color c = nightmareVideoImage.color;
            c.a = 0f;
            nightmareVideoImage.color = c;
            float elapsed = 0f;
            while (elapsed < 0.4f)
            {
                elapsed += Time.unscaledDeltaTime;
                c.a = Mathf.Clamp01(elapsed / 0.4f);
                nightmareVideoImage.color = c;
                yield return null;
            }
            c.a = 1f;
            nightmareVideoImage.color = c;
        }

        // Инициализируем шкалу
        float barValue = 0f;
        if (wakeBar != null)
        {
            wakeBar.fillAmount = 0f;
            wakeBar.gameObject.SetActive(true);
        }

        // Ждём пока игрок заполнит шкалу
        while (barValue < 1f)
        {
            // Спад шкалы
            barValue -= barDrainSpeed * Time.unscaledDeltaTime;

            // Нажатие Space — рывок заполнения
            if (Input.GetKeyDown(KeyCode.Space))
                barValue += barFillAmount;

            barValue = Mathf.Clamp01(barValue);

            if (wakeBar != null)
                wakeBar.fillAmount = barValue;

            yield return null;
        }

        // Шкала заполнена — резкое пробуждение
        _videoPlayer.Stop();
        nightmarePanel.SetActive(false);

        if (wakeBar != null) wakeBar.gameObject.SetActive(false);

        if (wakeSound != null && _audioSource != null)
            _audioSource.PlayOneShot(wakeSound);

        // Короткая вспышка белого (шок пробуждения)
        yield return StartCoroutine(FadeOverlay(0f, 1f, 0.08f));
        yield return new WaitForSecondsRealtime(0.1f);
        yield return StartCoroutine(FadeOverlay(1f, 0f, 0.3f));
    }

    // ─────────────────────────────────────────────
    // УТИЛИТЫ
    // ─────────────────────────────────────────────

    private IEnumerator FadeOverlay(float from, float to, float duration)
    {
        if (fadeOverlay == null) yield break;
        float elapsed = 0f;
        fadeOverlay.alpha = from;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeOverlay.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }
        fadeOverlay.alpha = to;
    }

    private IEnumerator FadeCanvas(CanvasGroup cg, float target, float speed)
    {
        if (cg == null) yield break;
        while (!Mathf.Approximately(cg.alpha, target))
        {
            cg.alpha = Mathf.MoveTowards(cg.alpha, target, Time.unscaledDeltaTime * speed);
            yield return null;
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !_isSleeping)
        {
            _isPlayerNear = true;
            _playerObject = other.gameObject;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) _isPlayerNear = false;
    }

    private void OnDestroy()
    {
        if (_renderTexture != null)
        {
            _renderTexture.Release();
            Destroy(_renderTexture);
        }
    }
}