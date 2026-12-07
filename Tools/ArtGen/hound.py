"""Hunting hound: the hunters' dog (Phase 4 reskin of the old box PatrolEnemy).

Frame: 48x32 px, 32 PPU, pivot at the centre. Paws rest on row 27, so the collider's bottom edge
is 12 px (0.375 units) below the pivot. Faces RIGHT.

Design: lean brown hunting dog, floppy ear, leather collar with a brass tag, upright tail.
Lunge sheet = windup (crouch, snarl) -> leap (stretched, airborne) -> land/skid.
"""
from palette import (BELT, BUCKLE, DANGER_DARK, EYE, EYE_SHINE, HOUND, HOUND_LIGHT, HOUND_SHADE,
                     OUTLINE)
from pixel import Canvas

W, H = 48, 32
FOOT = 27


def draw(p):
    c = Canvas(W, H)
    crouch = p.get("crouch", 0)      # body lowered (wind-up)
    lift = p.get("lift", 0)          # whole dog airborne
    stretch = p.get("stretch", 0)    # body length added (leap)
    tail = p.get("tail", 0)
    head_dy = p.get("head", 0)
    by = p.get("by", 0) + crouch - lift
    y = 18 + by                      # body centre row
    hip, sho = 16 - stretch // 2, 29 + (stretch + 1) // 2
    # legs: (dx of the paw from its hip/shoulder, paw lift) for far-back, far-front, near-back, near-front
    legs = p.get("legs", ((0, 0), (0, 0), (0, 0), (0, 0)))

    def leg(canvas, x, dx, plift, col):
        fy = FOOT - plift - lift
        canvas.line(x, y + 2, x + dx, fy - 1, col, 2)
        canvas.rect(x + dx, fy - 1, x + dx + 2, fy, col)

    leg(c, hip - 1, *legs[0], HOUND_SHADE)
    leg(c, sho - 1, *legs[1], HOUND_SHADE)

    # tail: up and back
    c.line(hip - 2, y - 2, hip - 5, y - 5 - tail, HOUND_SHADE, 2)
    c.set(hip - 6, y - 7 - tail, HOUND_LIGHT)

    # body
    cx, rx = (hip + sho) / 2, (sho - hip) / 2 + 3
    c.ellipse(cx, y + 0.5, rx, 4.5, HOUND_SHADE)
    c.ellipse(cx + 0.5, y, rx - 0.5, 4, HOUND)
    mask = Canvas(W, H)
    mask.ellipse(cx + 0.5, y, rx - 0.5, 4, HOUND)
    c.ellipse(cx + 2, y + 3.5, rx - 3, 2, HOUND_LIGHT, mask=mask)   # pale belly
    c.line(hip + 1, y - 3, sho - 2, y - 3, HOUND_LIGHT)              # back highlight

    # neck + head
    hx, hy = sho + 4, y - 5 + head_dy - crouch
    c.line(sho - 1, y - 1, hx - 1, hy + 1, HOUND, 4)
    c.ellipse(hx, hy, 4, 3.5, HOUND_SHADE)
    c.ellipse(hx + 0.5, hy - 0.5, 3.5, 3, HOUND)
    c.rect(hx + 2, hy - 1, hx + 8, hy + 1, HOUND)                    # snout
    c.rect(hx + 3, hy + 1, hx + 7, hy + 1, HOUND_SHADE)
    c.set(hx + 8, hy - 1, OUTLINE)                                   # nose
    if p.get("mouth"):
        c.rect(hx + 3, hy + 2, hx + 7, hy + 3, DANGER_DARK)          # open jaw
        c.set(hx + 4, hy + 2, EYE_SHINE)                             # fangs
        c.set(hx + 7, hy + 2, EYE_SHINE)
        c.rect(hx + 3, hy + 4, hx + 7, hy + 4, HOUND_SHADE)          # lower jaw
    c.set(hx + 2, hy - 2, EYE)                                       # eye
    c.line(hx + 1, hy - 3, hx + 3, hy - 3, HOUND_SHADE)              # brow (stern)
    c.poly([(hx - 3, hy - 3), (hx + 1, hy - 4), (hx - 3, hy + 3)], HOUND_SHADE)   # floppy ear
    # collar
    c.line(sho, y - 4, sho + 2, y + 1, BELT, 2)
    c.set(sho + 2, y + 2, BUCKLE)

    c.outline(OUTLINE)

    near = Canvas(W, H)
    leg(near, hip + 1, *legs[2], HOUND)
    leg(near, sho + 1, *legs[3], HOUND)
    near.outline(OUTLINE)
    c.composite(near)
    return c


IDLE = [
    dict(tail=0, legs=((0, 0), (0, 0), (0, 0), (0, 0))),
    dict(tail=1, mouth=True),
    dict(tail=2, by=1),
    dict(tail=1, by=1, mouth=True),
]

RUN = [   # gallop
    dict(by=-1, tail=2, legs=((-4, 1), (4, 0), (-2, 0), (5, 2))),
    dict(by=0, tail=1, legs=((-1, 0), (1, 2), (1, 2), (-1, 0))),
    dict(by=-1, tail=2, legs=((3, 2), (-3, 1), (4, 1), (-4, 0))),
    dict(by=0, tail=3, legs=((0, 0), (0, 0), (-2, 0), (2, 0))),
]

LUNGE = [
    dict(crouch=2, head=1, tail=3, legs=((-2, 0), (2, 0), (-2, 0), (2, 0))),                  # 0 wind-up
    dict(crouch=3, head=1, tail=4, mouth=True, legs=((-3, 0), (3, 0), (-3, 0), (3, 0))),      # 1 coiled, snarl
    dict(lift=3, stretch=6, head=-1, tail=1, mouth=True,
         legs=((-6, 3), (6, 4), (-5, 3), (7, 4))),                                            # 2 leap
    dict(lift=2, stretch=6, head=0, tail=1, mouth=True,
         legs=((-5, 2), (6, 2), (-4, 2), (7, 2))),                                            # 3 leap
    dict(crouch=1, stretch=2, tail=2, legs=((-4, 0), (4, 0), (-3, 0), (5, 0))),               # 4 land, skid
    dict(by=0, tail=1),                                                                       # 5 recover
]

ANIMATIONS = {"idle": IDLE, "run": RUN, "lunge": LUNGE}


def build():
    return {name: [draw(p) for p in poses] for name, poses in ANIMATIONS.items()}
