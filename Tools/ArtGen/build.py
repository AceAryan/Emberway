"""Build all generated art into the Unity project.

Usage (from repo root):
    python Tools/ArtGen/build.py                  # write sprite sheets (+ missing .meta files) into Assets/Art
    python Tools/ArtGen/build.py --preview DIR    # also write 8x upscaled previews into DIR
    python Tools/ArtGen/build.py gloom warden     # only these file prefixes

Existing .meta files are never touched, so Unity references stay valid across rebuilds.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import backdrop  # noqa: E402
import biomes  # noqa: E402
import bosses  # noqa: E402
import creatures  # noqa: E402
import cutscenes  # noqa: E402
import story_art  # noqa: E402
import dragon  # noqa: E402
import dragon_grown  # noqa: E402
import forest  # noqa: E402
import fx  # noqa: E402
import slash_art  # noqa: E402
import hound  # noqa: E402
import hunter  # noqa: E402
import mira  # noqa: E402
import progression_art  # noqa: E402
import projectiles  # noqa: E402
import ui  # noqa: E402
import ui_kit  # noqa: E402
from metagen import ensure_folder_meta, ensure_sheet_meta  # noqa: E402
from pixel import preview, sheet  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SPRITES = os.path.join(ROOT, "Assets", "Art", "Sprites")

# (output folder, file prefix, {anim: [frames]})
TARGETS = [
    (os.path.join(SPRITES, "Player"), "mira", mira.build),
    (os.path.join(SPRITES, "Dragon"), "dragon_baby", dragon.build),
    (os.path.join(SPRITES, "Dragon"), "dragon_hop", dragon_grown.build_hop),
    (os.path.join(SPRITES, "Dragon"), "dragon_flutter", dragon_grown.build_flutter),
    (os.path.join(SPRITES, "Enemies", "Hunters"), "hunter_trapper", lambda: hunter.build("trapper")),
    (os.path.join(SPRITES, "Enemies", "Hunters"), "hunter_gunner", lambda: hunter.build("gunner")),
    (os.path.join(SPRITES, "Enemies", "Hound"), "hound", hound.build),
    (os.path.join(SPRITES, "Projectiles"), "proj", projectiles.build),
    (os.path.join(SPRITES, "UI"), "ui", ui.build),
    (os.path.join(SPRITES, "FX"), "fx", fx.build),
    (os.path.join(SPRITES, "World", "Forest"), "forest", forest.build),
    (os.path.join(SPRITES, "World", "Environment"), "env", backdrop.build),
    # Phase 6
    (os.path.join(SPRITES, "World", "Pickups"), "pickup", progression_art.build_pickups),
    (os.path.join(SPRITES, "Projectiles"), "proj", progression_art.build_proj),
    (os.path.join(SPRITES, "FX"), "fx", progression_art.build_fx),
    (os.path.join(SPRITES, "UI"), "ui", progression_art.build_ui),
    # Loaded by name at runtime (CutscenePlayer), so they live under Resources.
    (os.path.join(ROOT, "Assets", "_Project", "Resources", "Cutscenes"), "cut", cutscenes.build),
    # Phase 7: biomes, biome enemies, bosses
    (os.path.join(SPRITES, "World", "Gloom"), "gloom", biomes.build("gloom")),
    (os.path.join(SPRITES, "World", "Cinder"), "cinder", biomes.build("cinder")),
    (os.path.join(SPRITES, "World", "Gateway"), "gateway", biomes.build("gateway")),
    (os.path.join(SPRITES, "World", "Environment"), "env", biomes.build_backdrops),
    (os.path.join(SPRITES, "Enemies", "Shellback"), "shellback", creatures.build_shellback),
    (os.path.join(SPRITES, "Enemies", "Bat"), "bat", creatures.build_bat),
    (os.path.join(SPRITES, "Enemies", "Spitter"), "spitter", creatures.build_spitter),
    (os.path.join(SPRITES, "Enemies", "Bosses"), "gloomwing", bosses.build_gloomwing),
    (os.path.join(SPRITES, "Enemies", "Bosses"), "warden", bosses.build_warden),
    (os.path.join(SPRITES, "Projectiles"), "proj", bosses.build_proj),
    (os.path.join(SPRITES, "World", "Pickups"), "pickup", bosses.build_seal),
    # Phase 9: story
    (os.path.join(ROOT, "Assets", "_Project", "Resources", "Portraits"), "portrait", story_art.build_portraits),
    (os.path.join(ROOT, "Assets", "_Project", "Resources", "Cutscenes"), "cut", story_art.build_stills),
    (os.path.join(SPRITES, "World", "Gateway"), "gate", story_art.build_gate),
    # Phase 10: New Game+
    (os.path.join(SPRITES, "World", "Pickups"), "memento", story_art.build_memento),
    # 5.6: sword slash arcs (loaded at runtime by PlayerFx.Slash)
    (os.path.join(ROOT, "Assets", "_Project", "Resources", "Fx"), "slash", slash_art.build),
    # 5.6 Polish: framed UI (9-slice in code)
    (os.path.join(ROOT, "Assets", "_Project", "Resources", "UI"), "uikit", ui_kit.build),
]


def main():
    prev_dir = None
    if "--preview" in sys.argv:
        prev_dir = sys.argv[sys.argv.index("--preview") + 1]
        os.makedirs(prev_dir, exist_ok=True)

    only = [a for a in sys.argv[1:] if not a.startswith("--") and a != prev_dir]
    for folder, prefix, builder in TARGETS:
        if only and prefix not in only:
            continue
        os.makedirs(folder, exist_ok=True)
        ensure_folder_meta(folder, ROOT)
        for anim, frames in builder().items():
            img = sheet(frames)
            path = os.path.join(folder, f"{prefix}_{anim}.png")
            img.save(path)
            ensure_sheet_meta(path, frames[0].w, frames[0].h, len(frames), ROOT)
            print("wrote", os.path.relpath(path, ROOT), img.size)
            if prev_dir:
                preview(img).save(os.path.join(prev_dir, f"{prefix}_{anim}.png"))


if __name__ == "__main__":
    main()
