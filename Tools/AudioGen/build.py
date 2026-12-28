"""Build all of Emberway's synthesized audio.

    python Tools/AudioGen/build.py            # everything
    python Tools/AudioGen/build.py parry      # only ids containing "parry"

Writes 16-bit WAVs to Assets/_Project/Resources/Audio/{Sfx,Ambience}/ with stable .meta files (normalize OFF so
the levels baked here are kept). Variants are named id_1, id_2...; the game picks one at random (Sfx.Play("id")).
Deterministic: the same code always produces the same bytes. See Docs/Systems/Audio.md.
"""
import hashlib
import os
import sys

import numpy as np
from scipy.io import wavfile

from dsp import (SR, rng, n_of, timeline, env, adsr, fade, noise, pink, osc, glide, partials, lp, hp, bp, svf,
                 resonator, formants, reverb, saturate, mix, normalize, loopable, pan)
import voice as V
import music as M

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Resources", "Audio")
SOUNDS = {}   # id -> (builder(r) -> array, peak_db, folder)


def sound(name, peak=-3.0, variants=1, folder="Sfx"):
    def deco(fn):
        SOUNDS[name] = (fn, peak, variants, folder)
        return fn
    return deco


# =====================================================================  PLAYER (Mira)

@sound("step", peak=-14, variants=4)
def step(r):
    crunch = bp(noise(0.06, r), 500, 3500) * env(0.06, 0.002, curve=6)
    leaves = 0.4 * bp(noise(0.09, r), 2500, 7000) * env(0.09, 0.01, curve=4) * r.uniform(0.3, 1)
    thump = 0.8 * osc(glide(110, 60, 0.05), 0.05) * env(0.05, 0.001, curve=4)
    return mix(thump, crunch, leaves)


@sound("jump", peak=-12)
def jump(r):
    d = 0.16
    whoosh = svf(noise(d, r), glide(500, 1800, d), q=1.2) * env(d, 0.02, curve=2)
    push = 0.5 * bp(noise(0.04, r), 400, 2000) * env(0.04, 0.001, curve=5)
    return mix(push, whoosh)


@sound("land", peak=-9)
def land(r):
    thud = osc(glide(90, 45, 0.12), 0.12) * env(0.12, 0.001, curve=5)
    dirt = 0.6 * lp(noise(0.1, r), 1800) * env(0.1, 0.001, curve=6)
    return mix(thud, dirt)


@sound("dash", peak=-7, variants=2)
def dash(r):
    d = 0.24
    air = svf(noise(d, r), glide(2600, 500, d, curve=0.7), q=1.5) * env(d, 0.01, curve=2.5)
    swirl = 0.3 * svf(noise(d, r), glide(5000, 1500, d), q=4) * env(d, 0.02, curve=3)
    return reverb(mix(air, swirl), r, 0.15, 0.15)


@sound("swing", peak=-8, variants=3)
def swing(r):
    d = r.uniform(0.13, 0.17)
    cut = glide(900, 4200, d * 0.4)
    cut = np.concatenate([cut, glide(4200, 700, d * 0.6)])[: n_of(d)]
    s = svf(noise(d, r), cut, q=2.5) * env(d, 0.03, curve=2)
    return reverb(s, r, 0.12, 0.12)


@sound("hit", peak=-4, variants=3)
def hit(r):
    thump = osc(glide(160, 70, 0.1), 0.1) * env(0.1, 0.001, curve=4)
    crunch = 0.7 * bp(noise(0.07, r), 700, 3500) * env(0.07, 0.0005, curve=7)
    click = 0.35 * bp(noise(0.006, r), 2500, 6000)
    return lp(saturate(mix(thump * 1.2, crunch, click), 1.8), 5500)


@sound("hurt", peak=-4)
def hurt(r):
    thump = osc(glide(120, 50, 0.18), 0.18) * env(0.18, 0.001, curve=4)
    crunch = bp(noise(0.12, r), 400, 3000) * env(0.12, 0.001, curve=6)
    gasp = 0.5 * V.grunt(r, base=260, d=0.13, vowel="a")
    sting = 0.25 * osc(glide(700, 420, 0.25), 0.25, "saw") * env(0.25, 0.005, curve=4)
    return mix(saturate(mix(thump, crunch), 1.5), (gasp, 0.02), lp(sting, 2000))


@sound("death", peak=-5)
def death(r):
    fall = 0.6 * osc(glide(330, 80, 1.0), 1.0, "tri") * env(1.0, 0.01, curve=2)
    thud = osc(glide(80, 40, 0.3), 0.3) * env(0.3, 0.001, curve=4)
    return reverb(mix(lp(fall, 1200), (thud, 0.55)), r, 0.6, 0.3)


@sound("parry_perfect", peak=-2)
def parry_perfect(r):
    # A bright metallic "shing" that rings: the reward sound. Inharmonic partials + a sharp click.
    # 5.6: heavier. A blade-on-blade clash (sharp click + bright inharmonic ring), a sub "thoom" you feel,
    # a shimmer tail that keeps ringing through the hit-stop, and a fast rising sparkle: "you got it".
    ring = partials(1250, [1, 2.76, 5.40, 8.93, 1.5], [1, 0.6, 0.35, 0.2, 0.3], [0.9, 0.5, 0.3, 0.15, 0.6], 1.4, r=r)
    shimmer = 0.18 * partials(3300, [1, 1.007, 1.5], [1, 1, 0.4], [0.7, 0.7, 0.4], 1.4)
    click = 1.0 * hp(noise(0.012, r), 2500) * env(0.012, 0.0002, curve=4)
    body = 0.55 * osc(glide(240, 110, 0.12), 0.12) * env(0.12, 0.001, curve=4)
    sub = 0.75 * osc(glide(90, 42, 0.32), 0.32) * env(0.32, 0.002, curve=3)
    sparkle = 0.12 * osc(glide(2400, 4200, 0.18), 0.18, "tri") * env(0.18, 0.01, curve=2)
    return reverb(mix(click, ring * env(1.4, 0.0005, curve=2.5), shimmer, body, sub, (sparkle, 0.04)),
                  r, 0.6, 0.28, damp=7000)


@sound("parry_ready", peak=-14, variants=3)
def parry_ready(r):
    # 5.6: the press registered. A short, soft air swish with a faint metal tick (the blade turning).
    d = 0.11
    swish = bp(noise(d, r), 1800, 6500) * env(d, 0.02, curve=2.5)
    tick = 0.25 * partials(3100, [1, 2.4], [1, 0.4], [0.05, 0.03], 0.06, r=r)
    return mix(swish, (tick, 0.015))


@sound("parry_imperfect", peak=-4)
def parry_imperfect(r):
    clank = partials(420, [1, 2.3, 3.9, 6.1], [1, 0.7, 0.4, 0.3], [0.18, 0.1, 0.07, 0.05], 0.4, r=r)
    thud = 0.7 * osc(glide(140, 70, 0.1), 0.1) * env(0.1, 0.001, curve=4)
    grit = 0.5 * bp(noise(0.08, r), 800, 4000) * env(0.08, 0.001, curve=6)
    return reverb(saturate(mix(clank, thud, grit), 1.5), r, 0.25, 0.15)


@sound("posture_break", peak=-2)
def posture_break(r):
    gong = partials(180, [1, 1.59, 2.14, 2.95, 4.1], [1, 0.8, 0.6, 0.4, 0.3], [1.4, 1.0, 0.7, 0.5, 0.3], 1.8, r=r)
    crack = bp(noise(0.12, r), 1500, 8000) * env(0.12, 0.0005, curve=5)
    boom = osc(glide(70, 35, 0.6), 0.6) * env(0.6, 0.002, curve=3)
    return reverb(mix(crack, gong * 0.7, boom), r, 0.8, 0.3)


@sound("rest", peak=-6)
def rest(r):
    # Warm bells rising: you're safe. (C major pentatonic)
    notes = [523.25, 659.25, 783.99, 1046.5]
    parts = []
    for i, f in enumerate(notes):
        b = partials(f, [1, 2, 3.01, 4.2], [1, 0.4, 0.2, 0.08], [1.4, 0.8, 0.5, 0.3], 1.6, r=r)
        parts.append((b * env(1.6, 0.003, curve=3) * (0.8 + 0.07 * i), 0.14 * i))
    return reverb(mix(*parts), r, 1.0, 0.35, damp=6000)


@sound("respawn", peak=-9)
def respawn(r):
    d = 1.0
    sh = svf(noise(d, r), glide(600, 4000, d), q=6) * adsr(d, 0.4, 0.2, 0.7, 0.4)
    tone = 0.4 * osc(glide(330, 660, d), d, "sine") * adsr(d, 0.5, 0.1, 0.8, 0.4)
    return reverb(mix(sh, tone), r, 0.8, 0.4)


# =====================================================================  TELEGRAPHS (parry cues)

@sound("glint_parry", peak=-5)
def glint_parry(r):
    # The "press parry NOW" cue. High, clean, short: cuts through everything.
    t = partials(2637, [1, 1.5, 2.0], [1, 0.35, 0.2], [0.25, 0.12, 0.08], 0.45)
    tick = 0.4 * hp(noise(0.004, r), 6000)
    return reverb(mix(tick, t * env(0.45, 0.001, curve=3)), r, 0.3, 0.2, damp=9000)


@sound("glint_danger", peak=-5)
def glint_danger(r):
    # Unblockable: low, rough, ominous double pulse. "Don't parry - get away."
    d = 0.4
    tt = timeline(d)
    tone = osc(196, d, "saw") * 0.6 + osc(207.6, d, "saw") * 0.6     # dissonant pair
    trem = 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 7.5 * tt))         # two hard pulses
    s = lp(tone, 1400) * trem * env(d, 0.003, curve=1.5)
    return reverb(saturate(s, 2.0), r, 0.3, 0.2)


@sound("alert", peak=-10)
def alert(r):
    s = osc(glide(700, 1400, 0.08), 0.08, "tri") * env(0.08, 0.002, curve=2)
    return mix(s, (0.8 * osc(1400, 0.1, "tri") * env(0.1, 0.002, curve=3), 0.07))


# =====================================================================  HOUND

@sound("hound_bark", peak=-4, variants=3)
def hound_bark(r):
    first = V.bark(r)
    if r.random() < 0.6:
        return reverb(mix(first, (V.bark(r, 300), len(first) / SR + r.uniform(0.06, 0.12))), r, 0.35, 0.2)
    return reverb(first, r, 0.35, 0.2)


@sound("hound_growl", peak=-8, variants=2)
def hound_growl(r):
    return reverb(V.growl(r, r.uniform(0.9, 1.4)), r, 0.3, 0.15)


@sound("hound_sniff", peak=-14, variants=2)
def hound_sniff(r):
    return V.sniff(r)


@sound("hound_lunge", peak=-5)
def hound_lunge(r):
    return reverb(V.snarl(r), r, 0.25, 0.15)


@sound("hound_death", peak=-6)
def hound_death(r):
    return reverb(V.whine(r), r, 0.4, 0.2)


# =====================================================================  HUNTERS (trapper / gunner)

@sound("hunter_mutter", peak=-9, variants=6)
def hunter_mutter(r):
    a = V.mutter(r, base=r.uniform(105, 125), question=r.random() < 0.3)
    if r.random() < 0.4:   # a short exchange: answer from a second, lower voice
        b = V.mutter(r, base=r.uniform(90, 100), syllables=int(r.integers(2, 4)))
        a = mix(a, (b * 0.8, len(a) / SR + r.uniform(0.2, 0.4)))
    return reverb(a, r, 0.35, 0.18)


@sound("hunter_whistle", peak=-12, variants=3)
def hunter_whistle(r):
    return reverb(V.whistle(r), r, 0.6, 0.25)


@sound("hunter_laugh", peak=-10, variants=2)
def hunter_laugh(r):
    parts, t = [], 0.0
    base = r.uniform(120, 140)
    for i in range(int(r.integers(3, 6))):
        g = V.grunt(r, base * (1.15 - 0.05 * i), d=r.uniform(0.08, 0.11), vowel="a")
        parts.append((g * (1 - 0.1 * i), t))
        t += r.uniform(0.12, 0.16)
    return reverb(mix(*parts), r, 0.35, 0.18)


@sound("hunter_alert", peak=-4, variants=3)
def hunter_alert(r):
    word = [("h", "e", ""), ("", "o", ""), ("h", "a", "")][int(r.integers(0, 3))]
    return reverb(V.shout(r, r.uniform(165, 190), word), r, 0.45, 0.25)


@sound("hunter_grunt", peak=-7, variants=3)
def hunter_grunt(r):
    return reverb(V.grunt(r, r.uniform(110, 140), d=r.uniform(0.12, 0.2), vowel=r.choice(["@", "u", "a"])), r, 0.25, 0.12)


@sound("hunter_death", peak=-5)
def hunter_death(r):
    return reverb(V.scream(r), r, 0.6, 0.25)


@sound("atk_throw", peak=-7)
def atk_throw(r):
    d = 0.3
    whoosh = svf(noise(d, r), glide(700, 2200, d), q=1.5) * env(d, 0.02, curve=2)
    tt = timeline(d)
    flap = 0.4 * bp(noise(d, r), 300, 1500) * (0.5 + 0.5 * np.sin(2 * np.pi * 18 * tt)) * env(d, 0.02, curve=2)
    return mix(V.grunt(r, 130, 0.12) * 0.6, (whoosh + flap, 0.05))


@sound("atk_club", peak=-6)
def atk_club(r):
    d = 0.22
    s = svf(noise(d, r), glide(400, 1600, d), q=1.2) * env(d, 0.04, curve=2.5)
    return mix(V.grunt(r, 115, 0.14, "u") * 0.7, (s, 0.02))


# Windups (start of an attack's telegraph): "something is coming". The glint sound is the timing cue.

@sound("windup_shoot", peak=-9)
def windup_shoot(r):
    c1 = mix(partials(2200, [1, 1.7, 2.9], [1, 0.6, 0.4], [0.03, 0.02, 0.015], 0.06), 0.4 * hp(noise(0.01, r), 3000))
    c2 = partials(1700, [1, 2.2, 3.4], [1, 0.6, 0.4], [0.04, 0.03, 0.02], 0.08)
    return mix(c1, (c2, 0.12))


@sound("windup_blast", peak=-6)
def windup_blast(r):
    cock = windup_shoot(r)
    d = 0.5
    hiss = 0.5 * bp(noise(d, r), 3000, 9000) * adsr(d, 0.3, 0.1, 0.8, 0.1)   # powder fizzing
    return mix(cock, (hiss, 0.15), (0.5 * V.grunt(r, 100, 0.2, "u"), 0.0))


@sound("windup_lunge", peak=-8)
def windup_lunge(r):
    return V.growl(r, 0.45, 110)


@sound("windup_throw", peak=-11)
def windup_throw(r):
    d = 0.5
    tt = timeline(d)
    swirl = bp(noise(d, r), 400, 1600) * (0.5 + 0.5 * np.sin(2 * np.pi * 6 * tt)) * adsr(d, 0.2, 0.1, 0.8, 0.1)
    return swirl


@sound("windup_club", peak=-10)
def windup_club(r):
    return V.grunt(r, 105, 0.3, "u")


@sound("atk_shoot", peak=-3)
def atk_shoot(r):
    crack = hp(noise(0.03, r), 1500) * env(0.03, 0.0002, curve=6)
    boom = osc(glide(110, 45, 0.35), 0.35) * env(0.35, 0.001, curve=3.5)
    body = lp(noise(0.25, r), 900) * env(0.25, 0.001, curve=5)
    return reverb(saturate(mix(crack, boom, body * 0.7), 2.5), r, 0.9, 0.3)


@sound("atk_blast", peak=-1)
def atk_blast(r):
    crack = hp(noise(0.05, r), 1000) * env(0.05, 0.0002, curve=5)
    boom = osc(glide(80, 30, 0.7), 0.7) * env(0.7, 0.001, curve=3)
    roar = lp(noise(0.6, r), 1500) * env(0.6, 0.002, curve=4)
    debris = 0.3 * bp(noise(0.5, r), 2000, 7000) * (r.random(n_of(0.5)) > 0.985) * env(0.5, 0.05, curve=2)
    return reverb(saturate(mix(crack, boom * 1.2, roar, (debris, 0.1)), 3.0), r, 1.2, 0.35)


@sound("atk_lunge", peak=-6)
def atk_lunge(r):
    d = 0.2
    return svf(noise(d, r), glide(600, 2000, d), q=1.4) * env(d, 0.01, curve=2)


@sound("net_snare", peak=-6)
def net_snare(r):
    rope = 0.6 * bp(noise(0.25, r), 300, 1800) * env(0.25, 0.005, curve=3)
    creak = 0.4 * osc(glide(180, 260, 0.2), 0.2, "saw") * env(0.2, 0.01, curve=2)
    return mix(rope, lp(creak, 1200))


@sound("reflect", peak=-5)
def reflect(r):
    ping = osc(glide(3200, 1800, 0.25), 0.25) * env(0.25, 0.0005, curve=3)
    return reverb(mix(0.6 * hp(noise(0.005, r), 4000), ping), r, 0.5, 0.25)


@sound("poof", peak=-9)
def poof(r):
    d = 0.35
    return svf(noise(d, r), glide(2500, 300, d), q=0.8, mode="low") * env(d, 0.005, curve=3)


# =====================================================================  DRAGON

@sound("dragon_chirp", peak=-10, variants=4)
def dragon_chirp(r):
    return reverb(V.chirps(r, int(r.integers(1, 4)), base=r.uniform(1500, 1900)), r, 0.3, 0.15)


@sound("dragon_cheer", peak=-7)
def dragon_cheer(r):
    c = V.chirps(r, 5, base=1800, gap=(0.02, 0.05))
    sparkle = 0.3 * partials(3500, [1, 1.33, 1.5], [1, 0.7, 0.5], [0.3, 0.25, 0.2], 0.6, r=r)
    return reverb(mix(c, (sparkle, 0.25)), r, 0.4, 0.2)


@sound("dragon_cry", peak=-8, variants=2)
def dragon_cry(r):
    # Caught in the net: sad, falling chirps. Plays on repeat so you can FIND it by ear.
    return reverb(V.chirps(r, int(r.integers(2, 4)), base=r.uniform(1400, 1700), gap=(0.08, 0.14), up=False), r, 0.6, 0.3)


@sound("net_cut", peak=-5)
def net_cut(r):
    snip = 0.8 * hp(noise(0.02, r), 3000) * env(0.02, 0.0005, curve=4)
    release = svf(noise(0.3, r), glide(600, 3000, 0.3), q=1.5) * env(0.3, 0.01, curve=2.5)
    return mix(snip, (release * 0.7, 0.02), (snip * 0.6, 0.06))


@sound("freed", peak=-5)
def freed(r):
    # Little fanfare: the dragon is free.
    notes = [(587.33, 0.0), (739.99, 0.12), (880.0, 0.24), (1174.66, 0.36), (1174.66, 0.62)]
    parts = []
    for f, t in notes:
        b = partials(f, [1, 2, 3.01], [1, 0.35, 0.15], [0.9, 0.5, 0.3], 1.1, r=r) * env(1.1, 0.003, curve=3)
        parts.append((b, t))
    return reverb(mix(*parts), r, 1.0, 0.35, damp=6500)


# =====================================================================  WORLD / UI

@sound("door", peak=-12)
def door(r):
    d = 0.4
    return svf(pink(d, r), glide(300, 1200, d, curve=0.5), q=0.9) * adsr(d, 0.15, 0.1, 0.6, 0.15)


@sound("hearth_ignite", peak=-6)
def hearth_ignite(r):
    d = 0.8
    whoomp = svf(noise(d, r), glide(200, 2200, d, curve=0.4), q=0.8, mode="low") * adsr(d, 0.12, 0.2, 0.4, 0.45)
    crackles = crackle_bed(r, d, density=40) * 0.6
    return mix(whoomp, crackles)


def crackle_bed(r, d, density=12):
    """Fire: random sharp pops on a soft roar."""
    n = n_of(d)
    out = 0.15 * lp(pink(d, r), 700)
    for _ in range(int(density * d)):
        i = int(r.integers(0, max(1, n - n_of(0.02))))
        L = n_of(r.uniform(0.003, 0.012))
        pop = hp(r.standard_normal(L), r.uniform(1500, 4000)) * np.exp(-np.linspace(0, 6, L)) * r.uniform(0.3, 1)
        out[i:i + L] += pop
    return out


@sound("hearth_loop", peak=-10)
def hearth_loop(r):
    return loopable(crackle_bed(r, 7.0, density=10), 1.0)


@sound("notice", peak=-16)
def notice(r):
    a = partials(1318.5, [1, 2.0], [1, 0.25], [0.4, 0.2], 0.6) * env(0.6, 0.003, curve=3)
    b = partials(1975.5, [1, 2.0], [1, 0.25], [0.5, 0.2], 0.7) * env(0.7, 0.003, curve=3)
    return reverb(mix(a, (b, 0.09)), r, 0.6, 0.3)


@sound("hint", peak=-13)
def hint(r):
    parts = []
    for i, f in enumerate([987.77, 1318.5, 1567.98]):
        parts.append((partials(f, [1, 2.0], [1, 0.3], [0.5, 0.2], 0.8) * env(0.8, 0.003, curve=3), 0.11 * i))
    return reverb(mix(*parts), r, 0.7, 0.3)


@sound("story", peak=-18)
def story(r):
    d = 1.6
    pad = sum(osc(f, d, "sine") for f in (220, 329.63, 440.0)) * adsr(d, 0.5, 0.3, 0.6, 0.7)
    return reverb(lp(pad, 2000), r, 1.0, 0.4)


@sound("thorns", peak=-6)
def thorns(r):
    prick = bp(noise(0.05, r), 2500, 9000) * env(0.05, 0.0005, curve=5)
    rustle = 0.5 * bp(noise(0.2, r), 1500, 5000) * env(0.2, 0.005, curve=3)
    return mix(prick, rustle)


@sound("save", peak=-14)
def save(r):
    return partials(1567.98, [1, 2.0, 3.0], [1, 0.3, 0.1], [0.6, 0.3, 0.2], 0.8) * env(0.8, 0.003, curve=3)


# =====================================================================  PROGRESSION (Phase 6)

@sound("fireball_cast", peak=-6, variants=2)
def fireball_cast(r):
    d = 0.45
    whoosh = svf(noise(d, r), glide(600, 2400, d, curve=0.6), q=1.2) * env(d, 0.02, curve=3)
    roar = 0.6 * lp(saturate(osc(glide(140, 90, d), d, "saw"), 2.5), 900) * env(d, 0.01, curve=4)
    crackle = 0.25 * crackle_bed(r, d, density=40)
    return reverb(mix(whoosh, roar, crackle), r, 0.25, 0.2)


@sound("fireball_hit", peak=-5, variants=2)
def fireball_hit(r):
    d = 0.6
    boom = lp(noise(d, r), 700) * env(d, 0.002, curve=6)
    thump = osc(glide(120, 45, 0.25), 0.25) * env(0.25, 0.001, curve=5)
    sizzle = 0.4 * hp(noise(d, r), 3000) * env(d, 0.01, curve=3)
    return reverb(mix(boom, thump, sizzle), r, 0.3, 0.25)


@sound("burn", peak=-6)
def burn(r):
    d = 1.6
    rush = svf(noise(d, r), glide(300, 1500, d, curve=0.5), q=0.8) * adsr(d, 0.15, 0.4, 0.6, 0.8)
    crack = 0.7 * crackle_bed(r, d, density=30)
    return reverb(mix(rush, crack), r, 0.4, 0.25)


@sound("spark_pickup", peak=-14, variants=3)
def spark_pickup(r):
    f = r.choice([1567.98, 1760.0, 1975.5, 2093.0])
    return partials(f, [1, 2.0, 3.0], [1, 0.3, 0.1], [0.15, 0.08, 0.05], 0.25) * env(0.25, 0.002, curve=4)


@sound("shard_pickup", peak=-9)
def shard_pickup(r):
    parts = [(partials(f, [1, 2.0, 2.76], [1, 0.4, 0.2], [0.7, 0.4, 0.3], 1.0) * env(1.0, 0.003, curve=3), 0.09 * i)
             for i, f in enumerate([783.99, 987.77, 1174.66, 1567.98])]
    return reverb(mix(*parts), r, 0.8, 0.35)


@sound("ability_get", peak=-6)
def ability_get(r):
    d = 2.6
    chord = sum(osc(f, d, "tri") for f in (261.63, 329.63, 392.0, 523.25)) * adsr(d, 0.3, 0.6, 0.5, 1.4)
    shimmer = mix(*[
                      (partials(f, [1, 2.0], [1, 0.3], [0.8, 0.3], 1.2) * env(1.2, 0.003, curve=3), 0.12 * i)
                      for i, f in enumerate([1046.5, 1318.5, 1567.98, 2093.0])])
    whoosh = 0.3 * svf(noise(1.0, r), glide(400, 3000, 1.0), q=1.0) * env(1.0, 0.4, curve=2)
    return reverb(mix(lp(chord, 3000) * 0.5, (shimmer, 0.2), whoosh), r, 1.2, 0.4)


@sound("skill_buy", peak=-8)
def skill_buy(r):
    a = partials(659.25, [1, 2.0, 3.0], [1, 0.4, 0.2], [0.5, 0.3, 0.2], 0.7) * env(0.7, 0.003, curve=3)
    b = partials(987.77, [1, 2.0, 3.0], [1, 0.4, 0.2], [0.6, 0.3, 0.2], 0.9) * env(0.9, 0.003, curve=3)
    whump = 0.6 * osc(glide(200, 90, 0.2), 0.2) * env(0.2, 0.002, curve=4)
    return reverb(mix(whump, a, (b, 0.08)), r, 0.6, 0.3)


@sound("menu_move", peak=-18)
def menu_move(r):
    return bp(noise(0.035, r), 1800, 5000) * env(0.035, 0.001, curve=5) + 0.5 * osc(1200, 0.035) * env(0.035, 0.001, curve=6)


@sound("menu_select", peak=-14)
def menu_select(r):
    return mix(osc(880, 0.12, "tri") * env(0.12, 0.002, curve=4), (osc(1320, 0.14, "tri") * env(0.14, 0.002, curve=4), 0.05))


@sound("menu_back", peak=-15)
def menu_back(r):
    return mix(osc(1320, 0.1, "tri") * env(0.1, 0.002, curve=4), (osc(880, 0.14, "tri") * env(0.14, 0.002, curve=4), 0.05))


@sound("menu_open", peak=-14)
def menu_open(r):
    return reverb(svf(noise(0.5, r), glide(300, 1800, 0.5), q=1.5) * adsr(0.5, 0.15, 0.1, 0.5, 0.25), r, 0.5, 0.3)


@sound("fizzle", peak=-12)
def fizzle(r):
    return hp(noise(0.3, r), 2000) * env(0.3, 0.005, curve=4) * (0.5 + 0.5 * osc(31, 0.3))


@sound("wings", peak=-9, variants=2)
def wings(r):
    d = 0.32
    flap = bp(noise(d, r), 300, 1600) * np.abs(osc(9.5, d)) * env(d, 0.01, curve=2.5)
    puff = 0.5 * svf(noise(d, r), glide(1200, 3500, d), q=1.5) * env(d, 0.005, curve=4)
    return mix(flap, puff)


@sound("mend", peak=-9)
def mend(r):
    d = 1.0
    rise = sum(osc(glide(f, f * 1.5, d), d, "sine") for f in (392.0, 493.88, 587.33)) * adsr(d, 0.3, 0.3, 0.4, 0.4)
    return reverb(rise * 0.5, r, 0.8, 0.4)


@sound("evolve", peak=-6)
def evolve(r):
    d = 2.2
    swell = svf(noise(d, r), glide(200, 4000, d, curve=0.7), q=2.0) * adsr(d, 1.2, 0.3, 0.6, 0.6)
    roar = 0.5 * lp(saturate(osc(glide(180, 260, d), d, "saw"), 2.0), 1500) * adsr(d, 0.8, 0.5, 0.5, 0.8)
    bell = partials(523.25, [1, 2.0, 3.0], [1, 0.4, 0.2], [1.0, 0.6, 0.3], 1.4) * env(1.4, 0.003, curve=3)
    return reverb(mix(swell, roar, (bell, 1.0)), r, 1.0, 0.4)


@sound("jar_break", peak=-6)
def jar_break(r):
    d = 0.4
    smash = bp(noise(d, r), 800, 6000) * env(d, 0.001, curve=7)
    clinks = mix(*[(partials(r.uniform(1800, 3200), [1, 2.7], [1, 0.4], [0.08, 0.04], 0.12) * env(0.12, 0.001, curve=4), r.uniform(0.02, 0.2))
                   for _ in range(5)])
    return mix(smash, clinks * 0.5)


# =====================================================================  AMBIENCE (stereo loops)

def birds(r, d, count, pan_range=0.9):
    """Random bird calls across the stereo field."""
    n = n_of(d)
    out = np.zeros((n, 2))
    for _ in range(count):
        kind = r.integers(0, 3)
        if kind == 0:     # two-note call
            f = r.uniform(2500, 4200)
            call = mix(V.chirp(r, f, 0.09), (V.chirp(r, f * 0.84, 0.12, up=False), 0.13))
        elif kind == 1:   # trill
            call = V.chirps(r, int(r.integers(4, 9)), base=r.uniform(3000, 4500), gap=(0.01, 0.025))
        else:             # soft coo (lower)
            dd = 0.35
            call = osc(glide(600, 520, dd), dd) * env(dd, 0.05, curve=2) * 0.8
            call = mix(call, (call, 0.45))
        call = call * r.uniform(0.15, 0.4)
        i = int(r.integers(0, max(1, n - len(call))))
        out[i:i + len(call)] += pan(call, r.uniform(-pan_range, pan_range))
    return out


@sound("amb_forest", peak=-12, folder="Ambience")
def amb_forest(r):
    d = 41.0
    tt = timeline(d)
    wind = np.stack([lp(pink(d, r), 500), lp(pink(d, r), 500)], 1)
    gust = (0.6 + 0.4 * np.sin(2 * np.pi * tt / 13.0) * np.sin(2 * np.pi * tt / 7.3 + 1))[:, None]
    leaves = np.stack([bp(pink(d, r), 2000, 6000), bp(pink(d, r), 2000, 6000)], 1) * 0.08
    leaves *= np.clip(gust - 0.6, 0, 1) * 2
    bed = wind * gust * 0.5 + leaves
    b = birds(r, d, 22)
    x = reverb(bed + b, r, 0.8, 0.2, stereo=True)[: n_of(d)]
    return loopable(x, 1.0)


@sound("amb_cave", peak=-13, folder="Ambience")
def amb_cave(r):
    d = 41.0
    tt = timeline(d)
    drone = sum(osc(f, d) * a for f, a in ((55, 0.5), (55.4, 0.4), (82.5, 0.25), (110.3, 0.12)))
    drone *= 0.6 + 0.4 * np.sin(2 * np.pi * tt / 11.0)
    air = lp(pink(d, r), 250) * 0.6
    bed = np.stack([drone + air, drone * 0.95 + lp(pink(d, r), 250) * 0.6], 1) * 0.35
    n = n_of(d)
    drips = np.zeros((n, 2))
    for _ in range(18):
        f = r.uniform(900, 2200)
        dd = 0.12
        drop = osc(glide(f, f * 1.6, dd), dd) * env(dd, 0.001, curve=4) * r.uniform(0.15, 0.4)
        i = int(r.integers(0, n - len(drop)))
        drips[i:i + len(drop)] += pan(drop, r.uniform(-0.8, 0.8))
    x = reverb(bed + reverb(drips, r, 1.5, 0.6, stereo=True)[:n], r, 1.2, 0.15, stereo=True)[:n]
    return loopable(x, 1.0)


# =====================================================================  PHASE 7: BIOME CREATURES, BOSSES, ARENAS


def thud(r, f0=90, f1=40, d=0.4, grit=0.6):
    boom = osc(glide(f0, f1, d), d) * env(d, 0.001, curve=3.5)
    body = lp(noise(d * 0.6, r), 700) * env(d * 0.6, 0.001, curve=5) * grit
    return mix(boom, body)


def rubble(r, d=0.6, count=26, lo=1200, hi=5000):
    n = n_of(d)
    out = np.zeros(n)
    for _ in range(count):
        dd = r.uniform(0.02, 0.06)
        g = bp(noise(dd, r), lo, hi) * env(dd, 0.0005, curve=5) * r.uniform(0.2, 1.0)
        i = int(r.integers(0, n - len(g))) if r.random() < 0.7 else int(r.integers(0, n // 3))
        out[i:i + len(g)] += g
    return out * env(d, 0.01, curve=1.5)


def flutter(r, d=0.5, rate=22, lo=200, hi=1400):
    tt = timeline(d)
    beat = np.clip(np.sin(2 * np.pi * rate * tt), 0, 1) ** 2
    return bp(noise(d, r), lo, hi) * beat


def bubble(r, f=None):
    f = f or r.uniform(180, 420)
    dd = r.uniform(0.05, 0.11)
    return osc(glide(f, f * 2.2, dd, curve=0.6), dd) * env(dd, 0.003, curve=3)


def hiss(r, d=0.6, lo=2500, hi=9000):
    return bp(noise(d, r), lo, hi) * adsr(d, 0.02, 0.1, 0.7, d * 0.6)


# ---- shellback (armoured beetle)

@sound("shell_click", peak=-12, variants=3)
def shell_click(r):
    clicks = [(partials(r.uniform(1800, 2600), [1, 2.3, 3.7], [1, 0.5, 0.3], [0.01, 0.008, 0.006], 0.03), i * r.uniform(0.05, 0.09))
              for i in range(int(r.integers(2, 5)))]
    return mix(*clicks)


@sound("shell_block", peak=-4, variants=2)
def shell_block(r):
    ring = partials(r.uniform(620, 760), [1, 2.76, 5.4, 8.9], [1, 0.5, 0.35, 0.2], [0.25, 0.15, 0.08, 0.05], 0.4, r=r, detune=0.01)
    knock = lp(noise(0.04, r), 1500) * env(0.04, 0.0005, curve=5)
    return reverb(mix(knock, ring * 0.7), r, 0.4, 0.2)


@sound("shell_crack", peak=-5)
def shell_crack(r):
    snap = hp(noise(0.05, r), 1500) * env(0.05, 0.0003, curve=6)
    return reverb(mix(snap, (rubble(r, 0.4, 14, 1500, 6000), 0.02), (thud(r, 140, 60, 0.25, 0.4) * 0.6, 0.0)), r, 0.4, 0.2)


@sound("windup_ram", peak=-9)
def windup_ram(r):
    d = 0.6
    tt = timeline(d)
    scrape = bp(noise(d, r), 600, 2400) * (0.5 + 0.5 * np.sin(2 * np.pi * 9 * tt)) * adsr(d, 0.1, 0.1, 0.8, 0.1)
    return mix(scrape, (shell_click(r) * 0.6, 0.0))


@sound("atk_ram", peak=-6)
def atk_ram(r):
    d = 0.5
    rush = svf(noise(d, r), glide(300, 900, d), q=1.0) * adsr(d, 0.03, 0.1, 0.7, 0.2)
    return mix(rush, (thud(r, 110, 50, 0.3) * 0.5, 0.0))


# ---- cave bat

@sound("bat_screech", peak=-8, variants=3)
def bat_screech(r):
    return reverb(V.chirps(r, int(r.integers(2, 4)), r.uniform(2600, 3400), up=r.random() < 0.5), r, 0.5, 0.3)


@sound("bat_death", peak=-8)
def bat_death(r):
    d = 0.35
    s = osc(glide(3200, 900, d), d, "saw") * env(d, 0.005, curve=2)
    return reverb(mix(bp(s, 800, 5000) * 0.6, (flutter(r, 0.3, 30, 300, 2000) * 0.5, 0.05)), r, 0.6, 0.3)


@sound("windup_swoop", peak=-10)
def windup_swoop(r):
    return mix(flutter(r, 0.5, 24, 300, 1800), (V.chirp(r, 2900, 0.12, up=True) * 0.6, 0.3))


@sound("atk_swoop", peak=-7)
def atk_swoop(r):
    d = 0.45
    return svf(noise(d, r), glide(500, 2600, d), q=1.6) * env(d, 0.05, curve=2)


# ---- cinder spitter (lava slug)

@sound("lava_bubble", peak=-12, variants=3)
def lava_bubble(r):
    parts = [(bubble(r) * r.uniform(0.4, 1.0), r.uniform(0, 0.5)) for _ in range(int(r.integers(3, 7)))]
    return lp(mix(*parts, lp(noise(0.7, r), 300) * 0.2 * adsr(0.7, 0.1, 0.1, 0.8, 0.3)), 2500)


@sound("lava_hiss", peak=-6)
def lava_hiss(r):
    return reverb(mix(hiss(r, 0.9, 1500, 8000), (lava_bubble(r) * 0.5, 0.0)), r, 0.5, 0.2)


@sound("windup_spit", peak=-10)
def windup_spit(r):
    d = 0.5
    gurgle = lp(noise(d, r), 500) * (0.6 + 0.4 * np.sin(2 * np.pi * 14 * timeline(d))) * adsr(d, 0.25, 0.05, 0.9, 0.05)
    return mix(gurgle, (bubble(r, 260), 0.2), (bubble(r, 330), 0.35))


@sound("atk_spit", peak=-6)
def atk_spit(r):
    pop = osc(glide(500, 140, 0.12), 0.12) * env(0.12, 0.002, curve=4)
    return mix(pop, (hiss(r, 0.3, 2000, 7000) * 0.5, 0.02))


@sound("windup_burst", peak=-8)
def windup_burst(r):
    d = 0.7
    rise = lp(noise(d, r), 900) * adsr(d, 0.6, 0.05, 1.0, 0.05)
    return mix(rise * 0.7, *[(bubble(r) * 0.7, t) for t in (0.1, 0.25, 0.38, 0.5, 0.58, 0.64)])


@sound("atk_burst", peak=-3)
def atk_burst(r):
    blast = lp(noise(0.5, r), 1800) * env(0.5, 0.002, curve=4)
    return reverb(saturate(mix(thud(r, 90, 35, 0.5), blast, (hiss(r, 0.6) * 0.5, 0.05)), 2.0), r, 0.7, 0.25)


# ---- Gloomwing (giant moth)

@sound("moth_flutter", peak=-9, variants=2)
def moth_flutter(r):
    return reverb(flutter(r, 0.9, r.uniform(9, 12), 80, 700) * adsr(0.9, 0.1, 0.1, 0.9, 0.3), r, 0.6, 0.25)


@sound("moth_hurt", peak=-6, variants=2)
def moth_hurt(r):
    d = 0.35
    cry = formants(osc(glide(r.uniform(700, 850), 520, d), d, "saw"), (900, 1900, 3100)) * env(d, 0.01, curve=2)
    return reverb(mix(cry, (flutter(r, 0.25, 28) * 0.4, 0.02)), r, 0.7, 0.3)


@sound("moth_death", peak=-4)
def moth_death(r):
    d = 1.6
    cry = formants(osc(glide(820, 240, d, curve=1.6), d, "saw"), (850, 1700, 2900)) * adsr(d, 0.05, 0.2, 0.8, 1.0)
    fall = flutter(r, d, 14, 80, 900) * glide(1.0, 0.1, d)
    return reverb(mix(cry * 0.8, fall * 0.6, (thud(r, 70, 30, 0.6), 1.4)), r, 1.4, 0.35)


@sound("spore_puff", peak=-9, variants=3)
def spore_puff(r):
    d = 0.3
    return mix(lp(noise(d, r), 1200) * env(d, 0.005, curve=4), (bp(noise(0.2, r), 3000, 8000) * 0.25 * env(0.2, 0.02, curve=3), 0.03))


@sound("windup_dive", peak=-9)
def windup_dive(r):
    return mix(moth_flutter(r) * 0.8, (formants(osc(glide(500, 760, 0.4), 0.4, "saw"), (800, 1600, 2800)) * env(0.4, 0.1, curve=2) * 0.5, 0.2))


@sound("atk_dive", peak=-5)
def atk_dive(r):
    d = 0.7
    return svf(noise(d, r), glide(250, 1800, d), q=1.2) * adsr(d, 0.05, 0.1, 0.8, 0.3)


@sound("windup_volley", peak=-10)
def windup_volley(r):
    d = 0.6
    return mix(lp(noise(d, r), 700) * adsr(d, 0.4, 0.05, 1.0, 0.1) * 0.5, (spore_puff(r) * 0.6, 0.35))


@sound("atk_volley", peak=-7)
def atk_volley(r):
    return mix(*[(spore_puff(r), t) for t in (0.0, 0.07, 0.14)])


@sound("windup_shriek", peak=-8)
def windup_shriek(r):
    d = 0.8
    return reverb(formants(osc(glide(300, 900, d, curve=0.7), d, "saw"), (700, 1500, 2600)) * adsr(d, 0.6, 0.05, 1.0, 0.1), r, 0.8, 0.3)


@sound("atk_shriek", peak=-3)
def atk_shriek(r):
    d = 1.0
    tt = timeline(d)
    wob = 1 + 0.04 * np.sin(2 * np.pi * 30 * tt)
    cry = formants(osc(1150 * wob, d, "saw"), (1200, 2600, 3800)) * adsr(d, 0.02, 0.2, 0.8, 0.5)
    return reverb(saturate(mix(cry, hp(noise(d, r), 4000) * 0.2 * env(d, 0.01, curve=2)), 1.8), r, 1.2, 0.35)


@sound("windup_rain", peak=-9)
def windup_rain(r):
    d = 0.9
    rumble = lp(noise(d, r), 250) * adsr(d, 0.5, 0.1, 0.9, 0.3)
    return reverb(mix(rumble, (rubble(r, 0.8, 10, 2000, 6000) * 0.3, 0.1)), r, 1.0, 0.3)


@sound("atk_rain", peak=-8)
def atk_rain(r):
    return rubble(r, 0.9, 30, 1500, 6000)


# ---- Ashen Warden (stone golem)

@sound("golem_slam", peak=-2, variants=2)
def golem_slam(r):
    return reverb(saturate(mix(thud(r, 75, 28, 0.8, 0.9), (rubble(r, 0.7, 22), 0.03)), 2.2), r, 1.0, 0.3)


@sound("golem_hurt", peak=-6, variants=2)
def golem_hurt(r):
    grind = bp(noise(0.4, r), 200, 1400) * (0.5 + 0.5 * np.sin(2 * np.pi * 17 * timeline(0.4))) * env(0.4, 0.01, curve=2)
    return reverb(mix(grind, (V.grunt(r, 60, 0.3, "u") * 0.8, 0.0)), r, 0.7, 0.25)


@sound("golem_death", peak=-3)
def golem_death(r):
    d = 2.2
    groan = V.grunt(r, 55, 0.9, "u")
    crumble = rubble(r, d, 60, 600, 5000)
    return reverb(mix(groan, (crumble, 0.3), (thud(r, 60, 25, 1.0), 1.5)), r, 1.4, 0.35)


@sound("windup_slam", peak=-8)
def windup_slam(r):
    d = 0.6
    return mix(lp(noise(d, r), 400) * adsr(d, 0.5, 0.05, 1.0, 0.05), (V.grunt(r, 58, 0.5, "u") * 0.6, 0.05))


@sound("atk_slam", peak=-6)
def atk_slam(r):
    d = 0.3
    return svf(noise(d, r), glide(1500, 300, d), q=1.0) * env(d, 0.01, curve=2)


@sound("windup_stomp", peak=-8)
def windup_stomp(r):
    return windup_slam(r)


@sound("atk_stomp", peak=-2)
def atk_stomp(r):
    wave = svf(noise(0.8, r), glide(300, 1200, 0.8), q=0.9) * env(0.8, 0.02, curve=2) * 0.6
    return reverb(saturate(mix(thud(r, 70, 30, 0.6), (wave, 0.05)), 2.0), r, 0.9, 0.3)


@sound("windup_charge", peak=-8)
def windup_charge(r):
    return mix(V.growl(r, 0.6, 55), (rubble(r, 0.5, 8, 800, 3000) * 0.4, 0.1))


@sound("atk_charge", peak=-5)
def atk_charge(r):
    d = 0.9
    steps = mix(*[(thud(r, 90, 45, 0.2, 0.5) * 0.7, t) for t in (0.0, 0.22, 0.44, 0.66)])
    return mix(steps, svf(noise(d, r), 500, q=0.8) * adsr(d, 0.1, 0.1, 0.7, 0.3) * 0.3)


@sound("rock_fall", peak=-5, variants=2)
def rock_fall(r):
    return reverb(mix(thud(r, 160, 60, 0.3, 0.8), (rubble(r, 0.4, 12, 1200, 5000) * 0.7, 0.01)), r, 0.6, 0.25)


# ---- bosses and arenas (shared)

@sound("boss_roar", peak=-2)
def boss_roar(r):
    d = 1.6
    tt = timeline(d)
    pitch = glide(70, 95, d * 0.4)
    pitch = np.concatenate([pitch, glide(95, 60, d - d * 0.4)])[:n_of(d)]
    voice = formants(osc(pitch * (1 + 0.03 * np.sin(2 * np.pi * 7 * tt)), d, "saw"), (500, 1100, 2400)) * adsr(d, 0.15, 0.2, 0.85, 0.6)
    grit = bp(noise(d, r), 300, 3000) * adsr(d, 0.1, 0.2, 0.6, 0.6) * 0.4
    return reverb(saturate(mix(voice, grit), 2.5), r, 1.5, 0.35)


@sound("boss_intro", peak=-4)
def boss_intro(r):
    d = 2.4
    hit = thud(r, 55, 30, 1.6, 0.4)
    brass = sum(osc(f, d, "saw") * a for f, a in ((73.4, 0.5), (110, 0.35), (146.8, 0.25), (155.6, 0.12)))
    brass = lp(brass, 900) * adsr(d, 0.4, 0.3, 0.7, 1.2)
    return reverb(mix(hit, (brass * 0.6, 0.05)), r, 1.8, 0.35)


@sound("boss_defeated", peak=-3)
def boss_defeated(r):
    d = 3.0
    notes = ((261.6, 0.0), (329.6, 0.18), (392.0, 0.36), (523.3, 0.54))
    bells = mix(*[(partials(f, [1, 2.0, 3.01, 4.2], [1, 0.5, 0.3, 0.15], [1.6, 1.0, 0.6, 0.4], d - t), t) for f, t in notes])
    pad = lp(sum(osc(f, d, "saw") for f in (130.8, 196.0, 261.6)), 1200) * adsr(d, 0.6, 0.4, 0.6, 1.5) * 0.2
    return reverb(mix(thud(r, 60, 30, 1.0, 0.3) * 0.7, bells, pad), r, 2.0, 0.4)


@sound("seal", peak=-6)
def seal(r):
    d = 0.8
    crackle = bp(noise(d, r), 1500, 6000) * (r.random(n_of(d)) > 0.97) * env(d, 0.02, curve=1.5)
    whoosh = svf(noise(d, r), glide(300, 1500, d), q=1.0) * adsr(d, 0.2, 0.2, 0.6, 0.3)
    creak = lp(osc(glide(90, 130, d), d, "saw"), 700) * adsr(d, 0.1, 0.2, 0.6, 0.3) * 0.4
    return reverb(mix(whoosh, crackle * 0.8, creak), r, 0.7, 0.3)


# ---- ambience beds

@sound("amb_cinder", peak=-12, folder="Ambience")
def amb_cinder(r):
    d = 41.0
    tt = timeline(d)
    wind = np.stack([bp(pink(d, r), 150, 900), bp(pink(d, r), 150, 900)], 1)
    gust = (0.55 + 0.45 * np.sin(2 * np.pi * tt / 9.0) * np.sin(2 * np.pi * tt / 5.1 + 2))[:, None]
    rumble = lp(pink(d, r), 90)
    bed = wind * gust * 0.6 + np.stack([rumble, rumble], 1) * 0.7
    n = n_of(d)
    fx = np.zeros((n, 2))
    for _ in range(40):   # crackling embers
        dd = r.uniform(0.004, 0.015)
        c = hp(noise(dd, r), 2500) * env(dd, 0.0003, curve=5) * r.uniform(0.05, 0.25)
        i = int(r.integers(0, n - len(c)))
        fx[i:i + len(c)] += pan(c, r.uniform(-0.9, 0.9))
    for _ in range(10):   # distant lava bubbling
        b = lava_bubble(r) * 0.12
        i = int(r.integers(0, n - len(b)))
        fx[i:i + len(b)] += pan(b, r.uniform(-0.7, 0.7))
    x = reverb(bed + fx, r, 1.0, 0.2, stereo=True)[:n]
    return loopable(x, 1.0)


@sound("amb_gateway", peak=-13, folder="Ambience")
def amb_gateway(r):
    d = 41.0
    tt = timeline(d)
    chord = (110.0, 164.8, 220.0, 277.2, 329.6)
    pad = sum(osc(f * (1 + 0.002 * np.sin(2 * np.pi * tt / (7 + i))), d) * (0.5 / (i + 1)) * (0.6 + 0.4 * np.sin(2 * np.pi * tt / (11 + 3 * i) + i))
              for i, f in enumerate(chord))
    air = hp(pink(d, r), 3000) * 0.05
    bed = np.stack([pad + air, pad * 0.9 + hp(pink(d, r), 3000) * 0.05], 1) * 0.35
    n = n_of(d)
    chimes = np.zeros((n, 2))
    for _ in range(12):
        f = r.choice([880.0, 1108.7, 1318.5, 1760.0])
        c = partials(f, [1, 2.76, 5.4], [1, 0.4, 0.2], [2.0, 1.0, 0.5], 2.5) * r.uniform(0.05, 0.15)
        i = int(r.integers(0, n - len(c)))
        chimes[i:i + len(c)] += pan(c, r.uniform(-0.8, 0.8))
    x = reverb(bed + chimes, r, 2.0, 0.35, stereo=True)[:n]
    return loopable(x, 1.0)


# =====================================================================  PHASE 9: DIALOGUE VOICES, THE GATE

def blip(r, base, vowel_set, d=0.06, shape="saw"):
    f = base * r.uniform(0.92, 1.1)
    fs = vowel_set[int(r.integers(0, len(vowel_set)))]
    x = formants(osc(glide(f, f * r.uniform(0.95, 1.08), d), d, shape), fs)
    return x * adsr(d, 0.006, 0.02, 0.6, 0.03)


VOWELS = [(800, 1200, 2500), (400, 2000, 2600), (350, 800, 2400), (600, 1000, 2400), (300, 2200, 3000)]


@sound("talk_mira", peak=-10, variants=4)
def talk_mira(r):
    return blip(r, 240, VOWELS)


@sound("talk_hunter", peak=-10, variants=4)
def talk_hunter(r):
    return saturate(blip(r, 115, VOWELS, 0.07), 1.5)


@sound("talk_dragon", peak=-11, variants=4)
def talk_dragon(r):
    return V.chirp(r, r.uniform(1500, 2100), 0.06, up=r.random() < 0.5)


@sound("talk_elder", peak=-10, variants=3)
def talk_elder(r):
    d = 0.12
    x = blip(r, 80, [(500, 900, 2300), (400, 750, 2200)], d)
    return reverb(mix(x, 0.3 * lp(noise(d, r), 400) * adsr(d, 0.01, 0.03, 0.6, 0.05)), r, 0.3, 0.2)


@sound("talk_warden", peak=-9, variants=3)
def talk_warden(r):
    d = 0.1
    grind = bp(noise(d, r), 150, 900) * adsr(d, 0.01, 0.03, 0.7, 0.04)
    return reverb(mix(saturate(blip(r, 62, [(450, 800, 2200)], d, "square"), 2.0), grind * 0.6), r, 0.3, 0.2)


@sound("gate_open", peak=-3)
def gate_open(r):
    d = 4.0
    tt = timeline(d)
    rumble = lp(noise(d, r), 120) * adsr(d, 1.2, 0.5, 0.8, 1.5)
    chord = sum(osc(f * (1 + 0.003 * np.sin(2 * np.pi * 0.4 * tt + i)), d) * a
                for i, (f, a) in enumerate(((174.6, 0.5), (220.0, 0.4), (261.6, 0.35), (349.2, 0.3), (523.3, 0.2), (698.5, 0.12))))
    chord *= adsr(d, 1.8, 0.4, 0.9, 1.2)
    sparkle = hp(noise(d, r), 6000) * (r.random(n_of(d)) > 0.992) * np.clip(tt / d, 0, 1)
    return reverb(mix(rumble, chord * 0.7, sparkle * 0.5), r, 2.2, 0.45)


# =====================================================================  PHASE 8: MUSIC (Tools/AudioGen/music.py)

for _name, _fn in (("mus_title", M.title), ("mus_forest", M.forest), ("mus_gloom", M.gloom), ("mus_cinder", M.cinder),
                   ("mus_gateway", M.gateway), ("mus_boss", M.boss)):
    sound(_name, peak=-6, folder="Music")(_fn)


# =====================================================================  build

META = """fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: {load}
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: {quality}
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: {bg}
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""

FOLDER_META = """fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def guid_for(rel):
    return hashlib.md5(("asset:" + rel).encode()).hexdigest()


def rel(path):
    return os.path.relpath(path, ROOT).replace("\\", "/")


def ensure_folder(path):
    os.makedirs(path, exist_ok=True)
    p = path
    while rel(p).startswith("Assets/") and rel(p) != "Assets":
        meta = p + ".meta"
        if not os.path.exists(meta):
            open(meta, "w", newline="\n").write(FOLDER_META.format(guid=guid_for(rel(p))))
        p = os.path.dirname(p)


def write(path, data, loop):
    rate = SR
    if loop:   # ambience beds: 22 kHz is plenty for wind and birds, and halves the file
        from scipy.signal import resample_poly
        data, rate = resample_poly(data, 1, 2, axis=0), SR // 2
    data = np.clip(data, -1, 1)
    wavfile.write(path, rate, (data * 32767).astype(np.int16))
    meta = path + ".meta"
    if not os.path.exists(meta):   # never change a GUID once it exists
        ambience = loop
        open(meta, "w", newline="\n").write(META.format(
            guid=guid_for(rel(path)), load=2 if ambience else 0, quality="0.7" if ambience else 1,
            bg=1 if ambience else 0))


def main(filters):
    count = 0
    for name, (fn, peak, variants, folder) in SOUNDS.items():
        if filters and not any(f in name for f in filters):
            continue
        out_dir = os.path.join(OUT, folder)
        ensure_folder(out_dir)
        for v in range(variants):
            seed = int(hashlib.md5(f"{name}:{v}".encode()).hexdigest()[:8], 16)
            x = fn(rng(seed))
            x = fade(x, 0.001, 0.01) if folder == "Sfx" else x   # music and ambience loops must not fade
            x = normalize(x, peak)
            fname = f"{name}_{v + 1}.wav" if variants > 1 else f"{name}.wav"
            write(os.path.join(out_dir, fname), x, folder in ("Ambience", "Music"))
            count += 1
            print(f"  {folder}/{fname}  {len(x) / SR:.2f}s")
    print(f"{count} sounds")


if __name__ == "__main__":
    main(sys.argv[1:])
