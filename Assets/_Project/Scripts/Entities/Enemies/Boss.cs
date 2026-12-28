using UnityEngine;

// A single big boss (Phase 7): fights in phases by health (BossPhases), roars between them,
// doesn't flinch from hits (super armour; parries and posture breaks still stagger it), and waits
// dormant until its BossArena starts the fight. See Docs/Systems/Bosses.md.
// Subclasses implement DecideBossState() and react to OnPhaseChanged().
public abstract class Boss : Enemy
{
    [Header("Boss")]
    [Tooltip("Health fractions where a new phase starts, highest first.")]
    [SerializeField] private float[] _phaseAt = { 0.6f, 0.3f };
    [SerializeField] private float _roarTime = 1.1f;
    [Tooltip("Share of max health a finisher (hit on a posture-broken boss) takes.")]
    [SerializeField] private float _finisherShare = 0.12f;
    [SerializeField] private string _roarSound = "boss_roar";

    private BossPhases _phases;
    private DormantState _dormant;
    private RoarState _roar;
    private bool _roarPending;

    protected int Phase => _phases.Phase;
    protected bool Engaged => Arena != null ? Arena.Engaged : PlayerDetected;

    protected override float HitStunScale => 0f;
    protected override float ParryStunScale => 0.35f;
    protected override int SparkValue => 0;   // the arena pays the reward

    protected override void Awake()
    {
        base.Awake();
        _phases = new BossPhases(_phaseAt);
        _dormant = new DormantState(this);
        _roar = new RoarState(this);
    }

    protected sealed override IState DecideState()
    {
        if (!Engaged) return _dormant;
        if (_roarPending) return _roar;
        return DecideBossState();
    }

    protected abstract IState DecideBossState();

    // A new phase began (after the roar). Speed up, unlock attacks...
    protected virtual void OnPhaseChanged(int phase) { }

    protected override int FinisherDamage(int hit)
    {
        int max = MaxHealth;
        return Mathf.Min(CurrentHealth, Mathf.Max(hit, Mathf.CeilToInt(max * _finisherShare)));
    }

    public override bool TakeDamage(DamageInfo info)
    {
        if (!base.TakeDamage(info)) return false;
        if (!IsDead && _phases.Update(HealthFraction))
        {
            _roarPending = true;
            if (!IsBroken) Brain.ChangeState(_roar);   // interrupts the current attack
        }
        return true;
    }

    private class DormantState : State<Boss>
    {
        public DormantState(Boss owner) : base(owner) { }
        public override void Enter() => Owner.PlayAnim("idle");
        public override void Tick(float dt)
        {
            if (Owner.Engaged) Owner.Brain.ChangeState(Owner.DecideState());
        }
        public override void FixedTick(float dt) => Owner.HoldStill();
    }

    private class RoarState : State<Boss>
    {
        private float _timeLeft;
        public RoarState(Boss owner) : base(owner) { }

        public override void Enter()
        {
            _timeLeft = Owner._roarTime;
            Owner._roarPending = false;
            Owner.FacePlayer();
            Owner.PlayAnim("roar", true);
            CameraShake.Shake(0.6f, 0.25f);
            Sfx.Play(Owner._roarSound, Owner.transform.position);
            Owner.OnPhaseChanged(Owner.Phase);
        }

        public override void Tick(float dt)
        {
            _timeLeft -= dt;
            if (_timeLeft <= 0f) Owner.Brain.ChangeState(Owner.DecideState());
        }

        public override void FixedTick(float dt) => Owner.HoldStill();
    }

    // Ground bosses stand; flying bosses override to hover.
    protected virtual void HoldStill() => StopMoving();
}
