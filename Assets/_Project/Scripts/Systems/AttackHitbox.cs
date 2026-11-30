using UnityEngine;

// Trigger collider on a child of the player. PlayerController configures damage/knockback per combo
// step and toggles the GameObject on for the step's active frames. Each activation hits each enemy once
// (OnTriggerEnter2D fires again only after the hitbox is turned off and on).
public class AttackHitbox : MonoBehaviour
{
    [SerializeField] private int _damage = 1;
    [SerializeField] private float _knockback = 0f;

    public void Configure(int damage, float knockback)
    {
        _damage = damage;
        _knockback = knockback;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Enemy")) return;
        if (!other.TryGetComponent(out Entity entity)) return;

        // Knockback pushes away from the attacker (the player), not from the hitbox.
        Vector2 source = transform.parent != null ? transform.parent.position : transform.position;
        if (entity.TakeDamage(new DamageInfo(_damage, source, _knockback)))
            Debug.Log($"Hit {other.name} for {_damage} damage");
    }
}
