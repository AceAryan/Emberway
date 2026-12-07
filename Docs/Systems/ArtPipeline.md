# Art Pipeline

`Tools/ArtGen/`

## Overview
All pixel art is generated from Python code (Pillow), so every asset is reproducible, uses one palette, and can be adjusted by editing parameters instead of repainting.

```
python Tools/ArtGen/build.py                    # regenerate sheets into Assets/Art
python Tools/ArtGen/build.py --preview <dir>    # also write 8x previews
```
Requires Python 3 with Pillow (`pip install pillow`).

| File | Responsibility |
|---|---|
| `palette.py` | Master palette (warm storybook). All assets use only these colours |
| `pixel.py` | `Canvas` primitives: lines, polygons, ASCII templates, compositing, automatic 1px outline. `sheet()` and `preview()` |
| `mira.py` | Heroine: pose-driven frame builder and animation pose tables |
| `dragon.py` | Baby dragon (stage 1) |
| `hunter.py` | Shared hunter body with `trapper` and `gunner` variants |
| `hound.py` | Hunting hound |
| `projectiles.py` | Net, pellet, net-trap overlay |
| `metagen.py` | Writes `.meta` files for new sheets and folders: pre-sliced, Point filter, no compression, 32 PPU, deterministic IDs. Never overwrites an existing `.meta` |
| `ui.py` | HUD art (hearts, recoverable heart, ember pips) |
| `fx.py` | Combat effects (parry sparks, posture break, telegraph glints, poof, sparkle, blast cone) |
| `build.py` | Builds every target listed in `TARGETS` |

## Specifications

| Property | Value |
|---|---|
| Pixels per unit | 32 |
| Frames | Horizontal strip, pivot at frame centre. Size per character (see below) |
| Ground contact | Chosen so the feet touch the bottom of the character's collider (see below) |
| Facing | Right (flipped at runtime via `localScale.x`) |
| Outline | 1px `#2b1d2e`. Limbs in front of the body get their own outline layer |
| Import | Sprite Mode *Multiple*, Filter *Point*, Compression *None* |

## Replacing assets without breaking references
Animation clips reference sprites by the texture's GUID (in `.meta`) and the sprite's internal ID. To replace an asset:
- Overwrite the PNG in place, keeping the same dimensions and frame count. References stay valid.
- To rename, move the PNG **and** its `.meta` together, and rename the sprite names inside the `.meta`.

## Characters

| Character | Sheets | Frame size | Feet row (collider) | Frames |
|---|---|---|---|---|
| Mira | `Sprites/Player/mira_{idle,run,jump,attack,attack2,attack3,hurt,parry}.png` | 32×48 | 38 (0.9-unit capsule) | 4 / 4 / 3 / 4 / 4 / 6 / 2 / 3 |
| HUD hearts | `Sprites/UI/ui_hearts.png` (full, empty), `ui_heart_recoverable.png` | 13×12 | — | 2, 1 |
| HUD ember pips | `Sprites/UI/ui_ember.png` (full, empty) | 9×11 | — | 2 |
| Effects | `Sprites/FX/fx_{parry_perfect,parry_imperfect,posture_break,poof}.png` | 32×32 | — | 5 / 4 / 5 / 5 |
| Small effects | `Sprites/FX/fx_{telegraph_parry,telegraph_danger,sparkle}.png` | 16×16 | — | 4 / 4 / 4 |
| Blast cone | `Sprites/FX/fx_blast.png` (muzzle on the left edge) | 64×32 | — | 4 |
| Projectiles | `Sprites/Projectiles/proj_net.png` / `proj_pellet.png` / `proj_net_trap.png` | 24×24 / 8×8 / 32×32 | — | 3 / 2 / 2 |
| Baby dragon | `Sprites/Dragon/dragon_baby_{idle,walk,cheer,struggle}.png` | 32×32 | 23 (0.25 below pivot) | 4 / 4 / 4 / 3 |
| Hunter (trapper) | `Sprites/Enemies/Hunters/hunter_trapper_{idle,walk,attack,club,carry}.png` | 48×48 | 39 (0.5 below pivot) | 4 / 4 / 4 / 4 / 4 |
| Hunter (gunner) | `Sprites/Enemies/Hunters/hunter_gunner_{idle,walk,attack,blast}.png` | 48×48 | 39 (0.5 below pivot) | 4 / 4 / 4 / 5 |
| Hound | `Sprites/Enemies/Hound/hound_{idle,run,lunge}.png` | 48×32 | 27 (0.375 below pivot) | 4 / 4 / 6 |

Later dragon evolution stages (hop, flutter) are added as new pose tables and sheets (`dragon_<stage>_*`).

Animation clips for AI characters are not `.anim` files: `EnemySetupTool` slices sheets into named clips inside `SpriteAnimationSet` assets (`Assets/_Project/ScriptableObjects/Animations`), e.g. `hound_lunge` frames 0–1 = `lunge_windup`, 2–3 = `lunge`, 4–5 = `lunge_recover`. Changing a sheet's frame count requires updating that table (and deleting the sheet's `.meta` so it is re-sliced).
