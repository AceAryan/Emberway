using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerController : Entity  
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

    [Header("Attack Combo")]
    [SerializeField] private GameObject _attackHitbox;
    [Tooltip("Hits of the combo in order. Each needs a matching Animator trigger and clip.")]
    [SerializeField] private AttackStep[] _combo =
    {
        new AttackStep { AnimatorTrigger = "Attack",  Damage = 1, Startup = 0.0625f, Active = 0.125f, Recovery = 0.0625f, Knockback = 2f },
        new AttackStep { AnimatorTrigger = "Attack2", Damage = 1, Startup = 0.0625f, Active = 0.125f, Recovery = 0.0625f, Knockback = 2f },
        new AttackStep { AnimatorTrigger = "Attack3", Damage = 2, Startup = 0.125f,  Active = 0.125f, Recovery = 0.125f,  Knockback = 9f },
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
    public bool IsGrounded => _isGrounded;
    public bool IsMoving => Mathf.Abs(_moveInput.x) > 0.1f;
    public bool IsFalling => _rb.linearVelocity.y < -0.1f;
    public bool IsJumping => _rb.linearVelocity.y > 0.1f;
    public bool IsDashing => _isDashing;
    public bool IsAttacking => _isAttacking;
    public bool IsHurt => _hurtTimer > 0f;
    public bool IsRespawning => _isRespawning;
    // Dash = dodge: dashing, the post-hit window and respawning all ignore damage.
    public bool IsInvulnerable => _invulnerableTimer > 0f || _isDashing || _isRespawning;
    private bool CanAct => !IsHurt && !_isRespawning && !IsDead;

    protected override void Awake()
    {
        base.Awake(); // Call Entity's Awake to initialize HealthComponent
        _rb = GetComponent<Rigidbody2D>();
        _animator = GetComponent<Animator>();
        _baseGravityScale = _rb.gravityScale;
        _sprite = GetComponent<SpriteRenderer>();
        if (_attackHitbox != null) _hitbox = _attackHitbox.GetComponent<AttackHitbox>();
        _spawnPoint = transform.position;
        if (_health != null) _health.HealthChanged += PublishHealth;
    }

    // Start runs after every Awake/OnEnable, so UI listeners are subscribed: send the initial health.
    private void Start()
    {
        if (_health != null) PublishHealth(_health.CurrentHealth, _health.MaxHealth);
    }

    protected override void OnDestroy()
    {
        if (_health != null) _health.HealthChanged -= PublishHealth;
        base.OnDestroy();
    }

    private void PublishHealth(int current, int max)
    {
        EventBus<PlayerHealthChangedEvent>.Publish(new PlayerHealthChangedEvent { Current = current, Max = max });
    }

    private void Update()
    {
        CheckGround();
        UpdateJumpTimers();
        UpdateDashTimers();
        UpdateHurtTimers();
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
            _coyoteTimer = _coyoteTime;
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
            _jumpBufferTimer = 0f;   // use the press only once
            _coyoteTimer = 0f;       // no second jump from the same grace window
        }
    }

    // Using FixedUpdate for physics-based movement to ensure consistent behavior regardless of frame rate
    private void FixedUpdate()
    {
        if (_isRespawning) return;
        if (IsHurt)
        {
            // No control while hurt: the knockback velocity plays out under normal gravity.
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

    public void OnDash(InputValue value)
    {
        if (!value.isPressed || !CanAct || _isDashing || _dashCooldownTimer > 0f) return;
        if (!_isGrounded && !_canAirDash) return;

        // Dash where the stick points; if neutral, where we're facing.
        _dashDirection = Mathf.Abs(_moveInput.x) > 0.1f ? Mathf.Sign(_moveInput.x) : Mathf.Sign(transform.localScale.x);
        _isDashing = true;
        _dashTimer = _dashDuration;
        _dashCooldownTimer = _dashCooldown;
        if (!_isGrounded) _canAirDash = false;
    }

    private void UpdateDashTimers()
    {
        if (_isGrounded) _canAirDash = true;
        _dashCooldownTimer -= Time.deltaTime;

        if (_isDashing)
        {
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
    public void OnMove(InputValue value)
    {
        _moveInput = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        _jumpHeld = value.isPressed;
        if (value.isPressed)
        {
            _jumpBufferTimer = _jumpBufferTime;   // remember the press; Update decides if/when to jump
        }
        else if (IsJumping)
        {
            // Released while still rising: cut the jump short (variable jump height).
            // Requires the Jump action's "Press And Release" interaction, otherwise releases never arrive.
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * _jumpCutMultiplier);
        }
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

    public void OnAttack(InputValue value)
    {
        if (!value.isPressed || !CanAct || _combo.Length == 0) return;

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
        yield return new WaitForSeconds(step.Active);
        DisableHitbox();
        yield return new WaitForSeconds(step.Recovery);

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
        if (_hitbox != null) _hitbox.Configure(step.Damage, step.Knockback);
        _attackHitbox.SetActive(true);
        // Always "in front" in local space; the parent's localScale.x flip mirrors it when facing left.
        _attackHitbox.transform.localPosition = new Vector3(0.5f, 0, 0);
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

    // ---------------- Hurt ----------------

    public override bool TakeDamage(DamageInfo info)
    {
        if (IsInvulnerable) return false;               // dash, i-frames or respawning
        if (!base.TakeDamage(info)) return false;
        if (IsDead) return true;                         // Die() takes over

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

    // ---------------- Death & respawn ----------------

    // Called by Entity when HealthComponent raises Died.
    // The player is NOT destroyed (camera, UI need it): announce the death, then respawn at the start.
    // Phase 5 replaces the start position with the last checkpoint.
    public override void Die()
    {
        Debug.Log("Player died.");
        EventBus<PlayerDiedEvent>.Publish(new PlayerDiedEvent());
        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        _isRespawning = true;
        CancelAttack();
        _isDashing = false;
        _hurtTimer = 0f;
        _rb.linearVelocity = Vector2.zero;
        _rb.simulated = false;                  // freeze: no gravity, no collisions
        _animator.SetTrigger("Hurt");

        yield return new WaitForSeconds(0.4f);  // let the hit read
        if (_sprite != null) _sprite.enabled = false;
        yield return new WaitForSeconds(_respawnDelay);

        transform.position = _spawnPoint;
        transform.localScale = Vector3.one;
        _rb.simulated = true;
        _rb.linearVelocity = Vector2.zero;
        _health.ResetHealth();                  // raises HealthChanged -> HUD refills
        _invulnerableTimer = _respawnInvulnerability;
        _isRespawning = false;
        if (_sprite != null) _sprite.enabled = true;

        EventBus<PlayerRespawnedEvent>.Publish(new PlayerRespawnedEvent());
    }
}