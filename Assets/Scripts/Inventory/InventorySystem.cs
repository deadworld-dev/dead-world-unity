using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class InventoryItemDefinition
{
    public string id;
    public string displayName;
    [Min(1)] public int maxStack = 20;
}

[Serializable]
public class InventorySlot
{
    public string itemId;
    public int amount;
}

/// <summary>
/// Lightweight slot inventory. Configure item definitions in the Inspector.
/// UI can subscribe to OnInventoryChanged and call AddItem/RemoveItem.
/// </summary>
public class InventorySystem : MonoBehaviour
{
    [Serializable] public class InventoryChangedEvent : UnityEvent { }

    [Header("Inventory")]
    [SerializeField, Min(1)] private int slotCount = 24;
    [SerializeField] private List<InventoryItemDefinition> itemDefinitions =
        new List<InventoryItemDefinition>();
    [SerializeField] private InventoryChangedEvent onInventoryChanged;

    private readonly List<InventorySlot> slots = new List<InventorySlot>();
    private Dictionary<string, InventoryItemDefinition> definitions;

    public int SlotCount => slots.Count;
    public InventoryChangedEvent OnInventoryChanged => onInventoryChanged;

    private void Awake()
    {
        BuildDefinitionLookup();
        EnsureSlots();
        NotifyChanged();
    }

    private void OnValidate()
    {
        slotCount = Mathf.Max(1, slotCount);
    }

    public void ConfigureDefaultItems()
    {
        if (itemDefinitions.Count == 0)
        {
            AddDefinition("scrap", "Металлолом", 30); AddDefinition("cloth", "Ткань", 20);
            AddDefinition("wood", "Доски", 30); AddDefinition("metal", "Металл", 20);
            AddDefinition("alcohol", "Спирт", 10); AddDefinition("bandage", "Бинт", 10);
            AddDefinition("medkit", "Аптечка", 5); AddDefinition("ammo", "Патроны", 60);
            AddDefinition("wooden_club", "Деревянная дубинка", 1);
            AddDefinition("helmet_basic", "Простой шлем", 1); AddDefinition("vest_basic", "Самодельный жилет", 1);
            AddDefinition("pants_basic", "Защитные штаны", 1); AddDefinition("rifle_basic", "Винтовка", 1);
            AddDefinition("pistol_basic", "Пистолет", 1); AddDefinition("bat_basic", "Бита", 1);
        }
        BuildDefinitionLookup();
    }

    private void AddDefinition(string id, string label, int stack)
    {
        itemDefinitions.Add(new InventoryItemDefinition { id = id, displayName = label, maxStack = stack });
    }

    private void BuildDefinitionLookup()
    {
        definitions = new Dictionary<string, InventoryItemDefinition>();
        foreach (InventoryItemDefinition definition in itemDefinitions)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.id)) continue;
            definitions[definition.id] = definition;
        }
    }

    private void EnsureSlots()
    {
        while (slots.Count < slotCount) slots.Add(new InventorySlot());
        while (slots.Count > slotCount) slots.RemoveAt(slots.Count - 1);
    }

    public bool HasItem(string itemId, int amount)
    {
        return GetItemCount(itemId) >= amount;
    }

    public int GetItemCount(string itemId)
    {
        int total = 0;
        foreach (InventorySlot slot in slots)
            if (slot.itemId == itemId) total += slot.amount;
        return total;
    }

    public bool AddItem(string itemId, int amount)
    {
        if (string.IsNullOrWhiteSpace(itemId) || amount <= 0) return false;
        InventoryItemDefinition definition = FindDefinition(itemId);
        if (definition == null)
        {
            Debug.LogWarning("Inventory: item id is not defined: " + itemId, this);
            return false;
        }

        int maxStack = Mathf.Max(1, definition.maxStack);
        int capacity = 0;
        foreach (InventorySlot existing in slots)
        {
            if (existing.itemId == itemId) capacity += Mathf.Max(0, maxStack - existing.amount);
            else if (string.IsNullOrEmpty(existing.itemId)) capacity += maxStack;
        }
        if (capacity < amount) return false;
        int remaining = amount;

        // Fill existing stacks first.
        foreach (InventorySlot slot in slots)
        {
            if (slot.itemId != itemId || slot.amount >= maxStack) continue;
            int add = Mathf.Min(remaining, maxStack - slot.amount);
            slot.amount += add;
            remaining -= add;
            if (remaining <= 0) break;
        }

        // Then use empty slots.
        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            if (!string.IsNullOrEmpty(slots[i].itemId)) continue;
            int add = Mathf.Min(remaining, maxStack);
            slots[i].itemId = itemId;
            slots[i].amount = add;
            remaining -= add;
        }

        NotifyChanged();
        return remaining == 0;
    }

    public bool RemoveItem(string itemId, int amount)
    {
        if (amount <= 0 || !HasItem(itemId, amount)) return false;

        int remaining = amount;
        for (int i = slots.Count - 1; i >= 0 && remaining > 0; i--)
        {
            InventorySlot slot = slots[i];
            if (slot.itemId != itemId) continue;

            int remove = Mathf.Min(remaining, slot.amount);
            slot.amount -= remove;
            remaining -= remove;

            if (slot.amount <= 0)
            {
                slot.amount = 0;
                slot.itemId = string.Empty;
            }
        }

        NotifyChanged();
        return true;
    }

    public InventorySlot GetSlot(int index)
    {
        if (index < 0 || index >= slots.Count) return null;
        return slots[index];
    }

    public string GetItemName(string itemId)
    {
        InventoryItemDefinition definition = FindDefinition(itemId);
        return definition != null ? definition.displayName : itemId;
    }

    public int GetItemMaxStack(string itemId)
    {
        InventoryItemDefinition definition = FindDefinition(itemId);
        return definition != null ? Mathf.Max(1, definition.maxStack) : 1;
    }

    private InventoryItemDefinition FindDefinition(string itemId)
    {
        if (definitions == null) BuildDefinitionLookup();
        return definitions.TryGetValue(itemId, out InventoryItemDefinition value) ? value : null;
    }

    private void NotifyChanged()
    {
        onInventoryChanged?.Invoke();
    }
}
