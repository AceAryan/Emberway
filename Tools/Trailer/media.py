"""README / store media from the showcase capture and the painted key art.

    python Tools/Trailer/media.py      # -> Docs/Media/banner.png, social.jpg, combat.gif, shot_*.jpg

Run after a capture (Builds/Capture); the key art (keyart.py) is painted if missing. Screenshots are picked from the
sound logs: a few frames after a perfect parry or a hit, so the action is on screen.
"""
import csv
import os
import shutil
import subprocess
import tempfile

from PIL import Image

import keyart

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), "..", ".."))
CAPTURE = os.path.join(ROOT, "Builds", "Capture")
MEDIA = os.path.join(ROOT, "Docs", "Media")


def events(shot, ids):
    path = os.path.join(CAPTURE, shot, "sounds.csv")
    with open(path, newline="") as fh:
        return [int(r["frame"]) for r in csv.DictReader(fh) if r["id"] in ids]


def frame(shot, i):
    n = len([f for f in os.listdir(os.path.join(CAPTURE, shot)) if f.endswith(".jpg")])
    i = max(1, min(n, i))
    return Image.open(os.path.join(CAPTURE, shot, f"f_{i:05d}.jpg")).convert("RGB")


def screenshot(shot, ids, offset, name, fallback=60):
    hits = events(shot, ids)
    i = (hits[0] + offset) if hits else fallback
    frame(shot, i).resize((1280, 720), Image.LANCZOS).save(os.path.join(MEDIA, name), quality=88)
    print(name, shot, "frame", i)


def gif(shot, ids, seconds, name, width=480, fps=15):
    import imageio_ffmpeg
    hits = events(shot, ids)
    start = max(1, (hits[0] - 20) if hits else 1)
    tmp = tempfile.mkdtemp()
    try:
        n = int(seconds * 30)
        for k in range(0, n, 30 // fps):
            frame(shot, start + k).resize((width, width * 9 // 16), Image.LANCZOS).save(os.path.join(tmp, f"g_{k // (30 // fps):04d}.png"))
        ff = imageio_ffmpeg.get_ffmpeg_exe()
        src = os.path.join(tmp, "g_%04d.png")
        pal = os.path.join(tmp, "pal.png")
        subprocess.run([ff, "-y", "-loglevel", "error", "-framerate", str(fps), "-i", src, "-vf", "palettegen=max_colors=96", pal], check=True)
        subprocess.run([ff, "-y", "-loglevel", "error", "-framerate", str(fps), "-i", src, "-i", pal,
                        "-lavfi", "paletteuse=dither=bayer:bayer_scale=4", "-loop", "0", os.path.join(MEDIA, name)], check=True)
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    print(name, f"{os.path.getsize(os.path.join(MEDIA, name)) / 1e6:.1f} MB")


def main():
    os.makedirs(MEDIA, exist_ok=True)
    poster = Image.open(keyart.ensure()[1]).convert("RGB")
    poster.crop((0, 40, 1920, 820)).resize((1600, 650), Image.LANCZOS).save(os.path.join(MEDIA, "banner.png"))
    poster.resize((1280, 720), Image.LANCZOS).save(os.path.join(MEDIA, "poster.jpg"), quality=90)
    # GitHub social preview (Settings > General > Social preview): 2:1, 1280x640, under 1 MB
    poster.crop((0, 30, 1920, 990)).resize((1280, 640), Image.LANCZOS).save(os.path.join(MEDIA, "social.jpg"), quality=90)
    screenshot("boss_warden", {"parry_perfect"}, 9, "shot_parry.jpg")
    screenshot("hound_fight", {"hit", "swing"}, 2, "shot_forest.jpg")
    screenshot("boss_gloomwing", {"parry_perfect", "hit"}, 10, "shot_gloom.jpg")
    screenshot("the_gate", set(), 0, "shot_gate.jpg", fallback=75)
    gif("boss_warden", {"parry_perfect"}, 4.0, "combat.gif")


if __name__ == "__main__":
    main()
