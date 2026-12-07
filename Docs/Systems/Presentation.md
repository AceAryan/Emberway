# Presentation: lighting, backdrops, atmosphere

Phase 5.5 graphics pass. Everything is generated: art by `Tools/ArtGen/backdrop.py`, placement by `WorldBuilder`, so **Rebuild Rooms** after changing either.

## Lighting (URP 2D)
- Sprites use `Sprite-Lit-Default`; Core's **Global Light 2D** is driven by `RoomLighting` (added to the World object by `WorldManager`): it eases to the room's `Room.LightColor` / `LightIntensity` on `RoomEnteredEvent`. Defaults: forest (0.76, 0.85, 0.96) × 0.85, cave (0.55, 0.68, 0.82) × 0.5; a layout's `light:` line overrides.
- Each room scene also has a "Global Light (editing only)" so it looks right when opened alone; `Room.Awake` disables it in play.
- Point lights (`Light2D`, `LightFlicker` = Perlin intensity/radius wander): hearth glow (on only while lit, with ember particles), hut window, glowing cave mushrooms (max 8 per room), the dragon's ember glow (added in code by `DragonCompanion`).
- Post-processing: `RoomLighting` builds a runtime `Volume` (Bloom intensity 0.7, threshold 0.82; Vignette 0.28) and enables post-processing on the main camera.
- The `Emberway` and `Emberway.Editor` assemblies reference `Unity.RenderPipelines.Core.Runtime`, `Universal.Runtime` and `Universal.2D.Runtime`.

## Parallax backdrops (`Visuals/ParallaxLayer`)
640×360 layers that tile seamlessly left-right (shapes built from periodic functions), drawn **unlit** (painted values are final), sorting −100…−85.

| Ambience | Layers (factor, followY) |
|---|---|
| forest | sky (0.97, 0.97), hills (0.88, 0.93), pines (0.75, 0.9), near trees (0.5, 0.85) |
| cave | strata (0.9, 0.95), pillars (0.6, 0.88) |

`factor` 0 = moves with the world, 1 = fixed to the camera. Two copies are made at runtime; positions are updated in `RenderPipelineManager.beginCameraRendering` (after Cinemachine) to avoid jitter.

## Ground depth and decor
- `DepthShade` tilemap over the ground: 4-neighbour distance to open air; distance 2/3/≥4 → 70/125/170 alpha shade (`env_decor_shade`).
- Scatter (per-cell hash): rocks (7 %), foreground ferns (6 %, sorting 8 — in front of characters, below projectiles/effects), hanging roots under ceilings (18 %, caves 30 %), glowing mushrooms in caves (12 %).

## Particles (`Visuals/AtmosphereFx`)
Recipes saved into room scenes by the builder (prewarmed, fixed seeds, unlit sprite material): fireflies (forest, lower 55 % of the room, blinking alpha), leaves (forest, from the top edge, breeze + noise), dust (cave), embers (lit hearths).

## Sorting orders added
Backdrops −100…−85, depth shade 1, roots/rocks/mushrooms 1, embers 3, fireflies/dust 6, leaves 7, ferns 8.
