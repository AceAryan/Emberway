"""Emberway website (GitHub Pages): one static page with the key art, the trailer, features and a download button.

    python Tools/Site/build.py              # -> Builds/Site/ (open index.html to preview)
    python Tools/Site/build.py --publish    # also pushes Builds/Site to the gh-pages branch (served by GitHub Pages)

The page source is Tools/Site/index.html ({{VERSION}}, {{DOWNLOAD}}, {{REPO}} are filled in here). Assets come from
Docs/Media (media.py), Builds/Trailer (keyart.py, trailer.py) and the fonts. The site lives on its own orphan branch
so the trailer video never enters main's history; each publish replaces that branch with a single commit.
"""
import argparse
import os
import shutil
import subprocess
import sys
import tempfile

from PIL import Image

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "Tools", "Trailer"))
import keyart  # noqa: E402

SITE = os.path.join(ROOT, "Builds", "Site")
REPO = "https://github.com/AceAryan/Emberway"
VERSION = "1.0.0"
MEDIA = os.path.join(ROOT, "Docs", "Media")
TRAILER = os.path.join(ROOT, "Builds", "Trailer", "emberway_trailer.mp4")


def build():
    if os.path.isdir(SITE):
        shutil.rmtree(SITE)
    assets = os.path.join(SITE, "assets")
    os.makedirs(assets)
    art, poster = keyart.ensure()
    Image.open(art).convert("RGB").save(os.path.join(assets, "keyart.jpg"), quality=88)
    Image.open(poster).convert("RGB").resize((1280, 720), Image.LANCZOS).save(os.path.join(assets, "poster.jpg"), quality=88)
    for name in ("combat.gif", "shot_parry.jpg", "shot_forest.jpg", "shot_gloom.jpg", "shot_gate.jpg"):
        shutil.copy(os.path.join(MEDIA, name), assets)
    if not os.path.exists(TRAILER):
        sys.exit("Missing " + TRAILER + ": run python Tools/Trailer/trailer.py first")
    shutil.copy(TRAILER, assets)
    shutil.copy(keyart.TITLE_FONT, os.path.join(assets, "Cinzel.ttf"))
    shutil.copy(os.path.join(ROOT, "Assets", "_Project", "Resources", "Fonts", "PixelifySans.ttf"), assets)
    icon = Image.open(os.path.join(ROOT, "Assets", "_Project", "Resources", "Portraits", "portrait_dragon.png")).convert("RGBA")
    icon.resize((64, 64), Image.NEAREST).save(os.path.join(assets, "icon.png"))
    html = open(os.path.join(os.path.dirname(__file__), "index.html"), encoding="utf-8").read()
    html = (html.replace("{{VERSION}}", VERSION).replace("{{REPO}}", REPO)
            .replace("{{DOWNLOAD}}", f"{REPO}/releases/latest"))
    with open(os.path.join(SITE, "index.html"), "w", encoding="utf-8") as fh:
        fh.write(html)
    open(os.path.join(SITE, ".nojekyll"), "w").close()        # serve files as-is
    size = sum(os.path.getsize(os.path.join(d, f)) for d, _, fs in os.walk(SITE) for f in fs)
    print(f"Built {SITE} ({size / 1e6:.1f} MB)")


def publish():
    """Commit Builds/Site as the only commit of gh-pages (a throwaway repo in a temp folder) and force-push it."""
    url = subprocess.run(["git", "-C", ROOT, "remote", "get-url", "origin"], capture_output=True, text=True, check=True).stdout.strip()
    tmp = tempfile.mkdtemp()
    try:
        shutil.copytree(SITE, tmp, dirs_exist_ok=True)
        git = lambda *a: subprocess.run(["git", "-C", tmp, *a], check=True)
        git("init", "-q", "-b", "gh-pages")
        for key in ("user.name", "user.email"):
            value = subprocess.run(["git", "-C", ROOT, "config", key], capture_output=True, text=True).stdout.strip()
            if value:
                git("config", key, value)
        git("add", "-A")
        git("commit", "-q", "-m", f"site: Emberway v{VERSION}")
        git("push", "-q", "-f", url, "gh-pages")
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    print("Pushed gh-pages. Site: https://acearyan.github.io/Emberway/")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--publish", action="store_true")
    args = ap.parse_args()
    build()
    if args.publish:
        publish()
