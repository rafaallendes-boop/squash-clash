"""Funciones de síntesis compartidas por music_humor.py (copiadas de music_funny.py)."""
import numpy as np

SR = 44100
rng = np.random.default_rng(7)

def midi(n): return 440.0 * 2 ** ((n - 69) / 12)

def env(n, a=0.005, d=0.08, s=0.6, r=0.05):
    t = np.arange(n) / SR; dur = n / SR
    e = np.minimum(1, t / max(a, 1e-4))
    e = np.where(t > a, s + (1 - s) * np.exp(-(t - a) / max(d, 1e-4)), e)
    rel = np.clip((dur - t) / max(r, 1e-4), 0, 1)
    return e * rel

def additive(freq, n, weights, vib=0.0, vib_rate=6.0, glide=None):
    t = np.arange(n) / SR
    f = np.full(n, freq) if glide is None else np.linspace(glide[0], glide[1], n)
    if vib: f = f * (1 + vib * np.sin(2 * np.pi * vib_rate * t))
    ph = 2 * np.pi * np.cumsum(f) / SR
    out = np.zeros(n)
    for k, w in enumerate(weights, 1):
        if w and freq * k < SR / 2.2: out += w * np.sin(k * ph)
    return out

def bandnoise(n, lo, hi):
    x = rng.standard_normal(n); X = np.fft.rfft(x); fr = np.fft.rfftfreq(n, 1 / SR)
    X[(fr < lo) | (fr > hi)] = 0; y = np.fft.irfft(X, n); return y / (np.abs(y).max() + 1e-9)

