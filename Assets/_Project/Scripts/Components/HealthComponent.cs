using System;
using UnityEngine;

// Reusable health component that can be attached to any entity (player, enemies, destructible objects).
// It only tracks numbers and announces changes through events; it does not decide WHAT happens.
// The owner (e.g. Entity) subscribes and reacts (destroy itself, trigger game over, update UI, ...).
public class HealthComponent : MonoBehaviour
{
    [SerializeField] private int _maxHealth = 3;
    private int _currentHealth;

    public int CurrentHealth => _currentHealth;
    public int MaxHealth => _maxHealth;
    public bool IsDead => _currentHealth <= 0;

    // Raised exactly once, on the hit that brings health to 0.
    public event Action Died;

    // Raised whenever health changes (damage, heal, reset): (current, max). Used by UI.
    public event Action<int, int> HealthChanged;

    private void Awake()
    {
        ResetHealth();
    }

    // Public so it can be reused for respawning, and called by EditMode tests (Awake does not run in Edit Mode).
    public void ResetHealth()
    {
        _currentHealth = _maxHealth;
        HealthChanged?.Invoke(_currentHealth, _maxHealth);
    }

    // Returns true if the damage was actually applied (false when already dead or amount <= 0).
    public bool TakeDamage(int amount)
    {
        if (IsDead || amount <= 0) return false;

        _currentHealth = Mathf.Max(0, _currentHealth - amount);
#if UNITY_EDITOR
        Debug.Log($"{gameObject.name} took {amount} damage. HP: {_currentHealth}/{_maxHealth}");
#endif
        HealthChanged?.Invoke(_currentHealth, _maxHealth);

        if (IsDead)
            Died?.Invoke();
        return true;
    }

    // Phase 6: heart upgrades. Growing the max also adds the new hearts; shrinking clamps.
    public void SetMaxHealth(int max, bool refill = false)
    {
        max = Mathf.Max(1, max);
        int gained = max - _maxHealth;
        _maxHealth = max;
        if (refill) _currentHealth = max;
        else if (!IsDead) _currentHealth = Mathf.Clamp(_currentHealth + Mathf.Max(0, gained), 1, max);
        HealthChanged?.Invoke(_currentHealth, _maxHealth);
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        _currentHealth = Mathf.Min(_maxHealth, _currentHealth + amount);
        HealthChanged?.Invoke(_currentHealth, _maxHealth);
    }
}
