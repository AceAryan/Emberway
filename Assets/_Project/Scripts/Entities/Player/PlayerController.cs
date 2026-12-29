using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerController : Entity, INettable
{
    [Header("Movement")]
    [SerializeField] private float _moveSpeed = 8f;
    [SerializeField] private float _jumpForce = 16f;
    [SerializeField] private Transform _groundCheck;
    [SerializeField] private LayerMask _groundLayer;

    [Header("Jump Feel")]
    [Tooltip("Grace period after walking off a ledge during which a jump still works.")]
    [SerializeField] private float _coyoteTime = 0.1f;
    [Tooltip("A jump pressed this long BEFORE landing is remembered and performed on landing.")]
    [SerializeField] private float _jumpBufferTime = 0.12f;
    [Tooltip("Releasing Jump while rising multiplies upward speed by this (short hop vs full jump).")]
    [Range(0f, 1f)] [SerializeField] private float _jumpCutMultiplier = 0.5f;
    [Tooltip("Gravity is multiplied by this while falling, for a snappier arc.")]
    [SerializeField] private float _fallGravityMultiplier = 1.6f;
    [SerializeField] private float _maxFallSpeed = 20f;

    [Header("Dash")]
    [SerializeField] private float _dashSpeed = 18f;
    [SerializeField] private float _dashDuration = 0.15f;
    [SerializeField] private float _dashCooldown = 0.4f;

    [Header("Hurt & Respawn")]
    [Tooltip("Control is lost for this long after being hit (knockback plays out).")]
    [SerializeField] private float _hurtStunTime = 0.25f;
    [Tooltip("Invulnerable (blinking) for this long after being hit.")]
    [SerializeField] private float _invulnerabilityTime = 1f;
    [SerializeField] private float _blinkInterval = 0.08f;
    [Tooltip("Upward speed of the hurt knockback (horizontal speed comes from the hit).")]
    [SerializeField] private float _hurtLift = 5f;
    [SerializeField] private float _respawnDelay = 1.2f;
    [SerializeField] private float _respawnInvulnerability = 1.5f;

    [Header("Parry (Phase 3)")]
    [Tooltip("Parry timing: perfect / total window, re-arm time, anti-mash penalty (see Systems/ParryTimer).")]
    [SerializeField] private ParryTimer _parry = new ParryTimer();
    [Tooltip("A parry pressed while it can't start yet (dash, hurt) still fires if it becomes possible this soon.")]
    [SerializeField] private float _parryBuffer = 0.1f;
    [SerializeField] private float _perfectParryPosture = 40f;
    [SerializeField] private float _imperfectParryPosture = 10f;
    [SerializeField] private float _parryHitStop = 0.1f;
    [Tooltip("5.6: freeze on a perfect parry (~10 frames: the big moment) and on an imperfect one.")]
    [SerializeField] private float _perfectParryFreeze = 0.16f;
    [SerializeField] private float _imperfectParryFreeze = 0.05f;
    [SerializeField] private float _imperfectPushback = 4f;
    [Tooltip("Landed hits needed to win back one recoverable heart.")]
    [SerializeField] private int _hitsToRecoverHeart = 2;
    [SerializeField] private int _maxEmber = 5;

    [Header("Guard (Phase 7)")]
    [Tooltip("Mira's posture. Imperfect parries wear it down; full = guard break (staggered, the hit lands).")]
    [SerializeField] private float _guardMax = 100f;
    [SerializeField] private float _guardPerImperfect = 34f;
    [Tooltip("Guard regained by a perfect parry.")]
    [SerializeField] private float _guardPerfectRelief = 20f;
    [SerializeField] private float _guardDecayDelay = 1.2f;
    [SerializeField] private float _guardDecayRate = 35f;
    [Tooltip("How long a guard break stops Mira from parrying.")]
    [SerializeField] private float _guardBreakTime = 1.1f;

    [Header("Abilities (Phase 6)")]
    [SerializeField] private float _fireballCooldown = 0.35f;
    [SerializeField] private int _fireballCost = 1;
    [Tooltip("Upward speed of the Ember Wings second jump.")]
    [SerializeField] private float _doubleJumpForce = 14f;
    [Tooltip("Landed sword hits needed to gain one ember (perfect parries give one each).")]
    [SerializeField] private int _hitsPerEmber = 3;

    [Header("Net (Phase 4)")]
    [Tooltip("Each button press while caught in a net cuts this much off the time (mash to escape).")]
    [SerializeField] private float _netStruggleStep = 0.12f;
    [SerializeField] private float _netOverlayFps = 4f;

    [Header("Attack Combo")]
    [SerializeField] private GameObject _attackHitbox;
    [Tooltip("Hits of the combo in order. Each needs a matching Animator trigger and clip.")]
    [SerializeField] private AttackStep[] _combo =
    {
        new AttackStep { AnimatorTrigger = "Attack",  Damage = 1, Startup = 0.0625f, Active = 0.125f, Recovery = 0.0625f, Knockback = 2f, PostureDamage = 10f },
        new AttackStep { AnimatorTrigger = "Attack2", Damage = 1, Startup = 0.0625f, Active = 0.125f, Recovery = 0.0625f, Knockback = 2f, PostureDamage = 10f },
        new AttackStep { AnimatorTrigger = "Attack3", Damage = 2, Startup = 0.125f,  Active = 0.125f, Recovery = 0.125f,  Knockback = 9f, PostureDamage = 25f },
    };
    [Tooltip("After a hit ends, pressing attack within this window continues the combo.")]
    [SerializeField] private float _comboGraceTime = 0.25f;
    [Tooltip("Pause after the finisher before a new combo can start.")]
    [SerializeField] private float _finisherCooldown = 0.35f;

    private Rigidbody2D _rb;
    private Vector2 _moveInput;
    private bool _isGrounded;
    private Animator _animator;
    private AttackHitbox _hitbox;
    private bool _isAttacking;
    private bool _attackQueued;        // attack pressed during a hit: continue the combo when it ends
    private int _comboIndex = -1;      // index of the last finished hit (-1 = no combo running)
    private float _lastStepEndTime;
    private float _nextAttackTime;     // finisher cooldown
    private float _coyoteTimer;       // > 0 while a ledge-jump is still allowed
    private float _jumpBufferTimer;   // > 0 while a recent jump press is waiting to be used
    private bool _jumpHeld;           // is the jump button currently down?
    private float _baseGravityScale;
    private bool _isDashing;
    private float _dashTimer;          // time left in the current dash
    private float _dashCooldownTimer;  // time until the next dash is allowed
    private bool _canAirDash = true;   // one dash per airtime, refilled on landing
    private float _dashDirection;
    private SpriteRenderer _sprite;
    private Coroutine _attackRoutine;
    private float _hurtTimer;          // > 0 while control is lost after a hit
    private float _invulnerableTimer;  // > 0 while hits are ignored (blinking)
    private bool _isRespawning;
    private Vector3 _spawnPoint;
    private float _parryBufferedAt = float.NegativeInfinity;
    // 5.6 late grace: a parryable hit that arrives with no window open waits ParryTimer.LateGrace for a press.
    private DamageInfo _pendingHit;
    private bool _hasPendingHit;
    private float _pendingHitAt;
    private float _lastParryableHitAt = float.NegativeInfinity;   // for the "LATE" label
    private RecoverableHealth _recoverable;
    private PostureMeter _guard;
    private float _guardShown = -1f;
    private EmberMeter _ember;
    private RootStatus _root;
    private SpriteRenderer _netOverlay;
    private float _lastMoveSign;
    private bool _controlLocked;              // Phase 5: room transitions, resting at a hearth
    private bool _upHeld;
    private float _interactPressedTime = float.NegativeInfinity;
    private float _groundedTime;              // how long we've been standing still on ground (safe-spot tracking)
    private Vector2 _lastSafePosition;
    // ---- Phase 6 ----
    private PlayerStats _stats;
    private float _nextFireballTime;
    private bool _doubleJumpUsed;
    private bool _secondWindUsed;
    private int _hitsTowardEmber;
    private float _nextNoEmberNotice;
    public PlayerStats Stats => _stats;
    public bool IsGrounded => _isGrounded;
    public bool IsMoving => !_controlLocked && Mathf.Abs(_moveInput.x) > 0.1f;
    public bool IsFalling => _rb.linearVelocity.y < -0.1f;
    public bool IsJumping => _rb.linearVelocity.y > 0.1f;
    public bool IsDashing => _isDashing;
    public bool IsAttacking => _isAttacking;
    public bool IsHurt => _hurtTimer > 0f;
    public bool IsParrying => _parry.IsActive;
    public bool IsGuardBroken => _guard != null && _guard.IsBroken;
    public float GuardNormalized => _guard != null ? _guard.Normalized : 0f;
    public bool IsRooted => _root != null && _root.IsActive;
    public int Ember => _ember != null ? _ember.Current : 0;
    public bool IsRespawning => _isRespawning;
    // Dash = dodge: dashing, the post-hit window and respawning all ignore damage.
    public bool IsInvulnerable => _invulnerableTimer > 0f || _isDashing || _isRespawning;
    private bool CanAct => !IsHurt && !IsRooted && !_isRespawning && !IsDead && !_controlLocked && !CutscenePlayer.IsPlaying
                          && !PauseMenu.IsOpen && !MapScreen.IsOpen && !DialogueBox.IsPlaying;

    // ---- Phase 5 (world) ----
    public bool ControlLocked => _controlLocked;
    public float Facing => Mathf.Sign(transform.localScale.x);
    // Last spot she stood on solid ground away from hazards: thorns and pits send her back here.
    public Vector2 LastSafePosition => _lastSafePosition;
    // Set by the WorldManager: it decides WHERE to respawn (last hearth). Without one (test scenes),
    // the player respawns at its start position by itself.
    public bool ExternalRespawn { get; set; }
    // Free to start an interaction (rest at a hearth): standing on ground, not busy.
    public bool CanInteract => CanAct && _isGrounded && !_isDashing && !_isAttacking && !_parry.IsActive;

    protected override void Awake()
    {
        base.Awake(); // Call Entity's Awake to initialize HealthComponent
        _rb = GetComponent<Rigidbody2D>();
        _animator = GetComponent<Animator>();
        _baseGravityScale = _rb.gravityScale;
        PhysicsMaterials.MakeFrictionless(_rb);   // don't stick to walls when jumping into them
        _sprite = GetComponent<SpriteRenderer>();
        if (_attackHitbox != null) _hitbox = _attackHitbox.GetComponent<AttackHitbox>();
        if (_hitbox != null) _hitbox.Hit += OnAttackLanded;
        _recoverable = new RecoverableHealth(_hitsToRecoverHeart);
        _ember = new EmberMeter(_maxEmber);
        _guard = new PostureMeter(_guardMax, _guardDecayDelay, _guardDecayRate, _guardBreakTime);
        _guard.Broken += PublishGuard;
        _guard.Recovered += PublishGuard;
        _stats = PlayerStats.From(null);
        _root = new RootStatus(_netStruggleStep);
        _root.Released += OnNetReleased;
        _netOverlay = CreateNetOverlay();
        _spawnPoint = transform.position;
        _lastSafePosition = transform.position;
        if (_health != null) _health.HealthChanged += PublishHealth;
    }

    // Start runs after every Awake/OnEnable, so UI listeners are subscribed: send the initial health.
    private void Start()
    {
        SparksHUD.Ensure();
        GuardHUD.Ensure();
        if (TryGetComponent(out UnityEngine.InputSystem.PlayerInput input)) Settings.UseActions(input.actions);   // saved key bindings
        ApplyStats();
        PublishHealthNow();
        PublishEmber();
    }

    private void OnEnable() => EventBus<ProgressionChangedEvent>.Subscribe(OnProgressionChanged);
    private void OnDisable() => EventBus<ProgressionChangedEvent>.Unsubscribe(OnProgressionChanged);

    private void OnProgressionChanged(ProgressionChangedEvent e) => ApplyStats();

    // Skills, abilities and heart shards -> numbers (Systems/Progression.cs).
    private void ApplyStats()
    {
        _stats = Progress.Stats;
        ApplyParryTuning();
        if (_ember.Max != _stats.MaxEmber)
        {
            _ember.SetMax(_stats.MaxEmber);
            PublishEmber();
        }
        if (_health != null && _health.MaxHealth != _stats.MaxHealth)
            _health.SetMaxHealth(_stats.MaxHealth);   // raises HealthChanged -> HUD
    }

    private void PublishHealth(int current, int max)
    {
        int recoverable = _recoverable != null ? _recoverable.Amount : 0;
        EventBus<PlayerHealthChangedEvent>.Publish(new PlayerHealthChangedEvent { Current = current, Max = max, Recoverable = recoverable });
    }

    private void PublishHealthNow()
    {
        if (_health != null) PublishHealth(_health.CurrentHealth, _health.MaxHealth);
    }

    private void PublishEmber()
    {
        EventBus<EmberChangedEvent>.Publish(new EmberChangedEvent { Current = _ember.Current, Max = _ember.Max });
    }

    private void Update()
    {
        CheckGround();
        UpdateFootsteps();
        UpdateSafeGround();
        UpdateJumpTimers();
        UpdateDashTimers();
        UpdateHurtTimers();
        UpdateNet();
        if (_parryLevel != Settings.Current.ParryDifficulty) ApplyParryTuning();   // changed in Settings
        _parry.Tick(Time.time);                                     // window over: whiffed
        if (_hasPendingHit && Time.time - _pendingHitAt >= _parry.LateGrace + 0.03f) ApplyPendingHit();   // no press: it lands
        UpdateGuard();
        if (Time.time - _parryBufferedAt <= _parryBuffer) StartParry();   // buffered press (after a dash...)
        if (!_isDashing && CanAct)
            TryConsumeBufferedJump();   // a buffered jump fires as soon as the dash/hurt ends
        _animator.SetBool("IsGrounded", _isGrounded);
    }

    private void UpdateJumpTimers()
    {
        // Coyote: refilled every frame we stand on ground, drains once we leave it.
        // "&& !IsJumping": right after takeoff the ground check can still touch the ground for a
        // frame or two; refilling then would allow a second jump mid-air.
        if (_isGrounded && !IsJumping)
        {
            _coyoteTimer = _coyoteTime;
            _doubleJumpUsed = false;
        }
        else
            _coyoteTimer -= Time.deltaTime;

        _jumpBufferTimer -= Time.deltaTime;
    }

    // A jump happens when BOTH are true: "pressed recently" (buffer) and "allowed to jump" (coyote).
    // This single check covers normal jumps, ledge forgiveness and early presses before landing.
    private void TryConsumeBufferedJump()
    {
        if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
        {
            // If the button was already released (quick tap, or a buffered press let go before landing),
            // the release event came before the jump existed, so apply the short-hop cut right away.
            float jumpVelocity = _jumpHeld ? _jumpForce : _jumpForce * _jumpCutMultiplier;
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpVelocity);
            Sfx.Play("jump", transform.position, 1f, 1f, 0.08f);
            _jumpBufferTimer = 0f;   // use the press only once
            _coyoteTimer = 0f;       // no second jump from the same grace window
        }
    }

    // Using FixedUpdate for physics-based movement to ensure consistent behavior regardless of frame rate
    private void FixedUpdate()
    {
        if (_isRespawning) return;
        if (_controlLocked)
        {
            // Cutscene-ish moments (doors, resting): stand still, but gravity still works.
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            _animator.SetFloat("Speed", 0f);
            ApplyJumpGravity();
            return;
        }
        if (IsHurt)
        {
            // No control while hurt: the knockback velocity plays out under normal gravity.
            ApplyJumpGravity();
            return;
        }
        if (IsRooted)
        {
            // Caught in a net: can't walk, but still falls.
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            _animator.SetFloat("Speed", 0f);
            ApplyJumpGravity();
            return;
        }
        if (IsParrying)
        {
            // Planted while parrying on the ground; in the air, keep momentum.
            if (_isGrounded) _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            ApplyJumpGravity();
            return;
        }
        if (_isDashing)
        {
            // Dash owns the velocity: straight line, no gravity.
            _rb.gravityScale = 0f;
            _rb.linearVelocity = new Vector2(_dashDirection * _dashSpeed, 0f);
            return;
        }
        Move();
        ApplyJumpGravity();
    }

    private float _afterimageTimer;

    // Phase 8: Esc / Start pauses; Tab / M / Select opens the map. Menus close themselves (MenuInput.Back).
    public void OnPause(InputValue value)
    {
        if (value.isPressed && !PauseMenu.IsOpen && !MapScreen.IsOpen && !IsDead) PauseMenu.Open();
    }

    public void OnMap(InputValue value)
    {
        if (value.isPressed && !MapScreen.IsOpen && PauseMenu.CanOpen && !IsDead) MapScreen.OpenView();
    }

    public void OnDash(InputValue value) => DashInput(value.isPressed);

    // Also called by ShowcaseDirector (trailer capture) to play scripted input.
    public void DashInput(bool pressed)
    {
        if (TryStruggle(pressed)) return;
        if (!pressed || !CanAct || _isDashing || _dashCooldownTimer > 0f) return;
        if (!_isGrounded && !_canAirDash) return;

        // Dash where the stick points; if neutral, where we're facing.
        _dashDirection = Mathf.Abs(_moveInput.x) > 0.1f ? Mathf.Sign(_moveInput.x) : Mathf.Sign(transform.localScale.x);
        _isDashing = true;
        Sfx.Play("dash", transform.position);
        _dashTimer = _dashDuration;
        _dashCooldownTimer = _dashCooldown * _stats.DashCooldown;   // Light Feet
        if (!_isGrounded) _canAirDash = false;
    }

    private void UpdateDashTimers()
    {
        if (_isGrounded) _canAirDash = true;
        _dashCooldownTimer -= Time.deltaTime;

        if (_isDashing)
        {
            _afterimageTimer -= Time.deltaTime;
            if (_afterimageTimer <= 0f)
            {
                _afterimageTimer = 0.035f;
                PlayerFx.Afterimage(_sprite);
            }
            _dashTimer -= Time.deltaTime;
            if (_dashTimer <= 0f)
                _isDashing = false;   // FixedUpdate resumes normal movement + gravity next step
        }
    }

    // Heavier gravity on the way down + a terminal velocity.
    private void ApplyJumpGravity()
    {
        _rb.gravityScale = IsFalling ? _baseGravityScale * _fallGravityMultiplier : _baseGravityScale;
        if (_rb.linearVelocity.y < -_maxFallSpeed)
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -_maxFallSpeed);
    }

    // Called automatically by Unity's Input System
    public void OnMove(InputValue value) => MoveInput(value.Get<Vector2>());

    // Also called by ShowcaseDirector (trailer capture) to play scripted input.
    public void MoveInput(Vector2 input)
    {
        _moveInput = input;

        // While netted, waggling the stick left/right struggles free (like mashing a button).
        float sign = Mathf.Abs(_moveInput.x) > 0.5f ? Mathf.Sign(_moveInput.x) : 0f;
        if (sign != 0f && sign != _lastMoveSign) TryStruggle(true);
        if (sign != 0f) _lastMoveSign = sign;

        // Pressing UP (like Hollow Knight's benches) counts as "interact".
        bool up = _moveInput.y > 0.7f && Mathf.Abs(_moveInput.x) < 0.5f;
        if (up && !_upHeld) _interactPressedTime = Time.time;
        _upHeld = up;
    }

    // Interact action (E / gamepad north).
    public void OnInteract(InputValue value)
    {
        if (TryStruggle(value.isPressed)) return;
        if (value.isPressed) _interactPressedTime = Time.time;
    }

    // Hearths etc. ask: "was interact pressed just now?" A press is used up once.
    public bool ConsumeInteract(float window = 0.2f)
    {
        if (Time.time - _interactPressedTime > window) return false;
        _interactPressedTime = float.NegativeInfinity;
        return true;
    }

    public void OnJump(InputValue value) => JumpInput(value.isPressed);

    // Also called by ShowcaseDirector (trailer capture) to play scripted input.
    public void JumpInput(bool pressed)
    {
        _jumpHeld = pressed;
        if (TryStruggle(pressed)) return;
        if (pressed)
        {
            if (TryDoubleJump()) return;
            _jumpBufferTimer = _jumpBufferTime;   // remember the press; Update decides if/when to jump
        }
        else if (IsJumping)
        {
            // Released while still rising: cut the jump short (variable jump height).
            // Requires the Jump action's "Press And Release" interaction, otherwise releases never arrive.
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * _jumpCutMultiplier);
        }
    }

    // Ember Wings (Phase 6): one extra jump in the air, once the ledge-grace (coyote) time is over.
    private bool TryDoubleJump()
    {
        if (!_stats.HasDoubleJump || _doubleJumpUsed || _isGrounded || _coyoteTimer > 0f) return false;
        if (!CanAct || _isDashing || _isAttacking) return false;
        _doubleJumpUsed = true;
        _jumpBufferTimer = 0f;
        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _jumpHeld ? _doubleJumpForce : _doubleJumpForce * _jumpCutMultiplier);
        if (_stats.Updraft) _canAirDash = true;
        ProgressionArt art = ProgressionArt.Instance;
        OneShotEffect.Spawn(art != null ? art.Wings : null, transform.position + Vector3.down * 0.45f, 16f, 40);
        Sfx.Play("wings", transform.position, 1f, 1f, 0.06f);
        return true;
    }

    // ---------------- Fireball / Mend (Phase 6) ----------------

    public void OnFireball(InputValue value) => FireballInput(value.isPressed);

    // Also called by ShowcaseDirector (trailer capture) to play scripted input.
    public void FireballInput(bool pressed)
    {
        if (TryStruggle(pressed)) return;
        if (!pressed || !CanAct || _isDashing || !_stats.HasFireball || Time.time < _nextFireballTime) return;
        if (!_ember.TrySpend(_fireballCost))
        {
            NoEmber();
            return;
        }
        PublishEmber();
        CancelAttack();
        _nextFireballTime = Time.time + _fireballCooldown;
        _animator.SetTrigger("Attack");
        Vector2 at = (Vector2)transform.position + new Vector2(Facing * 0.6f, 0.15f);
        Fireball.Spawn(this, at, Facing, _stats.FireballDamage, _stats.FireballBurst);
    }

    // Ember Mend skill: spend embers to heal a heart.
    public void OnHeal(InputValue value)
    {
        if (TryStruggle(value.isPressed)) return;
        if (!value.isPressed || !CanAct || !_stats.CanMend) return;
        if (_health.CurrentHealth >= _health.MaxHealth) return;
        if (!_ember.TrySpend(_stats.MendCost))
        {
            NoEmber();
            return;
        }
        PublishEmber();
        _recoverable.Clear();
        _health.Heal(1);
        CombatFx fx = CombatFx.Instance;
        CombatFx.Play(fx != null ? fx.Sparkle : null, transform.position + Vector3.up * 0.6f, false, transform);
        Sfx.Play("mend", transform.position);
    }

    private void NoEmber()
    {
        Sfx.Play("fizzle", transform.position);
        if (Time.time < _nextNoEmberNotice) return;
        _nextNoEmberNotice = Time.time + 4f;
        Notice.Show("Not enough embers. Land hits and perfect parries to gather them.", NoticeStyle.Alert, 2.5f);
    }

    private void Move()
    {
        _rb.linearVelocity = new Vector2(_moveInput.x * _moveSpeed, _rb.linearVelocity.y);
        _animator.SetFloat("Speed", Mathf.Abs(_moveInput.x));

        // Flip the player's sprite based on movement direction
        if (_moveInput.x > 0)
            transform.localScale = new Vector3(1, 1, 1);
        else if (_moveInput.x < 0)
            transform.localScale = new Vector3(-1, 1, 1);
    }

    // Footsteps every `_stepDistance` units walked on the ground; a landing thud after a real fall.
    [Header("Audio")]
    [SerializeField] private float _stepDistance = 1.15f;
    private float _stepTravel;
    private bool _wasGroundedForAudio = true;
    private float _fallSpeed;

    private void UpdateFootsteps()
    {
        Vector2 v = _rb.linearVelocity;
        if (!_isGrounded)
        {
            _fallSpeed = Mathf.Min(_fallSpeed, v.y);
            _wasGroundedForAudio = false;
            return;
        }
        if (!_wasGroundedForAudio)
        {
            if (_fallSpeed < -6f) Sfx.Play("land", transform.position, Mathf.InverseLerp(-6f, -20f, _fallSpeed) * 0.6f + 0.4f);
            if (_fallSpeed < -7f && _groundCheck != null)
                PlayerFx.LandDust(_groundCheck.position, Mathf.InverseLerp(-7f, -20f, _fallSpeed));   // 5.6 Polish
            _stepTravel = _stepDistance * 0.5f;
        }
        _wasGroundedForAudio = true;
        _fallSpeed = 0f;
        if (_isDashing || Mathf.Abs(v.x) < 0.5f) { _stepTravel = Mathf.Min(_stepTravel, _stepDistance * 0.6f); return; }
        _stepTravel += Mathf.Abs(v.x) * Time.deltaTime;
        if (_stepTravel < _stepDistance) return;
        _stepTravel = 0f;
        Sfx.Play("step", transform.position, 1f, 1f, 0.1f);
    }

    // Checks if the player is currently touching the ground using a small circle overlap for jump logic
    private void CheckGround()
    {
        _isGrounded = Physics2D.OverlapCircle(_groundCheck.position, 0.1f, _groundLayer);
    }

    // Debugging aid: ground check circle, green when grounded, red in the air (no per-frame logging needed).
    private void OnDrawGizmosSelected()
    {
        if (_groundCheck != null)
        {
            Gizmos.color = _isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(_groundCheck.position, 0.1f);
        }
    }

    public void OnAttack(InputValue value) => AttackInput(value.isPressed);

    // Also called by ShowcaseDirector (trailer capture) to play scripted input.
    public void AttackInput(bool pressed)
    {
        if (TryStruggle(pressed)) return;
        if (!pressed || !CanAct || _combo.Length == 0) return;

        // Pressed during a hit: buffer it. The running hit starts the next one when it ends.
        // (Hits never overlap, so one hit's DisableHitbox() can't cut another short.)
        if (_isAttacking)
        {
            _attackQueued = true;
            return;
        }
        if (Time.time < _nextAttackTime) return;   // finisher cooldown

        // Pressed shortly after a hit ended: continue the combo. Otherwise start from hit 1.
        bool continues = _comboIndex >= 0 && _comboIndex < _combo.Length - 1
                         && Time.time - _lastStepEndTime <= _comboGraceTime;
        StartAttack(continues ? _comboIndex + 1 : 0);
    }

    private void StartAttack(int index)
    {
        _attackRoutine = StartCoroutine(AttackRoutine(index));
    }

    // One combo hit: startup (wind-up) -> active (hitbox on) -> recovery.
    private IEnumerator AttackRoutine(int index)
    {
        AttackStep step = _combo[index];
        _isAttacking = true;
        _attackQueued = false;
        _animator.SetTrigger(step.AnimatorTrigger);

        yield return new WaitForSeconds(step.Startup);
        EnableHitbox(step);
        Sfx.Play("swing", transform.position, 1f, 1f + 0.07f * index);
        yield return new WaitForSeconds(step.Active);
        DisableHitbox();
        yield return new WaitForSeconds(step.Recovery * _stats.SwingRecovery);   // Quick Draw

        _isAttacking = false;
        _attackRoutine = null;
        _comboIndex = index;
        _lastStepEndTime = Time.time;

        bool wasFinisher = index == _combo.Length - 1;
        if (wasFinisher)
        {
            _comboIndex = -1;
            _nextAttackTime = Time.time + _finisherCooldown;
        }
        else if (_attackQueued && CanAct)
        {
            StartAttack(index + 1);   // buffered press: chain straight into the next hit
        }
    }

    private void EnableHitbox(AttackStep step)
    {
        bool finisher = System.Array.IndexOf(_combo, step) == _combo.Length - 1;
        int damage = step.Damage + (finisher ? _stats.FinisherBonus : 0);
        float posture = step.PostureDamage * _stats.PostureMultiplier;
        if (_stats.EmberSurge && _ember.IsFull) damage += 1;                 // Ember Surge
        if (_emberBladeReady) { damage += 2; posture *= 2f; }                // Ember Blade
        _swingIsFinisher = finisher;
        if (_hitbox != null) _hitbox.Configure(damage, step.Knockback, posture);

        // 5.6: the hitbox matches the slash you SEE (reach ~1.5 units, the finisher ~2), so you can hit
        // from outside an enemy's body instead of having to walk into it.
        int index = System.Array.IndexOf(_combo, step);
        var shape = SwingShape(index, finisher);
        if (_attackHitbox.TryGetComponent(out BoxCollider2D box))
        {
            box.size = shape.size;
            box.offset = Vector2.zero;
        }
        _attackHitbox.SetActive(true);
        // Always "in front" in local space; the parent's localScale.x flip mirrors it when facing left.
        _attackHitbox.transform.localPosition = shape.centre;
        PlayerFx.Slash(transform, finisher ? 3 : index % 2 == 0 ? 1 : 2, shape.slashAt);
    }

    // Hitbox centre/size and where the slash sprite's centre goes, per swing (local space, facing right).
    private static (Vector2 centre, Vector2 size, Vector2 slashAt) SwingShape(int index, bool finisher)
    {
        if (finisher) return (new Vector2(1.1f, 0.05f), new Vector2(1.8f, 1.4f), new Vector2(1.0f, 0f));
        return index % 2 == 0
            ? (new Vector2(0.88f, 0.1f), new Vector2(1.35f, 1.15f), new Vector2(0.75f, 0.06f))
            : (new Vector2(0.88f, -0.05f), new Vector2(1.35f, 1.15f), new Vector2(0.75f, -0.06f));
    }

    public void DisableHitbox()
    {
        _attackHitbox.SetActive(false);
    }

    private void CancelAttack()
    {
        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = null;
        _isAttacking = false;
        _attackQueued = false;
        _comboIndex = -1;
        DisableHitbox();
    }

    // 5.6: Settings → Parry timing (Story / Normal / Hard / Extreme) + skill bonuses.
    private int _parryLevel = -1;

    private void ApplyParryTuning()
    {
        _parryLevel = Settings.Current.ParryDifficulty;
        ParryDifficulty.Tune(_parry, _parryLevel, _stats.PerfectWindowBonus);
    }

    // 5.6 DIRECTIONAL PARRY: Mira deflects only what comes at her FRONT (hits from straight above count).
    // Story timing forgives it.
    private bool Faces(DamageInfo info)
    {
        if (!ParryDifficulty.Directional(_parryLevel)) return true;
        float dx = info.SourcePosition.x - transform.position.x;
        return Mathf.Abs(dx) < 0.35f || Mathf.Sign(dx) == Facing;
    }

    // ---------------- Hurt ----------------

    private readonly DamageScaler _ngDamage = new DamageScaler();

    public override bool TakeDamage(DamageInfo info)
    {
        if (IsInvulnerable) { _hasPendingHit = false; return false; }   // dash, i-frames or respawning
        if (ShowcaseDirector.AutoParry && info.Parryable && !IsDead && !_isRespawning)
        {
            // trailer capture: turn to the attack and perfect-parry it (the late-grace path, so it animates)
            float side = Mathf.Sign(info.SourcePosition.x - transform.position.x);
            if (side != 0f) transform.localScale = new Vector3(side, 1f, 1f);
            _isDashing = false;
            _pendingHit = info;
            _hasPendingHit = true;
            StartParry();
            if (!_hasPendingHit) return false;
            _hasPendingHit = false;
        }
        if (ShowcaseDirector.GodMode) return false;
        bool front = info.Parryable && Faces(info);
        if (front && IsParrying)
        {
            ResolveParry(info);
            return false;                               // deflected: the hit didn't land
        }
        if (info.Parryable && !front && IsParrying)
            ParryFeedback.Label(transform.position + Vector3.up * 1.3f, "BEHIND!", ParryFeedback.Danger);
        if (front)
        {
            if (_hasPendingHit)
            {
                if (ReferenceEquals(info.Receiver, _pendingHit.Receiver))
                {
                    // the same attack again (melee/projectile re-check each step): wait out the grace
                    if (Time.time - _pendingHitAt < _parry.LateGrace) return false;
                    _hasPendingHit = false;
                    _lastParryableHitAt = Time.time;
                    return ApplyHit(_pendingHit);
                }
                ApplyPendingHit();                      // a different attack: the held one lands first
                if (IsInvulnerable || IsDead) return false;
            }
            else if (CanLateParry)
            {
                _pendingHit = info;
                _hasPendingHit = true;
                _pendingHitAt = Time.time;
                return false;
            }
            _lastParryableHitAt = Time.time;
        }
        return ApplyHit(info);
    }

    private bool CanLateParry => CanAct && !_isDashing && !IsGuardBroken && _parry.CanStartWithin(Time.time, _parry.LateGrace);

    private void ApplyPendingHit()
    {
        _hasPendingHit = false;
        if (IsInvulnerable || IsDead) return;           // dashed out of it in time
        _lastParryableHitAt = Time.time;
        ApplyHit(_pendingHit);
    }

    private bool ApplyHit(DamageInfo info)
    {
        _recoverable.Clear();                           // a real hit makes recoverable hearts permanent
        info.Amount = _ngDamage.Scale(info.Amount, NewGamePlusRules.DamageMultiplier(Progress.NewGamePlus));   // NG+
        info.Amount = _stats.ReduceDamage(info.Amount);  // Thick Cloak
        if (_stats.SecondWind && !_secondWindUsed && info.Amount >= _health.CurrentHealth)
        {
            _secondWindUsed = true;                      // once per rest: survive on 1 heart
            info.Amount = _health.CurrentHealth - 1;
            Notice.Show("Second Wind!", NoticeStyle.Alert, 1.5f);
            Sfx.Play("mend", transform.position, 1f, 0.8f);
        }
        if (info.Amount > 0 && !base.TakeDamage(info)) return false;
        if (IsDead) return true;                         // Die() takes over

        Sfx.Play("hurt", transform.position);
        RoomLighting.Pulse(0.6f);   // 5.6: a colour-fringe kick when she's hit
        _hurtTimer = _hurtStunTime;
        _invulnerableTimer = _invulnerabilityTime;
        CancelAttack();
        _jumpBufferTimer = 0f;

        // Knocked away from the source and a bit upward; face the attacker.
        float dir = info.DirectionTo(transform.position);
        _rb.linearVelocity = new Vector2(dir * info.Knockback, _hurtLift);
        transform.localScale = new Vector3(-dir, 1f, 1f);
        _animator.SetTrigger("Hurt");
        return true;
    }

    private void UpdateHurtTimers()
    {
        _hurtTimer -= Time.deltaTime;
        _invulnerableTimer -= Time.deltaTime;

        // Blink while invulnerable after a hit (not while dashing or hidden for respawn).
        if (_sprite != null && !_isRespawning)
        {
            bool blinking = _invulnerableTimer > 0f && !_isDashing;
            _sprite.enabled = !blinking || Mathf.Repeat(_invulnerableTimer, _blinkInterval * 2f) < _blinkInterval;
        }
    }

    // ---------------- Parry ----------------

    public void OnParry(InputValue value) => ParryInput(value.isPressed);

    // Also called by ShowcaseDirector (trailer capture) to play scripted input.
    public void ParryInput(bool pressed)
    {
        if (TryStruggle(pressed)) return;
        if (!pressed) return;
        // pressed just after a hit already landed: tell the player they were late (guide on)
        if (Time.time - _lastParryableHitAt < 0.35f && !_hasPendingHit)
        {
            _lastParryableHitAt = float.NegativeInfinity;
            ParryFeedback.Label(transform.position + Vector3.up * 1.3f, "LATE", ParryFeedback.Danger);
        }
        _parryBufferedAt = Time.time;
        StartParry();
    }

    private void StartParry()
    {
        if (!CanAct || _isDashing || IsGuardBroken) return;
        if (_hasPendingHit)
        {
            // facing the held hit (or turning to face it with the stick) is required, like any parry
            if (Mathf.Abs(_moveInput.x) > 0.3f) transform.localScale = new Vector3(Mathf.Sign(_moveInput.x), 1f, 1f);
            // LATE GRACE: the hit arrived a moment ago and is still waiting: a perfect parry after all
            _hasPendingHit = false;
            _parryBufferedAt = float.NegativeInfinity;
            _parry.ResolveLate(Time.time);
            CancelAttack();
            _animator.SetTrigger("Parry");
            ResolveParry(_pendingHit, ParryResult.Perfect);
            return;
        }
        if (!_parry.TryStart(Time.time)) return;
        _parryBufferedAt = float.NegativeInfinity;
        // 5.6: holding a direction turns her to guard that side (directional parry).
        if (Mathf.Abs(_moveInput.x) > 0.3f) transform.localScale = new Vector3(Mathf.Sign(_moveInput.x), 1f, 1f);
        CancelAttack();                                  // parry can cancel an attack (defence first)
        _animator.SetTrigger("Parry");
        Sfx.Play("parry_ready", transform.position, 0.55f, Random.Range(0.95f, 1.05f));   // the press registered
    }

    // A parryable hit arrived while the parry window was open.
    private void ResolveParry(DamageInfo info, ParryResult result = ParryResult.None)
    {
        if (result == ParryResult.None) result = _parry.Resolve(Time.time);   // also re-arms almost at once
        bool perfect = result == ParryResult.Perfect;

        Vector2 contact = Vector2.Lerp(transform.position, info.SourcePosition, 0.5f) + Vector2.up * 0.2f;
        // Who reacts: the attacking enemy (posture, stagger), or a projectile (bounces back / breaks).
        IParryReceiver receiver = info.Receiver;
        CombatFx fx = CombatFx.Instance;

        if (!perfect)
        {
            _guard.Add(_guardPerImperfect * _stats.GuardFill);   // Iron Stance
            if (_guard.IsBroken)
            {
                GuardBreak(info, contact);
                return;
            }
        }

        if (perfect)
        {
            _guard.Relieve(_guardPerfectRelief);
            receiver?.OnParried(true, _perfectParryPosture * _stats.ParryPosture, transform.position);   // Counterweight
            if (_stats.EmberBlade && !_emberBladeReady)
            {
                _emberBladeReady = true;   // the next sword hit is empowered
                ParryFeedback.Label(transform.position + Vector3.up * 1.6f, "EMBER BLADE", ParryFeedback.Gold);
            }
            if (_stats.SunParry) SunFlare(contact, info.Source);
            if (_stats.Riposte && info.Source != null && info.Source != this && !info.Source.IsDead)
                info.Source.TakeDamage(new DamageInfo(1, transform.position, 3f) { Source = this });
            if (_ember.Add(1)) PublishEmber();
            HitStop.Freeze(_perfectParryFreeze);
            CombatFx.Play(fx != null ? fx.PerfectParry : null, contact);
            Sfx.Play("parry_perfect", contact, 1f, 1f, 0.03f);
            ParryFeedback.Perfect(contact, _sprite);
        }
        else
        {
            receiver?.OnParried(false, _imperfectParryPosture, transform.position);

            // Recoverable damage: costs hearts, but they can be won back by landing hits. Never lethal.
            int damage = Mathf.Min(info.Amount, _health.CurrentHealth - 1);
            if (damage > 0 && _health.TakeDamage(damage))
            {
                _recoverable.Add(damage, _health.MaxHealth - _health.CurrentHealth);
                PublishHealthNow();
            }
            float dir = info.DirectionTo(transform.position);
            _rb.linearVelocity = new Vector2(dir * _imperfectPushback, _rb.linearVelocity.y);
            _invulnerableTimer = Mathf.Max(_invulnerableTimer, 0.2f);   // the same attack can't hit twice
            CombatFx.Play(fx != null ? fx.ImperfectParry : null, contact);
            Sfx.Play("parry_imperfect", contact);
            HitStop.Freeze(_imperfectParryFreeze);
            ParryFeedback.Imperfect(contact);
            ParryFeedback.Label(transform.position + Vector3.up * 1.3f, "EARLY", new Color(0.85f, 0.85f, 0.95f));
        }

#if UNITY_EDITOR
        Debug.Log(perfect ? "PERFECT parry" : "Imperfect parry");
#endif
        EventBus<ParryEvent>.Publish(new ParryEvent { Perfect = perfect, Position = contact });
    }

    // Too many imperfect parries in a row: the guard shatters and THIS hit lands in full.
    private void GuardBreak(DamageInfo info, Vector2 contact)
    {
        _parry.Cancel();
        _hasPendingHit = false;
        _parryBufferedAt = float.NegativeInfinity;
        CombatFx fx = CombatFx.Instance;
        CombatFx.Play(fx != null ? fx.PostureBreak : null, contact);
        Sfx.Play("posture_break", contact, 1f, 1.25f);
        HitStop.Freeze(_parryHitStop);
        Notice.Show("Guard broken!", NoticeStyle.Alert, 1.2f);
        info.Parryable = false;
        TakeDamage(info);
        _hurtTimer = Mathf.Max(_hurtTimer, _hurtStunTime * 1.6f);
        EventBus<ParryEvent>.Publish(new ParryEvent { Perfect = false, Position = contact });
    }

    private void UpdateGuard()
    {
        _guard.Tick(Time.deltaTime);
        if (Mathf.Abs(_guard.Normalized - _guardShown) > 0.005f) PublishGuard();
    }

    private void PublishGuard()
    {
        _guardShown = _guard.Normalized;
        EventBus<PlayerGuardChangedEvent>.Publish(new PlayerGuardChangedEvent { Normalized = _guard.Normalized, Broken = _guard.IsBroken });
    }

    // Our attack landed: progress towards winning back a recoverable heart.
    // 5.6 skill-tree state
    private bool _emberBladeReady, _swingIsFinisher;

    // Sun Parry: a perfect parry flares out, staggering every other foe nearby.
    private void SunFlare(Vector2 at, Entity parried)
    {
        ParryFeedback.Shockwave(at, new Color(1f, 0.75f, 0.3f, 0.9f), 4.5f, 0.35f);
        foreach (Collider2D c in Physics2D.OverlapCircleAll(at, 3.2f))
        {
            if (!c.CompareTag("Enemy") || !c.TryGetComponent(out Enemy e) || e == parried || e.IsDead) continue;
            e.Posture.Add(25f);
            e.OnParried(false, 0f, at);
        }
    }

    private void OnAttackLanded(Entity target)
    {
        if (_emberBladeReady && target != null)
        {
            _emberBladeReady = false;
            ParryFeedback.Shockwave(target.transform.position, ParryFeedback.Gold, 1.8f, 0.2f);
        }
        if (_stats.EmberEdge && _swingIsFinisher && target != null)
        {
            _swingIsFinisher = false;   // once per swing
            if (_ember.Add(1)) PublishEmber();
        }
        if (_stats.Executioner && target is Enemy fallen && fallen.IsDead && fallen.WasExecuted && _health.CurrentHealth < _health.MaxHealth)
        {
            _health.Heal(1);
            Sfx.Play("mend", transform.position, 0.8f, 1.2f);
        }
        if (target != null)
        {
            Sfx.Play("hit", target.transform.position, 1f, 1f, 0.08f);
            // 5.6 Polish: every landed hit freezes for a few frames (longer on the killing blow) and throws sparks
            Vector2 at = Vector2.Lerp(target.transform.position, transform.position, 0.3f) + Vector2.up * 0.25f;
            HitStop.Freeze(target.IsDead ? 0.09f : 0.045f);
            ParryFeedback.Rays(at, target.IsDead ? 12 : 6, new Color(1f, 0.95f, 0.8f));
            ParryFeedback.Shockwave(at, new Color(1f, 1f, 1f, 0.8f), target.IsDead ? 1.6f : 0.9f, 0.12f);
            if (target.IsDead) CameraShake.Shake(0.12f, 0.1f);
        }
        if (_recoverable.RegisterHit())
            _health.Heal(1);                             // raises HealthChanged -> HUD (recoverable already decremented)
        if (target != null && ++_hitsTowardEmber >= _hitsPerEmber)
        {
            _hitsTowardEmber = 0;
            if (_ember.Add(1)) PublishEmber();
        }
    }

    // ---------------- Death & respawn ----------------

    // Called by Entity when HealthComponent raises Died.
    // The player is NOT destroyed (camera, UI need it): announce the death, play it, then respawn.
    // With a WorldManager (ExternalRespawn) the world reloads the last hearth's room and calls RespawnAt;
    // without one (test scenes) she respawns at her start position.
    public override void Die()
    {
        Debug.Log("Player died.");
        Sfx.Play("death", transform.position, 1f, 1f, 0f);
        EventBus<PlayerDiedEvent>.Publish(new PlayerDiedEvent());
        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        _isRespawning = true;
        CancelAttack();
        _isDashing = false;
        _hurtTimer = 0f;
        _rb.linearVelocity = Vector2.zero;
        _rb.simulated = false;                  // freeze: no gravity, no collisions
        _animator.SetTrigger("Hurt");

        yield return new WaitForSeconds(0.4f);  // let the hit read
        PlayerFx.DeathBurst(transform.position + Vector3.up * 0.1f);
        if (_sprite != null) _sprite.enabled = false;
        if (ExternalRespawn) yield break;       // the WorldManager takes it from here
        yield return new WaitForSeconds(_respawnDelay);
        RespawnAt(_spawnPoint, 1f);
    }

    // Back to life at `position`, full health, briefly invulnerable.
    public void RespawnAt(Vector2 position, float facing)
    {
        StopAllCoroutines();
        _isRespawning = true;
        transform.position = position;
        _rb.position = position;
        transform.localScale = new Vector3(facing < 0f ? -1f : 1f, 1f, 1f);
        _rb.simulated = true;
        _rb.linearVelocity = Vector2.zero;
        _recoverable.Clear();
        _parry.Cancel();
        _hasPendingHit = false;
        _guard.EndBreak();
        _root.Clear();
        _health.ResetHealth();                  // raises HealthChanged -> HUD refills
        _secondWindUsed = false;
        _invulnerableTimer = _respawnInvulnerability;
        _isRespawning = false;
        _controlLocked = false;
        _lastSafePosition = position;
        if (_sprite != null) _sprite.enabled = true;
        PlayerFx.Gather(transform.position + Vector3.up * 0.1f);

        EventBus<PlayerRespawnedEvent>.Publish(new PlayerRespawnedEvent());
    }

    // ---------------- World (Phase 5) ----------------

    // Instantly move (room doors, hazard respawn). Cancels whatever she was doing.
    public void Teleport(Vector2 position, float facing, Vector2 velocity)
    {
        transform.position = position;
        _rb.position = position;
        _rb.linearVelocity = velocity;
        if (facing != 0f) transform.localScale = new Vector3(Mathf.Sign(facing), 1f, 1f);
        CancelAttack();
        _isDashing = false;
        _parry.Cancel();
        _hasPendingHit = false;
        _jumpBufferTimer = 0f;
        _coyoteTimer = 0f;
        _groundedTime = 0f;
        _root.Clear();
        _lastSafePosition = position;
    }

    // No player control (but physics still runs). Used while fading between rooms and resting.
    public void SetControlLocked(bool locked)
    {
        _controlLocked = locked;
        if (!locked) return;
        CancelAttack();
        _isDashing = false;
        _parry.Cancel();
        _hasPendingHit = false;
        _jumpBufferTimer = 0f;
    }

    // Physics off: while the room is being swapped there's no floor to stand on.
    public void SetFrozen(bool frozen)
    {
        if (frozen) _rb.linearVelocity = Vector2.zero;
        _rb.simulated = !frozen;
    }

    // Resting at a hearth: full health, recoverable hearts settled, net gone.
    public void RestoreFull()
    {
        _secondWindUsed = false;
        _recoverable.Clear();
        _guard.EndBreak();
        _root.Clear();
        _health.ResetHealth();
    }

    // Thorns / falling into a pit: damage that ignores i-frames, dashing and parries.
    // Returns true if she survived (the world then puts her back on safe ground).
    public bool HazardHit(int damage)
    {
        if (_isRespawning || IsDead) return false;
        if (ShowcaseDirector.GodMode) damage = 0;    // trailer capture: thorns still bounce her back, but never kill
        _recoverable.Clear();
        Sfx.Play("thorns", transform.position);
        _health.TakeDamage(damage);              // lethal -> Died -> Die()
        if (IsDead) return false;
        CancelAttack();
        _isDashing = false;
        _invulnerableTimer = _invulnerabilityTime;
        _animator.SetTrigger("Hurt");
        return true;
    }

    private void UpdateSafeGround()
    {
        bool standing = _isGrounded && !IsJumping && !_isRespawning && !_controlLocked;
        _groundedTime = standing ? _groundedTime + Time.deltaTime : 0f;
        if (_groundedTime > 0.15f && !HazardZone.IsNear(transform.position, 1.2f))
            _lastSafePosition = transform.position;
    }

    // ---------------- Net (Phase 4) ----------------

    // Called by a trapper's net AFTER its damage landed (dodged or parried nets never get here).
    public bool TryNet(float duration)
    {
        if (IsDead || _isRespawning) return false;
        _root.Apply(duration);
        CancelAttack();
        _isDashing = false;
        _parry.Cancel();
        _hasPendingHit = false;
        _jumpBufferTimer = 0f;
        if (_netOverlay != null) _netOverlay.enabled = true;
        return true;
    }

    // Any action button while netted = one struggle. Returns true if the press was used up.
    private bool TryStruggle(bool pressed)
    {
        if (!IsRooted || !pressed) return false;
        _root.Struggle();
        if (_netOverlay != null)   // little shake so mashing feels like it does something
            _netOverlay.transform.localPosition = NetOverlayPosition + new Vector3(Random.Range(-0.05f, 0.05f), 0f, 0f);
        return true;
    }

    private void UpdateNet()
    {
        _root.Tick(Time.deltaTime);
        if (_netOverlay == null || !_netOverlay.enabled) return;
        Sprite[] frames = CombatFx.Instance != null ? CombatFx.Instance.NetTrap : null;
        if (frames != null && frames.Length > 0)
            _netOverlay.sprite = frames[(int)(Time.time * _netOverlayFps) % frames.Length];
    }

    private void OnNetReleased()
    {
        if (_netOverlay != null) _netOverlay.enabled = false;
        if (!_isRespawning) CombatFx.Play(CombatFx.Instance != null ? CombatFx.Instance.Poof : null, transform.position);
    }

    // The net is drawn by a child SpriteRenderer created here (no prefab change needed).
    private static readonly Vector3 NetOverlayPosition = new Vector3(0f, 0.15f, 0f);

    private SpriteRenderer CreateNetOverlay()
    {
        var go = new GameObject("NetOverlay");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = NetOverlayPosition;
        go.transform.localScale = new Vector3(1.1f, 1.25f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = (_sprite != null ? _sprite.sortingOrder : 0) + 1;
        sr.enabled = false;
        return sr;
    }

    protected override void OnDestroy()
    {
        if (_root != null) _root.Released -= OnNetReleased;
        if (_health != null) _health.HealthChanged -= PublishHealth;
        if (_hitbox != null) _hitbox.Hit -= OnAttackLanded;
        base.OnDestroy();
    }
}
