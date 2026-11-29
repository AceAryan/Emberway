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
    [SerializeField] private GameObject _attackHitbox;
    [SerializeField] private float _attackDuration = 0.3f;
    [Tooltip("Minimum time between attacks. Kept >= Attack Duration so swings never overlap.")]
    [SerializeField] private float _attackCooldown = 0.4f;

    private Rigidbody2D _rb;
    private Vector2 _moveInput;
    private bool _isGrounded;
    private Animator _animator;
    private float _nextAttackTime;
    public bool IsGrounded => _isGrounded;
    public bool IsMoving => Mathf.Abs(_moveInput.x) > 0.1f;
    public bool IsFalling => _rb.linearVelocity.y < -0.1f;
    public bool IsJumping => _rb.linearVelocity.y > 0.1f;

    protected override void Awake()
    {
        base.Awake(); // Call Entity's Awake to initialize HealthComponent
        _rb = GetComponent<Rigidbody2D>();
        _animator = GetComponent<Animator>();
    }

    private void Update()
    {
        CheckGround();
        _animator.SetBool("IsGrounded", _isGrounded);
    }

    // Using FixedUpdate for physics-based movement to ensure consistent behavior regardless of frame rate
    private void FixedUpdate()
    {
        Move();
    }

    // Called automatically by Unity's Input System
    public void OnMove(InputValue value)
    {
        _moveInput = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed && _isGrounded)
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _jumpForce);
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
        // TODO (you): Phase 0 Task 5 - this logs 50-200 times per second. Remove it.
        Debug.Log($"IsGrounded: {_isGrounded}");
    }

    // debugging aid to visualize the ground check area in the editor
    private void OnDrawGizmosSelected()
    {
        if (_groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(_groundCheck.position, 0.1f);
        }
    }

    public void OnAttack(InputValue value)
    {
        if (!value.isPressed) return;

        // Cooldown: ignore presses until the previous swing has fully finished.
        // Without it, a second coroutine would start while the first is running, and the first
        // one's DisableHitbox() would cut the second swing short.
        if (Time.time < _nextAttackTime) return;
        _nextAttackTime = Time.time + _attackCooldown;

        _animator.SetTrigger("Attack");
        StartCoroutine(AttackRoutine());
    }

    // Runs in the Editor whenever a value changes in the Inspector.
    private void OnValidate()
    {
        _attackCooldown = Mathf.Max(_attackCooldown, _attackDuration);
    }

    private IEnumerator AttackRoutine()
    {
        EnableHitbox();
        yield return new WaitForSeconds(_attackDuration);
        DisableHitbox();
    }
    public void EnableHitbox()
    {
        _attackHitbox.SetActive(true);
        _attackHitbox.transform.localPosition = new Vector3(0.5f, 0, 0);
    }

    public void DisableHitbox()
    {
        _attackHitbox.SetActive(false);
    }

    // Called by Entity when HealthComponent raises Died.
    // The player is NOT destroyed (camera, UI, respawn need it); we just announce the death.
    public override void Die()
    {
        Debug.Log("Player died.");
        EventBus<PlayerDiedEvent>.Publish(new PlayerDiedEvent());
    }
}