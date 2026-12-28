using UnityEngine;

// Whispering Forest beetle (Phase 7). Its shell blocks sword hits from the FRONT: strike it from behind
// (jump over it, it turns slowly), burn it with a fireball, or perfectly parry its ram to flip it onto
// its back, helpless for a moment.
public class ShellbackEnemy : Enemy
{
    [Header("Shellback")]
    [SerializeField] private float _chaseSpeed = 1.8f;
    [Tooltip("Seconds before it turns around to face Mira again (time to get behind it).")]
    [SerializeField] private float _turnDelay = 0.7f;
    [SerializeField] private float _flipTime = 2.2f;
    [SerializeField] private EnemyAttack _ram = new EnemyAttack
    {
        Name = "ram", Kind = AttackHitKind.Body, Range = 3.5f,
        Windup = 0.75f, Active = 0.45f, Recovery = 0.8f, Cooldown = 1.8f,
        Damage = 1, Knockback = 9f, LungeSpeed = 8f,
    };

    private ChaseState _chase;
    private bool _flipped;
    private static bool _hintShown;

    protected override string StunnedClip => _flipped ? "flipped" : "idle";
    protected override int SparkValue => 6;

    protected override void Awake()
    {
        base.Awake();
        _chase = new ChaseState(this);
    }

    protected override string VoiceClip(VoiceLine line) => line switch
    {
        VoiceLine.Alert => "shell_click",
        VoiceLine.Idle => "shell_click",
        VoiceLine.Death => "shell_crack",
        _ => null,
    };

    protected override IState DecideState()
    {
        _flipped = false;
        return PlayerDetected ? _chase : Patrol;
    }

    public override bool TakeDamage(DamageInfo info)
    {
        bool fromFront = info.Source is PlayerController && Mathf.Sign(info.SourcePosition.x - transform.position.x) == Facing;
        if (fromFront && !info.Fire && !IsStunned && !IsBroken && !IsDead)
        {
            Block(info);
            return false;
        }
        return base.TakeDamage(info);
    }

    private void Block(DamageInfo info)
    {
        CombatFx fx = CombatFx.Instance;
        Vector2 at = Vector2.Lerp(transform.position, info.SourcePosition, 0.4f);
        CombatFx.Play(fx != null ? fx.ImperfectParry : null, at);
        Sfx.Play("shell_block", at);
        _posture.Add(info.PostureDamage * 0.3f);
        if (!_hintShown)
        {
            _hintShown = true;
            Notice.Show("Its shell turns the blade. Strike from behind, burn it, or parry its charge.", NoticeStyle.Hint, 5f);
        }
    }

    public override void OnParried(bool perfect, float postureDamage, Vector2 parrierPosition)
    {
        base.OnParried(perfect, postureDamage, parrierPosition);
        if (!perfect || IsDead || IsBroken) return;
        _flipped = true;
        Sfx.Play("shell_crack", transform.position, 0.7f, 1.3f);
        Stun(_flipTime, new Vector2(0f, 4f));
    }

    private class ChaseState : State<ShellbackEnemy>
    {
        private float _direction;
        private float _turnTimer;

        public ChaseState(ShellbackEnemy owner) : base(owner) { }

        public override void Enter() => _turnTimer = 0f;

        public override void Tick(float dt)
        {
            ShellbackEnemy s = Owner;
            if (s.PlayerLost) { s.Brain.ChangeState(s.Patrol); return; }
            float dx = s.ToPlayer.x;
            bool behind = Mathf.Sign(dx) != s.Facing;
            if (behind)
            {
                _turnTimer += dt;   // slow to turn: that's the opening
                _direction = 0f;
                if (_turnTimer >= s._turnDelay) { s.Face(dx); _turnTimer = 0f; }
                return;
            }
            _turnTimer = 0f;
            if (s._ram.IsReady && s.InAttackRange(s._ram, 0.8f))
            {
                s.StartAttack(s._ram, s.Facing);
                return;
            }
            _direction = Mathf.Abs(dx) < 0.4f ? 0f : Mathf.Sign(dx);
        }

        public override void FixedTick(float dt) => Owner.Approach(_direction, Owner._chaseSpeed);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        DrawAttackGizmo(_ram);
    }
}
