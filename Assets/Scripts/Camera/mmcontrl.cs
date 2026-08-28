using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Контроллер кнопок главного меню.
/// Все onClick кнопок должны вести сюда, а не напрямую в SceneManager.
/// Это позволяет сначала проиграть звук и затемнение, а потом выполнить действие.
///
/// НАСТРОЙКА В UNITY:
///  1) Повесь на любой GameObject в сцене меню.
///  2) Назначь MainMenuCamera.
///  3) На каждой кнопке в OnClick назначь соответствующий метод:
///     - Кнопка "Играть"  → OnPlayButton()
///     - Кнопка "Выйти"   → OnQuitButton()
///     - Кнопка "Настройки" → SettingsTabs.OpenSettings() (напрямую)
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private MainMenuCamera menuCamera;
    [SerializeField] private string gameSceneName = "Game";

    private void Awake()
    {
        if (menuCamera == null)
            menuCamera = FindAnyObjectByType<MainMenuCamera>();

        // Плавно осветляем при входе в меню
        menuCamera?.FadeIn();
    }

    public void OnPlayButton()
    {
        menuCamera?.OnMenuButtonClick(() =>
        {
            SceneManager.LoadScene(gameSceneName);
        });
    }

    public void OnQuitButton()
    {
        menuCamera?.OnMenuButtonClick(() =>
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        });
    }

    public void OnLinkButton(string url)
    {
        if (string.IsNullOrEmpty(url)) return;
        menuCamera?.OnMenuButtonClick(() =>
        {
            Application.OpenURL(url);
        });
    }
}