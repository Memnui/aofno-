using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

// Запоминает реплики последних диалогов и открывает имена NPC,
// если они встретились в тексте.
public static class DialogueNameRevealer
{
    [Tooltip("Сколько последних диалогов помнить")]
    private const int MaxRememberedDialogues = 10;

    private static readonly Queue<string> _history = new Queue<string>();
    private static readonly Dictionary<string, Regex> _regexCache = new Dictionary<string, Regex>();

    // Вызывается, когда диалог закончился
    public static void RememberDialogue(IEnumerable<string> lines)
    {
        string text = string.Join("\n", lines);
        if (string.IsNullOrWhiteSpace(text)) return;

        _history.Enqueue(text);
        while (_history.Count > MaxRememberedDialogues)
            _history.Dequeue();
    }

    // Проверяет все скрытые имена по всей истории последних диалогов
    // speaker — NPC, с которым только что говорили. Его имя не открываем автоматически.
    public static void ProcessHistory(NPCProfile speaker, bool debugLogs)
    {
        foreach (NPCProfile npc in new List<NPCProfile>(NPCProfile.All))
        {
            if (npc == speaker) continue;

            NPCProfile.Fact nameFact = FindFact(npc, "name");
            if (nameFact == null || nameFact.known || string.IsNullOrWhiteSpace(nameFact.value))
                continue;

            Regex regex = GetNameRegex(nameFact.value.Trim());

            foreach (string text in _history)
            {
                if (!regex.IsMatch(text)) continue;

                npc.Reveal("name");

                if (debugLogs)
                    Debug.Log($"[NameRevealer] Имя '{nameFact.value}' найдено в диалоге, открыто у '{npc.NpcId}'");

                break;
            }
        }
    }

    private static NPCProfile.Fact FindFact(NPCProfile npc, string key)
    {
        foreach (var fact in npc.Facts)
            if (fact.key == key) return fact;
        return null;
    }

    // Ищет имя как отдельное слово, допуская падежные окончания (Борис, Бориса, Борису...)
    private static Regex GetNameRegex(string name)
    {
        if (_regexCache.TryGetValue(name, out Regex cached))
            return cached;

        string pattern = @"(?<!\p{L})" + Regex.Escape(name) + @"\p{L}{0,3}(?!\p{L})";
        var regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        _regexCache[name] = regex;
        return regex;
    }
}