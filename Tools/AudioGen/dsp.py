"""Small DSP toolkit for Emberway's synthesized sounds (numpy + scipy).

Everything is mono float64 in -1..1 at SR unless noted. Ambience beds are stereo (n, 2).
Randomness comes from `rng(seed)` so every build produces identical files (stable git diffs).
"""
import numpy as np
from scipy import signal

SR = 44100


def rng(seed):
    return np.random.default_rng(seed)


def n_of(d, sr=SR):
    return max(1, int(round(d * sr)))


def timeline(d, sr=SR):
    return np.arange(n_of(d, sr)) / sr


# ---------------------------------------------------------------- envelopes

def env(d, attack=0.005, decay=None, curve=5.0, sr=SR):
    """Linear attack, then exponential decay to ~0 at the end (`curve` = how fast)."""
    n = n_of(d, sr)
    a = min(n, n_of(attack, sr))
    e = np.ones(n)
    e[:a] = np.linspace(0, 1, a, endpoint=False) if a > 0 else 1
    rest = n - a
    if rest > 0:
        x = np.linspace(0, 1, rest)
        e[a:] = np.exp(-curve * x) * (1 - x) ** 0.5
    return e


def adsr(d, a, dcy, s, r, sr=SR):
    n = n_of(d, sr)
    pts_t = [0, a, a + dcy, max(a + dcy, d - r), d]
    pts_v = [0, 1, s, s, 0]
    return np.interp(np.arange(n) / sr, pts_t, pts_v)


def fade(x, fin=0.003, fout=0.01, sr=SR):
    x = x.copy()
    a, b = n_of(fin, sr), n_of(fout, sr)
    a, b = min(a, len(x)), min(b, len(x))
    x[:a] *= np.linspace(0, 1, a)
    x[-b:] *= np.linspace(1, 0, b)
    return x


# ---------------------------------------------------------------- sources

def noise(d, r, sr=SR):
    return r.standard_normal(n_of(d, sr))


def pink(d, r, sr=SR):
    """~1/f noise via FFT shaping."""
    n = n_of(d, sr)
    spec = np.fft.rfft(r.standard_normal(n))
    f = np.fft.rfftfreq(n, 1 / sr)
    f[0] = f[1]
    spec /= np.sqrt(f)
    x = np.fft.irfft(spec, n)
    return x / (np.max(np.abs(x)) + 1e-9)


def osc(freq, d, shape="sine", sr=SR, phase0=0.0):
    """freq: number or per-sample array (Hz)."""
    n = n_of(d, sr)
    f = np.broadcast_to(np.asarray(freq, dtype=float), (n,)) if np.ndim(freq) == 0 else np.asarray(freq)[:n]
    ph = phase0 + np.cumsum(f) / sr
    if shape == "sine":
        return np.sin(2 * np.pi * ph)
    if shape == "saw":
        return 2 * (ph % 1.0) - 1
    if shape == "square":
        return np.sign(np.sin(2 * np.pi * ph))
    if shape == "tri":
        return 2 * np.abs(2 * (ph % 1.0) - 1) - 1
    raise ValueError(shape)


def glide(f0, f1, d, curve=1.0, sr=SR):
    x = np.linspace(0, 1, n_of(d, sr)) ** curve
    return f0 * (f1 / f0) ** x   # exponential (musical) glide


def partials(base, ratios, amps, decays, d, sr=SR, r=None, detune=0.0):
    """Inharmonic bell / metal: sum of decaying sines."""
    t = timeline(d, sr)
    out = np.zeros_like(t)
    for k, (ra, am, dc) in enumerate(zip(ratios, amps, decays)):
        f = base * ra * (1 + (r.uniform(-detune, detune) if r is not None and detune else 0))
        out += am * np.sin(2 * np.pi * f * t + k) * np.exp(-t / dc)
    return out


# ---------------------------------------------------------------- filters

def _sos(kind, f, order=2, sr=SR):
    nyq = sr / 2
    if kind == "band":
        lo, hi = max(10, f[0]), min(nyq * 0.95, f[1])
        return signal.butter(order, [lo / nyq, hi / nyq], btype="band", output="sos")
    return signal.butter(order, min(nyq * 0.95, max(10, f)) / nyq, btype=kind, output="sos")


def lp(x, f, order=2, sr=SR):
    return signal.sosfilt(_sos("low", f, order, sr), x, axis=0)


def hp(x, f, order=2, sr=SR):
    return signal.sosfilt(_sos("high", f, order, sr), x, axis=0)


def bp(x, lo, hi, order=2, sr=SR):
    return signal.sosfilt(_sos("band", (lo, hi), order, sr), x, axis=0)


def svf(x, cutoff, q=0.7, mode="band", sr=SR):
    """Time-varying state-variable filter (cutoff: number or per-sample array). Per-sample loop: keep it short."""
    n = len(x)
    fc = np.broadcast_to(np.asarray(cutoff, dtype=float), (n,)) if np.ndim(cutoff) == 0 else np.asarray(cutoff)
    g = np.tan(np.pi * np.clip(fc, 20, sr * 0.45) / sr)
    k = 1.0 / q
    ic1 = ic2 = 0.0
    out = np.empty(n)
    for i in range(n):
        gi = g[i]
        a1 = 1.0 / (1.0 + gi * (gi + k))
        v3 = x[i] - ic2
        v1 = a1 * ic1 + gi * a1 * v3
        v2 = ic2 + gi * v1
        ic1 = 2 * v1 - ic1
        ic2 = 2 * v2 - ic2
        out[i] = v1 if mode == "band" else v2 if mode == "low" else x[i] - k * v1 - v2
    return out


def resonator(x, freq, bw, sr=SR):
    """Two-pole formant resonator (gain-normalised at the peak)."""
    r = np.exp(-np.pi * bw / sr)
    th = 2 * np.pi * freq / sr
    b = [(1 - r) * np.sqrt(1 - 2 * r * np.cos(2 * th) + r * r)]
    a = [1, -2 * r * np.cos(th), r * r]
    return signal.lfilter(b, a, x)


def formants(x, fs, bws=(80, 90, 120), gains=(1.0, 0.6, 0.3), sr=SR):
    return sum(g * resonator(x, f, bw, sr) for f, bw, g in zip(fs, bws, gains))


def reverb(x, r, size=0.35, wet=0.2, damp=4000, sr=SR, stereo=False):
    """Convolution with decaying filtered noise: cheap but smooth room/forest tail."""
    n = n_of(size * 3, sr)
    t = np.arange(n) / sr
    chans = 2 if stereo else 1
    outs = []
    for c in range(chans):
        ir = r.standard_normal(n) * np.exp(-t / size * 2.3)
        ir = lp(ir, damp, 1, sr)
        ir[: n_of(0.008, sr)] *= np.linspace(0, 1, n_of(0.008, sr))   # pre-delay softness
        ir /= np.sqrt(np.sum(ir ** 2)) + 1e-9
        src = x if x.ndim == 1 else x[:, c]
        y = signal.fftconvolve(np.concatenate([src, np.zeros(n)]), ir)[: len(src) + n]
        outs.append(y)
    tail = np.stack(outs, axis=1) if stereo else outs[0]
    dry = np.concatenate([x, np.zeros((n,) + x.shape[1:])]) if not stereo else (
        np.concatenate([x if x.ndim == 2 else np.stack([x, x], 1), np.zeros((n, 2))]))
    return trim_tail(dry * (1 - wet * 0.5) + tail * wet)


def trim_tail(x, thresh=1e-4):
    mono = np.abs(x) if x.ndim == 1 else np.max(np.abs(x), axis=1)
    idx = np.nonzero(mono > thresh * (np.max(mono) + 1e-12))[0]
    end = idx[-1] + 1 if len(idx) else len(x)
    return x[: min(len(x), end + 64)]


def saturate(x, drive=2.0):
    return np.tanh(x * drive) / np.tanh(drive)


# ---------------------------------------------------------------- mixing helpers

def mix(*parts):
    """Sum signals of different lengths (each may be (signal, offset_seconds))."""
    items = [(p, 0.0) if not isinstance(p, tuple) else p for p in parts]
    n = max(len(s) + n_of(o) for s, o in items)
    shape = (n,) + items[0][0].shape[1:]
    out = np.zeros(shape)
    for s, o in items:
        i = n_of(o) if o > 0 else 0
        out[i: i + len(s)] += s
    return out


def normalize(x, peak_db=-3.0):
    p = np.max(np.abs(x)) + 1e-12
    return x / p * 10 ** (peak_db / 20)


def loopable(x, xfade=1.0, sr=SR):
    """Make a seamless loop: crossfade the extra tail into the head (x must be longer than the loop by xfade)."""
    n = n_of(xfade, sr)
    body, tail = x[:-n].copy(), x[-n:]
    w = np.linspace(0, 1, n)
    if x.ndim == 2:
        w = w[:, None]
    body[:n] = body[:n] * w + tail * (1 - w)
    return body


def pan(x, p):
    """Mono -> stereo, p in -1..1 (equal power)."""
    a = (p + 1) * np.pi / 4
    return np.stack([x * np.cos(a), x * np.sin(a)], axis=1)
