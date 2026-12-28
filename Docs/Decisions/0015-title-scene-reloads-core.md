# 0015 — A title scene that loads Core fresh for each session

**Status:** accepted (Phase 8)

## Context
Save slots need a menu before the game starts. Many components read the save in `Awake`/`Start` (the player's stats, the dragon's stage, hearths, shrines, gates). A title overlay inside Core would have to load a slot after all of them started and then refresh each one.

## Decision
A separate `Title` scene, first in the build. Choosing a slot records it (`GameSession.StartSlot`) and loads Core with `LoadSceneMode.Single`. *Quit to title* saves and loads the Title scene, which unloads Core and the room. Editor play from Core or a room keeps working and uses the last slot played.

## Consequences
- No refresh code: each session starts from a clean Core.
- Objects that survive scene loads (`AudioManager`, HUD canvases, `GameManager`) must cope with Core reloading; the title screen removes leftover HUDs.
- Statics are reset by their `OnDisable`/`OnDestroy` and `RuntimeInitializeOnLoadMethod` hooks as before.
