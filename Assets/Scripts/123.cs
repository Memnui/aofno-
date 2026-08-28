using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.InputSystem; // Обязательно для ввода

public class AutoCutscene : MonoBehaviour
{
    [Header("UI References (Слайды)")]
    public CanvasGroup imageA_Group;
    public Image imageA;
    public CanvasGroup imageB_Group;
    public Image imageB;

    [Header("UI References (Скип)")]
    public CanvasGroup skipCanvasGroup; // Группа всей панели скипа
    public Image skipProgressBar;       // Круг, который заполняется (Image Type: Filled)

    [Header("Settings")]
    public Sprite[] slides;
    public string nextSceneName = "LoadingScene";
    public float timePerSlide = 3.0f;
    public float crossFadeDuration = 1.5f;

    [Header("Skip Settings")]
    public float holdDuration = 2.0f; // Сколько секунд держать
    public Key skipKey = Key.Space;

    private float _currentHoldTime = 0f;
    private bool _isLoading = false; // Чтобы не загрузить сцену дважды

    private void Start()
    {
        // Скрываем UI скипа при старте
        if (skipCanvasGroup) skipCanvasGroup.alpha = 0f;
        if (skipProgressBar) skipProgressBar.fillAmount = 0f;

        StartCoroutine(CutsceneRoutine());
    }

    private void Update()
    {
        if (_isLoading) return; // Если уже грузимся - ничего не делаем

        HandleSkipInput();
    }

    private void HandleSkipInput()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // Если держим кнопку
        if (keyboard[skipKey].isPressed)
        {
            // 1. Увеличиваем таймер
            _currentHoldTime += Time.deltaTime;

            // 2. Плавно показываем UI (Fade In)
            if (skipCanvasGroup)
                skipCanvasGroup.alpha = Mathf.MoveTowards(skipCanvasGroup.alpha, 1f, Time.deltaTime * 5f);
        }
        else
        {
            // Если отпустили - сбрасываем таймер
            _currentHoldTime -= Time.deltaTime * 2f; // Сбрасывается быстрее, чем набирается

            // Плавно скрываем UI (Fade Out)
            if (skipCanvasGroup)
                skipCanvasGroup.alpha = Mathf.MoveTowards(skipCanvasGroup.alpha, 0f, Time.deltaTime * 5f);
        }

        // Ограничиваем таймер от 0 до Максимума
        _currentHoldTime = Mathf.Clamp(_currentHoldTime, 0f, holdDuration);

        // 3. Обновляем кружок
        if (skipProgressBar)
        {
            skipProgressBar.fillAmount = _currentHoldTime / holdDuration;
        }

        // 4. Если заполнили полностью - СКИП
        if (_currentHoldTime >= holdDuration)
        {
            SkipCutscene();
        }
    }

    private void SkipCutscene()
    {
        _isLoading = true;
        StopAllCoroutines(); // Останавливаем слайдшоу
        SceneManager.LoadScene(nextSceneName);
    }

    // --- СТАНДАРТНАЯ ЛОГИКА СЛАЙДШОУ (Без изменений) ---
    private IEnumerator CutsceneRoutine()
    {
        SetupImage(imageA, imageA_Group);
        SetupImage(imageB, imageB_Group);

        if (slides.Length > 0)
        {
            imageA.sprite = slides[0];
            yield return StartCoroutine(Fade(imageA_Group, 0, 1, crossFadeDuration));
            yield return new WaitForSeconds(timePerSlide);
        }

        bool isB_Active = false;

        for (int i = 1; i < slides.Length; i++)
        {
            CanvasGroup activeGroup = isB_Active ? imageB_Group : imageA_Group;
            CanvasGroup nextGroup = isB_Active ? imageA_Group : imageB_Group;
            Image nextImage = isB_Active ? imageA : imageB;

            nextImage.sprite = slides[i];

            StartCoroutine(Fade(activeGroup, 1, 0, crossFadeDuration));
            yield return StartCoroutine(Fade(nextGroup, 0, 1, crossFadeDuration));

            isB_Active = !isB_Active;
            yield return new WaitForSeconds(timePerSlide);
        }

        CanvasGroup lastActiveGroup = isB_Active ? imageB_Group : imageA_Group;
        yield return StartCoroutine(Fade(lastActiveGroup, 1, 0, crossFadeDuration));

        // Если досмотрели до конца — грузим уровень
        if (!_isLoading)
        {
            _isLoading = true;
            SceneManager.LoadScene(nextSceneName);
        }
    }

    private void SetupImage(Image img, CanvasGroup group)
    {
        if (img != null) { img.gameObject.SetActive(true); img.color = Color.white; }
        if (group != null) { group.alpha = 0f; }
    }

    private IEnumerator Fade(CanvasGroup group, float start, float end, float duration)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            group.alpha = Mathf.Lerp(start, end, t);
            yield return null;
        }
        group.alpha = end;
    }
}