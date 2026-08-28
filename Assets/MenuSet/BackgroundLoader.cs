using UnityEngine;
using UnityEngine.UI;
using System.IO;

public class BackgroundLoader : MonoBehaviour
{
    public Image backgroundToChange;
    public Sprite[] presetSprites;

    private const string PREF_SELECTED_INDEX = "Bg_SelectedIndex";
    private const string PREF_CUSTOM_PREFIX = "Bg_Custom_";
    private const string PREF_IS_CUSTOM_MODE = "Bg_IsCustomMode";

    private void Start()
    {
        // Читаем режим: 0 = Рандом пресеты, 1 = Конкретный кастом
        int isCustomMode = PlayerPrefs.GetInt(PREF_IS_CUSTOM_MODE, 0);
        int savedIndex = PlayerPrefs.GetInt(PREF_SELECTED_INDEX, 0);

        if (isCustomMode == 1)
        {
            // Режим: Кастомная тема. Грузим строго её.
            LoadCustomBackground(savedIndex);
        }
        else
        {
            // Режим: Пресеты. Выбираем СЛУЧАЙНЫЙ из доступных.
            LoadRandomPreset();
        }
    }

    private void LoadRandomPreset()
    {
        if (presetSprites.Length > 0)
        {
            int randomIndex = Random.Range(0, presetSprites.Length);

            // Ставим случайный фон
            if (presetSprites[randomIndex] != null)
                backgroundToChange.sprite = presetSprites[randomIndex];

            // (Опционально) Можем обновить savedIndex, чтобы в настройках рамка стояла на выпавшем фоне
            // Но лучше оставить рамку на том, что выбрал игрок в последний раз, чтобы не путать.
            // Я оставлю рамку на месте (в SettingsManager), а фон будет рандомный.
        }
    }

    private void LoadCustomBackground(int index)
    {
        string key = PREF_CUSTOM_PREFIX + index;
        if (PlayerPrefs.HasKey(key))
        {
            string path = PlayerPrefs.GetString(key);
            if (File.Exists(path))
            {
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D tex = new Texture2D(2, 2);
                tex.LoadImage(bytes);
                Sprite customSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));

                backgroundToChange.sprite = customSprite;
            }
            else
            {
                // Если файл потерялся, откатываемся на рандом
                LoadRandomPreset();
            }
        }
        else
        {
            LoadRandomPreset();
        }
    }
}