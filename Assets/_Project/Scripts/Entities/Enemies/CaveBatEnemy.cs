using UnityEngine;

// Gloom Hollows bat (Phase 7). Hangs from the ceiling until Mira comes close, then circles above her
// and swoops (parryable). Flies (no gravity); a posture break drops it to the floor.
public class CaveBatEnemy : Enemy
{
    [Header("Cave bat")]
    [SerializeField] private float _flySpeed = 4.5f;
    [Tooltip("Where it hovers relative to Mira before a swoop.")]
    [SerializeField] private Vector2 _hoverOffset = new Vector2(2.5f, 2.2f);
    [SerializeField] private float _swoopSpeed = 10f;
    [SerializeField] private EnemyAttack _swoop = new EnemyAttack
    {
        Name = "swoop", Kind = AttackHitKind.Body, Range = 4.5f,
        Windup = 0.6f, Active = 0.5f, Recovery = 0.6f, Cooldown = 1.6f,
        Damage = 1, Knockback = 7f,
    };

    private RoostState _roost;
    private HoverState _hover;
    private Vector2 _swoopDir;

    protected override bool Flies => true;
    protected override int SparkValue => 5;

    protected override void Awake()
    {
        base.Awake();
        _roost = new RoostState(this);
        _hover = new HoverState(this);
    }

    protected override string VoiceClip(VoiceLine line) => line switch
    {
        VoiceLine.Alert => "bat_screech",
        VoiceLine.Attack => "bat_screech",
        VoiceLine.Death => "bat_death",
        _ => null,
    };

    protected override IState DecideState() => PlayerDetected ? _hover : _roost;

    protected override void AttackMotion(EnemyAttack attack, AttackPhase phase, float dt)
    {
        switch (phase)
        {
            case AttackPhase.Windup:   // rear back and up a little, eyes on Mira
                _swoopDir = (PlayerPosition + Vector2.up * 0.2f - (Vector2)transform.position).normalized;
                SetVelocity(Vector2.MoveTowards(Velocity, -_swoopDir * 1.5f, 20f * dt));
                break;
            case AttackPhase.Active:
                SetVelocity(_swoopDir * _swoopSpeed);
                break;
            default:                   // pull up
                SetVelocity(Vector2.MoveTowards(Velocity, Vector2.up * 2f, 25f * dt));
                break;
        }
    }

    private class RoostState : State<CaveBatEnemy>
    {
        public RoostState(CaveBatEnemy owner) : base(owner) { }

        public override void Tick(float dt)
        {
            if (!Owner.PlayerDetected) return;
            Owner.Speak(VoiceLine.Alert);
            Owner.Brain.ChangeState(Owner._hover);
        }

        public override void FixedTick(float dt)
        {
            bool away = Owner.FlyTowards(Owner.StartPosition, Owner._flySpeed);
            Owner.PlayAnim(away ? "idle" : "roost");
        }
    }

    private class HoverState : State<CaveBatEnemy>
    {
        private float _side = 1f;
        private float _sideTimer;

        public HoverState(CaveBatEnemy owner) : base(owner) { }

        public override void Enter() => Owner.PlayAnim("idle");

        public override void Tick(float dt)
        {
            CaveBatEnemy b = Owner;
            if (b.PlayerLost) { b.Brain.ChangeState(b._roost); return; }
            _sideTimer -= dt;
            if (_sideTimer <= 0f) { _sideTimer = Random.Range(2f, 3.5f); _side = -_side; }
            b.FacePlayer();
            if (b._swoop.IsReady && b.ToPlayer.magnitude <= b._swoop.Range && b.ToPlayer.y < -0.5f)
                b.StartAttack(b._swoop);
        }

        public override void FixedTick(float dt)
        {
            CaveBatEnemy b = Owner;
            Vector2 target = b.PlayerPosition + new Vector2(b._hoverOffset.x * _side, b._hoverOffset.y + Mathf.Sin(Time.time * 3f) * 0.3f);
            if (!b.InTerritory(target)) target = b.StartPosition;
            b.FlyTowards(target, b._flySpeed);
        }
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        DrawAttackGizmo(_swoop);
    }
}
