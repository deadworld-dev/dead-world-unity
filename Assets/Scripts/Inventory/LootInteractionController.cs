using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Finds nearby LootPickup objects and exposes a public Interact() method
/// for the mobile "Подобрать" button.
/// </summary>
public class LootInteractionController : MonoBehaviour
{
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private float searchRadius = 2.7f;
    [SerializeField] private LayerMask lootMask = ~0;
    [SerializeField] private Text promptText;
    private LootPickup nearest;

    private void Awake()
    {
        if (!inventory) inventory = GetComponentInParent<InventorySystem>();
    }

    private void Update()
    {
        nearest = null;
        float best = searchRadius;
        Collider[] hits = Physics.OverlapSphere(transform.position, searchRadius, lootMask);
        foreach (Collider hit in hits)
        {
            LootPickup pickup = hit.GetComponentInParent<LootPickup>();
            if (!pickup) continue;
            float distance = Vector3.Distance(transform.position, pickup.transform.position);
            if (distance < best) { best = distance; nearest = pickup; }
        }
        if (promptText) promptText.text = nearest ? "ПОДОБРАТЬ: " + nearest.ItemId : "";
    }

    public void Interact()
    {
        if (!nearest || !inventory) return;
        nearest.SetPlayer(transform, inventory);
        bool collected = nearest.Collect();
        if (promptText) promptText.text = collected ? "Подобрано" : "Нет места в рюкзаке";
    }
}
