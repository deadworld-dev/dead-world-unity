using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// World pickup. Set Auto Collect for trigger-based collection, or call Collect()
/// from a mobile interaction button after checking player distance.
/// </summary>
public class LootPickup : MonoBehaviour
{
    [SerializeField] private string itemId = "scrap";
    [SerializeField, Min(1)] private int amount = 1;
    [SerializeField] private bool autoCollect = false;
    [SerializeField] private float pickupDistance = 2.5f;
    [SerializeField] private UnityEvent onCollected;

    private Transform player;
    private InventorySystem inventory;
    private bool collected;

    public string ItemId => itemId;
    public int Amount => amount;

    public void Initialize(string newItemId, int newAmount)
    {
        itemId = newItemId;
        amount = Mathf.Max(1, newAmount);
    }

    private void Update()
    {
        if (collected || autoCollect || player == null || inventory == null) return;
        // The interaction button can call Collect(); this keeps the object available.
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!autoCollect || collected) return;
        TryFindInventory(other.transform);
        if (inventory != null) Collect();
    }

    public void SetPlayer(Transform playerTransform, InventorySystem playerInventory)
    {
        player = playerTransform;
        inventory = playerInventory;
    }

    public bool Collect()
    {
        if (collected) return false;
        if (inventory == null && player != null)
            inventory = player.GetComponentInParent<InventorySystem>();

        if (inventory == null)
        {
            Debug.LogWarning("LootPickup: no InventorySystem assigned or found.", this);
            return false;
        }

        if (player != null && Vector3.Distance(player.position, transform.position) > pickupDistance)
            return false;

        bool added = inventory.AddItem(itemId, amount);
        if (!added) return false; // Keep loot in the world if inventory is full.

        collected = true;
        onCollected?.Invoke();
        Destroy(gameObject);
        return true;
    }

    private void TryFindInventory(Transform candidate)
    {
        inventory = candidate.GetComponentInParent<InventorySystem>();
        if (inventory != null) player = inventory.transform;
    }
}
