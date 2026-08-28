using UnityEngine;
using System.Collections;

public class StoryManager : MonoBehaviour
{
    public static StoryManager Instance { get; private set; }

    [Header("Настройки времени")]
    public int thoughtsHour = 22;       // Час для мыслей "Пора спать"
    public int stayUpNotebookHour = 5; // Час для блокнота, если не спал

    [Header("Цепочка мыслей (Dialogue Chain)")]
    public DialogueChain nightThoughtsChain; // Твой ассет с мыслями игрока

    // Флаги, чтобы события не срабатывали каждую секунду внутри одного часа
    private bool _thoughtsShownToday = false;
    private bool _stayedUpShownToday = false;
    private int _lastProcessedDay = -1;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Update()
    {
        if (DayNightSystem.Instance == null) return;

        int currentHour = DayNightSystem.Instance.Hours;
        int currentDay = DayNightSystem.Instance.DaysCount;

        // Сброс флагов при наступлении нового дня (например, в 12:00 дня)
        if (currentDay != _lastProcessedDay && currentHour == 12)
        {
            _thoughtsShownToday = false;
            _stayedUpShownToday = false;
            _lastProcessedDay = currentDay;
        }

        // 1. ПРОВЕРКА 22:00 (Мысли игрока)
        if (currentHour == thoughtsHour && !_thoughtsShownToday)
        {
            // Проверяем, не находится ли игрок уже в диалоге или во сне
            if (!DialogueManager.Instance.dialoguePanel.activeInHierarchy)
            {
                _thoughtsShownToday = true;
                Debug.Log("[StoryManager] 22:00 - Запуск мыслей игрока.");
                DialogueManager.Instance.StartPlayerThought(nightThoughtsChain);
            }
        }

        // 2. ПРОВЕРКА 05:00 (Блокнот бессонницы)
        if (currentHour == stayUpNotebookHour && !_stayedUpShownToday)
        {
            _stayedUpShownToday = true;
            Debug.Log("[StoryManager] 05:00 - Игрок не спал. Запуск блокнота.");
            StartCoroutine(ForcedNotebookRoutine());
        }
    }

    private IEnumerator ForcedNotebookRoutine()
    {
        // 1. Блокируем игрока
        Player p = Object.FindFirstObjectByType<Player>();
        if (p != null) p.StartDialogueState();

        // 2. Показываем блокнот (wasSleeping = false)
        if (NotebookManager.Instance != null)
        {
            // Передаем индекс дня (текущий день - 1)
            int dayIndex = DayNightSystem.Instance.DaysCount - 1;
            yield return StartCoroutine(NotebookManager.Instance.ShowBlockRoutine(dayIndex, false));
        }

        // 3. После закрытия блокнота наступает новый день (т.к. уже 5 утра)
        // Если твоя система времени сама увеличивает DaysCount в 00:00, 
        // то здесь ничего делать не нужно. 
        // Но если ты хочешь, чтобы день менялся именно в 5 утра — раскомментируй:
        // DayNightSystem.Instance.AddSeconds(1); 

        // 4. Разблокируем игрока
        if (p != null) p.EndDialogueState();
    }
}