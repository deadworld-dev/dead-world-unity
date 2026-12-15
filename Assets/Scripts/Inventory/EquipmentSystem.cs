using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum EquipmentSlotType { Head, Body, Legs, PrimaryWeapon, SecondaryWeapon, Melee }

[Serializable]
public class EquipmentItemData
{
    public string itemId;
    public string displayName;
    public EquipmentSlotType slot;
    [Range(0f, 0.8f)] public float damageReduction;
    [Min(0.1f)] public float movementMultiplier = 1f;
    [Min(0f)] public float weaponDamageMultiplier = 1f;
    public GameObject visualPrefab;
}

[Serializable]
public class EquipmentChangedEvent : UnityEvent { }

/// <summary>Equipment slots, stat bonuses and optional visible equipment models.</summary>
public class EquipmentSystem : MonoBehaviour
{
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerMotor playerMotor;
    [SerializeField] private WeaponController weaponController;
    [SerializeField] private Transform headAnchor, bodyAnchor, legsAnchor, primaryAnchor, secondaryAnchor, meleeAnchor;
    [SerializeField] private List<EquipmentItemData> equipmentItems = new List<EquipmentItemData>();
    [SerializeField] private EquipmentChangedEvent onEquipmentChanged;

    private readonly Dictionary<EquipmentSlotType,string> equipped = new Dictionary<EquipmentSlotType,string>();
    private readonly Dictionary<EquipmentSlotType,GameObject> visuals = new Dictionary<EquipmentSlotType,GameObject>();

    public void ConfigureDefaultEquipment()
    {
        if (equipmentItems.Count > 0) return;
        equipmentItems.Add(new EquipmentItemData { itemId="helmet_basic", displayName="Простой шлем", slot=EquipmentSlotType.Head, damageReduction=.10f, movementMultiplier=1f, weaponDamageMultiplier=1f });
        equipmentItems.Add(new EquipmentItemData { itemId="vest_basic", displayName="Самодельный жилет", slot=EquipmentSlotType.Body, damageReduction=.20f, movementMultiplier=.95f, weaponDamageMultiplier=1f });
        equipmentItems.Add(new EquipmentItemData { itemId="pants_basic", displayName="Защитные штаны", slot=EquipmentSlotType.Legs, damageReduction=.05f, movementMultiplier=1f, weaponDamageMultiplier=1f });
        equipmentItems.Add(new EquipmentItemData { itemId="rifle_basic", displayName="Винтовка", slot=EquipmentSlotType.PrimaryWeapon, damageReduction=0f, movementMultiplier=1f, weaponDamageMultiplier=1.25f });
        equipmentItems.Add(new EquipmentItemData { itemId="pistol_basic", displayName="Пистолет", slot=EquipmentSlotType.SecondaryWeapon, damageReduction=0f, movementMultiplier=1f, weaponDamageMultiplier=1f });
        equipmentItems.Add(new EquipmentItemData { itemId="bat_basic", displayName="Бита", slot=EquipmentSlotType.Melee, damageReduction=0f, movementMultiplier=1f, weaponDamageMultiplier=1.1f });
    }

    private void Awake()
    {
        if (!inventory) inventory = GetComponent<InventorySystem>();
        if (!playerHealth) playerHealth = GetComponent<PlayerHealth>();
        if (!playerMotor) playerMotor = GetComponent<PlayerMotor>();
        if (!weaponController) weaponController = GetComponentInChildren<WeaponController>();
        foreach (EquipmentSlotType slot in Enum.GetValues(typeof(EquipmentSlotType))) equipped[slot] = "";
        ApplyStats();
    }

    public string GetEquippedItem(EquipmentSlotType slot) => equipped.ContainsKey(slot) ? equipped[slot] : "";

    public bool EquipFromInventory(int inventoryIndex)
    {
        if (!inventory) return false;
        InventorySlot invSlot = inventory.GetSlot(inventoryIndex);
        if (invSlot == null || string.IsNullOrEmpty(invSlot.itemId)) return false;
        EquipmentItemData data = FindData(invSlot.itemId);
        if (data == null) return false;

        string old = GetEquippedItem(data.slot);
        // Return old equipment first, so the new item is never lost if the bag is full.
        if (!string.IsNullOrEmpty(old) && !inventory.AddItem(old, 1)) return false;
        if (!inventory.RemoveItem(invSlot.itemId, 1))
        {
            if (!string.IsNullOrEmpty(old)) inventory.RemoveItem(old, 1);
            return false;
        }

        equipped[data.slot] = data.itemId;
        RebuildVisual(data.slot, data.visualPrefab);
        ApplyStats();
        onEquipmentChanged?.Invoke();
        return true;
    }

    public bool Unequip(EquipmentSlotType slot)
    {
        string id = GetEquippedItem(slot);
        if (string.IsNullOrEmpty(id) || !inventory || !inventory.AddItem(id, 1)) return false;
        equipped[slot] = "";
        RebuildVisual(slot, null);
        ApplyStats();
        onEquipmentChanged?.Invoke();
        return true;
    }

    public float GetTotalDamageReduction()
    {
        float total = 0f;
        foreach (var pair in equipped)
        {
            EquipmentItemData data = FindData(pair.Value);
            if (data != null) total += data.damageReduction;
        }
        return Mathf.Clamp(total, 0f, .8f);
    }

    private void ApplyStats()
    {
        float reduction = 0f, movement = 1f, damage = 1f;
        foreach (var pair in equipped)
        {
            EquipmentItemData data = FindData(pair.Value);
            if (data == null) continue;
            reduction += data.damageReduction;
            movement *= data.movementMultiplier;
            if (pair.Key == EquipmentSlotType.PrimaryWeapon || pair.Key == EquipmentSlotType.SecondaryWeapon || pair.Key == EquipmentSlotType.Melee)
                damage = data.weaponDamageMultiplier;
        }
        if (playerHealth) playerHealth.SetDamageReduction(Mathf.Clamp(reduction, 0f, .8f));
        if (playerMotor) playerMotor.SetEquipmentSpeedMultiplier(movement);
        if (weaponController) weaponController.SetDamageMultiplier(damage);
    }

    private EquipmentItemData FindData(string id) => equipmentItems.Find(x => x != null && x.itemId == id);

    private Transform GetAnchor(EquipmentSlotType slot)
    {
        switch(slot)
        {
            case EquipmentSlotType.Head: return headAnchor;
            case EquipmentSlotType.Body: return bodyAnchor;
            case EquipmentSlotType.Legs: return legsAnchor;
            case EquipmentSlotType.PrimaryWeapon: return primaryAnchor;
            case EquipmentSlotType.SecondaryWeapon: return secondaryAnchor;
            case EquipmentSlotType.Melee: return meleeAnchor;
            default: return null;
        }
    }

    private void RebuildVisual(EquipmentSlotType slot, GameObject prefab)
    {
        if (visuals.TryGetValue(slot, out GameObject old) && old) Destroy(old);
        visuals.Remove(slot);
        Transform anchor = GetAnchor(slot);
        if (prefab && anchor)
        {
            GameObject instance = Instantiate(prefab, anchor);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            visuals[slot] = instance;
        }
    }
}
