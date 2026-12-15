using System;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class QuickAccessItem
{
    public string itemId;
    public int amount = 1;
    public int healAmount;
    public int ammoAmount;
}

public class QuickAccessBar : MonoBehaviour
{
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private WeaponController weapon;
    [SerializeField] private QuickAccessItem[] slots = new QuickAccessItem[6];
    [SerializeField] private UnityEvent<int,string> onSlotUsed;

    public void ConfigureDefaultSlots()
    {
        if (slots == null || slots.Length < 6) Array.Resize(ref slots, 6);
        SetSlot(0, "bandage", 1, 25, 0);
        SetSlot(1, "medkit", 1, 60, 0);
        SetSlot(2, "ammo", 1, 0, 12);
    }

    private void SetSlot(int index, string id, int amount, int heal, int ammo)
    {
        if (slots[index] == null) slots[index] = new QuickAccessItem();
        slots[index].itemId = id; slots[index].amount = amount;
        slots[index].healAmount = heal; slots[index].ammoAmount = ammo;
    }

    private void Awake()
    {
        if (!inventory) inventory = GetComponent<InventorySystem>();
        if (!playerHealth) playerHealth = GetComponent<PlayerHealth>();
        if (!weapon) weapon = GetComponentInChildren<WeaponController>();
    }

    public bool AssignFromInventory(int quickSlot, int inventorySlot)
    {
        if (quickSlot < 0 || quickSlot >= slots.Length || !inventory) return false;
        InventorySlot item = inventory.GetSlot(inventorySlot);
        if (item == null || string.IsNullOrEmpty(item.itemId)) return false;
        if (slots[quickSlot] == null) slots[quickSlot] = new QuickAccessItem();
        slots[quickSlot].itemId = item.itemId;
        slots[quickSlot].amount = 1;
        onSlotUsed?.Invoke(quickSlot, "assigned");
        return true;
    }

    public bool UseSlot(int index)
    {
        if (index < 0 || index >= slots.Length || slots[index] == null || !inventory) return false;
        QuickAccessItem item = slots[index];
        if (string.IsNullOrEmpty(item.itemId) || !inventory.HasItem(item.itemId, Mathf.Max(1,item.amount))) return false;
        if (item.healAmount > 0)
        {
            if (!playerHealth || playerHealth.IsDead) return false;
            playerHealth.Heal(item.healAmount);
        }
        if (item.ammoAmount > 0)
        {
            if (!weapon) return false;
            weapon.AddReserveAmmo(item.ammoAmount);
        }
        if (item.healAmount <= 0 && item.ammoAmount <= 0) return false;
        inventory.RemoveItem(item.itemId, Mathf.Max(1,item.amount));
        onSlotUsed?.Invoke(index, item.itemId);
        return true;
    }

    public string GetSlotItemId(int index) =>
        index >= 0 && index < slots.Length && slots[index] != null ? slots[index].itemId : "";
}
