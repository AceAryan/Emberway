"""HUD art: hearts.

Sheet `hearts.png`: 2 frames of 13x12 px -> [0] full, [1] empty. Used by HealthHUD (Screen Space UI).
"""
from palette import DRAGON, DRAGON_LIGHT, DRAGON_SHADE, EYE_SHINE, OUTLINE, PANTS_SHADE, PANTS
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
