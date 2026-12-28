using UnityEngine;

// The hunters' dog (was PatrolEnemy, same script GUID). Fast and simple:
// Patrol -> Chase (runs at the player) -> Lunge (Body attack, parryable).
// 5.6 AI pass: it circles just outside lunge range while the lunge recharges (instead of standing on Mira),
// sometimes hesitates/feints before lunging (less predictable), hops back from swings, counters mashing,
// and gives up when it can't reach her.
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
    private readonly Spacing _circle = new Spacing(1.6f, 2.8f, 0.4f);

    protected override float EvadeChance => 0.3f;
    protected override EnemyAttack CounterAttack => _lunge;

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
        private float _direction, _speed, _hesitate;
        private bool _circling;

        public ChaseState(HoundEnemy owner) : base(owner) { }

        public override void Enter()
        {
            _hesitate = 0f;
            Owner._circle.Reset();
        }

        public override void Tick(float dt)
        {
            HoundEnemy h = Owner;
            if (h.PlayerLost) { h.Brain.ChangeState(h.Patrol); return; }
            if (h.TryEvade()) return;

            float dx = h.ToPlayer.x;
            if (h._lunge.IsReady && h.InAttackRange(h._lunge, h._attackHeightTolerance))
            {
                // Sometimes stop and growl for a beat first: the lunge isn't on a metronome.
                if (_hesitate == 0f && Random.value < 0.35f)
                {
                    _hesitate = Random.Range(0.2f, 0.5f);
                    h.Speak(VoiceLine.Idle, 0.6f);
                }
                if (_hesitate > 0f)
                {
                    _hesitate -= dt;
                    _direction = 0f;
                    h.FacePlayer();
                    if (_hesitate > 0f) return;
                }
                _hesitate = 0f;
                h.StartAttack(h._lunge);
                return;
            }

            // Lunge recharging: prowl just outside its reach (no standing on her and spamming contact).
            _circling = !h._lunge.IsReady;
            if (_circling)
            {
                _direction = h._circle.Direction(dx);
                _speed = h._chaseSpeed * 0.55f;
            }
            else
            {
                _direction = Mathf.Abs(dx) < h._chaseStopDistance ? 0f : Mathf.Sign(dx);
                _speed = h._chaseSpeed;
            }
            h.FacePlayer();
        }

        public override void FixedTick(float dt)
        {
            if (_circling) Owner.Walk(_direction, _speed, "walk");
            else Owner.Approach(_direction, _speed, "run");
        }
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        DrawAttackGizmo(_lunge);
    }
}
