"""Emberway trailer: cuts in-engine capture + cutscene stills to an original synthesized score.

    python Tools/Trailer/trailer.py                    # -> Builds/Trailer/emberway_trailer.mp4 (+ .wav)
    python Tools/Trailer/trailer.py --preview          # half resolution, faster

Footage comes from showcase mode (see Tools/Trailer/README.md):
    Builds/Emberway-<v>/Emberway.exe -showcase Tools/Trailer/shots.txt -captureDir Builds/Capture ...
Each shot folder holds f_00001.jpg... at 30 fps and sounds.csv (frame,id,volume,pitch,pan). The edit picks the
busiest window of every shot (parries, hits, kills score highest) and lays the logged sound effects under it.

Structure (100 BPM, 4/4, one bar = 2.4 s; cuts land on downbeats; 15 bars = 36 s):
    bars 0-3    story: a card and cutscene stills with slow push-ins and captions; music box + pads in D minor
    bar  4      riser: Mira and the dragon set out
    bars 5-10   action: gameplay shots, PARRY / GROW TOGETHER cards, drums/bass/brass; bosses in half-bars
    bar  11     the hit: one drum, white flash, silence
    bars 12-14  the painted key art (keyart.py) and the logo, then the end card; the theme in D major
Needs numpy, scipy, Pillow and imageio-ffmpeg (pip install imageio-ffmpeg).
"""
import argparse
import csv
import math
import os
import subprocess
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy.io import wavfile

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "Tools", "AudioGen"))
import dsp  # noqa: E402
import music as mu  # noqa: E402
from dsp import SR  # noqa: E402
import keyart  # noqa: E402  (Tools/Trailer/keyart.py: the painted key art and logo)

CAPTURE = os.path.join(ROOT, "Builds", "Capture")
OUT = os.path.join(ROOT, "Builds", "Trailer")
RES = os.path.join(ROOT, "Assets", "_Project", "Resources")
FONT = os.path.join(RES, "Fonts", "PixelifySans.ttf")
FPS = 30
BPM = 100
BAR = 4 * 60.0 / BPM          # 2.4 s
CREAM = (244, 227, 195)
EMBER = (240, 138, 58)
GOLD = (247, 196, 84)

# ---------------------------------------------------------------- the edit

# (start bar, bars, kind, source, caption)
# kinds: still (cutscene png), shot (capture folder), card (text on black), logo, end
EDIT = [
    (0, 1, "card", None, "Long ago, the dragons left the world."),
    (1, 1, "still", "cut_parents", "They flew beyond the gate."),
    (2, 1, "still", "cut_net", "One was left behind."),
    (3, 1, "still", "cut_freed", "Mira swore to take it home."),
    (4, 1, "shot", "forest_run", None),
    (5, 1, "shot", "hound_fight", None),
    (6, 0.5, "card", None, "PARRY"),
    (6.5, 1, "shot", "gunner_duel", None),
    (7.5, 0.5, "card", None, "GROW TOGETHER"),
    (8, 1, "shot", "cinder_fire", None),
    (9, 0.5, "shot", "boss_hunters", None),
    (9.5, 0.5, "shot", "boss_gloomwing", None),
    (10, 1, "shot", "boss_warden", None),
    (11, 1, "card", None, ""),
    (12, 2, "logo", "keyart", None),
    (14, 1, "end", None, None),
]
# sections (bars): story 0-3, riser 4, action 5-10, the hit 11, logo + end 12-14
STORY, RISER, ACTION, HIT, FINALE = 0, 4, 5, 11, 12
TOTAL_BARS = 15

WEIGHTS = {"parry_perfect": 6, "posture_break": 5, "reflect": 4, "boss_roar": 4, "hit": 2, "fireball_hit": 3,
           "fireball_cast": 2, "swing": 1, "dash": 1, "jump": 0.5, "burn": 2, "evolve": 3}


def death_weight(i):
    return 4 if i.endswith("_death") or i == "boss_defeated" else 0


# ---------------------------------------------------------------- footage

class Shot:
    def __init__(self, name):
        self.dir = os.path.join(CAPTURE, name)
        if not os.path.isdir(self.dir):
            sys.exit(f"Missing capture {self.dir}. Run the showcase capture first (Tools/Trailer/README.md).")
        self.frames = sorted(f for f in os.listdir(self.dir) if f.endswith(".jpg"))
        self.sounds = []
        path = os.path.join(self.dir, "sounds.csv")
        if os.path.exists(path):
            with open(path, newline="") as fh:
                for row in csv.DictReader(fh):
                    self.sounds.append((int(row["frame"]), row["id"], float(row["volume"]), float(row["pitch"]), float(row["pan"])))

    def best_window(self, length):
        """Start frame of the `length`-frame window with the most action (late starts slightly preferred)."""
        n = len(self.frames)
        if n <= length:
            return 0
        score = np.zeros(n)
        for f, i, *_ in self.sounds:
            if f < n:
                score[f] += WEIGHTS.get(i, 0) + death_weight(i)
        csum = np.concatenate([[0], np.cumsum(score)])
        best, best_s = 0, -1
        for s in range(0, n - length + 1):
            v = csum[s + length] - csum[s] + 0.002 * s
            # don't open on a big hit: leave ~8 frames of lead-in
            v -= 0.5 * (csum[min(n, s + 8)] - csum[s])
            if v > best_s:
                best, best_s = s, v
        return best

    def image(self, i):
        return Image.open(os.path.join(self.dir, self.frames[min(i, len(self.frames) - 1)])).convert("RGB")


# ---------------------------------------------------------------- drawing

class Painter:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.fonts = {}
        self.stills = {}
        self.rng = np.random.default_rng(7)
        self.embers = [(self.rng.random(), self.rng.random(), 0.3 + self.rng.random(), self.rng.random()) for _ in range(70)]

    def font(self, size, title=False):
        """Pixelify Sans (the game's UI font) for captions; Cinzel (the key-art title font) with `title`."""
        size = int(size * self.h / 1080)
        key = (size, title)
        if key not in self.fonts:
            if title:
                f = ImageFont.truetype(keyart.TITLE_FONT, size)
                f.set_variation_by_name("Bold")
            else:
                f = ImageFont.truetype(FONT, size)
            self.fonts[key] = f
        return self.fonts[key]

    def still(self, name):
        if name not in self.stills:
            im = Image.open(os.path.join(RES, "Cutscenes", name + ".png")).convert("RGB")
            k = max(1, round(self.h / im.height))
            self.stills[name] = im.resize((im.width * k, im.height * k), Image.NEAREST)
        return self.stills[name]

    def push_in(self, name, t, dur, zoom=0.07, drift=(0.0, -0.02)):
        """Slow Ken Burns move on a pixel-art still (nearest pre-scale, then a smooth sub-pixel crop)."""
        im = self.still(name)
        p = t / dur
        e = p * p * (3 - 2 * p)
        z = 1.0 + zoom * e
        cw, ch = im.width / z, im.height / z
        cx = im.width / 2 + drift[0] * im.width * e
        cy = im.height / 2 + drift[1] * im.height * e
        box = (cx - cw / 2, cy - ch / 2, cx + cw / 2, cy + ch / 2)
        return im.resize((self.w, self.h), Image.BILINEAR, box=box)

    def embers_over(self, img, t, strength=1.0, color=EMBER):
        d = ImageDraw.Draw(img, "RGBA")
        for x0, y0, speed, ph in self.embers:
            y = (y0 - t * 0.05 * speed) % 1.0
            x = (x0 + 0.02 * math.sin(t * 1.3 + ph * 6.28)) % 1.0
            a = int(255 * strength * (0.4 + 0.6 * math.sin(t * 3 + ph * 9) ** 2) * min(1.0, y * 3))
            r = max(1, int(3 * self.h / 1080 * speed))
            px, py = x * self.w, y * self.h
            d.rectangle([px, py, px + r, py + r], fill=color + (a,))
        return img

    def caption(self, img, text, alpha, size=54, y=0.83, color=CREAM, spacing=0, title=False):
        if not text or alpha <= 0:
            return img
        layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
        d = ImageDraw.Draw(layer)
        f = self.font(size, title)
        if spacing:
            text = (" " * spacing).join(text)
        bw = d.textlength(text, font=f)
        x, yy = (self.w - bw) / 2, self.h * y - f.size / 2
        if title:                                    # the key-art lettering: a soft white halo, no dark shadow
            halo = Image.new("RGBA", img.size, (0, 0, 0, 0))
            o = max(2, int(4 * self.h / 1080))
            ImageDraw.Draw(halo).text((x, yy), text, font=f, fill=(255, 250, 235, int(150 * alpha)),
                                      stroke_width=o, stroke_fill=(255, 250, 235, int(150 * alpha)))
            layer.alpha_composite(halo.filter(ImageFilter.GaussianBlur(8 * self.h / 1080)))
            d.text((x, yy), text, font=f, fill=color + (int(255 * alpha),),
                   stroke_width=max(1, o // 2), stroke_fill=(255, 248, 225, int(220 * alpha)))
        else:
            sh = max(2, int(4 * self.h / 1080))
            d.text((x + sh, yy + sh), text, font=f, fill=(0, 0, 0, int(200 * alpha)))
            d.text((x, yy), text, font=f, fill=color + (int(255 * alpha),))
        img = img.convert("RGBA")
        img.alpha_composite(layer)
        return img.convert("RGB")

    def bars(self, img, amount):
        """Letterbox bars (cinematic) for the story part."""
        if amount <= 0:
            return img
        d = ImageDraw.Draw(img)
        hb = int(self.h * 0.11 * amount)
        d.rectangle([0, 0, self.w, hb], fill=(0, 0, 0))
        d.rectangle([0, self.h - hb, self.w, self.h], fill=(0, 0, 0))
        return img

    def keyart(self, t, dur, zoom=0.05):
        """The painted key art (Tools/Trailer/keyart.py), slowly pushing in towards the gate."""
        if "keyart" not in self.stills:
            art, _ = keyart.ensure()
            self.stills["keyart"] = Image.open(art).convert("RGB")
            self.logo_layer = keyart.logo_layer().resize((self.w, self.h), Image.LANCZOS)
        im = self.stills["keyart"]
        e = min(1.0, t / dur)
        e = e * e * (3 - 2 * e)
        z = 1.0 + zoom * e
        cw, ch = im.width / z, im.height / z
        cx, cy = im.width / 2 + 0.02 * im.width * e, im.height / 2 + 0.01 * im.height * e
        return im.resize((self.w, self.h), Image.BILINEAR, box=(cx - cw / 2, cy - ch / 2, cx + cw / 2, cy + ch / 2))

    def keyart_logo(self, img, alpha):
        if alpha <= 0:
            return img
        layer = self.logo_layer
        if alpha < 1:
            layer = layer.copy()
            layer.putalpha(layer.getchannel("A").point(lambda v: int(v * alpha)))
        img = img.convert("RGBA")
        img.alpha_composite(layer)
        return img.convert("RGB")

    def end_card(self, t):
        self.keyart(0, 1)
        img = self.stills["keyart"].resize((self.w, self.h), Image.BILINEAR).filter(ImageFilter.GaussianBlur(10 * self.h / 1080))
        img = Image.blend(img, Image.new("RGB", (self.w, self.h), (10, 8, 12)), 0.72)
        img = self.embers_over(img, t, 0.8)
        a = min(1.0, t / 0.5)
        img = self.caption(img, "EMBERWAY", a, 120, 0.38, GOLD, spacing=1, title=True)
        img = self.caption(img, "Free for Windows  ·  v1.0.0", a, 44, 0.55)
        img = self.caption(img, "github.com/AceAryan/Emberway", a * 0.9, 34, 0.64, (180, 172, 160))
        return img


def ease_alpha(t, dur, fin=0.35, fout=0.35):
    return max(0.0, min(1.0, t / fin, (dur - t) / fout))


# ---------------------------------------------------------------- score

def score(total, rng):
    """The trailer cue, laid out on the same bar grid as the edit."""
    s = mu.Song(BPM, TOTAL_BARS)

    # Act 1 (bars 0-8): D minor, music box over a low pad and drone
    act1 = ["Dm", "Bb", "F", "C", "Dm", "Bb", "Gm", "A"]
    for bar in range(STORY, RISER):
        fs = [mu.hz(m) for m in mu.chord(act1[bar], 3)]
        s.add(bar * 4, mu.pad(fs, s.dur(4.2), rng, 900, 0.8), 0.13)
        s.add(bar * 4, mu.bass(mu.hz(mu.chord(act1[bar], 2)[0]), s.dur(3.8)), 0.1)
        if bar >= 1:
            pattern = [0, 1, 2, 1, 2, 3, 2, 1]
            notes = mu.chord(act1[bar], 5)
            for k, p in enumerate(pattern):
                s.add(bar * 4 + k * 0.5, mu.music_box(mu.hz(notes[p % len(notes)]), 1.4), 0.08)
    drone = dsp.lp(dsp.osc(mu.hz(38), s.dur(RISER * 4 + 4), "saw"), 300) * dsp.adsr(s.dur(RISER * 4 + 4), 1.5, 1.0, 0.8, 2.0)
    s.add(0, drone, 0.05)

    # bar 8: the riser into the action
    rd = s.dur(4)
    riser = dsp.hp(dsp.noise(rd, rng), 1500) * np.linspace(0, 1, dsp.n_of(rd)) ** 2.5
    s.add(RISER * 4, riser, 0.25)
    s.add(RISER * 4, dsp.osc(dsp.glide(110, 440, rd, 2.0), rd, "saw") * np.linspace(0, 1, dsp.n_of(rd)) ** 2 * 0.3, 0.12)
    for k in range(16):                                   # snare roll, accelerating
        s.add(RISER * 4 + 2 + k * 0.125, mu.snare(rng), 0.12 + 0.02 * k)

    # Act 2 (bars 9-16): drums, driving bass, brass stabs on every cut
    act2 = ["Dm", "Bb", "C", "A", "Dm", "Bb", "Gm", "A"]
    for bar in range(ACTION, HIT):
        ch = act2[(bar - ACTION) % len(act2)]
        root = mu.hz(mu.chord(ch, 2)[0])
        for k in range(8):
            s.add(bar * 4 + k * 0.5, mu.bass(root, s.dur(0.45)), 0.3)
        for at, kind in [(0, "kick"), (1, "snare"), (1.5, "kick"), (2, "kick"), (3, "snare"), (3.75, "kick")]:
            s.add(bar * 4 + at, mu.kick(rng) if kind == "kick" else mu.snare(rng), 0.42)
        for k in range(8):
            s.add(bar * 4 + k * 0.5, mu.hat(rng), 0.08)
        s.add(bar * 4, mu.taiko(rng, 62), 0.5)
        for m in mu.chord(ch, 4):
            s.add(bar * 4, mu.brass(mu.hz(m), s.dur(0.6), 2600), 0.09)
            s.add(bar * 4 + 2.5, mu.brass(mu.hz(m), s.dur(0.35), 2600), 0.06)
        fs = [mu.hz(m) for m in mu.chord(ch, 3)]
        s.add(bar * 4, mu.pad(fs, s.dur(4), rng, 1500, 0.3), 0.14)
    for bar in (HIT - 2, HIT - 1):                                  # bosses: double-time taiko
        for k in range(8):
            s.add(bar * 4 + k * 0.5, mu.taiko(rng, 110 if k % 2 else 62), 0.3)

    # bar 17: the hit, then silence
    s.add(HIT * 4, mu.taiko(rng, 48) * 1.6, 0.9)
    s.add(HIT * 4, dsp.lp(dsp.noise(2.5, rng), 400) * dsp.env(2.5, 0.002, curve=3), 0.4)
    for m in mu.chord("Dm", 2):
        s.add(HIT * 4, mu.brass(mu.hz(m), s.dur(3), 900), 0.12)

    # bars 18-21: the theme in D major, a choir, the last hit on the logo
    act3 = ["D", "Bm", "G", "A"]
    for i, bar in enumerate(range(FINALE, TOTAL_BARS)):
        ch = act3[i]
        fs = [mu.hz(m) for m in mu.chord(ch, 3)]
        s.add(bar * 4, mu.pad(fs, s.dur(4.3), rng, 1400, 0.6), 0.25)
        s.add(bar * 4, mu.choir([mu.hz(m) for m in mu.chord(ch, 4)], s.dur(4.2)), 0.12)
        s.add(bar * 4, mu.bass(mu.hz(mu.chord(ch, 2)[0]), s.dur(3.8)), 0.25)
        notes = mu.chord(ch, 5)
        for k, p in enumerate([0, 1, 2, 3, 2, 1, 0, 2]):
            s.add(bar * 4 + k * 0.5, mu.music_box(mu.hz(notes[p % len(notes)]), 1.6), 0.14)
    s.add(FINALE * 4, mu.taiko(rng, 55) * 1.4, 0.7)
    out = s.finish(rng, 1.4, 0.24)[:dsp.n_of(total)]
    fade = dsp.n_of(2.0)
    out[-fade:] *= np.linspace(1, 0, fade)
    return out


def load_sfx(sid, cache):
    if sid in cache:
        return cache[sid]
    folder = os.path.join(RES, "Audio", "Sfx")
    for name in (sid + ".wav", sid + "_1.wav", sid + "_01.wav"):
        p = os.path.join(folder, name)
        if os.path.exists(p):
            sr, x = wavfile.read(p)
            x = x.astype(np.float64)
            if x.dtype.kind == "i" or np.abs(x).max() > 2:
                x = x / 32768.0
            if x.ndim > 1:
                x = x.mean(axis=1)
            if sr != SR:
                x = np.interp(np.arange(0, len(x), sr / SR), np.arange(len(x)), x)
            cache[sid] = x
            return x
    cache[sid] = None
    return None


def lay_sfx(stereo, shot, start_frame, length, at_seconds, gain, cache):
    skip = {"step", "spark_pickup", "notice", "menu_move", "talk_mira"}
    for f, sid, vol, pitch, pan in shot.sounds:
        if not (start_frame <= f < start_frame + length) or sid in skip:
            continue
        x = load_sfx(sid, cache)
        if x is None:
            continue
        if abs(pitch - 1) > 0.01:
            x = np.interp(np.arange(0, len(x), pitch), np.arange(len(x)), x)
        i = int((at_seconds + (f - start_frame) / FPS) * SR)
        end = min(len(stereo), i + len(x))
        if i >= len(stereo):
            continue
        l, r = math.cos((pan + 1) * math.pi / 4), math.sin((pan + 1) * math.pi / 4)
        stereo[i:end, 0] += x[:end - i] * vol * gain * l
        stereo[i:end, 1] += x[:end - i] * vol * gain * r


# ---------------------------------------------------------------- render

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview", action="store_true", help="960x540, faster")
    args = ap.parse_args()
    w, h = (960, 540) if args.preview else (1920, 1080)
    os.makedirs(OUT, exist_ok=True)
    total = TOTAL_BARS * BAR
    nframes = int(round(total * FPS))
    p = Painter(w, h)
    shots = {}
    plan = []
    for start, bars, kind, src, text in EDIT:
        a, b = int(round(start * BAR * FPS)), int(round((start + bars) * BAR * FPS))
        entry = {"a": a, "b": b, "kind": kind, "src": src, "text": text}
        if kind == "shot":
            shots.setdefault(src, Shot(src))
            entry["from"] = shots[src].best_window(b - a)
        plan.append(entry)

    print("Score...")
    rng = np.random.default_rng(2026)
    mono = score(total, rng)
    stereo = np.stack([mono, mono], axis=1) * 0.8
    cache = {}
    for e in plan:
        if e["kind"] == "shot":
            gain = 0.35 if e["a"] < ACTION * BAR * FPS else 0.55
            lay_sfx(stereo, shots[e["src"]], e["from"], e["b"] - e["a"], e["a"] / FPS, gain, cache)
    stereo = stereo / max(1e-6, np.abs(stereo).max()) * 0.89
    wav = os.path.join(OUT, "emberway_trailer.wav")
    wavfile.write(wav, SR, (stereo * 32767).astype(np.int16))

    import imageio_ffmpeg
    ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    mp4 = os.path.join(OUT, "emberway_trailer" + ("_preview" if args.preview else "") + ".mp4")
    cmd = [ffmpeg, "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-r", str(FPS),
           "-i", "-", "-i", wav, "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-pix_fmt", "yuv420p",
           "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-shortest", mp4]
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    print(f"Rendering {nframes} frames at {w}x{h}...")
    for fi in range(nframes):
        e = next((x for x in plan if x["a"] <= fi < x["b"]), plan[-1])
        t, dur = (fi - e["a"]) / FPS, (e["b"] - e["a"]) / FPS
        story = fi < ACTION * BAR * FPS
        if e["kind"] == "card":
            img = Image.new("RGB", (w, h), (0, 0, 0))
            if e["text"]:
                img = p.embers_over(img, fi / FPS, 0.7)
                big = e["a"] >= ACTION * BAR * FPS
                img = p.caption(img, e["text"], ease_alpha(t, dur, 0.15 if big else 0.5, 0.15 if big else 0.4),
                                96 if big else 58, 0.5, GOLD if big else CREAM, spacing=1 if big else 0)
            elif t < 0.25:                                   # the hit: a white flash fading to black
                v = int(255 * (1 - t / 0.25))
                img = Image.new("RGB", (w, h), (v, v, v))
        elif e["kind"] == "still":
            img = p.push_in(e["src"], t, dur)
            img = p.embers_over(img, fi / FPS, 0.5)
            img = p.caption(img, e["text"], ease_alpha(t, dur, 0.5, 0.4), 50, 0.92)
        elif e["kind"] in ("shot", "logo"):
            if e["kind"] == "logo":
                img = p.keyart(t, dur)
                img = p.embers_over(img, fi / FPS, 0.35)
                img = p.keyart_logo(img, min(1.0, max(0.0, (t - 0.8) / 1.0)))
                if t < 0.6:                                  # out of the black after the hit
                    img = Image.blend(Image.new("RGB", (w, h)), img, t / 0.6)
                if t > dur - 0.5:
                    img = Image.blend(img, Image.new("RGB", (w, h), (0, 0, 0)), (t - (dur - 0.5)) / 0.5)
            else:
                sh = shots[e["src"]]
                img = sh.image(e["from"] + (fi - e["a"]))
                if img.size != (w, h):
                    img = img.resize((w, h), Image.BILINEAR)
                img = p.caption(img, e["text"], ease_alpha(t, dur, 0.4, 0.4), 50, 0.92)
                if e["src"].startswith("boss") and t < 0.1:   # boss cuts punch in with a flash
                    img = Image.blend(img, Image.new("RGB", (w, h), (255, 240, 220)), 0.6 * (1 - t / 0.1))
        else:
            img = p.end_card(t)
        if story:
            img = p.bars(img, 1.0 if fi < RISER * BAR * FPS else max(0.0, 1 - (fi - RISER * BAR * FPS) / (BAR * FPS)))
            if fi < 0.8 * FPS:
                img = Image.blend(Image.new("RGB", (w, h)), img, fi / (0.8 * FPS))
        proc.stdin.write(img.tobytes())
        if fi % 150 == 0:
            print(f"  {fi}/{nframes}")
    proc.stdin.close()
    proc.wait()
    print("Wrote", mp4)


if __name__ == "__main__":
    main()
