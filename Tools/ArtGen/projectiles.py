"""Projectiles and the net trap overlay (Phase 4).

- proj_net     24x24 : the trapper's thrown net, unfolding in flight (3 frames, played once)
- proj_pellet  8x8   : blunderbuss pellet, glowing (2 frames, looped)
- proj_net_trap 32x32: net draped over a caught target (Mira or the dragon), shimmering (2 frames).
                       Bottom edge = frame bottom, so it is placed with its pivot 0.5 units above the feet.
"""
from palette import EMBER, EYE_SHINE, METAL, OUTLINE, ROPE, ROPE_SHADE, SPARK
from pixel import Canvas


def net_flying():
    frames = []
    for spread in (3, 7, 10):
        c = Canvas(24, 24)
        cx = cy = 11.5
        # rope grid inside a circle of radius `spread`
        for k in range(-spread, spread + 1, 4):
            c.line(cx + k, cy - spread, cx + k, cy + spread, ROPE)
            c.line(cx - spread, cy + k, cx + spread, cy + k, ROPE_SHADE)
        mask = Canvas(24, 24)
        mask.ellipse(cx + 0.5, cy + 0.5, spread + 0.5, spread + 0.5, ROPE)
        for y in range(24):
            for x in range(24):
                if not mask.get(x, y)[3]:
                    c.set(x, y, (0, 0, 0, 0))
        weights = Canvas(24, 24)
        for dx, dy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):    # weights on the corners
            weights.rect(cx + dx * spread * 0.7 - 0.5, cy + dy * spread * 0.7 - 0.5,
                         cx + dx * spread * 0.7 + 0.5, cy + dy * spread * 0.7 + 0.5, METAL)
        weights.outline(OUTLINE)
        c.composite(weights)
        frames.append(c)
    return frames


def pellet():
    frames = []
    for r in (2.5, 3):
        c = Canvas(8, 8)
        c.ellipse(4, 4, r, r, EMBER)
        c.ellipse(4, 4, r - 1.2, r - 1.2, SPARK)
        c.set(3, 3, EYE_SHINE)
        frames.append(c)
    return frames


def net_trap():
    frames = []
    for shift in (0, 1):
        c = Canvas(32, 32)
        # dome of rope: verticals bend outward toward the bottom, horizontals follow the dome
        for i, x in enumerate(range(6, 27, 5)):
            top = 8 + abs(x - 16) // 2
            c.line(x, top, x + (x - 16) // 3, 31, ROPE if (i + shift) % 2 else ROPE_SHADE)
        for y in range(13 + shift, 32, 5):
            half = 6 + (y - 8) * 0.45
            c.line(16 - half, y, 16 + half, y, ROPE)
        top = Canvas(32, 32)
        top.ellipse(16, 9, 5, 2, ROPE_SHADE)                  # gathered top
        top.rect(15, 5, 16, 8, ROPE)                          # knot
        for x in (5, 16, 27):                                 # weights on the hem
            top.rect(x - 1, 30, x, 31, METAL)
        top.outline(OUTLINE)
        c.composite(top)
        frames.append(c)
    return frames


ANIMATIONS = {"net": net_flying(), "pellet": pellet(), "net_trap": net_trap()}


def build():
    return ANIMATIONS
