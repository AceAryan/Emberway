# Player

`Scripts/Entities/Player/PlayerController.cs`, `PlayerStateMachine.cs`, `Scripts/Systems/AttackHitbox.cs`

## Components on the Player GameObject
`Rigidbody2D`, `Collider2D`, `Animator`, `PlayerInput`, `HealthComponent`, `PlayerController`, `PlayerStateMachine`. Children: `GroundCheck`, `AttackHitbox` (trigger collider, inactive by default).

## Input
`PlayerInput` uses **Send Messages** with `Assets/InputSystem_Actions.inputactions`. Actions map to methods by name:

| Action | Bindings | Method |
|---|---|---|
| Move | WASD / arrows / left stick | `OnMove(InputValue)`: caches horizontal input |
| Jump | Space / gamepad South | `OnJump(InputValue)`: buffers the press, cuts the jump on release. Uses a *Press And Release* interaction, so the method is also called on release (`isPressed == false`) |
| Dash | Left Shift / gamepad right shoulder | `OnDash(InputValue)` |
| Attack | Left mouse / Enter / gamepad West | `OnAttack(InputValue)`: `Attack` trigger + hitbox coroutine, rate-limited by cooldown |

The template's unused `Sprint` action is also bound to Left Shift. It has no receiver and does nothing.

## Movement
- Horizontal velocity is set in `FixedUpdate` from cached input.
- Ground detection: `Physics2D.OverlapCircle` at `GroundCheck` (radius 0.1) against the `Ground` layer, evaluated in `Update`. The gizmo is green when grounded and red when airborne.
- Facing: `transform.localScale.x = ±1`. Children (including `AttackHitbox`) mirror with the parent.

## Jump feel

| Parameter | Default | Behaviour |
|---|---|---|
| `_coyoteTime` | 0.1 s | A jump is still allowed this long after leaving the ground. Refilled only while grounded and not rising |
| `_jumpBufferTime` | 0.12 s | A press this long before landing is executed on landing |
| `_jumpCutMultiplier` | 0.5 | Upward velocity multiplier when Jump is released while rising (also applied immediately if Jump was already released when the jump fires) |
| `_fallGravityMultiplier` | 1.6 | `gravityScale` multiplier while falling |
| `_maxFallSpeed` | 20 | Terminal fall velocity |

A jump fires in `Update` when `jumpBufferTimer > 0 && coyoteTimer > 0`. Both timers are then zeroed.

## Dash

| Parameter | Default |
|---|---|
| `_dashSpeed` | 18 |
| `_dashDuration` | 0.15 s |
| `_dashCooldown` | 0.4 s (from dash start) |

Direction is the horizontal input, or the facing direction when the input is neutral. During a dash, `FixedUpdate` sets velocity to `(dir × speed, 0)` with `gravityScale = 0`. One air dash is allowed per airtime and refilled on landing. Buffered jumps wait until the dash ends.

## State machine
`PlayerStateMachine` derives `PlayerState` from controller queries (`IsMoving`, `IsJumping`, `IsFalling`, `IsGrounded`, `IsDashing`). It is observational: animation is driven separately by Animator parameters. At most one transition happens per frame.

| State | Exits (priority order) |
|---|---|
| *any* except Hurt/Dead | → Dashing (when a dash starts) |
| Idle | → Jumping (rising), → Falling, → Running (moving) |
| Running | → Jumping (rising), → Falling, → Idle (not moving) |
| Jumping | → Falling, → Idle / Running (landed while rising) |
| Dashing | → Falling (airborne) or Idle / Running (grounded) when the dash ends |
| Falling | → Idle / Running (grounded) |
| Hurt, Dead | Reserved (Phase 2) |

## Attack
`OnAttack` is ignored until `_attackCooldown` has elapsed (`OnValidate` keeps cooldown ≥ `_attackDuration`, so swings never overlap). `AttackRoutine` activates the hitbox for `_attackDuration` seconds at local position `(0.5, 0)`. `AttackHitbox.OnTriggerEnter2D` damages colliders tagged `Enemy` through `Entity.TakeDamage`.

## Death
`Die()` is overridden to publish `PlayerDiedEvent`. The player GameObject is not destroyed.
