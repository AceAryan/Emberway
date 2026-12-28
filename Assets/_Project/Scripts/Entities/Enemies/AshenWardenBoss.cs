using UnityEngine;

// Cinder Heights boss (Phase 7): a stone guardian with a molten core.
//   Phase 0: fist slam (parryable), charge (parryable), stomp shockwaves along the floor (UNBLOCKABLE: jump).
//   Phase 1: + magma rain (unblockable rocks, warning glow first), faster.
//   Phase 2: slams are followed straight away by a shockwave.
public class AshenWardenBoss : Boss
{
    [Header("Ashen Warden")]
    [SerializeField] private float _walkSpeed = 1.6f;
    [SerializeField] private float _waveSpeed = 8.5f;
    [SerializeField] private EnemyAttack _slam = new EnemyAttack
    {
        Name = "slam", Kind = AttackHitKind.Melee, Range = 2.6f,
        Windup = 0.95f, Active = 0.25f, Recovery = 0.8f, Cooldown = 1.6f,
        Damage = 2, Knockback = 10f, HitboxOffset = new Vector2(1.5f, -0.3f), HitboxSize = new Vector2(2.4f, 1.8f),
    };
    [SerializeField] private EnemyAttack _stomp = new EnemyAttack
    {
        Name = "stomp", Kind = AttackHitKind.Projectile, Unblockable = true, Range = 14f,
        Windup = 1f, Active = 0.3f, Recovery = 0.9f, Cooldown = 4.5f,
        Damage = 1, Knockback = 8f,
    };
    [SerializeField] private EnemyAttack _charge = new EnemyAttack
    {
        Name = "charge", Kind = AttackHitKind.Body, Range = 8f,
        Windup = 0.85f, Active = 0.8f, Recovery = 0.9f, Cooldown = 3.5f,
        Damage = 2, Knockback = 11f, LungeSpeed = 11f,
    };
    [SerializeField] private EnemyAttack _rain = new EnemyAttack
    {
        Name = "rain", Kind = AttackHitKind.Projectile, Unblockable = true, Range = 30f,
        Windup = 1.1f, Active = 0.3f, Recovery = 1f, Cooldown = 8f,
        Damage = 1, Knockback = 6f,
    };

    private StalkState _stalk;
    private float _speedScale = 1f;
    private bool _comboStomp;

    protected override void Awake()
    {
        base.Awake();
        _stalk = new StalkState(this);
    }

    protected override string VoiceClip(VoiceLine line) => line switch
    {
        VoiceLine.Hurt => "golem_hurt",
        VoiceLine.Death => "golem_death",
        _ => null,
    };

    protected override IState DecideBossState() => _stalk;

    protected override void OnPhaseChanged(int phase)
    {
        _speedScale = 1f + 0.2f * phase;
        _slam.Windup = 0.95f - 0.12f * phase;
        _charge.LungeSpeed = 11f + 2f * phase;
    }

    protected override void OnAttackPhase(EnemyAttack attack, AttackPhase phase)
    {
        if (phase != AttackPhase.Active) return;
        if (attack == _slam)
        {
            CameraShake.Shake(0.25f, 0.15f);
            Sfx.Play("golem_slam", transform.position);
            if (Phase >= 2) _comboStomp = true;
        }
        else if (attack == _stomp) Shockwaves();
        else if (attack == _rain) Rain();
    }

    private float FeetY => _bodyCollider != null ? _bodyCollider.bounds.min.y : transform.position.y - 1f;

    private void Shockwaves()
    {
        CameraShake.Shake(0.45f, 0.25f);
        Sfx.Play("golem_slam", transform.position, 1f, 0.8f);
        BossArt art = BossArt.Instance;
        if (art == null) return;
        foreach (float dir in new[] { -1f, 1f })
        {
            var wave = Projectile.Spawn<Projectile>(art.Shockwave, new Vector2(transform.position.x + dir * 1f, FeetY + 0.4f), 0.32f, 12f, true);
            wave.Launch(this, new Vector2(dir * _waveSpeed * _speedScale, 0f), Vector2.zero, _stomp.Damage, _stomp.Knockback, 4f, 0f);
            wave.Unblockable = true;
            if (dir < 0f) wave.transform.localScale = new Vector3(-1f, 1f, 1f);
        }
    }

    private void Rain()
    {
        BossArt art = BossArt.Instance;
        if (art == null || Arena == null) return;
        Rect b = Arena.Bounds;
        int count = 5 + Phase;
        for (int i = 0; i < count; i++)
        {
            float x = i == 0 ? PlayerPosition.x : Random.Range(b.xMin + 0.5f, b.xMax - 0.5f);
            FallingRock.Drop(this, art, new Vector2(x, b.yMax - 0.5f), b.yMin, i * 0.25f, _rain.Damage, _rain.Knockback);
        }
    }

    private class StalkState : State<AshenWardenBoss>
    {
        private float _direction;
        private float _think;

        public StalkState(AshenWardenBoss owner) : base(owner) { }

        public override void Enter() => _think = Random.Range(0.3f, 0.7f);

        public override void Tick(float dt)
        {
            AshenWardenBoss w = Owner;
            w.FacePlayer();
            if (w._comboStomp)   // phase 2: slam -> shockwave straight away
            {
                w._comboStomp = false;
                if (w._stomp.IsReady) { w.StartAttack(w._stomp); return; }
            }
            float distance = Mathf.Abs(w.ToPlayer.x);
            _direction = distance > w._slam.Range * 0.8f ? Mathf.Sign(w.ToPlayer.x) : 0f;
            _think -= dt;
            if (_think > 0f) return;

            if (w._slam.IsReady && w.InAttackRange(w._slam, 2f)) { w.StartAttack(w._slam); return; }
            if (w.Phase >= 1 && w._rain.IsReady) { w.StartAttack(w._rain); return; }
            if (w._stomp.IsReady && distance > 3.5f && Random.value < 0.5f) { w.StartAttack(w._stomp); return; }
            if (w._charge.IsReady && distance > 4f) { w.StartAttack(w._charge); return; }
        }

        public override void FixedTick(float dt) => Owner.Walk(_direction, Owner._walkSpeed * Owner._speedScale);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        DrawAttackGizmo(_slam);
        DrawAttackGizmo(_charge);
    }
}
