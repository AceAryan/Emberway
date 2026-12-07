using UnityEngine;

// The hunters' dog (was PatrolEnemy, same script GUID). Fast and simple:
// Patrol -> Chase (runs at the player) -> Lunge (Body attack, parryable).
public class HoundEnemy : Enemy
{
    [Header("Hound")]
    [SerializeField] private float _chaseSpeed = 5f;
    [Tooltip("Stop moving if the player is horizontally closer than this (prevents jitter right under the player).")]
    [SerializeField] private float _chaseStopDistance = 0.1f;
    [Tooltip("Only lunge if the player is roughly at the same height.")]
    [SerializeField] private float _attackHeightTolerance = 1f;
    [SerializeField] private EnemyAttack _lunge = new EnemyAttack
    {
        Name = "lunge", Kind = AttackHitKind.Body, Range = 2.2f,
        Windup = 0.55f, Active = 0.22f, Recovery = 0.6f, Cooldown = 1.2f,
        Damage = 1, Knockback = 9f, LungeSpeed = 10f,
    };

    private ChaseState _chase;

    protected override void Awake()
    {
        base.Awake();
        _chase = new ChaseState(this);
    }

    protected override string VoiceClip(VoiceLine line)
    {
        switch (line)
        {
            case VoiceLine.Alert: return "hound_bark";
            case VoiceLine.Idle: return Random.value < 0.6f ? "hound_sniff" : "hound_growl";
            case VoiceLine.Death: return "hound_death";
            default: return null;   // its lunge has its own sound (atk_lunge)
        }
    }

    protected override Vector2 IdleVoiceInterval => new Vector2(5f, 10f);

    protected override IState DecideState() => PlayerDetected ? _chase : Patrol;

    private class ChaseState : State<HoundEnemy>
    {
        private float _direction;

        public ChaseState(HoundEnemy owner) : base(owner) { }

        public override void Tick(float dt)
        {
            if (Owner.PlayerLost)
            {
                Owner.Brain.ChangeState(Owner.Patrol);
                return;
            }
            if (Owner._lunge.IsReady && Owner.InAttackRange(Owner._lunge, Owner._attackHeightTolerance))
            {
                Owner.StartAttack(Owner._lunge);
                return;
            }
            float dx = Owner.ToPlayer.x;
            _direction = Mathf.Abs(dx) < Owner._chaseStopDistance ? 0f : Mathf.Sign(dx);
            Owner.FacePlayer();
        }

        public override void FixedTick(float dt) => Owner.Walk(_direction, Owner._chaseSpeed, "run");
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        DrawAttackGizmo(_lunge);
    }
}
