using UnityEngine;
using UnityEngine.UI;

public class MainMenuPopup : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Перетащи сюда саму Панель")]
    public GameObject panelObject;

    [Tooltip("Перетащи сюда кнопку закрытия")]
    public Button closeButton;

    private void Start()
    {
        // 1. При запуске сцены всегда включаем панель
        if (panelObject != null)
        {
            panelObject.SetActive(true);
        }

        // 2. Настраиваем кнопку автоматически
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePanel);
        }
    }

    // Метод закрытия
    public void ClosePanel()
    {
        if (panelObject != null)
        {
            panelObject.SetActive(false);
        }
    }
}