"""Cutscene illustrations (Phase 5.5): full-screen storybook stills, 320x180 (shown 6x, with slow pans).

Lighting-driven compositions: dithered skies, layered silhouettes, warm light sources with soft glow and
rim-lit figures. Every colour comes from the palette (alpha variants for glows).

    cut_vista    the hut at the edge of the wood, dusk
    cut_hearth   Mira by the fire; a cry outside
    cut_door     Mira at the open door, a red glow deep in the trees
    cut_hunters  two hunters by a campfire, a small dragon in their net
    cut_net      close: the dragon in the net, looking at her
    cut_freed    Mira kneels; the dragon presses against her hand
    cut_road     the two of them on the road under the moon; far away, a shimmer in the sky

5.6: cut_<name>_blink overlays (only the pixels that change when the dragon closes its eyes; CutscenePlayer
flashes them now and then so the stills breathe). See blink_overlay().
"""
import math

from palette import (BARK, BARK_DARK, BELLY, BELLY_SHADE, BOOT, CLEAR, DRAGON, DRAGON_LIGHT, DRAGON_SHADE, EMBER, EYE,
                     EYE_SHINE, FEATHER, FIREFLY, HAIR, HAIR_SHADE, HAIR_TIP, HAT, HAT_SHADE, HILL, HILL_DARK,
                     HORN, INNER, LEAF_DARK, MIST, MOON, MOON_SHADE, OUTLINE, PANTS, PINE_FAR, PINE_NEAR, ROBE,
                     ROBE_LIGHT, ROBE_SHADE, ROPE, ROPE_SHADE, SASH, SKIN, SKIN_SHADE, SKY_GLOW, SKY_LOW, SKY_MID,
                     SKY_TOP, SMOKE, SOIL, SOIL_DARK, SPARK, STAR, STONE_DARK, THATCH, THATCH_SHADE, TRUNK_NEAR,
                     WING, WINDOW_GLOW, WOOD)
from pixel import Canvas

W, H = 320, 180
BLINK = False   # 5.6: render with every small dragon's eyes shut (for the blink overlays)
BAYER4 = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def A(c, a):
    return (c[0], c[1], c[2], a)


def _hash(*v):
    h = 2166136261
    for x in v:
        h = ((h ^ (x & 0xFFFFFFFF)) * 16777619) & 0xFFFFFFFF
    return h


def _rand(*v):
    return _hash(*v) / 0xFFFFFFFF


# ---------------------------------------------------------------- painting helpers

def sky(c, stops, y0=0, y1=None):
    y1 = c.h if y1 is None else y1
    for y in range(y0, y1):
        t = (y - y0) / max(1, (y1 - y0 - 1))
        for i in range(len(stops) - 1):
            (t0, c0), (t1, c1) = stops[i], stops[i + 1]
            if t0 <= t <= t1:
                k = (t - t0) / (t1 - t0)
                break
        for x in range(c.w):
            c.set(x, y, c1 if k * 16 > BAYER4[y % 4][x % 4] + 0.5 else c0)


def stars(c, n, ymax, seed):
    for i in range(n):
        x, y = _hash(seed, i, 1) % c.w, _hash(seed, i, 2) % ymax
        c.set(x, y, A(STAR, 90 + int(_rand(seed, i) * 160)))


def glow(c, cx, cy, radius, color, strength=110, rings=None):
    """Soft light: smooth radial falloff (quadratic), lightly dithered so it stays pixel-art."""
    layer = Canvas(c.w, c.h)
    r = float(radius)
    for y in range(max(0, int(cy - r)), min(c.h, int(cy + r) + 1)):
        for x in range(max(0, int(cx - r)), min(c.w, int(cx + r) + 1)):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy) / r
            if d >= 1:
                continue
            a = strength * (1 - d) ** 2
            a += (BAYER4[y % 4][x % 4] - 7.5) * 0.9      # break up banding
            if a > 1:
                layer.set(x, y, A(color, int(min(255, a))))
    c.composite(layer)


def moon(c, x, y, r):
    glow(c, x, y, r * 3.2, MOON, 90)
    c.ellipse(x, y, r, r, MOON)
    for dx, dy, cr in ((-0.3, -0.2, 0.28), (0.35, 0.3, 0.2), (0.1, -0.5, 0.14)):
        c.ellipse(x + dx * r, y + dy * r, cr * r, cr * r, MOON_SHADE)


def ridge_line(c, base, waves, color, seed=0):
    for x in range(c.w):
        top = int(base + sum(a * math.sin(2 * math.pi * k * x / c.w + p) for k, a, p in waves))
        for y in range(max(0, top), c.h):
            c.set(x, y, color)


def pine(c, x0, base, height, color, rim=None):
    tiers = 4
    for t in range(tiers):
        top = base - height + t * height // (tiers + 1)
        bottom = top + height // 2
        half = 3 + (t + 1) * height // 12
        for y in range(top, bottom):
            w = int(half * (y - top) / max(1, bottom - top))
            for x in range(x0 - w, x0 + w + 1):
                c.set(x, y, color)
            if rim and y % 2 == 0:
                c.set(x0 - w, y, rim)
    c.rect(x0 - 1, base - 4, x0 + 1, base + 30, color)


def treeline(c, base, count, hmin, hmax, color, seed, rim=None):
    for x in range(c.w):
        top = int(base - 4 + 3 * math.sin(x * 0.09 + seed) + 2 * math.sin(x * 0.23 + seed * 2))
        for y in range(top, c.h):
            c.set(x, y, color)
    for i in range(count):
        x = int((i + _rand(seed, i) * 0.8) * c.w / count)
        pine(c, x, base, hmin + int(_rand(seed, i, 3) * (hmax - hmin)), color, rim)


def fireflies(c, n, area, seed):
    x0, y0, x1, y1 = area
    for i in range(n):
        x = x0 + _hash(seed, i, 5) % max(1, x1 - x0)
        y = y0 + _hash(seed, i, 6) % max(1, y1 - y0)
        c.set(x, y, FIREFLY)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            c.set(x + dx, y + dy, A(FIREFLY, 70))


def embers(c, n, area, seed):
    x0, y0, x1, y1 = area
    for i in range(n):
        x = x0 + _hash(seed, i, 7) % max(1, x1 - x0)
        y = y0 + _hash(seed, i, 8) % max(1, y1 - y0)
        c.set(x, y, SPARK if i % 3 == 0 else EMBER)


def vignette(c, strength=150):
    layer = Canvas(c.w, c.h)
    for y in range(c.h):
        for x in range(c.w):
            dx, dy = (x - c.w / 2) / (c.w / 2), (y - c.h / 2) / (c.h / 2)
            d = math.sqrt(dx * dx * 0.8 + dy * dy)
            if d > 0.75:
                a = min(1.0, (d - 0.75) / 0.6)
                if a * 16 > BAYER4[y % 4][x % 4] * 0.6:
                    layer.set(x, y, A(OUTLINE, int(strength * a)))
    c.composite(layer)


# ---------------------------------------------------------------- figures

def mira_standing(c, x, y, scale=1.0, facing=1, rim=None, back=False):
    """Mira, feet at (x, y). ~44 px tall at scale 1. `rim`: colour of the light catching her edge."""
    s = scale
    f = facing

    def P(dx, dy):
        return (x + dx * s * f, y + dy * s)

    # boots + legs
    for lx in (-4, 2):
        c.poly([P(lx, -14), P(lx + 4, -14), P(lx + 4, -2), P(lx, -2)], PANTS)
        c.poly([P(lx - 1, -3), P(lx + 5, -3), P(lx + 5, 0), P(lx - 1, 0)], BOOT)
    # undershirt + robe (open front)
    c.poly([P(-7, -30), P(7, -30), P(9, -12), P(-9, -12)], INNER)
    c.poly([P(-8, -31), P(-2, -31), P(-3, -11), P(-11, -11)], ROBE)
    c.poly([P(2, -31), P(8, -31), P(11, -11), P(3, -11)], ROBE if back else ROBE_SHADE)
    if back:
        c.poly([P(-8, -31), P(8, -31), P(11, -11), P(-11, -11)], ROBE)
        c.poly([P(-1, -30), P(1, -30), P(1, -12), P(-1, -12)], ROBE_SHADE)
    c.poly([P(-8, -20), P(8, -20), P(8, -17), P(-8, -17)], SASH)
    # arms
    c.poly([P(-9, -30), P(-6, -30), P(-7, -17), P(-10, -17)], ROBE_SHADE)
    c.poly([P(6, -30), P(9, -30), P(10, -17), P(7, -17)], ROBE_SHADE)
    c.ellipse(*P(-8.5, -16), 1.6 * s, 1.6 * s, SKIN)
    c.ellipse(*P(8.5, -16), 1.6 * s, 1.6 * s, SKIN)
    # head + bob hair with teal tips
    hx, hy = P(0, -37)
    c.ellipse(hx, hy, 6 * s, 6.5 * s, SKIN)
    if back:
        c.ellipse(hx, hy - 0.5 * s, 7 * s, 7 * s, HAIR)
        c.poly([P(-7, -37), P(7, -37), P(7, -31), P(-7, -31)], HAIR)
    else:
        c.ellipse(*P(-2.5, -39.5), 6.2 * s, 5.2 * s, HAIR)                 # crown, pushed back
        c.poly([P(-8, -41), P(-3, -41), P(-3, -31), P(-8, -32)], HAIR)     # back of the bob
        c.poly([P(-2, -44), P(5, -43), P(6, -39), P(0, -40)], HAIR)        # fringe above the eyes
        c.set(*P(3.5, -37), EYE)
        c.set(*P(3.5, -36), EYE)
        c.set(*P(5.5, -34), SKIN_SHADE)                                     # nose / cheek
    for tx in range(-7, 8 if back else -2):
        c.set(*P(tx, -31 if back else -32), HAIR_TIP)
    c.ellipse(*P(-2, -41), 4 * s, 2 * s, HAIR_SHADE)
    c.ellipse(*P(-3, -42), 3 * s, 1.5 * s, HAIR)
    if rim:
        rim_light(c, rim, f)


def rim_light(c, color, side):
    """Brighten the edge pixels of everything drawn so far that face `side` (1 = light from the right)."""
    src = c.img.copy().load()
    out = []
    for y in range(c.h):
        for x in range(c.w):
            p = src[x, y]
            if p[3] < 255:
                continue
            nx = x + side
            if 0 <= nx < c.w and src[nx, y][3] < 255:
                out.append((x, y))
    for x, y in out:
        c.set(x, y, color)


def mira_kneeling(c, x, y, rim=None):
    """Kneeling, facing right, reaching a hand forward. Knee at (x, y)."""
    layer = Canvas(c.w, c.h)
    lc = layer
    lc.poly([(x - 14, y), (x + 2, y), (x + 2, y - 5), (x - 12, y - 6)], PANTS)          # thigh/knee on ground
    lc.poly([(x - 16, y - 7), (x - 10, y - 7), (x - 11, y), (x - 17, y)], BOOT)
    lc.poly([(x - 14, y - 30), (x - 2, y - 30), (x + 1, y - 6), (x - 16, y - 6)], ROBE)
    lc.poly([(x - 9, y - 29), (x - 3, y - 29), (x - 3, y - 8), (x - 8, y - 8)], INNER)
    lc.poly([(x - 14, y - 18), (x, y - 18), (x, y - 15), (x - 15, y - 15)], SASH)
    lc.poly([(x - 4, y - 27), (x, y - 27), (x + 12, y - 16), (x + 10, y - 13)], ROBE_SHADE)   # reaching arm
    lc.ellipse(x + 12.5, y - 14.5, 2.2, 1.8, SKIN)
    lc.ellipse(x - 7, y - 36, 6, 6.5, SKIN)
    lc.ellipse(x - 8, y - 38, 6.6, 5.5, HAIR)
    lc.poly([(x - 14, y - 39), (x - 10, y - 39), (x - 11, y - 30), (x - 14, y - 31)], HAIR)
    for tx in range(-14, -1):
        lc.set(x + tx, y - 31, HAIR_TIP)
    lc.set(x - 3, y - 35, EYE)
    lc.set(x - 3, y - 34, EYE)
    lc.outline()
    if rim:
        rim_light(lc, rim, 1)
    c.composite(lc)


def hunter(c, x, y, kind="trapper", facing=1, rim=None, dark=False):
    """Burly hunter, feet at (x, y), ~62 px. `dark` = silhouette (back-lit)."""
    layer = Canvas(c.w, c.h)
    f = facing
    body = TRUNK_NEAR if dark else (PINE_FAR if kind == "trapper" else WOOD)
    hat = TRUNK_NEAR if dark else HAT
    shade = PINE_NEAR if dark else HAT_SHADE

    def P(dx, dy):
        return (x + dx * f, y + dy)

    for lx in (-8, 2):
        layer.poly([P(lx, -22), P(lx + 7, -22), P(lx + 7, 0), P(lx, 0)], shade)
    layer.poly([P(-13, -48), P(12, -48), P(15, -20), P(-14, -20)], body)                # coat
    layer.poly([P(-14, -24), P(15, -24), P(15, -20), P(-14, -20)], shade)                # belt
    layer.ellipse(*P(0, -54), 8, 8, SKIN_SHADE if not dark else TRUNK_NEAR)             # head
    layer.ellipse(*P(1, -48), 8, 6, shade)                                               # beard
    layer.poly([P(-14, -58), P(15, -58), P(13, -55), P(-12, -55)], hat)                 # brim
    layer.poly([P(-8, -68), P(8, -68), P(9, -57), P(-9, -57)], hat)                     # crown
    if kind == "trapper":
        layer.line(*P(6, -67), *P(14, -76), FEATHER if not dark else TRUNK_NEAR, 2)
        layer.poly([P(12, -46), P(17, -46), P(20, -26), P(15, -26)], body)              # arm holding rope
        for i in range(6):
            layer.ellipse(*P(19, -24 + i * 2), 3, 1.2, ROPE if not dark else ROPE_SHADE)
    else:
        layer.line(*P(10, -40), *P(30, -50), STONE_DARK, 3)                             # blunderbuss
        layer.ellipse(*P(31, -51), 3, 3, STONE_DARK)
    layer.outline()
    if rim:
        rim_light(layer, rim, -f)
    c.composite(layer)


def _shade_pass(layer, ramp, light=(-1, -1), depth=1.0):
    """Pixel-art volume: for each flat colour in `ramp` ({base: (shade, light)}), pixels whose neighbour AWAY from
    the light is empty turn to the shade colour (a band `depth` px thick), pixels whose neighbour TOWARDS the
    light is empty turn to the light colour."""
    src = layer.img.copy().load()
    w, h = layer.w, layer.h
    lx, ly = light
    band = max(1, int(round(depth)))

    def empty(px, py):
        return not (0 <= px < w and 0 <= py < h) or src[px, py][3] == 0

    for yy in range(h):
        for xx in range(w):
            col = src[xx, yy]
            if col[3] == 0 or col not in ramp:
                continue
            dark, lit = ramp[col]
            if any(empty(xx - lx * k, yy - ly * k) for k in range(1, band + 1)):
                layer.px[xx, yy] = dark
            elif lit is not None and empty(xx + lx, yy + ly):
                layer.px[xx, yy] = lit


def _tube(layer, pts, r0, r1, col):
    """A tapered tube through points (radius r0 -> r1): tails and necks."""
    n = 24
    for i in range(n + 1):
        t = i / n
        seg = min(len(pts) - 2, int(t * (len(pts) - 1)))
        k = t * (len(pts) - 1) - seg
        (ax, ay), (bx, by) = pts[seg], pts[seg + 1]
        r = r0 + (r1 - r0) * t
        layer.ellipse(ax + (bx - ax) * k, ay + (by - ay) * k, max(0.6, r), max(0.6, r), col)


def dragon(c, x, y, s=1.0, facing=1, eye_open=True, rim=None):
    """The baby dragon, on-model with the in-game sprite: four legs, a big head with a snout, teal eyes,
    cream horns and back spikes, a folded wing and a curled tail with a spade tip. Centre-bottom at (x, y);
    ~26 px tall at s=1. Shaded by a light from the upper left (from the front when facing left), outlined.
    5.6: redrawn (the old one was a round blob)."""
    layer = Canvas(c.w, c.h)
    f = facing

    def P(dx, dy):
        return (x + dx * s * f, y + dy * s)

    def E(dx, dy, rx, ry, col):
        layer.ellipse(*P(dx, dy), rx * s, ry * s, col)

    def poly(points, col):
        layer.poly([P(a, b) for a, b in points], col)

    # tail: from the rump, down, then curling up into a spade
    _tube(layer, [P(-9, -6), P(-15, -4), P(-20, -6), P(-22, -11)], 3.2 * s, 1.0 * s, DRAGON)
    poly([(-21.2, -10.2), (-25.2, -12.6), (-24.6, -17.4), (-20.4, -14.2)], DRAGON_SHADE)  # spade tip
    # far legs (darker, behind the body)
    E(-6.5, -2.6, 2.2, 3.0, DRAGON_SHADE)
    E(4.5, -2.6, 2.0, 3.0, DRAGON_SHADE)
    # body + chest
    E(-3, -8, 9.2, 5.8, DRAGON)
    E(3.5, -9.5, 5.0, 5.0, DRAGON)                                                       # chest, towards the neck
    # back spikes (cream, getting smaller towards the tail)
    for i, (sx, sy, h) in enumerate(((-1, -13.2, 3.2), (-5, -13.4, 2.8), (-9, -12.6, 2.3), (-13, -10.6, 1.8))):
        poly([(sx - 1.4, sy + 0.8), (sx - 0.4, sy - h), (sx + 1.4, sy + 0.8)], HORN)
    # folded wing on the shoulder: membrane + two bones
    poly([(-1, -12), (-10, -22), (-8.5, -16.5), (-13, -18.5), (-9, -11)], WING)
    layer.line(*P(-1, -12), *P(-10, -22), DRAGON_SHADE)
    layer.line(*P(-3.5, -12.5), *P(-13, -18.5), DRAGON_SHADE)
    # belly plates
    E(0.5, -6.2, 5.6, 3.6, BELLY)
    E(5, -9, 2.6, 3.4, BELLY)
    # near legs, with cream claws
    E(-7, -2.8, 2.8, 3.4, DRAGON)
    E(-6.2, -0.9, 3.1, 1.3, DRAGON)
    E(4, -3.2, 2.3, 3.6, DRAGON)
    E(4.8, -0.9, 2.7, 1.3, DRAGON)
    # head: skull, snout, cheek
    E(7, -16.5, 6.4, 5.6, DRAGON)
    E(12.2, -14.6, 4.4, 3.2, DRAGON)
    E(11.5, -13.4, 3.6, 1.8, BELLY)                                                     # lower jaw / chin
    # horns: two swept back, plus a little brow nub
    poly([(3.2, -20.2), (-1.8, -26.5), (5.4, -21.2)], HORN)
    poly([(6.4, -21.4), (4.4, -28), (8.6, -21.6)], HORN)
    poly([(9.5, -20.2), (10.2, -22.6), (11.3, -19.8)], HORN)

    flat = {DRAGON: (DRAGON_SHADE, DRAGON_LIGHT), BELLY: (BELLY_SHADE, None), WING: (DRAGON_SHADE, None),
            HORN: (BELLY_SHADE, None)}
    light = (-1, -1) if f > 0 else (1, -1)
    _shade_pass(layer, flat, light, depth=max(1.0, 1.4 * s))

    # details drawn after shading so they stay crisp
    layer.set(*P(15.2, -15.8), OUTLINE)                                                  # nostril
    if s >= 1.4:
        layer.line(*P(9.6, -12.6), *P(14.6, -13.2), DRAGON_SHADE)                       # mouth
    for cx in (-4.4, -3.2, 6.6, 7.6):                                                   # claws
        layer.set(*P(cx, -0.2), HORN)
    if eye_open and not BLINK:
        E(8.4, -17.2, 2.1, 2.5, EYE)                                                     # teal eye
        E(9.0, -17.0, 1.1, 1.7, OUTLINE)                                                 # pupil
        layer.set(*P(7.9, -18.4), EYE_SHINE)
        if s >= 2:
            layer.set(*P(8.3, -18.0), EYE_SHINE)
            layer.set(*P(9.6, -15.8), HAIR_TIP)                                          # a teal glint low in the eye
    else:
        layer.line(*P(6.6, -17), *P(10.2, -16.4), OUTLINE)                               # closed, content
    if s >= 1.4:
        layer.ellipse(*P(9.8, -14.6), 1.4 * s, 0.7 * s, DRAGON_LIGHT)                    # a little blush
    layer.outline()
    if rim is not None:
        rim_light(layer, rim, -f)
    c.composite(layer)


def net_over(c, x, y, w, h):
    for i in range(-w, w + 1, 4):
        c.line(x + i, y - h, x + i + 6, y, ROPE)
        c.line(x + i, y - h, x + i - 6, y, ROPE_SHADE)
    for j in range(0, h, 4):
        c.line(x - w, y - j, x + w, y - j, A(ROPE, 200))


# ---------------------------------------------------------------- shots

def cut_vista():
    c = Canvas(W, H)
    sky(c, [(0.0, SKY_TOP), (0.45, SKY_MID), (0.75, SKY_LOW), (1.0, SKY_GLOW)], 0, 130)
    stars(c, 90, 70, 1)
    moon(c, 252, 34, 11)
    ridge_line(c, 108, [(1, 7, 0.4), (3, 4, 1.8), (7, 2, 0.2)], HILL)
    treeline(c, 132, 22, 22, 46, PINE_FAR, 3, rim=A(SKY_GLOW, 200))
    ridge_line(c, 150, [(2, 3, 1.1), (5, 2, 2.3)], HILL_DARK)
    # the hut on a rise, window glowing
    hx, hy = 104, 150
    c.poly([(hx - 22, hy), (hx + 22, hy), (hx + 22, hy - 20), (hx - 22, hy - 20)], BARK_DARK)
    c.poly([(hx - 28, hy - 19), (hx, hy - 40), (hx + 28, hy - 19)], THATCH_SHADE)
    c.poly([(hx - 25, hy - 20), (hx, hy - 37), (hx + 4, hy - 34), (hx - 18, hy - 20)], THATCH)
    c.rect(hx + 10, hy - 40, hx + 14, hy - 30, STONE_DARK)                             # chimney
    for i in range(6):                                                                 # smoke
        c.ellipse(hx + 13 + i * 3 + math.sin(i) * 2, hy - 44 - i * 6, 2 + i * 0.6, 2 + i * 0.5, A(SMOKE, 120 - i * 15))
    glow(c, hx - 8, hy - 11, 26, WINDOW_GLOW, 120)
    c.ellipse(hx - 8, hy - 11, 4, 4, WINDOW_GLOW)
    c.rect(hx + 6, hy - 14, hx + 12, hy, WOOD)
    # foreground pines framing the shot, path leading in
    for x0, h in ((12, 150), (40, 120), (296, 160), (272, 110)):
        pine(c, x0, 182, h, PINE_NEAR)
    c.poly([(150, 180), (190, 180), (130, 152), (122, 152)], SOIL_DARK)
    fireflies(c, 14, (60, 130, 260, 170), 4)
    mist = Canvas(W, H)
    for x in range(W):
        y0 = int(140 + 3 * math.sin(x * 0.05))
        for y in range(y0, y0 + 6):
            if (x + y) % 2 == 0:
                mist.set(x, y, MIST)
    c.composite(mist)
    vignette(c)
    return c


def cut_hearth():
    c = Canvas(W, H)
    c.rect(0, 0, W - 1, H - 1, BARK_DARK)
    for x in range(0, W, 22):                                            # plank wall
        c.line(x, 0, x, 140, OUTLINE)
    c.rect(0, 140, W - 1, H - 1, SOIL_DARK)                              # floor
    for x in range(0, W, 30):
        c.line(x, 140, x - 20, 180, BARK_DARK)
    # window with the dark forest outside
    c.rect(220, 30, 290, 90, OUTLINE)
    sky(Canvas(1, 1), [(0, SKY_TOP), (1, SKY_TOP)])
    win = Canvas(W, H)
    sky(win, [(0.0, SKY_TOP), (0.6, SKY_MID), (1.0, SKY_LOW)], 32, 88)
    for x in range(W):
        if not (222 <= x <= 288):
            for y in range(32, 88):
                win.set(x, y, CLEAR)
    for x0, h in ((232, 40), (250, 30), (270, 44), (284, 26)):
        pine(win, x0, 92, h, PINE_FAR)
    for y in range(0, 32):
        for x in range(W):
            win.set(x, y, CLEAR)
    for y in range(88, H):
        for x in range(W):
            win.set(x, y, CLEAR)
    c.composite(win)
    c.line(255, 30, 255, 90, WOOD, 2)
    c.line(220, 60, 290, 60, WOOD, 2)
    # hearth and fire
    c.rect(40, 100, 120, 145, STONE_DARK)
    c.rect(52, 112, 108, 145, OUTLINE)
    glow(c, 80, 128, 110, EMBER, 160)
    for i, (fx, fh) in enumerate(((70, 18), (80, 26), (90, 20), (76, 14), (86, 15))):
        c.poly([(fx - 6, 143), (fx + 6, 143), (fx + 1, 143 - fh)], EMBER if i < 3 else SPARK)
    embers(c, 18, (60, 80, 110, 125), 9)
    # Mira sitting on a stool, lit by the fire from the left, looking toward the window
    c.rect(150, 132, 170, 136, WOOD)
    c.rect(152, 136, 155, 150, WOOD)
    c.rect(165, 136, 168, 150, WOOD)
    figure = Canvas(W, H)
    mira_standing(figure, 160, 150, 1.25, facing=1)
    figure.outline()
    rim_light(figure, ROBE_LIGHT, -1)
    c.composite(figure)
    vignette(c, 170)
    return c


def cut_door():
    c = Canvas(W, H)
    c.rect(0, 0, W - 1, H - 1, BARK_DARK)
    # the open doorway: night forest beyond
    door = Canvas(W, H)
    sky(door, [(0.0, SKY_TOP), (0.5, SKY_MID), (1.0, SKY_LOW)], 20, 170)
    stars(door, 20, 70, 6)
    treeline(door, 150, 9, 30, 70, PINE_FAR, 7)
    for x0, h in ((150, 120), (215, 100)):
        pine(door, x0, 175, h, PINE_NEAR)
    glow(door, 196, 128, 22, DRAGON_LIGHT, 150)                          # the red glow deep in the trees
    door.set(196, 128, SPARK)
    for y in range(H):
        for x in range(W):
            if not (120 <= x <= 240 and 20 <= y <= 170):
                door.set(x, y, CLEAR)
    c.composite(door)
    c.rect(112, 14, 120, 172, WOOD)
    c.rect(240, 14, 248, 172, WOOD)
    c.rect(112, 10, 248, 18, WOOD)
    c.rect(0, 170, W - 1, H - 1, SOIL_DARK)
    # moonlight spilling in on the floor
    spill = Canvas(W, H)
    spill.poly([(120, 172), (240, 172), (300, 180), (80, 180)], A(MOON, 40))
    c.composite(spill)
    figure = Canvas(W, H)
    mira_standing(figure, 172, 172, 1.6, facing=1, back=True)
    figure.outline()
    rim_light(figure, A(MOON, 255), 1)
    c.composite(figure)
    vignette(c, 180)
    return c


def cut_hunters():
    c = Canvas(W, H)
    sky(c, [(0.0, SKY_TOP), (0.7, SKY_MID), (1.0, SKY_LOW)], 0, 120)
    stars(c, 40, 60, 11)
    treeline(c, 118, 16, 30, 60, PINE_FAR, 12)
    c.rect(0, 140, W - 1, H - 1, SOIL)
    ridge_line(c, 138, [(3, 2, 0.4), (8, 1, 1.0)], SOIL_DARK)
    # campfire in the middle: the light source
    fx, fy = 160, 150
    glow(c, fx, fy - 6, 110, EMBER, 120)
    c.poly([(fx - 10, fy), (fx + 10, fy), (fx, fy - 20)], EMBER)
    c.poly([(fx - 5, fy), (fx + 5, fy), (fx + 1, fy - 12)], SPARK)
    c.line(fx - 12, fy + 1, fx + 12, fy - 1, BARK, 2)
    embers(c, 14, (fx - 20, fy - 50, fx + 20, fy - 22), 13)
    # hunters either side, rim-lit by the fire
    hunter(c, 112, 158, "trapper", facing=1, rim=EMBER)
    hunter(c, 214, 158, "gunner", facing=-1, rim=EMBER)
    # the net on the ground, a small red glow inside
    glow(c, 186, 160, 16, DRAGON_LIGHT, 120)
    dragon(c, 190, 166, 0.8, facing=-1, eye_open=False)
    net_over(c, 186, 166, 12, 14)
    # foreground leaves: we're watching from hiding
    for x0, h in ((0, 70), (20, 50), (300, 64), (318, 80)):
        c.ellipse(x0, 180, 30, h, PINE_NEAR)
    for i in range(30):
        x = _hash(14, i) % W
        if 60 < x < 260:
            continue
        c.ellipse(x, 120 + _hash(15, i) % 60, 6, 3, LEAF_DARK)
    vignette(c, 170)
    return c


def cut_net():
    c = Canvas(W, H)
    c.rect(0, 0, W - 1, H - 1, OUTLINE)
    glow(c, 160, 100, 150, EMBER, 80)                                   # campfire light from the right
    c.rect(0, 140, W - 1, H - 1, SOIL_DARK)
    big = Canvas(W, H)
    dragon(big, 175, 150, 4.0, facing=-1, eye_open=True)
    c.composite(big)
    # a tear
    c.set(165, 85, A(EYE_SHINE, 220))
    c.set(165, 86, A(EYE_SHINE, 160))
    for i in range(-80, 81, 14):                                        # big net strands in front
        c.line(160 + i, 0, 160 + i + 40, 180, ROPE, 2)
        c.line(160 + i, 0, 160 + i - 40, 180, ROPE_SHADE, 2)
    embers(c, 10, (200, 40, 300, 120), 16)
    vignette(c, 200)
    return c


def cut_freed():
    c = Canvas(W, H)
    sky(c, [(0.0, SKY_TOP), (0.6, SKY_MID), (1.0, SKY_LOW)], 0, 125)
    stars(c, 60, 70, 21)
    moon(c, 70, 36, 9)
    treeline(c, 122, 14, 26, 56, PINE_FAR, 22)
    c.rect(0, 140, W - 1, H - 1, SOIL)
    ridge_line(c, 139, [(2, 2, 0.4), (6, 1, 1.4)], SOIL_DARK)
    # the cut net lying open
    for i in range(8):
        c.line(196 + i * 4, 150, 200 + i * 5, 160, ROPE_SHADE)
    # warm glow between them
    glow(c, 168, 132, 60, EMBER, 120)
    mira_kneeling(c, 150, 158, rim=EMBER)
    dragon(c, 182, 158, 1.5, facing=-1, eye_open=False)                 # eyes closed, content
    embers(c, 22, (130, 60, 230, 130), 23)
    fireflies(c, 12, (10, 100, 310, 170), 24)
    vignette(c, 160)
    return c


def cut_road():
    c = Canvas(W, H)
    sky(c, [(0.0, SKY_TOP), (0.4, SKY_MID), (0.75, SKY_LOW), (1.0, SKY_GLOW)], 0, 120)
    stars(c, 120, 80, 31)
    moon(c, 60, 40, 13)
    # far away, the shimmer of the gateway to the dragon realm
    glow(c, 262, 62, 26, WING, 70)
    for i in range(7):
        c.set(262 + int(8 * math.cos(i)), 62 + int(8 * math.sin(i)), A(SPARK, 200))
    ridge_line(c, 104, [(1, 9, 1.9), (3, 5, 0.3), (6, 2, 2.2)], HILL)
    ridge_line(c, 122, [(2, 5, 0.8), (5, 3, 2.7)], HILL_DARK)
    treeline(c, 140, 10, 20, 40, PINE_FAR, 32)
    # the road winding toward the horizon
    c.rect(0, 150, W - 1, H - 1, SOIL_DARK)
    c.poly([(120, 180), (210, 180), (190, 150), (178, 136), (172, 136), (168, 150)], SOIL)
    # the two travellers from behind, small, walking away
    fig = Canvas(W, H)
    mira_standing(fig, 176, 168, 0.9, facing=1, back=True)
    fig.outline()
    rim_light(fig, A(MOON, 255), -1)
    c.composite(fig)
    glow(c, 194, 162, 13, EMBER, 110)
    dragon(c, 197, 169, 0.78, facing=1)
    for x0, h in ((10, 130), (300, 150)):
        pine(c, x0, 185, h, PINE_NEAR)
    fireflies(c, 10, (40, 140, 280, 175), 33)
    vignette(c)
    return c


def blink_overlay(fn):
    """The still rendered twice, eyes open and shut: an overlay of only the pixels that differ (or None)."""
    global BLINK
    base = fn()
    BLINK = True
    try:
        shut = fn()
    finally:
        BLINK = False
    out = Canvas(base.w, base.h)
    changed = 0
    for y in range(base.h):
        for x in range(base.w):
            a = shut.get(x, y)
            if a != base.get(x, y):
                out.set(x, y, a)
                changed += 1
    return out if changed else None


def with_blinks(stills):
    """{name: fn} -> build dict with each still plus a <name>_blink overlay where a dragon looks out."""
    out = {}
    for name, fn in stills.items():
        out[name] = [fn()]
        overlay = blink_overlay(fn)
        if overlay is not None:
            out[name + "_blink"] = [overlay]
    return out


def build():
    return with_blinks({
        "vista": cut_vista, "hearth": cut_hearth, "door": cut_door, "hunters": cut_hunters,
        "net": cut_net, "freed": cut_freed, "road": cut_road,
    })
