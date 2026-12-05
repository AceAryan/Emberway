"""Combat effects: procedural spark/burst sheets (32x32 frames, played by OneShotEffect in code).

- fx_parry_perfect   : big white-gold star burst with an expanding ring (5 frames)
- fx_parry_imperfect : small orange burst (4 frames)
- fx_posture_break   : white ring + teal shards flying out (5 frames)
"""
import math

from palette import EMBER, HAIR_TIP, OUTLINE, SPARK, EYE_SHINE, WING
from pixel import Canvas

W = H = 32
C = 15.5   # centre


def ring(c, radius, color, thickness=1.0):
    for y in range(H):
        for x in range(W):
            d = math.hypot(x + 0.5 - C - 0.5, y + 0.5 - C - 0.5)
            if abs(d - radius) <= thickness * 0.5:
                c.set(x, y, color)


def rays(c, count, r0, r1, color, rotation=0.0):
    for i in range(count):
        a = rotation + i * 2 * math.pi / count
        c.line(C + math.cos(a) * r0, C + math.sin(a) * r0, C + math.cos(a) * r1, C + math.sin(a) * r1, color)


def perfect():
    frames = []
    for i, (r_in, r_out, ring_r) in enumerate(((1, 5, 0), (2, 9, 5), (4, 12, 8), (7, 14, 11), (10, 15, 13))):
        c = Canvas(W, H)
        if i < 3:
            c.ellipse(C + 0.5, C + 0.5, 3 - i, 3 - i, EYE_SHINE)   # hot core
        rays(c, 8, r_in, r_out, SPARK if i < 3 else EMBER, rotation=math.pi / 8)
        rays(c, 4, r_in, r_out + 1, EYE_SHINE if i < 2 else SPARK)
        if ring_r:
            ring(c, ring_r, SPARK if i < 3 else EMBER, 1.0)
        frames.append(c)
    return frames


def imperfect():
    frames = []
    for i, (r_in, r_out) in enumerate(((0, 4), (1, 7), (3, 9), (6, 10))):
        c = Canvas(W, H)
        if i == 0:
            c.ellipse(C + 0.5, C + 0.5, 2, 2, SPARK)
        rays(c, 6, r_in, r_out, EMBER if i < 2 else WING, rotation=0.3)
        frames.append(c)
    return frames


def posture_break():
    frames = []
    for i in range(5):
        c = Canvas(W, H)
        ring(c, 3 + i * 3, EYE_SHINE if i < 2 else SPARK, 1.4 - i * 0.2)
        # shards: short teal dashes flying outward, rotating slightly per frame
        for k in range(7):
            a = k * 2 * math.pi / 7 + i * 0.15
            r0, r1 = 4 + i * 2.5, 6 + i * 2.5
            c.line(C + math.cos(a) * r0, C + math.sin(a) * r0, C + math.cos(a) * r1, C + math.sin(a) * r1, HAIR_TIP)
        if i < 2:
            c.outline(OUTLINE)
        frames.append(c)
    return frames


ANIMATIONS = {"parry_perfect": perfect(), "parry_imperfect": imperfect(), "posture_break": posture_break()}


def build():
    return ANIMATIONS
