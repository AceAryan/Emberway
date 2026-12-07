"""Combat effects: procedural spark/burst sheets (32x32 frames, played by OneShotEffect in code).

- fx_parry_perfect   : big white-gold star burst with an expanding ring (5 frames)
- fx_parry_imperfect : small orange burst (4 frames)
- fx_posture_break   : white ring + teal shards flying out (5 frames)

Phase 4 (own frame sizes):
- fx_telegraph_parry  16x16 : gold glint above an enemy = "this attack can be PARRIED" (4 frames)
- fx_telegraph_danger 16x16 : red glint = UNBLOCKABLE, dodge it (4 frames)
- fx_alert          16x16 : "!" popping up when an enemy notices Mira (5 frames)
- fx_poof             32x32 : smoke puff (teleport, enemy defeated, projectile fizzle) (5 frames)
- fx_sparkle          16x16 : little stars over the dragon when it cheers (4 frames)
- fx_blast            64x32 : blunderbuss point-blank cone, muzzle on the LEFT edge (4 frames)
"""
import math

from palette import (DANGER, DANGER_DARK, EMBER, EYE_SHINE, HAIR_TIP, OUTLINE, SMOKE, SPARK,
                     WING)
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


def glint(core, ray, edge):
    """4-point star that pops in and fades: the attack 'tell' shown over an enemy's head."""
    frames = []
    for r, w in ((2, 0), (5, 1), (7, 1), (4, 0)):
        c = Canvas(16, 16)
        c.line(7.5 - r, 7.5, 7.5 + r, 7.5, ray)
        c.line(7.5, 7.5 - r, 7.5, 7.5 + r, ray)
        if w:
            c.rect(6.5, 6.5, 8.5, 8.5, core)
            for d in (-1, 1):
                c.set(7.5 + d * 2, 7.5 + d * 2, edge)
                c.set(7.5 + d * 2, 7.5 - d * 2, edge)
        else:
            c.set(7.5, 7.5, core)
        c.outline(OUTLINE)
        frames.append(c)
    return frames


def poof():
    frames = []
    for i in range(5):
        c = Canvas(32, 32)
        r = 3 + i * 2.2
        for k in range(6):
            a = k * math.pi / 3 + i * 0.2
            px, py = 16 + math.cos(a) * r, 16 + math.sin(a) * r * 0.8
            size = max(1.0, 4 - i * 0.7)
            c.ellipse(px, py, size, size, SMOKE if i < 3 else (207, 200, 189, 160))
        if i < 2:
            c.ellipse(16, 16, 3 - i, 3 - i, EYE_SHINE)
        frames.append(c)
    return frames


def sparkle():
    frames = []
    for i in range(4):
        c = Canvas(16, 16)
        for (x, y, col) in ((4, 11 - i * 2, SPARK), (11, 9 - i * 2, HAIR_TIP), (8, 13 - i * 3, SPARK)):
            if y < 1:
                continue
            c.set(x, y, col)
            if i < 3:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    c.set(x + dx, y + dy, col)
        frames.append(c)
    return frames


def blast():
    """Fire cone from the muzzle (x=0) to the right; gets wider and redder, then breaks up."""
    frames = []
    for i, (length, bright) in enumerate(((40, 1.0), (62, 1.0), (60, 0.6), (50, 0.2))):
        c = Canvas(64, 32)
        for x in range(length):
            t = x / 64
            h = 2 + t * 13
            for y in range(int(16 - h), int(16 + h) + 1):
                d = abs(y - 16) / max(h, 1)
                if i >= 2 and (x * 7 + y * 13 + i) % 5 < i:     # break up into embers
                    continue
                if d < 0.35 * bright and x < length * 0.7:
                    col = SPARK
                elif d < 0.7:
                    col = EMBER
                elif d < 0.9:
                    col = DANGER
                else:
                    col = DANGER_DARK
                c.set(x, y, col)
        frames.append(c)
    return frames


def alert():
    """'!' that pops up (overshoot), holds, then fades out."""
    frames = []
    for i, (lift, alpha) in enumerate(((3, 255), (0, 255), (1, 255), (1, 255), (1, 120))):
        c = Canvas(16, 16)
        col = SPARK if alpha == 255 else (SPARK[0], SPARK[1], SPARK[2], alpha)
        top = 3 + lift
        c.rect(6.5, top, 8.5, top + 6, col)        # bar
        c.rect(6.5, top + 8, 8.5, top + 9, col)    # dot
        c.set(7.5, top + 1, EYE_SHINE if alpha == 255 else col)
        c.outline(OUTLINE)
        frames.append(c)
    return frames


ANIMATIONS = {
    "parry_perfect": perfect(),
    "parry_imperfect": imperfect(),
    "posture_break": posture_break(),
    "telegraph_parry": glint(EYE_SHINE, SPARK, EMBER),
    "telegraph_danger": glint(SPARK, DANGER, DANGER_DARK),
    "poof": poof(),
    "sparkle": sparkle(),
    "blast": blast(),
    "alert": alert(),
}


def build():
    return ANIMATIONS
