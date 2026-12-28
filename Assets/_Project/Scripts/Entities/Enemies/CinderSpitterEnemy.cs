using UnityEngine;

// Cinder Heights lava slug (Phase 7). Rooted in place: lobs blobs of magma at Mira (parry one back
// to hurt it), and erupts (UNBLOCKABLE, red) if she stands right next to it: get in, hit, get out.
public class CinderSpitterEnemy : Enemy
{
    [Header("Cinder spitter")]
    [SerializeField] private float _lobGravity = 22f;
    [SerializeField] private Vector2 _mouthOffset = new Vector2(0.35f, 0.35f);
    [SerializeField] private EnemyAttack _spit = new EnemyAttack
    {
        Name = "spit", Kind = AttackHitKind.Projectile, Range = 10f,
        Windup = 0.7f, Active = 0.2f, Recovery = 0.6f, Cooldown = 2.2f,
        Damage = 1, Knockback = 6f,
    };
    [SerializeField] private EnemyAttack _burst = new EnemyAttack
    {
        Name = "burst", Kind = AttackHitKind.Melee, Unblockable = true, Range = 1.8f,
        Windup = 0.8f, Active = 0.3f, Recovery = 0.7f, Cooldown = 3f,
        Damage = 2, Knockback = 10f, HitboxOffset = new Vector2(0f, 0.3f), HitboxSize = new Vector2(3.2f, 1.8f),
    };

    private AimState _aim;

    protected override int SparkValue => 7;

    protected override void Awake()
    {
        base.Awake();
        _aim = new AimState(this);
    }

    protected override string VoiceClip(VoiceLine line) => line switch
    {
        VoiceLine.Idle => "lava_bubble",
        VoiceLine.Death => "lava_hiss",
        _ => null,
    };

    protected override IState DecideState() => PlayerDetected ? _aim : Patrol;

    protected override void OnAttackPhase(EnemyAttack attack, AttackPhase phase)
    {
        if (phase != AttackPhase.Active) return;
        if (attack == _spit) Lob();
        else if (attack == _burst)
        {
            CombatFx fx = CombatFx.Instance;
            ProgressionArt art = ProgressionArt.Instance;
            CombatFx.Play(art != null ? art.FireBurst : null, (Vector2)transform.position + Vector2.up * 0.4f);
            CameraShake.Shake(0.2f, 0.1f);
        }
    }

    private void Lob()
    {
        BossArt art = BossArt.Instance;
        if (art == null || _player == null) return;
        Vector2 from = (Vector2)transform.position + new Vector2(_mouthOffset.x * Facing, _mouthOffset.y);
        Vector2 velocity = BallisticVelocity(from, PlayerPosition, _lobGravity);
        var blob = Projectile.Spawn<Projectile>(art.LavaBlob, from, 0.2f, 10f, true);
        blob.Launch(this, velocity, Vector2.down * _lobGravity, _spit.Damage, _spit.Knockback, 3f, 40f);
    }

    // Launch velocity that lands on `to` under `gravity`, with a flight time based on distance.
    public static Vector2 BallisticVelocity(Vector2 from, Vector2 to, float gravity)
    {
        Vector2 d = to - from;
        float t = Mathf.Clamp(Mathf.Abs(d.x) / 7f, 0.55f, 1.3f);
        return new Vector2(d.x / t, (d.y + 0.5f * gravity * t * t) / t);
    }

    private class AimState : State<CinderSpitterEnemy>
    {
        public AimState(CinderSpitterEnemy owner) : base(owner) { }

        public override void Tick(float dt)
        {
            CinderSpitterEnemy s = Owner;
            if (s.PlayerLost) { s.Brain.ChangeState(s.Patrol); return; }
            s.FacePlayer();
            if (s._burst.IsReady && s.InAttackRange(s._burst, 1.5f)) { s.StartAttack(s._burst); return; }
            if (s._spit.IsReady && Mathf.Abs(s.ToPlayer.x) > 1.5f && s.InAttackRange(s._spit, 6f)) s.StartAttack(s._spit);
        }

        public override void FixedTick(float dt) => Owner.Walk(0f, 0f);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        DrawAttackGizmo(_spit);
        DrawAttackGizmo(_burst);
    }
}
