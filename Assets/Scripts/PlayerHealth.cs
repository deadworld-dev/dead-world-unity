using UnityEngine;
using UnityEngine.Events;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private UnityEvent<int, int> onHealthChanged;
    [SerializeField] private UnityEvent onDied;

    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;
    private float damageReduction;
    public void SetDamageReduction(float value) => damageReduction = Mathf.Clamp01(value);

    private void Awake()
    {
        CurrentHealth = maxHealth;
        onHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0) return;
        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(amount * (1f - damageReduction)));
        CurrentHealth = Mathf.Max(0, CurrentHealth - finalDamage);
        onHealthChanged?.Invoke(CurrentHealth, maxHealth);
        if (IsDead) onDied?.Invoke();
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        onHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }
}
