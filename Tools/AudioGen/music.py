"""Phase 8 music: small synthesized loops, one per biome plus the title and boss themes.

A tiny sequencer: notes are placed on a beat grid into one buffer, then the whole loop gets reverb and its tail is
wrapped round to the start, so the loop is seamless. Melodies are generated from the chords with a seeded random
walk (the same code always writes the same music). Mono, to keep the repository small.
"""
import numpy as np

from dsp import SR, n_of, timeline, env, adsr, noise, osc, partials, lp, hp, bp, formants, reverb, saturate

NOTE = {"C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3, "E": 4, "F": 5, "F#": 6, "Gb": 6, "G": 7, "G#": 8,
        "Ab": 8, "A": 9, "A#": 10, "Bb": 10, "B": 11}


def hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def chord(name, octave=4):
    """'Am' -> midi notes of the triad (root in `octave`); 'G7', 'Fmaj7', 'Csus2' supported."""
    root = name[:2] if len(name) > 1 and name[1] in "#b" else name[:1]
    q = name[len(root):]
    r = 12 * (octave + 1) + NOTE[root]
    if q.startswith("m") and not q.startswith("maj"):
        iv = [0, 3, 7] + ([10] if "7" in q else [])
    elif q.startswith("sus2"):
        iv = [0, 2, 7]
    elif q.startswith("maj7"):
        iv = [0, 4, 7, 11]
    elif q.startswith("dim"):
        iv = [0, 3, 6]
    else:
        iv = [0, 4, 7] + ([10] if "7" in q else [])
    return [r + i for i in iv]


SCALES = {"major": [0, 2, 4, 5, 7, 9, 11], "minor": [0, 2, 3, 5, 7, 8, 10], "phrygian": [0, 1, 3, 5, 7, 8, 10],
          "lydian": [0, 2, 4, 6, 7, 9, 11], "dorian": [0, 2, 3, 5, 7, 9, 10]}


def scale_notes(key, mode, lo, hi):
    k = NOTE[key]
    return [m for m in range(lo, hi + 1) if (m - k) % 12 in SCALES[mode]]


# ---------------------------------------------------------------- instruments (mono arrays)

def pluck(f, d=0.9, bright=1.0):
    return lp(partials(f, [1, 2, 3, 4, 5], [1, 0.5 * bright, 0.3 * bright, 0.15, 0.08], [0.5, 0.3, 0.2, 0.12, 0.08], d), 5000)


def bell(f, d=2.0):
    return partials(f, [1, 2.0, 2.76, 4.07, 5.4], [1, 0.4, 0.35, 0.15, 0.1], [1.6, 0.9, 0.6, 0.35, 0.25], d)


def music_box(f, d=1.4):
    return partials(f, [1, 3.0, 5.2], [1, 0.25, 0.1], [0.9, 0.3, 0.15], d)


def pad(freqs, d, r, cutoff=1400, attack=0.6):
    tt = timeline(d)
    x = sum(osc(f * (1 + 0.003 * np.sin(2 * np.pi * (0.3 + 0.1 * i) * tt)), d, "saw") for i, f in enumerate(freqs))
    x = lp(x / max(1, len(freqs)), cutoff)
    return x * adsr(d, attack, 0.2, 0.85, min(1.0, d * 0.4))


def choir(freqs, d, vowel=(700, 1150, 2600)):
    tt = timeline(d)
    x = sum(osc(f * (1 + 0.006 * np.sin(2 * np.pi * 5.2 * tt + i)), d, "saw") for i, f in enumerate(freqs))
    return formants(x / max(1, len(freqs)), vowel) * adsr(d, 0.5, 0.2, 0.9, min(1.2, d * 0.4))


def flute(f, d, r):
    tt = timeline(d)
    vib = 1 + 0.008 * np.sin(2 * np.pi * 5.5 * tt) * np.clip(tt / 0.3, 0, 1)
    tone = osc(f * vib, d) + 0.25 * osc(2 * f * vib, d) + 0.08 * osc(3 * f * vib, d)
    breath = 0.08 * bp(noise(d, r), f * 0.8, min(9000, f * 6))
    return (tone + breath) * adsr(d, 0.06, 0.1, 0.8, min(0.25, d * 0.5))


def brass(f, d, bright=1800):
    x = osc(f, d, "saw") + 0.5 * osc(f * 1.003, d, "saw")
    cut = bright * (0.5 + 0.5 * env(d, 0.04, curve=2))
    return saturate(lp(x, float(np.mean(cut))), 1.3) * adsr(d, 0.04, 0.15, 0.7, min(0.2, d * 0.4))


def lead(f, d):
    x = osc(f, d, "square") * 0.6 + osc(f * 2.0, d, "saw") * 0.2
    return lp(x, 3200) * adsr(d, 0.01, 0.08, 0.6, min(0.15, d * 0.4))


def bass(f, d):
    return lp(osc(f, d) + 0.4 * osc(f, d, "tri") + 0.15 * osc(2 * f, d, "saw"), 700) * adsr(d, 0.01, 0.1, 0.8, min(0.12, d * 0.3))


def kick(r):
    d = 0.35
    click = np.zeros(n_of(d))
    c = lp(noise(0.015, r), 3000) * env(0.015, 0.0005, curve=6)
    click[:len(c)] = c
    return osc(np.geomspace(140, 45, n_of(d)), d) * env(d, 0.001, curve=5) + 0.25 * click


def snare(r):
    d = 0.22
    return 0.7 * bp(noise(d, r), 1500, 7000) * env(d, 0.001, curve=6) + 0.4 * osc(190, d) * env(d, 0.001, curve=8)


def hat(r, open_=False):
    d = 0.25 if open_ else 0.06
    return hp(noise(d, r), 7000) * env(d, 0.001, curve=4 if open_ else 8)


def shaker(r):
    d = 0.09
    return bp(noise(d, r), 4000, 10000) * adsr(d, 0.02, 0.02, 0.5, 0.05)


def taiko(r, f=70):
    d = 0.6
    return osc(np.geomspace(f * 1.6, f, n_of(d)), d) * env(d, 0.002, curve=4) + 0.25 * lp(noise(d, r), 600) * env(d, 0.001, curve=9)


# ---------------------------------------------------------------- sequencer

class Song:
    def __init__(self, bpm, bars, beats=4):
        self.beat = 60.0 / bpm
        self.bars, self.beats = bars, beats
        self.length = n_of(self.beat * beats * bars)
        self.buf = np.zeros(self.length + n_of(6.0))   # room for ringing tails

    def add(self, at_beat, x, gain=1.0):
        i = int(round(at_beat * self.beat * SR))
        x = np.asarray(x) * gain
        end = min(len(self.buf), i + len(x))
        if i < len(self.buf):
            self.buf[i:end] += x[:end - i]

    def dur(self, beats):
        return beats * self.beat

    def finish(self, r, size=1.2, wet=0.25):
        y = reverb(self.buf, r, size, wet)
        n = self.length
        out = y[:n].copy()
        tail = y[n:]
        k = min(len(tail), n)
        out[:k] += tail[:k]                   # wrap the tail: seamless loop
        return out


def melody(r, song, prog, key, mode, lo, hi, rhythm, instrument, gain, start_bar=0, rest=0.15, chord_oct=5):
    """Random-walk melody over the chords; strong beats land on chord tones."""
    notes = scale_notes(key, mode, lo, hi)
    cur = notes[len(notes) // 2]
    for bar in range(start_bar, song.bars):
        tones = chord(prog[bar % len(prog)], chord_oct)
        pcs = {t % 12 for t in tones}
        t = 0.0
        for length in rhythm:
            strong = abs(t - round(t)) < 1e-6 and int(round(t)) % 2 == 0
            if r.random() < rest and not strong:
                t += length
                continue
            idx = notes.index(min(notes, key=lambda m: abs(m - cur)))
            idx = int(np.clip(idx + r.choice([-2, -1, -1, 0, 1, 1, 2]), 0, len(notes) - 1))
            cur = notes[idx]
            if strong:
                cands = [m for m in notes if m % 12 in pcs]
                cur = min(cands, key=lambda m: abs(m - cur))
            song.add(bar * song.beats + t, instrument(hz(cur), song.dur(length * 0.95)), gain)
            t += length


def arpeggio(song, prog, pattern, step, instrument, gain, octave=4, start_bar=0):
    for bar in range(start_bar, song.bars):
        tones = chord(prog[bar % len(prog)], octave)
        tones = tones + [tones[0] + 12]
        for i, p in enumerate(pattern):
            song.add(bar * song.beats + i * step, instrument(hz(tones[p % len(tones)])), gain)


def pads(r, song, prog, gain, octave=3, cutoff=1200, voice=pad):
    for bar in range(song.bars):
        fs = [hz(m) for m in chord(prog[bar % len(prog)], octave)]
        d = song.dur(song.beats) + 0.6
        x = voice(fs, d, r, cutoff) if voice is pad else voice(fs, d)
        song.add(bar * song.beats, x, gain)


def basses(song, prog, pattern, gain, octave=2):
    for bar in range(song.bars):
        root = chord(prog[bar % len(prog)], octave)[0]
        for at, length, interval in pattern:
            song.add(bar * song.beats + at, bass(hz(root + interval), song.dur(length)), gain)


def drums(r, song, pattern, gain, start_bar=0):
    """pattern: list of (beat, kind) per bar; kind in kick/snare/hat/ohat/shaker/taiko/taiko_hi."""
    makers = {"kick": lambda: kick(r), "snare": lambda: snare(r), "hat": lambda: hat(r), "ohat": lambda: hat(r, True),
              "shaker": lambda: shaker(r), "taiko": lambda: taiko(r, 62), "taiko_hi": lambda: taiko(r, 110)}
    for bar in range(start_bar, song.bars):
        for at, kind in pattern:
            song.add(bar * song.beats + at, makers[kind](), gain * (0.85 + 0.3 * r.random()))


# ---------------------------------------------------------------- pieces

def title(r):
    prog = ["D", "Bm", "G", "A", "D", "Bm", "Em", "A"]
    s = Song(72, 16)
    pads(r, s, prog, 0.35, 3, 1100)
    arpeggio(s, prog, [0, 1, 2, 3, 2, 1, 0, 2], 0.5, lambda f: music_box(f * 2, 1.6), 0.28, 4)
    melody(r, s, prog, "D", "major", 62, 81, [1.5, 0.5, 2], lambda f, d: flute(f, d, r), 0.32, start_bar=8, rest=0.2)
    basses(s, prog, [(0, 2, 0), (2, 2, 7)], 0.3)
    return s.finish(r, 1.6, 0.3)


def forest(r):
    prog = ["G", "Em", "C", "D", "G", "Em", "Am", "D"]
    s = Song(92, 16)
    pads(r, s, prog, 0.18, 3, 900)
    arpeggio(s, prog, [0, 2, 1, 2, 3, 2, 1, 2], 0.5, lambda f: pluck(f, 0.9), 0.32, 3)
    melody(r, s, prog, "G", "major", 67, 86, [1, 0.5, 0.5, 1, 1], lambda f, d: flute(f, d, r), 0.3, start_bar=4)
    basses(s, prog, [(0, 1.5, 0), (2, 1.5, 7)], 0.32)
    drums(r, s, [(i * 0.5, "shaker") for i in range(8)], 0.07, start_bar=4)
    return s.finish(r, 1.0, 0.22)


def gloom(r):
    prog = ["Am", "F", "Dm", "E", "Am", "F", "G", "E"]
    s = Song(62, 12)
    pads(r, s, prog, 0.4, 2, 700)
    for bar in range(s.bars):                                          # sub drone
        s.add(bar * 4, osc(hz(33), s.dur(4) + 0.2) * adsr(s.dur(4) + 0.2, 0.4, 0.1, 1, 0.4), 0.25)
    melody(r, s, prog, "A", "minor", 69, 88, [2, 1, 1], lambda f, d: bell(f, 2.5), 0.22, start_bar=2, rest=0.45)
    for bar in range(s.bars):                                          # drips
        if r.random() < 0.6:
            s.add(bar * 4 + r.choice([1.5, 2.5, 3.25]), music_box(hz(r.choice(scale_notes("A", "minor", 88, 100))), 0.8), 0.1)
    return s.finish(r, 2.0, 0.4)


def cinder(r):
    prog = ["Dm", "Bb", "C", "Dm", "Dm", "Eb", "C", "Dm"]
    s = Song(108, 16)
    pads(r, s, prog, 0.22, 3, 900)
    for bar in range(s.bars):                                          # low brass ostinato
        root = chord(prog[bar % len(prog)], 2)[0]
        for i, iv in enumerate([0, 0, 12, 0, 7, 0, 10, 7]):
            s.add(bar * 4 + i * 0.5, brass(hz(root + iv), s.dur(0.45), 900), 0.16)
    drums(r, s, [(0, "taiko"), (1.5, "taiko_hi"), (2, "taiko"), (3, "taiko_hi"), (3.5, "taiko_hi")], 0.5)
    melody(r, s, prog, "D", "phrygian", 62, 81, [1, 1, 0.5, 0.5, 1], lambda f, d: brass(f, d, 2400), 0.2, start_bar=8, rest=0.1)
    return s.finish(r, 1.1, 0.22)


def gateway(r):
    prog = ["Fmaj7", "G", "Am", "C", "Fmaj7", "G", "Em", "Am"]
    s = Song(70, 12)
    pads(r, s, prog, 0.3, 4, 0, voice=lambda fs, d: choir(fs, d))
    pads(r, s, prog, 0.15, 3, 900)
    arpeggio(s, prog, [0, 2, 3, 1, 2, 3, 0, 3], 0.5, lambda f: bell(f * 2, 1.8), 0.12, 4)
    melody(r, s, prog, "F", "lydian", 65, 84, [2, 1, 1], lambda f, d: choir([f], d, (500, 900, 2400)), 0.28, start_bar=4, rest=0.25)
    return s.finish(r, 2.2, 0.4)


def boss(r):
    prog = ["Cm", "Ab", "Bb", "G", "Cm", "Ab", "Fm", "G"]
    s = Song(144, 24)
    basses(s, prog, [(i * 0.5, 0.45, 0) for i in range(8)], 0.35)
    drums(r, s, [(0, "kick"), (1, "snare"), (1.5, "kick"), (2, "kick"), (3, "snare")] + [(i * 0.5, "hat") for i in range(8)], 0.45)
    for bar in range(s.bars):                                          # brass stabs
        fs = chord(prog[bar % len(prog)], 4)
        for at in (0, 2.5):
            for m in fs:
                s.add(bar * 4 + at, brass(hz(m), s.dur(0.4), 2600), 0.09)
    pads(r, s, prog, 0.18, 3, 1500)
    melody(r, s, prog, "C", "minor", 67, 86, [0.5, 0.5, 1, 0.5, 0.5, 1], lead, 0.18, start_bar=8, rest=0.1)
    return saturate(s.finish(r, 0.9, 0.18), 1.2)
