using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

public class SettingsTabs : MonoBehaviour
{
    [System.Serializable]
    public class TabData
    {
        public string tabName = "Tab";
        public Button button;
        public GameObject content;
    }

    [Header("Кнопки главного меню")]
    public RectTransform[] mainMenuButtons;
    public float mainMenuOffsetX = -300f;
    [Tooltip("CanvasGroup главного меню для блокировки кликов")]
    public CanvasGroup mainMenuCanvasGroup;

    [Tooltip("Прозрачность главного меню, когда оно неактивно (от 0 до 1)")]
    [Range(0f, 1f)]
    public float inactiveMenuAlpha = 0.5f;

    [Header("Панель настроек")]
    public RectTransform settingsPanel;
    public float settingsPanelHiddenOffsetX = 400f;
    public float animationDuration = 0.3f;

    [Header("Управление")]
    public Button openSettingsButton;
    [Tooltip("Кнопка 'Назад' в корне настроек (закрывает всю панель)")]
    public Button backButton;
    public Key closeKey = Key.Escape;

    [Header("Виньетка (Замена блюру)")]
    [Tooltip("CanvasGroup темной полупрозрачной картинки-виньетки (UI Image)")]
    public CanvasGroup vignetteGroup;

    [Header("Настройки вкладок (Контент)")]
    [Tooltip("Список вкладок (кнопка + сам контент)")]
    public List<TabData> tabs = new List<TabData>();

    [Tooltip("Объект (пустышка), внутри которого лежат все кнопки вкладок (Графика, Звук и т.д.). Он будет скрываться.")]
    public GameObject tabButtonsContainer;

    [Header("Анимация кнопки 'Закрыть вкладку'")]
    [Tooltip("Сама кнопка, которая закрывает открытую вкладку и возвращает к списку")]
    public Button closeTabButton;
    [Tooltip("Её RectTransform для анимации")]
    public RectTransform closeTabButtonRect;
    [Tooltip("Координаты кнопки, когда она СКРЫТА")]
    public Vector2 closeTabHiddenPos;
    [Tooltip("Координаты кнопки, когда она ПОКАЗАНА")]
    public Vector2 closeTabShownPos;
    [Tooltip("Время анимации выезда кнопки")]
    public float closeTabAnimDuration = 0.2f;

    // --- Внутренние переменные ---
    private Vector2[] _mainMenuStartPositions;
    private Vector2 _settingsPanelShownPos;
    private Vector2 _settingsPanelHiddenPos;

    private Coroutine _menuAnimCoroutine;
    private Coroutine _panelAnimCoroutine;
    private Coroutine _closeTabBtnCoroutine;

    private bool _isSettingsOpen;
    private bool _isInsideTab;

    private void Awake()
    {
        CachePositions();
        BindButtons();
    }

    private void CachePositions()
    {
        _mainMenuStartPositions = new Vector2[mainMenuButtons.Length];
        for (int i = 0; i < mainMenuButtons.Length; i++)
        {
            if (mainMenuButtons[i] != null)
                _mainMenuStartPositions[i] = mainMenuButtons[i].anchoredPosition;
        }

        if (settingsPanel != null)
        {
            _settingsPanelShownPos = settingsPanel.anchoredPosition;
            _settingsPanelHiddenPos = _settingsPanelShownPos + new Vector2(settingsPanelHiddenOffsetX, 0f);
            settingsPanel.anchoredPosition = _settingsPanelHiddenPos;
        }

        if (closeTabButtonRect != null)
        {
            closeTabButtonRect.anchoredPosition = closeTabHiddenPos;
        }

        if (vignetteGroup != null)
        {
            vignetteGroup.alpha = 0f;
            vignetteGroup.blocksRaycasts = false;
        }
    }

    private void BindButtons()
    {
        if (openSettingsButton != null)
            openSettingsButton.onClick.AddListener(OpenSettings);

        if (backButton != null)
            backButton.onClick.AddListener(CloseSettings);

        if (closeTabButton != null)
            closeTabButton.onClick.AddListener(CloseCurrentTab);

        for (int i = 0; i < tabs.Count; i++)
        {
            int idx = i;
            if (tabs[idx].button != null)
                tabs[idx].button.onClick.AddListener(() => OpenTab(idx));
        }
    }

    private void Start()
    {
        HideAllTabsContent();
        if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
        if (closeTabButtonRect != null) closeTabButtonRect.gameObject.SetActive(false);

        _isSettingsOpen = false;
        _isInsideTab = false;

        SetMainMenuInteraction(true);
    }

    private void Update()
    {
        if (!_isSettingsOpen) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard[closeKey].wasPressedThisFrame)
        {
            if (_isInsideTab) CloseCurrentTab();
            else CloseSettings();
        }
    }

    // --- ОСНОВНЫЕ МЕТОДЫ ОТКРЫТИЯ/ЗАКРЫТИЯ ПАНЕЛИ ---

    public void OpenSettings()
    {
        if (_isSettingsOpen) return;
        _isSettingsOpen = true;
        _isInsideTab = false;

        if (settingsPanel != null)
        {
            settingsPanel.gameObject.SetActive(true);
            settingsPanel.anchoredPosition = _settingsPanelHiddenPos;
        }

        if (tabButtonsContainer != null) tabButtonsContainer.SetActive(true);

        // Быстро сбрасываем кнопку закрытия вкладки
        QuickHideTabCloseButton();

        HideAllTabsContent();

        StopMenuAnim();
        StopPanelAnim();

        _menuAnimCoroutine = StartCoroutine(AnimateMainMenu(true));
        _panelAnimCoroutine = StartCoroutine(AnimateSettingsPanel(true));

        SetMainMenuInteraction(false);
    }

    public void CloseSettings()
    {
        if (!_isSettingsOpen) return;
        _isSettingsOpen = false;
        _isInsideTab = false;

        // Если закрыли всю панель, пока вкладка была открыта — быстро прячем кнопку вкладки
        QuickHideTabCloseButton();

        StopMenuAnim();
        StopPanelAnim();

        _menuAnimCoroutine = StartCoroutine(AnimateMainMenu(false));
        _panelAnimCoroutine = StartCoroutine(AnimateSettingsPanel(false, () =>
        {
            HideAllTabsContent();
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
        }));

        SetMainMenuInteraction(true);
    }

    // --- ЛОГИКА ВКЛАДОК (DRILL-DOWN) ---

    public void OpenTab(int index)
    {
        if (index < 0 || index >= tabs.Count) return;
        if (tabs[index].content == null) return;

        _isInsideTab = true;

        if (tabButtonsContainer != null) tabButtonsContainer.SetActive(false);

        HideAllTabsContent();
        tabs[index].content.SetActive(true);

        if (closeTabButtonRect != null)
        {
            closeTabButtonRect.gameObject.SetActive(true);
            if (_closeTabBtnCoroutine != null) StopCoroutine(_closeTabBtnCoroutine);
            _closeTabBtnCoroutine = StartCoroutine(AnimateCloseTabButton(true));
        }
    }

    public void CloseCurrentTab()
    {
        if (!_isInsideTab) return;
        _isInsideTab = false;

        HideAllTabsContent();

        if (tabButtonsContainer != null) tabButtonsContainer.SetActive(true);

        if (closeTabButtonRect != null)
        {
            if (_closeTabBtnCoroutine != null) StopCoroutine(_closeTabBtnCoroutine);
            _closeTabBtnCoroutine = StartCoroutine(AnimateCloseTabButton(false, () =>
            {
                closeTabButtonRect.gameObject.SetActive(false);
            }));
        }
    }

    private void HideAllTabsContent()
    {
        foreach (var tab in tabs)
        {
            if (tab.content != null)
                tab.content.SetActive(false);
        }
    }

    // Мгновенно убирает кнопку вкладки (без анимации)
    private void QuickHideTabCloseButton()
    {
        if (closeTabButtonRect != null)
        {
            if (_closeTabBtnCoroutine != null) StopCoroutine(_closeTabBtnCoroutine);
            closeTabButtonRect.anchoredPosition = closeTabHiddenPos;
            closeTabButtonRect.gameObject.SetActive(false);
        }
    }

    // --- АНИМАЦИИ ---

    private IEnumerator AnimateCloseTabButton(bool showing, System.Action onComplete = null)
    {
        Vector2 start = closeTabButtonRect.anchoredPosition;
        Vector2 target = showing ? closeTabShownPos : closeTabHiddenPos;

        float elapsed = 0f;
        while (elapsed < closeTabAnimDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / closeTabAnimDuration);
            closeTabButtonRect.anchoredPosition = Vector2.Lerp(start, target, t);
            yield return null;
        }

        closeTabButtonRect.anchoredPosition = target;
        onComplete?.Invoke();
    }

    private void SetMainMenuInteraction(bool interactable)
    {
        if (mainMenuCanvasGroup != null)
        {
            mainMenuCanvasGroup.interactable = interactable;
            mainMenuCanvasGroup.blocksRaycasts = interactable;
        }
    }

    private IEnumerator AnimateMainMenu(bool opening)
    {
        int count = mainMenuButtons.Length;
        var starts = new Vector2[count];
        var targets = new Vector2[count];

        for (int i = 0; i < count; i++)
        {
            if (mainMenuButtons[i] == null) continue;
            starts[i] = mainMenuButtons[i].anchoredPosition;
            targets[i] = opening ? _mainMenuStartPositions[i] + new Vector2(mainMenuOffsetX, 0f) : _mainMenuStartPositions[i];
        }

        // Подготовка прозрачности
        float startAlpha = mainMenuCanvasGroup != null ? mainMenuCanvasGroup.alpha : 1f;
        float targetAlpha = opening ? inactiveMenuAlpha : 1f;

        float elapsed = 0f;
        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / animationDuration);

            for (int i = 0; i < count; i++)
            {
                if (mainMenuButtons[i] == null) continue;
                mainMenuButtons[i].anchoredPosition = Vector2.Lerp(starts[i], targets[i], t);
            }

            // Анимация полупрозрачности
            if (mainMenuCanvasGroup != null)
                mainMenuCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);

            yield return null;
        }

        for (int i = 0; i < count; i++)
        {
            if (mainMenuButtons[i] != null) mainMenuButtons[i].anchoredPosition = targets[i];
        }
        if (mainMenuCanvasGroup != null) mainMenuCanvasGroup.alpha = targetAlpha;
    }

    private IEnumerator AnimateSettingsPanel(bool opening, System.Action onComplete = null)
    {
        if (settingsPanel == null) yield break;

        Vector2 panelStart = settingsPanel.anchoredPosition;
        Vector2 panelTarget = opening ? _settingsPanelShownPos : _settingsPanelHiddenPos;

        float vignetteStart = vignetteGroup != null ? vignetteGroup.alpha : 0f;
        float vignetteTarget = opening ? 1f : 0f;

        float elapsed = 0f;
        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / animationDuration);

            settingsPanel.anchoredPosition = Vector2.Lerp(panelStart, panelTarget, t);

            if (vignetteGroup != null)
                vignetteGroup.alpha = Mathf.Lerp(vignetteStart, vignetteTarget, t);

            yield return null;
        }

        settingsPanel.anchoredPosition = panelTarget;
        if (vignetteGroup != null) vignetteGroup.alpha = vignetteTarget;

        onComplete?.Invoke();
    }

    private void StopMenuAnim() { if (_menuAnimCoroutine != null) StopCoroutine(_menuAnimCoroutine); }
    private void StopPanelAnim() { if (_panelAnimCoroutine != null) StopCoroutine(_panelAnimCoroutine); }
}