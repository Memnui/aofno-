using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("UI References (могут быть вне панели)")]
    public GameObject dialoguePanel;
    public CanvasGroup dialoguePanelCanvasGroup;
    public TextMeshProUGUI npcNameText;
    public Image npcPortraitImage;
    public TextMeshProUGUI dialogueText;
    public GameObject continueIndicator;

    [Header("Choice UI")]
    public GameObject choicePanel;
    public CanvasGroup choiceCanvasGroup;
    public Button[] choiceButtons;
    private TextMeshProUGUI[] _buttonTexts;

    [Header("Деформация панели при выборе (Top/Bottom)")]
    public RectTransform dialoguePanelRect;
    public float normalTop = 0f;
    public float normalBottom = 100f;
    public float choiceTop = 0f;
    public float choiceBottom = 200f;
    public float resizeSpeed = 5f;

    [Header("Анимация появления/исчезновения")]
    public float fadeSpeed = 5f;

    [Header("Settings")]
    public float textSpeed = 0.04f;
    public float inputCooldown = 0.2f;
    public float closeDelay = 0.3f; // Задержка перед возможностью открыть диалог снова

    private DialogueChain _currentChain;
    private NPCDialogue _currentNPC;
    private int _entryIndex;
    private bool _isTyping;
    private string _fullCurrentLine;
    private bool _waitingForChoice;
    private bool _isChoiceActive = false;

    private bool _isShowingResult;
    private DialogueChain.DialogueEntry[] _resultLines;
    private DialogueChain _pendingNextChain;
    private Coroutine _typingCoroutine;

    private float _lastInputTime = 0f;
    private bool _isClosing = false; // Флаг: диалог закрывается

    private void Awake()
    {
        Instance = this;

        if (choiceButtons != null)
        {
            _buttonTexts = new TextMeshProUGUI[choiceButtons.Length];
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                if (choiceButtons[i] != null)
                {
                    _buttonTexts[i] = choiceButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                    choiceButtons[i].gameObject.SetActive(false);
                }
            }
        }

        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (dialoguePanelCanvasGroup != null) dialoguePanelCanvasGroup.alpha = 0f;
    }

    // Метод для проверки извне (для NPC)
    public bool IsClosing()
    {
        return _isClosing;
    }

    private void Update()
    {
        if (dialoguePanel == null || !dialoguePanel.activeInHierarchy || _waitingForChoice) return;

        if (Time.time - _lastInputTime < inputCooldown) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E))
        {
            _lastInputTime = Time.time;

            if (_isTyping)
                CompleteTyping();
            else
                DisplayNextLine();
        }
    }

    public void StartDialogue(DialogueChain chain, NPCDialogue npc)
    {
        // БЛОКИРОВКА: Если диалог закрывается, игнорируем
        if (_isClosing) return;

        _currentNPC = npc;
        _currentChain = chain;
        _entryIndex = 0;
        _waitingForChoice = false;
        _isShowingResult = false;
        _isTyping = false;
        _isChoiceActive = false;

        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        if (choicePanel != null) choicePanel.SetActive(false);

        ShowUIElements(true);

        ResetDialoguePanel();
        StartCoroutine(FadeInPanel());
        DisplayNextLine();
    }

    public void StartPlayerThought(DialogueChain chain)
    {
        // БЛОКИРОВКА
        if (_isClosing || chain == null) return;

        _currentNPC = null;
        _currentChain = chain;
        _entryIndex = 0;
        _waitingForChoice = false;
        _isShowingResult = false;
        _isChoiceActive = false;

        Player p = Object.FindFirstObjectByType<Player>();
        if (p != null) p.StartDialogueState();

        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        if (npcNameText != null) npcNameText.text = "Мысли";
        if (npcPortraitImage != null) npcPortraitImage.sprite = chain.playerPortrait;

        ShowUIElements(true);

        ResetDialoguePanel();
        StartCoroutine(FadeInPanel());
        DisplayNextLine();
    }

    private void ShowUIElements(bool show)
    {
        if (npcNameText != null) npcNameText.gameObject.SetActive(show);
        if (npcPortraitImage != null) npcPortraitImage.gameObject.SetActive(show);
        if (dialogueText != null) dialogueText.gameObject.SetActive(show);
        if (continueIndicator != null) continueIndicator.SetActive(false);
    }

    private void ResetDialoguePanel()
    {
        if (dialoguePanelRect != null)
        {
            dialoguePanelRect.offsetMax = new Vector2(dialoguePanelRect.offsetMax.x, -normalTop);
            dialoguePanelRect.offsetMin = new Vector2(dialoguePanelRect.offsetMin.x, normalBottom);
        }
    }

    private IEnumerator FadeInPanel()
    {
        if (dialoguePanelCanvasGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed += Time.unscaledDeltaTime * fadeSpeed;
            dialoguePanelCanvasGroup.alpha = Mathf.Clamp01(elapsed);
            yield return null;
        }
        dialoguePanelCanvasGroup.alpha = 1f;
    }

    private IEnumerator FadeOutPanel()
    {
        if (dialoguePanelCanvasGroup == null) yield break;

        float elapsed = 1f;
        while (elapsed > 0f)
        {
            elapsed -= Time.unscaledDeltaTime * fadeSpeed;
            dialoguePanelCanvasGroup.alpha = Mathf.Clamp01(elapsed);
            yield return null;
        }
        dialoguePanelCanvasGroup.alpha = 0f;
    }

    private void DisplayNextLine()
    {
        DialogueChain.DialogueEntry[] currentConversation;

        if (_isShowingResult)
        {
            currentConversation = _resultLines;
        }
        else
        {
            if (_currentNPC != null)
            {
                DialogueChain.DialogueStage stage = _currentNPC.GetCurrentStage();
                currentConversation = (stage != null) ? stage.conversation : _currentChain.finalConversation;
            }
            else currentConversation = _currentChain.stages[0].conversation;
        }

        if (currentConversation == null || _entryIndex >= currentConversation.Length)
        {
            HandleConversationEnd();
            return;
        }

        DialogueChain.DialogueEntry currentEntry = currentConversation[_entryIndex];
        _fullCurrentLine = currentEntry.line;
        UpdateSpeakerVisuals(currentEntry.isNpc);

        if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
        _typingCoroutine = StartCoroutine(TypeLine(_fullCurrentLine));

        _entryIndex++;
    }

    private IEnumerator TypeLine(string line)
    {
        _isTyping = true;
        if (dialogueText != null) dialogueText.text = "";
        if (continueIndicator != null) continueIndicator.SetActive(false);

        foreach (char c in line)
        {
            if (dialogueText != null) dialogueText.text += c;
            yield return new WaitForSeconds(textSpeed);
        }

        _isTyping = false;
        if (continueIndicator != null) continueIndicator.SetActive(true);
    }

    private void CompleteTyping()
    {
        if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
        if (dialogueText != null) dialogueText.text = _fullCurrentLine;
        _isTyping = false;
        if (continueIndicator != null) continueIndicator.SetActive(true);
    }

    private void HandleConversationEnd()
    {
        if (_isShowingResult)
        {
            _isShowingResult = false;
            if (_pendingNextChain != null && _currentNPC != null)
            {
                _currentNPC.ChangeDialogueChain(_pendingNextChain);
                _pendingNextChain = null;
            }
            EndDialogue();
            return;
        }

        if (_currentNPC == null) { EndDialogue(); return; }

        DialogueChain.DialogueStage stage = _currentNPC.GetCurrentStage();
        if (stage != null && stage.choices != null && stage.choices.Length > 0)
        {
            ShowChoices(stage.choices);
        }
        else
        {
            EndDialogue();
        }
    }

    private void ShowChoices(DialogueChain.Choice[] choices)
    {
        _waitingForChoice = true;
        _isChoiceActive = true;

        StartCoroutine(AnimateDialoguePanel(choiceTop, choiceBottom));

        if (choicePanel != null) choicePanel.SetActive(true);
        if (continueIndicator != null) continueIndicator.SetActive(false);

        for (int i = 0; i < choiceButtons.Length; i++)
        {
            if (i < choices.Length)
            {
                choiceButtons[i].gameObject.SetActive(true);
                if (_buttonTexts[i] != null) _buttonTexts[i].text = choices[i].choiceText;

                int index = i;
                choiceButtons[i].onClick.RemoveAllListeners();
                choiceButtons[i].onClick.AddListener(() => OnChoiceSelected(choices[index]));
            }
            else
            {
                choiceButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private void OnChoiceSelected(DialogueChain.Choice choice)
    {
        _waitingForChoice = false;
        _isChoiceActive = false;

        StartCoroutine(AnimateDialoguePanel(normalTop, normalBottom));

        if (choicePanel != null) choicePanel.SetActive(false);

        if (choice.resultConversation != null && choice.resultConversation.Length > 0)
        {
            _isShowingResult = true;
            _resultLines = choice.resultConversation;
            _entryIndex = 0;
            _pendingNextChain = choice.nextChain;
            DisplayNextLine();
        }
        else if (choice.nextChain != null)
        {
            if (_currentNPC != null) _currentNPC.ChangeDialogueChain(choice.nextChain);
            EndDialogue();
        }
        else
        {
            EndDialogue();
        }
    }

    private IEnumerator AnimateDialoguePanel(float targetTop, float targetBottom)
    {
        if (dialoguePanelRect == null) yield break;

        float startTop = -dialoguePanelRect.offsetMax.y;
        float startBottom = dialoguePanelRect.offsetMin.y;

        float elapsed = 0f;
        float duration = 1f / resizeSpeed;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0, 1, elapsed / duration);

            float newTop = Mathf.Lerp(startTop, targetTop, t);
            float newBottom = Mathf.Lerp(startBottom, targetBottom, t);

            dialoguePanelRect.offsetMax = new Vector2(dialoguePanelRect.offsetMax.x, -newTop);
            dialoguePanelRect.offsetMin = new Vector2(dialoguePanelRect.offsetMin.x, newBottom);

            yield return null;
        }

        dialoguePanelRect.offsetMax = new Vector2(dialoguePanelRect.offsetMax.x, -targetTop);
        dialoguePanelRect.offsetMin = new Vector2(dialoguePanelRect.offsetMin.x, targetBottom);
    }

    public void EndDialogue()
    {
        StartCoroutine(EndDialogueRoutine());
    }

    private IEnumerator EndDialogueRoutine()
    {
        _isClosing = true; // БЛОКИРУЕМ НОВЫЕ ДИАЛОГИ

        yield return StartCoroutine(FadeOutPanel());

        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        ShowUIElements(false);

        if (_currentNPC != null) _currentNPC.EndDialogue();
        else
        {
            Player p = Object.FindFirstObjectByType<Player>();
            if (p != null) p.EndDialogueState();
        }
        _isShowingResult = false;
        _entryIndex = 0;
        _isChoiceActive = false;

        ResetDialoguePanel();

        // ЗАДЕРЖКА перед разблокировкой
        yield return new WaitForSecondsRealtime(closeDelay);

        _isClosing = false; // РАЗБЛОКИРУЕМ
    }

    private void UpdateSpeakerVisuals(bool isNpc)
    {
        if (_currentNPC != null) _currentNPC.SetCameraFocus(isNpc);
        if (npcPortraitImage != null) npcPortraitImage.sprite = isNpc ? _currentChain.npcPortrait : _currentChain.playerPortrait;
        if (npcNameText != null && _currentNPC != null) npcNameText.text = isNpc ? _currentChain.npcName : "Я";
    }
}