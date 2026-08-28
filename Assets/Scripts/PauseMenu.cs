using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public static PauseMenu Instance { get; private set; }
    public static bool IsGamePaused { get; private set; } = false;

    [Header("UI Панели и Fade")]
    public CanvasGroup pausePanelCanvasGroup;
    public TextMeshProUGUI titleText;
    public float fadeSpeed = 10f;

    [Header("Панели Меню")]
    public GameObject mainPausePanel;
    public GameObject settingsMenuPanel;
    public GameObject graphicsSubPanel;
    public GameObject brightnessSubPanel;
    public GameObject languageSubPanel;
    public GameObject audioSubPanel;
    public GameObject extraPanel;

    [Header("Элементы Управления")]
    public Slider graphicsSlider;
    public Slider brightnessSlider;
    public Button russianLanguageButton;
    public Button englishLanguageButton;

    [Header("Слайдеры Звука")]
    public Slider musicSlider;
    public Slider sfxSlider;
    public Slider voiceSlider;

    [Header("Текст процентов звука")]
    public TextMeshProUGUI musicPercentText;
    public TextMeshProUGUI sfxPercentText;
    public TextMeshProUGUI voicePercentText;

    // ──────────────────────────────────────────────
    private float _targetAlpha = 0f;

    private const string GRAPHICS_KEY = "GraphicsQuality";
    private const string BRIGHTNESS_KEY = "BrightnessLevel";
    private const string LANGUAGE_KEY = "Language";

    // ──────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        InitializeUI();
        LoadSettings();

        Time.timeScale = 1f;
        IsGamePaused = false;
    }

    // ──────────────────────────────────────────────
    // UPDATE
    // ──────────────────────────────────────────────

    private void Update()
    {
        // Плавный fade
        if (pausePanelCanvasGroup != null)
        {
            pausePanelCanvasGroup.alpha = Mathf.Lerp(
                pausePanelCanvasGroup.alpha,
                _targetAlpha,
                Time.unscaledDeltaTime * fadeSpeed
            );
        }

        if (IsGamePaused)
            HandleEscapeWhilePaused();
        else
            HandleEscapePress();
    }

    // ──────────────────────────────────────────────
    // ОБРАБОТКА ESCAPE
    // ──────────────────────────────────────────────

    private void HandleEscapeWhilePaused()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        if (extraPanel != null && extraPanel.activeSelf)
        {
            OnBackFromExtraPanel();
            return;
        }

        if (IsSubPanelActive())
        {
            OnBackFromSubMenu();
            return;
        }

        if (settingsMenuPanel != null && settingsMenuPanel.activeSelf)
        {
            OnBackFromSettingsMenu();
            return;
        }

        // Верхний уровень — снимаем паузу
        ResumeGame();
    }

    private void HandleEscapePress()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            PauseGame();
    }

    // ──────────────────────────────────────────────
    // ПАУЗА / ПРОДОЛЖЕНИЕ
    // ──────────────────────────────────────────────

    public void PauseGame()
    {
        if (IsGamePaused) return;

        IsGamePaused = true;
        Time.timeScale = 0f;

        HideAllPanels();
        if (mainPausePanel != null) mainPausePanel.SetActive(true);

        _targetAlpha = 1f;

        if (pausePanelCanvasGroup != null)
        {
            pausePanelCanvasGroup.interactable = true;
            pausePanelCanvasGroup.blocksRaycasts = true;
        }

        // Блокируем игрока
        var player = FindAnyObjectByType<Player>();
        if (player != null) player.OnGamePaused();

        // Ставим на паузу все магнитофоны в мире
        foreach (var tr in FindObjectsByType<TapeRecorderWorld>(FindObjectsSortMode.None))
            tr.SystemPause();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
    }

    public void ResumeGame()
    {
        if (!IsGamePaused) return;

        IsGamePaused = false;
        Time.timeScale = 1f;

        _targetAlpha = 0f;

        if (pausePanelCanvasGroup != null)
        {
            pausePanelCanvasGroup.interactable = false;
            pausePanelCanvasGroup.blocksRaycasts = false;
        }

        HideAllPanels();

        // Разблокируем игрока
        var player = FindAnyObjectByType<Player>();
        if (player != null) player.UnpauseFromMenu();

        // Возобновляем все магнитофоны в мире
        foreach (var tr in FindObjectsByType<TapeRecorderWorld>(FindObjectsSortMode.None))
            tr.SystemResume();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
    }

    // ──────────────────────────────────────────────
    // НАВИГАЦИЯ
    // ──────────────────────────────────────────────

    public void OnResumeButton() => ResumeGame();

    public void OnSettingsButton()
    {
        HideAllPanels();
        if (settingsMenuPanel != null) settingsMenuPanel.SetActive(true);
    }

    public void OnBackFromSettingsMenu()
    {
        HideAllPanels();
        if (mainPausePanel != null) mainPausePanel.SetActive(true);
    }



    // Суб-меню настроек
    public void OnGraphicsSubMenuButton() => OpenSubPanel(graphicsSubPanel);
    public void OnBrightnessSubMenuButton() => OpenSubPanel(brightnessSubPanel);
    public void OnLanguageSubMenuButton() => OpenSubPanel(languageSubPanel);
    public void OnAudioSubMenuButton() => OpenSubPanel(audioSubPanel);

    private void OpenSubPanel(GameObject panel)
    {
        HideAllL3Panels();
        if (extraPanel != null) extraPanel.SetActive(false);
        if (panel != null) panel.SetActive(true);
        if (settingsMenuPanel != null) settingsMenuPanel.SetActive(true);
    }

    public void OnBackFromSubMenu() => HideAllL3Panels();

    // Extra Panel
    public void OnExtraPanelOpenButton()
    {
        HideAllL3Panels();
        if (extraPanel != null) extraPanel.SetActive(true);
    }

    public void OnExtraPanelCloseButton() => OnBackFromExtraPanel();

    public void OnBackFromExtraPanel()
    {
        if (extraPanel != null) extraPanel.SetActive(false);
    }

    // Выход
    public void OnQuitButton()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("_Recovery/0 (19)");
    }

    // ──────────────────────────────────────────────
    // ПАНЕЛИ — утилиты
    // ──────────────────────────────────────────────

    private void HideAllPanels()
    {
        if (mainPausePanel != null) mainPausePanel.SetActive(false);
        if (settingsMenuPanel != null) settingsMenuPanel.SetActive(false);
        if (graphicsSubPanel != null) graphicsSubPanel.SetActive(false);
        if (brightnessSubPanel != null) brightnessSubPanel.SetActive(false);
        if (languageSubPanel != null) languageSubPanel.SetActive(false);
        if (audioSubPanel != null) audioSubPanel.SetActive(false);
        if (extraPanel != null) extraPanel.SetActive(false);
    }

    private void HideAllL3Panels()
    {
        if (graphicsSubPanel != null) graphicsSubPanel.SetActive(false);
        if (brightnessSubPanel != null) brightnessSubPanel.SetActive(false);
        if (languageSubPanel != null) languageSubPanel.SetActive(false);
        if (audioSubPanel != null) audioSubPanel.SetActive(false);
    }

    private bool IsSubPanelActive()
    {
        return (graphicsSubPanel != null && graphicsSubPanel.activeSelf) ||
               (brightnessSubPanel != null && brightnessSubPanel.activeSelf) ||
               (languageSubPanel != null && languageSubPanel.activeSelf) ||
               (audioSubPanel != null && audioSubPanel.activeSelf);
    }

    // ──────────────────────────────────────────────
    // ИНИЦИАЛИЗАЦИЯ UI
    // ──────────────────────────────────────────────

    private void InitializeUI()
    {
        if (titleText != null) titleText.text = "ПАУЗА";

        if (pausePanelCanvasGroup != null)
        {
            pausePanelCanvasGroup.alpha = 0f;
            pausePanelCanvasGroup.interactable = false;
            pausePanelCanvasGroup.blocksRaycasts = false;
        }

        HideAllPanels();

        // Графика
        if (graphicsSlider != null)
            graphicsSlider.onValueChanged.AddListener(SetGraphicsQuality);

        // Яркость
        if (brightnessSlider == null && brightnessSubPanel != null)
            brightnessSlider = brightnessSubPanel.GetComponentInChildren<Slider>();
        if (brightnessSlider != null)
            brightnessSlider.onValueChanged.AddListener(SetBrightness);

        // Язык
        if (russianLanguageButton != null)
            russianLanguageButton.onClick.AddListener(() => SetLanguage("Russian"));
        if (englishLanguageButton != null)
            englishLanguageButton.onClick.AddListener(() => SetLanguage("English"));

        // Звук
        if (AudioManager.Instance != null)
        {
            if (musicSlider != null)
            {
                musicSlider.minValue = 0f;
                musicSlider.maxValue = 1f;
                musicSlider.value = AudioManager.Instance.GetVolume(AudioManager.MUSIC_KEY);
                musicSlider.onValueChanged.AddListener(AudioManager.Instance.SetMusicVolume);
                musicSlider.onValueChanged.AddListener(v => UpdatePercentText(musicPercentText, v));
                UpdatePercentText(musicPercentText, musicSlider.value);
            }

            if (sfxSlider != null)
            {
                sfxSlider.minValue = 0f;
                sfxSlider.maxValue = 1f;
                sfxSlider.value = AudioManager.Instance.GetVolume(AudioManager.SFX_KEY);
                sfxSlider.onValueChanged.AddListener(AudioManager.Instance.SetSFXVolume);
                sfxSlider.onValueChanged.AddListener(v => UpdatePercentText(sfxPercentText, v));
                UpdatePercentText(sfxPercentText, sfxSlider.value);
            }

            if (voiceSlider != null)
            {
                voiceSlider.minValue = 0f;
                voiceSlider.maxValue = 1f;
                voiceSlider.value = AudioManager.Instance.GetVolume(AudioManager.VOICE_KEY);
                voiceSlider.onValueChanged.AddListener(AudioManager.Instance.SetVoiceVolume);
                voiceSlider.onValueChanged.AddListener(v => UpdatePercentText(voicePercentText, v));
                UpdatePercentText(voicePercentText, voiceSlider.value);
            }
        }
    }

    // ──────────────────────────────────────────────
    // ЗАГРУЗКА НАСТРОЕК
    // ──────────────────────────────────────────────

    private void LoadSettings()
    {
        // Графика
        int quality = PlayerPrefs.GetInt(GRAPHICS_KEY, QualitySettings.GetQualityLevel());
        if (graphicsSlider != null)
        {
            graphicsSlider.minValue = 0;
            graphicsSlider.maxValue = QualitySettings.names.Length - 1;
            graphicsSlider.wholeNumbers = true;
            graphicsSlider.value = quality;
        }
        SetGraphicsQuality(quality);

        // Яркость
        float brightness = PlayerPrefs.GetFloat(BRIGHTNESS_KEY, 1.0f);
        if (brightnessSlider != null)
        {
            brightnessSlider.minValue = 0f;
            brightnessSlider.maxValue = 3f;
            brightnessSlider.value = brightness;
        }
        SetBrightness(brightness);

        // Язык
        string language = PlayerPrefs.GetString(LANGUAGE_KEY, "Russian");
        SetLanguage(language);
    }

    // ──────────────────────────────────────────────
    // ПРИМЕНЕНИЕ НАСТРОЕК
    // ──────────────────────────────────────────────

    public void SetGraphicsQuality(float value)
    {
        int index = Mathf.RoundToInt(value);
        QualitySettings.SetQualityLevel(index);
        PlayerPrefs.SetInt(GRAPHICS_KEY, index);
        PlayerPrefs.Save();
    }

    public void SetBrightness(float level)
    {
        RenderSettings.ambientLight = Color.white * level;
        PlayerPrefs.SetFloat(BRIGHTNESS_KEY, level);
        PlayerPrefs.Save();
    }

    public void SetLanguage(string language)
    {
        PlayerPrefs.SetString(LANGUAGE_KEY, language);
        PlayerPrefs.Save();

        if (russianLanguageButton != null)
            russianLanguageButton.interactable = language != "Russian";
        if (englishLanguageButton != null)
            englishLanguageButton.interactable = language != "English";
    }

    // ──────────────────────────────────────────────
    // ПРОЦЕНТЫ ЗВУКА
    // ──────────────────────────────────────────────

    private void UpdatePercentText(TextMeshProUGUI text, float value)
    {
        if (text == null) return;
        int percent = Mathf.RoundToInt(value * 100f);
        text.text = $"{percent}%";
    }
}