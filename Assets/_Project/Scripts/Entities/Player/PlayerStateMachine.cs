using UnityEngine;

public enum PlayerState
{
    Idle,
    Running,
    Jumping,
    Falling,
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

            case PlayerState.Falling:
                if (_controller.IsGrounded)
                    TransitionTo(_controller.IsMoving ? PlayerState.Running : PlayerState.Idle);
                break;

            case PlayerState.Hurt:
                // will handle later when we add health
                break;

            case PlayerState.Dead:
                // nothing allowed in dead state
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