using UnityEngine;

public abstract class Enemy : Entity
{
    [Header("Enemy Settings")]
    [SerializeField] protected float _moveSpeed = 3f;
    [Tooltip("Damage dealt to the player on touch.")]
    [SerializeField] protected int _damage = 1;
    [SerializeField] protected float _detectionRange = 5f;

    [Header("Combat Feel")]
    [Tooltip("Knockback speed applied to the player on touch.")]
    [SerializeField] private float _contactKnockback = 7f;
    [Tooltip("How long a knockback hit interrupts this enemy's own movement.")]
    [SerializeField] private float _hurtStunTime = 0.25f;
    [SerializeField] private float _hitFlashTime = 0.08f;

    protected Transform _player;
    protected Rigidbody2D _rb;

    private Entity _playerEntity;
    private Collider2D _playerCollider;
    private Collider2D _bodyCollider;
    private SpriteRenderer _sprite;
    private Color _baseColor;
    private float _stunTimer;
    private float _flashTimer;

    protected bool IsStunned => _stunTimer > 0f;

    protected override void Awake()
    {
        base.Awake();
        _rb = GetComponent<Rigidbody2D>();
        _bodyCollider = GetComponent<Collider2D>();
        _sprite = GetComponent<SpriteRenderer>();
        if (_sprite != null) _baseColor = _sprite.color;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            _player = player.transform;
            _playerEntity = player.GetComponent<Entity>();
            _playerCollider = player.GetComponent<Collider2D>();   // the body collider on the player root

            // Player and enemies pass through each other (dash through enemies);
            // touching is handled as contact DAMAGE instead of a physical push.
            if (_bodyCollider != null && _playerCollider != null)
                Physics2D.IgnoreCollision(_bodyCollider, _playerCollider);
        }
    }

    protected virtual void Update()
    {
        if (IsDead) return;
        UpdateHitFlash();
        UpdateBehavior();
    }

    // Physics step: subclasses apply velocity/forces here, never in Update.
    protected virtual void FixedUpdate()
    {
        if (IsDead) return;

        if (IsStunned)
            _stunTimer -= Time.fixedDeltaTime;   // let the knockback velocity play out
        else
            FixedUpdateBehavior();

        CheckContactDamage();
    }

    // Each enemy type implements its own behavior.
    // UpdateBehavior: decisions (every frame). FixedUpdateBehavior: movement (every physics step).
    protected abstract void UpdateBehavior();
    protected virtual void FixedUpdateBehavior() { }

    public override bool TakeDamage(DamageInfo info)
    {
        if (!base.TakeDamage(info)) return false;

        // Feedback: brief white flash on every hit.
        if (_sprite != null)
        {
            _sprite.color = Color.white;
            _flashTimer = _hitFlashTime;
        }

        // Knockback: pushed away from the attacker, slightly upward, and briefly stunned.
        if (!IsDead && info.Knockback > 0f && _rb != null)
        {
            float dir = info.DirectionTo(transform.position);
            _rb.linearVelocity = new Vector2(dir * info.Knockback, info.Knockback * 0.4f);
            _stunTimer = _hurtStunTime;
        }
        return true;
    }

    // Colliders are ignored for physics, so overlap is measured directly.
    // The player's own invulnerability decides whether the damage lands.
    private void CheckContactDamage()
    {
        if (_playerEntity == null || _bodyCollider == null || _playerCollider == null) return;
        if (_bodyCollider.Distance(_playerCollider).isOverlapped)
            _playerEntity.TakeDamage(new DamageInfo(_damage, transform.position, _contactKnockback));
    }

    private void UpdateHitFlash()
    {
        if (_flashTimer <= 0f) return;
        _flashTimer -= Time.deltaTime;
        if (_flashTimer <= 0f && _sprite != null)
            _sprite.color = _baseColor;
    }

    protected bool IsPlayerInRange()
    {
        if (_player == null) return false;
        return Vector2.Distance(transform.position, _player.position) <= _detectionRange;
    }

    public override void Die()
    {
        // enemies will have death animation/effects later
        Debug.Log($"{gameObject.name} defeated.");
        Destroy(gameObject);
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _detectionRange);
    }
}
