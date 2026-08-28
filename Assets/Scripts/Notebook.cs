using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class NotebookManager : MonoBehaviour
{
    public static NotebookManager Instance { get; private set; }

    [System.Serializable]
    public class DiaryBlock
    {
        [Header("Если поспал")]
        public List<string> sleptSentences;
        [Header("Если НЕ спал")]
        public List<string> stayUpSentences;
    }

    [Header("UI элементы")]
    public GameObject notebookPanel;      // Сама панель блокнота
    public CanvasGroup notebookCanvasGroup;
    public TextMeshProUGUI contentText;
    public GameObject continuePrompt;

    [Header("Настройки")]
    public float typingSpeed = 0.04f;
    public float fadeSpeed = 5f;

    [Header("Записи по дням")]
    public List<DiaryBlock> dayBlocks;

    private bool _isTyping;

    private void Awake()
    {
        Instance = this;

        // ГАРАНТИРУЕМ, ЧТО БЛОКНОТ СКРЫТ ПРИ СТАРТЕ
        if (notebookPanel != null)
            notebookPanel.SetActive(false);

        if (notebookCanvasGroup != null)
            notebookCanvasGroup.alpha = 0;
    }

    public IEnumerator ShowBlockRoutine(int dayIndex, bool wasSleeping)
    {
        if (dayIndex < 0 || dayIndex >= dayBlocks.Count)
        {
            Debug.LogWarning("Записи для дня " + dayIndex + " не существует.");
            yield break;
        }

        // ВКЛЮЧАЕМ БЛОКНОТ
        notebookPanel.SetActive(true);
        yield return StartCoroutine(Fade(0, 1));

        DiaryBlock currentBlock = dayBlocks[dayIndex];
        List<string> sentences = wasSleeping ? currentBlock.sleptSentences : currentBlock.stayUpSentences;

        foreach (string sentence in sentences)
        {
            contentText.text = "";
            continuePrompt.SetActive(false);
            _isTyping = true;

            foreach (char c in sentence)
            {
                contentText.text += c;
                // Пропуск анимации текста на E или Пробел
                if (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    contentText.text = sentence;
                    break;
                }
                yield return new WaitForSecondsRealtime(typingSpeed);
            }

            _isTyping = false;
            continuePrompt.SetActive(true);

            // Ждем нажатия для перехода к следующей строке
            yield return new WaitForSecondsRealtime(0.2f);
            while (!Keyboard.current.eKey.wasPressedThisFrame && !Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                yield return null;
            }
        }

        // ВЫКЛЮЧАЕМ БЛОКНОТ
        yield return StartCoroutine(Fade(1, 0));
        notebookPanel.SetActive(false);
    }

    private IEnumerator Fade(float start, float end)
    {
        if (notebookCanvasGroup == null) yield break;
        float t = 0;
        while (t < 1)
        {
            t += Time.unscaledDeltaTime * fadeSpeed;
            notebookCanvasGroup.alpha = Mathf.Lerp(start, end, t);
            yield return null;
        }
        notebookCanvasGroup.alpha = end;
    }
}