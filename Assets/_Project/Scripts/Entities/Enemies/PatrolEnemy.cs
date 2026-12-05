using UnityEngine;

public class PatrolEnemy : Enemy
{
    [Header("Patrol Settings")]
    [SerializeField] private float _patrolDistance = 4f;
    [Tooltip("When chasing, stop moving if the player is horizontally closer than this (prevents jitter right under the player).")]
    [SerializeField] private float _chaseStopDistance = 0.1f;

    [Header("Lunge Attack (Phase 3 parry target)")]
    [SerializeField] private float _attackRange = 2.2f;
    [Tooltip("Only attack if the player is roughly at the same height.")]
    [SerializeField] private float _attackHeightTolerance = 1f;
    [Tooltip("The tell: stands still and pulses before lunging.")]
    [SerializeField] private float _windupTime = 0.55f;
    [SerializeField] private float _lungeTime = 0.22f;
    [SerializeField] private float _lungeSpeed = 10f;
    [Tooltip("Stands still after the lunge: the player's opening to punish.")]
    [SerializeField] private float _recoveryTime = 0.6f;
    [SerializeField] private float _attackCooldown = 1.2f;
    [SerializeField] private int _lungeDamage = 1;
    [SerializeField] private float _lungeKnockback = 9f;
    [SerializeField] private Color _telegraphColor = new Color32(0xff, 0xf4, 0xc2, 0xff);   // palette SPARK

    private enum AttackPhase { None, Windup, Lunge, Recovery }

    private Vector2 _startPosition;
    private int _patrolDirection = 1;
    private float _moveDirection;      // decided in Update, applied in FixedUpdate
    private AttackPhase _phase = AttackPhase.None;
    private float _phaseTimer;
    private float _attackCooldownTimer;
    private float _attackDirection;

    protected override void Awake()
    {
        base.Awake();
        _startPosition = transform.position;   // _rb comes from Enemy.Awake
    }

    // Decide what to do (every frame).
    protected override void UpdateBehavior()
    {
        _attackCooldownTimer -= Time.deltaTime;

        if (_phase != AttackPhase.None)
        {
            _phaseTimer -= Time.deltaTime;
            if (_phaseTimer <= 0f) AdvanceAttack();
            return;
        }

        if (CanStartAttack())
        {
            StartWindup();
            return;
        }

        _moveDirection = IsPlayerInRange() ? ChaseDirection() : PatrolDirection();
        Face(_moveDirection);
    }

    // Move (every physics step).
    protected override void FixedUpdateBehavior()
    {
        float vx = _phase switch
        {
            AttackPhase.Lunge => _attackDirection * _lungeSpeed,
            AttackPhase.Windup or AttackPhase.Recovery => 0f,
            _ => _moveDirection * _moveSpeed,
        };
        _rb.linearVelocity = new Vector2(vx, _rb.linearVelocity.y);
    }

    // ---------------- lunge attack ----------------

    private bool CanStartAttack()
    {
        if (_player == null || _attackCooldownTimer > 0f) return false;
        Vector2 delta = _player.position - transform.position;
        return Mathf.Abs(delta.x) <= _attackRange && Mathf.Abs(delta.y) <= _attackHeightTolerance;
    }

    private void StartWindup()
    {
        _phase = AttackPhase.Windup;
        _phaseTimer = _windupTime;
        _attackDirection = Mathf.Sign(_player.position.x - transform.position.x);
        Face(_attackDirection);
        TelegraphTint = _telegraphColor;
    }

    private void AdvanceAttack()
    {
        switch (_phase)
        {
            case AttackPhase.Windup:
                _phase = AttackPhase.Lunge;
                _phaseTimer = _lungeTime;
                TelegraphTint = null;
                break;
            case AttackPhase.Lunge:
                _phase = AttackPhase.Recovery;
                _phaseTimer = _recoveryTime;
                break;
            default:
                EndAttack(_attackCooldown);
                break;
        }
    }

    private void EndAttack(float cooldown)
    {
        _phase = AttackPhase.None;
        TelegraphTint = null;
        _attackCooldownTimer = cooldown;
    }

    // Hit, parried or broken mid-attack: the attack is cancelled.
    protected override void OnStunned()
    {
        if (_phase != AttackPhase.None) EndAttack(_attackCooldown * 0.5f);
    }

    // Touching during the LUNGE is the attack: it's parryable. Otherwise normal (unparryable) body contact.
    protected override DamageInfo BuildContactDamage()
    {
        if (_phase != AttackPhase.Lunge) return base.BuildContactDamage();
        return new DamageInfo(_lungeDamage, transform.position, _lungeKnockback) { Source = this, Parryable = true };
    }

    // ---------------- movement ----------------

    private void Face(float direction)
    {
        if (direction != 0f)
            transform.localScale = new Vector3(Mathf.Sign(direction), 1f, 1f);
    }

    private float PatrolDirection()
    {
        // Derive the direction from WHICH SIDE of the start point we're on, instead of toggling it.
        // Toggling every frame while out of range made the enemy jitter in place after a chase.
        float offset = transform.position.x - _startPosition.x;
        if (offset >= _patrolDistance)
            _patrolDirection = -1;      // past the right edge: go left
        else if (offset <= -_patrolDistance)
            _patrolDirection = 1;       // past the left edge: go right
        // inside the range: keep going the same way
        return _patrolDirection;
    }

    private float ChaseDirection()
    {
        float dx = _player.position.x - transform.position.x;
        if (Mathf.Abs(dx) < _chaseStopDistance) return 0f;
        return Mathf.Sign(dx);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();   // detection range circle
        // Patrol range (uses the current position before Play, the spawn point during Play)
        Vector3 center = Application.isPlaying ? (Vector3)_startPosition : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(center + Vector3.left * _patrolDistance, center + Vector3.right * _patrolDistance);
        // Attack range
        Gizmos.color = new Color(1f, 0.6f, 0.2f);
        Gizmos.DrawWireCube(transform.position, new Vector3(_attackRange * 2f, _attackHeightTolerance * 2f, 0f));
    }
}
