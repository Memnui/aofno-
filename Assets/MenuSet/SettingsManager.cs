using UnityEngine;
using UnityEngine.UI;
using System.IO;
using SimpleFileBrowser;
using System.Collections;

public class SettingsManager : MonoBehaviour
{
    [Header("General")]
    public Image mainMenuBackground;
    public Sprite[] presetSprites;

    [Header("UI Elements")]
    public BackgroundSlot[] allSlots;
    public RectTransform selectionOutline;
    public Sprite plusSprite;

    [Header("Animation")]
    public float outlineAnimSpeed = 10f;
    public bool useSmoothing = true;

    private const string PREF_SELECTED_INDEX = "Bg_SelectedIndex";
    private const string PREF_CUSTOM_PREFIX = "Bg_Custom_";
    private const string PREF_IS_CUSTOM_MODE = "Bg_IsCustomMode";

    private Vector3 _outlineTargetPosition;

    private void OnEnable()
    {
        DeselectAllSlots();
    }

    private void Start()
    {
        InitializeFileBrowser();
        InitializeSlots();
        LoadSavedBackground();
    }

    private void Update()
    {
        // Плавная анимация outline
        if (useSmoothing && selectionOutline != null)
        {
            float dt = Time.unscaledDeltaTime;
            float factor = 1f - Mathf.Exp(-outlineAnimSpeed * dt);
            selectionOutline.position = Vector3.Lerp(selectionOutline.position, _outlineTargetPosition, factor);
        }
    }

    private void InitializeFileBrowser()
    {
        FileBrowser.SetFilters(true, new FileBrowser.Filter("Images", ".jpg", ".png", ".jpeg"));
        FileBrowser.SetDefaultFilter(".jpg");
    }

    private void InitializeSlots()
    {
        for (int i = 0; i < allSlots.Length; i++)
        {
            if (allSlots[i] == null)
            {
                Debug.LogWarning($"[SettingsManager] Слот {i} не назначен!");
                continue;
            }

            allSlots[i].Init(this, i);

            // Preset слоты
            if (!allSlots[i].isCustom && i < presetSprites.Length)
            {
                allSlots[i].iconImage.sprite = presetSprites[i];
            }
            // Custom слоты
            else if (allSlots[i].isCustom)
            {
                LoadCustomSlotFromDisk(allSlots[i]);
            }
        }
    }

    private void LoadSavedBackground()
    {
        int savedIndex = PlayerPrefs.GetInt(PREF_SELECTED_INDEX, 0);

        // Проверка корректности индекса
        if (savedIndex < 0 || savedIndex >= allSlots.Length)
        {
            Debug.LogWarning($"[SettingsManager] Некорректный сохранённый индекс: {savedIndex}. Сброс на 0.");
            savedIndex = 0;
        }

        ApplyBackground(savedIndex);
        MoveOutline(savedIndex);
    }

    // === ВЫБОР СЛОТА ===

    public void OnSlotSelected(BackgroundSlot slot)
    {
        if (slot == null)
        {
            Debug.LogError("[SettingsManager] Попытка выбрать null слот!");
            return;
        }

        // Проверяем что custom слот имеет изображение
        if (slot.isCustom && !slot.hasImageLoaded && string.IsNullOrEmpty(slot.tempPath))
        {
            Debug.Log("[SettingsManager] Custom слот пуст. Открываем браузер файлов.");
            return;
        }

        ApplyBackground(slot.slotIndex);
        MoveOutline(slot.slotIndex);

        // Сохраняем выбор (если это не preview)
        if (string.IsNullOrEmpty(slot.tempPath))
        {
            PlayerPrefs.SetInt(PREF_SELECTED_INDEX, slot.slotIndex);
            PlayerPrefs.SetInt(PREF_IS_CUSTOM_MODE, slot.isCustom ? 1 : 0);
            PlayerPrefs.Save();

            Debug.Log($"[SettingsManager] Выбран слот {slot.slotIndex} ({(slot.isCustom ? "Custom" : "Preset")})");
        }

        DeselectAllSlots();
        if (slot.isCustom)
            slot.SetSelected(true);
    }

    private void DeselectAllSlots()
    {
        foreach (var s in allSlots)
        {
            if (s != null)
                s.SetSelected(false);
        }
    }

    // === РАБОТА С ФАЙЛАМИ ===

    public void OpenFileBrowser(BackgroundSlot slot)
    {
        if (slot == null)
        {
            Debug.LogError("[SettingsManager] Slot is null!");
            return;
        }

        StartCoroutine(ShowLoadDialogCoroutine(slot));
    }

    private IEnumerator ShowLoadDialogCoroutine(BackgroundSlot slot)
    {
        yield return FileBrowser.WaitForLoadDialog(
            FileBrowser.PickMode.Files,
            false,
            null,
            null,
            "Выберите изображение",
            "Выбрать"
        );

        if (FileBrowser.Success && FileBrowser.Result.Length > 0)
        {
            string path = FileBrowser.Result[0];

            if (File.Exists(path))
            {
                ShowPreview(path, slot);
            }
            else
            {
                Debug.LogError($"[SettingsManager] Файл не найден: {path}");
            }
        }
        else
        {
            Debug.Log("[SettingsManager] Выбор файла отменён");
        }
    }

    private void ShowPreview(string sourcePath, BackgroundSlot slot)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(sourcePath);
            Texture2D tex = new Texture2D(2, 2);

            if (tex.LoadImage(bytes))
            {
                Sprite tempSprite = Sprite.Create(
                    tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f)
                );

                slot.iconImage.sprite = tempSprite;
                slot.tempPath = sourcePath;

                // Preview в главном меню
                if (mainMenuBackground != null)
                    mainMenuBackground.sprite = tempSprite;

                DeselectAllSlots();
                slot.ShowPreviewState();

                Debug.Log($"[SettingsManager] Preview загружен: {sourcePath}");
            }
            else
            {
                Debug.LogError($"[SettingsManager] Не удалось загрузить изображение: {sourcePath}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SettingsManager] Ошибка загрузки preview: {e.Message}");
        }
    }

    public void ConfirmSave(BackgroundSlot slot)
    {
        if (slot == null || string.IsNullOrEmpty(slot.tempPath))
        {
            Debug.LogWarning("[SettingsManager] Нечего сохранять!");
            return;
        }

        try
        {
            byte[] bytes = File.ReadAllBytes(slot.tempPath);
            string fileName = $"custom_bg_{slot.slotIndex}.png";
            string savePath = Path.Combine(Application.persistentDataPath, fileName);

            File.WriteAllBytes(savePath, bytes);

            PlayerPrefs.SetString(PREF_CUSTOM_PREFIX + slot.slotIndex, savePath);
            PlayerPrefs.Save();

            slot.hasImageLoaded = true;
            slot.tempPath = "";

            slot.ShowSavedState();
            OnSlotSelected(slot);

            Debug.Log($"[SettingsManager] ✅ Изображение сохранено: {savePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SettingsManager] ❌ Ошибка сохранения: {e.Message}");
        }
    }

    public void DeleteCustomImage(BackgroundSlot slot)
    {
        if (slot == null)
        {
            Debug.LogError("[SettingsManager] Slot is null!");
            return;
        }

        // 1. Удаление preview (ещё не сохранённого)
        if (!string.IsNullOrEmpty(slot.tempPath))
        {
            slot.ResetToDefault();

            // Восстановить последний сохранённый фон
            int savedIdx = PlayerPrefs.GetInt(PREF_SELECTED_INDEX, 0);
            if (savedIdx >= 0 && savedIdx < allSlots.Length)
            {
                OnSlotSelected(allSlots[savedIdx]);
            }

            Debug.Log("[SettingsManager] Preview отменён");
            return;
        }

        // 2. Удаление сохранённого изображения
        string key = PREF_CUSTOM_PREFIX + slot.slotIndex;
        if (PlayerPrefs.HasKey(key))
        {
            string path = PlayerPrefs.GetString(key);

            if (File.Exists(path))
            {
                try
                {
                    File.Delete(path);
                    Debug.Log($"[SettingsManager] Файл удалён: {path}");
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[SettingsManager] Ошибка удаления файла: {e.Message}");
                }
            }

            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        slot.ResetToDefault();

        // Если удалённый слот был выбран — переключаемся на первый
        if (PlayerPrefs.GetInt(PREF_SELECTED_INDEX, 0) == slot.slotIndex)
        {
            if (allSlots.Length > 0 && allSlots[0] != null)
            {
                OnSlotSelected(allSlots[0]);
            }
        }

        Debug.Log($"[SettingsManager] Custom изображение слота {slot.slotIndex} удалено");
    }

    private void LoadCustomSlotFromDisk(BackgroundSlot slot)
    {
        if (slot == null) return;

        string key = PREF_CUSTOM_PREFIX + slot.slotIndex;

        if (PlayerPrefs.HasKey(key))
        {
            string path = PlayerPrefs.GetString(key);

            if (File.Exists(path))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    Texture2D tex = new Texture2D(2, 2);

                    if (tex.LoadImage(bytes))
                    {
                        Sprite savedSprite = Sprite.Create(
                            tex,
                            new Rect(0, 0, tex.width, tex.height),
                            new Vector2(0.5f, 0.5f)
                        );

                        slot.iconImage.sprite = savedSprite;
                        slot.hasImageLoaded = true;

                        Debug.Log($"[SettingsManager] Custom слот {slot.slotIndex} загружен: {path}");
                    }
                    else
                    {
                        Debug.LogWarning($"[SettingsManager] Не удалось загрузить изображение: {path}");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[SettingsManager] Ошибка загрузки custom слота {slot.slotIndex}: {e.Message}");
                }
            }
            else
            {
                Debug.LogWarning($"[SettingsManager] Файл не найден: {path}. Очистка данных.");
                PlayerPrefs.DeleteKey(key);
            }
        }

        slot.HideAllButtons();
    }

    private void ApplyBackground(int index)
    {
        if (index < 0 || index >= allSlots.Length)
        {
            Debug.LogError($"[SettingsManager] Некорректный индекс: {index}");
            return;
        }

        if (allSlots[index] == null || allSlots[index].iconImage == null)
        {
            Debug.LogError($"[SettingsManager] Слот {index} или его iconImage равны null!");
            return;
        }

        if (allSlots[index].iconImage.sprite != null && mainMenuBackground != null)
        {
            mainMenuBackground.sprite = allSlots[index].iconImage.sprite;
            Debug.Log($"[SettingsManager] Фон применён: слот {index}");
        }
    }

    private void MoveOutline(int index)
    {
        if (selectionOutline == null)
        {
            Debug.LogWarning("[SettingsManager] Selection Outline не назначен!");
            return;
        }

        if (index < 0 || index >= allSlots.Length || allSlots[index] == null)
        {
            Debug.LogError($"[SettingsManager] Некорректный индекс для outline: {index}");
            return;
        }

        _outlineTargetPosition = allSlots[index].transform.position;

        if (!useSmoothing)
        {
            selectionOutline.position = _outlineTargetPosition;
        }
    }

    // === ПУБЛИЧНЫЕ УТИЛИТЫ ===

    public void ResetToFirstPreset()
    {
        if (allSlots.Length > 0 && allSlots[0] != null)
        {
            OnSlotSelected(allSlots[0]);
            Debug.Log("[SettingsManager] Сброс на первый preset");
        }
    }

    public int GetSelectedSlotIndex()
    {
        return PlayerPrefs.GetInt(PREF_SELECTED_INDEX, 0);
    }

    public bool IsCustomSlotSelected()
    {
        return PlayerPrefs.GetInt(PREF_IS_CUSTOM_MODE, 0) == 1;
    }

    public void ClearAllCustomSlots()
    {
        for (int i = 0; i < allSlots.Length; i++)
        {
            if (allSlots[i] != null && allSlots[i].isCustom)
            {
                DeleteCustomImage(allSlots[i]);
            }
        }

        Debug.Log("[SettingsManager] Все custom слоты очищены");
    }
}