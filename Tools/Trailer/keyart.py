"""Emberway key art: a painted 1920x1080 illustration for the poster, README banner and the trailer's last shot.

    python Tools/Trailer/keyart.py     # -> Builds/Trailer/keyart.png (clean) and poster.png (with the logo)

Not a game screenshot. The scene is painted in layers with numpy: sky, aurora, moon, the two parent dragons
crossing it, ranges of mountains fading into haze, the realm gate glowing on the far peak with a beam of light,
a misty forest valley, and the cliff where Mira and the baby dragon stand looking at it. Characters come from the
game's own art (Tools/ArtGen) scaled up, so they stay on-model; the colours come from the game palette.
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "Tools", "ArtGen"))
from pixel import Canvas  # noqa: E402
import cutscenes as cs  # noqa: E402
import story_art as sa  # noqa: E402
from palette import (AURORA, AURORA_VIOLET, DRAGON, DRAGON_LIGHT, DRAGON_SHADE, EMBER, GATE_SKY, GATE_SKY_LOW,  # noqa: E402
                     GLOOM_MID, GOLD, MARBLE, MOON, SPARK)

W, H = 1920, 1080
OUT = os.path.join(ROOT, "Builds", "Trailer")
TITLE_FONT = os.path.join(os.path.dirname(__file__), "fonts", "Cinzel.ttf")   # OFL (fonts/OFL.txt), variable weight
RNG = np.random.default_rng(11)
GATE_X, GATE_Y = 1240, 548          # where the gate stands on the far peak
YY, XX = np.mgrid[0:H, 0:W].astype(np.float32)


def rgb(c):
    return np.array(c[:3], np.float32) / 255.0


def lerp(a, b, t):
    return a + (b - a) * t


def screen(img, add):
    return 1 - (1 - img) * (1 - np.clip(add, 0, 1))


def over(img, color, alpha):
    a = np.clip(alpha, 0, 1)[..., None]
    return img * (1 - a) + rgb(color) * a if np.ndim(color) == 1 or len(color) in (3, 4) else img * (1 - a) + color * a


def fbm(x, octaves, seed, base=1.0):
    """1D fractal noise from summed sines (smooth, deterministic)."""
    r = np.random.default_rng(seed)
    y = np.zeros_like(x)
    amp, freq = 1.0, base
    for _ in range(octaves):
        y += amp * np.sin(x * freq + r.random() * 6.28) * (0.6 + 0.4 * np.sin(x * freq * 0.37 + r.random() * 6.28))
        amp *= 0.5
        freq *= 2.1
    return y


def blur(arr, radius):
    if arr.ndim == 2:
        im = Image.fromarray(np.uint8(np.clip(arr, 0, 1) * 255), "L").filter(ImageFilter.GaussianBlur(radius))
        return np.asarray(im, np.float32) / 255.0
    im = Image.fromarray(np.uint8(np.clip(arr, 0, 1) * 255), "RGB").filter(ImageFilter.GaussianBlur(radius))
    return np.asarray(im, np.float32) / 255.0


def smooth_alpha(a, radius, sharp=6.0):
    """Turn a blocky upscaled sprite mask into a smooth, illustrated silhouette (blur, then a soft threshold)."""
    b = blur(a, radius)
    return np.clip((b - 0.5) * sharp + 0.5, 0, 1)


def shift(a, dx, dy):
    out = np.zeros_like(a)
    h, w = a.shape
    out[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = a[max(0, -dy):h - max(0, dy), max(0, -dx):w - max(0, dx)]
    return out


def paste(img, tile, a, cx, cy):
    """Alpha-composite `tile` (h, w, 3) with mask `a` centred on (cx, cy), cropped to its content and the frame."""
    ys, xs = np.nonzero(a > 0.01)
    if len(ys) == 0:
        return img
    tile, a = tile[ys.min():ys.max() + 1, xs.min():xs.max() + 1], a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    h, w = a.shape
    x0, y0 = int(cx - w / 2), int(cy - h / 2)
    sx, sy = max(0, -x0), max(0, -y0)
    ex, ey = min(w, W - x0), min(h, H - y0)
    if ex <= sx or ey <= sy:
        return img
    aa = a[sy:ey, sx:ex, None]
    img[y0 + sy:y0 + ey, x0 + sx:x0 + ex] = img[y0 + sy:y0 + ey, x0 + sx:x0 + ex] * (1 - aa) + tile[sy:ey, sx:ex] * aa
    return img


# ---------------------------------------------------------------- layers

def sky():
    t = YY / H
    top, mid, low = rgb(GATE_SKY) * 0.8, rgb(GLOOM_MID), rgb(GATE_SKY_LOW) * 1.15
    img = np.where((t < 0.45)[..., None], lerp(top, mid, (t / 0.45)[..., None]),
                   lerp(mid, low, np.clip((t - 0.45) / 0.25, 0, 1)[..., None]))
    # the gate's teal light low in the sky, and a warm ember haze rising from the valley
    d = np.hypot((XX - GATE_X) / 900, (YY - GATE_Y) / 420)
    img = screen(img, rgb(AURORA) * (0.42 * np.exp(-d * d * 2.2))[..., None])
    warm = np.exp(-((YY - H * 0.78) / 220) ** 2) * np.exp(-((XX - W * 0.25) / 900) ** 2)
    img = screen(img, rgb(EMBER) * (0.10 * warm)[..., None])
    return img


def stars(img):
    n = 900
    xs, ys = RNG.random(n) * W, (RNG.random(n) ** 1.6) * H * 0.62
    layer = np.zeros((H, W), np.float32)
    for x, y in zip(xs.astype(int), ys.astype(int)):
        b = RNG.random() ** 3
        layer[y, x] = max(layer[y, x], 0.35 + 0.65 * b)
        if b > 0.92:                                  # a few bright ones with glints
            for k in range(1, 6):
                v = 0.6 * (1 - k / 6)
                for dx, dy in ((k, 0), (-k, 0), (0, k), (0, -k)):
                    if 0 <= x + dx < W and 0 <= y + dy < H:
                        layer[y + dy, x + dx] = max(layer[y + dy, x + dx], v)
    layer = np.maximum(layer, blur(layer, 1.2) * 1.6)
    return screen(img, (layer[..., None] * np.array([0.85, 0.95, 1.0])))


def aurora(img):
    add = np.zeros((H, W, 3), np.float32)
    for k, (base, amp, height, a) in enumerate(((250, 60, 230, 0.55), (330, 45, 170, 0.40), (190, 35, 130, 0.30))):
        x = XX[0] / W
        curve = base + amp * fbm(x * 6.28, 3, 40 + k, 1.4) + 40 * math.sin(k)
        dist = YY - curve[None, :]
        edge = np.exp(-(dist / 10) ** 2)                               # bright lower edge
        curtain = np.where(dist < 0, np.exp(dist / height), 0)          # long fade upwards
        rays = 0.65 + 0.35 * np.sin(XX * 0.06 + fbm(XX[0] / W * 20, 2, 60 + k)[None, :] * 3)
        inten = (0.9 * edge + 0.6 * curtain) * rays * a
        inten *= np.clip(1.2 - np.abs(XX / W - 0.55) * 1.2, 0, 1)      # strongest over the gate
        tint = lerp(rgb(AURORA), rgb(AURORA_VIOLET), np.clip(XX / W * 1.2 - 0.1 + 0.3 * k, 0, 1)[..., None])
        add += tint * inten[..., None]
    add = blur(np.clip(add, 0, 1), 3)
    return screen(img, add)


def moon(img):
    mx, my, r = 190, 300, 54
    d = np.hypot(XX - mx, YY - my)
    halo = np.exp(-(d / 260) ** 2) * 0.35 + np.exp(-(d / 110) ** 2) * 0.35
    img = screen(img, rgb(MOON) * halo[..., None])
    disc = np.clip(r - d, 0, 1.5) / 1.5
    shade = 0.92 - 0.10 * np.clip((XX - mx + YY - my) / (2 * r), 0, 1)
    crater = (np.hypot(XX - mx + 18, YY - my - 10) < 14) | (np.hypot(XX - mx - 22, YY - my + 20) < 9)
    col = rgb(MOON) * np.where(crater, 0.86, 1.0)[..., None] * shade[..., None]
    return img * (1 - disc[..., None]) + col * disc[..., None]


def dragons(img):
    """The parents crossing the sky towards the gate: smooth dark silhouettes, hazier with distance, moonlit rims."""
    for (px, py, s, up, scale, haze) in ((1530, 450, 1.0, 0.95, 4, 0.30), (1780, 330, 0.8, 0.6, 3, 0.5)):
        c = Canvas(300, 160)
        sa.big_dragon(c, 150, 100, s, -1, DRAGON, DRAGON_SHADE, DRAGON_LIGHT, up)
        big = c.img.resize((c.w * scale, c.h * scale), Image.NEAREST)
        a = smooth_alpha(np.asarray(big, np.float32)[..., 3] / 255.0, scale * 0.9)
        a = blur(a, 0.6 + 1.6 * haze)
        rim = np.clip(a - shift(a, -3, 3), 0, 1)
        col = lerp(np.array([0.05, 0.06, 0.12]), np.array([0.15, 0.2, 0.3]), haze)
        tile = np.zeros(a.shape + (3,), np.float32) + col
        tile = screen(tile, rim[..., None] * np.array([0.5, 0.6, 0.7]) * (1 - haze * 0.6))
        img = paste(img, tile, a, px, py)
    return img


def ridge(img, base, amp, seed, color, haze, octaves=5, freq=3.0, peak=None, rim=None):
    x = XX[0] / W
    prof = base - amp * (0.55 + 0.45 * fbm(x * 6.28, octaves, seed, freq))
    if peak is not None:                                               # a taller summit (for the gate)
        px, ph, pw = peak
        prof = prof - ph * np.exp(-((XX[0] - px) / pw) ** 2)
    mask = np.clip(YY - prof[None, :], 0, 1.5) / 1.5
    depth = np.clip((YY - prof[None, :]) / 300, 0, 1)
    col = lerp(rgb(color), rgb(color) * 0.75, depth[..., None])
    col = lerp(col, img, haze)
    if rim is not None:                                                # light catching the ridge line
        edge = np.exp(-((YY - prof[None, :] - 2) / 2.5) ** 2) * mask
        col = screen(col, rgb(rim[0]) * (edge * rim[1])[..., None])
    return img * (1 - mask[..., None]) + col * mask[..., None], prof


def fog(img, y, thick, alpha, color=(170, 200, 210)):
    band = np.exp(-((YY - y) / thick) ** 2) * (0.7 + 0.3 * np.sin(XX / 140 + y))
    return lerp(img, rgb(color), (band * alpha)[..., None])


def gate(img, ground_y):
    """The realm gate: a small marble arch with a teal portal, a beam into the sky, and a lot of glow."""
    beam = np.exp(-((XX - GATE_X) / (14 + (GATE_Y - YY).clip(0) * 0.05)) ** 2) * np.clip((ground_y - YY) / ground_y, 0, 1) ** 0.6
    img = screen(img, rgb(AURORA) * (beam * 0.55)[..., None])
    d = np.hypot((XX - GATE_X) / 1.0, (YY - ground_y + 30) / 1.0)
    img = screen(img, rgb(AURORA) * (np.exp(-(d / 70) ** 2) * 0.9 + np.exp(-(d / 260) ** 2) * 0.35)[..., None])
    ss, gw, gh = 4, 120, 150
    m_marble = Image.new("L", (gw * ss, gh * ss), 0)
    m_portal = Image.new("L", (gw * ss, gh * ss), 0)
    m_core = Image.new("L", (gw * ss, gh * ss), 0)
    S = lambda pts: [(x * ss, y * ss) for x, y in pts]
    ImageDraw.Draw(m_marble).polygon(S([(10, 150), (10, 52), (22, 22), (60, 4), (98, 22), (110, 52), (110, 150), (92, 150),
                                         (92, 58), (84, 36), (60, 26), (36, 36), (28, 58), (28, 150)]), fill=255)
    ImageDraw.Draw(m_portal).polygon(S([(28, 150), (28, 58), (36, 36), (60, 26), (84, 36), (92, 58), (92, 150)]), fill=255)
    ImageDraw.Draw(m_core).ellipse([40 * ss, 50 * ss, 80 * ss, 150 * ss], fill=255)
    down = lambda m: np.asarray(m.resize((gw, gh), Image.LANCZOS), np.float32) / 255.0
    mm, mp, mc = down(m_marble), down(m_portal), blur(down(m_core), 6)
    tile = np.zeros((gh, gw, 3), np.float32) + rgb(MARBLE) * 0.85
    tile = tile * (1 - mp[..., None]) + rgb(AURORA) * mp[..., None]
    tile = screen(tile, rgb(SPARK) * mc[..., None])
    a = np.clip(mm + mp, 0, 1)
    img = paste(img, tile, a, GATE_X, int(ground_y) - gh / 2 + 2)
    return img


def rays(img):
    ang = np.arctan2(YY - GATE_Y, XX - GATE_X)
    d = np.hypot(XX - GATE_X, YY - GATE_Y)
    streak = (0.5 + 0.5 * np.sin(ang * 23 + 1.3)) ** 6 * (0.5 + 0.5 * np.sin(ang * 9 + 0.4)) ** 2
    fall = np.exp(-d / 650) * (d > 40)
    return screen(img, rgb(AURORA) * (streak * fall * 0.18)[..., None])


def forest(img, base, seed, color, haze, scale=1.0):
    layer = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(layer)
    r = np.random.default_rng(seed)
    x = -20
    while x < W + 20:
        h = (60 + r.random() * 90) * scale
        w = h * (0.28 + r.random() * 0.08)
        y = base + 12 * math.sin(x / 210 + seed) + r.random() * 8
        for tier in range(4):                                          # stacked, slightly ragged triangles
            ty = y - h * tier * 0.22
            tw = w * (1 - tier * 0.2)
            d.polygon([(x - tw / 2, ty), (x + tw / 2, ty), (x, ty - h * 0.42)], fill=255)
        d.rectangle([x - 2 * scale, y - 4, x + 2 * scale, y + 30 * scale], fill=255)
        x += w * (0.45 + r.random() * 0.4)
    d.rectangle([0, base + 26 * scale, W, H], fill=255)                      # the valley floor under the trees
    a = np.asarray(layer.filter(ImageFilter.GaussianBlur(0.7)), np.float32)[..., None] / 255.0
    col = lerp(rgb(color), img, haze)
    return img * (1 - a) + col * a


def cliff(img):
    """The foreground rock Mira stands on, left side, near-black with a teal rim from the gate."""
    pts = [(0, 790), (120, 770), (260, 782), (380, 760), (520, 772), (640, 760), (700, 790), (760, 860), (800, 940),
           (860, 1080), (0, 1080)]
    layer = Image.new("L", (W, H), 0)
    ImageDraw.Draw(layer).polygon(pts, fill=255)
    a = np.asarray(layer.filter(ImageFilter.GaussianBlur(1.0)), np.float32) / 255.0
    base = np.array([0.05, 0.04, 0.07])
    tex = 0.012 * np.sin(XX / 13 + np.sin(YY / 21) * 3) * np.sin(YY / 9)
    col = base + tex[..., None]
    top = np.asarray(layer.filter(ImageFilter.GaussianBlur(5)), np.float32) / 255.0
    edge = np.clip(a - np.roll(top, 7, 0), 0, 1)                       # top edge band
    col = screen(col, rgb(AURORA) * (edge * 0.55)[..., None])
    return img * (1 - a[..., None]) + col * a[..., None]


def _figure_masks(ss=4):
    """Mira and the dragon as smooth vector silhouettes, drawn 4x supersampled. Local units: Mira's feet at (0, 0),
    she is ~300 px tall, facing right (towards the gate); the wind blows from the right."""
    w, h = 560, 360
    ox, oy = 170, 340                                     # local origin inside the tile

    def P(pts):
        return [((ox + x) * ss, (oy + y) * ss) for x, y in pts]

    def E(cx, cy, rx, ry):
        return [((ox + cx - rx) * ss, (oy + cy - ry) * ss), ((ox + cx + rx) * ss, (oy + cy + ry) * ss)]

    mira = Image.new("L", (w * ss, h * ss), 0)
    d = ImageDraw.Draw(mira)
    # legs and boots
    d.polygon(P([(-20, 0), (-6, 0), (-4, -100), (-22, -100)]), fill=255)
    d.polygon(P([(4, 0), (20, 0), (16, -100), (0, -100)]), fill=255)
    d.polygon(P([(-24, 0), (-2, 0), (-4, -14), (-24, -12)]), fill=255)
    d.polygon(P([(2, 0), (28, 0), (22, -14), (2, -14)]), fill=255)
    # the robe: open jacket to the knee, its back blown out behind her
    d.polygon(P([(-30, -208), (26, -208), (34, -150), (40, -84), (8, -78), (-20, -80), (-58, -86), (-96, -96),
                 (-82, -110), (-62, -140), (-44, -186)]), fill=255)
    # sash ends fluttering behind
    d.polygon(P([(-28, -150), (-70, -158), (-112, -150), (-140, -160), (-118, -140), (-80, -138), (-30, -136)]), fill=255)
    d.polygon(P([(-28, -142), (-66, -132), (-100, -118), (-122, -124), (-100, -108), (-62, -118), (-28, -130)]), fill=255)
    # arms: the near one slightly forward, hand open towards the dragon
    d.polygon(P([(14, -204), (30, -198), (44, -140), (52, -112), (40, -108), (28, -138), (12, -180)]), fill=255)
    d.ellipse(E(46, -106, 9, 9), fill=255)
    # neck, head, bob of hair with strands streaming back
    d.polygon(P([(-8, -222), (10, -222), (10, -204), (-8, -204)]), fill=255)
    d.ellipse(E(2, -246, 28, 30), fill=255)
    d.ellipse(E(-2, -250, 36, 34), fill=255)                               # the bob
    d.polygon(P([(-30, -262), (-56, -256), (-88, -262), (-66, -246), (-92, -238), (-60, -232), (-80, -220),
                 (-40, -224), (-20, -222)]), fill=255)                        # strands streaming back in the wind
    d.polygon(P([(26, -240), (40, -244), (36, -230)]), fill=255)            # nose / face edge

    drag = Image.new("L", (w * ss, h * ss), 0)
    d = ImageDraw.Draw(drag)
    bx = 150                                                                  # the dragon sits to her right
    # tail curling round on the ground, with a spade
    d.polygon(P([(bx - 30, -18), (bx - 80, -8), (bx - 120, -16), (bx - 136, -36), (bx - 124, -40), (bx - 112, -26),
                 (bx - 78, -22), (bx - 34, -34)]), fill=255)
    d.polygon(P([(bx - 132, -30), (bx - 156, -46), (bx - 140, -62), (bx - 124, -44)]), fill=255)
    # body, chest and haunch
    d.ellipse(E(bx, -40, 46, 38), fill=255)
    d.ellipse(E(bx + 30, -62, 26, 32), fill=255)
    d.ellipse(E(bx - 18, -26, 30, 26), fill=255)
    # legs
    d.polygon(P([(bx + 26, -36), (bx + 42, -36), (bx + 46, 0), (bx + 30, 0)]), fill=255)
    d.polygon(P([(bx - 30, -20), (bx - 6, -20), (bx - 2, 0), (bx - 34, 0)]), fill=255)
    # neck rising, head raised towards the gate, snout, horns swept back
    d.polygon(P([(bx + 20, -76), (bx + 46, -84), (bx + 58, -120), (bx + 44, -136), (bx + 26, -112)]), fill=255)
    d.ellipse(E(bx + 56, -140, 24, 20), fill=255)
    d.polygon(P([(bx + 66, -156), (bx + 98, -146), (bx + 100, -136), (bx + 70, -126)]), fill=255)
    d.polygon(P([(bx + 44, -152), (bx + 18, -186), (bx + 52, -160)]), fill=255)
    d.polygon(P([(bx + 56, -158), (bx + 40, -196), (bx + 64, -160)]), fill=255)
    # back spikes
    for sx, sy in ((bx + 12, -76), (bx - 6, -74), (bx - 24, -64)):
        d.polygon(P([(sx - 7, sy + 4), (sx, sy - 14), (sx + 7, sy + 4)]), fill=255)
    # the wing, half open: arm, three fingers, scalloped membrane
    d.polygon(P([(bx + 6, -66), (bx - 20, -120), (bx - 6, -168), (bx - 30, -132), (bx - 54, -150), (bx - 50, -118),
                 (bx - 80, -124), (bx - 62, -94), (bx - 30, -66)]), fill=255)
    down = lambda m: np.asarray(m.resize((w, h), Image.LANCZOS), np.float32) / 255.0
    return down(mira), down(drag), (ox, oy)


def heroes(img):
    """Mira and the baby dragon on the cliff edge, backlit by the gate: dark silhouettes with a bright teal rim on
    the side facing the gate, a warm glow from below, and a hint of their colours (yellow robe, red scales)."""
    mira, drag, (ox, oy) = _figure_masks()
    feet_x, feet_y = 330, 778
    x0, y0 = feet_x - ox, feet_y - oy
    out = img
    for a, tint in ((drag, rgb(DRAGON) * 0.16), (mira, rgb(GOLD) * 0.10)):
        col = np.zeros(a.shape + (3,), np.float32) + np.array([0.03, 0.025, 0.05]) + tint
        ys = np.arange(a.shape[0], dtype=np.float32)[:, None] / a.shape[0]
        col = col + (np.clip(ys - 0.7, 0, 1) * 0.25)[..., None] * rgb(EMBER)
        rim = np.clip(a - shift(a, -5, 3), 0, 1)
        col = screen(col, (rim * 1.1)[..., None] * rgb(AURORA))
        col = screen(col, blur(rim, 2)[..., None] * rgb(AURORA) * 0.5)
        glow = np.zeros((H, W), np.float32)
        h, w = a.shape
        glow[y0:y0 + h, x0:x0 + w] = blur(a, 20)
        out = screen(out, rgb(AURORA) * glow[..., None] * 0.16)
        region = out[y0:y0 + h, x0:x0 + w]
        out[y0:y0 + h, x0:x0 + w] = region * (1 - a[..., None]) + col * a[..., None]
    return out


def embers(img):
    layer = np.zeros((H, W, 3), np.float32)
    near = Image.new("RGB", (W, H), (0, 0, 0))
    dn = ImageDraw.Draw(near)
    lp = Image.new("RGB", (W, H), (0, 0, 0))
    dl = ImageDraw.Draw(lp)
    for _ in range(220):
        x, y = RNG.random() * W, H * (0.35 + 0.65 * RNG.random() ** 0.7)
        s = 1 + RNG.random() ** 3 * 4
        c = tuple(int(v) for v in (np.array(EMBER[:3]) * (0.6 + 0.4 * RNG.random())))
        dl.rectangle([x, y, x + s, y + s], fill=c)
    for _ in range(18):                                                # big out-of-focus embers near the lens
        x, y = RNG.random() * W, H * (0.55 + 0.45 * RNG.random())
        s = 10 + RNG.random() * 18
        dn.ellipse([x - s, y - s, x + s, y + s], fill=tuple(int(v * 0.5) for v in EMBER[:3]))
    layer = np.asarray(lp.filter(ImageFilter.GaussianBlur(0.6)), np.float32) / 255.0
    layer = layer + blur(layer, 4) * 1.5
    layer = layer + np.asarray(near.filter(ImageFilter.GaussianBlur(9)), np.float32) / 255.0
    return screen(img, layer)


def ember_way(img):
    """The trail of lights that gives the game its name: warm points winding from below the cliff, through the
    valley, up to the gate, shrinking with distance."""
    pts = np.array([(820, 1060), (980, 960), (860, 900), (1060, 850), (1300, 800), (1160, 760), (1240, 700), (GATE_X, 640)], np.float32)
    layer = np.zeros((H, W), np.float32)
    t = np.linspace(0, 1, 70)
    for k, u in enumerate(t):                                           # Catmull-Rom through the points
        f = u * (len(pts) - 3) + 1
        i = int(min(len(pts) - 3, f))
        q = f - i
        p0, p1, p2, p3 = pts[i - 1], pts[i], pts[i + 1], pts[i + 2]
        pt = 0.5 * ((2 * p1) + (-p0 + p2) * q + (2 * p0 - 5 * p1 + 4 * p2 - p3) * q * q + (-p0 + 3 * p1 - 3 * p2 + p3) * q ** 3)
        size = 5.5 * (1 - u) ** 1.3 + 1.0
        x, y = int(pt[0] + RNG.normal() * 4 * (1 - u)), int(pt[1] + RNG.normal() * 3 * (1 - u))
        r = int(size * (0.6 + 0.6 * RNG.random()))
        if RNG.random() < 0.25:                                         # gaps, so it reads as scattered lights
            continue
        if 0 <= x < W and 0 <= y < H:
            layer[max(0, y - r):y + r + 1, max(0, x - r):x + r + 1] = 0.9 if k % 3 else 1.0
    layer = blur(layer, 1.2)
    glow = blur(layer, 6) * 2.0 + blur(layer, 18) * 1.2
    img = screen(img, (layer * 0.9 + glow)[..., None] * rgb(EMBER))
    return screen(img, layer[..., None] * rgb(SPARK) * 0.6)


def finish(img):
    bright = np.clip(img - 0.62, 0, 1) * 1.6                            # bloom
    img = screen(img, blur(bright, 18) * 0.9 + blur(bright, 5) * 0.5)
    d = np.hypot((XX - W / 2) / (W * 0.62), (YY - H * 0.48) / (H * 0.62))
    img = img * (1 - np.clip(d - 0.55, 0, 1) ** 1.6 * 0.9)[..., None]  # vignette
    img = img + (RNG.random((H, W, 1)).astype(np.float32) - 0.5) * 0.025  # grain
    return np.clip(img, 0, 1)


def paint():
    img = sky()
    img = stars(img)
    img = aurora(img)
    img = moon(img)
    img = dragons(img)
    img, _ = ridge(img, 600, 150, 3, (52, 62, 104), 0.55, freq=2.2)                       # far range
    img = rays(img)
    img, prof = ridge(img, 640, 90, 7, (34, 42, 78), 0.35, freq=2.6,
                      peak=(GATE_X, 70, 120), rim=(AURORA, 0.6))                            # the gate's peak
    img = gate(img, prof[GATE_X] + 2)
    img = fog(img, 660, 26, 0.35)
    img, _ = ridge(img, 720, 70, 11, (24, 32, 52), 0.25, freq=3.2, rim=(AURORA, 0.25))
    img = fog(img, 735, 30, 0.30)
    img = forest(img, 790, 5, (20, 30, 40), 0.35, 0.9)
    img = fog(img, 820, 34, 0.28)
    img = forest(img, 880, 9, (12, 18, 24), 0.12, 1.4)
    img = ember_way(img)
    img = cliff(img)
    img = heroes(img)
    img = embers(img)
    return finish(img)


def _font(size, weight):
    f = ImageFont.truetype(TITLE_FONT, size)
    f.set_variation_by_name(weight)
    return f


def _spaced(d, pos, text, font, spacing, **kw):
    """Draw text with extra letter spacing (tracking). Returns the drawn width when `d` is None."""
    x, y = pos
    for ch in text:
        if d is not None:
            d.text((x, y), ch, font=font, **kw)
        x += d.textlength(ch, font=font) if d is not None else font.getlength(ch)
        x += spacing
    return x - pos[0] - spacing


def logo_layer(y=0.06):
    """EMBERWAY in Cinzel (a classical inscriptional serif) with wide tracking, a metallic gold gradient, a thin
    light edge, a soft white halo and a warm ember glow (no dark outline or shadow); then an ornament rule and the subtitle in small caps.
    Transparent 1920x1080 layer (the trailer fades it in over the key art)."""
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    f = _font(176, "Bold")
    sub = _font(40, "Regular")
    text, track = "EMBERWAY", 26
    bw = _spaced(None, (0, 0), text, f, track)
    x, yy = (W - bw) / 2, H * y
    top, bottom = f.getbbox("E")[1] + yy, f.getbbox("E")[3] + yy          # cap height, for the gradient

    def layer(fill, dx=0, dy=0, stroke=0, stroke_fill=None):
        m = Image.new("RGBA", im.size, (0, 0, 0, 0))
        _spaced(ImageDraw.Draw(m), (x + dx, yy + dy), text, f, track, fill=fill, stroke_width=stroke, stroke_fill=stroke_fill)
        return m

    im.alpha_composite(layer(EMBER[:3] + (120,)).filter(ImageFilter.GaussianBlur(34)))       # warm outer glow
    im.alpha_composite(layer((255, 250, 235, 150), stroke=6, stroke_fill=(255, 250, 235, 150))
                       .filter(ImageFilter.GaussianBlur(10)))                                   # soft white halo
    im.alpha_composite(layer((255, 248, 225, 235), stroke=3, stroke_fill=(255, 248, 225, 235))) # thin light edge
    # metallic gold: bright top, a darker band just under the middle, warm again at the foot
    mask = np.asarray(layer((255, 255, 255, 255)))[..., 3]
    t = np.clip((YY - top) / max(1, bottom - top), 0, 1)
    light, gold, shade = np.array(SPARK[:3], np.float32), np.array(GOLD[:3], np.float32), np.array((150, 100, 40), np.float32)
    col = np.where((t < 0.5)[..., None], lerp(light, gold, (t / 0.5)[..., None]),
                   np.where((t < 0.62)[..., None], lerp(gold, shade, ((t - 0.5) / 0.12)[..., None]),
                            lerp(shade, gold, ((t - 0.62) / 0.38)[..., None])))
    g = np.dstack([np.uint8(np.clip(col, 0, 255)), mask])
    im.alpha_composite(Image.fromarray(g, "RGBA"))
    # a fine highlight on the upper edge of every letter
    hl = np.clip(mask.astype(np.float32) - np.roll(mask, 3, 0), 0, 255) * 0.55
    im.alpha_composite(Image.fromarray(np.dstack([np.full((H, W, 3), 255, np.uint8), np.uint8(hl)]), "RGBA"))

    d = ImageDraw.Draw(im)
    s, st = "A JOURNEY HOME", 12
    sw = _spaced(None, (0, 0), s, sub, st)
    sy = bottom + 46
    cx = W / 2
    # ornament rule: two thin gold lines with a small diamond, framing the subtitle
    for side in (-1, 1):
        x0, x1 = cx + side * (sw / 2 + 52), cx + side * (sw / 2 + 210)
        d.line([(x0, sy + 22), (x1, sy + 22)], fill=GOLD[:3] + (200,), width=2)
        dx = cx + side * (sw / 2 + 36)
        d.polygon([(dx, sy + 16), (dx + 6, sy + 22), (dx, sy + 28), (dx - 6, sy + 22)], fill=GOLD[:3] + (230,))
    halo = Image.new("RGBA", im.size, (0, 0, 0, 0))
    _spaced(ImageDraw.Draw(halo), ((W - sw) / 2, sy), s, sub, st, fill=(255, 250, 235, 170),
            stroke_width=3, stroke_fill=(255, 250, 235, 170))
    im.alpha_composite(halo.filter(ImageFilter.GaussianBlur(7)))
    d = ImageDraw.Draw(im)
    _spaced(d, ((W - sw) / 2, sy), s, sub, st, fill=(255, 246, 222, 255))
    return im


def logo(im, y=0.06):
    out = im.convert("RGBA")
    out.alpha_composite(logo_layer(y))
    return out.convert("RGB")


def ensure():
    """Paths of the key art and the poster, painting them first if they don't exist yet."""
    art, poster = os.path.join(OUT, "keyart.png"), os.path.join(OUT, "poster.png")
    if not (os.path.exists(art) and os.path.exists(poster)):
        main()
    return art, poster


def main():
    os.makedirs(OUT, exist_ok=True)
    art = Image.fromarray(np.uint8(paint() * 255), "RGB")
    art.save(os.path.join(OUT, "keyart.png"))
    logo(art).save(os.path.join(OUT, "poster.png"))
    print("Wrote", os.path.join(OUT, "keyart.png"), "and poster.png")


if __name__ == "__main__":
    main()
