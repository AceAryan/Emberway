# Bosses (Phase 7)

Each biome ends in a boss arena. Beating the boss grows the dragon and grants the biome's ability.

| Boss | Id | Room | Fighters | Reward |
|---|---|---|---|---|
| The Hunters ("They want their prize back") | `hunters` | `Forest_Boss` | Trapper + Gunner + Hound (health ×3, posture ×1.5) | Dragon stage 2, **Fireball**, 80 sparks |
| Gloomwing ("Mother of the Hollows") | `gloom` | `Gloom_Boss` | `GloomwingBoss` | Dragon stage 3, **Ember Wings**, 140 sparks |
| The Ashen Warden ("Keeper of the Heights") | `cinder` | `Cinder_Boss` | `AshenWardenBoss` | 200 sparks; opens the Realm Gateway |

| Piece | Where | Notes |
|---|---|---|
| Rules (pure, tested) | `Systems/Bosses.cs` | `BossPhases` (thresholds on health fraction, never go back), `BossDef`, `BossCatalog` (`BossTests`) |
| Base class | `Entities/Enemies/Boss.cs` | `Enemy` subclass: Dormant until the arena engages, Roar on each phase change, `DecideBossState()`; immune to hit stun, parry stun ×0.35, no spark drop |
| Arena | `World/BossArena.cs` | Built by the room builder from `boss:` + `x` cells. Engages when Mira is inside the bounds and > 4 units from every door; seals the doors (`RoomDoor.Sealed`, `ArenaSeal` thorn walls), shows `BossHUD`; on the last fighter's death: slow-motion, flag `boss_<id>`, unseal, sparks, notice, evolve, grant |
| HUD | `UI/BossHUD.cs` | Title card, health bar with a lagging chip, posture row for single bosses |
| Art | `Resources/BossArt.asset` | Seal, spore, lava blob, rock, shockwave, warning marker. Filled by **Emberway → Setup → Phase 7 Bosses & Biomes** (`Editor/BossSetupTool.cs`, also run by *Rebuild Rooms*) |

Dying in an arena reloads the last hearth's room, so a fight always restarts from scratch. A defeated boss's fighters are removed when the room loads (flag set).

## Fighters in an arena
`Enemy.JoinArena(arena, healthMult, postureMult)` scales the fighter and replaces normal perception: `PlayerDetected` = `Arena.Engaged`, territory and walk checks use the arena bounds, hit stun ×0.35 and parry stun ×0.7 (group bosses stay aggressive).

## Gloomwing
Flies (`Enemy.Flies`: zero gravity, steering via `FlyTowards`), hovers above Mira inside the arena.

| Attack | Kind | Timing (windup/active/recovery, cooldown) | Notes |
|---|---|---|---|
| Dive | Body | 0.85 / 0.6 / 0.9, cd 2.4 (−0.4 per phase) | Swoops through Mira's position |
| Volley | Projectile | 0.7 / 0.3 / 0.7, cd 3.2 (−0.5 per phase) | 3 spores (5 from phase 2); parryable |
| Shriek | Melee, **unblockable** | 0.9 / 0.35 / 0.8, cd 5 | Phase ≥ 2. 5.5 × 4.5 box: dash out |
| Spore rain | Projectile, **unblockable** | 1.0 / 0.4 / 1.0, cd 7 | Phase 3. Spores fall from the ceiling |

Posture break: she falls to the floor (`fallen`, gravity on) for a finisher.

## Ashen Warden
A stone golem that stalks Mira.

| Attack | Kind | Timing | Notes |
|---|---|---|---|
| Slam | Melee | 0.95 (−0.12 per phase) / 0.25 / 0.8, cd 1.6 | Parryable; in phase 3 a slam is followed by a stomp |
| Stomp | Projectile, **unblockable** | 1.0 / 0.3 / 0.9, cd 4.5 | Two shockwaves along the floor: jump them |
| Charge | Body | 0.85 / 0.8 / 0.9, cd 3.5 | Lunge at 11 |
| Rock rain | **unblockable** | 1.1 / 0.3 / 1.0, cd 8 | Phase ≥ 2. `FallingRock.Drop`: warning marker 0.9 s, then a rock |

## Player guard
Bosses hit often, so Mira now has a guard meter (`PlayerController`, a `PostureMeter`): imperfect parries add 34, perfect parries remove 20, it decays after 1.2 s. Full guard = **guard break**: the hit goes through and parrying is blocked for 1.1 s. `GuardHUD` shows it under the health bar; `PlayerGuardChangedEvent`.

## Adding a boss
1. Add a `BossDef` to `BossCatalog` (id, title, rewards).
2. Derive from `Boss`, declare attacks, implement `DecideBossState()` and `OnPhaseChanged(phase)`.
3. Add art, a clip table and a prefab entry in `BossSetupTool`, and a case in `WorldBuilder.BuildBossArena`.
4. Write an arena room with `boss: <id>` and one `x` per fighter.
