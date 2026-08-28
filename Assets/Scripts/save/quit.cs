using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Кнопка "Выйти из игры" с подтверждением. Использует тот же
/// ConfirmationDialog, что и удаление сохранений.
///
/// НАСТРОЙКА В UNITY: повесь на объект с кнопкой "Выйти", назначь Quit Button.
/// </summary>
public class QuitGameButton : MonoBehaviour
{
    [SerializeField] private Button quitButton;
    [SerializeField] private string confirmMessage = "Точно хотите выйти из игры?";

    private void Awake()
    {
        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(RequestQuit);
        }
    }

    public void RequestQuit()
    {
        if (ConfirmationDialog.Instance != null)
        {
            ConfirmationDialog.Instance.Show(confirmMessage, onConfirm: DoQuit);
        }
        else
        {
            DoQuit();
        }
    }

    private void DoQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}