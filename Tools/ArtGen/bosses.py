"""Phase 7 bosses and their projectiles. 32 PPU, pivot at the frame centre, both face RIGHT.

- gloomwing  96x80 : giant moth (Gloom Hollows). idle 4 (flap), roar 4, dive 6, volley 5, shriek 5, fallen 2
- warden     96x96 : the Ashen Warden, stone guardian with a molten core (Cinder Heights). Feet on row 90.
                     idle 4, walk 6, roar 4, slam 6, stomp 5, charge 6, rain 5
- boss_proj        : spore 12x12 x4, lava 12x12 x4, rock 16x16 x2, shockwave 32x24 x4, warning 32x8 x2
- pickup_seal      : 32x32 x4, the ember-thorn wall that seals a boss arena (one tile, stacked)
"""
import math

from palette import (ASH, ASH_LIGHT, BASALT, BASALT_DARK, BASALT_LIGHT, CLEAR, CRYSTAL, CRYSTAL_DARK,
                     CRYSTAL_LIGHT, DANGER, DANGER_DARK, EMBER, EYE_SHINE, LAVA, LAVA_DARK, LAVA_LIGHT, MOTH,
                     MOTH_FUR, MOTH_SHADE, OUTLINE, SMOKE, SPARK, THORN, THORN_LIGHT, MUSH_GLOW)
from pixel import Canvas


def _rot(ox, oy, ang, dx, dy):
    a = math.radians(ang)
    return (ox + dx * math.cos(a) - dy * math.sin(a), oy + dx * math.sin(a) + dy * math.cos(a))


# =====================================================================  GLOOMWING

def _moth_wing(c, sx, sy, ang, length, width, glow, back=False):
    """A broad moth wing from the shoulder (sx, sy). ang: 0 = straight back (left), +90 = straight up."""
    base = MOTH_SHADE if back else MOTH
    edge = OUTLINE if back else MOTH_SHADE
    pts = [_rot(sx, sy, ang, 0, -2), _rot(sx, sy, ang, -length * 0.55, -width * 0.9),
           _rot(sx, sy, ang, -length, -width * 0.45), _rot(sx, sy, ang, -length * 0.95, width * 0.25),
           _rot(sx, sy, ang, -length * 0.5, width * 0.55), _rot(sx, sy, ang, 0, 3)]
    c.poly(pts, edge)
    inner = [_rot(sx, sy, ang, -1, -1), _rot(sx, sy, ang, -length * 0.55, -width * 0.75),
             _rot(sx, sy, ang, -length * 0.9, -width * 0.4), _rot(sx, sy, ang, -length * 0.85, width * 0.15),
             _rot(sx, sy, ang, -length * 0.5, width * 0.4), _rot(sx, sy, ang, -1, 2)]
    c.poly(inner, base)
    for k in (0.35, 0.6, 0.8):                     # veins
        vx, vy = _rot(sx, sy, ang, -length * k, -width * (0.6 - k * 0.4))
        c.line(sx, sy, vx, vy, edge)
    if not back:                                   # the glowing eyespot
        ex, ey = _rot(sx, sy, ang, -length * 0.62, -width * 0.15)
        col = [CRYSTAL_DARK, CRYSTAL, CRYSTAL_LIGHT, EYE_SHINE][min(3, glow)]
        c.ellipse(ex, ey, 4, 4, OUTLINE)
        c.ellipse(ex, ey, 3, 3, CRYSTAL_DARK)
        c.ellipse(ex, ey, 2, 2, col)
        c.set(ex - 1, ey - 1, EYE_SHINE)


def gloomwing(p):
    c = Canvas(96, 80)
    flap = p.get("flap", 0)              # wing angle offset (deg): + = down
    tilt = p.get("tilt", 0)              # body lowered at the front (dive)
    glow = p.get("glow", 1)
    by = p.get("by", 0)
    bx, by0 = 52, 52 + by
    sw = p.get("sweep", 0)               # wings swept back (dive)
    # far wings (behind the body)
    _moth_wing(c, bx - 2, by0 - 4, 70 - flap - sw, 42, 20, glow, back=True)
    _moth_wing(c, bx - 4, by0 + 2, 10 - flap * 0.6 - sw * 0.5, 28, 13, glow, back=True)
    # abdomen: segmented, trailing down-left
    for i in range(5):
        ax, ay = bx - 6 - i * 4, by0 + 5 + i * 2 - tilt // 2
        c.ellipse(ax, ay, 6 - i * 0.8, 5 - i * 0.6, MOTH_SHADE)
        c.ellipse(ax + 0.5, ay - 0.5, 5.4 - i * 0.8, 4.2 - i * 0.6, MOTH)
        c.line(ax - 1, ay - 3 + i * 0.3, ax - 1, ay + 3, MOTH_SHADE)
    # fuzzy thorax
    c.ellipse(bx, by0, 9, 8, MOTH_FUR)
    for i in range(14):
        a = i / 14 * math.tau
        c.set(bx + 9.5 * math.cos(a), by0 + 8.5 * math.sin(a), MOTH_FUR)
    c.ellipse(bx + 2, by0 + 3, 6, 4, (0xc9, 0xc4, 0xd6, 255))
    # head + feathery antennae
    hx, hy = bx + 10, by0 - 1 + tilt
    c.ellipse(hx, hy, 6, 5.5, MOTH_SHADE)
    c.ellipse(hx + 0.5, hy - 0.5, 5.5, 5, MOTH)
    eye = [CRYSTAL, CRYSTAL_LIGHT, EYE_SHINE, DANGER][min(3, p.get("eyes", 1))]
    c.ellipse(hx + 3, hy - 1, 2.2, 2.2, eye)
    c.set(hx + 3, hy - 2, EYE_SHINE)
    for side, ln in ((1, 13), (-1, 11)):
        tipx, tipy = hx + 2 + ln * 0.8, hy - 6 - ln * 0.6 * (1 if side > 0 else 0.8)
        c.line(hx + 1, hy - 4, tipx, tipy, MOTH_SHADE)
        for k in range(1, 6):                     # feathery barbs
            fx, fy = hx + 1 + (tipx - hx - 1) * k / 6, hy - 4 + (tipy - hy + 4) * k / 6
            c.set(fx - 1, fy - 1, MOTH_FUR)
            c.set(fx + 1, fy - 1, MOTH_FUR)
    if p.get("mouth"):
        c.rect(hx + 4, hy + 2, hx + 6, hy + 4, DANGER_DARK)
    # legs dangling
    for i in range(3):
        lx = bx - 4 + i * 4
        c.line(lx, by0 + 7, lx - 1 + p.get("legs", 0), by0 + 12, OUTLINE)
    c.outline(OUTLINE)
    # near wings (in front)
    near = Canvas(96, 80)
    _moth_wing(near, bx + 1, by0 - 3, 50 - flap - sw, 46, 22, glow)
    _moth_wing(near, bx - 1, by0 + 3, -10 - flap * 0.6 - sw * 0.5, 32, 15, glow)
    near.outline(OUTLINE)
    c.composite(near)
    if p.get("rings"):
        r = p["rings"]
        for k in range(2):
            rad = 18 + r * 7 + k * 8
            for i in range(28):
                a = i / 28 * math.tau
                if i % 2 == k % 2:
                    c.set(hx + rad * math.cos(a) * 0.9, hy + rad * math.sin(a) * 0.7, DANGER if k == 0 else EMBER)
    if p.get("charge"):
        for i in range(8):
            a = i / 8 * math.tau + p["charge"]
            c.set(bx - 20 + 6 * math.cos(a), by0 - 18 + 6 * math.sin(a), MUSH_GLOW)
    return c


def gloomwing_fallen(v):
    c = Canvas(96, 80)
    floor = 74
    _moth_wing(c, 40, floor - 8, 10, 30, 12, 0, back=True)
    for i in range(5):
        c.ellipse(36 - i * 4, floor - 5, 6 - i * 0.8, 4.5 - i * 0.6, MOTH)
    c.ellipse(46, floor - 8, 9, 7, MOTH_FUR)
    c.ellipse(57, floor - 6 + v, 6, 5, MOTH)
    c.ellipse(60, floor - 7 + v, 2, 2, CRYSTAL_DARK)
    c.outline(OUTLINE)
    near = Canvas(96, 80)
    _moth_wing(near, 48, floor - 9, -2 - v * 3, 34, 14, 0)
    near.outline(OUTLINE)
    c.composite(near)
    for i in range(3):
        a = v * 1.3 + i * 2.1
        c.set(58 + int(7 * math.cos(a)), floor - 18 + int(2 * math.sin(a)), SPARK)
    return c


GW_IDLE = [dict(flap=-18, by=-1), dict(flap=0), dict(flap=18, by=1), dict(flap=0, legs=1)]
GW_ROAR = [dict(flap=-30, eyes=2, mouth=True), dict(flap=-34, eyes=3, mouth=True, rings=1, glow=3),
           dict(flap=-30, eyes=3, mouth=True, rings=2, glow=3), dict(flap=-10, eyes=2)]
GW_DIVE = [dict(flap=-35, eyes=2), dict(flap=-40, eyes=3, glow=2),                    # windup: wings high
           dict(sweep=45, tilt=4, eyes=3, mouth=True), dict(sweep=50, tilt=5, eyes=3, mouth=True),
           dict(flap=10), dict(flap=-10)]
GW_VOLLEY = [dict(flap=-20, glow=2, charge=0.1), dict(flap=-25, glow=3, charge=0.9),
             dict(flap=15, glow=3, eyes=2), dict(flap=20, glow=2), dict(flap=0)]
GW_SHRIEK = [dict(flap=-28, eyes=2, glow=2), dict(flap=-32, eyes=3, glow=3, mouth=True),
             dict(flap=-36, eyes=3, glow=3, mouth=True, rings=1), dict(flap=-36, eyes=3, glow=3, mouth=True, rings=3),
             dict(flap=0, eyes=1)]


def build_gloomwing():
    return {"idle": [gloomwing(p) for p in GW_IDLE],
            "roar": [gloomwing(p) for p in GW_ROAR],
            "dive": [gloomwing(p) for p in GW_DIVE],
            "volley": [gloomwing(p) for p in GW_VOLLEY],
            "shriek": [gloomwing(p) for p in GW_SHRIEK],
            "fallen": [gloomwing_fallen(v) for v in range(2)]}


# =====================================================================  ASHEN WARDEN

def _stone(c, x0, y0, x1, y1, light=True):
    """A chunky stone block with a lit top-left edge and cracks."""
    c.rect(x0, y0, x1, y1, BASALT)
    if light:
        c.line(x0, y0, x1, y0, BASALT_LIGHT)
        c.line(x0, y0, x0, y1, BASALT_LIGHT)
    c.line(x0, y1, x1, y1, BASALT_DARK)
    c.line(x1, y0, x1, y1, BASALT_DARK)


def _arm(c, sx, sy, a1, a2, far=False, fist=7):
    """Shoulder (sx, sy), upper arm angle a1, forearm angle a2 (deg, 0 = down, 90 = forward)."""
    col, dark = (BASALT_DARK, OUTLINE) if far else (BASALT, BASALT_DARK)
    ex, ey = sx + 14 * math.sin(math.radians(a1)), sy + 14 * math.cos(math.radians(a1))
    hx, hy = ex + 13 * math.sin(math.radians(a2)), ey + 13 * math.cos(math.radians(a2))
    c.line(sx, sy, ex, ey, dark, 8)
    c.line(sx, sy, ex, ey, col, 6)
    c.line(ex, ey, hx, hy, dark, 7)
    c.line(ex, ey, hx, hy, col, 5)
    c.ellipse(ex, ey, 3, 3, LAVA_DARK if not far else BASALT_DARK)   # glowing elbow joint
    c.rect(hx - fist, hy - fist + 1, hx + fist, hy + fist, dark)
    c.rect(hx - fist + 1, hy - fist + 2, hx + fist - 1, hy + fist - 1, col)
    if not far:
        c.line(hx - fist + 1, hy - fist + 2, hx + fist - 1, hy - fist + 2, BASALT_LIGHT)
        c.line(hx - 2, hy - 2, hx + 2, hy + 2, LAVA_DARK)
    return hx, hy


def warden(p):
    c = Canvas(96, 96)
    feet = 90
    lean = p.get("lean", 0)            # + = forward
    crouch = p.get("crouch", 0)
    core = p.get("core", 1)            # 0..3 molten glow
    step = p.get("step", (0, 0))       # (lift far leg, lift near leg)
    sway = p.get("sway", 0)
    tx, ty = 46 + lean + sway, 55 + crouch
    hot = [LAVA_DARK, LAVA, LAVA_LIGHT, SPARK][min(3, core)]

    # far leg + far arm
    _stone(c, tx - 12, ty + 18 - step[0], tx - 3, feet - step[0], light=False)
    _arm(c, tx - 10, ty - 10, p.get("fa1", -10), p.get("fa2", 10), far=True, fist=6)
    # torso: big stacked blocks around the core
    c.poly([(tx - 18, ty - 16), (tx + 16, ty - 18), (tx + 20, ty + 6), (tx + 12, ty + 20), (tx - 14, ty + 20), (tx - 20, ty + 4)], BASALT_DARK)
    c.poly([(tx - 16, ty - 14), (tx + 14, ty - 16), (tx + 18, ty + 5), (tx + 11, ty + 18), (tx - 13, ty + 18), (tx - 18, ty + 3)], BASALT)
    c.line(tx - 16, ty - 14, tx + 14, ty - 16, BASALT_LIGHT)
    c.line(tx - 16, ty - 14, tx - 18, ty + 3, BASALT_LIGHT)
    for (x0, y0, x1, y1) in ((tx - 10, ty - 14, tx - 6, ty + 18), (tx + 6, ty - 15, tx + 9, ty + 18), (tx - 17, ty + 5, tx + 17, ty + 7)):
        c.line(x0, y0, x1, y1, BASALT_DARK)
    # molten core with cracks radiating out
    c.ellipse(tx + 1, ty, 6, 6, LAVA_DARK)
    c.ellipse(tx + 1, ty, 4.5, 4.5, hot)
    c.ellipse(tx, ty - 1, 2, 2, SPARK if core >= 2 else LAVA_LIGHT)
    for a in (20, 110, 200, 290):
        r = math.radians(a)
        c.line(tx + 1 + 6 * math.cos(r), ty + 6 * math.sin(r), tx + 1 + (11 + core * 2) * math.cos(r), ty + (11 + core * 2) * math.sin(r), LAVA if core else LAVA_DARK)
    # ash mantle on the shoulders
    c.poly([(tx - 18, ty - 15), (tx - 8, ty - 22), (tx + 8, ty - 23), (tx + 17, ty - 17), (tx + 2, ty - 13)], ASH)
    c.line(tx - 8, ty - 22, tx + 8, ty - 23, ASH_LIGHT)
    # head: a small block with a glowing slit
    hx, hy = tx + 6 + lean // 2, ty - 26 + crouch // 2
    _stone(c, hx - 6, hy - 6, hx + 7, hy + 5)
    c.rect(hx - 1, hy - 1, hx + 6, hy, hot if p.get("eye", 1) else LAVA_DARK)
    c.poly([(hx - 6, hy - 6), (hx - 3, hy - 11), (hx, hy - 6)], BASALT_LIGHT)   # broken crown
    c.poly([(hx + 2, hy - 6), (hx + 5, hy - 10), (hx + 7, hy - 6)], BASALT_LIGHT)
    # near leg
    _stone(c, tx + 2, ty + 18 - step[1], tx + 12, feet - step[1])
    c.line(tx + 4, ty + 26 - step[1], tx + 10, ty + 26 - step[1], LAVA_DARK)
    c.outline(OUTLINE)
    near = Canvas(96, 96)
    _arm(near, tx + 12, ty - 12, p.get("na1", 15), p.get("na2", 5), fist=8)
    near.outline(OUTLINE)
    c.composite(near)
    if p.get("dust"):
        for i in range(10):
            dx = (i - 5) * 6
            c.set(tx + dx, feet - (i % 3), SMOKE)
            c.set(tx + dx + 2, feet - 1 - (i % 2), ASH_LIGHT)
    return c


W_IDLE = [dict(core=1), dict(core=1, crouch=1), dict(core=2, crouch=1), dict(core=1)]
W_WALK = [dict(step=(4, 0), sway=-1, fa1=-25, na1=30), dict(step=(1, 0), core=2),
          dict(step=(0, 0), sway=1, crouch=1, fa1=0, na1=10),
          dict(step=(0, 4), sway=1, fa1=20, na1=-10), dict(step=(0, 1), core=2), dict(step=(0, 0), crouch=1)]
W_ROAR = [dict(core=2, na1=150, na2=170, fa1=-150, fa2=-170, lean=-2), dict(core=3, na1=165, na2=180, fa1=-165, fa2=-180, lean=-3),
          dict(core=3, na1=160, na2=175, fa1=-160, fa2=-175, lean=-3), dict(core=2)]
W_SLAM = [dict(na1=150, na2=200, lean=-2, core=2), dict(na1=175, na2=210, lean=-3, core=3),       # windup: fist overhead
          dict(na1=80, na2=60, lean=5, crouch=4, core=3, dust=True), dict(na1=75, na2=55, lean=5, crouch=4, dust=True),
          dict(na1=60, na2=30, lean=3, crouch=2), dict(na1=30, na2=10)]                           # recover
W_STOMP = [dict(step=(0, 10), lean=-2, core=2, na1=40, fa1=-40), dict(step=(0, 14), lean=-3, core=3, na1=50, fa1=-50),
           dict(step=(0, 0), crouch=4, core=3, dust=True), dict(crouch=3, dust=True), dict(crouch=1)]
W_CHARGE = [dict(lean=-4, crouch=3, na1=-30, fa1=-40), dict(lean=-5, crouch=4, na1=-40, fa1=-50, core=2),
            dict(lean=7, crouch=2, na1=-60, na2=-40, fa1=-70, step=(3, 0), core=3, dust=True),
            dict(lean=7, crouch=2, na1=-60, na2=-40, fa1=-70, step=(0, 3), core=3, dust=True),
            dict(lean=2, crouch=1), dict(lean=0)]
W_RAIN = [dict(na1=150, na2=170, fa1=-150, fa2=-170, core=2), dict(na1=170, na2=180, fa1=-170, fa2=-180, core=3, lean=-2),
          dict(na1=170, na2=180, fa1=-170, fa2=-180, core=3, crouch=2, dust=True), dict(core=3, crouch=2), dict(core=1)]


def build_warden():
    return {"idle": [warden(p) for p in W_IDLE], "walk": [warden(p) for p in W_WALK],
            "roar": [warden(p) for p in W_ROAR], "slam": [warden(p) for p in W_SLAM],
            "stomp": [warden(p) for p in W_STOMP], "charge": [warden(p) for p in W_CHARGE],
            "rain": [warden(p) for p in W_RAIN]}


# =====================================================================  projectiles, seal

def spore(v):
    c = Canvas(12, 12)
    r = 3.5 + (v % 2) * 0.5
    c.ellipse(6, 6, r + 1.5, r + 1.5, CRYSTAL_DARK)
    c.ellipse(6, 6, r, r, CRYSTAL)
    c.ellipse(5.5, 5.5, r - 1.5, r - 1.5, CRYSTAL_LIGHT)
    c.set(5, 4, EYE_SHINE)
    for i in range(4):
        a = v * 0.6 + i * math.pi / 2
        c.set(6 + 5.5 * math.cos(a), 6 + 5.5 * math.sin(a), MUSH_GLOW)
    return c


def lava(v):
    c = Canvas(12, 12)
    c.ellipse(6, 6, 4.5, 4, LAVA_DARK)
    c.ellipse(6, 5.5, 3.5, 3.2, LAVA)
    c.ellipse(5, 4.5, 1.6, 1.4, LAVA_LIGHT)
    c.set(2 + v, 9, EMBER)
    c.set(9 - v, 10, LAVA)
    c.outline(OUTLINE)
    return c


def rock(v):
    c = Canvas(16, 16)
    c.poly([(3, 6), (7, 2), (12, 3), (14, 9), (10, 14), (4, 13)], BASALT)
    c.poly([(4, 7), (7, 3), (10, 4), (7, 8)], BASALT_LIGHT)
    c.line(6, 9, 11, 7, LAVA if v else LAVA_DARK)
    c.line(8, 11, 10, 8, LAVA_DARK)
    c.outline(OUTLINE)
    return c


def shockwave(v):
    c = Canvas(32, 24)
    h = 12 + (v % 2) * 3
    c.poly([(2, 22), (14, 22 - h), (20, 22 - h + 3), (30, 22)], LAVA_DARK)
    c.poly([(6, 22), (15, 24 - h), (19, 25 - h), (27, 22)], LAVA)
    c.poly([(12, 22), (16, 27 - h), (20, 22)], LAVA_LIGHT)
    for i in range(5):
        c.set(4 + i * 6 + v, 21 - (i * 3 + v) % 5, SPARK)
    c.outline(OUTLINE)
    return c


def warning(v):
    c = Canvas(32, 8)
    c.ellipse(16, 4, 14, 3, DANGER_DARK)
    c.ellipse(16, 4, 10 - v * 2, 2, DANGER)
    return c


def seal(v):
    c = Canvas(32, 32)
    for k in range(3):                         # three thorny vines twisting upward
        x0 = 6 + k * 10
        prev = None
        for y in range(33, -1, -2):
            x = x0 + 3 * math.sin(y * 0.35 + k * 2 + v * 0.8)
            if prev:
                c.line(prev[0], prev[1], x, y, THORN, 3)
            prev = (x, y)
        for y in range(4, 32, 7):
            x = x0 + 3 * math.sin(y * 0.35 + k * 2 + v * 0.8)
            c.set(x + 2, y - 1, THORN_LIGHT)
            c.set(x - 2, y + 1, THORN_LIGHT)
    c.outline(OUTLINE)
    for i in range(5):                         # embers glowing in the tangle
        x, y = (7 + i * 13 + v * 5) % 30 + 1, (5 + i * 11 + v * 3) % 30 + 1
        c.set(x, y, LAVA_LIGHT if (i + v) % 2 else EMBER)
    return c


def build_proj():
    return {"spore": [spore(v) for v in range(4)], "lava": [lava(v) for v in range(4)],
            "rock": [rock(v) for v in range(2)], "shockwave": [shockwave(v) for v in range(4)],
            "warning": [warning(v) for v in range(2)]}


def build_seal():
    return {"seal": [seal(v) for v in range(4)]}
