# Roadmap

Status: ✅ done · 🔨 in progress · ⬜ planned

| Phase | Focus | Key deliverables | Status |
|---|---|---|---|
| 0 | Foundation | Bug fixes, single death flow, event bus hardening, assembly definitions, EditMode tests, documentation | ✅ |
| 1 | Movement feel | Coyote time, jump buffering, variable jump height, dash, Cinemachine camera | ✅ |
| 2 | Combat core | Attack combo, hurt state with knockback and i-frames, enemy contact damage, health UI | ✅ |
| 3 | Deflect & posture | Parry window, posture/stagger meter, perfect-parry rewards, hit-stop | ✅ |
| 4 | Enemy AI & companion | Enemy FSM framework, telegraphed attacks, hunter archetypes, dragon companion follow AI | ✅ |
| 5 | World | Tilemap rooms, room transitions, save points, save/load, death & respawn | ✅ |
| 5.5 | Polish pass (playtest feedback) | Hunter-gated rescue, parry timing, notices, hints, synthesized audio, lighting/parallax/particles, storybook cutscenes | ✅ |
| 6 | Progression | Dragon evolution stages, abilities (fireball, candle light, ember wings), ability-gated areas, sparks currency, skill tree, heart shards | ✅ |
| 7 | Bosses & biomes | Boss framework, three bosses, player guard, Gloom Hollows / Cinder Heights / Realm Gateway, three new enemies | ✅ |
| 8 | Presentation | Title screen with save slots, pause, settings and key rebinding, world map, fast travel, music, dash/death VFX | ✅ |
| 9 | Narrative | Dialogue with portraits, conversations in rooms and boss fights, evolution and peak cutscenes, the gate finale and credits | ✅ |
| 10 | Release | New Game+ (the memento), performance pass, release build menu, playtest checklist | ✅ |
| 5.6 | Polish | Enemy death animations, juice and fixes from playtesting | ⬜ |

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
- [x] Dash VFX: afterimages (Phase 8)

## Phase 2 — Combat core

- [x] `DamageInfo` (amount, source, knockback); `HealthChanged` event
- [x] 3-hit combo (palm, rising palm, spinning-kick finisher) with input buffer, grace window and finisher cooldown
- [x] Player hurt: knockback, stun, blinking invulnerability; dash invulnerability
- [x] Enemy contact damage with player pass-through; enemy hit flash and knockback stun
- [x] Respawn at start on death (replaced by hearth respawn in Phase 5)
- [x] Heart HUD (5 hearts); health bar to be reconsidered with upgrades in Phase 6
- [x] Combo/hurt animations and HUD via setup tool

## Phase 3 — Deflect & posture

- [x] Parry input and window: perfect (0.12 s) vs imperfect (0.3 s) parry
- [x] Imperfect parry → recoverable hearts, won back by landing hits
- [x] Posture meter (decay, break, stagger) on enemies, with world-space posture bar
- [x] Posture break finisher (lethal next hit on normal enemies)
- [x] Perfect parry rewards: posture damage, ember meter (HUD), hit-stop + effects
- [x] Telegraphed, parryable lunge for PatrolEnemy (interim parry target)
- [x] Parry animation, CombatFx asset and HUD via setup tool
- [ ] Player posture / guard break (revisit with Phase 4 enemy attack variety)

## Phase 4 — Enemy AI & companion

- [x] `StateMachine` / `State<TOwner>` and `AttackSequence` (pure, tested); shared Patrol / Attack / Stunned states in `Enemy`
- [x] `EnemyAttack` data: Body / Melee / Projectile, unblockable flag, cooldowns; gold (parryable) vs red (unblockable) telegraphs
- [x] Ledge and wall awareness for enemies
- [x] Hound (reworked PatrolEnemy), Trapper (net lob, club, grab & carry the dragon), Gunner (reflectable pellet, unblockable blast)
- [x] Projectiles: dodge, perfect-parry reflect, imperfect-parry break; ballistic net lob
- [x] Net root on Mira (mash to escape), `PlayerState.Rooted`
- [x] Baby dragon companion: follow, teleport catch-up, cheer, netted/carried, freed by Mira's attack
- [x] Code-driven `SpriteAnimator` for AI characters; prefabs and setup tool; hunter camp test section
- [ ] Enemy death animations (Phase 8); audio done in Phase 5.5
- [x] Player posture / guard break (done in Phase 7)

## Phase 5 — World

- [x] Scene per room loaded next to a persistent Core scene; `WorldManager` with fades ([ADR 0008](Decisions/0008-scene-per-room.md))
- [x] Rooms authored as text layouts, generated into Tilemap scenes (autotiled ground, composite collider, platforms, thorns, props, enemies, doors, signs)
- [x] Doors on room edges (side, top, bottom openings) with validated two-way connections; play-from-any-room in the Editor
- [x] Ember hearths: rest (UP / Interact) to heal, save, reset the room's enemies and set the respawn point
- [x] Save/load: versioned JSON, atomic writes with backup ([ADR 0009](Decisions/0009-json-save-files.md)); world flags
- [x] Death → respawn at the last hearth (room reloaded); hazards and pits → damage and return to the last safe ground
- [x] Forest biome art (tileset, props, hut, hearth) and seven rooms: Hut, Forest 01–04, Hollow, Clearing
- [x] Story: the dragon is rescued from the hunters in the Clearing and follows Mira from then on
- [x] Main menu with save slots / new game (Phase 8)
- [x] Parallax backgrounds, ambient effects (done in Phase 5.5)
- [x] World map (Phase 8)

## Phase 5.5 — Polish pass (playtest feedback)

- [x] The dragon's net stays locked until every hunter in the Clearing is defeated
- [x] Parry timing: glint at a fixed lead before the hit, perfect window 0.16 s, re-press instead of lockout, mash penalty, buffered press ([ADR 0011](Decisions/0011-parry-timing.md))
- [x] On-screen notices (tutorial / story / hint / alert) replace most signposts; `notice N:` zones in layouts
- [x] Stuck-player hints after 5 minutes without progress
- [x] Synthesized audio: ~80 SFX, hunter / hound / dragon voices, forest and cave ambience; directional 2D mixing ([ADR 0010](Decisions/0010-synthesized-audio.md))
- [x] URP 2D lighting per room (hearths, hut window, mushrooms, dragon glow), bloom and vignette
- [x] Parallax backdrops, depth-shaded ground, scattered decor, ambient particles
- [x] Storybook cutscenes: prologue, the hunters, the rescue ([ADR 0012](Decisions/0012-still-cutscenes.md))
- [x] Music (Phase 8)

## Phase 6 — Progression

- [x] Save data v2 (sparks, dragon stage, abilities, skills, collected pickups) with v1 migration
- [x] Abilities: Fireball (burns bramble), Candle Light (dark rooms), Ember Wings (double jump)
- [x] Embers from landed hits as well as perfect parries
- [x] Sparks currency dropped by enemies; spark jars; HUD counter
- [x] 12-skill tree in four branches, bought at hearths ([ADR 0013](Decisions/0013-data-in-code-catalogs.md))
- [x] Heart shards (4 = +1 heart)
- [x] Dragon growth stages: hop (climbs steps) and flutter (flies)
- [x] Layout support: `%` bramble, `+` shard, `$` shrine, `o` jar, `dark:`, `gate X:`, `shrine:`
- [x] Camera shake helper (used by fireball bursts; setting added in Phase 8)

## Phase 7 — Bosses & biomes

- [x] Boss framework: dormant → roar → phases (`BossPhases`), sealed arenas, boss HUD with title card, victory rewards ([ADR 0014](Decisions/0014-bosses-are-enemies-in-arenas.md))
- [x] The Hunters (forest), Gloomwing (Gloom Hollows), the Ashen Warden (Cinder Heights)
- [x] Player guard meter and guard break
- [x] Flying enemies; shellback (front-armoured, flipped by a perfect parry), cave bat, cinder spitter
- [x] Biome tilesets, props, backdrops, lighting, particles and ambience for Gloom Hollows, Cinder Heights and the Realm Gateway
- [x] 23 new rooms: Forest 05–08 + hunters' camp, Gloom 01–08 + nest, Cinder 01–06 + peak, Gateway 01–02
- [x] Finale at the gateway (Phase 9)

## Phase 8 — Presentation

- [x] Title scene: continue, three save slots (continue / start over / delete), settings, quit ([ADR 0015](Decisions/0015-title-scene-reloads-core.md))
- [x] Pause menu: resume, map, settings, quit to title (saves), quit game
- [x] Settings: volumes, screen shake, fullscreen, keyboard rebinding (saved, shared by slots)
- [x] World map baked from the door graph (`WorldAtlas`), regions, hearths, bosses; overlap check in tests
- [x] Hearth fast travel (2+ lit hearths)
- [x] Synthesized music: title, four regions, boss theme; boss music on engage, silence on victory
- [x] Dash afterimages; Mira breaks into embers on death and gathers on respawn
- [x] Enemy death animations (5.6 Polish)

## Phase 9 — Narrative

- [x] Dialogue scripts (`speaker: text`), portraits, typed text with voice blips ([Dialogue](Systems/Dialogue.md))
- [x] Talk zones in layouts (`talk N:`), hunters in the Clearing, region arrivals
- [x] Boss conversations before the fight and after victory (hunters, Ashen Warden)
- [x] Cutscenes: the dragon's two evolutions, the view from the peak, the finale (and its New Game+ variant)
- [x] The realm gate (`=`), the parents' farewell, the memento, credits, return to the title

## Phase 10 — Release

- [x] New Game+: break the memento in the hut; skills, sparks and shards kept; enemies ×1.5 damage, ×1.3 posture, ×1.25 health ([New Game+](Systems/NewGamePlus.md))
- [x] Remixed placements (`remix:` + `?` cells), NG+ ending line (`finale_ng`)
- [x] Performance pass (no per-frame scene searches, editor-only damage logs)
- [x] Emberway → Build Release (Windows / Dev), batch-mode entry point
- [x] [Playtest checklist](Playtest.md)

## 5.6 — Polish (next)

- [x] Enemy deaths: knocked away, burn to ash, crumble into ash and embers (`DeathFx`); bosses smoulder, crack and collapse
- [x] Landing dust after a real fall
- [x] Parry rework: late grace, wider windows, projectile cues timed to impact, timing ring + early/late labels, layered perfect-parry feedback ([ADR 0016](Decisions/0016-parry-late-grace.md))
- [x] Hit-stop and sparks on every landed hit
- [x] UI: pixel font, framed 9-slice panels that pop in, sliding menu highlight, heartbeat and danger vignette
- [x] Biome colour grading, chromatic pulse on big moments
- [x] Enemy AI: give up on unreachable targets, spacing without jitter, evade, counter mashing, prowl and feint
- [x] Directional parry + parry timing presets (Story / Normal / Hard / Extreme)
- [x] Skill trees: three branching trees, dragon-growth gates, capstones, free respec
- [x] Living cutscenes: dissolves, flashes, letterbox, grain, particles, glows, rays, blinks
- [ ] Fixes and tuning from the playtest checklist

