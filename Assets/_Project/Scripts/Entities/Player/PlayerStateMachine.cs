using UnityEngine;

public enum PlayerState
{
    Idle,
    Running,
    Jumping,
    Falling,
    Dashing,
    Parrying,
    Rooted,
    Hurt,
    Dead
}

// PlayerStateMachine is responsible for managing the player's current state based on input and physics conditions,
// separating state logic from the PlayerController which handles input and movement. 
public class PlayerStateMachine : MonoBehaviour
{
    private PlayerState _currentState;
    public PlayerState CurrentState => _currentState;

    private PlayerController _controller;

    private void Awake()
    {
        _controller = GetComponent<PlayerController>();
        TransitionTo(PlayerState.Idle);
    }

    private void Update()
    {
        UpdateState();
    }

    private void UpdateState()
    {
        // "Any State" transitions, highest priority first: Dead > Hurt > Rooted > Parrying > Dashing.
        if ((_controller.IsDead || _controller.IsRespawning) && _currentState != PlayerState.Dead)
        {
            TransitionTo(PlayerState.Dead);
            return;
        }
        if (_controller.IsHurt && _currentState != PlayerState.Hurt && _currentState != PlayerState.Dead)
        {
            TransitionTo(PlayerState.Hurt);
            return;
        }

        if (_controller.IsRooted && _currentState != PlayerState.Rooted
            && _currentState != PlayerState.Hurt && _currentState != PlayerState.Dead)
        {
            TransitionTo(PlayerState.Rooted);
            return;
        }

        if (_controller.IsParrying && _currentState != PlayerState.Parrying && _currentState != PlayerState.Dead)
        {
            TransitionTo(PlayerState.Parrying);
            return;
        }

        // A dash can start from any grounded/airborne state, so check it before the switch.
        if (_controller.IsDashing && _currentState != PlayerState.Dashing
            && _currentState != PlayerState.Hurt && _currentState != PlayerState.Dead)
        {
            TransitionTo(PlayerState.Dashing);
            return;
        }

        switch (_currentState)
        {
            // At most ONE transition per frame (else-if), checked in priority order:
            // airborne states first, then ground states.
            case PlayerState.Idle:
                if (_controller.IsJumping)
                    TransitionTo(PlayerState.Jumping);
                else if (_controller.IsFalling)
                    TransitionTo(PlayerState.Falling);
                else if (_controller.IsMoving)
                    TransitionTo(PlayerState.Running);
                break;

            case PlayerState.Running:
                if (_controller.IsJumping)
                    TransitionTo(PlayerState.Jumping);
                else if (_controller.IsFalling)
                    TransitionTo(PlayerState.Falling);
                else if (!_controller.IsMoving)
                    TransitionTo(PlayerState.Idle);
                break;

            case PlayerState.Jumping:
                if (_controller.IsFalling)
                    TransitionTo(PlayerState.Falling);
                else if (_controller.IsGrounded && !_controller.IsJumping)
                    // landed on a ledge while still rising (never started falling)
                    TransitionTo(_controller.IsMoving ? PlayerState.Running : PlayerState.Idle);
                break;

            case PlayerState.Dashing:
                if (!_controller.IsDashing)
                {
                    if (!_controller.IsGrounded)
                        TransitionTo(PlayerState.Falling);
                    else
                        TransitionTo(_controller.IsMoving ? PlayerState.Running : PlayerState.Idle);
                }
                break;

            case PlayerState.Parrying:
                if (!_controller.IsParrying)
                    TransitionTo(!_controller.IsGrounded ? PlayerState.Falling
                               : _controller.IsMoving ? PlayerState.Running : PlayerState.Idle);
                break;

            case PlayerState.Rooted:
                if (!_controller.IsRooted)
                    TransitionTo(_controller.IsGrounded ? PlayerState.Idle : PlayerState.Falling);
                break;

            case PlayerState.Falling:
                if (_controller.IsGrounded)
                    TransitionTo(_controller.IsMoving ? PlayerState.Running : PlayerState.Idle);
                break;

            case PlayerState.Hurt:
                if (!_controller.IsHurt)
                    TransitionTo(_controller.IsGrounded ? (_controller.IsMoving ? PlayerState.Running : PlayerState.Idle)
                                                        : PlayerState.Falling);
                break;

            case PlayerState.Dead:
                // Leaves only when the respawn has finished.
                if (!_controller.IsDead && !_controller.IsRespawning)
                    TransitionTo(PlayerState.Idle);
                break;
        }
    }

    public void TransitionTo(PlayerState newState)
    {
        if (_currentState == newState) return;

        OnExit(_currentState);
        _currentState = newState;
        OnEnter(newState);

        Debug.Log($"PlayerState → {newState}");
    }

    private void OnEnter(PlayerState state)
    {
        switch (state)
        {
            case PlayerState.Dead:
                // Death is announced by PlayerController.Die() (single source of truth).
                break;
        }
    }

    private void OnExit(PlayerState state)
    {
        // cleanup per state if needed
    }
}