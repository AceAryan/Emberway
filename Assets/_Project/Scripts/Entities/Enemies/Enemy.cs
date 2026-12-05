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

    [Header("Posture (Phase 3)")]
    [Tooltip("Stun after being perfectly parried (imperfect parries stun for 40% of this).")]
    [SerializeField] private float _parriedStunTime = 0.5f;
    [SerializeField] private float _breakHitStop = 0.15f;
    [SerializeField] private float _finisherHitStop = 0.12f;

    protected Transform _player;
    protected Rigidbody2D _rb;
    protected PostureComponent _posture;

    private Entity _playerEntity;
    private Collider2D _playerCollider;
    private Collider2D _bodyCollider;
    private SpriteRenderer _sprite;
    private Color _baseColor;
    private float _stunTimer;
    private float _flashTimer;

    protected bool IsStunned => _stunTimer > 0f;
    public bool IsBroken => _posture != null && _posture.IsBroken;

    // Set by subclasses during an attack wind-up; the enemy pulses this colour (the "tell").
    protected Color? TelegraphTint { get; set; }

    protected override void Awake()
    {
        base.Awake();
        _rb = GetComponent<Rigidbody2D>();
        _bodyCollider = GetComponent<Collider2D>();
        _sprite = GetComponent<SpriteRenderer>();
        if (_sprite != null) _baseColor = _sprite.color;

        // Every enemy has posture. Added at runtime if the scene object doesn't have the component yet.
        if (!TryGetComponent(out _posture))
            _posture = gameObject.AddComponent<PostureComponent>();
        _posture.Broken += OnPostureBroken;
        _posture.Recovered += OnPostureRecovered;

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

    protected override void OnDestroy()
    {
        if (_posture != null)
        {
            _posture.Broken -= OnPostureBroken;
            _posture.Recovered -= OnPostureRecovered;
        }
        base.OnDestroy();
    }

    protected virtual void Update()
    {
        if (IsDead) return;
        UpdateTint();
        if (!IsStunned)
            UpdateBehavior();   // no decisions while stunned or broken
    }

    // Physics step: subclasses apply velocity/forces here, never in Update.
    protected virtual void FixedUpdate()
    {
        if (IsDead) return;

        if (IsStunned)
            _stunTimer -= Time.fixedDeltaTime;   // let the knockback velocity play out
        else
            FixedUpdateBehavior();

        if (!IsBroken)
            CheckContactDamage();   // a broken enemy is harmless: walk up and finish it
    }

    // Each enemy type implements its own behavior.
    // UpdateBehavior: decisions (every frame). FixedUpdateBehavior: movement (every physics step).
    protected abstract void UpdateBehavior();
    protected virtual void FixedUpdateBehavior() { }

    // Called whenever this enemy gets stunned (hit knockback, parried, posture broken).
    // Subclasses cancel attacks in progress here.
    protected virtual void OnStunned() { }

    protected void Stun(float duration, Vector2 velocity)
    {
        _stunTimer = Mathf.Max(_stunTimer, duration);
        if (_rb != null) _rb.linearVelocity = velocity;
        OnStunned();
    }

    public override bool TakeDamage(DamageInfo info)
    {
        // FINISHER: the player's first hit on a broken enemy executes it (normal enemies: lethal).
        bool finisher = IsBroken && info.Source is PlayerController;
        if (finisher && _health != null)
            info.Amount = Mathf.Max(info.Amount, _health.CurrentHealth);

        if (!base.TakeDamage(info)) return false;
        Flash();

        if (finisher)
        {
            HitStop.Freeze(_finisherHitStop);
            CombatFx.Play(CombatFx.Instance != null ? CombatFx.Instance.PostureBreak : null, transform.position);
            if (!IsDead) _posture.EndBreak();   // tougher enemies (bosses) survive and recover
            return true;
        }

        if (IsDead) return true;
        _posture.Add(info.PostureDamage);       // may break -> OnPostureBroken

        // Knockback: pushed away from the attacker, slightly upward, and briefly stunned.
        if (!IsBroken && info.Knockback > 0f)
        {
            float dir = info.DirectionTo(transform.position);
            Stun(_hurtStunTime, new Vector2(dir * info.Knockback, info.Knockback * 0.4f));
        }
        return true;
    }

    // The player deflected one of this enemy's attacks.
    public virtual void OnParried(bool perfect, float postureDamage, Vector2 parrierPosition)
    {
        _posture.Add(postureDamage);
        if (IsBroken || IsDead) return;
        float dir = transform.position.x >= parrierPosition.x ? 1f : -1f;
        Stun(perfect ? _parriedStunTime : _parriedStunTime * 0.4f, new Vector2(dir * (perfect ? 5f : 2f), 0f));
    }

    private void OnPostureBroken()
    {
        // Stagger for the whole break; stop sliding.
        Stun(_posture.Meter.BreakTimeLeft, new Vector2(0f, _rb != null ? _rb.linearVelocity.y : 0f));
        HitStop.Freeze(_breakHitStop);
        CombatFx.Play(CombatFx.Instance != null ? CombatFx.Instance.PostureBreak : null, transform.position);
        Debug.Log($"{name} posture BROKEN");
    }

    private void OnPostureRecovered()
    {
        _stunTimer = 0f;
    }

    // What touching this enemy does to the player. Subclasses override, e.g. to make an attack parryable.
    protected virtual DamageInfo BuildContactDamage()
    {
        return new DamageInfo(_damage, transform.position, _contactKnockback) { Source = this };
    }

    // Colliders are ignored for physics, so overlap is measured directly.
    // The player's own invulnerability (and parry) decides whether the damage lands.
    private void CheckContactDamage()
    {
        if (_playerEntity == null || _bodyCollider == null || _playerCollider == null) return;
        if (_bodyCollider.Distance(_playerCollider).isOverlapped)
            _playerEntity.TakeDamage(BuildContactDamage());
    }

    private void Flash()
    {
        _flashTimer = _hitFlashTime;
    }

    // One place decides the sprite colour, by priority: hit flash > broken > telegraph > normal.
    private void UpdateTint()
    {
        if (_sprite == null) return;
        _flashTimer -= Time.deltaTime;

        Color color = _baseColor;
        if (_flashTimer > 0f)
            color = Color.white;
        else if (IsBroken)
            color = Color.Lerp(_baseColor, new Color(0.44f, 0.83f, 0.82f), 0.5f + 0.5f * Mathf.Sin(Time.time * 20f));
        else if (TelegraphTint.HasValue)
            color = Color.Lerp(_baseColor, TelegraphTint.Value, 0.5f + 0.5f * Mathf.Sin(Time.time * 30f));
        _sprite.color = color;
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
