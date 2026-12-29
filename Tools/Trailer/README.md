# Trailer and showcase media

The trailer is filmed in-engine, the way studios capture trailer footage: a build plays a scripted shot list with cheats on (perfect-parry assist, god mode, no notices), at a locked 30 fps, and writes every frame to disk. A Python script then cuts the shots to an original score.

```
shots.txt ──> Emberway.exe -showcase ──> Builds/Capture/<shot>/f_00001.jpg… + sounds.csv
                                              │
cutscene stills (Resources/Cutscenes) ────────┼──> trailer.py ──> Builds/Trailer/emberway_trailer.mp4
keyart.py ──> Builds/Trailer/keyart.png, poster.png ─┤
                                              └──> media.py   ──> Docs/Media/ (README banner, GIF, screenshots)
```

## 1. Capture
Make a build (**Emberway → Build Release**), then from the repo root:

```powershell
Builds/Emberway-1.0.0/Emberway.exe -showcase Tools/Trailer/shots.txt -captureDir Builds/Capture -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
# one shot only:  ... -shot hound_fight
```

The game window opens, plays each shot and quits. Expect ~10 minutes for all shots at 1080p (each frame is written as a JPG). Nothing is saved: the session is throwaway (`GameSession.Ephemeral`).

## 2. Edit
```powershell
pip install numpy scipy pillow imageio-ffmpeg
python Tools/Trailer/keyart.py              # the painted key art + poster (trailer.py/media.py paint it if missing)
python Tools/Trailer/trailer.py --preview   # 960x540 in ~30 s
python Tools/Trailer/trailer.py             # 1080p
python Tools/Trailer/media.py               # README banner, combat GIF, screenshots into Docs/Media
```

## Shot list (`shots.txt`)
```
shot hound_fight        # name = output folder
room Forest_02          # room scene
at 18 3                 # Mira's tile position from the room's bottom-left (floor is usually y 3)
zoom 3.375              # camera size: 3.375 close (5x pixels), 4.21875 medium (4x), 5.625 wide (3x)
dragon 1                # dragon stage 1..3, 0 = no dragon
hud off                 # hide the HUD
face left               # starting facing
ability fireball        # grant an ability for this shot
preroll 2.5             # seconds to settle before recording (boss roars)
seconds 6               # recording length
at 0.2 move 1 0         # from 0.2 s hold the stick right
at 1.0 attack           # also: jump, release jump, parry, dash, fireball
end
```

Keep Mira off thorns (`^` in the layout) and pits. Enemy attacks are parried automatically, so stand where they will attack you.

## The edit (`trailer.py`)
- `EDIT` lists the segments on a 100 BPM bar grid (one bar = 2.4 s), so every cut lands on a downbeat of the score. The cut is 15 bars (36 s): story 0–3, riser 4, action 5–10, the hit 11, key art and logo 12–13, end card 14. The section constants (`STORY`, `RISER`, `ACTION`, `HIT`, `FINALE`) drive the score, so re-timing the edit moves the music with it.
- For each gameplay shot it picks the window with the most action from `sounds.csv` (perfect parries, posture breaks and kills score highest) and mixes those sound effects under the music, panned as they were in the game.
- The score is synthesized with the `Tools/AudioGen` toolkit: D minor music box for the story, a riser, drums and brass for the action, one hit and silence, then the theme in D major under the logo.

## Key art (`keyart.py`)
The poster is an illustration, not a screenshot: Mira and the baby dragon, backlit silhouettes on a cliff, look across a misty forest valley at the realm gate glowing on the far peak, with an aurora, the moon and the two parent dragons in the sky and a trail of embers (the "ember way") winding to the gate. It is painted at 1920x1080 with numpy layers (gradients, fractal ridges, fog bands, light rays, bloom, vignette, grain) and smooth supersampled silhouettes, using the game palette. The title is set in Cinzel Bold (SIL OFL, `fonts/OFL.txt`) with wide letter spacing, a metallic gold gradient and white highlights (a thin light edge and a soft halo, no dark outline); the trailer's end card uses it too, while captions keep the game's Pixelify Sans. `keyart.png` is the clean art (the trailer pushes in on it and fades the logo in); `poster.png` has the logo; `media.py` crops the README banner from it.
