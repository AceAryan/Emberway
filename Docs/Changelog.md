# Changelog

## Phase 5 — World

### Added
- `Core` scene (persistent: player, dragon, camera, HUD, managers) + one additive room scene at a time. `WorldManager`: boot, doors, rest, death, hazards, pits; `ScreenFader`. [ADR 0008](Decisions/0008-scene-per-room.md).
- Text room layouts (`World/Rooms/*.txt`, `RoomLayout` parser) and **Emberway → Setup → Phase 5 World** / **World → Rebuild Rooms** (`WorldBuilder`): autotiled ground `Tilemap` with composite collider, planks, thorns, decor, enemies, doors, hearths, signs, build scene list. `PlayFromRoom`: Play in a room scene boots through Core.
- `Room`, `RoomDoor`, `Hearth`, `HazardZone`, `DragonCaptiveSpot`, `ProximityText`, `CompanionDirector`.
- Save system: `SaveData`, `SaveSerializer`, `SaveStore` (atomic write, `.bak` fallback), `GameSession`, `WorldFlags`. **World → Delete Save / Open Save Folder**. [ADR 0009](Decisions/0009-json-save-files.md).
- Events `RoomEnteredEvent`, `HearthRestedEvent`, `GameSavedEvent`.
- Player: `Teleport`, `SetControlLocked`, `SetFrozen`, `RestoreFull`, `HazardHit`, `RespawnAt`, `ExternalRespawn`, `LastSafePosition`, interact via UP or the `Interact` action (`ConsumeInteract`).
- Dragon: `JoinPlayer`, `MakeCaptive`; it joins Mira only after being rescued in the Clearing (flag `dragon_rescued`).
- Art: forest tileset (32-frame autotile), plank, thorns, tree, far tree, bush, grass, hut, sign, hearth (unlit/lit), prompt; forest palette.
- Rooms: Hut, Forest_01, Forest_02, Forest_03, Hollow, Clearing, Forest_04. `WorldTests` (11 tests).
- Enemies: calm enemies can't see Mira behind them beyond `_hearingRange`.

### Changed
- Player death: respawn location is decided by the world (last hearth) when a `WorldManager` exists; test scenes keep respawn-at-start.
- `Interact` action: Hold interaction removed (instant press).
- `Emberway` assembly references `Unity.Cinemachine` (confiner per room).

### Removed
- `CheckpointReachedEvent` (replaced by `HearthRestedEvent`).


## Phase 4 — Enemy AI & companion

### Added
- AI core (`Scripts/AI`): `StateMachine`, `IState`, `State<TOwner>`, `AttackSequence`. `Ballistics`, `RootStatus`, `SpriteAnimationClock`. `AiCoreTests` (14 tests).
- `Enemy` state machine with shared Patrol / Attack / Stunned states, `DecideState()`, `OnAttackPhase`, ledge/wall checks (`CanWalk`), lose-interest range, `Entangle`. `EnemyAttack` data (Body / Melee / Projectile, `Unblockable`). Gold/red telegraph glints. [ADR 0007](Decisions/0007-enemy-state-machine.md).
- `TrapperEnemy`: net lob at Mira or the dragon, club swing, grab and carry a netted dragon. `GunnerEnemy`: aimed pellet, unblockable point-blank blast.
- `Projectile` / `NetProjectile`: self-moving, overlap-checked; dodge, perfect parry reflects (into enemies), imperfect parry breaks.
- Player net root (`INettable`, `RootStatus`, mash any action/waggle to escape, net overlay), `PlayerState.Rooted`.
- `DragonCompanion`: follow, teleport catch-up, cheer, netted, carried, freed by attacking the net (`IStrikeable`).
- `IParryReceiver`, `INettable`, `IStrikeable`; `DamageInfo.ParryReceiver`. Events `EnemyDefeatedEvent`, `DragonCapturedEvent`.
- `SpriteAnimator` + `SpriteAnimationSet` for AI characters. [ADR 0006](Decisions/0006-code-driven-sprite-animation.md).
- `CombatFx`: telegraphs, poof, sparkle, blast, net, pellet, net trap. `OneShotEffect` flip and follow.
- `PostureComponent._barHeight`.
- Art: hound (idle, run, lunge), trapper club and carry, gunner blast, dragon cheer and struggle, `fx_{telegraph_parry,telegraph_danger,poof,sparkle,blast}`, `proj_{net,pellet,net_trap}`; palette `DANGER`, `HOUND`.
- Enemy perception (`AI/Awareness`): sight height, line of sight, memory, territory box around spawn, aggro when hit, Alert state with `fx_alert` `!`, ReturnHome state that resets health and posture. Trapper only grabs a netted dragon inside its territory.
- Prefabs `Hound`, `Trapper`, `Gunner`, `BabyDragon`; **Emberway → Setup → Phase 4 Enemies & Dragon**. Test course: hounds in section 4, hunter camp section 6.

### Changed
- `PatrolEnemy` renamed to `HoundEnemy` (same script GUID) and rebuilt on the state machine. `UpdateBehavior`/`FixedUpdateBehavior` replaced by states. Enemy hit flash is a red tint (sprites are white-based now).
- Parries notify `DamageInfo.Receiver` (`IParryReceiver`) instead of casting the source to `Enemy`.
- Sorting orders: ground 0, enemies 3, dragon 4, Mira 5, projectiles 30, effects 40.

### Fixed
- Enemies walked and lunged off platform edges.
- Mira and enemies stuck to walls when pressing into them mid-air (frictionless `PhysicsMaterials.Frictionless` on bodies).
- Enemies chased the player onto other platforms and floors, and ignored the player until hit (replaced range-only detection with perception + territory).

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
