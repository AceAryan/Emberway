# Changelog

## 5.6 — Polish

### Added
- `Visuals/DeathFx.cs`: on death an enemy's sprite becomes "remains" that hop away from the killing blow (flyers drop to the ground), char from white-hot to ash and collapse into falling ash and rising embers. Bosses (unscaled time, during the victory slow-motion) smoulder for 1.4 s, crack open with four ember bursts and shakes, then collapse.
- **Showcase mode and trailer** (`Dev/ShowcaseDirector`, `Dev/ShowcaseScript`, [Tools/Trailer](../Tools/Trailer/README.md)): `-showcase <shots.txt>` plays a scripted shot list with a perfect-parry assist and god mode, recording 30 fps frames plus a sound log; `trailer.py` cuts them with cutscene stills to a generated score; `media.py` makes the README banner, GIF and screenshots. `PlayerController` input handlers are callable as `MoveInput/JumpInput/AttackInput/ParryInput/DashInput/FireballInput`.
- New README with banner, trailer, features and controls.
- Painted key art (`Tools/Trailer/keyart.py`) for the poster, README banner and the trailer's logo shot and end card; the trailer is re-cut to 36 s (15 bars).
- Website on GitHub Pages (`Tools/Site`: `build.py` assembles `Builds/Site`, `--publish` force-pushes it as the single commit of `gh-pages`): key-art hero, trailer player, story, features, controls, download.
- **Release script** (`Tools/Release/release.ps1`, [Release.md](Release.md)): builds the release and dev builds, zips both, `-Publish` makes a GitHub release. `ReleaseBuildTool.BuildDevFromCommandLine` and `-emberwayVersion`.
- **Dev mode** (`Core/DevMode.cs`): pause menu **Dev: Cutscenes** (replay any cutscene) and **Dev: Teleport** (any room, picked on the map; doesn't save). On in the Editor and dev builds; F10 on the pause menu in release.
- `PlayerFx.LandDust`: two dust fans when Mira lands from a fall faster than 7 u/s.

- **Parry rework** ([ADR 0016](Decisions/0016-parry-late-grace.md)): `ParryTimer` perfect 0.2 s, window 0.4 s, `LateGrace` 0.08 s + `ResolveLate`; held hits in `PlayerController`; shots glint by time-to-impact (`Projectile.TryGlint`); `Visuals/ParryFeedback.cs` (timing ring, flash, shockwaves, rays, gold flash, rumble, EARLY/LATE labels); setting **Parry guide**; sounds `parry_ready`, heavier `parry_perfect`.
- Hit-stop (0.045 / 0.09 s on kills), sparks and a ring on every landed sword hit.
- UI: Pixelify Sans (OFL) via `UIKit.Font`; `Tools/ArtGen/ui_kit.py` frames; `UIKit.Frame/BarFrame/SelectFrame/Divider/PopIn`, `UIPop`; `MenuList` gliding highlight + cursor; framed notices; title logo outline + divider; heart shake, red hurt flash, last-heart heartbeat + vignette.
- `RoomLighting`: per-biome split toning + colour adjustments, `Pulse` chromatic aberration (perfect parry, posture break, getting hit).

- **Enemy AI pass:** `Approach` + `Awareness.GiveUp` (no pacing at unreachable targets), `AI/Spacing` hysteresis, facing deadzone, patrol pauses, `TryEvade` hops, `CounterAttack` against mashing, hound prowl/feint (`EnemyAITests`).
- **Directional parry** and **Settings → Parry timing** presets Story / Normal / Hard / Extreme (`Systems/ParryDifficulty.cs`).
- **Skill trees:** Blade / Guard / Kindred with branching paths (`SkillDef.Parents` any-of, `Tier`/`Column`, `StageGate`, `TreeGate` capstones), 10 new skills, free respec (`SkillTree.Refund`, `Progress.RefundSkills`), `UI/SkillTreeView` with tabs, links and animations; art `uikit_node`, `uikit_cap`, tree emblems.
- **Living cutscenes:** `fx:` / `transition:` lines (`CutsceneScript.Effect`), cross-dissolves, white flashes, sliding letterbox, vignette, film grain, sway, embers, fireflies, glows, god rays, parallax motes and dragon blinks (`cut_*_blink.png`).

- **Sword reach you can see:** slash arcs (`slash_1/2/3`, `PlayerFx.Slash`) and a hitbox sized to them (reach ~1.5, finisher ~2; was 0.75).

### Changed
- `Enemy.Die` uses `DeathFx.Crumble`
- Enemy bodies no longer hurt on touch; only attacks do (body attacks while Active). `Enemy._passiveContactDamage` re-enables it. (the poof remains as a fallback for hidden sprites); death logs are editor-only.

## Phase 10 — Release

### Added
- New Game+: `NewGamePlusRules` + `DamageScaler` (pure, `NewGamePlusTests`), `Memento` (layout `m`, in the Hut), `GameSession.BeginNewGamePlus`, `TitleScreen.AutoContinue`.
- Layout `remix:` + `?` cells → NG+-only enemies (`NewGamePlusOnly`); 15 rooms remixed.
- `Editor/ReleaseBuildTool.cs`: Build Release (Windows / Dev), `BuildFromCommandLine`.
- Art: `memento_scale`. Docs: `Systems/NewGamePlus.md`, `Playtest.md`.

### Changed
- Enemies scale health/posture in NG+ (`Enemy.ApplyNewGamePlus`); Mira takes scaled damage.
- `BossArena` caches the player and doors; `HealthComponent` damage log is editor-only. `Builds/` is git-ignored.
- `WorldTests` unknown-tile example uses `~` (`?` is now the remix cell).

## Phase 9 — Narrative

### Added
- `DialogueScript` + `Speakers` (pure, `DialogueTests`), `DialogueBox`, `DialogueZone`; `Resources/Dialogue/*.txt` (9 conversations).
- Layout: `talk N: <id>` zones and the `=` realm gate; `RealmGate`, `Finale`, `Credits`.
- `WorldFlags.GameComplete`, `DragonHome`, `Memento`.
- Cutscenes `evolve2`, `evolve3`, `peak`, `finale`, `finale_ng`; `CutsceneDirector` plays them on evolution / the Warden's defeat.
- `BossArena` plays `boss_<id>` before the title card and `won_<id>` after victory.
- Art: `Tools/ArtGen/story_art.py` (7 portraits, the realm gate, 7 stills). Audio: `talk_mira/dragon/hunter/elder/warden`, `gate_open`.
- Tests: every shipped dialogue and cutscene parses, every image and portrait exists, every room `talk` has a file.

### Changed
- `CompanionDirector` hides the dragon after the ending. Mira can't act and the pause menu won't open during dialogue.
- Rooms: talk zones in Clearing, Gloom_01, Cinder_01, Gateway_01; the gate in Gateway_02.

## Phase 8 — Presentation

### Added
- `Scenes/Title.unity` + `TitleScreen`; **Emberway → Setup → Phase 8 Presentation** (`PresentationSetupTool`).
- Save slots: `GameSession.StartSlot`, `LastSlot`, `Store`; `SlotSummary`.
- `PauseMenu`, `SettingsPanel` (volumes, shake, fullscreen, key rebinding), `MenuList`.
- `GameSettings` (pure) and `Settings` (PlayerPrefs, apply, bindings).
- `WorldAtlas` (pure room placement), `WorldMapData` (`Resources/WorldMap.asset`, baked by the room builder), `MapScreen` (view + travel).
- Hearth fast travel in `WorldManager` (`HearthMenu.TravelHandler`).
- Music: `Tools/AudioGen/music.py`, `Resources/Audio/Music/mus_*` (title, forest, gloom, cinder, gateway, boss); `AudioManager.SetMusic`, `SetVolumes`; `Room.Music`.
- `PlayerFx`: dash afterimages, death embers, respawn gather.
- `PresentationTests` (settings, slot summary, atlas); the all-rooms test now checks the map for overlaps.

### Changed
- `PlayerController`: `OnPause`, `OnMap`; registers its input actions with `Settings`; can't act while the pause menu or map is open.
- **Delete Save** clears all three slots. Build list: Title, Core, rooms.

## Phase 7 — Bosses & biomes

### Added
- `Systems/Bosses.cs`: `BossPhases`, `BossDef`, `BossCatalog` (`BossTests`). Events `BossEngagedEvent`, `BossDefeatedEvent`, `PlayerGuardChangedEvent`.
- `Boss` base class, `BossArena`, `ArenaSeal`, `BossHUD`, `FallingRock`; `RoomDoor.Sealed`; `Progress.SetFlag/HasFlag`; `WorldFlags.BossDefeated`.
- Bosses `GloomwingBoss`, `AshenWardenBoss`; the hunters fight as a group boss via `Enemy.JoinArena`.
- Enemies `ShellbackEnemy`, `CaveBatEnemy`, `CinderSpitterEnemy`. Flyer support in `Enemy` (`Flies`, `FlyTowards`, `AttackMotion`, `StunnedClip`).
- Player guard (`PlayerController`, `GuardHUD`); `PostureMeter.SetMax/Relieve`.
- `DamageInfo.Fire`; `Projectile.Unblockable/IgnoreGround/Tint`.
- Layout keys `biome:` and `boss:`, tiles `x` `s` `v` `c`; per-biome art, backdrops, light and particles in `WorldBuilder`; `AtmosphereFx.Embers`.
- **Emberway → Setup → Phase 7 Bosses & Biomes** (`BossSetupTool`): animation sets, five prefabs, `Resources/BossArt.asset`.
- Art: `Tools/ArtGen/{biomes,creatures,bosses}.py` (three tilesets, backdrops, five creature sheets, boss projectiles, seal). Audio: creature voices, boss roar/intro/victory, seal, attack windups/hits, `amb_cinder`, `amb_gateway`.
- 23 rooms; `WorldTests.AllRooms_AreValidAndLinked` checks every shipped layout.

### Changed
- Forest_03 opens east through bramble to Forest_08; Forest_04 continues to Forest_05.

## Phase 6 — Progression

### Added
- `Systems/Progression.cs`: `Ability`, `AbilityIds`, `SkillCatalog` (12 skills), `SkillTree`, `PlayerStats` (`ProgressionTests`).
- `SaveData` v2: `Sparks`, `DragonStage`, `Abilities`, `Skills`, `Collected`, `HeartShards`; `SaveSerializer` migrates v1.
- `World/Progress.cs` runtime glue and events `ProgressionChangedEvent`, `SparksChangedEvent`, `AbilityGrantedEvent`, `DragonEvolvedEvent`.
- `Fireball` projectile, `IBurnable`; `CameraShake`.
- Pickups: `SparkPickup`, `HeartShardPickup`, `SparkCache`, `EmberShrine`, `BrambleGate`; `DoorGate` for ability/flag-gated doors.
- UI: `UIKit`, `MenuInput`, `SparksHUD`, `HearthMenu` (skills after resting).
- Input actions `Fireball` (F / RT), `Heal` (Q / B), `Pause` (Esc / Start), `Map` (Tab, M / Select).
- Dragon stages: `DragonCompanion.SetStage`, hop movement, flying follow, Candle Light glow; `SpriteAnimator.SetSet`.
- `ProgressionArt` Resources asset + **Emberway → Setup → Phase 6 Progression** (`ProgressionSetupTool`).
- Art: `dragon_hop_*`, `dragon_flutter_*`, `pickup_*`, `proj_fireball`, `fx_fire_burst`, `fx_wings`, `ui_spark`, `ui_shard`. Audio: fireball, burn, pickups, ability fanfare, skill buy, menu, wings, mend, evolve, jar.
- Layout: `%`, `+`, `$`, `o`, `dark:`, `gate X:`, `shrine:`; `RoomLayout.IsMet`.

### Changed
- `HealthComponent.SetMaxHealth`, `EmberMeter.SetMax`; enemies drop sparks (`Enemy.SparkValue`).
- Resting opens the hearth menu before control returns.
- `AttackHitbox` finds `IStrikeable` on parents (multi-cell gates).
- Gamepad B moved from the unused Crouch action to Heal.


## Phase 5.5 — Polish pass (playtest feedback)

### Added
- **Rescue gate:** `DragonCompanion.NetLocked`; `CompanionDirector` keeps the net locked while a trapper or gunner in the room lives (`Guards`, `DragonHere`), then unlocks it with `HuntersDefeatedEvent` and notices. `EnemyDefeatedEvent.Enemy`.
- **Notices:** `Notice.Show`, `NoticeStyle` (Tutorial / Story / Hint / Alert), `NoticeHUD`, `NoticeEvent`; `NoticeZone` and the `notice N:` layout key (`~` Story, `!` Alert). See [Notices & hints](Systems/Notices.md).
- **Hints:** `HintBook`, `StuckTimer` (pure, `HintTests`), `HintDirector` (5 min without progress → hint, then every 2 min).
- **Parry:** `ParryTimer` (pure, `ParryTimerTests`), `EnemyAttack.GlintLead`, two-beat telegraph (tint build-up, then glint at a fixed lead). [ADR 0011](Decisions/0011-parry-timing.md).
- **Audio:** `Tools/AudioGen` (dsp, voices, build), `Resources/Audio` (~80 clips + 2 ambience loops), `AudioManager`, `Sfx`, `SoundEmitter`, `AudioSpatial` (`AudioTests`), `HunterVoice`, `Enemy.VoiceClip` / `Speak` / idle chatter, `Room.Ambience` and the `ambience:` layout key. [ADR 0010](Decisions/0010-synthesized-audio.md), [Audio](Systems/Audio.md).
- **Graphics:** `RoomLighting` (global light per room, bloom, vignette), `LightFlicker`, `ParallaxLayer`, `AtmosphereFx` (fireflies, leaves, dust, embers), `Room.LightColor/LightIntensity` and the `light:` layout key, hearth glow + embers (`Hearth.SetEffects`), hut window light, dragon ember glow; builder adds depth shade, decor scatter (rocks, ferns, roots, mushrooms), backdrops, particles, an editing-only global light. Art: `env_bg_*` backdrops, `env_decor_*`, `env_particle_*`; palette additions. [Presentation](Systems/Presentation.md).
- **Cutscenes:** `CutsceneScript` (`CutsceneTests`), `CutscenePlayer`, `CutsceneDirector`; illustrations `cut_*` (`Tools/ArtGen/cutscenes.py`) and scripts `prologue`, `hunters`, `freed`. [ADR 0012](Decisions/0012-still-cutscenes.md), [Cutscenes](Systems/Cutscenes.md).
- `RoomLayout` validates that every grid digit is a declared sign or notice.

### Changed
- Room texts are now notices instead of signposts (all rooms).
- Parry: perfect window 0.12 → 0.16 s; whiff cooldown replaced by 0.15 s re-arm + mash penalty; telegraph glint moved from windup start to a fixed lead before the hit.
- `Emberway` / `Emberway.Editor` reference the URP Core, Universal and Universal 2D runtime assemblies.
- `WorldManager` adds `HintDirector`, `RoomLighting` and `CutsceneDirector` to the World object at runtime.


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
