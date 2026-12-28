"""Phase 6 art: pickups, gates, fireball, ability effects and HUD icons.

World/Pickups (prefix "pickup"):
- pickup_spark   8x8   : currency orb, twinkling (4 frames)
- pickup_shard   16x16 : heart shard (a quarter heart), bobbing glint (4 frames)
- pickup_shrine  32x48 : ember shrine, stone pedestal + floating ember (4 frames); pivot centre, base on the bottom row
- pickup_shrine_spent 32x48 : the same shrine after its ember was taken (1 frame)
- pickup_cache   16x16 : clay spark jar [0] intact, [1] broken (2 frames)
- pickup_bramble 32x32 : thorny bramble wall cell, 3 variants (solid gate burned by fireballs)
- pickup_bramble_burn 32x32 : burning bramble (4 frames)
Projectiles (prefix "proj"): proj_fireball 16x16 (4 frames, flies RIGHT)
FX (prefix "fx"): fx_fire_burst 32x32 (5), fx_wings 32x16 (4, double-jump puff)
UI (prefix "ui"): ui_spark 12x12 (1), ui_shard 13x12 (5 frames: 0..4 quarters)
"""
import math
import random

from palette import (BARK, BARK_DARK, DRAGON, DRAGON_LIGHT, DRAGON_SHADE, EMBER, EYE_SHINE, LEAF_DARK, OUTLINE,
                     PANTS, PANTS_SHADE, SOIL, SOIL_DARK, SOIL_LIGHT, SPARK, STONE, STONE_DARK, STONE_LIGHT,
                     THORN, THORN_LIGHT, WING, SMOKE)
from pixel import Canvas


def spark():
    frames = []
    for i in range(4):
        c = Canvas(8, 8)
        r = 2.2 if i % 2 == 0 else 2.6
        c.ellipse(4, 4, r, r, EMBER)
        c.ellipse(4, 4, r - 1, r - 1, SPARK)
        if i in (1, 3):   # cross glint
            c.set(4, 0, SPARK); c.set(4, 7, SPARK); c.set(0, 4, SPARK); c.set(7, 4, SPARK)
        c.set(3, 3, EYE_SHINE)
        frames.append(c)
    return frames


MINI_HEART = [
    ".FF.FF.",
    "FLWFFFF",
    "FWFFFFS",
    "FFFFFFS",
    ".FFFFS.",
    "..FFS..",
    "...S...",
]


def shard():
    """A small heart crystal with a crack: four of them make a whole heart."""
    frames = []
    for i, dy in enumerate((0, -1, -1, 0)):
        c = Canvas(16, 16)
        c.stamp(MINI_HEART, 4, 5 + dy, {"F": DRAGON, "S": DRAGON_SHADE, "L": DRAGON_LIGHT, "W": EYE_SHINE})
        c.set(8, 6 + dy, DRAGON_SHADE); c.set(7, 7 + dy, DRAGON_SHADE); c.set(8, 8 + dy, DRAGON_SHADE)   # crack
        c.outline(OUTLINE)
        if i == 2:
            c.set(12, 4 + dy, SPARK); c.set(13, 3 + dy, EYE_SHINE)
        frames.append(c)
    return frames


def shrine(lit=True, phase=0):
    c = Canvas(32, 48)
    # pedestal: stepped stone, base on the bottom row (47)
    c.rect(7, 42, 24, 47, STONE_DARK)
    c.rect(8, 41, 23, 45, STONE)
    c.rect(11, 26, 20, 41, STONE)
    c.rect(11, 26, 12, 41, STONE_LIGHT)
    c.rect(19, 27, 20, 41, STONE_DARK)
    c.rect(8, 22, 23, 26, STONE)          # bowl
    c.rect(8, 22, 23, 22, STONE_LIGHT)
    c.rect(9, 25, 22, 26, STONE_DARK)
    for y in (31, 35):                    # carved flame glyph
        c.line(14, y, 17, y, STONE_DARK)
    c.set(15, 33, EMBER if lit else STONE_DARK); c.set(16, 33, EMBER if lit else STONE_DARK)
    c.outline(OUTLINE)
    if lit:
        bob = (0, -1, -2, -1)[phase]
        core = Canvas(32, 48)
        cy = 14 + bob
        core.ellipse(16, cy, 4.5, 5.5, DRAGON)
        core.ellipse(16, cy + 1, 3, 4, EMBER)
        core.ellipse(16, cy + 2, 1.6, 2.2, SPARK)
        core.set(16, cy - 6 - (phase % 2), EMBER)
        core.outline(OUTLINE)
        c.composite(core)
        for k in range(3):                # rising sparks
            sx = 10 + ((phase * 5 + k * 7) % 13)
            sy = 4 + ((phase * 3 + k * 5) % 10)
            c.set(sx, sy, SPARK if k % 2 else EMBER)
    return c


def cache():
    intact = Canvas(16, 16)
    intact.ellipse(8, 10, 5, 5, SOIL)
    intact.ellipse(7, 9, 3, 3.5, SOIL_LIGHT)
    intact.rect(6, 3, 10, 5, SOIL_DARK)
    intact.line(4, 12, 12, 12, SOIL_DARK)
    intact.set(8, 9, EMBER); intact.set(9, 10, SPARK)
    intact.outline(OUTLINE)
    broken = Canvas(16, 16)
    broken.poly([(3, 15), (6, 9), (8, 12), (10, 8), (13, 15)], SOIL)
    broken.line(3, 14, 13, 14, SOIL_DARK)
    broken.rect(1, 13, 2, 15, SOIL_LIGHT)
    broken.rect(13, 12, 14, 13, SOIL_DARK)
    broken.outline(OUTLINE)
    return [intact, broken]


def bramble(seed, burning=0):
    """A wall of tangled thorny vines. Drawn with wrap-around so stacked cells join up."""
    rng = random.Random(seed)
    c = Canvas(32, 32)
    vines = Canvas(32, 32)
    for k in range(9):
        x0, y0 = rng.randint(0, 31), rng.randint(0, 31)
        a = rng.uniform(-1.2, 1.2) + (math.pi / 2 if k % 2 else 0)
        length = rng.randint(18, 30)
        for ox in (-32, 0, 32):           # wrap so the pattern continues into the next cell
            for oy in (-32, 0, 32):
                xa, ya = x0 + ox, y0 + oy
                xb, yb = xa + math.cos(a) * length, ya + math.sin(a) * length
                vines.line(xa, ya, xb, yb, BARK_DARK, 3)
                vines.line(xa, ya, xb, yb, THORN, 1)
                for t in range(1, 4):
                    px, py = xa + (xb - xa) * t / 4, ya + (yb - ya) * t / 4
                    vines.set(px + 1, py - 2, THORN_LIGHT)
                    vines.set(px - 2, py + 1, THORN_LIGHT)
    c.rect(0, 0, 31, 31, OUTLINE)             # deep shadow inside the thicket
    for k in range(10):
        c.ellipse(rng.randint(0, 31), rng.randint(0, 31), 3, 2, LEAF_DARK)
    c.composite(vines)
    if burning:
        for k in range(10 + burning * 4):
            fx, fy = rng.randint(0, 31), rng.randint(0, 31)
            col = (SPARK, EMBER, DRAGON)[rng.randint(0, 2)]
            c.ellipse(fx, fy, 1 + burning * 0.6, 1.5 + burning * 0.8, col)
        if burning >= 3:
            for k in range(14):
                c.set(rng.randint(0, 31), rng.randint(0, 31), SMOKE)
    return c


def fireball():
    frames = []
    for i in range(4):
        c = Canvas(16, 16)
        # trailing flame tongues to the LEFT (flies right)
        for k, (dx, dy, r) in enumerate(((-5, 0, 2.2), (-3, -2 + i % 2, 1.6), (-3, 2 - i % 2, 1.6), (-7, (i % 3) - 1, 1.2))):
            c.ellipse(9 + dx, 8 + dy, r + 0.6, r, DRAGON)
        c.ellipse(9.5, 8, 4, 3.6, DRAGON)
        c.ellipse(10, 8, 3, 2.6, EMBER)
        c.ellipse(10.5, 8, 1.6, 1.4, SPARK)
        c.set(11, 7, EYE_SHINE)
        c.outline(OUTLINE)
        frames.append(c)
    return frames


def fire_burst():
    frames = []
    for i, r in enumerate((4, 7, 10, 12, 13)):
        c = Canvas(32, 32)
        rng = random.Random(40 + i)
        if i < 4:
            c.ellipse(16, 16, r, r * 0.9, DRAGON if i > 1 else EMBER)
            c.ellipse(16, 16, r * 0.7, r * 0.6, EMBER)
            c.ellipse(16, 16, r * 0.4, r * 0.35, SPARK if i < 3 else EMBER)
        for k in range(8 + i * 3):
            a = rng.uniform(0, 2 * math.pi)
            d = rng.uniform(r * 0.6, r + 2)
            c.set(16 + math.cos(a) * d, 16 + math.sin(a) * d, (SPARK, EMBER, SMOKE)[min(2, i // 2)])
        if i >= 3:
            for k in range(6):
                a = rng.uniform(0, 2 * math.pi)
                c.ellipse(16 + math.cos(a) * r * 0.8, 16 + math.sin(a) * r * 0.8, 2, 2, SMOKE)
        frames.append(c)
    return frames


def wings_puff():
    frames = []
    for i in range(4):
        c = Canvas(32, 16)
        spread = 4 + i * 3
        for side in (-1, 1):
            # two ember wing-shapes flaring out sideways under the feet
            pts = [(16, 6), (16 + side * spread, 2 + i), (16 + side * (spread + 2), 8), (16 + side * spread * 0.5, 11)]
            c.poly(pts, WING if i < 2 else EMBER)
            c.line(16, 6, 16 + side * spread, 2 + i, SPARK if i < 3 else EMBER)
        if i >= 2:
            for k in range(5):
                c.set(6 + k * 5, 12 + (k % 2), SPARK)
        frames.append(c)
    return frames


def ui_spark():
    c = Canvas(12, 12)
    c.poly([(6, 0), (8, 5), (12, 6), (8, 7), (6, 12), (4, 7), (0, 6), (4, 5)], EMBER)
    c.poly([(6, 2), (7, 5), (10, 6), (7, 7), (6, 10), (5, 7), (2, 6), (5, 5)], SPARK)
    c.outline(OUTLINE)
    return c


HEART = [
    ".FFF...FFF.",
    "FLWFF.FFFFF",
    "FWLFFFFFFFF",
    "FLFFFFFFFFF",
    "FFFFFFFFFFS",
    ".FFFFFFFFS.",
    "..FFFFFFS..",
    "...FFFFS...",
    "....FFS....",
    ".....S.....",
]


def ui_shard(n):
    """Heart outline with n of 4 quarters filled (TL, TR, BL, BR)."""
    c = Canvas(13, 12)
    full = {"F": DRAGON, "S": DRAGON_SHADE, "L": DRAGON_LIGHT, "W": EYE_SHINE}
    empty = {"F": PANTS_SHADE, "S": PANTS_SHADE, "L": PANTS, "W": PANTS}
    for dy, row in enumerate(HEART):
        for dx, ch in enumerate(row):
            if ch == ".":
                continue
            q = (0 if dx < 5 else 1) + (0 if dy < 4 else 2)
            c.set(1 + dx, 1 + dy, (full if q < n else empty)[ch])
    c.outline(OUTLINE)
    return c


def build_pickups():
    return {
        "spark": spark(), "shard": shard(),
        "shrine": [shrine(True, i) for i in range(4)], "shrine_spent": [shrine(False)],
        "cache": cache(),
        "bramble": [bramble(s) for s in (1, 2, 3)],
        "bramble_burn": [bramble(1, b) for b in (1, 2, 3, 4)],
    }


def build_proj():
    return {"fireball": fireball()}


def build_fx():
    return {"fire_burst": fire_burst(), "wings": wings_puff()}


def build_ui():
    return {"spark": [ui_spark()], "shard": [ui_shard(n) for n in range(5)]}
