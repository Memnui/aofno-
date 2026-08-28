using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class LoadingManager : MonoBehaviour
{
    [Header("Настройки Анимации")]
    public Image targetImage;       // Сюда перетащить Image, где будет анимация
    public Sprite[] animationFrames; // Сюда перетащить все 30 спрайтов
    [Tooltip("Время показа одного кадра в секундах")]
    public float frameRate = 0.05f; // Скорость анимации (меньше = быстрее)

    [Header("Настройки Сцены")]
    public string sceneToLoad = "GameScene"; // Имя сцены с вашей игрой
    public float minLoadingTime = 2.0f; // Минимальное время загрузки (чтобы успеть посмотреть анимацию)

    void Start()
    {
        // Запускаем асинхронную загрузку
        StartCoroutine(LoadGameAsync());
    }

    void Update()
    {
        // Логика анимации
        if (animationFrames.Length > 0 && targetImage != null)
        {
            // Вычисляем индекс кадра на основе времени
            int index = (int)(Time.time / frameRate) % animationFrames.Length;
            targetImage.sprite = animationFrames[index];
            // Чтобы сохранить пропорции спрайта, можно добавить:
            // targetImage.SetNativeSize(); 
        }
    }

    IEnumerator LoadGameAsync()
    {
        // Начинаем загрузку сцены, но не переходим сразу
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneToLoad);
        operation.allowSceneActivation = false;

        float timer = 0f;

        // Пока загрузка не завершена ИЛИ не прошло минимальное время
        while (!operation.isDone)
        {
            timer += Time.deltaTime;

            // Прогресс загрузки идет от 0 до 0.9
            if (operation.progress >= 0.9f)
            {
                // Если загрузка завершена и прошло минимальное время - переходим
                if (timer >= minLoadingTime)
                {
                    operation.allowSceneActivation = true;
                }
            }

            yield return null;
        }
    }
}