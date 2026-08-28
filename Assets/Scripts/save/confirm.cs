using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Универсальная панель подтверждения "Да/Нет". Используется и для удаления
/// сохранения, и для выхода из игры, и для любых других опасных действий —
/// просто вызывай Show(текст, callback) откуда угодно.
///
/// НАСТРОЙКА В UNITY:
///  1) Создай Panel на Canvas (поверх всего остального — последним в иерархии
///     или через отдельный Canvas с высоким Sort Order), назови "ConfirmationDialog".
///  2) Внутри — текст вопроса (TextMeshProUGUI) и две кнопки "Да"/"Нет".
///  3) Повесь этот скрипт на панель, назначь ссылки, в старте панель должна
///     быть выключена (SetActive(false)).
///  4) Это единственный экземпляр на сцене — используется как синглтон,
///     чтобы вызывать ConfirmationDialog.Instance.Show(...) откуда угодно
///     без необходимости тянуть ссылку через инспектор в каждый скрипт.
/// </summary>
public class ConfirmationDialog : MonoBehaviour
{
    public static ConfirmationDialog Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    private System.Action _onConfirm;
    private System.Action _onCancel;

    private void Awake()
    {
        Instance = this;

        if (yesButton != null)
        {
            yesButton.onClick.RemoveAllListeners();
            yesButton.onClick.AddListener(OnYesClicked);
        }

        if (noButton != null)
        {
            noButton.onClick.RemoveAllListeners();
            noButton.onClick.AddListener(OnNoClicked);
        }

        if (panelRoot != null) panelRoot.SetActive(false);
    }

    /// <summary>
    /// Показывает панель с вопросом. onConfirm вызывается при нажатии "Да",
    /// onCancel (необязательно) — при нажатии "Нет" или закрытии без подтверждения.
    /// </summary>
    public void Show(string message, System.Action onConfirm, System.Action onCancel = null)
    {
        _onConfirm = onConfirm;
        _onCancel = onCancel;

        if (messageText != null) messageText.text = message;
        if (panelRoot != null) panelRoot.SetActive(true);
    }

    private void OnYesClicked()
    {
        Hide();
        _onConfirm?.Invoke();
        ClearCallbacks();
    }

    private void OnNoClicked()
    {
        Hide();
        _onCancel?.Invoke();
        ClearCallbacks();
    }

    private void ClearCallbacks()
    {
        _onConfirm = null;
        _onCancel = null;
    }

    private void Hide()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }
}