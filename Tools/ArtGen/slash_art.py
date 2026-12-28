"""5.6: Mira's sword slashes: crescent arcs that show exactly how far each combo swing reaches.

    slash_1   56x40, 4 frames  first swing: from high in front, down and forward
    slash_2   56x40, 4 frames  second swing: from low, up and forward (the mirror)
    slash_3   72x48, 5 frames  the finisher: a wide double arc

Drawn facing RIGHT with the sprite centre on the hitbox centre (PlayerFx.Slash places and flips it).
Core SPARK, body ROBE_LIGHT/GOLD, trailing EMBER that thins out: the sword leaves a warm smear.
"""
import math

from palette import EMBER, GOLD, LAVA, ROBE_LIGHT, SPARK
from pixel import Canvas


def A(c, a):
    return (c[0], c[1], c[2], max(0, min(255, int(a))))


def arc(c, cx, cy, r_in, r_out, a0, a1, head, tail, fade=1.0, flip=False, squash=0.45):
    """Crescent between radii r_in..r_out, swept from angle a0 to a1 (degrees, 0 = forward, + = up).
    `head`..`tail` (0..1 along the sweep) is the visible part; it is thickest and brightest at the head.
    `squash` flattens it vertically: a sword sweep seen from the side is an ellipse, not a circle."""
    for y in range(c.h):
        for x in range(c.w):
            dx, dy = x + 0.5 - cx, cy - (y + 0.5)
            if flip:
                dy = -dy
            dy /= squash
            r = math.hypot(dx, dy)
            ang = math.degrees(math.atan2(dy, dx))
            t = (ang - a0) / (a1 - a0)                      # 0 at the start of the sweep, 1 at its end
            if t < tail or t > head:
                continue
            k = (t - tail) / max(0.001, head - tail)        # 0 at the tail, 1 at the head
            thick = r_in + (r_out - r_in) * (1 - (0.25 + 0.75 * k))   # thin tail, full head
            if r < thick or r > r_out:
                continue
            edge = (r - thick) / max(0.5, r_out - thick)    # 0 inner edge, 1 outer edge
            if edge > 0.78 and k > 0.55:
                col = SPARK
            elif edge > 0.45:
                col = ROBE_LIGHT if k > 0.4 else GOLD
            else:
                col = EMBER if k > 0.25 else LAVA
            alpha = 255 * fade * (0.45 + 0.55 * k)
            if k < 0.12 and (x + y) % 2:                     # dithered wisp at the tail
                continue
            c.set(x, y, A(col, alpha))


def swing(w, h, cx, cy, r_in, r_out, a0, a1, flip, frames):
    out = []
    for head, tail, fade in frames:
        c = Canvas(w, h)
        arc(c, cx, cy, r_in, r_out, a0, a1, head, tail, fade, flip)
        out.append(c)
    return out


SWEEP = [(0.55, 0.0, 1.0), (1.0, 0.12, 1.0), (1.0, 0.5, 0.85), (1.0, 0.82, 0.5)]


def build():
    s1 = swing(56, 40, 4, 22, 34, 48, 80, -70, False, SWEEP)
    s2 = swing(56, 40, 4, 18, 34, 48, 80, -70, True, SWEEP)
    heavy = []
    for head, tail, fade in [(0.45, 0.0, 1.0), (0.9, 0.1, 1.0), (1.0, 0.4, 1.0), (1.0, 0.7, 0.75), (1.0, 0.9, 0.4)]:
        c = Canvas(72, 48)
        arc(c, 4, 24, 46, 64, 85, -85, head, tail, fade, squash=0.36)                 # the big outer arc
        arc(c, 4, 24, 30, 42, 75, -75, min(1.0, head + 0.1), tail, fade * 0.7, squash=0.4)  # a second, inner one
        heavy.append(c)
    return {"1": s1, "2": s2, "3": heavy}
