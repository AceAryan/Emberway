# Changelog

## Phase 3 — Deflect & posture

### Added
- Parry (`Parry` action: right mouse / gamepad left shoulder): 0.3 s window, perfect within 0.12 s. Perfect: no damage, 40 posture to the attacker, +1 ember, hit-stop and effect. Imperfect: non-lethal recoverable damage, 10 posture, pushback. `PlayerState.Parrying`.
- `RecoverableHealth`: imperfect-parry hearts are restored every 2 landed hits and lost on any unblocked hit.
- `PostureMeter` / `PostureComponent` / `PostureBar`: posture with decay, 2 s break (stagger, harmless, tinted) and a lethal finisher on the next player hit.
- `EmberMeter` and `EmberHUD` (5 pips). Recoverable hearts in `HealthHUD`. Shared `IconRow`.
- `HitStop`, `OneShotEffect`, `CombatFx` (Resources asset).
- `DamageInfo.Source`, `PostureDamage`, `Parryable`; `AttackStep.PostureDamage` (10/10/25); `AttackHitbox.Hit` event.
- `PatrolEnemy` telegraphed, parryable lunge attack (wind-up 0.55 s, lunge 0.22 s, recovery 0.6 s).
- Enemy `Stun`/`OnStunned`, `OnParried`, `BuildContactDamage`, `TelegraphTint`. Decisions pause while stunned.
- Events: `EmberChangedEvent`, `ParryEvent`; `PlayerHealthChangedEvent.Recoverable`.
- Art: `mira_parry`, `fx_parry_perfect`, `fx_parry_imperfect`, `fx_posture_break`, `ui_heart_recoverable`, `ui_ember`.
- **Emberway → Setup → Phase 3 Parry & Posture** editor tool.
- `CombatMeterTests` (11 tests). [ADR 0005](Decisions/0005-pure-rule-classes.md).

## Phase 2 — Combat core

### Added
- `DamageInfo` struct; `Entity.TakeDamage(DamageInfo)` returns whether damage applied. `HealthComponent.HealthChanged(current, max)`, and `TakeDamage` returns a bool.
- 3-hit combo (`AttackStep` data: trigger, damage, startup/active/recovery, knockback) with input buffering, 0.25 s grace window and 0.35 s finisher cooldown. Replaces the single attack and its cooldown.
- Player hurt state: knockback, 0.25 s stun, 1 s blinking invulnerability. Dashing is invulnerable. `PlayerState.Hurt`/`Dead` are now used.
- Respawn at the start position on death (`PlayerRespawnedEvent`). `GameManager` returns to `Playing`.
- Enemy contact damage, player/enemy pass-through, enemy hit flash and knockback stun ([ADR 0004](Decisions/0004-contact-damage.md)).
- `PlayerHealthChangedEvent` and heart `HealthHUD` (player max health 5).
- Art: Mira `attack2`, `attack3`, `hurt` sheets and `ui_hearts`.
- **Emberway → Setup → Phase 2 Combat** editor tool (clips, Animator wiring, max health, HUD).
- `Emberway` and `Emberway.Editor` assemblies reference `UnityEngine.UI`.

## Phase 1 — Movement feel

### Added
- Coyote time (0.1 s) and jump buffering (0.12 s).
- Variable jump height (release cut ×0.5, also applied to quick taps and released buffered jumps), fall gravity multiplier (×1.6) and max fall speed (20).
- Dash: Left Shift / gamepad right shoulder, speed 18, duration 0.15 s, cooldown 0.4 s, one air dash per airtime. New `Dash` input action; `Jump` action reports releases.
- `PlayerState.Dashing`.
- Cinemachine 3.1.4 and the **Emberway → Setup → Player Camera (Cinemachine)** editor tool (`Emberway.Editor` assembly).

## Phase 0 — Foundation

### Changed
- `HealthComponent` exposes a `Died` event and `ResetHealth()`. It no longer checks the `Player` tag or publishes global events. Negative damage and heal amounts are ignored.
- `Entity` subscribes to `HealthComponent.Died` and calls the virtual `Die()`, so enemies are now destroyed at 0 HP.
- `PlayerController.Die()` publishes `PlayerDiedEvent` (sole publisher) without destroying the player.
- `GameManager` subscribes to `PlayerDiedEvent` → `GameOver`. `GameOver` no longer publishes `PlayerDiedEvent`, which removes a potential infinite loop. Boot → MainMenu is no longer triggered from inside `OnEnter`. Same-state transitions are ignored.
- `PlayerStateMachine` no longer publishes `PlayerDiedEvent`.
- `EventBus.Publish` iterates a snapshot and isolates handler exceptions. All buses are cleared at play-mode start (`EventBusRegistry`).

### Fixed
- Attack hitbox spawned behind the player when facing left (local position was flipped on top of the parent's scale flip).
- `PatrolEnemy` jittered in place after a chase (direction toggled every frame while out of range). Direction is now derived from the side of the spawn point. Enemy velocity moved to `FixedUpdate` (`Enemy.FixedUpdateBehavior`), and the enemy faces its movement direction.
- Rapid attacks cut each other short (overlapping coroutines). Added `_attackCooldown` (≥ attack duration).
- `PlayerState.Jumping` was unreachable. State checks now make at most one transition per frame.
- Removed per-frame `IsGrounded` logging. The ground-check gizmo reflects the state instead.

### Added
- `Tools/ArtGen` Python pixel-art pipeline.
- Heroine **Mira** sprite sheets (idle, run, jump, attack), replacing the placeholder Kai.
- **Baby dragon** stage 1 sprites (idle, walk).
- **Hunter** sprites, trapper and gunner variants (idle, walk, attack).
- `.meta` generation for new sprite sheets (pre-sliced pixel-art import settings).
- `Docs/Story.md`.
- `Emberway.asmdef` runtime assembly.
- `Emberway.Tests.EditMode` assembly with `HealthComponentTests`.
- `Docs/` technical documentation.

## Pre-Phase 0
- Initial prototype: player movement, jump, attack hitbox, patrol enemy, EventBus, GameManager FSM, HealthComponent.
