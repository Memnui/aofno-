using UnityEngine;

[System.Serializable]
public class DialogueLine
{
    [Header("Settings for this line")]
    public string characterName;
    public Sprite portrait;
    [TextArea(3, 10)]
    public string text;

    [Header("Камера")]
    public CameraFocus cameraFocus = CameraFocus.NPC;

    [Header("Choices (оставь пустым если нет выбора)")]
    public DialogueChoice[] choices;

    public bool HasChoices => choices != null && choices.Length > 0;
}

public enum CameraFocus
{
    NPC,
    Player
}

[System.Serializable]
public class DialogueChoice
{
    [TextArea(1, 2)]
    public string choiceText;

    [Header("Диалог после этого выбора")]
    public DialogueLine[] nextLines;

    [Header("Игровые последствия")]
    public string consequenceId;
}