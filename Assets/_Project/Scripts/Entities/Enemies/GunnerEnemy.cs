using UnityEngine;

// Blunderbuss hunter. Keeps his distance and fires pellets (parryable: a perfect parry sends the pellet
// back at him). Get too close and he braces for a point-blank BLAST: red telegraph, unblockable,
// dash through it or get out of range, then punish the long recovery.
//
//   Patrol -> Engage (spacing; shot at range; blast up close)
public class GunnerEnemy : Enemy
{
    [Header("Gunner: spacing")]
    [SerializeField] private float _engageSpeed = 2f;
    [SerializeField] private float _retreatSpeed = 3f;
    [SerializeField] private float _preferredMin = 4.5f;
    [SerializeField] private float _preferredMax = 7.5f;
    [Tooltip("Shots aim at Mira, so he can shoot up/down a little.")]
    [SerializeField] private float _shotHeightTolerance = 3f;

    [Header("Shot (projectile, parryable)")]
    [SerializeField] private EnemyAttack _shot = new EnemyAttack
    {
        Name = "shoot", Kind = AttackHitKind.Projectile, Range = 9f,
        Windup = 0.6f, Active = 0.2f, Recovery = 0.5f, Cooldown = 1.8f,
        Damage = 1, Knockback = 5f,
    };
    [SerializeField] private float _pelletSpeed = 11f;
    [Tooltip("Posture damage when a parried pellet comes back and hits him.")]
    [SerializeField] private float _pelletReflectPosture = 35f;
    [Tooltip("Gun muzzle relative to the pivot (x mirrored when facing left).")]
    [SerializeField] private Vector2 _muzzleOffset = new Vector2(0.55f, -0.08f);

    [Header("Blast (melee, UNBLOCKABLE)")]
    [SerializeField] private EnemyAttack _blast = new EnemyAttack
    {
        Name = "blast", Kind = AttackHitKind.Melee, Unblockable = true, Range = 2.2f,
        Windup = 0.75f, Active = 0.2f, Recovery = 0.9f, Cooldown = 3f,
        Damage = 2, Knockback = 11f, HitboxOffset = new Vector2(1.4f, 0f), HitboxSize = new Vector2(2.4f, 1.2f),
    };

    private EngageState _engage;
    private Spacing _spacing;   // 5.6: hysteresis, no stutter at the edge of the band

    protected override float EvadeChance => 0.5f;
    protected override EnemyAttack CounterAttack => _blast;

    private Vector2 Muzzle => (Vector2)transform.position + new Vector2(_muzzleOffset.x * Facing, _muzzleOffset.y);

    protected override void Awake()
    {
        base.Awake();
        _engage = new EngageState(this);
        _spacing = new Spacing(_preferredMin, _preferredMax, 0.6f);
    }

    // ---------------- voice ----------------

    protected override string VoiceClip(VoiceLine line) => HunterVoice.Clip(line);
    protected override float VoicePitch => 0.88f;
    protected override int SparkValue => 8;

    protected override IState DecideState() => PlayerDetected ? _engage : Patrol;

    protected override void OnAttackPhase(EnemyAttack attack, AttackPhase phase)
    {
        if (phase != AttackPhase.Active) return;
        if (attack == _shot) Fire();
        else if (attack == _blast) ShowBlast();
    }

    private void Fire()
    {
        CombatFx fx = CombatFx.Instance;
        if (fx == null || _player == null) return;

        Vector2 from = Muzzle;
        Vector2 aim = ((Vector2)_player.position - from).normalized;
        if (Mathf.Sign(aim.x) != Facing) aim = new Vector2(Facing, 0f);   // never shoot backwards

        var pellet = Projectile.Spawn<Projectile>(fx.Pellet, from, 0.12f, 12f, true);
        pellet.Launch(this, aim * _pelletSpeed, Vector2.zero, _shot.Damage, _shot.Knockback, 2f, _pelletReflectPosture);
    }

    private void ShowBlast()
    {
        CombatFx fx = CombatFx.Instance;
        if (fx == null) return;
        // The cone sprite is 2 units long with the muzzle at its left edge: centre it 1 unit ahead.
        Vector2 pos = Muzzle + new Vector2(Facing * 1f, 0f);
        CombatFx.Play(fx.Blast, pos, Facing < 0f);
    }

    private class EngageState : State<GunnerEnemy>
    {
        private float _direction;
        private float _speed;

        public EngageState(GunnerEnemy owner) : base(owner) { }

        public override void Tick(float dt)
        {
            GunnerEnemy g = Owner;
            if (g.PlayerLost) { g.Brain.ChangeState(g.Patrol); return; }

            float dx = g.ToPlayer.x, distance = Mathf.Abs(dx);
            if (g.TryEvade()) return;
            if (g._blast.IsReady && g.InAttackRange(g._blast))
            {
                g.StartAttack(g._blast);
                return;
            }
            if (g._shot.IsReady && distance > g._blast.Range * 0.5f && g.InAttackRange(g._shot, g._shotHeightTolerance))
            {
                g.StartAttack(g._shot);
                return;
            }

            _direction = g._spacing.Direction(dx);
            _speed = g._spacing.Mode < 0 ? g._retreatSpeed : g._engageSpeed;
            g.FacePlayer();
        }

        public override void FixedTick(float dt)
        {
            if (_direction != 0f && Owner._spacing.Mode > 0) Owner.Approach(_direction, _speed);
            else Owner.Walk(_direction, _speed);   // backing into a wall is fine: he'll blast instead
        }
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        DrawAttackGizmo(_shot);
        DrawAttackGizmo(_blast);
    }
}
