using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class BackgroundSlot : MonoBehaviour
{
    public int slotIndex;
    public bool isCustom;

    [Header("UI References")]
    public Image iconImage;
    public GameObject saveButton;   // Галочка
    public GameObject editButton;   // Карандаш
    public GameObject deleteButton; // Мусорка

    [Header("Default Visuals")]
    public Sprite plusSprite;

    [HideInInspector] public bool hasImageLoaded = false;
    [HideInInspector] public string tempPath; // Путь к файлу до сохранения

    private SettingsManager _manager;

    public void Init(SettingsManager manager, int index)
    {
        _manager = manager;
        slotIndex = index;

        GetComponent<Button>().onClick.RemoveAllListeners();
        GetComponent<Button>().onClick.AddListener(OnMainClick);

        if (isCustom)
        {
            if (saveButton)
            {
                saveButton.GetComponent<Button>().onClick.RemoveAllListeners();
                saveButton.GetComponent<Button>().onClick.AddListener(OnSaveClick);
            }
            if (editButton)
            {
                editButton.GetComponent<Button>().onClick.RemoveAllListeners();
                editButton.GetComponent<Button>().onClick.AddListener(OnEditClick);
            }
            if (deleteButton)
            {
                deleteButton.GetComponent<Button>().onClick.RemoveAllListeners();
                deleteButton.GetComponent<Button>().onClick.AddListener(OnDeleteClick);
            }

            // Изначально скрываем всё
            HideAllButtons();

            // Если картинки нет — ставим плюсик
            if (!hasImageLoaded && iconImage && plusSprite)
                iconImage.sprite = plusSprite;
        }
    }

    private void OnMainClick()
    {
        // Если слот пустой (и не в режиме предпросмотра) -> открываем проводник
        if (isCustom && !hasImageLoaded && string.IsNullOrEmpty(tempPath))
            _manager.OpenFileBrowser(this);
        else
            _manager.OnSlotSelected(this);
    }

    private void OnSaveClick() => _manager.ConfirmSave(this);
    private void OnEditClick() => _manager.OpenFileBrowser(this);
    private void OnDeleteClick() => _manager.DeleteCustomImage(this);

    // --- ЛОГИКА КНОПОК ---

    // 1. ПРЕДПРОСМОТР (Фото есть, но не сохранено)
    // Должны быть: СОХРАНИТЬ и УДАЛИТЬ.
    public void ShowPreviewState()
    {
        if (saveButton) saveButton.SetActive(true);
        if (deleteButton) deleteButton.SetActive(true);

        if (editButton) editButton.SetActive(false); // Изменить пока нельзя, сначала реши с этим фото
    }

    // 2. СОХРАНЕНО (Фото сохранено)
    // Должны быть: ИЗМЕНИТЬ и УДАЛИТЬ.
    public void ShowSavedState()
    {
        if (editButton) editButton.SetActive(true);
        if (deleteButton) deleteButton.SetActive(true);

        if (saveButton) saveButton.SetActive(false); // Уже сохранено
    }

    // 3. СКРЫТЬ ВСЁ
    public void HideAllButtons()
    {
        if (saveButton) saveButton.SetActive(false);
        if (editButton) editButton.SetActive(false);
        if (deleteButton) deleteButton.SetActive(false);
    }

    public void ResetToDefault()
    {
        hasImageLoaded = false;
        tempPath = "";
        if (iconImage && plusSprite) iconImage.sprite = plusSprite;
        HideAllButtons();
    }

    // Управление выделением (вызывается из Менеджера при клике на слот)
    public void SetSelected(bool isSelected)
    {
        if (!isCustom) return;

        if (isSelected)
        {
            // Если это предпросмотр (есть временный путь)
            if (!string.IsNullOrEmpty(tempPath))
            {
                ShowPreviewState();
            }
            // Если это уже сохраненная картинка
            else if (hasImageLoaded)
            {
                ShowSavedState();
            }
        }
        else
        {
            // Если сняли выделение — прячем кнопки
            HideAllButtons();
        }
    }

    public void UpdateImageVisuals()
    {
        if (!isCustom) return;
        if (!hasImageLoaded && iconImage && plusSprite) iconImage.sprite = plusSprite;
    }
}