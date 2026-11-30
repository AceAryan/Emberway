# Combat

`Scripts/Components/DamageInfo.cs`, `Scripts/Systems/AttackStep.cs`, `Scripts/Systems/AttackHitbox.cs`, `Scripts/Entities/Player/PlayerController.cs`, `Scripts/Entities/Enemies/Enemy.cs`, `Scripts/UI/HealthHUD.cs`

## Damage model

```mermaid
flowchart LR
    AH[AttackHitbox<br/>player combo] -->|DamageInfo| E[Enemy.TakeDamage]
    EN[Enemy contact<br/>overlap check] -->|DamageInfo| P[PlayerController.TakeDamage]
    E --> HC1[HealthComponent]
    P -->|unless invulnerable| HC2[HealthComponent]
    HC2 -->|HealthChanged| P -->|PlayerHealthChangedEvent| HUD[HealthHUD]
```

`DamageInfo { Amount, SourcePosition, Knockback }`. Knockback pushes the target away from `SourcePosition` horizontally. `Entity.TakeDamage(DamageInfo)` returns whether damage was applied; `TakeDamage(int)` is a convenience overload.

## Player combo

| Hit | Trigger | Damage | Startup | Active | Recovery | Knockback |
|---|---|---|---|---|---|---|
| 1 palm | `Attack` | 1 | 0.0625 | 0.125 | 0.0625 | 2 |
| 2 rising palm | `Attack2` | 1 | 0.0625 | 0.125 | 0.0625 | 2 |
| 3 spinning kick | `Attack3` | 2 | 0.125 | 0.125 | 0.125 | 9 |

- Values are `AttackStep` entries in `PlayerController._combo` (Inspector-editable). Each clip lasts startup + active + recovery.
- **Input buffer:** a press during a hit queues the next hit, which starts when the current one ends. Hits never overlap.
- **Grace window:** a press within `_comboGraceTime` (0.25 s) after a hit ends continues the combo. Otherwise the combo restarts at hit 1.
- **Finisher cooldown:** `_finisherCooldown` (0.35 s) after hit 3.
- The hitbox is enabled only during *Active*, configured per step (`AttackHitbox.Configure`). Each activation hits each enemy once.
- Getting hurt cancels the combo.

## Player hurt

| Parameter | Default | Behaviour |
|---|---|---|
| `_hurtStunTime` | 0.25 s | No control. Knockback plays out under gravity |
| `_invulnerabilityTime` | 1 s | Damage ignored, sprite blinks every `_blinkInterval` (0.08 s) |
| `_hurtLift` | 5 | Upward knockback speed |

`IsInvulnerable` = post-hit invulnerability **or dashing** (dash = dodge) **or respawning**. The player faces the attacker when hit.

## Death and respawn (interim)
`Die()` publishes `PlayerDiedEvent` and starts `RespawnRoutine`: freeze (Rigidbody not simulated), hide after 0.4 s, wait `_respawnDelay` (1.2 s), move to the spawn point (the position at `Awake`), restore full health, 1.5 s invulnerability, publish `PlayerRespawnedEvent`. `GameManager`: `PlayerDiedEvent` → GameOver, `PlayerRespawnedEvent` → Playing. Phase 5 replaces the spawn point with checkpoints.

## Enemies
- **Pass-through:** each enemy calls `Physics2D.IgnoreCollision` between its body collider and the player's body collider ([ADR 0004](../Decisions/0004-contact-damage.md)).
- **Contact damage:** every physics step, `Collider2D.Distance(...).isOverlapped` against the player deals `_damage` with `_contactKnockback` (7). The player's invulnerability prevents repeated hits.
- **Hit reaction:** white flash (`_hitFlashTime` 0.08 s). Knockback hits also stun the enemy (`_hurtStunTime` 0.25 s), which suspends `FixedUpdateBehavior` so the knockback velocity plays out.

## Health HUD
`HUD` canvas (Screen Space Overlay, Scale With Screen Size, reference 640×360) → `Hearts` (`HealthHUD`). One heart per max HP (player max = 5), full/empty sprites from `ui_hearts.png`, lost hearts pop to 1.5× for 0.2 s. Driven solely by `PlayerHealthChangedEvent`; the player publishes its initial health in `Start`.

## Setup
Run **Emberway → Setup → Phase 2 Combat (Animations + HUD)** once per project/scene. It creates the `Attack2`, `Attack3` and `Hurt` clips and Animator states/triggers, sets the player's max health and builds the HUD.
