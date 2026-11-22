using UnityEngine;

[CreateAssetMenu(menuName = "Dialogue/Dialogue Chain")]
public class DialogueChain : ScriptableObject
{
    [System.Serializable]
    public class DialogueFactReveal
    {
        [Tooltip("Npc Id из компонента NPCProfile, например npc_vera")]
        public string npcId;

        [Tooltip("Ключ факта, например name, age, home")]
        public string factKey;
    }

    [System.Serializable]
    public class DialogueEntry // одна реплика диалога
    {
        public bool isNpc = true; // чья реплика: NPC (true) или игрок (false)

        [TextArea(3, 10)]
        public string line;

        [Header("Открыть данные при показе этой реплики (необязательно)")]
        public DialogueFactReveal[] reveals;
    }

    [System.Serializable]
    public class Choice
    {
        public string choiceText;
        public DialogueChain nextChain;
        public DialogueEntry[] resultConversation; // реплики после выбора (если нужны)
    }

    [System.Serializable]
    public class DialogueStage
    {
        [Header("Последовательность реплик")]
        public DialogueEntry[] conversation;

        public bool isLastDialogue;
        public bool canRepeat;
        public Choice[] choices;
    }

    [Header("Настройки")]
    public string chainId;
    public string npcName;
    public Sprite npcPortrait;
    public Sprite playerPortrait;

    [Header("Стадии")]
    public DialogueStage[] stages;

    [Header("Финальный диалог (повтор)")]
    public DialogueEntry[] finalConversation;
}