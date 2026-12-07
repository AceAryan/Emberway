"""Gibberish voices (hunters) and animal / creature voices, built from a glottal buzz and formant filters."""
import numpy as np
from dsp import (SR, n_of, osc, noise, formants, lp, hp, bp, env, fade, glide, resonator, mix)

# Adult male vowel formants (Hz): F1, F2, F3
VOWELS = {
    "a": (730, 1090, 2440), "e": (530, 1840, 2480), "i": (300, 2200, 2950),
    "o": (570, 840, 2410), "u": (320, 870, 2240), "@": (500, 1450, 2450),
}
CONSONANTS = ["k", "t", "s", "h", "m", "n", "r", "g", "", "", ""]


def glottal(pitch, d, r, breath=0.06, jitter=0.012):
    """Buzzing vocal source following a per-sample pitch curve, with jitter and breathiness."""
    n = n_of(d)
    p = np.asarray(pitch)[:n] if np.ndim(pitch) else np.full(n, float(pitch))
    wobble = 1 + jitter * lp(r.standard_normal(n), 30, 1) * 8
    src = osc(p * wobble, d, "saw")
    src = lp(src, 3500, 1)                    # spectral tilt: less buzzy, more throat
    src = src + breath * hp(r.standard_normal(n), 1500)
    return src


def consonant(c, r, pitch):
    if c == "s":
        return 0.35 * bp(noise(0.09, r), 4500, 9000) * env(0.09, 0.01, curve=2)
    if c in ("k", "t", "g"):
        lo, hi = (1500, 4000) if c == "k" else (3000, 7000) if c == "t" else (800, 2500)
        return 0.6 * bp(noise(0.025, r), lo, hi) * env(0.025, 0.001, curve=4)
    if c == "h":
        return 0.25 * formants(noise(0.07, r), VOWELS["a"]) * env(0.07, 0.02, curve=1)
    if c in ("m", "n"):
        hum = osc(pitch, 0.07, "sine") * 0.5
        return lp(hum, 400) * env(0.07, 0.01, curve=1)
    if c == "r":
        return 0.3 * formants(glottal(pitch, 0.06, r), (450, 1200, 1600)) * env(0.06, 0.01, curve=1)
    return np.zeros(1)


def mutter(r, base=115.0, syllables=None, energy=1.0, question=False):
    """A short gibberish phrase (2-5 syllables). Hunters talking to each other."""
    k = syllables or int(r.integers(3, 7))
    parts = []
    t = 0.0
    for i in range(k):
        v = r.choice(list(VOWELS))
        c = r.choice(CONSONANTS)
        dur = r.uniform(0.09, 0.2) * (1.6 if i == k - 1 else 1.0)
        # Declining phrase pitch; a question rises at the end.
        prog = i / max(1, k - 1)
        p = base * (1.12 - 0.2 * prog) * r.uniform(0.94, 1.06)
        if question and i == k - 1:
            pc = glide(p, p * 1.35, dur)
        else:
            pc = glide(p, p * r.uniform(0.9, 1.02), dur)
        cons = consonant(c, r, p)
        if len(cons) > 1:
            parts.append((cons * energy, t))
            t += len(cons) / SR * 0.7
        voiced = glottal(pc, dur, r)
        f = tuple(fv * r.uniform(0.95, 1.05) for fv in VOWELS[v])
        syl = formants(voiced, f) * env(dur, 0.015, curve=1.2) * energy
        parts.append((syl, t))
        t += dur * r.uniform(0.8, 1.05)
        if r.random() < 0.18:
            t += r.uniform(0.05, 0.14)   # a little pause between words
    out = mix(*parts)
    return fade(out, 0.005, 0.04)


def shout(r, base=175.0, word=("h", "e", "")):
    """'Hey!' / 'Oi!' - loud, higher pitch, one or two syllables."""
    c1, v, _ = word
    d = r.uniform(0.28, 0.38)
    pc = glide(base * 1.05, base * 0.82, d, curve=1.5)
    voiced = glottal(pc, d, r, breath=0.1)
    syl = formants(voiced, VOWELS[v], gains=(1.0, 0.8, 0.45)) * env(d, 0.01, curve=1.8)
    cons = consonant(c1, r, base)
    return fade(mix(cons * 1.4, (syl * 1.3, 0.04)), 0.003, 0.05)


def grunt(r, base=120.0, d=0.16, vowel="@"):
    pc = glide(base * 1.1, base * 0.8, d)
    s = formants(glottal(pc, d, r, breath=0.2), VOWELS[vowel]) * env(d, 0.008, curve=2.5)
    return fade(s)


def scream(r, base=160.0, d=0.8):
    """Falling cry for a defeated hunter."""
    pc = glide(base * 1.4, base * 0.6, d, curve=0.8)
    s = formants(glottal(pc, d, r, breath=0.15, jitter=0.03), VOWELS["a"], gains=(1, 0.7, 0.4))
    return fade(s * env(d, 0.02, curve=2.2), 0.01, 0.1)


def whistle(r, notes=None):
    """A hunter's idle whistle: a little tune with vibrato and breath."""
    scale = [1568, 1760, 1976, 2349, 2637]   # G6 pentatonic-ish
    notes = notes or [scale[int(r.integers(0, len(scale)))] for _ in range(int(r.integers(3, 6)))]
    parts, t = [], 0.0
    for i, f in enumerate(notes):
        d = r.uniform(0.13, 0.3) if i < len(notes) - 1 else r.uniform(0.35, 0.5)
        tt = np.arange(n_of(d)) / SR
        prev = notes[i - 1] if i else f
        slide = prev + (f - prev) * np.minimum(1, tt / 0.04)   # slide into each note
        vib = 1 + 0.012 * np.sin(2 * np.pi * 5.5 * tt) * np.minimum(1, tt / 0.12)
        tone = osc(slide * vib, d, "sine") * adsr_note(d)
        breath = 0.06 * bp(noise(d, r), f * 0.8, f * 1.3) * adsr_note(d)
        parts.append((tone + breath, t))
        t += d
    return fade(mix(*parts), 0.01, 0.05)


def adsr_note(d):
    n = n_of(d)
    a = min(n, n_of(0.02))
    e = np.ones(n)
    e[:a] = np.linspace(0, 1, a)
    rel = min(n, n_of(0.05))
    e[-rel:] *= np.linspace(1, 0, rel)
    return e


# ---------------------------------------------------------------- hound

DOG_FORMANTS = (650, 1300, 2600)


def bark(r, base=330.0):
    """'Wuf': a voiced burst with a fast pitch drop, plus a breathy onset."""
    d = r.uniform(0.11, 0.16)
    pc = glide(base * 1.25, base * 0.7, d, curve=0.6)
    v = glottal(pc, d, r, breath=0.35, jitter=0.03)
    s = formants(v, tuple(f * r.uniform(0.92, 1.08) for f in DOG_FORMANTS), bws=(150, 180, 220))
    s *= env(d, 0.004, curve=2.2)
    onset = 0.5 * bp(noise(0.03, r), 800, 3000) * env(0.03, 0.001, curve=3)
    return fade(mix(onset, s * 1.2))


def growl(r, d=1.1, base=85.0):
    tt = np.arange(n_of(d)) / SR
    pc = base * (1 + 0.08 * np.sin(2 * np.pi * 1.7 * tt)) * glide(1.0, 0.9, d)
    v = glottal(pc, d, r, breath=0.5, jitter=0.06)
    rasp = 1 + 0.6 * np.sin(2 * np.pi * r.uniform(22, 30) * tt + r.uniform(0, 6))   # throat flutter
    s = formants(v * rasp, (450, 950, 2200), bws=(160, 200, 260)) * adsr_like(d)
    return fade(lp(s, 2200), 0.05, 0.15)


def adsr_like(d):
    n = n_of(d)
    x = np.linspace(0, 1, n)
    return np.minimum(1, x / 0.15) * np.minimum(1, (1 - x) / 0.25)


def snarl(r):
    g = growl(r, 0.35, 120)
    snap = 0.8 * bp(noise(0.02, r), 1500, 6000) * env(0.02, 0.0005, curve=5)
    return mix(g, (snap, 0.3))


def whine(r):
    d = 0.7
    pc = glide(950, 480, d, curve=0.7)
    v = osc(pc * (1 + 0.02 * np.sin(2 * np.pi * 7 * np.arange(n_of(d)) / SR)), d, "tri")
    s = formants(v, (900, 1800, 3000), bws=(200, 250, 300)) * env(d, 0.03, curve=2)
    return fade(s)


def sniff(r):
    parts = []
    t = 0.0
    for _ in range(int(r.integers(2, 4))):
        d = r.uniform(0.05, 0.08)
        parts.append((0.5 * bp(noise(d, r), 1800, 6000) * env(d, 0.01, curve=1.5), t))
        t += d + r.uniform(0.04, 0.08)
    return mix(*parts)


# ---------------------------------------------------------------- dragon

def chirp(r, base=1700.0, d=None, up=True):
    d = d or r.uniform(0.07, 0.13)
    f0, f1 = (base, base * r.uniform(1.3, 1.6)) if up else (base * 1.4, base * 0.9)
    pc = glide(f0, f1, d)
    tt = np.arange(n_of(d)) / SR
    trill = 1 + 0.04 * np.sin(2 * np.pi * 38 * tt)
    s = osc(pc * trill, d, "tri") * 0.7 + osc(pc * 2 * trill, d, "sine") * 0.15
    return fade(s * env(d, 0.006, curve=1.6))


def chirps(r, count, base=1700.0, gap=(0.03, 0.08), up=True):
    parts, t = [], 0.0
    for i in range(count):
        c = chirp(r, base * r.uniform(0.92, 1.12), up=up if up is not None else bool(r.integers(0, 2)))
        parts.append((c, t))
        t += len(c) / SR + r.uniform(*gap)
    return mix(*parts)
