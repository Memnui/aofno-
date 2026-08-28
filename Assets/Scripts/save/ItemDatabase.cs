using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Реестр всех ItemData в игре. Нужен, чтобы при загрузке сохранения найти
/// настоящий ассет предмета по его itemId (ScriptableObject нельзя напрямую
/// сохранить в JSON — сохраняется только строка-идентификатор).
///
/// НАСТРОЙКА В UNITY:
///  1) Assets → Create → Inventory → Item Database — создай один такой ассет.
///  2) В поле All Items перетащи ВСЕ ItemData-ассеты, которые есть в игре
///     (все виды еды, инструментов, кассет и т.д.).
///  3) Назначь этот ассет в поле Item Database на компоненте SaveLoadManager.
///
/// Важно: у каждого ItemData обязательно должен быть заполнен уникальный itemId,
/// иначе поиск при загрузке не сработает.
/// </summary>
[CreateAssetMenu(menuName = "Inventory/Item Database")]
public class ItemDatabase : ScriptableObject
{
    public List<ItemData> allItems = new List<ItemData>();

    private Dictionary<string, ItemData> _lookup;

    public ItemData GetById(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;

        if (_lookup == null)
            BuildLookup();

        return _lookup.TryGetValue(id, out var result) ? result : null;
    }

    private void BuildLookup()
    {
        _lookup = new Dictionary<string, ItemData>();
        foreach (var item in allItems)
        {
            if (item == null || string.IsNullOrEmpty(item.itemId)) continue;

            if (_lookup.ContainsKey(item.itemId))
            {
                Debug.LogWarning($"[ItemDatabase] Дублирующийся itemId '{item.itemId}' у предметов " +
                                  $"'{_lookup[item.itemId].name}' и '{item.name}' — используется первый.");
                continue;
            }

            _lookup[item.itemId] = item;
        }
    }
}