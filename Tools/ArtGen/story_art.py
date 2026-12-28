"""Phase 9 story art: dialogue portraits, the realm gate, and the cutscene stills for the dragon's growth and the finale.

    portraits (64x64, Resources/Portraits): mira, trapper, gunner, dragon, mother, father, warden
    gate (96x128 x4, World/Gateway): the realm gate, its light shimmering
    stills (320x180, Resources/Cutscenes):
        cut_evolve2   the clearing at night: the little dragon breathes its first flame
        cut_evolve3   the crystal hollow: its wings open at last
        cut_peak      the top of the Cinder Heights: far away, a white gate under the aurora
        cut_gate      the gate opens like dawn from the inside
        cut_parents   two great dragons come down through the light
        cut_farewell  close: the little one presses its head to Mira's hand; a glowing scale between them
        cut_home      back at the hut: the scale glows on the shelf
"""
import math

from cutscenes import (A, W, H, sky, stars, glow, moon, ridge_line, pine, treeline, fireflies, embers, vignette,
                       mira_standing, mira_kneeling, rim_light, dragon)
from palette import (ASH, ASH_LIGHT, AURORA, AURORA_VIOLET, BARK, BARK_DARK, BASALT, BASALT_DARK, BASALT_LIGHT,
                     BEARD_DARK, BEARD_DARK_SHADE, BEARD_GINGER, BEARD_GINGER_SHADE, BELLY, BELLY_SHADE, CINDER_SKY_LOW,
                     CINDER_SKY_MID, CINDER_SKY_TOP, COAT_GREEN, COAT_GREEN_SHADE, COAT_LEATHER, COAT_LEATHER_SHADE,
                     CRYSTAL, CRYSTAL_DARK, CRYSTAL_LIGHT, DRAGON, DRAGON_LIGHT, DRAGON_SHADE, EMBER, EYE, EYE_SHINE,
                     FEATHER, GATE_SKY, GATE_SKY_LOW, GLOOM_FAR, GLOOM_MID, GLOOM_ROCK, GLOOM_ROCK_DARK, GLOOM_SKY,
                     GOLD, GOLD_SHADE, HAIR, HAIR_SHADE, HAIR_TIP, HAT, HAT_SHADE, HILL_DARK, HORN, INNER, LAVA,
                     LAVA_LIGHT, MARBLE, MARBLE_DARK, MARBLE_SHADE, MOON, MUSH_GLOW, OUTLINE, PEAK, PEAK_FAR,
                     PINE_FAR, PINE_NEAR, ROBE, ROBE_LIGHT, ROBE_SHADE, SASH, SKIN, SKIN_SHADE, SKY_GLOW, SKY_LOW,
                     SKY_MID, SKY_TOP, SPARK, STONE_DARK, WINDOW_GLOW, WING, WOOD)
from pixel import Canvas

P = 64   # portrait size


# ===================================================================== portraits

def _bust(c, coat, shade, collar=None):
    c.poly([(8, 64), (56, 64), (52, 50), (40, 45), (24, 45), (12, 50)], coat)
    c.poly([(40, 45), (52, 50), (56, 64), (46, 64)], shade)
    if collar:
        c.poly([(26, 45), (38, 45), (32, 56)], collar)


def portrait_mira():
    c = Canvas(P, P)
    _bust(c, ROBE, ROBE_SHADE, INNER)
    c.poly([(26, 45), (38, 45), (35, 52), (29, 52)], INNER)
    c.rect(29, 40, 35, 46, SKIN_SHADE)                                       # neck
    c.ellipse(33, 29, 12, 14, SKIN)                                          # face (3/4, looking right)
    c.ellipse(26, 24, 13, 12, HAIR)                                          # crown, pushed back
    c.poly([(14, 22), (24, 18), (24, 42), (15, 41)], HAIR)                   # back of the bob
    c.poly([(24, 14), (44, 15), (46, 24), (36, 22), (28, 24)], HAIR)         # fringe
    c.poly([(40, 17), (46, 21), (46, 27), (43, 24)], HAIR)
    for x in range(15, 25):                                                  # teal tips
        c.set(x, 41 if x > 16 else 40, HAIR_TIP)
        c.set(x, 40 if x > 16 else 39, HAIR_TIP)
    c.ellipse(22, 20, 7, 3, HAIR_SHADE)
    c.ellipse(21, 18, 5, 2, HAIR)
    for y in range(26, 31):                                                  # eye
        c.set(38, y, EYE)
        c.set(39, y, EYE)
    c.set(39, 27, EYE_SHINE)
    c.line(36, 24, 40, 24, HAIR_SHADE)                                       # brow
    c.set(44, 31, SKIN_SHADE)                                                # nose
    c.set(44, 32, SKIN_SHADE)
    c.line(39, 37, 42, 36, SKIN_SHADE)                                       # small smile
    c.ellipse(41, 33, 2, 1, (240, 160, 150, 160))                            # cheek
    c.outline()
    return c


def _hunter_face(c, beard, beard_shade, feather):
    c.rect(27, 40, 37, 46, SKIN_SHADE)
    c.ellipse(32, 30, 13, 13, SKIN_SHADE)
    c.ellipse(33, 29, 11, 11, SKIN)
    c.ellipse(32, 40, 13, 10, beard)                                         # beard
    c.ellipse(32, 44, 10, 7, beard_shade)
    c.poly([(26, 34), (40, 34), (37, 37), (29, 37)], beard)                  # moustache
    c.ellipse(40, 31, 3, 3, SKIN_SHADE)                                      # nose
    c.line(34, 26, 37, 26, EYE)                                              # squint
    c.line(41, 26, 44, 26, EYE)
    c.line(33, 23, 38, 24, beard_shade)                                      # brows
    c.line(41, 24, 45, 23, beard_shade)
    c.poly([(10, 19), (56, 19), (52, 15), (14, 15)], HAT)                    # brim
    c.poly([(20, 16), (46, 16), (44, 4), (22, 4)], HAT)                      # crown
    c.rect(21, 13, 45, 15, HAT_SHADE)                                        # band
    if feather:
        c.line(42, 12, 54, 1, FEATHER, 2)
        c.line(45, 9, 51, 7, FEATHER)


def portrait_trapper():
    c = Canvas(P, P)
    _bust(c, COAT_GREEN, COAT_GREEN_SHADE)
    _hunter_face(c, BEARD_DARK, BEARD_DARK_SHADE, True)
    c.outline()
    return c


def portrait_gunner():
    c = Canvas(P, P)
    _bust(c, COAT_LEATHER, COAT_LEATHER_SHADE)
    c.line(12, 52, 30, 64, STONE_DARK, 3)                                    # blunderbuss strap
    _hunter_face(c, BEARD_GINGER, BEARD_GINGER_SHADE, False)
    c.line(28, 27, 31, 31, SKIN_SHADE)                                       # scar
    c.outline()
    return c


def _dragon_head(c, cx, cy, s, body, shade, light, eye_r=3.0, horns=2, frill=None):
    c.ellipse(cx - 6 * s, cy + 10 * s, 12 * s, 14 * s, shade)                # neck
    c.ellipse(cx, cy, 15 * s, 12 * s, body)                                  # skull
    c.ellipse(cx + 12 * s, cy + 5 * s, 11 * s, 7 * s, body)                  # snout
    c.ellipse(cx + 12 * s, cy + 9 * s, 9 * s, 3 * s, light)                  # jaw
    c.set(cx + 21 * s, cy + 2 * s, OUTLINE)                                  # nostril
    for i in range(horns):
        hx = cx - 4 * s - i * 7 * s
        c.poly([(hx, cy - 9 * s), (hx - 6 * s, cy - (24 + 4 * i) * s), (hx + 4 * s, cy - 8 * s)], HORN)
    if frill:
        for i in range(4):
            fx = cx - 12 * s - i * 3 * s
            c.poly([(fx, cy - 2 * s + i * 5 * s), (fx - 8 * s, cy + i * 5 * s), (fx, cy + 3 * s + i * 5 * s)], frill)
    c.ellipse(cx + 3 * s, cy - 2 * s, eye_r * s, eye_r * 1.15 * s, GOLD)
    c.ellipse(cx + 3.5 * s, cy - 2 * s, eye_r * 0.45 * s, eye_r * s, OUTLINE)
    c.set(cx + 2 * s, cy - 4 * s, EYE_SHINE)


def portrait_dragon():
    c = Canvas(P, P)
    c.poly([(12, 50), (2, 36), (6, 50), (10, 56)], WING)                    # little wing
    c.ellipse(26, 56, 16, 12, DRAGON)                                        # little body
    c.ellipse(29, 59, 9, 6, BELLY)
    c.ellipse(28, 32, 15, 13, DRAGON)                                        # big baby head
    c.ellipse(38, 38, 10, 7, DRAGON)
    c.ellipse(38, 42, 8, 3, DRAGON_LIGHT)
    c.poly([(20, 22), (14, 6), (25, 20)], HORN)
    c.poly([(31, 20), (32, 4), (37, 21)], HORN)
    c.ellipse(32, 30, 5, 6, OUTLINE)                                         # big eye
    c.ellipse(32, 30, 4, 5, GOLD)
    c.ellipse(33, 30, 2, 4, OUTLINE)
    c.set(30, 27, EYE_SHINE)
    c.set(31, 27, EYE_SHINE)
    c.set(46, 36, OUTLINE)
    c.ellipse(42, 33, 2, 1, (255, 150, 140, 170))                            # blush
    c.outline()
    return c


def portrait_mother():
    c = Canvas(P, P)
    _dragon_head(c, 26, 28, 1.25, DRAGON, DRAGON_SHADE, DRAGON_LIGHT, 2.6, horns=2, frill=GOLD)
    c.outline()
    return c


def portrait_father():
    c = Canvas(P, P)
    _dragon_head(c, 26, 30, 1.3, DRAGON_SHADE, BASALT_DARK, DRAGON, 2.2, horns=3, frill=GOLD_SHADE)
    c.line(30, 22, 36, 34, BASALT_DARK)                                      # old scar
    c.outline()
    return c


def portrait_warden():
    c = Canvas(P, P)
    c.poly([(4, 64), (60, 64), (56, 44), (8, 44)], BASALT)                  # shoulders
    c.poly([(16, 10), (48, 10), (52, 30), (46, 48), (18, 48), (12, 30)], BASALT)
    c.poly([(16, 10), (48, 10), (46, 16), (18, 16)], BASALT_LIGHT)          # brow ridge
    c.poly([(18, 20), (28, 20), (27, 25), (19, 25)], OUTLINE)               # eye sockets
    c.poly([(36, 20), (46, 20), (45, 25), (37, 25)], OUTLINE)
    c.rect(21, 21, 25, 23, LAVA_LIGHT)                                       # burning eyes
    c.rect(39, 21, 43, 23, LAVA_LIGHT)
    c.rect(24, 36, 40, 39, OUTLINE)                                          # mouth slit
    c.rect(26, 37, 38, 37, LAVA)
    for x0, y0, x1, y1 in ((30, 10, 26, 18), (48, 28, 42, 34), (14, 34, 20, 42), (40, 48, 44, 58), (10, 52, 18, 60)):
        c.line(x0, y0, x1, y1, LAVA)                                         # glowing cracks
    c.outline()
    return c


def build_portraits():
    return {name: [fn()] for name, fn in (("mira", portrait_mira), ("trapper", portrait_trapper), ("gunner", portrait_gunner),
                                          ("dragon", portrait_dragon), ("mother", portrait_mother),
                                          ("father", portrait_father), ("warden", portrait_warden))}


# ===================================================================== the realm gate (World/Gateway)

def gate_frame(t, w=96, h=128):
    c = Canvas(w, h)
    # the light inside, rippling
    inner = Canvas(w, h)
    for y in range(22, h - 6):
        for x in range(16, w - 16):
            d = math.hypot((x - w / 2) / 34, (y - 64) / 56)
            if y < 50 and math.hypot(x - w / 2, y - 50) > 32:
                continue
            k = 0.5 + 0.5 * math.sin(y * 0.22 - t * 1.6 + math.sin(x * 0.15) * 1.2)
            col = AURORA if k > 0.55 else AURORA_VIOLET if k > 0.25 else GATE_SKY_LOW
            a = int(255 * max(0.35, 1 - d * 0.7))
            inner.set(x, y, A(col, a))
    c.composite(inner)
    # pillars
    for x0 in (4, w - 18):
        c.rect(x0, 40, x0 + 13, h - 1, MARBLE)
        c.rect(x0 + 10, 40, x0 + 13, h - 1, MARBLE_SHADE)
        c.rect(x0 - 2, h - 8, x0 + 15, h - 1, MARBLE_DARK)                  # base
        c.rect(x0 - 2, 36, x0 + 15, 41, GOLD)                                # capital
        c.rect(x0 - 2, 40, x0 + 15, 41, GOLD_SHADE)
        for y in range(48, h - 10, 8):
            c.line(x0 + 4, y, x0 + 4, y + 4, MARBLE_SHADE)                  # fluting
    # arch
    for y in range(4, 44):
        for x in range(2, w - 2):
            d = math.hypot(x - w / 2 + 0.5, y - 50)
            if 32 <= d <= 46:
                c.set(x, y, MARBLE if d < 42 else MARBLE_SHADE)
            elif 30 <= d < 32:
                c.set(x, y, GOLD)
    c.rect(w // 2 - 4, 2, w // 2 + 3, 10, GOLD)                              # keystone
    c.rect(w // 2 - 2, 4, w // 2 + 1, 8, AURORA)
    # runes along the arch, glowing in turn
    for i in range(9):
        ang = math.pi * (0.1 + 0.8 * i / 8)
        rx, ry = w / 2 - 38 * math.cos(ang), 50 - 38 * math.sin(ang)
        on = (i + t) % 4 == 0
        c.rect(rx - 1, ry - 1, rx + 1, ry + 1, AURORA if on else GOLD_SHADE)
    c.outline()
    return c


def build_gate():
    return {"realm": [gate_frame(t) for t in range(4)]}


# ===================================================================== stills

def big_dragon(c, x, y, s, facing, body, shade, light, wing_up=1.0):
    """A grown dragon in flight, body centre at (x, y): S-curved neck, wedge head with swept horns and a teal
    eye, a near wing with three finger bones and a scalloped membrane (the far wing behind, darker), hind legs
    tucked, a long tail ending in a spade, cream belly plates. Shaded like the baby (cutscenes._shade_pass).
    5.6: redrawn (was flat triangles)."""
    from cutscenes import _shade_pass, _tube
    layer = Canvas(c.w, c.h)
    f = facing
    up = wing_up

    def Pt(dx, dy):
        return (x + dx * s * f, y + dy * s)

    def poly(points, col):
        layer.poly([Pt(a, b) for a, b in points], col)

    def E(dx, dy, rx, ry, col):
        layer.ellipse(*Pt(dx, dy), rx * s, ry * s, col)

    # far wing (behind everything, darker)
    poly([(4, -4), (-6, -34 * up), (-30, -44 * up), (-22, -30 * up), (-40, -32 * up), (-28, -16 * up), (-38, -12 * up), (-14, -2)], shade)
    # tail: long, tapering, a lazy S, and a spade
    _tube(layer, [Pt(-14, 2), Pt(-30, 6), Pt(-44, 2), Pt(-54, -4), Pt(-60, -10)], 5.5 * s, 1.0 * s, body)
    poly([(-58.5, -8), (-66, -9.5), (-66.5, -17), (-60, -13.5)], shade)
    # hind legs tucked back, front legs drawn up
    _tube(layer, [Pt(-10, 4), Pt(-14, 10), Pt(-20, 13)], 3.6 * s, 1.6 * s, shade)
    _tube(layer, [Pt(-4, 5), Pt(-7, 11), Pt(-12, 14)], 3.8 * s, 1.8 * s, body)
    _tube(layer, [Pt(10, 4), Pt(13, 9), Pt(10, 12)], 2.4 * s, 1.3 * s, body)
    # body
    E(-2, 1, 16, 8, body)
    E(10, -2, 8, 7, body)                                                    # chest
    # neck: an S rising to the head
    _tube(layer, [Pt(12, -4), Pt(20, -12), Pt(22, -20), Pt(28, -24)], 5.2 * s, 3.4 * s, body)
    # belly plates along the underside, chest and throat
    E(0, 5, 12, 3.2, BELLY)
    E(12, 2, 5, 3.4, BELLY)
    _tube(layer, [Pt(17, -2), Pt(22, -10), Pt(24, -17)], 2.0 * s, 1.4 * s, BELLY)
    # head: skull + long wedge snout + jaw
    E(30, -25, 6.5, 4.8, body)
    poly([(30, -29), (43, -25.5), (44, -22.5), (31, -21)], body)
    poly([(32, -22), (42, -22.5), (40, -20), (32, -19.5)], BELLY)            # jaw
    # horns swept back, a smaller pair below, and back spikes along the neck
    poly([(27, -28.5), (14, -37), (25, -26)], GOLD)
    poly([(30, -29.5), (20, -40), (31.5, -28)], GOLD)
    poly([(26, -23), (19, -25), (25.5, -21)], GOLD_SHADE)
    for (sx, sy) in ((19, -17), (16, -10), (8, -7), (-2, -7), (-12, -6)):
        poly([(sx - 1.6, sy + 1), (sx - 0.4, sy - 3.5), (sx + 1.6, sy + 1)], GOLD_SHADE)
    # near wing: arm bone up to the wrist, three fingers, scalloped membrane between them
    shoulder, elbow, wrist = (2, -6), (-4, -24 * up), (6, -40 * up)
    tips = [(-14, -60 * up), (-32, -52 * up), (-44, -36 * up)]
    trail = [(-16, -38 * up), (-27, -28 * up), (-24, -9 * up)]     # scallops: the membrane sags between fingers
    membrane = [shoulder, elbow, wrist, tips[0], trail[0], tips[1], trail[1], tips[2], trail[2], (-16, -2)]
    poly(membrane, light)
    poly([shoulder, elbow, wrist, tips[0], (-6, -30 * up), (-10, -8)], A(body, 255))     # the inner, thicker skin

    ramp = {body: (shade, light), BELLY: (BELLY_SHADE, None), light: (body, None)}
    _shade_pass(layer, ramp, (-1, -1) if f > 0 else (1, -1), depth=max(1.0, 1.3 * s))

    w = max(1, int(round(s)))
    for a, b in ((shoulder, elbow), (elbow, wrist)):
        layer.line(*Pt(*a), *Pt(*b), shade, w + 1)
    for t in tips:
        layer.line(*Pt(*wrist), *Pt(*t), shade, w + 1)
        layer.line(*Pt(*wrist), *Pt(*t), body, w)
    layer.set(*Pt(*wrist), GOLD)
    # eye (teal, like the baby's), nostril
    E(31, -25.5, 1.8, 1.4, EYE)
    layer.set(*Pt(31.6, -25.8), EYE_SHINE)
    layer.set(*Pt(42, -24.5), BASALT_DARK)
    layer.outline()
    c.composite(layer)


def crystal(c, x, base, h, w=4, lit=True):
    c.poly([(x - w, base), (x - w + 1, base - h * 0.8), (x, base - h), (x + w - 1, base - h * 0.8), (x + w, base)], CRYSTAL_DARK)
    c.poly([(x - w + 2, base), (x - 1, base - h * 0.85), (x, base - h), (x, base)], CRYSTAL if lit else CRYSTAL_DARK)
    c.line(x - 1, base - h * 0.8, x - 1, base - h * 0.4, CRYSTAL_LIGHT)


def cut_evolve2():
    c = Canvas(W, H)
    sky(c, [(0.0, SKY_TOP), (0.6, SKY_MID), (1.0, SKY_LOW)], 0, 120)
    stars(c, 70, 70, 41)
    treeline(c, 120, 16, 30, 60, PINE_FAR, 42)
    ridge_line(c, 146, [(2, 2, 0.4)], HILL_DARK)
    glow(c, 160, 128, 80, EMBER, 120)
    glow(c, 150, 124, 34, SPARK, 120)
    # the dragon, a little bigger, flame curling up from its mouth
    dragon(c, 172, 150, 1.6, facing=-1)
    for i in range(12):
        fx = 148 - i * 3 + math.sin(i * 0.9) * 3      # from the snout (dragon at 172,150, s 1.6, facing left)
        fy = 126 - i * 4
        c.ellipse(fx, fy, 4 - i * 0.25, 3 - i * 0.2, SPARK if i < 4 else EMBER if i < 8 else A(EMBER, 150))
    embers(c, 40, (120, 60, 240, 150), 43)
    fig = Canvas(W, H)
    mira_kneeling(fig, 96, 156, rim=A(EMBER, 255))
    c.composite(fig)
    for x0, h in ((14, 150), (300, 140)):
        pine(c, x0, 190, h, PINE_NEAR)
    vignette(c)
    return c


def cut_evolve3():
    c = Canvas(W, H)
    sky(c, [(0.0, GLOOM_SKY), (1.0, GLOOM_FAR)], 0, H)
    for i in range(14):                                                    # hanging crystals
        x = 10 + i * 23 + (i * 7) % 11
        h = 14 + (i * 13) % 22
        c.poly([(x - 4, 0), (x + 4, 0), (x, h)], CRYSTAL_DARK)
    ridge_line(c, 140, [(1, 4, 0.3), (4, 3, 1.7)], GLOOM_MID)
    ridge_line(c, 158, [(2, 3, 1.1), (6, 2, 0.4)], GLOOM_ROCK_DARK)
    for x, h in ((40, 40), (58, 26), (250, 46), (272, 30), (290, 22), (120, 18)):
        glow(c, x, 158 - h * 0.6, h, CRYSTAL_LIGHT, 60)
        crystal(c, x, 160, h, 5)
    glow(c, 168, 84, 70, CRYSTAL_LIGHT, 80)
    glow(c, 168, 84, 30, WING, 90)
    # wings open: the dragon lifts off the ground
    big_dragon(c, 168, 84, 0.75, -1, DRAGON, DRAGON_SHADE, DRAGON_LIGHT, 1.0)
    fig = Canvas(W, H)
    mira_standing(fig, 120, 164, 1.0, facing=1, rim=A(CRYSTAL_LIGHT, 255))
    c.composite(fig)
    fireflies(c, 18, (40, 40, 280, 150), 44)
    vignette(c, 170)
    return c


def cut_peak():
    c = Canvas(W, H)
    sky(c, [(0.0, CINDER_SKY_TOP), (0.5, CINDER_SKY_MID), (1.0, CINDER_SKY_LOW)], 0, 130)
    # aurora ribbons over the far mountain
    for band in range(3):
        for x in range(150, 320):
            y = int(30 + band * 7 + 8 * math.sin(x * 0.04 + band))
            for dy in range(5):
                if (x + dy) % 2 == 0:
                    c.set(x, y + dy, A(AURORA if band != 1 else AURORA_VIOLET, 140 - dy * 20))
    ridge_line(c, 110, [(1, 10, 2.0), (3, 6, 0.4)], PEAK_FAR)
    # the far gate on the far mountain, shining
    glow(c, 252, 78, 30, AURORA, 110)
    c.rect(246, 70, 247, 84, MARBLE)
    c.rect(257, 70, 258, 84, MARBLE)
    for x in range(245, 260):
        y = 70 - int(5 * math.sin(math.pi * (x - 245) / 14))
        c.set(x, y, MARBLE)
    c.rect(249, 72, 255, 84, A(AURORA, 200))
    ridge_line(c, 130, [(2, 7, 1.0), (5, 3, 2.1)], PEAK)
    # the near cliff, basalt and glowing cracks
    c.poly([(0, 150), (140, 140), (190, 152), (190, 180), (0, 180)], BASALT)
    c.poly([(0, 160), (190, 156), (190, 180), (0, 180)], BASALT_DARK)
    for x0 in (30, 90, 150):
        c.line(x0, 152, x0 + 10, 170, LAVA)
    embers(c, 30, (0, 60, 320, 160), 45)
    for i in range(20):
        c.set((i * 37) % 320, 40 + (i * 23) % 100, A(ASH_LIGHT, 160))
    fig = Canvas(W, H)
    mira_standing(fig, 118, 142, 0.85, facing=1, back=True)
    fig.outline()
    rim_light(fig, A(LAVA_LIGHT, 255), -1)
    c.composite(fig)
    dragon(c, 136, 142, 0.7, facing=1)
    vignette(c)
    return c


def cut_gate():
    c = Canvas(W, H)
    sky(c, [(0.0, GATE_SKY), (1.0, GATE_SKY_LOW)], 0, H)
    stars(c, 60, 60, 46)
    glow(c, 160, 90, 140, AURORA, 120)
    glow(c, 160, 90, 60, MOON, 200)
    gate = gate_frame(0)
    big = gate.img.resize((gate.w * 2, gate.h * 2))
    c.img.alpha_composite(big, (160 - gate.w, 180 - gate.h * 2 + 20))
    c.px = c.img.load()
    glow(c, 160, 110, 50, MOON, 220)
    c.rect(0, 166, W - 1, H - 1, MARBLE_DARK)
    fig = Canvas(W, H)
    mira_standing(fig, 146, 172, 0.8, facing=1, back=True)
    fig.outline()
    c.composite(fig)
    dragon(c, 168, 172, 0.7, facing=1)
    for i in range(30):                                                    # motes rising into the light
        c.set(110 + (i * 53) % 100, 60 + (i * 31) % 110, A(MOON, 200))
    vignette(c, 120)
    return c


def cut_parents():
    c = Canvas(W, H)
    sky(c, [(0.0, GATE_SKY), (0.7, GATE_SKY_LOW), (1.0, AURORA_VIOLET)], 0, H)
    glow(c, 160, 40, 160, AURORA, 110)
    for band in range(4):
        for x in range(W):
            y = int(20 + band * 9 + 10 * math.sin(x * 0.03 + band * 1.3))
            for dy in range(4):
                if (x + y + dy) % 2 == 0:
                    c.set(x, y + dy, A(AURORA if band % 2 == 0 else AURORA_VIOLET, 130 - dy * 25))
    big_dragon(c, 100, 88, 1.25, 1, DRAGON, DRAGON_SHADE, DRAGON_LIGHT, 1.0)
    big_dragon(c, 222, 70, 1.45, -1, DRAGON_SHADE, BASALT_DARK, DRAGON, 0.85)
    c.rect(0, 170, W - 1, H - 1, MARBLE_DARK)
    fig = Canvas(W, H)
    mira_standing(fig, 150, 176, 0.55, facing=1, back=True)
    fig.outline()
    c.composite(fig)
    dragon(c, 164, 176, 0.5, facing=1)
    vignette(c, 120)
    return c


def cut_farewell():
    c = Canvas(W, H)
    sky(c, [(0.0, GATE_SKY_LOW), (1.0, AURORA_VIOLET)], 0, H)
    glow(c, 210, 60, 120, AURORA, 100)
    # a parent waits just above, half out of frame, looking down at them (5.6: was a flat wing edge)
    big_dragon(c, 318, 72, 1.5, -1, DRAGON, DRAGON_SHADE, DRAGON_LIGHT, 0.9)
    glow(c, 262, 36, 26, AURORA, 70)
    c.rect(0, 150, W - 1, H - 1, MARBLE_DARK)
    fig = Canvas(W, H)
    mira_kneeling(fig, 150, 164, rim=A(AURORA, 255))
    c.composite(fig)
    dragon(c, 186, 164, 1.7, facing=-1, eye_open=False)                    # eyes closed, pressing its head close
    glow(c, 160, 148, 18, EMBER, 200)                                      # the scale, glowing between them
    c.poly([(158, 142), (163, 145), (161, 152), (156, 149)], DRAGON_LIGHT)
    c.poly([(158, 142), (161, 144), (159, 148)], SPARK)
    for i in range(16):
        c.set(150 + (i * 17) % 40, 120 + (i * 11) % 30, A(SPARK, 180))
    vignette(c, 150)
    return c


def cut_home():
    c = Canvas(W, H)
    c.rect(0, 0, W - 1, H - 1, BARK_DARK)
    for y in range(0, H, 12):                                              # log wall
        c.line(0, y, W - 1, y, BARK)
    # window with the moon
    c.rect(210, 30, 270, 90, SKY_TOP)
    moon(c, 250, 50, 7)
    stars(c, 0, 1, 1)
    c.rect(238, 30, 241, 90, WOOD)
    c.rect(210, 58, 270, 61, WOOD)
    c.rect(206, 26, 274, 30, WOOD)
    c.rect(206, 90, 274, 94, WOOD)
    # the shelf and the scale on it
    c.rect(60, 92, 150, 96, WOOD)
    c.rect(64, 96, 68, 104, BARK)
    c.rect(142, 96, 146, 104, BARK)
    glow(c, 104, 84, 44, EMBER, 150)
    c.poly([(100, 76), (110, 80), (107, 91), (97, 87)], DRAGON)
    c.poly([(101, 78), (106, 80), (104, 86)], DRAGON_LIGHT)
    c.set(103, 79, SPARK)
    c.rect(72, 84, 80, 91, STONE_DARK)                                     # a cup, a book
    c.rect(120, 82, 136, 91, ROBE_SHADE)
    # the hearth glow from below
    glow(c, 40, 178, 70, WINDOW_GLOW, 120)
    c.rect(0, 160, W - 1, H - 1, WOOD)
    fig = Canvas(W, H)
    mira_standing(fig, 170, 170, 1.1, facing=-1, rim=A(EMBER, 255))
    c.composite(fig)
    vignette(c)
    return c


def build_stills():
    from cutscenes import with_blinks
    return with_blinks({"evolve2": cut_evolve2, "evolve3": cut_evolve3, "peak": cut_peak, "gate": cut_gate,
                        "parents": cut_parents, "farewell": cut_farewell, "home": cut_home})


# ===================================================================== Phase 10: the memento

def memento_frame(t):
    """The glowing scale on a little wooden stand in the hut (32x32, pivot centre; stand base at the bottom)."""
    c = Canvas(32, 32)
    pulse = 0.5 + 0.5 * math.sin(t * math.pi / 2)
    glow(c, 16, 13, 12 + 2 * pulse, EMBER, int(140 + 70 * pulse))
    c.rect(8, 26, 24, 28, WOOD)                       # the stand
    c.rect(10, 28, 12, 32, BARK)
    c.rect(20, 28, 22, 32, BARK)
    c.rect(14, 22, 18, 26, BARK_DARK)
    scale = Canvas(32, 32)
    bob = 1 if t in (1, 2) else 0
    scale.poly([(12, 8 - bob), (21, 11 - bob), (19, 22 - bob), (11, 18 - bob)], DRAGON)
    scale.poly([(13, 10 - bob), (18, 12 - bob), (16, 18 - bob)], DRAGON_LIGHT)
    scale.line(12, 18 - bob, 19, 22 - bob, DRAGON_SHADE)
    scale.outline(OUTLINE)
    c.composite(scale)
    c.set(15, 11 - bob, SPARK)
    if t % 2 == 0:
        c.set(23, 7, SPARK)
        c.set(8, 14, EMBER)
    else:
        c.set(24, 12, EMBER)
        c.set(9, 8, SPARK)
    return c


def build_memento():
    return {"scale": [memento_frame(t) for t in range(4)]}
