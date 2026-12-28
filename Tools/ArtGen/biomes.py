"""Phase 7 biomes: Gloom Hollows, Cinder Heights, Realm Gateway.

Same sizes and conventions as forest.py / backdrop.py so WorldBuilder can swap them in per room (layout
"biome:"). Files: World/<Biome>/<biome>_<part>.png and Environment/env_bg_<biome>_<layer>.png.

  ground 32x32 x32 (autotile, frame = mask * 2 + variant), plank 32x16 x3, hazard 32x16 x2 ('^'),
  bush 48x32 x2 ('b'), grass 16x16 x5 (surface tufts), tree 96x192 ('|'), fartree 64x192 ('!'),
  decor_rock 32x16 x3, decor_hang 32x32 x3 (hangs from the top row), decor_glow 16x16 x2 (lit decor)
  backdrops 640x360, seamless left-right.
"""
import math

from backdrop import BAYER4, H, W, _hash, _rand, gradient, ridge, with_alpha
from palette import (ASH, ASH_LIGHT, AURORA, AURORA_VIOLET, BASALT, BASALT_DARK, BASALT_LIGHT, CINDER_SKY_LOW,
                     CINDER_SKY_MID, CINDER_SKY_TOP, CLEAR, CRYSTAL, CRYSTAL_DARK, CRYSTAL_LIGHT, EMBER, EYE_SHINE,
                     GATE_SKY, GATE_SKY_LOW, GLOOM_FAR, GLOOM_MID, GLOOM_MOSS, GLOOM_MOSS_LIGHT, GLOOM_ROCK,
                     GLOOM_ROCK_DARK, GLOOM_ROCK_LIGHT, GLOOM_SKY, GOLD, GOLD_SHADE, LAVA, LAVA_DARK, LAVA_LIGHT,
                     MARBLE, MARBLE_DARK, MARBLE_SHADE, METAL, METAL_SHADE, MUSH_GLOW, OUTLINE, PEAK, PEAK_FAR,
                     SPARK, STAR, HAIR_TIP, FEATHER, ROBE_LIGHT)
from pixel import Canvas

TOP, LEFT, RIGHT, BOTTOM = 1, 2, 4, 8


def blend(c, x, y, col):
    """Alpha-blend a colour onto an opaque canvas (setting it directly would punch a hole)."""
    if not (0 <= x < c.w and 0 <= y < c.h):
        return
    x, y = int(x), int(y)
    r, g, b, a = c.get(x, y)
    k = col[3] / 255
    c.set(x, y, (int(r + (col[0] - r) * k), int(g + (col[1] - g) * k), int(b + (col[2] - b) * k), a))

STYLES = {
    "gloom": dict(base=GLOOM_ROCK, dark=GLOOM_ROCK_DARK, light=GLOOM_ROCK_LIGHT, top=GLOOM_MOSS,
                  top_light=GLOOM_MOSS_LIGHT, top_dark=GLOOM_ROCK_DARK, glint=CRYSTAL_LIGHT),
    "cinder": dict(base=BASALT, dark=BASALT_DARK, light=BASALT_LIGHT, top=ASH, top_light=ASH_LIGHT,
                   top_dark=BASALT_DARK, glint=LAVA, vein=LAVA_DARK),
    "gateway": dict(base=MARBLE_SHADE, dark=MARBLE_DARK, light=MARBLE, top=GOLD, top_light=SPARK,
                    top_dark=GOLD_SHADE, glint=AURORA, bricks=True),
}


# =====================================================================  ground

def ground_tile(style, mask, variant):
    s = STYLES[style]
    c = Canvas(32, 32)
    c.rect(0, 0, 31, 31, s["base"])
    if s.get("bricks"):                                   # cut marble blocks
        for row, y in enumerate(range(0, 32, 10)):
            c.line(0, y + 9, 31, y + 9, s["dark"])
            off = (row * 11 + variant * 5) % 16
            for x in range(off, 32, 16):
                c.line(x, y, x, y + 9, s["dark"])
            c.line(0, y, 31, y, s["light"])
    else:
        for i in range(26):
            h = _hash(variant, i, 7, len(style))
            x, y = h % 32, (h >> 8) % 32
            c.set(x, y, s["dark"] if (h >> 16) % 3 else s["light"])
        for i in range(2 + variant):                      # chunky stones
            h = _hash(variant, i, 99, len(style))
            x, y = 3 + h % 24, 10 + (h >> 8) % 16
            c.rect(x, y, x + 3, y + 2, s["dark"])
            c.line(x, y, x + 2, y, s["light"])
    if "vein" in s and _hash(mask, variant, 17) % 3 == 0:   # cinder: the odd glowing crack
        x, y = 4 + _hash(mask, variant, 19) % 22, 31
        for k in range(14):
            c.set(x, y, s["vein"] if k % 4 else LAVA)
            x += (_hash(variant, k, 5) % 3) - 1
            y -= 2
    if _hash(variant, mask, 3) % 4 == 0:                  # an occasional glint
        gx, gy = 8 + _hash(variant, 1) % 16, 14 + _hash(variant, 2) % 12
        c.set(gx, gy, s["glint"])

    if mask & BOTTOM:
        c.rect(0, 28, 31, 30, s["dark"])
        c.line(0, 31, 31, 31, OUTLINE)
    if mask & LEFT:
        c.rect(1, 0, 2, 31, s["dark"])
        c.line(0, 0, 0, 31, OUTLINE)
    if mask & RIGHT:
        c.rect(29, 0, 30, 31, s["dark"])
        c.line(31, 0, 31, 31, OUTLINE)
    if mask & TOP:
        if style == "gateway":
            c.rect(0, 1, 31, 4, s["top"])
            c.line(0, 2, 31, 2, s["top_light"])
            c.line(0, 5, 31, 5, s["top_dark"])
            for x in range(3 + variant * 4, 32, 8):       # rune notches
                c.set(x, 3, s["top_dark"])
        else:
            c.rect(0, 1, 31, 5, s["top"])
            c.line(0, 2, 31, 2, s["top_light"])
            for x in range(32):
                d = 6 + (_hash(variant, x, 3, len(style)) % 3)
                c.rect(x, 5, x, d, s["top"] if d < 8 else s["top_dark"])
            for x in range(2, 30, 5):
                c.set(x + variant, 1, s["top_light"])
            if style == "gloom":                          # glowing moss specks
                for x in range(4 + variant * 3, 32, 11):
                    c.set(x, 3, MUSH_GLOW)
            if style == "cinder":                         # embers in the ash
                for x in range(6 + variant * 5, 32, 13):
                    c.set(x, 4, EMBER)
        c.line(0, 0, 31, 0, OUTLINE)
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


# =====================================================================  platforms, hazards

def plank(style):
    s = STYLES[style]
    frames = []
    for part in ("left", "mid", "right"):
        c = Canvas(32, 16)
        x0 = 2 if part == "left" else 0
        x1 = 29 if part == "right" else 31
        if style == "cinder":                             # iron grate
            c.rect(x0, 1, x1, 6, METAL_SHADE)
            c.line(x0, 1, x1, 1, METAL)
            for x in range(x0 + 2, x1, 4):
                c.line(x, 2, x, 5, BASALT_DARK)
            if part != "mid":
                nx = 5 if part == "left" else 26
                c.line(nx, 7, nx, 15, METAL_SHADE, 2)    # chain / post
        else:                                             # stone slab ledge
            c.rect(x0, 1, x1, 8, s["light"] if style == "gloom" else s["base"])
            c.line(x0, 1, x1, 1, s["top_light"] if style == "gateway" else s["light"])
            c.line(x0, 8, x1, 8, s["dark"])
            for x in range(x0 + 5, x1, 11):
                c.line(x, 3, x + 2, 6, s["dark"])
            if part != "mid":
                nx = 6 if part == "left" else 25
                c.poly([(nx - 3, 9), (nx + 3, 9), (nx, 14)], s["dark"])
            if style == "gateway":
                c.line(x0, 2, x1, 2, GOLD)
        c.outline(OUTLINE)
        frames.append(c)
    return frames


def hazard(style):
    frames = []
    for v in range(2):
        c = Canvas(32, 16)
        if style == "cinder":                             # bubbling magma
            c.rect(0, 9, 31, 15, LAVA_DARK)
            c.rect(0, 10, 31, 15, LAVA)
            for x in range(32):
                y = 9 + int(1.2 * math.sin(x * 0.5 + v * 2))
                c.set(x, y, LAVA_LIGHT)
            for i in range(3):
                bx = (5 + i * 11 + v * 4) % 30 + 1
                c.ellipse(bx, 8 - v, 1.6, 1.6, LAVA_LIGHT)
                c.set(bx, 6 - v * 2, SPARK)
        else:                                             # crystal shards (gloom) / broken rune spikes (gateway)
            col, light, dark = (CRYSTAL, CRYSTAL_LIGHT, CRYSTAL_DARK) if style == "gloom" else (MARBLE, AURORA, MARBLE_DARK)
            for k in range(5):
                x = 2 + k * 6 + v * 2
                h = 7 + _hash(v, k, len(style)) % 7
                lean = (_hash(k, v) % 3) - 1
                c.poly([(x - 2, 16), (x + lean, 15 - h), (x + 3, 16)], dark)
                c.poly([(x - 1, 16), (x + lean, 16 - h), (x + 1, 16)], col)
                c.set(x + lean, 16 - h, light)
                c.set(x + lean, 17 - h, light)
            c.outline(OUTLINE)
        frames.append(c)
    return frames


# =====================================================================  props

def crystal(c, x, base, h, w, col=CRYSTAL, light=CRYSTAL_LIGHT, dark=CRYSTAL_DARK, lean=0):
    c.poly([(x - w, base), (x - w + lean, base - h * 0.8), (x + lean, base - h), (x + w + lean, base - h * 0.8), (x + w, base)], dark)
    c.poly([(x - w + 2, base), (x - w + 2 + lean, base - h * 0.78), (x + lean, base - h + 3), (x + lean, base)], col)
    c.line(x + lean, base - h + 3, x - w + 3 + lean, base - h * 0.75, light)


def bush(style):
    frames = []
    for v in range(2):
        c = Canvas(48, 32)
        if style == "gloom":                              # glowing fungus cluster
            for i, (x, h, r) in enumerate(((12, 10, 6), (24, 15, 8), (36, 8, 5), (18 + v * 10, 6, 4))):
                c.rect(x - 1, 31 - h, x + 1, 31, GLOOM_MOSS)
                c.ellipse(x, 31 - h, r, r * 0.55, CRYSTAL_DARK if i % 2 else GLOOM_MOSS_LIGHT)
                c.ellipse(x - 1, 31 - h - 1, r * 0.6, r * 0.3, CRYSTAL_LIGHT if i % 2 else MUSH_GLOW)
        elif style == "cinder":                           # charred shrub
            for k in range(6 + v):
                a = math.radians(200 + k * (140 / (5 + v)))
                L = 12 + (k % 3) * 4
                c.line(24, 31, 24 + math.cos(a) * L, 31 + math.sin(a) * L, BASALT_DARK, 2)
                c.set(24 + math.cos(a) * L, 31 + math.sin(a) * L, EMBER if k % 2 else ASH_LIGHT)
            c.ellipse(24, 29, 10, 3, ASH)
        else:                                             # marble rubble with pale flowers
            c.poly([(6, 31), (10, 20), (22, 18), (26, 31)], MARBLE_SHADE)
            c.poly([(20, 31), (26, 22), (40, 24), (44, 31)], MARBLE)
            c.line(10, 20, 22, 18, MARBLE)
            for fx in (14 + v * 6, 30, 38 - v * 3):
                c.line(fx, 31, fx, 24, (0x6f, 0x9a, 0x3c, 255))
                c.set(fx, 23, AURORA)
                c.set(fx - 1, 23, EYE_SHINE)
        c.outline(OUTLINE)
        frames.append(c)
    return frames


def grass(style):
    frames = []
    for v in range(5):
        c = Canvas(16, 16)
        if style == "gloom":
            if v < 2:
                crystal(c, 7 + v, 15, 6 + v * 3, 2, lean=v)
            elif v < 4:
                for dx, h in ((-3, 3), (0, 5), (3, 4)):
                    c.line(7 + dx, 15, 7 + dx, 15 - h, GLOOM_MOSS_LIGHT)
                    c.set(7 + dx, 15 - h, MUSH_GLOW if v == 3 else GLOOM_MOSS_LIGHT)
            else:
                c.rect(7, 11, 7, 15, GLOOM_MOSS)
                c.ellipse(7.5, 11, 3, 1.8, CRYSTAL)
                c.set(6, 10, CRYSTAL_LIGHT)
        elif style == "cinder":
            if v < 3:
                for dx, h in ((-3, 3), (-1, 5), (2, 4), (4, 2)):
                    c.line(7 + dx, 15, 7 + dx + (1 if dx > 0 else 0), 15 - h, ASH_LIGHT if v != 1 else ASH)
                if v == 2:
                    c.set(8, 9, EMBER)
            else:
                c.ellipse(8, 14, 4 - v + 3, 2, BASALT_LIGHT)
                c.set(7, 13, LAVA if v == 4 else ASH_LIGHT)
        else:
            for fx, h in ((4, 5), (9, 8), (12, 4)):
                c.line(fx, 15, fx, 15 - h, (0x6f, 0x9a, 0x3c, 255))
                petal = [AURORA, AURORA_VIOLET, EYE_SHINE, GOLD, ROBE_LIGHT][v]
                for px, py in ((0, -1), (1, 0), (-1, 0), (0, 1)):
                    c.set(fx + px, 15 - h + py, petal)
                c.set(fx, 15 - h, SPARK)
        if style != "gateway" or True:
            c.outline(OUTLINE)
        frames.append(c)
    return frames


def tree(style):
    c = Canvas(96, 192)
    if style == "gloom":                                  # a towering crystal spire on a rock base
        c.poly([(20, 191), (30, 150), (66, 146), (78, 191)], GLOOM_ROCK)
        c.line(30, 150, 66, 146, GLOOM_ROCK_LIGHT)
        crystal(c, 48, 160, 150, 14, lean=4)
        crystal(c, 30, 165, 70, 8, lean=-6)
        crystal(c, 66, 168, 90, 9, lean=7)
        crystal(c, 56, 178, 40, 6, lean=2)
    elif style == "cinder":                               # dead, charred tree
        c.poly([(40, 191), (44, 60), (52, 60), (57, 191)], BASALT_DARK)
        c.line(46, 70, 47, 188, BASALT)
        for (x0, y0, x1, y1, w) in ((50, 100, 76, 70, 4), (76, 70, 86, 62, 2), (46, 120, 18, 92, 4), (18, 92, 10, 80, 2),
                                    (48, 75, 34, 46, 3), (52, 66, 64, 36, 3), (64, 36, 70, 26, 2)):
            c.line(x0, y0, x1, y1, BASALT_DARK, w)
        for (x, y) in ((86, 62), (10, 80), (70, 26), (34, 46)):
            c.set(x, y, EMBER)
        c.line(47, 130, 49, 160, LAVA_DARK)               # a smouldering crack
        c.poly([(30, 191), (42, 178), (46, 191)], BASALT_DARK)
        c.poly([(66, 191), (54, 178), (50, 191)], BASALT_DARK)
    else:                                                 # broken marble column with a gold band
        c.rect(30, 191 - 8, 66, 191, MARBLE_SHADE)
        c.rect(34, 70, 62, 183, MARBLE)
        for x in (39, 45, 51, 57):
            c.line(x, 72, x, 182, MARBLE_SHADE)
        c.rect(30, 62, 66, 70, MARBLE)
        c.line(30, 66, 66, 66, GOLD)
        c.poly([(34, 62), (40, 48), (48, 56), (54, 44), (62, 62)], MARBLE)   # broken top
        c.line(36, 120, 58, 120, GOLD_SHADE)
        for i in range(4):                                # aurora vine
            c.line(62 - i * 8, 150 - i * 20, 56 - i * 8, 130 - i * 20, AURORA)
    c.outline(OUTLINE)
    return [c]


def fartree(style):
    c = Canvas(64, 192)
    col = {"gloom": GLOOM_MID, "cinder": PEAK_FAR, "gateway": MARBLE_DARK}[style]
    if style == "gloom":
        c.poly([(18, 191), (30, 40), (34, 30), (40, 60), (48, 191)], col)
        c.poly([(40, 191), (52, 110), (58, 191)], col)
    elif style == "cinder":
        c.rect(29, 70, 34, 191, col)
        c.line(32, 100, 50, 70, col, 3)
        c.line(31, 120, 12, 96, col, 3)
        c.line(32, 80, 26, 50, col, 2)
    else:
        c.rect(22, 50, 42, 191, col)
        c.rect(18, 42, 46, 50, col)
    return [c]


def decor_rock(style):
    s = STYLES[style]
    frames = []
    for v in range(3):
        c = Canvas(32, 16)
        w, h, cx = [10, 14, 7][v], [6, 8, 4][v], 16 + [0, 2, -3][v]
        c.ellipse(cx, 16 - h / 2, w, h, s["base"])
        c.ellipse(cx - 2, 16 - h / 2 - 1, w - 4, h - 3, s["light"])
        if v == 1:
            c.set(cx + 4, 11, s["glint"])
        c.outline(OUTLINE)
        frames.append(c)
    return frames


def decor_hang(style):
    frames = []
    for v in range(3):
        c = Canvas(32, 32)
        if style == "gateway":                            # hanging vines with glowing buds
            for k in range(2 + v):
                x = 6 + k * 9 + v * 2
                L = 10 + _hash(v, k) % 16
                for y in range(L):
                    c.set(x + int(1.5 * math.sin(y * 0.4 + k)), y, (0x4c, 0x72, 0x30, 255))
                c.set(x, L, AURORA)
        else:                                             # stalactites (gloom crystal tips / cinder ember tips)
            col, light = (GLOOM_ROCK, GLOOM_ROCK_LIGHT) if style == "gloom" else (BASALT, BASALT_LIGHT)
            tip = CRYSTAL_LIGHT if style == "gloom" else EMBER
            for k in range(1 + v):
                x = 8 + k * 9 + v * 3
                L = 8 + _hash(v, k, 4) % 18
                c.poly([(x - 4, 0), (x + 4, 0), (x, L)], col)
                c.line(x - 3, 0, x - 1, L - 3, light)
                c.set(x, L - 1, tip)
            c.outline(OUTLINE)
        frames.append(c)
    return frames


def decor_glow(style):
    frames = []
    for v in range(2):
        c = Canvas(16, 16)
        if style == "gloom":
            crystal(c, 6, 15, 9 + v * 3, 3, lean=-1)
            crystal(c, 11, 15, 6, 2, lean=1)
        elif style == "cinder":                           # lava vent
            c.ellipse(8, 14, 6, 2.5, BASALT)
            c.ellipse(8, 13.5, 3, 1.2, LAVA)
            c.set(8, 13, LAVA_LIGHT)
            c.set(7 + v, 10, EMBER)
            c.set(9 - v, 7, SPARK)
        else:                                             # rune stone
            c.poly([(4, 15), (5, 4), (8, 2), (11, 4), (12, 15)], MARBLE_SHADE)
            c.line(8, 5, 8, 12, AURORA if v else AURORA_VIOLET)
            c.line(6, 8, 10, 8, AURORA if v else AURORA_VIOLET)
        c.outline(OUTLINE)
        frames.append(c)
    return frames


def build(style):
    def b():
        return {"ground": [ground_tile(style, m, v) for m in range(16) for v in range(2)],
                "plank": plank(style), "hazard": hazard(style), "bush": bush(style), "grass": grass(style),
                "tree": tree(style), "fartree": fartree(style), "decor_rock": decor_rock(style),
                "decor_hang": decor_hang(style), "decor_glow": decor_glow(style)}
    return b


# =====================================================================  backdrops

def gloom_back():
    c = Canvas(W, H)
    gradient(c, [(0.0, GLOOM_SKY), (0.6, GLOOM_FAR), (1.0, GLOOM_SKY)])
    for i, base in enumerate((60, 150, 240)):
        for x in range(W):
            top = int(ridge(x, base, [(2, 10, i), (5, 5, 1.3 + i), (11, 2, 0.4)]))
            for y in range(top, min(H, top + 50)):
                if (y - top) < 40 or BAYER4[y % 4][x % 4] > (y - top - 40):
                    c.set(x, y, GLOOM_FAR)
            c.set(x, top, GLOOM_MID)
    for i in range(70):                                   # faint crystal glints in the dark
        x, y = _hash(i, 61) % W, _hash(i, 62) % H
        blend(c, x, y, with_alpha(CRYSTAL_LIGHT if i % 3 else MUSH_GLOW, 90 + _hash(i, 63) % 140))
    return c


def gloom_crystals():
    c = Canvas(W, H)
    for i in range(9):                                    # big crystal clusters rising from the bottom
        x = int((i + 0.5 + _rand(i, 71) * 0.5) * W / 9)
        for k in range(3):
            h = 60 + int(_rand(i, k, 72) * 110)
            w = 8 + int(_rand(i, k, 73) * 10)
            lean = int((_rand(i, k, 74) - 0.5) * 20)
            xx = x + (k - 1) * w
            c.poly([(xx - w, H), (xx + lean, H - h), (xx + w, H)], GLOOM_MID)
            c.line(xx + lean, H - h, xx - w + 2, H - 2, CRYSTAL_DARK)
    for i in range(14):                                   # stalactites
        x = int((i + _rand(i, 75)) * W / 14)
        L = 20 + int(_rand(i, 76) * 70)
        c.poly([(x - 8, 0), (x + 8, 0), (x, L)], GLOOM_MID)
    return c


def gloom_columns():
    c = Canvas(W, H)
    for i in range(3):
        x = 100 + i * 213
        for y in range(H):
            w = 14 + int(7 * math.sin(y / 19 + i * 2)) + (12 if y > H - 40 or y < 30 else 0)
            c.rect(x - w, y, x + w, y, GLOOM_ROCK_DARK)
        for y in range(40, H - 40, 37):
            c.set(x + 6, y, CRYSTAL)
            c.set(x + 7, y + 1, CRYSTAL_LIGHT)
    return c


def cinder_sky():
    c = Canvas(W, H)
    gradient(c, [(0.0, CINDER_SKY_TOP), (0.45, CINDER_SKY_MID), (0.85, CINDER_SKY_LOW), (1.0, CINDER_SKY_LOW)])
    for i in range(60):                                   # drifting ash flecks
        x, y = _hash(i, 81) % W, _hash(i, 82) % H
        blend(c, x, y, with_alpha(ASH_LIGHT, 80 + _hash(i, 83) % 100))
    for band in range(3):                                 # soft smoke bands
        y0 = 40 + band * 55
        for x in range(W):
            yy = int(ridge(x, y0, [(2, 8, band), (5, 4, band * 1.7)]))
            for y in range(yy, yy + 14):
                blend(c, x, y, with_alpha(CINDER_SKY_TOP, 70 - abs(y - yy - 7) * 8))
    return c


def cinder_peaks():
    c = Canvas(W, H)
    for x in range(W):
        top = int(ridge(x, 210, [(1, 40, 0.5), (3, 26, 2.1), (7, 10, 0.9), (13, 4, 1.7)]))
        for y in range(top, H):
            c.set(x, y, PEAK_FAR)
    # glowing lava rivers down the slopes
    for i in range(4):
        x = 80 + i * 160
        y = int(ridge(x, 210, [(1, 40, 0.5), (3, 26, 2.1), (7, 10, 0.9), (13, 4, 1.7)]))
        for k in range(60):
            c.set(x % W, y, LAVA if k % 5 else LAVA_LIGHT)
            c.set((x + 1) % W, y, LAVA_DARK)
            x += (_hash(i, k) % 3) - 1
            y += 2
    return c


def cinder_cliffs():
    c = Canvas(W, H)
    for x in range(W):
        top = int(ridge(x, 280, [(2, 24, 1.1), (4, 14, 0.2), (9, 6, 2.5)]))
        for y in range(top, H):
            c.set(x, y, PEAK)
        if x % 7 == 0:                                    # basalt column seams
            for y in range(top + 3, H, 2):
                c.set(x, y, BASALT_DARK)
    return c


def gateway_sky():
    c = Canvas(W, H)
    gradient(c, [(0.0, GATE_SKY), (0.7, GATE_SKY_LOW), (1.0, GATE_SKY_LOW)])
    for i in range(170):
        x, y = _hash(i, 91) % W, _hash(i, 92) % int(H * 0.7)
        blend(c, x, y, with_alpha(STAR, 120 + _hash(i, 93) % 135))
    aur = Canvas(W, H)                                    # aurora ribbons
    for band, col in ((0, AURORA), (1, AURORA_VIOLET)):
        for x in range(W):
            y = int(ridge(x, 70 + band * 40, [(1, 20, band * 2), (3, 10, 1.4 + band)]))
            for k in range(30):
                if BAYER4[(y + k) % 4][x % 4] * 2 > k:
                    aur.set(x, y + k, with_alpha(col, max(0, 120 - k * 4)))
    c.composite(aur)
    return c


def gateway_ruins():
    c = Canvas(W, H)
    for x in range(W):
        top = int(ridge(x, 300, [(2, 12, 0.7), (5, 6, 2.0)]))
        for y in range(top, H):
            c.set(x, y, MARBLE_DARK)
    for i in range(3):                                    # broken arches and floating stones
        x = 110 + i * 210
        c.rect(x - 40, 180, x - 28, 300, MARBLE_DARK)
        c.rect(x + 28, 200 + i * 10, x + 40, 300, MARBLE_DARK)
        for a in range(0, 100, 2):
            r = math.radians(180 + a)
            c.rect(x + 34 * math.cos(r) - 5, 180 + 34 * math.sin(r) - 5, x + 34 * math.cos(r) + 5, 180 + 34 * math.sin(r) + 5, MARBLE_DARK)
        c.rect(x + 60, 120 + i * 15, x + 76, 130 + i * 15, MARBLE_DARK)
        c.set(x + 68, 132 + i * 15, AURORA)
    return c


def build_backdrops():
    return {"bg_gloom_back": [gloom_back()], "bg_gloom_crystals": [gloom_crystals()], "bg_gloom_columns": [gloom_columns()],
            "bg_cinder_sky": [cinder_sky()], "bg_cinder_peaks": [cinder_peaks()], "bg_cinder_cliffs": [cinder_cliffs()],
            "bg_gateway_sky": [gateway_sky()], "bg_gateway_ruins": [gateway_ruins()]}
