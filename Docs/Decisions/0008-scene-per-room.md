# 0008 — One scene per room, loaded next to a persistent Core scene

**Status:** Accepted (Phase 5)

## Context
Phase 0–4 lived in one scene (`SampleScene`). A metroidvania world has many rooms; keeping them all in one scene keeps every enemy and collider alive, makes the scene file a merge hotspot and gives no natural "reset" point for enemies.

## Decision
- **Core** scene: everything that persists (player, dragon, camera, HUD, managers). Loaded once, never unloaded.
- **Room** scenes: one per room, loaded additively; exactly one is loaded at a time. The room scene is the active scene, so runtime-spawned objects (projectiles, effects) are unloaded with it.
- `WorldManager` swaps rooms behind a fade, places the player at the matching door and reconfigures the camera confiner from the room's bounds.
- Rooms are authored as text layouts and generated into scenes by an editor tool, so geometry stays diffable and reproducible.
- Entering a room (or resting) reloads it: enemies reset, like Hollow Knight benches and room transitions.

## Alternatives considered
- **One big scene with camera rooms:** simplest, but does not scale and never unloads anything.
- **Additive neighbour streaming (load adjacent rooms in advance):** seamless, but more state to manage. Can be added later on top of the same Room/Door data if load hitches show up.
- **Prefab per room inside one scene:** avoids scene loading but loses per-room lighting/scene settings and still needs manual lifetime management.

## Consequences
- Scene references between rooms are by name (scene name = room id), validated by the builder.
- Hand edits to generated room scenes are lost on rebuild. Hand-made rooms can still be added as normal scenes with a `Room` component.
- Pressing Play in a room scene needs Core: an editor hook (`PlayFromRoom`) sets `playModeStartScene`.
