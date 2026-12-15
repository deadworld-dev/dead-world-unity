using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LootDropEntry
{
    public string itemId;
    [Min(1)] public int minAmount = 1;
    [Min(1)] public int maxAmount = 2;
    [Range(0f, 1f)] public float dropChance = 0.5f;
}

/// <summary>Optional component for a zombie. Drops configured pickups on death.</summary>
public class LootDropper : MonoBehaviour
{
    [SerializeField] private LootPickup lootPrefab;
    [SerializeField] private List<LootDropEntry> drops = new List<LootDropEntry>();
    [SerializeField] private float spawnHeight = 0.35f;
    [SerializeField] private float scatterRadius = 0.55f;

    public void ConfigureDefaultDrops()
    {
        if (drops.Count > 0) return;
        drops.Add(new LootDropEntry { itemId="scrap", minAmount=1, maxAmount=3, dropChance=.75f });
        drops.Add(new LootDropEntry { itemId="cloth", minAmount=1, maxAmount=2, dropChance=.45f });
        drops.Add(new LootDropEntry { itemId="alcohol", minAmount=1, maxAmount=1, dropChance=.12f });
        drops.Add(new LootDropEntry { itemId="ammo", minAmount=3, maxAmount=8, dropChance=.18f });
    }

    public void DropLoot()
    {
        ConfigureDefaultDrops();
        foreach (LootDropEntry entry in drops)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.itemId) ||
                UnityEngine.Random.value > entry.dropChance) continue;

            int min = Mathf.Max(1, entry.minAmount);
            int max = Mathf.Max(min, entry.maxAmount);
            int amount = UnityEngine.Random.Range(min, max + 1);

            Vector2 offset = UnityEngine.Random.insideUnitCircle * scatterRadius;
            Vector3 position = transform.position + new Vector3(offset.x, spawnHeight, offset.y);
            LootPickup pickup;
            if (lootPrefab != null) pickup = Instantiate(lootPrefab, position, Quaternion.identity);
            else
            {
                GameObject pickupObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pickupObject.name = "Loot_" + entry.itemId;
                pickupObject.transform.position = position;
                pickupObject.transform.localScale = Vector3.one * .28f;
                Collider pickupCollider = pickupObject.GetComponent<Collider>();
                pickupCollider.isTrigger = true;
                Renderer renderer = pickupObject.GetComponent<Renderer>();
                if (renderer != null)
                {
                    Material material = new Material(Shader.Find("Standard"));
                    material.color = entry.itemId == "cloth" ? new Color(.65f,.65f,.7f) : entry.itemId == "ammo" ? new Color(.75f,.55f,.15f) : new Color(.35f,.48f,.38f);
                    renderer.material = material;
                }
                pickup = pickupObject.AddComponent<LootPickup>();
            }
            pickup.Initialize(entry.itemId, amount);
        }
    }
}
