using UnityEngine;

// Base class for every enemy. Owns a StateMachine ("Brain") and the states every enemy shares:
//   Patrol     - walk back and forth around the start point until it SEES the player
//   Alert      - short "noticed you!" pause before engaging
//   Attack     - run one EnemyAttack: Windup (telegraph) -> Active -> Recovery
//   Stunned    - knocked back, parried or posture-broken: no decisions until it ends
//   ReturnHome - gave up (player left its territory / out of sight too long): walk home, reset
// Each enemy guards a TERRITORY (a box around its spawn point). It never leaves it, and only hunts
// the player inside it (Hollow Knight-style). Perception rules: AI/Awareness.cs.
// Subclasses add their own states (Chase, Engage, Grab...) and implement DecideState(),
// which picks what to do whenever a shared state finishes. See Docs/Systems/Enemies.md.
public abstract class Enemy : Entity, IParryReceiver
{
    [Header("Enemy Settings")]
    [SerializeField] protected float _moveSpeed = 3f;
    [Tooltip("Damage dealt to the player on touch.")]
    [SerializeField] protected int _damage = 1;
    [SerializeField] protected float _detectionRange = 5f;
    [Tooltip("Gives up on the player beyond detection range x this.")]
    [SerializeField] protected float _loseInterestMultiplier = 1.6f;
    [SerializeField] protected float _patrolDistance = 4f;
    [Tooltip("Walls and floors (for ledge and wall checks). Defaults to the 'Ground' layer.")]
    [SerializeField] protected LayerMask _groundLayer;

    [Header("Perception & territory")]
    [Tooltip("Only notices the player within this vertical distance (no chasing someone on another floor).")]
    [SerializeField] protected float _sightHeight = 2.5f;
    [Tooltip("Walls and floors (Ground layer) block sight.")]
    [SerializeField] private bool _needsLineOfSight = true;
    [Tooltip("Keeps hunting this long after losing sight of the player.")]
    [SerializeField] private float _memoryTime = 1.5f;
    [Tooltip("Half-size of the area guarded around the spawn point. Never leaves it; gives up when the player does.")]
    [SerializeField] protected Vector2 _territoryExtents = new Vector2(8f, 3f);
    [Tooltip("While calm, can't see the player BEHIND it, except within this 'hearing' distance.")]
    [SerializeField] private float _hearingRange = 1.5f;
    [Tooltip("'Noticed you!' pause before engaging.")]
    [SerializeField] private float _alertTime = 0.35f;
    [Tooltip("Walking home after giving up: speed multiplier.")]
    [SerializeField] private float _returnSpeedMultiplier = 1.3f;
    [Tooltip("Back home: full health and posture again (Hollow Knight-style reset).")]
    [SerializeField] private bool _resetWhenHome = true;

    [Header("Combat Feel")]
    [Tooltip("5.6: touching the enemy's body hurts even when it isn't attacking (Hollow Knight-style). Off: only " +
             "its attacks hurt (Nine Sols-style), so you can stand close and fight.")]
    [SerializeField] private bool _passiveContactDamage = false;
    [Tooltip("Knockback speed applied to the player on touch.")]
    [SerializeField] private float _contactKnockback = 7f;
    [Tooltip("How long a knockback hit interrupts this enemy's own movement.")]
    [SerializeField] private float _hurtStunTime = 0.25f;
    [SerializeField] private float _hitFlashTime = 0.08f;
    [SerializeField] private Color _hitFlashColor = new Color(1f, 0.45f, 0.4f);

    [Header("Posture (Phase 3)")]
    [Tooltip("Stun after being perfectly parried (imperfect parries stun for 40% of this).")]
    [SerializeField] private float _parriedStunTime = 0.5f;
    [SerializeField] private float _breakHitStop = 0.15f;
    [SerializeField] private float _finisherHitStop = 0.12f;

    [Header("Rewards (Phase 6)")]
    [Tooltip("Sparks (currency) dropped on death.")]
    [SerializeField] private int _sparkValue = 4;

    [Header("Telegraph (Phase 4)")]
    [SerializeField] private Color _parryTelegraph = new Color32(0xff, 0xf4, 0xc2, 0xff);   // palette SPARK
    [SerializeField] private Color _dangerTelegraph = new Color32(0xff, 0x4a, 0x3d, 0xff);  // palette DANGER
    [Tooltip("Where the telegraph glint appears, above the pivot.")]
    [SerializeField] private float _telegraphHeight = 0.9f;

    protected Transform _player;
    protected PlayerController _playerController;
    protected Rigidbody2D _rb;
    protected PostureComponent _posture;
    protected SpriteAnimator _anim;
    protected Collider2D _bodyCollider;

    // The AI. Subclass states call Brain.ChangeState(...).
    protected readonly StateMachine Brain = new StateMachine();
    protected Vector2 StartPosition { get; private set; }
    protected float Facing => Mathf.Sign(transform.localScale.x);

    private Entity _playerEntity;
    private Collider2D _playerCollider;
    private SpriteRenderer _sprite;
    private Color _baseColor;
    private float _stunTimer;
    private float _flashTimer;
    private Vector2 _lastHitFrom;   // 5.6: the remains are knocked away from the killing blow
    private int _patrolDirection = 1;
    private float _patrolPause;          // 5.6: stops and looks around at each end of its beat
    private float _blockedChase;         // 5.6: how long a ledge/wall has blocked the way to the player
    private float _evadeReadyAt;
    private int _recentHits;
    private float _lastHurtAt = -10f;

    private PatrolState _patrol;
    private AlertState _alert;
    private ReturnHomeState _returnHome;
    private StunnedState _stunned;
    private AttackState _attack;
    private EvadeState _evade;
    private Awareness _awareness;

    public bool IsStunned => Brain.Current == _stunned;
    // Killed by a finisher on a broken posture (Executioner skill).
    public bool WasExecuted { get; private set; }
    public bool IsBroken => _posture != null && _posture.IsBroken;
    public string CurrentStateName => Brain.Current?.ToString() ?? "-";
    // "Calm down": patrol if it never noticed anything, otherwise walk home first (and reset there).
    protected IState Patrol => _awareness.IsAggro ? _returnHome : _patrol;
    protected bool IsAttacking => Brain.Current == _attack;
    protected EnemyAttack CurrentAttack => IsAttacking ? _attack.Attack : null;
    protected AttackPhase CurrentAttackPhase => IsAttacking ? _attack.Phase : AttackPhase.None;

    // Pulsing tint during an attack wind-up (the "tell"). Set by AttackState.
    protected Color? TelegraphTint { get; set; }
    // 0..1 how strongly the tint shows: ramps up through the windup, full (and flickering) after the glint.
    protected float TelegraphWeight { get; set; } = 1f;

    protected override void Awake()
    {
        base.Awake();
        _rb = GetComponent<Rigidbody2D>();
        PhysicsMaterials.MakeFrictionless(_rb);   // knocked into a wall: slide down, don't stick
        _bodyCollider = GetComponent<Collider2D>();
        _sprite = GetComponent<SpriteRenderer>();
        _anim = GetComponent<SpriteAnimator>();
        if (_sprite != null) _baseColor = _sprite.color;
        if (_groundLayer.value == 0) _groundLayer = LayerMask.GetMask("Ground");
        StartPosition = transform.position;
        if (Flies && _rb != null) _rb.gravityScale = 0f;

        // Every enemy has posture. Added at runtime if the scene object doesn't have the component yet.
        if (!TryGetComponent(out _posture))
            _posture = gameObject.AddComponent<PostureComponent>();
        _posture.Broken += OnPostureBroken;
        _posture.Recovered += OnPostureRecovered;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            _player = player.transform;
            _playerEntity = player.GetComponent<Entity>();
            _playerController = player.GetComponent<PlayerController>();
            _playerCollider = player.GetComponent<Collider2D>();   // the body collider on the player root

            // Player and enemies pass through each other (dash through enemies);
            // touching is handled as contact DAMAGE instead of a physical push.
            if (_bodyCollider != null && _playerCollider != null)
                Physics2D.IgnoreCollision(_bodyCollider, _playerCollider);
        }

        _awareness = new Awareness(_memoryTime);
        _patrol = new PatrolState(this);
        _alert = new AlertState(this);
        _returnHome = new ReturnHomeState(this);
        _stunned = new StunnedState(this);
        _attack = new AttackState(this);
        _evade = new EvadeState(this);
    }

    // Start runs after every Awake, so subclasses have built their own states by now.
    protected virtual void Start()
    {
        ApplyNewGamePlus();
        Brain.ChangeState(DecideState());
    }

    // Phase 10: tougher enemies in New Game+ (more health and posture; their hits are scaled in PlayerController).
    private void ApplyNewGamePlus()
    {
        int level = Progress.NewGamePlus;
        if (level <= 0) return;
        if (_health != null) _health.SetMaxHealth(NewGamePlusRules.ScaleHealth(_health.MaxHealth, level), true);
        if (_posture != null)
        {
            _posture.Init();
            _posture.Meter.SetMax(_posture.Meter.Max * NewGamePlusRules.PostureMultiplier(level));
        }
    }

    protected override void OnDestroy()
    {
        if (_posture != null)
        {
            _posture.Broken -= OnPostureBroken;
            _posture.Recovered -= OnPostureRecovered;
        }
        base.OnDestroy();
    }

    protected virtual void Update()
    {
        if (IsDead) return;
        UpdateTint();
        _awareness.Update(Time.time, CanSeePlayer());   // perception first, then decisions
        Brain.Tick(Time.deltaTime);
        UpdateIdleVoice();
    }

    // ---------------- voice (Phase 5.5 audio) ----------------

    public enum VoiceLine { Alert, Idle, Hurt, Attack, Death }

    // Which clip (Resources/Audio/Sfx id) this enemy uses for a line; null = silent. Override per archetype.
    protected virtual string VoiceClip(VoiceLine line) => null;
    protected virtual float VoicePitch => 1f;
    protected virtual int SparkValue => _sparkValue;
    protected virtual Vector2 IdleVoiceInterval => new Vector2(6f, 12f);

    // ---------------- flyers (Phase 7: bats, Gloomwing) ----------------

    // Flyers have no gravity, skip ledge checks, drift to a stop when stunned and DROP when their
    // posture breaks (finish them on the ground).
    protected virtual bool Flies => false;
    protected virtual string StunnedClip => "idle";

    // Physics step for a flyer: steer the velocity towards `target` at up to `speed`.
    protected bool FlyTowards(Vector2 target, float speed, float steer = 8f)
    {
        Vector2 to = target - (Vector2)transform.position;
        Vector2 want = to.magnitude > 0.1f ? Vector2.ClampMagnitude(to * 3f, speed) : Vector2.zero;
        _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, want, steer * speed * Time.fixedDeltaTime);
        return to.magnitude > 0.1f;
    }

    protected void SetVelocity(Vector2 v) => _rb.linearVelocity = v;
    protected Vector2 Velocity => _rb.linearVelocity;
    protected Vector2 PlayerPosition => _player != null ? (Vector2)_player.position : (Vector2)transform.position;

    private float _nextIdleVoice = -1f;

    // Talking / sniffing while calm: positional, so you can hear WHERE the hunters are before you see them.
    private void UpdateIdleVoice()
    {
        if (_awareness.IsAggro || IsStunnedOrBroken) { _nextIdleVoice = -1f; return; }
        Vector2 range = IdleVoiceInterval;
        if (_nextIdleVoice < 0f) _nextIdleVoice = Time.time + Random.Range(range.x * 0.3f, range.y);
        if (Time.time < _nextIdleVoice) return;
        _nextIdleVoice = Time.time + Random.Range(range.x, range.y);
        Speak(VoiceLine.Idle);
    }

    protected void Speak(VoiceLine line, float volume = 1f)
    {
        string clip = VoiceClip(line);
        if (clip != null) Sfx.Follow(clip, transform, volume, VoicePitch, 0.04f);
    }

    private bool IsStunnedOrBroken => IsBroken || IsStunned;

    protected virtual void FixedUpdate()
    {
        if (IsDead) return;
        Brain.FixedTick(Time.fixedDeltaTime); // movement
        if (!IsBroken)
            CheckContactDamage();             // a broken enemy is harmless: walk up and finish it
    }

    // What to do next, whenever a shared state (patrol, attack, stun) hands control back.
    // Typical: player detected -> your engage/chase state, else Patrol.
    protected abstract IState DecideState();

    // Called when an attack enters a phase. Projectile attacks spawn their projectile on Active.
    protected virtual void OnAttackPhase(EnemyAttack attack, AttackPhase phase) { }

    // Called whenever this enemy gets stunned (hit knockback, parried, posture broken), after the
    // attack in progress (if any) was cancelled. Subclasses drop what they're holding, etc.
    protected virtual void OnStunned() { }

    // ---------------- perception ----------------

    protected Vector2 ToPlayer => _player != null ? (Vector2)(_player.position - transform.position) : Vector2.zero;

    private bool PlayerIsTargetable => _player != null && _playerController != null
                                       && !_playerController.IsDead && !_playerController.IsRespawning;

    // Is the player being hunted right now? (seen recently, or hit us recently, and inside our territory)
    // In a boss arena: always hunting while the fight is on.
    protected bool PlayerDetected => PlayerIsTargetable
        && (Arena != null ? Arena.Engaged : _awareness.IsAware(Time.time, InTerritory(_player.position)));

    protected bool PlayerLost => !PlayerDetected;

    // Inside the box this enemy guards (centred on its spawn point)?
    protected bool InTerritory(Vector2 point)
    {
        if (Arena != null) return Arena.Contains(point);
        return Mathf.Abs(point.x - StartPosition.x) <= _territoryExtents.x
            && Mathf.Abs(point.y - StartPosition.y) <= _territoryExtents.y;
    }

    // Seeing = in range (longer once hunting), about the same height, in the territory, nothing solid between.
    private bool CanSeePlayer()
    {
        if (!PlayerIsTargetable || !InTerritory(_player.position)) return false;
        Vector2 d = ToPlayer;
        float range = _awareness.IsAggro ? _detectionRange * _loseInterestMultiplier : _detectionRange;
        if (d.magnitude > range || Mathf.Abs(d.y) > _sightHeight) return false;
        // A calm enemy only looks where it's facing (sneak up from behind); once hunting it tracks you anyway.
        bool behind = d.x != 0f && Mathf.Sign(d.x) != Facing;
        if (!_awareness.IsAggro && behind && d.magnitude > _hearingRange) return false;
        if (!_needsLineOfSight) return true;
        Vector2 eye = (Vector2)transform.position + Vector2.up * 0.3f;
        return !Physics2D.Linecast(eye, _player.position, _groundLayer);
    }

    // Getting hit or parried by the player always gets our attention (if they're in our territory).
    private void Provoke(Entity attacker)
    {
        if (attacker is PlayerController && PlayerIsTargetable && InTerritory(_player.position))
            _awareness.Provoke(Time.time);
    }

    protected bool InAttackRange(EnemyAttack attack, float heightTolerance = 1f)
    {
        Vector2 d = ToPlayer;
        return PlayerIsTargetable && Mathf.Abs(d.x) <= attack.Range && Mathf.Abs(d.y) <= heightTolerance;
    }

    // ---------------- movement helpers ----------------

    protected void Face(float direction)
    {
        if (direction != 0f)
            transform.localScale = new Vector3(Mathf.Sign(direction), 1f, 1f);
    }

    // 5.6: a deadzone, so standing right under/over Mira doesn't flip the sprite every frame.
    protected void FacePlayer()
    {
        float dx = ToPlayer.x;
        if (Mathf.Abs(dx) > 0.3f) Face(dx);
    }

    // ---------------- 5.6 AI pass: reachability, evading, counters ----------------

    [Header("AI behaviour (5.6)")]
    [Tooltip("Blocked by a ledge or wall on the way to the player for this long: give up and go home.")]
    [SerializeField] private float _giveUpAfter = 1.6f;
    [Tooltip("After giving up, ignores the player (by sight) for this long. Hitting it still provokes.")]
    [SerializeField] private float _ignoreAfterGiveUp = 3f;

    // Chance to hop back when Mira swings at it up close (0 = never). Archetypes override.
    protected virtual float EvadeChance => 0f;
    protected virtual float EvadeCooldown => 2.5f;
    // Hit this many times in quick succession: shrug off the stagger and counter with this attack
    // (punishes mashing; parry the counter). Null = always staggers.
    protected virtual EnemyAttack CounterAttack => null;
    protected virtual int CounterAfterHits => 3;

    // Physics step: walk TOWARDS the player. If a ledge or wall blocks the way for a while (she's on a
    // platform it can't reach), stop pacing in place: give up and walk home.
    protected bool Approach(float direction, float speed, string clip = "walk")
    {
        bool moved = Walk(direction, speed, clip);
        if (direction == 0f || moved || Arena != null) { _blockedChase = 0f; return moved; }
        _blockedChase += Time.fixedDeltaTime;
        if (_blockedChase > _giveUpAfter) GiveUpOnPlayer();
        return false;
    }

    protected void GiveUpOnPlayer()
    {
        _blockedChase = 0f;
        if (Arena != null) return;
        _awareness.GiveUp(Time.time, _ignoreAfterGiveUp);
        Brain.ChangeState(_returnHome);
    }

    // Is Mira swinging at us, close, facing us?
    protected bool PlayerThreatens(float range)
    {
        if (!PlayerIsTargetable || !_playerController.IsAttacking) return false;
        Vector2 d = ToPlayer;
        return Mathf.Abs(d.x) <= range && Mathf.Abs(d.y) <= 1.5f && Mathf.Sign(_playerController.Facing) != Mathf.Sign(d.x);
    }

    protected bool IsOnGround()
    {
        if (Flies || _bodyCollider == null) return true;
        Bounds b = _bodyCollider.bounds;
        return Physics2D.Raycast(new Vector2(b.center.x, b.min.y + 0.05f), Vector2.down, 0.15f, _groundLayer);
    }

    // Floor `dx` units to the side (hops must not land in a pit).
    protected bool HasFloorAt(float dx)
    {
        if (Flies || _bodyCollider == null) return true;
        Bounds b = _bodyCollider.bounds;
        Vector2 from = new Vector2(b.center.x + dx, b.center.y);
        if (Physics2D.Linecast(b.center, from, _groundLayer)) return false;   // wall in the way
        return Physics2D.Raycast(from, Vector2.down, b.extents.y + 0.8f, _groundLayer);
    }

    // Hop back from Mira's swing (with a cooldown and a chance). Returns true if it hopped.
    protected bool TryEvade(float range = 2.2f)
    {
        if (EvadeChance <= 0f || Time.time < _evadeReadyAt || !PlayerThreatens(range)) return false;
        _evadeReadyAt = Time.time + EvadeCooldown;
        float away = -Mathf.Sign(ToPlayer.x);
        if (Random.value > EvadeChance || !IsOnGround() || !HasFloorAt(away * 2.2f)) return false;
        Brain.ChangeState(_evade);
        return true;
    }

    // Is there floor ahead and no wall? Keeps enemies from walking off platforms.
    protected bool CanWalk(float direction)
    {
        if (direction == 0f || _bodyCollider == null) return true;
        Bounds b = _bodyCollider.bounds;
        float dir = Mathf.Sign(direction);
        Vector2 wallOrigin = new Vector2(b.center.x, b.center.y);
        if (Physics2D.Raycast(wallOrigin, Vector2.right * dir, b.extents.x + 0.1f, _groundLayer)) return false;
        Vector2 ledgeOrigin = new Vector2(b.center.x + dir * (b.extents.x + 0.1f), b.min.y + 0.1f);
        if (!Flies && !Physics2D.Raycast(ledgeOrigin, Vector2.down, 0.6f, _groundLayer)) return false;
        if (Arena != null) return Arena.Contains(new Vector2(b.center.x + dir * (b.extents.x + 0.5f), b.center.y));
        // Territory edge: may not walk further OUT (walking back in is always fine).
        float offset = transform.position.x - StartPosition.x;
        return !(Mathf.Abs(offset) >= _territoryExtents.x && Mathf.Sign(offset) == dir);
    }

    // Physics step: walk at `speed` in `direction` (or stand if blocked), playing the matching clip.
    // Returns true if it actually moved.
    protected bool Walk(float direction, float speed, string clip = "walk", string idleClip = "idle")
    {
        float vx = direction != 0f && CanWalk(direction) ? Mathf.Sign(direction) * speed : 0f;
        _rb.linearVelocity = new Vector2(vx, _rb.linearVelocity.y);
        PlayAnim(vx != 0f ? clip : idleClip);
        return vx != 0f;
    }

    protected void StopMoving()
    {
        _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
    }

    protected void PlayAnim(string clip, bool restart = false)
    {
        if (_anim != null) _anim.Play(clip, restart);
    }

    private float PatrolDirection()
    {
        // Direction from WHICH SIDE of the start point we're on (toggling every frame made it jitter).
        float offset = transform.position.x - StartPosition.x;
        if (offset >= _patrolDistance) _patrolDirection = -1;
        else if (offset <= -_patrolDistance) _patrolDirection = 1;
        if (!CanWalk(_patrolDirection)) _patrolDirection = -_patrolDirection;   // ledge or wall: turn around
        return _patrolDirection;
    }

    // ---------------- attacks ----------------

    // Begin an attack (faces the player unless a direction is given). Ignored if it's on cooldown.
    protected bool StartAttack(EnemyAttack attack, float? faceDirection = null)
    {
        if (attack == null || !attack.IsReady) return false;
        Face(faceDirection ?? ToPlayer.x);
        _attack.Attack = attack;
        Brain.ChangeState(_attack);
        return true;
    }

    // Movement during an attack. Default: stand, and lunge forward during a Body attack's Active phase.
    // Flyers and bosses override (dives, leaps).
    protected virtual void AttackMotion(EnemyAttack attack, AttackPhase phase, float dt)
    {
        bool lunging = phase == AttackPhase.Active && attack.LungeSpeed > 0f && CanWalk(Facing);   // never lunge off a ledge
        float vx = lunging ? Facing * attack.LungeSpeed : 0f;
        _rb.linearVelocity = new Vector2(vx, Flies ? 0f : _rb.linearVelocity.y);
    }

    private DamageInfo BuildAttackDamage(EnemyAttack attack)
    {
        return new DamageInfo(attack.Damage, transform.position, attack.Knockback)
        {
            Source = this,
            Parryable = !attack.Unblockable,
        };
    }

    // Melee: is the player inside the attack's hitbox right now? Hits once per attack.
    private bool TryMeleeHit(EnemyAttack attack)
    {
        if (_playerCollider == null) return false;
        Vector2 center = (Vector2)transform.position + new Vector2(attack.HitboxOffset.x * Facing, attack.HitboxOffset.y);
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, attack.HitboxSize, 0f))
        {
            if (hit != _playerCollider) continue;
            _playerEntity.TakeDamage(BuildAttackDamage(attack));   // the player decides: dodge, parry or hurt
            return true;
        }
        return false;
    }

    // ---------------- damage, stun, posture ----------------

    protected void Stun(float duration, Vector2 velocity)
    {
        _stunTimer = Mathf.Max(IsStunned ? _stunTimer : 0f, duration);
        if (_rb != null) _rb.linearVelocity = velocity;
        Brain.ChangeState(_stunned);   // exiting AttackState cancels the attack in progress
        OnStunned();
    }

    // Caught in its own reflected net, etc.: stunned in place.
    public void Entangle(float duration)
    {
        if (!IsDead) Stun(duration, Vector2.zero);
    }

    public override bool TakeDamage(DamageInfo info)
    {
        // FINISHER: the player's first hit on a broken enemy executes it (normal enemies: lethal).
        bool finisher = IsBroken && info.Source is PlayerController;
        if (finisher && _health != null)
            info.Amount = FinisherDamage(info.Amount);

        if (!base.TakeDamage(info)) return false;
        _flashTimer = _hitFlashTime;
        _lastHitFrom = info.SourcePosition;
        Provoke(info.Source);
        if (!IsDead && Random.value < 0.6f) Speak(VoiceLine.Hurt, 0.8f);

        if (finisher)
        {
            WasExecuted = true;
            HitStop.Freeze(_finisherHitStop);
            CombatFx.Play(CombatFx.Instance != null ? CombatFx.Instance.PostureBreak : null, transform.position);
            if (!IsDead) _posture.EndBreak();   // tougher enemies (bosses) survive and recover
            return true;
        }

        if (IsDead) return true;
        _posture.Add(info.PostureDamage);       // may break -> OnPostureBroken

        // 5.6: mashing gets punished. The Nth hit in quick succession is shrugged off and answered.
        if (info.Source is PlayerController)
        {
            _recentHits = Time.time - _lastHurtAt < 1.4f ? _recentHits + 1 : 1;
            _lastHurtAt = Time.time;
            EnemyAttack counter = CounterAttack;
            if (counter != null && !IsBroken && _recentHits >= CounterAfterHits && !IsAttacking)
            {
                _recentHits = 0;
                counter.ReadyAt = 0f;
                CombatFx.Play(CombatFx.Instance != null ? CombatFx.Instance.Alert : null,
                              transform.position + Vector3.up * _telegraphHeight, false, transform);
                StartAttack(counter);
                return true;
            }
        }

        // Knockback: pushed away from the attacker, slightly upward, and briefly stunned.
        float stunScale = HitStunScale;
        if (!IsBroken && info.Knockback > 0f && stunScale > 0f)
        {
            float dir = info.DirectionTo(transform.position);
            float push = info.Knockback * Mathf.Min(1f, stunScale + 0.3f);
            Stun(_hurtStunTime * stunScale, new Vector2(dir * push, push * 0.4f));
        }
        return true;
    }

    // ---------------- boss arenas (Phase 7) ----------------

    public BossArena Arena { get; private set; }

    // Fighting in a boss arena: hunts whenever the fight is on, the arena is its territory, never resets,
    // and is tougher. Called by BossArena.Start (after Awake).
    public void JoinArena(BossArena arena, float healthMultiplier, float postureMultiplier)
    {
        Arena = arena;
        _resetWhenHome = false;
        if (_health != null && healthMultiplier > 0f && !Mathf.Approximately(healthMultiplier, 1f))
            _health.SetMaxHealth(Mathf.Max(1, Mathf.RoundToInt(_health.MaxHealth * healthMultiplier)), true);
        if (postureMultiplier > 0f && _posture.Meter != null)
            _posture.Meter.SetMax(_posture.Meter.Max * postureMultiplier);
    }

    public float HealthFraction => _health != null && _health.MaxHealth > 0 ? (float)_health.CurrentHealth / _health.MaxHealth : 0f;
    public int MaxHealth => _health != null ? _health.MaxHealth : 0;
    public int CurrentHealth => _health != null ? _health.CurrentHealth : 0;
    public PostureComponent Posture => _posture;

    // How much a knockback hit stuns (0 = super armour). Arena fighters only flinch.
    protected virtual float HitStunScale => Arena != null ? 0.35f : 1f;
    // How much a parry staggers.
    protected virtual float ParryStunScale => Arena != null ? 0.7f : 1f;

    // The first hit on a broken enemy: kills a normal enemy; in an arena it takes a big chunk instead.
    protected virtual int FinisherDamage(int hit)
    {
        int current = _health.CurrentHealth;
        if (Arena == null) return Mathf.Max(hit, current);
        return Mathf.Min(current, Mathf.Max(hit, Mathf.CeilToInt(_health.MaxHealth * 0.25f)));
    }

    // IParryReceiver: the player deflected one of this enemy's attacks.
    public virtual void OnParried(bool perfect, float postureDamage, Vector2 parrierPosition)
    {
        Provoke(_playerEntity);
        _posture.Add(postureDamage);
        if (IsBroken || IsDead) return;
        float dir = transform.position.x >= parrierPosition.x ? 1f : -1f;
        float scale = ParryStunScale;
        if (scale <= 0f) return;
        Stun((perfect ? _parriedStunTime : _parriedStunTime * 0.4f) * scale, new Vector2(dir * (perfect ? 5f : 2f) * scale, 0f));
    }

    private void OnPostureBroken()
    {
        // Stagger for the whole break; stop sliding.
        Stun(_posture.Meter.BreakTimeLeft, new Vector2(0f, _rb != null ? _rb.linearVelocity.y : 0f));
        HitStop.Freeze(_breakHitStop);
        RoomLighting.Pulse(0.8f);   // 5.6: posture break
        CombatFx.Play(CombatFx.Instance != null ? CombatFx.Instance.PostureBreak : null, transform.position);
        Sfx.Play("posture_break", transform.position);
        if (Flies && _rb != null) _rb.gravityScale = 2f;   // broken flyers fall
        Debug.Log($"{name} posture BROKEN");
    }

    private void OnPostureRecovered()
    {
        _stunTimer = 0f;
        if (Flies && _rb != null) _rb.gravityScale = 0f;
    }

    // Archetypes whose body is always dangerous (lava, thorns...) can force passive contact damage on.
    protected virtual bool PassiveContactDamage => false;

    // What touching this enemy does to the player. During a Body attack's Active phase, the touch IS
    // the attack (parryable unless the attack is unblockable); otherwise it's plain body contact.
    protected virtual DamageInfo BuildContactDamage()
    {
        if (CurrentAttackPhase == AttackPhase.Active && CurrentAttack.Kind == AttackHitKind.Body)
            return BuildAttackDamage(CurrentAttack);
        return new DamageInfo(_damage, transform.position, _contactKnockback) { Source = this };
    }

    // Colliders are ignored for physics, so overlap is measured directly.
    // The player's own invulnerability (and parry) decides whether the damage lands.
    private void CheckContactDamage()
    {
        if (_playerEntity == null || _bodyCollider == null || _playerCollider == null) return;
        bool attacking = CurrentAttackPhase == AttackPhase.Active && CurrentAttack.Kind == AttackHitKind.Body;
        if (!attacking && !_passiveContactDamage && !PassiveContactDamage) return;
        if (_bodyCollider.Distance(_playerCollider).isOverlapped)
            _playerEntity.TakeDamage(BuildContactDamage());
    }

    // One place decides the sprite colour, by priority: hit flash > broken > telegraph > normal.
    private void UpdateTint()
    {
        if (_sprite == null) return;
        _flashTimer -= Time.deltaTime;

        Color color = _baseColor;
        if (_flashTimer > 0f)
            color = _hitFlashColor;
        else if (IsBroken)
            color = Color.Lerp(_baseColor, new Color(0.44f, 0.83f, 0.82f), 0.5f + 0.5f * Mathf.Sin(Time.time * 20f));
        else if (TelegraphTint.HasValue)
            color = Color.Lerp(_baseColor, TelegraphTint.Value, TelegraphWeight);
        _sprite.color = color;
    }

    public override void Die()
    {
#if UNITY_EDITOR
        Debug.Log($"{gameObject.name} defeated.");
#endif
        // 5.6 Polish: the body burns to ash and crumbles (DeathFx); bosses smoulder and crack first.
        Vector2 away = (Vector2)transform.position - _lastHitFrom;
        if (_sprite != null && _sprite.enabled) DeathFx.Crumble(_sprite, away, this is Boss);
        else CombatFx.Play(CombatFx.Instance != null ? CombatFx.Instance.Poof : null, transform.position);
        string deathClip = VoiceClip(VoiceLine.Death);
        if (deathClip != null) Sfx.Play(deathClip, transform.position, 1f, VoicePitch);
        Sfx.Play("poof", transform.position, 0.8f);
        EventBus<EnemyDefeatedEvent>.Publish(new EnemyDefeatedEvent { Position = transform.position, Enemy = this });
        SparkPickup.Burst(transform.position, Mathf.RoundToInt(SparkValue * Progress.Stats.SparkMultiplier));   // Dragon's Gift
        Destroy(gameObject);
    }

    // =====================================================================
    // Shared states. Nested classes can use the Enemy's private members.
    // =====================================================================

    private class PatrolState : State<Enemy>
    {
        public PatrolState(Enemy owner) : base(owner) { }

        public override void Tick(float dt)
        {
            if (Owner.PlayerDetected)
                Owner.Brain.ChangeState(Owner._alert);
        }

        public override void FixedTick(float dt)
        {
            int before = Owner._patrolDirection;
            float dir = Owner.PatrolDirection();
            if (Owner._patrolDirection != before && !Owner.Flies)   // reached the end of its beat: look around first
                Owner._patrolPause = Random.Range(0.5f, 1.3f);
            if (Owner._patrolPause > 0f)
            {
                Owner._patrolPause -= dt;
                Owner.Walk(0f, 0f);
                return;
            }
            Owner.Walk(dir, Owner._moveSpeed);
        }
    }

    // 5.6: hop back out of Mira's swing (still facing her), then decide again.
    private class EvadeState : State<Enemy>
    {
        private float _timeLeft, _dir;

        public EvadeState(Enemy owner) : base(owner) { }

        public override void Enter()
        {
            _timeLeft = 0.38f;
            _dir = -Mathf.Sign(Owner.ToPlayer.x);
            Owner.Face(-_dir);
            Owner._rb.linearVelocity = new Vector2(_dir * 6.5f, Owner.Flies ? 0f : 5f);
            Owner.PlayAnim("idle", true);
            Sfx.Play("jump", Owner.transform.position, 0.6f, 0.85f);
        }

        public override void Tick(float dt)
        {
            _timeLeft -= dt;
            if (_timeLeft <= 0f) Owner.Brain.ChangeState(Owner.DecideState());
        }

        public override void FixedTick(float dt)
        {
            Vector2 v = Owner._rb.linearVelocity;
            if (!Owner.CanWalkIgnoringLedge(_dir)) v.x = 0f;
            Owner._rb.linearVelocity = v;
        }
    }

    private bool CanWalkIgnoringLedge(float direction)
    {
        if (_bodyCollider == null) return true;
        Bounds b = _bodyCollider.bounds;
        return !Physics2D.Raycast(b.center, Vector2.right * Mathf.Sign(direction), b.extents.x + 0.1f, _groundLayer);
    }

    // "!" - stop, turn to the player, then engage. Makes enemies readable instead of instantly charging.
    private class AlertState : State<Enemy>
    {
        private float _timeLeft;

        public AlertState(Enemy owner) : base(owner) { }

        public override void Enter()
        {
            _timeLeft = Owner._alertTime;
            Owner.FacePlayer();
            Owner.PlayAnim("idle");
            CombatFx fx = CombatFx.Instance;
            Vector3 pos = Owner.transform.position + Vector3.up * Owner._telegraphHeight;
            CombatFx.Play(fx != null ? fx.Alert : null, pos, false, Owner.transform);
            Owner.Speak(VoiceLine.Alert);
        }

        public override void Tick(float dt)
        {
            _timeLeft -= dt;
            if (_timeLeft <= 0f) Owner.Brain.ChangeState(Owner.DecideState());
        }

        public override void FixedTick(float dt) => Owner.StopMoving();
    }

    // Gave up: walk back to the spawn point, then reset and patrol. Spotting the player again re-engages.
    private class ReturnHomeState : State<Enemy>
    {
        private float _blockedTime;

        public ReturnHomeState(Enemy owner) : base(owner) { }

        public override void Enter() => _blockedTime = 0f;

        public override void Tick(float dt)
        {
            if (Owner.PlayerDetected)
            {
                Owner.Brain.ChangeState(Owner.DecideState());
                return;
            }
            bool home = Mathf.Abs(Owner.transform.position.x - Owner.StartPosition.x) <= 0.25f;
            if (home || _blockedTime > 2f)   // can't get home (knocked off its platform): reset where it is
            {
                Owner.ResetAtHome();
                Owner.Brain.ChangeState(Owner._patrol);
            }
        }

        public override void FixedTick(float dt)
        {
            float dir = Mathf.Sign(Owner.StartPosition.x - Owner.transform.position.x);
            bool moved = Owner.Walk(dir, Owner._moveSpeed * Owner._returnSpeedMultiplier);
            _blockedTime = moved ? 0f : _blockedTime + dt;
        }
    }

    private void ResetAtHome()
    {
        _awareness.Calm();
        if (!_resetWhenHome) return;
        _health?.ResetHealth();
        _posture.EndBreak();
    }

    private class StunnedState : State<Enemy>
    {
        public StunnedState(Enemy owner) : base(owner) { }

        public override void Enter() => Owner.PlayAnim(Owner.StunnedClip, true);

        public override void FixedTick(float dt)
        {
            if (Owner.Flies && !Owner.IsBroken)   // no gravity to stop the knockback: drift to a halt
                Owner._rb.linearVelocity = Vector2.MoveTowards(Owner._rb.linearVelocity, Vector2.zero, 12f * dt);
        }

        public override void Tick(float dt)
        {
            Owner._stunTimer -= dt;
            if (Owner._stunTimer <= 0f && !Owner.IsBroken)
                Owner.Brain.ChangeState(Owner.DecideState());
        }
    }

    private class AttackState : State<Enemy>
    {
        public EnemyAttack Attack;
        private readonly AttackSequence _sequence = new AttackSequence();
        private bool _hitDone;
        private bool _exiting;
        private bool _glinted;

        public AttackPhase Phase => _sequence.Phase;

        public AttackState(Enemy owner) : base(owner)
        {
            _sequence.PhaseChanged += OnPhase;
        }

        public override void Enter()
        {
            _hitDone = false;
            _exiting = false;
            _glinted = false;
            Owner.StopMoving();
            _sequence.Start(Attack.Windup, Attack.Active, Attack.Recovery);
        }

        public override void Tick(float dt)
        {
            _sequence.Tick(dt);
            if (_sequence.Phase != AttackPhase.Windup) return;
            // Telegraph in two beats: a slow build-up (something is coming), then the glint at a FIXED time
            // before the hit (press parry now). The fixed lead is what makes the timing learnable.
            float lead = Attack.EffectiveGlintLead;
            float left = _sequence.PhaseTimeLeft;
            if (!_glinted && left <= lead)
            {
                _glinted = true;
                ShowTelegraphGlint(left);
            }
            float build = Attack.Windup > lead ? Mathf.Clamp01(1f - (left - lead) / (Attack.Windup - lead)) : 1f;
            Owner.TelegraphWeight = _glinted ? 0.75f + 0.25f * Mathf.Sin(Time.time * 40f) : Mathf.Lerp(0.1f, 0.4f, build);
        }

        public override void FixedTick(float dt)
        {
            bool active = _sequence.Phase == AttackPhase.Active;
            Owner.AttackMotion(Attack, _sequence.Phase, dt);

            if (active && Attack.Kind == AttackHitKind.Melee && !_hitDone)
                _hitDone = Owner.TryMeleeHit(Attack);
        }

        public override void Exit()
        {
            _exiting = true;
            _sequence.Cancel();                                // interrupted (stun): stop where we are
            Owner.TelegraphTint = null;
            Attack.ReadyAt = Time.time + Attack.Cooldown;      // finished OR interrupted: cooldown either way
        }

        private void OnPhase(AttackPhase phase)
        {
            switch (phase)
            {
                case AttackPhase.Windup:
                    Owner.TelegraphTint = Attack.Unblockable ? Owner._dangerTelegraph : Owner._parryTelegraph;
                    Owner.TelegraphWeight = 0.1f;   // the glint comes later (Tick), at a fixed lead before the hit
                    Sfx.Play("windup_" + Attack.Name, Owner.transform.position, 0.9f);
                    Owner.PlayAnim(Attack.Name + "_windup", true);
                    break;
                case AttackPhase.Active:
                    Owner.TelegraphTint = null;
                    Sfx.Play("atk_" + Attack.Name, Owner.transform.position);
                    if (Random.value < 0.5f) Owner.Speak(VoiceLine.Attack, 0.7f);
                    Owner.PlayAnim(Attack.Name, true);
                    break;
                case AttackPhase.Recovery:
                    Owner.PlayAnim(Attack.Name + "_recover", true);
                    break;
                case AttackPhase.None:
                    if (!_exiting) Owner.Brain.ChangeState(Owner.DecideState());   // finished normally
                    return;
            }
            Owner.OnAttackPhase(Attack, phase);
        }

        private void ShowTelegraphGlint(float timeToHit)
        {
            CombatFx fx = CombatFx.Instance;
            Vector3 pos = Owner.transform.position + Vector3.up * Owner._telegraphHeight;
            // Projectiles carry their own cue, timed to when they reach Mira (Projectile.TryGlint): here only a
            // quiet glint, so the "parry NOW" sound always means the same thing.
            bool shot = Attack.Kind == AttackHitKind.Projectile;
            if (fx != null) CombatFx.Play(Attack.Unblockable ? fx.TelegraphDanger : fx.TelegraphParry, pos, false, Owner.transform);
            if (shot) return;
            Sfx.Play(Attack.Unblockable ? "glint_danger" : "glint_parry", pos, 1f, 1f, 0f);   // the audible parry cue
            ParryFeedback.Cue(Owner.transform, Vector3.up * (Owner._telegraphHeight * 0.5f), timeToHit, Attack.Unblockable);
        }
    }

    // ---------------- gizmos ----------------

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _detectionRange);
        Vector3 center = Application.isPlaying ? (Vector3)StartPosition : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(center + Vector3.left * _patrolDistance, center + Vector3.right * _patrolDistance);
        Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.8f);   // territory
        Gizmos.DrawWireCube(center, new Vector3(_territoryExtents.x * 2f, _territoryExtents.y * 2f, 0f));
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.5f);   // sight height band
        Gizmos.DrawWireCube(transform.position, new Vector3(_detectionRange * 2f, _sightHeight * 2f, 0f));
    }

    // Draw an attack's reach (orange) and, for melee, its hitbox (red).
    protected void DrawAttackGizmo(EnemyAttack attack)
    {
        if (attack == null) return;
        float facing = Mathf.Sign(transform.localScale.x);
        Gizmos.color = new Color(1f, 0.6f, 0.2f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.right * facing * attack.Range);
        if (attack.Kind == AttackHitKind.Melee)
        {
            Gizmos.color = attack.Unblockable ? Color.red : new Color(1f, 0.9f, 0.3f);
            Vector3 c = transform.position + new Vector3(attack.HitboxOffset.x * facing, attack.HitboxOffset.y, 0f);
            Gizmos.DrawWireCube(c, attack.HitboxSize);
        }
    }
}
