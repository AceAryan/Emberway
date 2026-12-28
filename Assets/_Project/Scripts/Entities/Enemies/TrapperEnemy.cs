using UnityEngine;

// Net-throwing hunter. Keeps his distance and lobs nets at Mira (root) or at the baby dragon.
// A netted dragon gets picked up and carried off; hitting him makes him drop it.
//
//   Patrol -> Engage (spacing, club if close, net if in range) -> Grab (walk to netted dragon) -> Carry (walk away)
public class TrapperEnemy : Enemy
{
    [Header("Trapper: spacing")]
    [SerializeField] private float _engageSpeed = 2.2f;
    [Tooltip("Between attacks he keeps Mira between these distances (backs off / steps in).")]
    [SerializeField] private float _preferredMin = 3f;
    [SerializeField] private float _preferredMax = 6f;
    [SerializeField] private float _attackHeightTolerance = 1.5f;

    [Header("Net throw (projectile, parryable)")]
    [SerializeField] private EnemyAttack _throw = new EnemyAttack
    {
        Name = "throw", Kind = AttackHitKind.Projectile, Range = 8f,
        Windup = 0.6f, Active = 0.25f, Recovery = 0.5f, Cooldown = 2.2f,
        Damage = 1, Knockback = 3f,
    };
    [Tooltip("How long a net holds Mira (mashing shortens it).")]
    [SerializeField] private float _netRootTime = 1.2f;
    [Tooltip("Net lob: flight time = distance / this, clamped. Higher = flatter, faster throw.")]
    [SerializeField] private float _netFlightSpeed = 9f;
    [Tooltip("Stun when his own net is parried back onto him.")]
    [SerializeField] private float _netTangleTime = 1.5f;
    [SerializeField] private float _netReflectPosture = 30f;
    [Tooltip("Chance that a throw targets the dragon instead of Mira (if the dragon is in range).")]
    [Range(0f, 1f)] [SerializeField] private float _dragonTargetChance = 0.4f;
    [Tooltip("Where the net leaves his hand, relative to the pivot (x mirrored when facing left).")]
    [SerializeField] private Vector2 _handOffset = new Vector2(0.4f, 0.15f);

    [Header("Club (melee, parryable)")]
    [SerializeField] private EnemyAttack _club = new EnemyAttack
    {
        Name = "club", Kind = AttackHitKind.Melee, Range = 1.5f,
        Windup = 0.4f, Active = 0.15f, Recovery = 0.45f, Cooldown = 1f,
        Damage = 1, Knockback = 8f, HitboxOffset = new Vector2(0.75f, 0f), HitboxSize = new Vector2(1.1f, 1f),
    };

    [Header("Dragon")]
    [SerializeField] private float _grabSpeed = 3.2f;
    [SerializeField] private float _carrySpeed = 1.6f;
    [SerializeField] private float _grabRange = 0.6f;
    [Tooltip("Where a carried dragon sits (his raised back hand). Created automatically if empty.")]
    [SerializeField] private Transform _carryPoint;

    private EngageState _engage;
    private Spacing _spacing;   // 5.6: hysteresis, no stutter at the edge of the band

    protected override float EvadeChance => 0.45f;
    protected override EnemyAttack CounterAttack => _club;
    private GrabState _grab;
    private CarryState _carry;
    private Transform _netTarget;

    private static DragonCompanion Dragon => DragonCompanion.Active;

    // A netted dragon lying nearby: go get it.
    private bool DragonNeedsGrab => Dragon != null && Dragon.IsNetted && InTerritory(Dragon.transform.position);

    protected override void Awake()
    {
        base.Awake();
        _engage = new EngageState(this);
        _spacing = new Spacing(_preferredMin, _preferredMax, 0.6f);
        _grab = new GrabState(this);
        _carry = new CarryState(this);
        if (_carryPoint == null)
        {
            _carryPoint = new GameObject("CarryPoint").transform;
            _carryPoint.SetParent(transform, false);
            _carryPoint.localPosition = new Vector3(-0.33f, 0.62f, 0f);   // back hand in the carry sprite
        }
    }

    // ---------------- voice ----------------

    protected override string VoiceClip(VoiceLine line) => HunterVoice.Clip(line);
    protected override float VoicePitch => 1.08f;
    protected override int SparkValue => 8;

    protected override IState DecideState()
    {
        if (DragonNeedsGrab) return _grab;
        return PlayerDetected ? _engage : Patrol;
    }

    // ---------------- net ----------------

    private void ChooseNetTarget()
    {
        _netTarget = _player;
        DragonCompanion d = Dragon;
        if (d == null || !d.CanBeNetted || Random.value >= _dragonTargetChance) return;
        float dx = Mathf.Abs(d.transform.position.x - transform.position.x);
        if (dx <= _throw.Range && dx > 1f) _netTarget = d.transform;
    }

    protected override void OnAttackPhase(EnemyAttack attack, AttackPhase phase)
    {
        if (attack == _throw && phase == AttackPhase.Active) ThrowNet();
    }

    private void ThrowNet()
    {
        CombatFx fx = CombatFx.Instance;
        Transform target = _netTarget != null ? _netTarget : _player;
        if (fx == null || target == null) return;

        Vector2 from = (Vector2)transform.position + new Vector2(_handOffset.x * Facing, _handOffset.y);
        Vector2 to = target.position;
        Vector2 gravity = Physics2D.gravity;
        float time = Ballistics.FlightTimeFor(Vector2.Distance(from, to), _netFlightSpeed, 0.45f, 1f);

        var net = Projectile.Spawn<NetProjectile>(fx.Net, from, 0.3f, 8f, false);
        net.Launch(this, Ballistics.LaunchVelocity(from, to, gravity, time), gravity,
                   _throw.Damage, _throw.Knockback, 3f, _netReflectPosture);
        net.Configure(_netRootTime, _netTangleTime, _netFlightSpeed);
    }

    // ---------------- dragon ----------------

    private void DropDragon()
    {
        if (Dragon != null) Dragon.Drop(this);
    }

    protected override void OnStunned() => DropDragon();   // any hit with knockback, parry or break

    public override void Die()
    {
        DropDragon();
        base.Die();
    }

    protected override void OnDestroy()
    {
        DropDragon();
        base.OnDestroy();
    }

    // ---------------- states ----------------

    private class EngageState : State<TrapperEnemy>
    {
        private float _direction;

        public EngageState(TrapperEnemy owner) : base(owner) { }

        public override void Tick(float dt)
        {
            TrapperEnemy t = Owner;
            if (t.DragonNeedsGrab) { t.Brain.ChangeState(t._grab); return; }
            if (t.PlayerLost) { t.Brain.ChangeState(t.Patrol); return; }

            float dx = t.ToPlayer.x, distance = Mathf.Abs(dx);
            if (t.TryEvade()) return;
            if (t._club.IsReady && t.InAttackRange(t._club, t._attackHeightTolerance))
            {
                t.StartAttack(t._club);
                return;
            }
            if (t._throw.IsReady && distance > t._club.Range && t.InAttackRange(t._throw, t._attackHeightTolerance * 2f))
            {
                t.ChooseNetTarget();
                t.StartAttack(t._throw, t._netTarget.position.x - t.transform.position.x);
                return;
            }

            // Spacing: back off when too close, step in when too far (with hysteresis: no stutter).
            _direction = t._spacing.Direction(dx);
            t.FacePlayer();
        }

        public override void FixedTick(float dt)
        {
            if (_direction != 0f && Owner._spacing.Mode > 0) Owner.Approach(_direction, Owner._engageSpeed);
            else Owner.Walk(_direction, Owner._engageSpeed);
        }
    }

    private class GrabState : State<TrapperEnemy>
    {
        private float _direction;

        public GrabState(TrapperEnemy owner) : base(owner) { }

        public override void Tick(float dt)
        {
            TrapperEnemy t = Owner;
            if (!t.DragonNeedsGrab) { t.Brain.ChangeState(t.DecideState()); return; }

            float dx = Dragon.transform.position.x - t.transform.position.x;
            t.Face(dx);
            _direction = Mathf.Sign(dx);
            if (Mathf.Abs(dx) <= t._grabRange && Dragon.TryPickUp(t, t._carryPoint))
            {
                Debug.Log($"{t.name} grabbed the dragon!");
                t.Brain.ChangeState(t._carry);
            }
        }

        public override void FixedTick(float dt) => Owner.Walk(_direction, Owner._grabSpeed);
    }

    private class CarryState : State<TrapperEnemy>
    {
        private float _direction;

        public CarryState(TrapperEnemy owner) : base(owner) { }

        public override void Tick(float dt)
        {
            TrapperEnemy t = Owner;
            if (Dragon == null || Dragon.Carrier != t) { t.Brain.ChangeState(t.DecideState()); return; }
            _direction = -Mathf.Sign(t.ToPlayer.x);   // walk AWAY from Mira
            if (_direction == 0f) _direction = t.Facing;
            t.Face(_direction);
        }

        public override void FixedTick(float dt) => Owner.Walk(_direction, Owner._carrySpeed, "carry", "carry");
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        DrawAttackGizmo(_club);
        DrawAttackGizmo(_throw);
        Gizmos.color = Color.cyan;
        Vector3 c = transform.position;
        Gizmos.DrawLine(c + Vector3.left * _preferredMax + Vector3.down * 0.4f, c + Vector3.left * _preferredMin + Vector3.down * 0.4f);
        Gizmos.DrawLine(c + Vector3.right * _preferredMin + Vector3.down * 0.4f, c + Vector3.right * _preferredMax + Vector3.down * 0.4f);
    }
}
