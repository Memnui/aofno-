using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuControler : MonoBehaviour
{
    public string cutsceneSceneName = "Cutscene"; // Имя сцены с фотками

    public void PlayGame()
    {
        SceneManager.LoadScene(cutsceneSceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Выход из игры");
    }
}