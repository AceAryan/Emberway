# World

Phase 5. Rooms, transitions, hearths (save points), hazards, death and respawn. Scripts: `Scripts/World`, editor tools `Editor/WorldBuilder.cs` and `Editor/PlayFromRoom.cs`. Saving: see [Save System](SaveSystem.md).

## Scenes

The game runs as one persistent **Core** scene plus exactly one **room** scene at a time, loaded additively ([ADR 0008](../Decisions/0008-scene-per-room.md)).

| Scene | Contents |
|---|---|
| `Scenes/Core.unity` | Mira, the baby dragon, Main Camera + Cinemachine, HUD, Global Light 2D, GameManager, `World` object (`WorldManager`, `GameSession`, `CompanionDirector`). Never unloaded |
| `Scenes/Rooms/<Room>.unity` | Generated from `World/Rooms/<Room>.txt`: ground tilemap, platforms, thorns, props, enemies, doors, hearths, signs, `Room` root |
| `Scenes/SampleScene.unity` | Phase 0–4 test course. Self-contained (no world flow) |

Build scene list: Core first, then the rooms (set by the setup tool). **Play from Core**, or from any room scene: `PlayFromRoom` boots through Core and starts in the open room.

## WorldManager

```mermaid
sequenceDiagram
    participant D as RoomDoor
    participant W as WorldManager
    participant P as PlayerController
    participant S as SceneManager
    D->>W: UseDoor(door)
    W->>P: SetControlLocked(true), SetFrozen(true)
    W->>W: fade to black (unscaled)
    W->>S: UnloadSceneAsync(current room)
    W->>S: LoadSceneAsync(target, Additive), SetActiveScene
    W->>W: confiner + background from Room
    W->>P: SetFrozen(false), Teleport(arrival door spawn)
    W-->>W: publish RoomEnteredEvent
    W->>W: fade in, unlock
```

| Flow | Trigger | What happens |
|---|---|---|
| Boot | `Start` | Room = editor play-from-room override, else the save's hearth room, else `_newGameRoom` (`Hut`). Fade in, `GameState.Playing` |
| Door | `RoomDoor` trigger | Swap rooms, place at the target door's arrival point. Arriving through a floor opening pops Mira up (`_upwardArrivalSpeed`) |
| Rest | `Hearth` (UP / Interact) | Light the hearth, fade, `RestoreFull`, record + save, **reload the room** (enemies return), place at the hearth, `HearthRestedEvent` |
| Death | `PlayerDiedEvent` | `PlayerController.ExternalRespawn` is set, so the player only plays the death. Wait, fade, reload the hearth's room (or new-game room), `RespawnAt(hearth)` |
| Hazard | `HazardZone` / pit | `PlayerController.HazardHit` (ignores i-frames, dash, parry). If she survives: quick fade to `LastSafePosition` |
| Pit | `Update` | Mira below the room's bottom edge − `_pitDepth` = hazard hit (`_pitDamage`) |

Spawned projectiles and effects go into the active scene (the room) and are unloaded with it.

## Rooms from text

Rooms are authored as text in `Assets/_Project/World/Rooms/<Name>.txt` and turned into scenes by **Emberway → Setup → Phase 5 World** (everything) or **Emberway → World → Rebuild Rooms**. Rebuilding overwrites the room scenes, so edit the `.txt` files, not the scenes.

```
# comment
name: Forest_01                 (must match the file name)
background: 1b2b28              (camera colour, optional)
door A: Hut A                   (grid letter A leads to room Hut, door A)
ambience: cave                  (sound bed + backdrop + particles: forest (default) or cave)
light: c3d9f5 0.85              (global light colour + intensity, optional; default per ambience)
notice 2: ~The path is blocked  (digit 2 = invisible zone showing an on-screen notice; ~ Story, ! Alert)
sign 1: Hold JUMP for the full height     (\n = new line)
---
<grid: 1 char = 1 tile = 1 unit, first row = top>
```

| Char | Meaning | Built as |
|---|---|---|
| `.` / space | air | |
| `#` | ground | `Tilemap` tile (autotiled by open sides), one `CompositeCollider2D`, layer Ground |
| `-` | wooden platform | run → one `BoxCollider2D` (top 10 px of the cell), layer Ground |
| `^` | thorns | run → `HazardZone` trigger at the bottom of the cell |
| `@` | default spawn | `Spawn` transform (new game, play-from-room) |
| `*` | ember hearth | `Hearth` + `SpriteAnimator` (`Hearth.asset`), id `<room>_hearth` |
| `&` | captive dragon spot | `DragonCaptiveSpot` |
| `u` `\|` `!` `b` | hut, tree, far tree, bush | decor sprites standing on the cell |
| `1`–`9` | notice or sign | `notice N:` → invisible 3×6 `NoticeZone` trigger, shows the text once per session (prefix `~` = Story style, `!` = Alert, else Tutorial). `sign N:` → post + `TextMesh` (`ProximityText`). Every digit must be declared as exactly one of them |
| `h` `t` `g` | hound, trapper, gunner | prefab instances standing on the cell |
| `s` `v` `c` | shellback, cave bat (hangs from the cell's ceiling), cinder spitter | Phase 7 prefabs |
| `m` | the memento | `Memento`: after the ending; breaking it starts New Game+ ([New Game+](NewGamePlus.md)) |
| `?` | New Game+ enemy | kinds from `remix: t g h` in reading order; `NewGamePlusOnly` hides it on the first journey |
| `=` | the realm gate | `RealmGate`: the finale starts when Mira walks up to it ([Dialogue](Dialogue.md)) |
| `x` | boss fighter | needs `boss:`; fighters are placed on the `x` cells in order and a `BossArena` covers the room ([Bosses](Bosses.md)) |
| `A`–`Z` | door cells | trigger strip on the room's edge (must be declared with `door X:`) |

Door arrival points: side doors 2 tiles inside the room on the door's floor; top doors 1 tile below the opening (Mira falls in); bottom doors on the floor beside the hole. The builder logs errors for unknown tiles, undeclared doors, doors off the edge, unknown target rooms or doors. It logs a warning for one-way connections.

Grass tufts, rocks, foreground ferns, hanging roots and (in caves) glowing mushrooms are scattered with a per-cell hash, so rebuilds look identical. The builder also adds depth shading, parallax backdrops, ambient particles and lights; see [Presentation](Presentation.md).

`talk N: <dialogue id>` (Phase 9) declares digit N as a 3×6 trigger that plays a conversation once per save.

Header keys added in Phase 7: `biome: forest|gloom|cinder|gateway` picks the tileset, props, backdrop layers, default light, particles and ambience (`ambience:` still overrides); `boss: hunters|gloom|cinder` makes the room an arena.

### Current world

```mermaid
flowchart LR
    Hut -- A/A --- F1[Forest_01] -- B/A --- F2[Forest_02] -- B/A --- F3[Forest_03<br/>hearth]
    F3 -- "C (hole) / A (top)" --- Hollow -- B/A --- Clearing[Clearing<br/>hunters + captive dragon] -- B/A --- F4[Forest_04<br/>hearth]
    F3 -- "B (bramble)" --- F8[Forest_08<br/>glade]
    F4 --- F5[Forest_05] --- F6[Forest_06<br/>hearth] --- FB{{Forest_Boss<br/>Hunters}} --- F7[Forest_07<br/>bramble]
    F7 -- "C (hole)" --- G1[Gloom_01] --- G2[Gloom_02] --- G3[Gloom_03<br/>Candle Light shrine]
    G3 -- "light gate" --- G4[Gloom_04 dark] --- G5[Gloom_05 dark] --- G6[Gloom_06<br/>hearth] --- G7[Gloom_07 dark] --- GB{{Gloom_Boss<br/>Gloomwing}}
    GB -- "wings gate" --- G8[Gloom_08 shaft] --- C1[Cinder_01<br/>hearth] --- C2[Cinder_02] --- C3[Cinder_03 climb] --- C4[Cinder_04] --- C5[Cinder_05<br/>hearth] --- C6[Cinder_06] --- CB{{Cinder_Boss<br/>Ashen Warden}}
    CB --- W1[Gateway_01<br/>hearth] --- W2[Gateway_02<br/>the gate]
```

## Components

| Component | Scene | Role |
|---|---|---|
| `WorldManager` | Core | Flows above. `IsBusy` during any transition |
| `GameSession` | Core | Owns `SaveData`, `Save()`, `SetFlag()` (saves immediately) |
| `CompanionDirector` | Core | Story gate for the dragon (below) |
| `ScreenFader` | Core (runtime) | Overlay canvas (sorting 1000), unscaled fades |
| `Room` | room root | Id (= scene name), camera bounds, default spawn, background. `Room.Current` |
| `RoomDoor` | room | Trigger. Target room/door, edge, arrival point |
| `Hearth` | room | Prompt when Mira can interact. UP/Interact → `WorldManager.RestAt` |
| `HazardZone` | room | Trigger. `HazardZone.IsNear` keeps safe-ground tracking away from hazards |
| `DragonCaptiveSpot` | room | Where the dragon waits before the rescue |
| `ProximityText` | room | Fades sign text in within 4 units |
| `NoticeZone` | room | Trigger: `Notice.Show` once per play session ([Notices & hints](Notices.md)) |
| `HintDirector` | Core (runtime) | Stuck-player hints ([Notices & hints](Notices.md)) |
| `RoomLighting` | Core (runtime) | Global light per room, bloom/vignette ([Presentation](Presentation.md)) |
| `CutsceneDirector` | Core (runtime) | Story cutscenes ([Cutscenes](Cutscenes.md)) |

## Dragon rescue (story gate)

Until the flag `dragon_rescued` is set, the dragon is inactive. On entering a room with a `DragonCaptiveSpot` it is placed there in the Netted state (`DragonCompanion.MakeCaptive`); the trapper may grab and carry it as usual. While any hunter (trapper or gunner) in that room is alive the net is **locked** (`DragonCompanion.NetLocked`: hitting it only shows an Alert notice). When the last one falls (`EnemyDefeatedEvent.Enemy`), the director unlocks it, publishes `HuntersDefeatedEvent` and shows a notice. Hitting the unlocked net publishes `DragonCapturedEvent { Captured = false }`; the director sets the flag and saves. After that, every `RoomEnteredEvent` calls `DragonCompanion.JoinPlayer()` (released if caught, teleported to Mira, Follow).

## Player API (Phase 5)

`Teleport(position, facing, velocity)`, `SetControlLocked(bool)` (no input; gravity still applies), `SetFrozen(bool)` (`Rigidbody2D.simulated`), `RestoreFull()`, `HazardHit(damage)`, `RespawnAt(position, facing)`, `ExternalRespawn`, `LastSafePosition` (grounded ≥ 0.15 s, not within 1.2 of a hazard), `CanInteract`, `ConsumeInteract()` (UP press or the `Interact` action, E / gamepad north; the Hold interaction was removed).

## Adding a room
1. Create `World/Rooms/<Name>.txt` (copy an existing one). Minimum size 20 × 12 so the camera (≈ 17.8 × 10) fits.
2. Connect doors both ways (`door A: <Other> <Letter>` in both files).
3. **Emberway → World → Rebuild Rooms**, then open the room scene and press Play.
