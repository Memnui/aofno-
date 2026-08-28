using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuControlle : MonoBehaviour
{
    private const string GraphicsQualityKey = "GraphicsQuality";
    private const string BrightnessKey = "Brightness";

    public string loadingSceneName = "LoadingScene";
    public GameObject mainButtonsContainer;
    public GameObject authorsPanel;

    // --- Ёлементы управлени€ ---
    public Slider graphicsSlider;
    public Slider brightnessSlider;
    public Image brightnessOverlay;
    public TMP_Dropdown languageDropdown;

    void Start()
    {
        mainButtonsContainer.SetActive(true);
        authorsPanel.SetActive(false);

        InitializeSettings();
    }

    void InitializeSettings()
    {
        if (graphicsSlider != null)
        {
            int savedLevel = PlayerPrefs.GetInt(GraphicsQualityKey, QualitySettings.GetQualityLevel());
            QualitySettings.SetQualityLevel(savedLevel, true);
            graphicsSlider.value = savedLevel;
        }

        if (brightnessSlider != null)
        {
            float savedBright = PlayerPrefs.GetFloat(BrightnessKey, 1.0f);
            brightnessSlider.value = savedBright;
            UpdateBrightnessVisuals(savedBright);
        }
    }

    public void OnPlayClicked() => SceneManager.LoadScene(loadingSceneName);

    public void OnQuitClicked()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void OnSettingsClicked()
    {
        mainButtonsContainer.SetActive(false);

        var tabs = GetComponent<SettingsTabs>();
        if (tabs != null)
            tabs.OpenSettings();
    }

    public void CloseSettings()
    {
        mainButtonsContainer.SetActive(true);
    }

    public void OnAuthorsClicked()
    {
        mainButtonsContainer.SetActive(false);
        authorsPanel.SetActive(true);
    }

    public void CloseAuthors()
    {
        authorsPanel.SetActive(false);
        mainButtonsContainer.SetActive(true);
    }

    // Ћогика графики
    public void OnGraphicsSliderChanged(float value)
    {
        int newLevel = Mathf.RoundToInt(value);
        QualitySettings.SetQualityLevel(newLevel, true);
        PlayerPrefs.SetInt(GraphicsQualityKey, newLevel);
        PlayerPrefs.Save();
    }

    // Ћогика €ркости
    public void OnBrightnessSliderChanged(float value)
    {
        UpdateBrightnessVisuals(value);
        PlayerPrefs.SetFloat(BrightnessKey, value);
        PlayerPrefs.Save();
    }

    void UpdateBrightnessVisuals(float value)
    {
        if (brightnessOverlay != null)
        {
            Color c = brightnessOverlay.color;
            c.a = 1.0f - value;
            brightnessOverlay.color = c;
        }
    }

    public void OnLanguageDropdownChanged(int index)
    {
        Debug.Log("язык: " + index);
    }
}