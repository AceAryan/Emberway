# New Game+ and release (Phase 10)

## New Game+
After the ending (`Finale`), the save holds `game_complete` and `memento`, and Mira wakes at the Hut hearth. The layout tile `m` in the Hut builds the `Memento` (the glowing scale, `memento_scale` sprite + light). It is hidden unless `NewGamePlusRules.CanBegin(save)`.

UP / Interact once shows a confirmation notice; a second press within 4 s breaks the scale:

```mermaid
sequenceDiagram
    participant M as Memento
    participant S as GameSession
    participant T as Title scene
    M->>M: shake, light flare, ember burst
    M->>S: BeginNewGamePlus()  (save replaced by NewGamePlusRules.Next)
    M->>T: TitleScreen.AutoContinue = true; PauseMenu.QuitToTitle()
    T->>T: Start: AutoContinue -> StartSlot(last, false), load Core
```
Reloading through the title reuses the fresh-Core path ([ADR 0015](../Decisions/0015-title-scene-reloads-core.md)), so nothing has to be refreshed in place.

| | Kept | Reset |
|---|---|---|
| Save | skills, sparks, heart shards (`shard:` entries), play time | flags, rooms, hearths, pickups, abilities, dragon stage, respawn |
| | `NewGamePlus` + 1 | |

Rules live in pure `Systems/NewGamePlusRules.cs` (`NewGamePlusTests`):

| Multiplier | NG+1 | each further cycle | cap |
|---|---|---|---|
| Enemy damage to Mira | ×1.5 | +0.25 | ×2.5 |
| Enemy posture | ×1.3 | +0.15 | ×2 |
| Enemy health | ×1.25 (rounded, never lower) | +0.15 | ×2 |

- Damage is an integer number of hearts, so `DamageScaler` carries the fraction: at ×1.5, hits of 1 deal 1, 2, 1, 2… (`PlayerController.TakeDamage`, before Thick Cloak).
- Health and posture are scaled in `Enemy.Start` (`ApplyNewGamePlus`); arena multipliers (`JoinArena`) stack on top.
- **Remix enemies:** layout `remix: t g h` + `?` cells (reading order) place extra enemies with `NewGamePlusOnly`, which deactivates them on the first journey. Fifteen rooms carry two each (one in Forest_08).
- The ending plays `finale_ng` instead of `finale`. The title slot shows `NG+` / `NG+2`.

## Release build
**Emberway → Build Release (Windows)** (`Editor/ReleaseBuildTool.cs`): rebuilds all rooms, refreshes the scene list (Title first, SampleScene excluded), applies player settings (1920×1080 fullscreen window, vSync, no stack traces for plain logs) and builds `Builds/Emberway-<version>/Emberway.exe` (git-ignored). **Build Release (Dev)** makes a development build with the profiler attachable. Batch mode:
```
Unity.exe -batchmode -quit -projectPath . -executeMethod ReleaseBuildTool.BuildFromCommandLine
```
Both builds, zips and GitHub releases: see [Release.md](../Release.md).

## Performance pass
- `BossArena` cached the player and doors instead of searching the scene every frame.
- Per-hit damage log in `HealthComponent` is editor-only.
- Audit: no other `Find*` / `GetComponent` calls run per frame (`Update`/`FixedUpdate`/state ticks); the remaining ones are null-guarded one-time lookups.

See also the [playtest checklist](../Playtest.md).
