using UnityEngine;

public class PatrolEnemy : Enemy
{
    [Header("Patrol Settings")]
    [SerializeField] private float _patrolDistance = 4f;
    [Tooltip("When chasing, stop moving if the player is horizontally closer than this (prevents jitter right under the player).")]
    [SerializeField] private float _chaseStopDistance = 0.1f;

    private Vector2 _startPosition;
    private int _patrolDirection = 1;
    private float _moveDirection;      // decided in Update, applied in FixedUpdate
    private Rigidbody2D _rb;

    protected override void Awake()
    {
        base.Awake();
        _startPosition = transform.position;
        _rb = GetComponent<Rigidbody2D>();
    }

    // Decide where to go (every frame).
    protected override void UpdateBehavior()
    {
        _moveDirection = IsPlayerInRange() ? ChaseDirection() : PatrolDirection();

        // Face the way we move (children, if any, mirror with us).
        if (_moveDirection != 0)
            transform.localScale = new Vector3(Mathf.Sign(_moveDirection), 1, 1);
    }

    // Move there (every physics step).
    protected override void FixedUpdateBehavior()
    {
        _rb.linearVelocity = new Vector2(_moveDirection * _moveSpeed, _rb.linearVelocity.y);
    }

    private float PatrolDirection()
    {
        // Derive the direction from WHICH SIDE of the start point we're on, instead of toggling it.
        // Toggling every frame while out of range made the enemy jitter in place after a chase.
        float offset = transform.position.x - _startPosition.x;
        if (offset >= _patrolDistance)
            _patrolDirection = -1;      // past the right edge: go left
        else if (offset <= -_patrolDistance)
            _patrolDirection = 1;       // past the left edge: go right
        // inside the range: keep going the same way
        return _patrolDirection;
    }

    private float ChaseDirection()
    {
        float dx = _player.position.x - transform.position.x;
        if (Mathf.Abs(dx) < _chaseStopDistance) return 0f;
        return Mathf.Sign(dx);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();   // detection range circle
        // Patrol range (uses the current position before Play, the spawn point during Play)
        Vector3 center = Application.isPlaying ? (Vector3)_startPosition : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(center + Vector3.left * _patrolDistance, center + Vector3.right * _patrolDistance);
    }
}
