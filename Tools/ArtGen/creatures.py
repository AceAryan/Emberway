"""Phase 7 biome enemies. 32 PPU, pivot at the frame centre, every creature faces RIGHT.

- shellback  40x28 : Whispering Forest beetle. Feet on row 24 (collider bottom 10 px below the pivot).
                     idle 2, walk 4, ram 5 (windup 2, charge 2, recover 1), flipped 2 (on its back)
- bat        24x20 : Gloom Hollows cave bat. roost 2 (hanging), idle 4 (flapping), swoop 6 (windup 2,
                     dive 2, recover 2)
- spitter    32x28 : Cinder Heights lava slug in a basalt mound. Base on row 25.
                     idle 4, spit 5 (windup 2, spit 2, recover 1), burst 5 (windup 2, erupt 2, recover 1)
"""
import math

from palette import (BAT, BAT_SHADE, BAT_WING, BASALT, BASALT_DARK, BASALT_LIGHT, BEETLE, BEETLE_SHADE,
                     CLEAR, DANGER, EMBER, EYE_SHINE, HORN, LAVA, LAVA_DARK, LAVA_LIGHT, OUTLINE, SHELL,
                     SHELL_DARK, SHELL_LIGHT, SMOKE, SPARK, WINDOW_GLOW, MOSS, GRASS_LIGHT)
from pixel import Canvas


# =====================================================================  SHELLBACK

def shellback(p):
    c = Canvas(40, 28)
    foot = 24
    by = p.get("by", 0)
    lean = p.get("lean", 0)              # + = head down / forward
    legs = p.get("legs", (0, 0, 0))      # foot x offsets
    lift = p.get("lift", (0, 0, 0))
    cx, cy = 17 - lean // 2, 15 + by

    far = Canvas(40, 28)                 # far legs (darker), behind the shell
    for i, lx in enumerate((10, 18, 26)):
        far.line(lx + 2, cy + 3, lx + 1 + legs[(i + 1) % 3], foot - lift[(i + 1) % 3], BEETLE_SHADE, 2)
    far.outline(OUTLINE)
    c.composite(far)

    # head with a stubby horn
    hx, hy = cx + 13 + lean, cy + 3 + lean // 2
    c.ellipse(hx, hy, 4.5, 3.5, BEETLE_SHADE)
    c.ellipse(hx + 0.5, hy - 0.5, 4, 3, BEETLE)
    c.poly([(hx + 2, hy - 2), (hx + 8, hy - 6 + lean), (hx + 4, hy + 1)], HORN)
    c.set(hx + 2, hy - 1, WINDOW_GLOW)                       # little amber eye
    c.line(hx + 3, hy + 2, hx + 5, hy + 3, BEETLE_SHADE)     # mandible

    # the dome shell
    c.ellipse(cx, cy, 13, 8.5, SHELL_DARK)
    c.ellipse(cx, cy - 0.5, 12.5, 7.8, SHELL)
    m = Canvas(40, 28)
    m.ellipse(cx, cy - 0.5, 12.5, 7.8, SHELL)
    c.ellipse(cx - 3, cy - 4, 7, 3, SHELL_LIGHT, mask=m)      # sheen
    for k in (-6, 0, 6):                                      # plate ridges
        c.line(cx + k, cy - 7 + abs(k) // 3, cx + k + 1, cy + 6, SHELL_DARK)
    for i in range(6):                                        # moss tufts on top
        x = cx - 8 + i * 3
        c.set(x, cy - 7 + abs(i - 2.5) // 2, MOSS)
        c.set(x + 1, cy - 8 + abs(i - 2.5) // 2, GRASS_LIGHT)
    c.rect(cx - 12, cy + 6, cx + 12, cy + 7, BEETLE_SHADE)   # rim / underbelly
    c.outline(OUTLINE)

    near = Canvas(40, 28)
    for i, lx in enumerate((8, 16, 24)):
        near.line(lx + 2, cy + 6, lx + legs[i], foot - lift[i], BEETLE, 2)
        near.set(lx + legs[i] + 1, foot - lift[i], BEETLE_SHADE)
    near.outline(OUTLINE)
    c.composite(near)
    if p.get("dust"):
        for i in range(4):
            c.set(3 + i * 2, foot - (i % 2), SMOKE)
    return c


def shellback_flipped(v):
    c = Canvas(40, 28)
    cy = 17
    c.ellipse(19, cy, 13, 7, SHELL_DARK)                      # shell, now on the ground
    c.ellipse(19, cy + 0.5, 12.5, 6.3, SHELL)
    c.rect(7, cy - 7, 31, cy - 5, BEETLE)                     # exposed belly on top
    c.ellipse(19, cy - 6, 12, 2.5, BEETLE)
    c.ellipse(32, cy - 2, 4, 3, BEETLE)                       # head, upside down
    c.set(33, cy - 1, WINDOW_GLOW)
    c.outline(OUTLINE)
    legs = Canvas(40, 28)
    for i, lx in enumerate((11, 18, 25)):                     # legs flailing in the air
        wob = (2 if (i + v) % 2 else -2)
        legs.line(lx, cy - 7, lx + wob, cy - 13, BEETLE, 2)
    legs.outline(OUTLINE)
    c.composite(legs)
    for i in range(3):                                        # dizzy stars
        a = v * 1.2 + i * 2.1
        c.set(19 + int(6 * math.cos(a)), 3 + int(2 * math.sin(a)), SPARK)
    return c


SHELL_IDLE = [dict(by=0), dict(by=1)]
SHELL_WALK = [dict(legs=(-2, 2, -2), lift=(1, 0, 1)), dict(legs=(0, 0, 0)),
              dict(legs=(2, -2, 2), lift=(0, 1, 0)), dict(legs=(0, 0, 0), by=1)]
SHELL_RAM = [dict(lean=2, by=1, legs=(-3, -3, -3)), dict(lean=4, by=1, legs=(-4, -4, -4)),   # windup
             dict(lean=3, legs=(3, -3, 3), lift=(1, 0, 1), dust=True),
             dict(lean=3, legs=(-3, 3, -3), lift=(0, 1, 0), dust=True),                     # charge
             dict(lean=0, legs=(0, 0, 0))]                                                  # recover


def build_shellback():
    return {"idle": [shellback(p) for p in SHELL_IDLE],
            "walk": [shellback(p) for p in SHELL_WALK],
            "ram": [shellback(p) for p in SHELL_RAM],
            "flipped": [shellback_flipped(v) for v in range(2)]}


# =====================================================================  CAVE BAT

def _bat_wing(c, ox, oy, side, up, spread):
    """One membrane wing: `up` raises the tip, `spread` widens it."""
    tip = (ox + side * (6 + spread), oy - up)
    mid = (ox + side * (4 + spread // 2), oy + 3 - up // 2)
    c.poly([(ox, oy - 1), tip, (tip[0] - side, tip[1] + 3), mid, (ox + side * 2, oy + 3)], BAT_WING)
    c.line(ox, oy - 1, tip[0], tip[1], BAT_SHADE)


def bat(p):
    c = Canvas(24, 20)
    cx, cy = 12, 10 + p.get("by", 0)
    up, spread = p.get("up", 2), p.get("spread", 2)
    _bat_wing(c, cx - 2, cy, -1, up, spread)
    _bat_wing(c, cx + 2, cy, 1, up, spread)
    c.ellipse(cx, cy + 0.5, 3.5, 4, BAT_SHADE)
    c.ellipse(cx, cy, 3, 3.5, BAT)
    c.poly([(cx - 3, cy - 2), (cx - 2, cy - 6), (cx - 1, cy - 2)], BAT)   # ears
    c.poly([(cx + 1, cy - 2), (cx + 2, cy - 6), (cx + 3, cy - 2)], BAT)
    c.set(cx + 1, cy - 1, DANGER if p.get("angry") else WINDOW_GLOW)     # eyes
    c.set(cx + 3, cy - 1, DANGER if p.get("angry") else WINDOW_GLOW)
    if p.get("mouth"):
        c.set(cx + 2, cy + 2, EYE_SHINE)
    c.outline(OUTLINE)
    return c


def bat_roost(v):
    c = Canvas(24, 20)
    cx = 12
    c.line(cx - 1, 0, cx - 1, 2, BAT_SHADE)                   # feet gripping the ceiling
    c.line(cx + 1, 0, cx + 1, 2, BAT_SHADE)
    c.ellipse(cx, 8 + v * 0.5, 4, 6, BAT_WING)                # wrapped in its wings
    c.ellipse(cx, 8 + v * 0.5, 2.5, 5, BAT)
    c.poly([(cx - 3, 13), (cx - 2, 17), (cx - 1, 13)], BAT)   # ears point down
    c.poly([(cx + 1, 13), (cx + 2, 17), (cx + 3, 13)], BAT)
    c.set(cx - 1, 12, WINDOW_GLOW if v else BAT_SHADE)        # one sleepy eye opening
    c.outline(OUTLINE)
    return c


BAT_FLY = [dict(up=5, spread=2), dict(up=2, spread=3, by=1), dict(up=-2, spread=2, by=1), dict(up=1, spread=3)]
BAT_SWOOP = [dict(up=6, spread=1, angry=True), dict(up=7, spread=0, angry=True, mouth=True),   # windup
             dict(up=-3, spread=-2, angry=True, mouth=True), dict(up=-4, spread=-3, angry=True, mouth=True),
             dict(up=3, spread=3), dict(up=1, spread=2)]


def build_bat():
    return {"roost": [bat_roost(v) for v in range(2)],
            "idle": [bat(p) for p in BAT_FLY],
            "swoop": [bat(p) for p in BAT_SWOOP]}


# =====================================================================  CINDER SPITTER

def spitter(p):
    c = Canvas(32, 28)
    base = 25
    glow = p.get("glow", 0)               # 0..3: how hot the core is
    rise = p.get("rise", 0)               # slug head up out of the mound
    mouth = p.get("mouth", 0)
    swell = p.get("swell", 0)
    # the basalt mound
    c.poly([(3, base), (8, 14 - swell), (15, 10 - swell), (22, 12 - swell), (29, base)], BASALT)
    c.poly([(5, base), (9, 16 - swell), (14, 13 - swell), (11, base)], BASALT_LIGHT)
    c.rect(3, base - 1, 29, base, BASALT_DARK)
    # glowing cracks
    hot = [LAVA_DARK, LAVA, LAVA_LIGHT, SPARK][min(3, glow)]
    for (x0, y0, x1, y1) in ((10, 22, 13, 16), (13, 16, 12, 12), (20, 23, 22, 17), (22, 17, 24, 15)):
        c.line(x0, y0 + swell // 2, x1, y1 - swell // 2, hot)
    # the slug: a molten head peeking from the top, facing right
    hx, hy = 19, 9 - rise - swell
    c.ellipse(hx, hy + 2, 5, 3.5, LAVA_DARK)
    c.ellipse(hx + 0.5, hy + 1.5, 4.5, 3, LAVA)
    c.ellipse(hx - 1, hy + 0.5, 2.5, 1.2, LAVA_LIGHT)
    c.set(hx + 2, hy, OUTLINE)            # eye
    if mouth:
        c.rect(hx + 3, hy + 2, hx + 5, hy + 2 + mouth, SPARK)
    c.outline(OUTLINE)
    if p.get("erupt"):
        e = p["erupt"]
        for i in range(9):
            a = math.pi * (0.1 + 0.8 * i / 8)
            r = 6 + e * 3
            c.line(16, 12, 16 + int(r * math.cos(a)) * (1 if i % 2 else -1), 12 - int(r * math.sin(a)), EMBER)
            c.set(16 + int((r + 2) * math.cos(a)) * (1 if i % 2 else -1), 12 - int((r + 2) * math.sin(a)), LAVA_LIGHT)
    return c


SPIT_IDLE = [dict(glow=0), dict(glow=1), dict(glow=1, rise=1), dict(glow=0, rise=1)]
SPIT_SPIT = [dict(glow=1, rise=2, swell=1), dict(glow=2, rise=3, swell=2),    # windup: swell
             dict(glow=3, rise=2, mouth=2), dict(glow=2, rise=1, mouth=1),     # spit
             dict(glow=1)]                                                     # recover
SPIT_BURST = [dict(glow=2, swell=2), dict(glow=3, swell=3),
              dict(glow=3, rise=3, erupt=1), dict(glow=3, rise=2, erupt=2),
              dict(glow=1)]


def build_spitter():
    return {"idle": [spitter(p) for p in SPIT_IDLE],
            "spit": [spitter(p) for p in SPIT_SPIT],
            "burst": [spitter(p) for p in SPIT_BURST]}
