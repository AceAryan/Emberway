"""Parallax backdrops and ambient decor (Phase 5.5 graphics).

Backdrop layers are 640x360 (20 x 11.25 units at 32 PPU, a bit taller than the 10-unit camera view) and tile
SEAMLESSLY left-right: every shape is built from functions periodic in x (integer sine periods / wrapped
positions), so ParallaxLayer can place copies side by side.

- bg_forest_sky     sky gradient (ordered dither), moon, stars
- bg_forest_hills   two ridges + mist band
- bg_forest_pines   distant treeline
- bg_forest_trees   near trunks and canopy (dark silhouettes)
- bg_cave_back      cave back wall
- bg_cave_pillars   stalactites / stalagmites

Decor (32 PPU, drawn standing on the bottom row unless noted):
- decor_rock 32x16 x3, decor_fern 32x32 x2 (foreground), decor_roots 32x32 x3 (hang from the TOP row),
  decor_mushroom 16x16 x2 (glowing, cave), decor_shade 32x32 x3 (depth shading, rising alpha)
Particles 8x8: particle_firefly, particle_leaf x2, particle_dust, particle_ember
"""
import math

from palette import (CAVE_DEEP, CAVE_ROCK, CAVE_ROCK_LIGHT, CLEAR, EMBER, FIREFLY, GRASS_DARK, HAIR_TIP, HILL,
                     HILL_DARK, LEAF, LEAF_DARK, LEAF_LIGHT, MIST, MOON, MOON_SHADE, MOSS, MUSH_CAP, MUSH_GLOW,
                     OUTLINE, PINE_FAR, PINE_NEAR, ROOT, SHADE, SKY_GLOW, SKY_LOW, SKY_MID, SKY_TOP, SPARK, STAR,
                     STONE, STONE_DARK, STONE_LIGHT, TRUNK_NEAR)
from pixel import Canvas

W, H = 640, 360

BAYER4 = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def _hash(*v):
    h = 2166136261
    for x in v:
        h = ((h ^ (x & 0xFFFFFFFF)) * 16777619) & 0xFFFFFFFF
    return h


def _rand(*v):
    return _hash(*v) / 0xFFFFFFFF


def ridge(x, base, waves):
    """Periodic height profile: base + sum of a*sin(2*pi*k*x/W + phase) with integer k (seamless)."""
    return base + sum(a * math.sin(2 * math.pi * k * x / W + p) for k, a, p in waves)


def with_alpha(c, a):
    return (c[0], c[1], c[2], a)


def gradient(c, stops):
    """Vertical bands blended with a 4x4 ordered dither (no new colours, just pixel mixing)."""
    for y in range(c.h):
        t = y / (c.h - 1)
        for i in range(len(stops) - 1):
            (t0, c0), (t1, c1) = stops[i], stops[i + 1]
            if t0 <= t <= t1:
                k = (t - t0) / (t1 - t0)
                break
        for x in range(c.w):
            c.set(x, y, c1 if k * 16 > BAYER4[y % 4][x % 4] + 0.5 else c0)


# ---------------------------------------------------------------- forest

def forest_sky():
    c = Canvas(W, H)
    gradient(c, [(0.0, SKY_TOP), (0.35, SKY_MID), (0.62, SKY_LOW), (1.0, SKY_GLOW)])
    # stars: upper half, sparse, a few brighter crosses
    for i in range(140):
        x, y = _hash(i, 1) % W, _hash(i, 2) % int(H * 0.5)
        if _rand(i, 3) < 0.12:
            for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
                c.set(x + dx, y + dy, STAR if (dx, dy) == (0, 0) else with_alpha(STAR, 110))
        else:
            c.set(x, y, with_alpha(STAR, 120 + int(_rand(i, 4) * 135)))
    # moon with a soft halo (alpha rings) and a few shaded craters
    mx, my, r = 470, 78, 20
    for ring, a in ((r + 14, 18), (r + 9, 30), (r + 5, 45)):
        c2 = Canvas(W, H)
        c2.ellipse(mx, my, ring, ring, with_alpha(MOON, a))
        c.composite(c2)
    c.ellipse(mx, my, r, r, MOON)
    for cx, cy, cr in ((mx - 6, my - 4, 5), (mx + 7, my + 6, 4), (mx + 2, my - 10, 3), (mx - 9, my + 9, 2)):
        c.ellipse(cx, cy, cr, cr, MOON_SHADE)
    return c


def forest_hills():
    c = Canvas(W, H)
    back = [(1, 22, 0.3), (2, 14, 1.9), (5, 6, 0.7), (9, 3, 2.2)]
    front = [(1, 16, 2.4), (3, 12, 0.4), (7, 5, 1.1), (13, 2, 0.2)]
    for x in range(W):
        top_b = int(ridge(x, 200, back))
        top_f = int(ridge(x, 246, front))
        for y in range(top_b, H):
            c.set(x, y, HILL)
        for y in range(top_f, H):
            c.set(x, y, HILL_DARK)
    # mist bands drifting over the ridges
    mist = Canvas(W, H)
    for x in range(W):
        y0 = int(ridge(x, 262, [(2, 6, 0.5), (5, 3, 2.0)]))
        for y in range(y0, y0 + 14):
            if (x + y) % 2 == 0 or y > y0 + 4:
                mist.set(x, y, MIST)
    c.composite(mist)
    return c


def pine(c, x0, base, height, color):
    """A stacked-triangle conifer, wrapped around the canvas edges."""
    tiers = 4
    for t in range(tiers):
        top = base - height + t * height // (tiers + 1)
        bottom = top + height // 2
        half = 4 + (t + 1) * height // 14
        for y in range(top, bottom):
            w = int(half * (y - top) / max(1, bottom - top))
            for x in range(x0 - w, x0 + w + 1):
                c.set(x % W, y, color)
    c.rect(x0 - 1, base - 6, x0 + 1, base + 40, color)


def forest_pines():
    c = Canvas(W, H)
    # a continuous low canopy, then individual pines poking out
    for x in range(W):
        top = int(ridge(x, 272, [(3, 6, 0.2), (8, 4, 1.3), (17, 2, 2.5)]))
        for y in range(top, H):
            c.set(x, y, PINE_FAR)
    for i in range(26):
        x = int((i + _rand(i, 5) * 0.7) * W / 26)
        h = 60 + int(_rand(i, 6) * 70)
        pine(c, x, 290, h, PINE_FAR)
    # faint rim light on top edges (the sky glow behind)
    src = c.img.copy().load()
    for x in range(W):
        for y in range(1, H):
            if src[x, y][3] and not src[x, y - 1][3] and (x // 2) % 3:
                c.set(x, y, with_alpha(SKY_GLOW, 160))
    return c


def forest_trees():
    c = Canvas(W, H)
    trunks = [40, 205, 330, 470, 590]
    for i, tx in enumerate(trunks):
        w = 9 + int(_rand(i, 7) * 8)
        lean = (_rand(i, 8) - 0.5) * 10
        for y in range(H):
            off = int(lean * (1 - y / H))
            c.rect(tx - w // 2 + off, y, tx + w // 2 + off, y, TRUNK_NEAR)
        # roots flaring out at the bottom
        for dx in (-1, 1):
            c.poly([(tx, 330), (tx + dx * (w + 10), 360), (tx + dx * 2, 360)], TRUNK_NEAR)
        # a branch
        by = 60 + int(_rand(i, 9) * 80)
        d = 1 if _rand(i, 10) > 0.5 else -1
        c.line(tx, by, tx + d * 36, by - 22, TRUNK_NEAR, 3)
    # canopy hanging in from the top edge
    for x in range(W):
        bottom = int(ridge(x, 34, [(4, 14, 0.9), (9, 7, 2.1), (19, 4, 0.3)]))
        for y in range(0, max(0, bottom)):
            c.set(x, y, PINE_NEAR)
    for i in range(40):   # leaf clumps along the canopy edge
        x = int(i * W / 40 + _rand(i, 11) * 10)
        y = int(ridge(x, 34, [(4, 14, 0.9), (9, 7, 2.1), (19, 4, 0.3)]))
        r = 6 + int(_rand(i, 12) * 8)
        for yy in range(-r, r + 1):
            for xx in range(-r, r + 1):
                if xx * xx + yy * yy <= r * r:
                    c.set((x + xx) % W, y + yy, PINE_NEAR)
    # undergrowth along the bottom
    for x in range(W):
        top = int(ridge(x, 330, [(6, 8, 0.4), (15, 4, 1.7), (29, 2, 0.1)]))
        for y in range(top, H):
            c.set(x, y, PINE_NEAR)
    return c


# ---------------------------------------------------------------- cave

def cave_back():
    """Layered rock strata: bands between periodic ridge lines, each with a lit upper lip."""
    c = Canvas(W, H)
    c.rect(0, 0, W - 1, H - 1, CAVE_DEEP)
    strata = [
        (40, [(2, 10, 0.3), (5, 6, 1.4), (11, 3, 2.0)]),
        (115, [(1, 14, 1.0), (4, 7, 2.6), (9, 3, 0.5)]),
        (190, [(3, 9, 2.2), (6, 5, 0.1), (14, 2, 1.1)]),
        (270, [(2, 12, 1.7), (7, 4, 0.9), (16, 2, 2.9)]),
    ]
    for i, (base, waves) in enumerate(strata):
        nxt = strata[i + 1] if i + 1 < len(strata) else (H + 20, [(1, 0, 0)])
        for x in range(W):
            top = int(ridge(x, base, waves))
            gap = int(ridge(x, nxt[0], nxt[1])) - 10 - int(4 + 3 * math.sin(2 * math.pi * 3 * x / W + i))
            for y in range(top, max(top, gap)):
                c.set(x, y, CAVE_ROCK)
            c.set(x, top, CAVE_ROCK_LIGHT)
            if (x + i) % 3:
                c.set(x, top + 1, CAVE_ROCK_LIGHT)
    for i in range(26):   # cracks running down through the strata
        x, y = _hash(i, 31) % W, _hash(i, 32) % H
        for s in range(10 + _hash(i, 33) % 16):
            c.set(x % W, y, CAVE_DEEP)
            x += (_hash(i, s) % 3) - 1
            y += 1
    for i in range(30):   # crystal glints
        x, y = _hash(i, 41) % W, _hash(i, 42) % H
        c.set(x, y, HAIR_TIP if i % 3 else MUSH_GLOW)
        if i % 4 == 0:
            c.set(x, y - 1, with_alpha(HAIR_TIP, 120))
            c.set(x + 1, y, with_alpha(HAIR_TIP, 90))
    return c


def cave_pillars():
    c = Canvas(W, H)
    for i in range(16):   # stalactites from the top
        x = int((i + _rand(i, 51) * 0.6) * W / 16)
        length = 30 + int(_rand(i, 52) * 90)
        half = 6 + int(_rand(i, 53) * 10)
        c.poly([(x - half, 0), (x + half, 0), (x + 1, length)], CAVE_ROCK_LIGHT)
        c.poly([(x - half + 3, 0), (x + half - 2, 0), (x + 1, length - 8)], CAVE_ROCK)
    for i in range(12):   # stalagmites from the bottom
        x = int((i + 0.5 + _rand(i, 54) * 0.6) * W / 12)
        height = 30 + int(_rand(i, 55) * 80)
        half = 8 + int(_rand(i, 56) * 12)
        c.poly([(x - half, H), (x + half, H), (x, H - height)], CAVE_ROCK)
        c.line(x - 1, H - height + 4, x - half // 2, H - 4, CAVE_ROCK_LIGHT)
    for i in range(2):    # full pillars
        x = 150 + i * 320
        for y in range(H):
            w = 12 + int(6 * math.sin(y / 23 + i))
            c.rect(x - w, y, x + w, y, CAVE_ROCK)
            c.set(x - w, y, CAVE_ROCK_LIGHT)
    return c


# ---------------------------------------------------------------- decor

def rock(v):
    c = Canvas(32, 16)
    w = [10, 14, 7][v]
    h = [6, 8, 4][v]
    cx = 16 + [0, 2, -3][v]
    c.ellipse(cx, 16 - h / 2, w, h, STONE)
    c.ellipse(cx - 2, 16 - h / 2 - 1, w - 4, h - 3, STONE_LIGHT)
    for x in range(cx - w, cx + w):
        if c.get(x, 15)[3]:
            c.set(x, 15, STONE_DARK)
    if v == 1:
        c.ellipse(cx + 5, 12, 3, 2, MOSS)
    c.outline()
    return c


def fern(v):
    """Foreground frond silhouette (drawn in FRONT of the characters, so kept dark and low)."""
    c = Canvas(32, 32)
    base_x = 16
    for k in range(7 + v * 2):
        ang = math.radians(-160 + k * (140 / (6 + v * 2)))
        L = 12 + (k % 3) * 4 + v * 3
        x1, y1 = base_x + math.cos(ang) * L, 31 + math.sin(ang) * L
        c.line(base_x, 31, x1, y1, PINE_NEAR, 1)
        for s in range(2, int(L), 2):   # leaflets along each frond
            px, py = base_x + math.cos(ang) * s, 31 + math.sin(ang) * s
            c.set(px, py - 1, LEAF_DARK if s % 4 else PINE_NEAR)
            c.set(px + 1, py, PINE_NEAR)
    return c


def roots(v):
    """Roots / vines hanging from a ceiling: attached at the TOP row."""
    c = Canvas(32, 32)
    for k in range(2 + v):
        x = 6 + k * 9 + v * 2
        length = 10 + (_hash(v, k) % 18)
        sway = 0
        for y in range(0, length):
            sway += ((_hash(v, k, y) % 3) - 1) * 0.4
            col = MOSS if (v == 2 and y % 5 == 0) else ROOT
            c.set(x + int(sway), y, col)
            if y < 4:
                c.set(x + int(sway) + 1, y, ROOT)
        if v == 2:   # a leaf at the end of a vine
            c.set(x + int(sway), length, LEAF)
            c.set(x + int(sway) + 1, length, LEAF_LIGHT)
    return c


def mushroom(v):
    c = Canvas(16, 16)
    stems = [(5, 9, 4), (11, 11, 3)] if v == 0 else [(8, 8, 5)]
    for x, top, r in stems:
        c.rect(x, top, x, 15, MOSS if r < 4 else GRASS_DARK)
        c.ellipse(x + 0.5, top, r, r * 0.6, MUSH_CAP)
        c.set(x, top - 1, MUSH_GLOW)
        c.set(x - r + 2, top, MUSH_GLOW)
    c.outline()
    return c


def shade(level):
    c = Canvas(32, 32)
    c.rect(0, 0, 31, 31, with_alpha(SHADE, [70, 125, 170][level]))
    return c


# ---------------------------------------------------------------- particles (8x8)

def p_firefly():
    c = Canvas(8, 8)
    c.ellipse(4, 4, 3.5, 3.5, with_alpha(FIREFLY, 50))
    c.ellipse(4, 4, 2, 2, with_alpha(FIREFLY, 120))
    c.rect(3, 3, 4, 4, FIREFLY)
    return c


def p_leaf(v):
    c = Canvas(8, 8)
    pts = [(1, 4), (4, 1), (7, 3), (4, 6)] if v == 0 else [(2, 2), (6, 2), (5, 6), (1, 5)]
    c.poly(pts, LEAF_LIGHT if v == 0 else EMBER)
    c.line(2, 4, 5, 3, LEAF if v == 0 else ROOT)
    return c


def p_dust():
    c = Canvas(8, 8)
    c.rect(3, 3, 4, 4, with_alpha(STONE_LIGHT, 150))
    c.set(3, 3, with_alpha(SPARK, 200))
    return c


def p_ember():
    c = Canvas(8, 8)
    c.ellipse(4, 4, 2.5, 2.5, with_alpha(EMBER, 110))
    c.rect(3, 3, 4, 4, SPARK)
    return c


def build():
    return {
        "bg_forest_sky": [forest_sky()],
        "bg_forest_hills": [forest_hills()],
        "bg_forest_pines": [forest_pines()],
        "bg_forest_trees": [forest_trees()],
        "bg_cave_back": [cave_back()],
        "bg_cave_pillars": [cave_pillars()],
        "decor_rock": [rock(v) for v in range(3)],
        "decor_fern": [fern(v) for v in range(2)],
        "decor_roots": [roots(v) for v in range(3)],
        "decor_mushroom": [mushroom(v) for v in range(2)],
        "decor_shade": [shade(v) for v in range(3)],
        "particle_firefly": [p_firefly()],
        "particle_leaf": [p_leaf(v) for v in range(2)],
        "particle_dust": [p_dust()],
        "particle_ember": [p_ember()],
    }
