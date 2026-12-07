"""Emberway master palette: warm storybook.

All generated art draws only from these colours so every asset stays consistent.
Colours are (R, G, B, A).
"""

def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


CLEAR = (0, 0, 0, 0)

# Shared
OUTLINE = hexc("#2b1d2e")      # warm dark plum, used for every silhouette outline
SKIN = hexc("#f2c9a0")
SKIN_SHADE = hexc("#d49b7a")
EYE = hexc("#2e5c6e")

# Mira
HAIR = hexc("#f4f1ea")
HAIR_SHADE = hexc("#c9c4d6")
HAIR_TIP = hexc("#6fd3d0")      # signature teal tips
ROBE = hexc("#f2c14e")
ROBE_LIGHT = hexc("#fbe08a")
ROBE_SHADE = hexc("#c98f2a")
INNER = hexc("#3b3446")         # charcoal undershirt / collar / robe lining
SASH = hexc("#8c3b2f")
PANTS = hexc("#4a4058")
PANTS_SHADE = hexc("#372f44")
BOOT = hexc("#6b4430")
BOOT_SHADE = hexc("#4a2c1e")

# Baby dragon
DRAGON = hexc("#d9423a")
DRAGON_SHADE = hexc("#a3282f")
DRAGON_LIGHT = hexc("#f06a4f")
BELLY = hexc("#f7c87a")
BELLY_SHADE = hexc("#e0a35a")
WING = hexc("#f08a5d")
HORN = hexc("#f4e3c3")
EYE_SHINE = hexc("#ffffff")

# Hunters
COAT_GREEN = hexc("#5f7a3a")
COAT_GREEN_SHADE = hexc("#44592a")
COAT_LEATHER = hexc("#8a5a3b")
COAT_LEATHER_SHADE = hexc("#6b4430")
HAT = hexc("#5b4636")
HAT_SHADE = hexc("#43332a")
BEARD_DARK = hexc("#5a3a26")
BEARD_DARK_SHADE = hexc("#432a1c")
BEARD_GINGER = hexc("#b8602e")
BEARD_GINGER_SHADE = hexc("#8e4622")
TROUSERS = hexc("#6e6255")
TROUSERS_SHADE = hexc("#544a40")
GLOVE = hexc("#4a2c1e")
BELT = hexc("#3a2418")
BUCKLE = hexc("#d9b44a")
FEATHER = hexc("#c94f3a")
ROPE = hexc("#c9b48a")
ROPE_SHADE = hexc("#9c875f")
WOOD = hexc("#7a4b2a")
METAL = hexc("#8d8f98")
METAL_SHADE = hexc("#5d5f68")
SMOKE = hexc("#cfc8bd")

# FX
SPARK = hexc("#fff4c2")
EMBER = hexc("#ff9a3c")
DANGER = hexc("#ff4a3d")        # unblockable-attack telegraph (must read as "don't parry")
DANGER_DARK = hexc("#a81e2a")

# Hound
HOUND = hexc("#8b6b4f")
HOUND_SHADE = hexc("#654b38")
HOUND_LIGHT = hexc("#b58e68")

# Forest (Phase 5 world)
GRASS = hexc("#6f9a3c")
GRASS_LIGHT = hexc("#a3c45a")
GRASS_DARK = hexc("#4c7230")
LEAF = hexc("#4f7a3a")
LEAF_DARK = hexc("#345a2e")
LEAF_LIGHT = hexc("#7da34a")
SOIL = hexc("#5a3b2a")
SOIL_DARK = hexc("#3e2820")
SOIL_LIGHT = hexc("#7a5236")
STONE = hexc("#7d7a7f")
STONE_DARK = hexc("#57545c")
STONE_LIGHT = hexc("#a29e9c")
BARK = hexc("#5c4030")
BARK_DARK = hexc("#3f2c22")
THORN = hexc("#6b2e3e")
THORN_LIGHT = hexc("#9a4a52")
FAR_TREE = hexc("#2a4339")       # background trees (behind everything, low contrast)
FAR_TREE_DARK = hexc("#22372f")
FOREST_SKY = hexc("#1b2b28")     # camera background in forest rooms
THATCH = hexc("#b89a5e")
THATCH_SHADE = hexc("#8a7042")
WINDOW_GLOW = hexc("#ffd27a")

# Backdrops, lighting and atmosphere (Phase 5.5 graphics)
SKY_TOP = hexc("#0f1c24")        # dusk sky, top of the screen
SKY_MID = hexc("#183039")
SKY_LOW = hexc("#27443f")
SKY_GLOW = hexc("#4d6656")       # last light at the horizon
MOON = hexc("#efe9cf")
MOON_SHADE = hexc("#cfc8a8")
STAR = hexc("#cfe3da")
HILL = hexc("#223b3a")
HILL_DARK = hexc("#1b3130")
MIST = hexc("#4f6b63", 110)      # translucent fog bands
PINE_FAR = hexc("#1f3633")
PINE_NEAR = hexc("#172a27")
TRUNK_NEAR = hexc("#14211e")
CAVE_DEEP = hexc("#0d1412")
CAVE_ROCK = hexc("#17201e")
CAVE_ROCK_LIGHT = hexc("#22302c")
MUSH_CAP = hexc("#3fa89a")
MUSH_GLOW = hexc("#9ff5e0")
FIREFLY = hexc("#e9ff9a")
MOSS = hexc("#5e8a3a")
ROOT = hexc("#4a3426")
SHADE = (8, 6, 10, 255)          # depth shading overlay (used with alpha)
