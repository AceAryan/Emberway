# Roadmap

Status: ✅ done · 🔨 in progress · ⬜ planned

| Phase | Focus | Key deliverables | Status |
|---|---|---|---|
| 0 | Foundation | Bug fixes, single death flow, event bus hardening, assembly definitions, EditMode tests, documentation | ✅ |
| 1 | Movement feel | Coyote time, jump buffering, variable jump height, dash, Cinemachine camera | ✅ |
| 2 | Combat core | Attack combo, hurt state with knockback and i-frames, enemy contact damage, health UI | ✅ |
| 3 | Deflect & posture | Parry window, posture/stagger meter, perfect-parry rewards, hit-stop | ⬜ |
| 4 | Enemy AI & companion | Enemy FSM framework, telegraphed attacks, hunter archetypes, dragon companion follow AI | ⬜ |
| 5 | World | Tilemap rooms, room transitions, save points, save/load, death & respawn | ⬜ |
| 6 | Progression | Dragon evolution stages (fireball, light, attack/defence), ability-gated areas, skill tree, ScriptableObject-driven data | ⬜ |
| 7 | Bosses | Boss framework (phases, attack patterns), first boss | ⬜ |
| 8 | Presentation | Menus, pause, world map, audio, VFX and game feel | ⬜ |
| 9 | Narrative | Dialogue and cutscene system | ⬜ |
| 10 | Release | NG+ (memento), polish, performance, build pipeline | ⬜ |

## Phase 0 — Foundation

- [x] Death flow: `HealthComponent.Died` → `Entity.Die()` (virtual) → single `PlayerDiedEvent` publisher
- [x] `GameManager` reacts to `PlayerDiedEvent` instead of re-publishing it; Boot no longer transitions re-entrantly
- [x] `EventBus` snapshot iteration, per-handler exception isolation, clear on play-mode start
- [x] `Emberway` runtime assembly and `Emberway.Tests.EditMode` test assembly; `HealthComponent` tests
- [x] Attack hitbox placed on the facing side
- [x] Patrol enemy direction derived from position (no jitter); physics in `FixedUpdate`
- [x] Attack cooldown prevents overlapping attack coroutines
- [x] `PlayerState.Jumping` reachable; one transition per frame
- [x] Remove per-frame logging

## Phase 1 — Movement feel

- [x] Coyote time and jump buffering
- [x] Variable jump height, fall gravity multiplier, max fall speed
- [x] Dash (cooldown, one air dash per airtime) and `Dashing` player state
- [x] Cinemachine follow camera via editor setup tool
- [ ] Dash animation / VFX (deferred to Phase 8 presentation)

## Phase 2 — Combat core

- [x] `DamageInfo` (amount, source, knockback); `HealthChanged` event
- [x] 3-hit combo (palm, rising palm, spinning-kick finisher) with input buffer, grace window and finisher cooldown
- [x] Player hurt: knockback, stun, blinking invulnerability; dash invulnerability
- [x] Enemy contact damage with player pass-through; enemy hit flash and knockback stun
- [x] Respawn at start on death (interim until checkpoints in Phase 5)
- [x] Heart HUD (5 hearts); health bar to be reconsidered with upgrades in Phase 6
- [x] Combo/hurt animations and HUD via setup tool
