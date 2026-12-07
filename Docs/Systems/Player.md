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
| Parry | Right mouse / gamepad left shoulder | `OnParry(InputValue)`: opens the parry window (see [Combat](Combat.md)) |
| Attack | Left mouse / Enter / gamepad West | `OnAttack(InputValue)`: 3-hit combo (see [Combat](Combat.md)) |
| Interact | E / gamepad North (also: pressing UP) | `OnInteract(InputValue)`: rest at a hearth (`ConsumeInteract`, see [World](World.md)) |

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
| *any* | → Dead (dead or respawning) |
| *any* except Dead | → Hurt (hurt stun active) |
| *any* except Hurt/Dead | → Rooted (caught in a net) |
| *any* except Dead | → Parrying (parry window open) |
| *any* except Hurt/Dead | → Dashing (when a dash starts) |
| Parrying | → Idle / Running / Falling when the window closes or a parry resolves |
| Idle | → Jumping (rising), → Falling, → Running (moving) |
| Running | → Jumping (rising), → Falling, → Idle (not moving) |
| Jumping | → Falling, → Idle / Running (landed while rising) |
| Dashing | → Falling (airborne) or Idle / Running (grounded) when the dash ends |
| Falling | → Idle / Running (grounded) |
| Rooted | → Idle (grounded) or Falling when the net is gone |
| Hurt | → Idle / Running (grounded) or Falling when the stun ends |
| Dead | → Idle when the respawn completes |

## Attack, hurt, death
See [Combat](Combat.md): the 3-hit combo (`AttackStep` data, input buffer), hurt knockback and invulnerability (also while dashing), and respawn at the start position. Input is ignored while hurt, rooted or respawning (`CanAct`); while rooted, presses struggle instead (see Combat → Net root). The player GameObject is never destroyed. With a `WorldManager` the respawn point is the last hearth (`ExternalRespawn`, `RespawnAt`); see [World](World.md) for doors, hazards and the control-lock API.
