"""Forest biome (Phase 5): ground tiles, platforms, hazards and props.

All sprites: 32 PPU (32 px = 1 tile = 1 unit), pivot at the frame centre.
Props are drawn standing on their BOTTOM pixel row, so the room builder puts the sprite's bottom
edge on the floor.

- forest_ground   32x32 x32 : autotile. frame = mask * 2 + variant, mask bits: 1 top, 2 left, 4 right,
                              8 bottom = that side is open (air). Grass grows on open tops.
- forest_plank    32x16 x3  : wooden platform: left cap, middle, right cap. Plank = top 10 rows.
- forest_thorns   32x16 x2  : bramble hazard, rooted on the bottom row.
- forest_tree     96x192    : big tree (mid-ground decor)
- forest_fartree  64x192    : flat silhouette for depth (far background)
- forest_bush     48x32 x2
- forest_grass    16x16 x5  : tuft, tall grass, red flowers, yellow flowers, mushroom
- forest_hut      160x128   : Mira's hut
- forest_sign     32x32     : signpost
- forest_hearth_unlit 32x32 x1, forest_hearth_lit 32x32 x6 : the save point
- forest_prompt   16x16 x2  : "press UP" bubble shown near a hearth
"""
import math

from palette import (BARK, BARK_DARK, BUCKLE, CLEAR, DANGER, EMBER, FAR_TREE, FAR_TREE_DARK, FEATHER,
                     GRASS, GRASS_DARK, GRASS_LIGHT, HAIR_TIP, INNER, LEAF, LEAF_DARK, LEAF_LIGHT,
                     OUTLINE, ROBE_LIGHT, SMOKE, SOIL, SOIL_DARK, SOIL_LIGHT, SPARK, STONE, STONE_DARK,
                     STONE_LIGHT, THATCH, THATCH_SHADE, THORN, THORN_LIGHT, WINDOW_GLOW, WOOD)
from pixel import Canvas

TOP, LEFT, RIGHT, BOTTOM = 1, 2, 4, 8


def _hash(*v):
    h = 2166136261
    for x in v:
        h = ((h ^ (x & 0xFFFFFFFF)) * 16777619) & 0xFFFFFFFF
    return h


# ---------------------------------------------------------------- ground

def ground_tile(mask, variant):
    c = Canvas(32, 32)
    c.rect(0, 0, 31, 31, SOIL)
    # speckles and pebbles (deterministic per variant)
    for i in range(22):
        h = _hash(variant, i, 7)
        x, y = h % 32, (h >> 8) % 32
        c.set(x, y, SOIL_DARK if (h >> 16) % 3 else SOIL_LIGHT)
    for i in range(2 + variant):
        h = _hash(variant, i, 99)
        x, y = 4 + h % 22, 10 + (h >> 8) % 16
        c.rect(x, y, x + 2, y + 1, STONE_DARK)
        c.set(x, y, STONE)
        c.set(x + 1, y, STONE_LIGHT)

    if mask & BOTTOM:
        c.rect(0, 28, 31, 30, SOIL_DARK)
        for x in range(1, 31, 5):                      # little roots
            c.set(x + variant, 27, SOIL_DARK)
        c.line(0, 31, 31, 31, OUTLINE)
    if mask & LEFT:
        c.rect(1, 0, 2, 31, SOIL_DARK)
        c.line(0, 0, 0, 31, OUTLINE)
    if mask & RIGHT:
        c.rect(29, 0, 30, 31, SOIL_DARK)
        c.line(31, 0, 31, 31, OUTLINE)
    if mask & TOP:
        c.rect(0, 1, 31, 6, GRASS)
        c.line(0, 2, 31, 2, GRASS_LIGHT)
        for x in range(32):                            # ragged grass edge hanging into the soil
            d = 7 + (_hash(variant, x, 3) % 3)
            c.rect(x, 6, x, d, GRASS if d < 9 else GRASS_DARK)
            c.set(x, d + 1, GRASS_DARK)
        for x in range(2, 30, 4):                      # blade highlights
            c.set(x + (variant * 2) % 3, 1, GRASS_LIGHT)
        c.line(0, 0, 31, 0, OUTLINE)
        if mask & LEFT:
            c.rect(1, 1, 2, 6, GRASS_DARK)
        if mask & RIGHT:
            c.rect(29, 1, 30, 6, GRASS_DARK)

    # rounded outer corners
    corners = []
    if mask & TOP and mask & LEFT:
        corners.append((0, 0, 1, 1))
    if mask & TOP and mask & RIGHT:
        corners.append((31, 0, -1, 1))
    if mask & BOTTOM and mask & LEFT:
        corners.append((0, 31, 1, -1))
    if mask & BOTTOM and mask & RIGHT:
        corners.append((31, 31, -1, -1))
    for x, y, dx, dy in corners:
        for px, py in ((x, y), (x + dx, y), (x, y + dy)):
            c.set(px, py, CLEAR)
        c.set(x + dx, y + dy, OUTLINE)
        c.set(x + 2 * dx, y, OUTLINE)
        c.set(x, y + 2 * dy, OUTLINE)
    return c


def ground():
    return [ground_tile(mask, v) for mask in range(16) for v in range(2)]


# ---------------------------------------------------------------- platforms and hazards

def plank():
    frames = []
    for part in ("left", "mid", "right"):
        c = Canvas(32, 16)
        x0 = 2 if part == "left" else 0
        x1 = 29 if part == "right" else 31
        c.rect(x0, 1, x1, 8, WOOD)
        c.line(x0, 2, x1, 2, BARK)          # top highlight edge in darker wood for contrast
        c.line(x0, 5, x1, 5, BARK_DARK)     # plank seam
        for x in range(x0 + 3, x1, 9):
            c.set(x, 3, BARK_DARK)          # grain
            c.set(x + 4, 7, BARK_DARK)
        if part != "mid":                   # nail + support bracket under the cap
            nx = 6 if part == "left" else 25
            c.set(nx, 3, BUCKLE)
            c.line(nx, 9, nx + (3 if part == "left" else -3), 13, BARK_DARK, 2)
        c.outline(OUTLINE)
        frames.append(c)
    return frames


def thorns():
    frames = []
    for v in range(2):
        c = Canvas(32, 16)
        for k in range(4):                  # arching stems from the ground
            x = 2 + k * 8 + v * 3
            top = 4 + (_hash(v, k) % 4)
            c.line(x, 15, x + 3, top, THORN, 2)
            c.line(x + 3, top, x + 6, 15, THORN, 1)
        for i in range(14):                 # spikes
            h = _hash(v, i, 5)
            x, y = 1 + h % 30, 5 + (h >> 8) % 9
            if c.get(x, y)[3]:
                c.set(x, y - 1, THORN_LIGHT)
                c.set(x + (1 if h & 1 else -1), y - 1, THORN_LIGHT)
        c.outline(OUTLINE)
        frames.append(c)
    return frames


# ---------------------------------------------------------------- vegetation

def canopy(c, cx, cy, rx, ry, seed, dark=LEAF_DARK, mid=LEAF, light=LEAF_LIGHT):
    blobs = []
    for i in range(9):
        h = _hash(seed, i)
        a = (h % 628) / 100.0
        r = 0.55 + ((h >> 10) % 40) / 100.0
        blobs.append((cx + math.cos(a) * rx * r * 0.7, cy + math.sin(a) * ry * r * 0.6, rx * 0.45, ry * 0.45))
    blobs.append((cx, cy, rx * 0.6, ry * 0.6))
    for bx, by, brx, bry in blobs:
        c.ellipse(bx, by + 2, brx, bry, dark)
    for bx, by, brx, bry in blobs:
        c.ellipse(bx, by, brx * 0.9, bry * 0.85, mid)
    for bx, by, brx, bry in blobs[:6]:
        c.ellipse(bx - brx * 0.3, by - bry * 0.35, brx * 0.35, bry * 0.3, light)


def tree():
    c = Canvas(96, 192)
    # trunk with flared roots
    c.poly([(38, 191), (42, 70), (54, 70), (58, 191)], BARK)
    c.poly([(28, 191), (40, 172), (44, 191)], BARK)
    c.poly([(68, 191), (56, 172), (52, 191)], BARK)
    for x in (44, 49, 53):
        c.line(x, 80, x - 1 + (x % 3), 188, BARK_DARK)
    c.ellipse(48, 130, 3, 5, BARK_DARK)              # knot hole
    # a branch
    c.line(54, 100, 72, 84, BARK, 4)
    canopy(c, 48, 52, 46, 46, 1)
    canopy(c, 74, 80, 18, 14, 2)
    c.outline(OUTLINE)
    return [c]


def fartree():
    c = Canvas(64, 192)
    c.rect(28, 70, 35, 191, FAR_TREE)
    for i in range(5):
        y = 20 + i * 22
        half = 10 + i * 5
        c.poly([(32, y - 18), (32 - half, y + 16), (32 + half, y + 16)], FAR_TREE)
        c.line(32 - half + 3, y + 15, 32 + half - 3, y + 15, FAR_TREE_DARK)
    return [c]


def bush():
    frames = []
    for v in range(2):
        c = Canvas(48, 32)
        canopy(c, 24, 20, 22, 14, 10 + v)
        c.rect(2, 30, 45, 31, CLEAR)
        c.outline(OUTLINE)
        frames.append(c)
    return frames


def grass():
    frames = []
    # tuft
    c = Canvas(16, 16)
    for dx, h in ((-3, 4), (-1, 6), (1, 7), (3, 5), (5, 3)):
        c.line(7 + dx, 15, 7 + dx + (1 if dx > 0 else 0), 15 - h, GRASS)
        c.set(7 + dx, 15 - h, GRASS_LIGHT)
    frames.append(c)
    # tall grass
    c = Canvas(16, 16)
    for dx, h in ((-4, 7), (-2, 11), (0, 13), (2, 10), (4, 8)):
        c.line(7 + dx, 15, 7 + dx + dx // 2, 15 - h, GRASS_DARK if dx % 4 else GRASS)
        c.set(7 + dx + dx // 2, 15 - h, GRASS_LIGHT)
    frames.append(c)
    # flowers
    for petal in (FEATHER, ROBE_LIGHT):
        c = Canvas(16, 16)
        for fx, h in ((4, 6), (9, 9), (12, 5)):
            c.line(fx, 15, fx, 15 - h, GRASS)
            for px, py in ((0, -1), (1, 0), (-1, 0), (0, 1)):
                c.set(fx + px, 15 - h + py, petal)
            c.set(fx, 15 - h, SPARK)
        frames.append(c)
    # mushrooms
    c = Canvas(16, 16)
    for mx, h, r in ((5, 5, 3), (11, 3, 2)):
        c.rect(mx, 15 - h, mx, 15, SMOKE)
        c.ellipse(mx + 0.5, 15 - h, r, 2, FEATHER)
        c.set(mx - 1, 14 - h, SPARK)
    c.outline(OUTLINE)
    frames.append(c)
    return frames


# ---------------------------------------------------------------- buildings and props

def hut():
    c = Canvas(160, 128)
    # stone foundation
    c.rect(18, 112, 141, 127, STONE_DARK)
    for i in range(14):
        x = 20 + i * 9
        c.rect(x, 113 + (i % 2) * 6, x + 6, 117 + (i % 2) * 6, STONE)
        c.set(x + 1, 113 + (i % 2) * 6, STONE_LIGHT)
    # plank walls
    c.rect(24, 60, 135, 111, WOOD)
    for x in range(24, 136, 8):
        c.line(x, 60, x, 111, BARK_DARK)
    c.line(24, 86, 135, 86, BARK)
    # door
    c.rect(94, 74, 116, 111, BARK_DARK)
    c.rect(96, 76, 114, 111, BARK)
    c.line(105, 76, 105, 111, BARK_DARK)
    c.ellipse(111, 94, 1.5, 1.5, BUCKLE)
    # glowing round window
    c.ellipse(56, 84, 11, 11, BARK_DARK)
    c.ellipse(56, 84, 9, 9, WINDOW_GLOW)
    c.ellipse(53, 81, 3, 3, SPARK)
    c.line(56, 75, 56, 93, BARK_DARK)
    c.line(47, 84, 65, 84, BARK_DARK)
    # chimney
    c.rect(112, 14, 124, 44, STONE_DARK)
    for y in range(16, 44, 6):
        c.rect(113, y, 123, y + 3, STONE)
    # thatched roof
    c.poly([(4, 66), (80, 6), (156, 66)], THATCH)
    c.poly([(4, 66), (80, 6), (84, 10), (14, 66)], THATCH_SHADE)
    for i in range(12):
        y = 14 + i * 5
        half = (y - 6) * 76 / 60
        c.line(80 - half + 4, y, 80 + half - 4, y, THATCH_SHADE if i % 2 else THATCH)
    c.line(6, 66, 154, 66, THATCH_SHADE)
    c.outline(OUTLINE)
    # smoke wisps (no outline)
    for i, (x, y, r) in enumerate(((118, 9, 3), (122, 4, 2), (116, 1, 1.5))):
        c.ellipse(x, y, r, r, SMOKE)
    return [c]


def sign():
    c = Canvas(32, 32)
    c.rect(14, 12, 17, 31, BARK)
    c.line(15, 13, 15, 31, BARK_DARK)
    c.rect(4, 4, 27, 14, WOOD)
    c.line(5, 7, 26, 7, BARK_DARK)
    c.line(5, 11, 22, 11, BARK_DARK)
    c.set(6, 5, BUCKLE)
    c.set(25, 5, BUCKLE)
    c.outline(OUTLINE)
    return [c]


def hearth_base(c):
    # stone ring
    for i, x in enumerate(range(5, 27, 5)):
        c.ellipse(x + 1.5, 28.5, 3, 2.5, STONE_DARK if i % 2 else STONE)
        c.set(x, 27, STONE_LIGHT)
    # crossed logs
    c.line(8, 26, 24, 21, WOOD, 3)
    c.line(8, 21, 24, 26, BARK, 3)
    c.set(8, 21, SOIL_LIGHT)
    c.set(24, 21, SOIL_LIGHT)


def hearth_unlit():
    c = Canvas(32, 32)
    hearth_base(c)
    c.outline(OUTLINE)
    c.set(17, 17, SMOKE)          # a lone wisp: it's cold
    c.set(16, 14, SMOKE)
    return [c]


def hearth_lit():
    frames = []
    for i in range(6):
        c = Canvas(32, 32)
        hearth_base(c)
        c.outline(OUTLINE)
        flame = Canvas(32, 32)
        sway = [0, 1, 1, 0, -1, -1][i]
        hgt = [13, 15, 12, 14, 16, 13][i]
        base = 22
        flame.poly([(9, base), (16 + sway, base - hgt), (23, base)], DANGER)
        flame.poly([(11, base), (16 + sway, base - hgt + 3), (21, base)], EMBER)
        flame.poly([(13, base), (16 + sway, base - hgt + 7), (19, base)], SPARK)
        side = [(11, 7), (21, 9), (12, 9), (20, 6), (10, 8), (22, 7)][i]
        flame.poly([(side[0] - 2, base), (side[0] + (1 if i % 2 else -1), base - side[1]), (side[0] + 2, base)], EMBER)
        for k in range(2):                            # rising sparks
            sy = (base - hgt - 2) - ((i * 3 + k * 5) % 8)
            sx = 13 + ((i * 5 + k * 7) % 7)
            if sy > 0:
                flame.set(sx, sy, SPARK if k else EMBER)
        c.composite(flame)
        frames.append(c)
    return frames


def prompt():
    frames = []
    for bob in (0, 1):
        c = Canvas(16, 16)
        c.rect(3, 2 + bob, 12, 12 + bob, INNER)
        c.line(7.5, 4 + bob, 7.5, 10 + bob, SPARK)       # up arrow
        c.line(5, 7 + bob, 7, 5 + bob, SPARK)
        c.line(10, 7 + bob, 8, 5 + bob, SPARK)
        c.set(7, 4 + bob, SPARK)
        c.set(8, 4 + bob, SPARK)
        c.set(12, 12 + bob, HAIR_TIP)
        c.outline(OUTLINE)
        frames.append(c)
    return frames


def build():
    return {
        "ground": ground(),
        "plank": plank(),
        "thorns": thorns(),
        "tree": tree(),
        "fartree": fartree(),
        "bush": bush(),
        "grass": grass(),
        "hut": hut(),
        "sign": sign(),
        "hearth_unlit": hearth_unlit(),
        "hearth_lit": hearth_lit(),
        "prompt": prompt(),
    }
