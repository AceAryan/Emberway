"""Grown dragon stages (Phase 6). Same frame contract as dragon.py: 32x32, pivot at the centre,
feet on row 23 when standing, faces RIGHT.

- Stage 2 "hop"     : longer legs, bigger folded wings, longer horns. Moves in hops.
- Stage 3 "flutter" : wings spread and flapping, legs tucked, hovers (feet never touch the ground).
"""
from palette import (BELLY, BELLY_SHADE, DRAGON, DRAGON_LIGHT, DRAGON_SHADE, EMBER, EYE, EYE_SHINE,
                     HORN, OUTLINE, SPARK, WING)
from pixel import Canvas

W, H = 32, 32
FOOT = 23


def _head(c, hx, hy, eye, blink, horn_len):
    c.ellipse(hx - 0.5, hy + 0.5, 5.5, 5, DRAGON_SHADE)
    c.ellipse(hx, hy, 5, 4.5, DRAGON)
    c.ellipse(hx + 4.5, hy + 2, 3, 2, DRAGON)             # snout (a bit longer than the baby's)
    c.ellipse(hx - 1, hy - 1.5, 2.5, 1.5, DRAGON_LIGHT)
    c.set(hx + 6, hy + 1, DRAGON_SHADE)                   # nostril
    c.line(hx + 2, hy + 3, hx + 6, hy + 3, DRAGON_SHADE)  # mouth
    c.set(hx - 1, hy + 2, BELLY)
    # two horns sweeping back
    for bx in (hx - 3, hx):                                 # solid little cones, no 1-px diagonals
        c.poly([(bx - 0.5, hy - 3), (bx + 2.5, hy - 3), (bx - horn_len * 0.6, hy - 3 - horn_len)], HORN)
    if eye == "happy":
        c.set(hx, hy, EYE); c.set(hx + 1, hy - 1, EYE); c.set(hx + 2, hy, EYE)
    elif blink:
        c.line(hx, hy, hx + 2, hy, EYE)
    else:
        c.rect(hx, hy - 2, hx + 2, hy + 1, EYE)
        c.set(hx, hy - 2, EYE_SHINE); c.set(hx + 1, hy - 2, EYE_SHINE); c.set(hx, hy - 1, EYE_SHINE)


def _body(c, cx, cy, rx, ry):
    c.ellipse(cx - 0.5, cy + 0.5, rx + 0.5, ry + 0.5, DRAGON_SHADE)
    c.ellipse(cx, cy, rx, ry, DRAGON)
    mask = Canvas(W, H)
    mask.ellipse(cx, cy, rx, ry, DRAGON)
    c.ellipse(cx + 1.5, cy + 2, rx * 0.6, ry * 0.7, BELLY, mask=mask)
    for x in range(int(cx - 1), int(cx + 4), 2):
        c.set(x, cy + 1, BELLY_SHADE)
    c.line(cx - 1, cy + ry, cx + 3, cy + ry, BELLY_SHADE)


def _tail(c, x0, y0, sway, spade=True):
    c.line(x0, y0, x0 - 5, y0 - 1, DRAGON_SHADE, 2)
    c.line(x0 - 5, y0 - 1, x0 - 8, y0 - 4 - sway, DRAGON_SHADE, 2)
    tx, ty = x0 - 9, y0 - 6 - sway
    if spade:
        c.rect(tx, ty, tx + 1, ty + 1, DRAGON)
        c.set(tx - 1, ty + 1, DRAGON)
        c.set(tx + 1, ty - 1, DRAGON)


def draw_hop(p):
    c = Canvas(W, H)
    by = p.get("by", 0)               # whole body offset (negative = up, jumping)
    crouch = p.get("crouch", 0)       # legs squashed by this many px
    tuck = p.get("tuck", 0)           # legs tucked in the air
    wing = p.get("wing", 0)
    eye, blink = p.get("eye"), p.get("blink", False)
    tail = p.get("tail", 0)
    leg_h = 5 - crouch - tuck
    body_y = FOOT - leg_h - 4 + by

    def leg(x, col):
        top = body_y + 2
        c.rect(x, top, x + 1, top + leg_h + 1, col)
        c.line(x, top + leg_h + 1, x + 2, top + leg_h + 1, col)

    leg(11, DRAGON_SHADE)
    leg(17, DRAGON_SHADE)
    _tail(c, 10, body_y + 1, tail)
    _body(c, 14, body_y - 1, 6.5, 4.5)
    # wings: bigger, folded up on the back; raised = half open
    if wing:
        c.poly([(8, body_y - 11), (16, body_y - 5), (12, body_y - 1)], WING)
        c.poly([(8, body_y - 11), (11, body_y - 8), (9, body_y - 4)], DRAGON_LIGHT)
        c.line(12, body_y - 2, 8, body_y - 11, DRAGON_SHADE)
        c.line(8, body_y - 11, 16, body_y - 5, DRAGON_SHADE)
    else:
        c.poly([(6, body_y - 7), (16, body_y - 4), (12, body_y)], WING)
        c.line(12, body_y - 1, 6, body_y - 7, DRAGON_SHADE)
        c.line(6, body_y - 7, 16, body_y - 4, DRAGON_SHADE)
    _head(c, 21, body_y - 7, eye, blink, 4)
    c.outline(OUTLINE)
    near = Canvas(W, H)
    for x in (12, 18):
        top = body_y + 2
        near.rect(x, top, x + 1, top + leg_h + 1, DRAGON)
        near.line(x, top + leg_h + 1, x + 2, top + leg_h + 1, DRAGON)
        near.set(x, top, DRAGON_LIGHT)
    near.outline(OUTLINE)
    c.composite(near)
    return c


WING_TIPS = {   # (leading bone tip, trailing bone tip) per flap pose, relative to body_y
    0: ((8, -14), (1, -6)),      # up
    1: ((1, -8), (2, 0)),        # level
    2: ((5, 8), (12, 9)),        # down
}


def _wing(c, root, flap, fill, bone, dx=0, dy=0):
    """Bat-like membrane: two finger bones from the shoulder, scalloped edge between them."""
    rx, ry = root
    by = ry + 3
    (ax, ay), (bx, by2) = WING_TIPS[flap]
    a = (ax + dx, by + ay + dy)
    b = (bx + dx, by + by2 + dy)
    mid = ((a[0] + b[0]) / 2 + 2, (a[1] + b[1]) / 2 + 1)
    c.poly([root, a, mid, b, (rx + 2, ry + 3)], fill)
    if fill != bone:
        c.poly([root, a, ((root[0] + a[0]) / 2 + 1, (root[1] + a[1]) / 2 + 1)], DRAGON_LIGHT)
    c.line(root[0], root[1], a[0], a[1], bone)
    c.line(root[0], root[1], b[0], b[1], bone)


def draw_flutter(p):
    c = Canvas(W, H)
    by = p.get("by", 0)
    flap = p.get("flap", 0)           # 0 up, 1 mid, 2 down
    eye, blink = p.get("eye"), p.get("blink", False)
    tilt = p.get("tilt", 0)           # 1 = leaning forward (flying fast)
    body_y = 15 + by
    hx = 21 + tilt

    _tail(c, 10, body_y + 2, p.get("tail", 0) - 2)
    # far wing (behind the body, darker): same shape as the near one, offset back and up
    _wing(c, (13, body_y - 3), flap, DRAGON_SHADE, DRAGON_SHADE, dx=-2, dy=-1)
    _body(c, 14, body_y, 6.5, 4.5)
    c.rect(12, body_y + 4, 13, body_y + 6, DRAGON_SHADE)      # tucked legs
    c.rect(17, body_y + 4, 18, body_y + 6, DRAGON)
    _head(c, hx, body_y - 6, eye, blink, 5)
    _wing(c, (15, body_y - 3), flap, WING, DRAGON_SHADE)
    c.outline(OUTLINE)
    if p.get("glow"):
        c.set(hx + 7, body_y - 4, EMBER)
        c.set(hx + 8, body_y - 5, SPARK)
    return c


HOP_IDLE = [dict(), dict(tail=1), dict(wing=1, tail=1), dict(blink=True)]
HOP_MOVE = [   # one hop: crouch, launch, airborne, land
    dict(crouch=2), dict(by=-3, tuck=1, wing=1, tail=1), dict(by=-5, tuck=2, wing=1, tail=2),
    dict(by=-3, tuck=1, tail=1), dict(crouch=1),
]
HOP_CHEER = [dict(crouch=1, eye="happy"), dict(by=-3, tuck=2, wing=1, eye="happy", tail=2),
             dict(by=-4, tuck=2, wing=1, eye="happy", tail=3), dict(eye="happy")]

FLY_IDLE = [dict(flap=0), dict(flap=1, by=1), dict(flap=2, by=1), dict(flap=1, blink=True)]
FLY_MOVE = [dict(flap=0, tilt=1), dict(flap=1, tilt=1, by=1), dict(flap=2, tilt=1, by=1), dict(flap=1, tilt=1)]
FLY_CHEER = [dict(flap=0, eye="happy", by=-1, glow=True), dict(flap=2, eye="happy", by=-3, glow=True),
             dict(flap=0, eye="happy", by=-4, glow=True), dict(flap=2, eye="happy", by=-1)]


def build_hop():
    return {"idle": [draw_hop(p) for p in HOP_IDLE], "walk": [draw_hop(p) for p in HOP_MOVE],
            "cheer": [draw_hop(p) for p in HOP_CHEER]}


def build_flutter():
    return {"idle": [draw_flutter(p) for p in FLY_IDLE], "walk": [draw_flutter(p) for p in FLY_MOVE],
            "cheer": [draw_flutter(p) for p in FLY_CHEER]}
