"""HUD art: hearts.

Sheet `hearts.png`: 2 frames of 13x12 px -> [0] full, [1] empty. Used by HealthHUD (Screen Space UI).
"""
from palette import DRAGON, DRAGON_LIGHT, DRAGON_SHADE, EMBER, EYE_SHINE, OUTLINE, PANTS_SHADE, PANTS, SPARK, WING
from pixel import Canvas

W, H = 13, 12

# 11x10 heart, drawn 1px inside the frame so the outline fits. F fill, S shade, L light, W shine.
HEART = [
    ".FFF...FFF.",
    "FLWFF.FFFFF",
    "FWLFFFFFFFF",
    "FLFFFFFFFFF",
    "FFFFFFFFFFS",
    ".FFFFFFFFS.",
    "..FFFFFFS..",
    "...FFFFS...",
    "....FFS....",
    ".....S.....",
]


def heart(full):
    c = Canvas(W, H)
    colors = ({"F": DRAGON, "S": DRAGON_SHADE, "L": DRAGON_LIGHT, "W": EYE_SHINE} if full
              else {"F": PANTS_SHADE, "S": PANTS_SHADE, "L": PANTS, "W": PANTS})
    c.stamp(HEART, 1, 1, colors)
    c.outline(OUTLINE)
    return c


ANIMATIONS = {"hearts": [heart(True), heart(False)]}


def build():
    return ANIMATIONS


# ---- Phase 3 ----

def heart_recoverable():
    """Recoverable heart (lost to an imperfect parry, won back by landing hits): glowing ember outline."""
    c = Canvas(W, H)
    c.stamp(HEART, 1, 1, {"F": PANTS_SHADE, "S": PANTS_SHADE, "L": WING, "W": SPARK})
    # ember glow just inside the outline
    for y in range(H):
        for x in range(W):
            if c.get(x, y)[3] and any(not c.get(nx, ny)[3] for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))):
                c.set(x, y, EMBER)
    c.outline(OUTLINE)
    return c


EMBER_W, EMBER_H = 9, 11
FLAME = [
    "...F...",
    "..FF...",
    "..FFF..",
    ".FFHF..",
    ".FHHFF.",
    "FFHCHFF",
    "FHCCCHF",
    "FHCCCHF",
    ".FHCHF.",
]


def ember_pip(full):
    c = Canvas(EMBER_W, EMBER_H)
    colors = ({"F": DRAGON, "H": EMBER, "C": SPARK} if full
              else {"F": PANTS_SHADE, "H": PANTS_SHADE, "C": PANTS})
    c.stamp(FLAME, 1, 1, colors)
    c.outline(OUTLINE)
    return c


ANIMATIONS["heart_recoverable"] = [heart_recoverable()]
ANIMATIONS["ember"] = [ember_pip(True), ember_pip(False)]
