using System;
using System.Collections.Generic;
using UnityEngine;

public class NPCProfile : MonoBehaviour
{
    public static readonly List<NPCProfile> All = new List<NPCProfile>();

    [System.Serializable]
    public class Fact
    {
        public string key;
        public string label;
        public string value;
        public bool known;

        [System.NonSerialized] public bool highlighted; // открыт в диалоге, выделяется жирным
    }

    [Header("Идентификация")]
    [SerializeField] private string npcId = "npc_id";
    [SerializeField] private List<Fact> facts = new List<Fact>();

    [Header("Источники информации (диалоги)")]
    [Tooltip("Диалоги, где упоминается этот NPC. Заполняется кнопкой в инспекторе или вручную.")]
    [SerializeField] private List<DialogueChain> linkedDialogues = new List<DialogueChain>();

    [Tooltip("Заполняется автоматически. Только для просмотра.")]
    [SerializeField] private List<string> foundReveals = new List<string>();

    [Header("Отладка")]
    [Tooltip("Писать в Console, когда факт открывается или не находится.")]
    [SerializeField] private bool debugLogs = true;

    public event Action<NPCProfile, string> FactRevealed;

    public string NpcId => npcId;
    public IReadOnlyList<Fact> Facts => facts;
    public IReadOnlyList<DialogueChain> LinkedDialogues => linkedDialogues;

    private void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    public static NPCProfile FindById(string id)
    {
        return All.Find(n => n.npcId == id);
    }

    public bool Reveal(string key)
    {
        Fact fact = facts.Find(f => f.key == key);

        if (debugLogs)
        {
            string state = fact == null ? "НЕ НАЙДЕН (проверьте Key)"
                         : fact.known ? "уже открыт"
                         : "открываю";
            Debug.Log($"[NPCProfile] Reveal '{key}' у '{npcId}': {state}");
        }

        if (fact == null || fact.known) return false;

        fact.known = true;
        fact.highlighted = true;
        FactRevealed?.Invoke(this, key);
        return true;
    }

    public bool IsKnown(string key)
    {
        Fact fact = facts.Find(f => f.key == key);
        return fact != null && fact.known;
    }

    public void ClearHighlights()
    {
        foreach (var fact in facts)
            fact.highlighted = false;
    }

    // Используется редактором, чтобы записать найденные диалоги
    public void SetLinkedDialogues(List<DialogueChain> chains)
    {
        linkedDialogues = new List<DialogueChain>(chains);
    }

    // Перебирает все реплики диалога: стадии, выборы и финальный диалог
    public static IEnumerable<DialogueChain.DialogueEntry> GetAllEntries(DialogueChain chain)
    {
        if (chain == null) yield break;

        if (chain.stages != null)
        {
            foreach (var stage in chain.stages)
            {
                if (stage == null) continue;

                if (stage.conversation != null)
                    foreach (var entry in stage.conversation)
                        if (entry != null) yield return entry;

                if (stage.choices != null)
                {
                    foreach (var choice in stage.choices)
                    {
                        if (choice == null || choice.resultConversation == null) continue;
                        foreach (var entry in choice.resultConversation)
                            if (entry != null) yield return entry;
                    }
                }
            }
        }

        if (chain.finalConversation != null)
            foreach (var entry in chain.finalConversation)
                if (entry != null) yield return entry;
    }

    // Правый клик по компоненту → "Найти факты в связанных диалогах"
    [ContextMenu("Найти факты в связанных диалогах")]
    public void ScanLinkedDialogues()
    {
        foundReveals.Clear();

        foreach (var chain in linkedDialogues)
        {
            if (chain == null) continue;

            foreach (var entry in GetAllEntries(chain))
            {
                if (entry.reveals == null) continue;

                foreach (var reveal in entry.reveals)
                {
                    if (reveal.npcId != npcId) continue;

                    bool exists = facts.Exists(f => f.key == reveal.factKey);
                    string status = exists ? "" : "  [ОШИБКА: такого ключа нет в Facts]";
                    foundReveals.Add($"{chain.name}: открывает '{reveal.factKey}'{status}");
                }
            }
        }

        Debug.Log($"[NPCProfile] '{npcId}': найдено открытий фактов: {foundReveals.Count}");
    }
}