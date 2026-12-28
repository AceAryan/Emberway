using UnityEngine;

// Gloom Hollows boss (Phase 7): a giant moth whose wings glow in the dark.
//   Phase 0: dives (parryable) and spore volleys (parry a spore back to hurt her).
//   Phase 1: + shriek, an UNBLOCKABLE burst when Mira is close (dash through it or back off).
//   Phase 2: + spore rain from the ceiling (unblockable), faster everything.
// A posture break drops her to the floor: that's the moment to finish.
public class GloomwingBoss : Boss
{
    [Header("Gloomwing")]
    [SerializeField] private float _flySpeed = 5f;
    [SerializeField] private float _hoverHeight = 3.6f;
    [SerializeField] private float _diveSpeed = 13f;
    [SerializeField] private float _sporeSpeed = 7f;
    [SerializeField] private EnemyAttack _dive = new EnemyAttack
    {
        Name = "dive", Kind = AttackHitKind.Body, Range = 9f,
        Windup = 0.85f, Active = 0.6f, Recovery = 0.9f, Cooldown = 2.4f,
        Damage = 1, Knockback = 9f,
    };
    [SerializeField] private EnemyAttack _volley = new EnemyAttack
    {
        Name = "volley", Kind = AttackHitKind.Projectile, Range = 12f,
        Windup = 0.7f, Active = 0.3f, Recovery = 0.7f, Cooldown = 3.2f,
        Damage = 1, Knockback = 5f,
    };
    [SerializeField] private EnemyAttack _shriek = new EnemyAttack
    {
        Name = "shriek", Kind = AttackHitKind.Melee, Unblockable = true, Range = 2.8f,
        Windup = 0.9f, Active = 0.35f, Recovery = 0.8f, Cooldown = 5f,
        Damage = 2, Knockback = 12f, HitboxOffset = Vector2.zero, HitboxSize = new Vector2(5.5f, 4.5f),
    };
    [SerializeField] private EnemyAttack _rain = new EnemyAttack
    {
        Name = "rain", Kind = AttackHitKind.Projectile, Unblockable = true, Range = 30f,
        Windup = 1f, Active = 0.4f, Recovery = 1f, Cooldown = 7f,
        Damage = 1, Knockback = 6f,
    };

    private HoverState _hover;
    private Vector2 _diveDir;
    private float _speedScale = 1f;

    protected override bool Flies => true;
    protected override string StunnedClip => IsBroken ? "fallen" : "idle";

    protected override void Awake()
    {
        base.Awake();
        _hover = new HoverState(this);
    }

    protected override string VoiceClip(VoiceLine line) => line switch
    {
        VoiceLine.Attack => "moth_flutter",
        VoiceLine.Hurt => "moth_hurt",
        VoiceLine.Death => "moth_death",
        _ => null,
    };

    protected override IState DecideBossState() => _hover;

    protected override void OnPhaseChanged(int phase)
    {
        _speedScale = 1f + 0.15f * phase;
        _dive.Cooldown = 2.4f - 0.4f * phase;
        _volley.Cooldown = 3.2f - 0.5f * phase;
    }

    protected override void HoldStill() => FlyTowards(Engaged ? HoverPoint(0f) : StartPosition, _flySpeed * 0.5f);

    private float FloorY => Arena != null ? Arena.Bounds.yMin : StartPosition.y - _hoverHeight;

    private Vector2 HoverPoint(float side)
    {
        float x = Mathf.Clamp(PlayerPosition.x + side * 4f,
                              Arena != null ? Arena.Bounds.xMin + 1.5f : -1000f, Arena != null ? Arena.Bounds.xMax - 1.5f : 1000f);
        return new Vector2(x, FloorY + _hoverHeight + Mathf.Sin(Time.time * 2.2f) * 0.35f);
    }

    protected override void AttackMotion(EnemyAttack attack, AttackPhase phase, float dt)
    {
        if (attack == _dive)
        {
            if (phase == AttackPhase.Windup)
            {
                _diveDir = (PlayerPosition - (Vector2)transform.position).normalized;
                SetVelocity(Vector2.MoveTowards(Velocity, Vector2.up * 1.5f - _diveDir, 15f * dt));
            }
            else if (phase == AttackPhase.Active) SetVelocity(_diveDir * _diveSpeed * _speedScale);
            else SetVelocity(Vector2.MoveTowards(Velocity, Vector2.up * 3f, 20f * dt));
            return;
        }
        SetVelocity(Vector2.MoveTowards(Velocity, Vector2.zero, 10f * dt));   // hover in place for the rest
    }

    protected override void OnAttackPhase(EnemyAttack attack, AttackPhase phase)
    {
        if (phase != AttackPhase.Active) return;
        if (attack == _volley) Volley(Phase >= 1 ? 5 : 3);
        else if (attack == _shriek)
        {
            CameraShake.Shake(0.4f, 0.2f);
            CombatFx fx = CombatFx.Instance;
            CombatFx.Play(fx != null ? fx.PostureBreak : null, transform.position);
        }
        else if (attack == _rain) Rain();
    }

    private void Volley(int count)
    {
        BossArt art = BossArt.Instance;
        if (art == null) return;
        Vector2 from = (Vector2)transform.position + Vector2.down * 0.3f;
        Vector2 aim = (PlayerPosition - from).normalized;
        float spread = 14f;
        for (int i = 0; i < count; i++)
        {
            float angle = (i - (count - 1) * 0.5f) * spread;
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aim;
            var spore = Projectile.Spawn<Projectile>(art.Spore, from, 0.18f, 10f, true);
            spore.Launch(this, dir * _sporeSpeed * _speedScale, Vector2.zero, _volley.Damage, _volley.Knockback, 4f, 30f);
        }
        Sfx.Play("spore_puff", from);
    }

    private void Rain()
    {
        BossArt art = BossArt.Instance;
        if (art == null || Arena == null) return;
        Rect b = Arena.Bounds;
        for (int i = 0; i < 8; i++)
        {
            float x = i == 0 ? PlayerPosition.x : Random.Range(b.xMin + 0.5f, b.xMax - 0.5f);
            var spore = Projectile.Spawn<Projectile>(art.Spore, new Vector2(x, b.yMax - 0.3f - Random.Range(0f, 1.5f)), 0.2f, 10f, true);
            spore.Launch(this, Vector2.down * Random.Range(2.5f, 4f), Vector2.zero, _rain.Damage, _rain.Knockback, 6f, 0f);
            spore.Unblockable = true;
            spore.Tint(new Color(1f, 0.55f, 0.55f));
        }
        Sfx.Play("spore_puff", transform.position, 1f, 0.7f);
    }

    private class HoverState : State<GloomwingBoss>
    {
        private float _side = 1f;
        private float _sideTimer;
        private float _think;

        public HoverState(GloomwingBoss owner) : base(owner) { }

        public override void Enter()
        {
            Owner.PlayAnim("idle");
            _think = Random.Range(0.4f, 0.9f);
        }

        public override void Tick(float dt)
        {
            GloomwingBoss g = Owner;
            g.FacePlayer();
            _sideTimer -= dt;
            if (_sideTimer <= 0f) { _sideTimer = Random.Range(2.5f, 4f); _side = -_side; }
            _think -= dt;
            if (_think > 0f) return;

            float distance = g.ToPlayer.magnitude;
            if (g.Phase >= 1 && g._shriek.IsReady && distance < g._shriek.Range + 0.8f) { g.StartAttack(g._shriek); return; }
            if (g.Phase >= 2 && g._rain.IsReady) { g.StartAttack(g._rain); return; }
            if (g._dive.IsReady && Random.value < 0.55f) { g.StartAttack(g._dive); return; }
            if (g._volley.IsReady) { g.StartAttack(g._volley); return; }
            if (g._dive.IsReady) g.StartAttack(g._dive);
        }

        public override void FixedTick(float dt) => Owner.FlyTowards(Owner.HoverPoint(_side), Owner._flySpeed * Owner._speedScale);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        DrawAttackGizmo(_shriek);
    }
}
