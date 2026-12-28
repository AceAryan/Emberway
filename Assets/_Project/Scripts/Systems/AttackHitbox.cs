using System;
using UnityEngine;

// Trigger collider on a child of the player. PlayerController configures damage/knockback per combo
// step and toggles the GameObject on for the step's active frames. Each activation hits each enemy once
// (OnTriggerEnter2D fires again only after the hitbox is turned off and on).
public class AttackHitbox : MonoBehaviour
{
    [SerializeField] private int _damage = 1;
    [SerializeField] private float _knockback = 0f;
    [SerializeField] private float _postureDamage = 0f;

    // Raised when a hit lands (damage applied). The player uses it to recover hearts.
    public event Action<Entity> Hit;

    private Entity _owner;

    private void Awake()
    {
        _owner = GetComponentInParent<Entity>();
    }

    public void Configure(int damage, float knockback, float postureDamage = 0f)
    {
        _damage = damage;
        _knockback = knockback;
        _postureDamage = postureDamage;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Non-enemy things the attack can hit (Phase 4: the net holding the dragon).
        IStrikeable strikeable = other.GetComponentInParent<IStrikeable>();
        if (strikeable != null)
        {
            strikeable.Strike(_owner);
            return;
        }

        if (!other.CompareTag("Enemy")) return;
        if (!other.TryGetComponent(out Entity entity)) return;

        // Knockback pushes away from the attacker (the player), not from the hitbox.
        Vector2 source = transform.parent != null ? transform.parent.position : transform.position;
        var info = new DamageInfo(_damage, source, _knockback) { Source = _owner, PostureDamage = _postureDamage };
        if (entity.TakeDamage(info))
        {
#if UNITY_EDITOR
            Debug.Log($"Hit {other.name} for {_damage} damage");
#endif
            Hit?.Invoke(entity);
        }
    }
}
