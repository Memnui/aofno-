using UnityEngine;
using System.Collections.Generic;
using System;

[System.Serializable]
public class SpriteLocalizationEntry
{
    public string keyID;
    public Sprite russianSprite;
    public Sprite englishSprite;
}

public enum Language
{
    Russian,
    English
}

public class LanguageManager : MonoBehaviour
{
    public static LanguageManager Instance;

    private const string LanguagePrefKey = "GameLanguage";

    [Header("Текущий Язык")]
    public Language currentLanguage = Language.Russian;

    public event Action OnLanguageChanged;

    private Dictionary<string, Dictionary<Language, string>> textTranslations =
        new Dictionary<string, Dictionary<Language, string>>();

    private Dictionary<string, Dictionary<Language, Sprite>> spriteTranslations =
        new Dictionary<string, Dictionary<Language, Sprite>>();

    [Header("Локализация Спрайтов")]
    public List<SpriteLocalizationEntry> spriteEntries;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;

            // ИСПРАВЛЕНИЕ: Отвязываем от родителя перед DontDestroyOnLoad
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitializeTranslations();
        InitializeSpriteTranslations();
        LoadLanguagePreference();
    }

    void Start()
    {
        Invoke(nameof(ForceUpdateLanguage), 0.01f);
    }

    private void ForceUpdateLanguage()
    {
        SetLanguage(currentLanguage, true);
    }

    private void InitializeSpriteTranslations()
    {
        if (spriteEntries == null) return;

        foreach (var entry in spriteEntries)
        {
            if (string.IsNullOrEmpty(entry.keyID)) continue;

            if (!spriteTranslations.ContainsKey(entry.keyID))
            {
                spriteTranslations.Add(entry.keyID, new Dictionary<Language, Sprite>
                {
                    { Language.Russian, entry.russianSprite },
                    { Language.English, entry.englishSprite }
                });
            }
        }
    }

    private void InitializeTranslations()
    {
        AddTranslation("play", "Играть", "Play");
        AddTranslation("settings", "Настройки", "Settings");
        AddTranslation("exit", "Выход", "Exit");
        AddTranslation("continue", "Продолжить", "Continue");
        AddTranslation("new_game", "Новая игра", "New Game");
        AddTranslation("load_game", "Загрузить", "Load");
        AddTranslation("save_game", "Сохранить", "Save");
        AddTranslation("options", "Опции", "Options");
        AddTranslation("back", "Назад", "Back");
        AddTranslation("yes", "Да", "Yes");
        AddTranslation("no", "Нет", "No");
    }

    private void AddTranslation(string key, string russian, string english)
    {
        textTranslations[key] = new Dictionary<Language, string>
        {
            { Language.Russian, russian },
            { Language.English, english }
        };
    }

    private void LoadLanguagePreference()
    {
        if (PlayerPrefs.HasKey(LanguagePrefKey))
        {
            string savedLanguage = PlayerPrefs.GetString(LanguagePrefKey);

            if (Enum.TryParse(savedLanguage, out Language loadedLanguage))
            {
                currentLanguage = loadedLanguage;
            }
        }
        else
        {
            currentLanguage = Application.systemLanguage == SystemLanguage.Russian
                ? Language.Russian
                : Language.English;
        }
    }

    public void SetLanguage(Language newLanguage, bool forceUpdate = false)
    {
        if (currentLanguage == newLanguage && !forceUpdate) return;

        currentLanguage = newLanguage;

        PlayerPrefs.SetString(LanguagePrefKey, currentLanguage.ToString());
        PlayerPrefs.Save();

        OnLanguageChanged?.Invoke();

        Debug.Log("Язык изменен на: " + newLanguage.ToString());
    }

    public string GetTranslation(string key)
    {
        if (textTranslations.ContainsKey(key) && textTranslations[key].ContainsKey(currentLanguage))
        {
            return textTranslations[key][currentLanguage];
        }
        return $"[MISSING: {key}]";
    }

    public Sprite GetSpriteTranslation(string key)
    {
        if (spriteTranslations.ContainsKey(key) && spriteTranslations[key].ContainsKey(currentLanguage))
        {
            return spriteTranslations[key][currentLanguage];
        }

        Debug.LogWarning($"Sprite not found: {key}");
        return null;
    }

    public void ToggleLanguage()
    {
        Language newLang = currentLanguage == Language.Russian ? Language.English : Language.Russian;
        SetLanguage(newLang);
    }
}