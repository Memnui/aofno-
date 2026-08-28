using UnityEngine;

[CreateAssetMenu(menuName = "Dialogue/Dialogue Chain")]
public class DialogueChain : ScriptableObject
{
    [System.Serializable]
    public class DialogueEntry // Одна строка диалога
    {
        public bool isNpc = true; // Кто говорит: NPC (true) или Игрок (false)
        [TextArea(3, 10)]
        public string line;
    }

    [System.Serializable]
    public class Choice
    {
        public string choiceText;
        public DialogueChain nextChain;
        public DialogueEntry[] resultConversation; // Реакция на выбор (тоже может быть смешанной)
    }

    [System.Serializable]
    public class DialogueStage
    {
        [Header("Последовательность реплик")]
        public DialogueEntry[] conversation; // Смешанный список реплик в любом порядке

        public bool isLastDialogue;
        public bool canRepeat;
        public Choice[] choices;
    }

    [Header("Персонажи")]
    public string chainId;
    public string npcName;
    public Sprite npcPortrait;
    public Sprite playerPortrait;

    [Header("Этапы")]
    public DialogueStage[] stages;

    [Header("Финальный разговор (повтор)")]
    public DialogueEntry[] finalConversation;
}