# Menus, saves and the map (Phase 8)

All screens are built in code (`UIKit`, 1920×1080 reference canvas) and driven by `MenuInput` (keyboard, gamepad, mouse buttons). They run with `Time.timeScale = 0` and unscaled time.

**Look (5.6 Polish).** Text uses **Pixelify Sans** (`Resources/Fonts`, SIL Open Font License, `OFL.txt` alongside) with a hard ink drop shadow. Panels are 9-slice pixel frames from `Tools/ArtGen/ui_kit.py` (`Resources/UI/uikit_*.png`; borders are set in code by `UIKit.Sliced`, art pixels drawn 4 units wide): `UIKit.Frame` (gold-trimmed panel, pops in via `UIPop`), `BarFrame` (HUD bars), `SelectFrame` + cursor (menu highlight that glides between rows in `MenuList`), `Divider`. The HUD shakes the hearts on damage, flashes a red screen-edge vignette, and on the last heart beats it with a pulsing vignette.

| Screen | Where | Opens with | Notes |
|---|---|---|---|
| Title | `UI/TitleScreen.cs` in `Scenes/Title.unity` | Game start | Continue (last slot) · Play (3 slots: continue / start over / delete, each confirmed) · Settings · Quit. Music `mus_title`, background `cut_road` |
| Pause | `UI/PauseMenu.cs` | Pause action (Esc / Start) | Resume · Map · Settings · Quit to title (saves, confirmed) · Quit game. Not while a hearth menu, map, cutscene or transition is up |
| Settings | `UI/SettingsPanel.cs` | Title or pause | Master / music / effects / ambience volume (10 % steps), screen shake (off/low/full), fullscreen, Controls |
| Controls | `SettingsPanel` | Settings | Rebinds the keyboard key of Jump, Dash, Attack, Parry, Fireball, Heal, Interact, Map (`PerformInteractiveRebinding`; Esc cancels); reset to defaults. Gamepad bindings stay fixed |
| Map | `UI/MapScreen.cs` | Map action (Tab / M / Select) or pause | Visited rooms coloured by region, region names, Mira's position, lit hearths (gold), bosses not yet beaten (red) |
| Travel | `MapScreen.OpenTravel` | Hearth menu → Travel | Pick another lit hearth (left/right), confirm to go. Needs 2+ lit hearths |

`MenuList` is the shared vertical list: up/down select, left/right adjust value items, confirm runs.

## Boot flow
```mermaid
flowchart LR
    T[Title scene] -->|"GameSession.StartSlot(slot, newGame)"| C[Core scene loads]
    C --> W[WorldManager.Boot: last hearth's room]
    W -->|Pause > Quit to title| T
```
Loading Core fresh for each session means every component reads the chosen slot in `Awake`/`Start` with no refresh logic ([ADR 0015](../Decisions/0015-title-scene-reloads-core.md)). Playing Core or a room directly from the Editor uses the last slot played (`PlayerPrefs` `Emberway.LastSlot`).

## Save slots
`SaveStore` already wrote `save_<slot>.json`; `GameSession` now picks the slot from `StartSlot` (or the last slot). `SlotSummary` (pure, tested) formats the title screen rows: region of the last hearth, play time, dragon stage, abilities, hearths. **Emberway → World → Delete Save** clears all three slots.

## Settings
`GameSettings` (pure, `[Serializable]`, tested) is stored as JSON in `PlayerPrefs` (`Emberway.Settings`), shared by all slots. `Settings.Apply()` sets `AudioListener.volume`, `AudioManager.SetVolumes`, `CameraShake.Intensity` and fullscreen. Key bindings are saved with `SaveBindingOverridesAsJson` and applied by `Settings.UseActions(asset)`, called by the player (`PlayerInput.actions`) and the title screen.

## World map
`WorldAtlas` (pure, tested) places every room from its doors: a right door puts the neighbour to the right with the openings level, a top door puts it above with the openings aligned, and so on. The room builder bakes the result into `Resources/WorldMap.asset` (`WorldMapData`: rect, biome, hearth cell, boss per room). `WorldTests.AllRooms_AreValidAndLinked` fails if two rooms overlap or a room can't be reached from the Hut.

## Fast travel
`WorldManager` registers `HearthMenu.TravelHandler`. Travel opens the map in travel mode; picking a hearth fades out, rests there (`SaveData.RestAt`, save), loads its room and places Mira at it. Backing out returns control at the current hearth.

## Dev mode

`Core/DevMode.Enabled` is on in the Editor and in development builds. In a release build, F10 on the pause menu toggles it (PlayerPrefs `Emberway.DevMode`). It adds two pause-menu items:
- **Dev: Cutscenes** lists every `Resources/Cutscenes/*.txt` in story order and plays the picked one without setting its `cutscene_<id>` flag.
- **Dev: Teleport** opens `MapScreen.OpenDevTeleport`: every room on the map. Left/right steps one room, up/down jumps five, confirm teleports. `WorldManager.OfferDevTeleport` reuses the travel fade with `rest: false`, so it doesn't save or move the respawn hearth. Mira lands at the room's hearth if it has one, otherwise at its default spawn.

## Setup
**Emberway → Setup → Phase 8 Presentation** (`Editor/PresentationSetupTool.cs`) builds `Scenes/Title.unity` and puts it first in the build list (the room builder keeps it first). Rebuild Rooms bakes the map and sets each room's music.
