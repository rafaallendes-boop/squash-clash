"""Música graciosa original para el baile del reel «Nick + baile» (Squash Titans).
Todo sintetizado aquí con numpy: sin samples ni material de terceros.
133,3 BPM (negra = 0,45 s): 4 compases de baile y un «ta-da» final que suena 2,5 s.
Uso: python3 -I music_funny.py salida.wav"""
import sys, wave
import numpy as np

SR = 44100
BEAT = 0.45
TOTAL = 16 * BEAT + 2.5          # 9,7 s
N = int(TOTAL * SR)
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

mix = np.zeros(N)
def put(sig, t, gain=1.0):
    i = int(t * SR); j = min(N, i + len(sig))
    if i < N: mix[i:j] += gain * sig[: j - i]

# --- timbres ---
KAZOO = [1, .9, .75, .85, .7, .55, .6, .4, .3, .25, .2, .15]       # zumbido nasal
TUBA = [1, .55, .3, .15, .08]
BELL = [1, 0, .4, 0, .25, 0, .1]

def kazoo(note, dur):
    n = int(dur * SR); s = additive(midi(note), n, KAZOO, vib=0.012, vib_rate=7)
    s += 0.08 * bandnoise(n, 900, 3500)                                # aire del kazoo
    return s * env(n, a=0.012, d=0.12, s=0.75, r=0.04) / 4

def tuba(note, dur):
    n = int(dur * SR); return additive(midi(note), n, TUBA) * env(n, a=0.01, d=0.09, s=0.35, r=0.04) / 1.6

def kick():
    n = int(0.22 * SR); t = np.arange(n) / SR
    f = 50 + 90 * np.exp(-t / 0.035); ph = 2 * np.pi * np.cumsum(f) / SR
    return np.sin(ph) * np.exp(-t / 0.09)

def clap():
    n = int(0.16 * SR); t = np.arange(n) / SR; b = bandnoise(n, 900, 5000)
    e = np.exp(-t / 0.05) * (1 + 0.8 * (np.sin(2 * np.pi * 90 * t) > 0) * (t < 0.03))
    return b * e

def hat():
    n = int(0.05 * SR); t = np.arange(n) / SR; return bandnoise(n, 7000, 15000) * np.exp(-t / 0.012)

def cowbell():
    n = int(0.25 * SR); t = np.arange(n) / SR
    s = additive(800, n, [1, .3]) + additive(540, n, [1, .3]); return s * np.exp(-t / 0.07) / 2

def slide_whistle(f0, f1, dur):
    n = int(dur * SR); s = additive(f0, n, [1, .15], glide=(f0, f1), vib=0.01, vib_rate=9)
    return s * env(n, a=0.02, d=0.3, s=0.9, r=0.06)

# --- arreglo ---
# Entrada: silbato que sube justo antes del primer tiempo.
put(slide_whistle(500, 1700, 0.38), 0.0, 0.35)
# Progresión (un acorde por compás): C, F, G, C.  Raíces para la tuba (oom-pah).
roots = [48, 53, 55, 48]; fifths = [55, 60, 62, 55]
for bar in range(4):
    for beat in range(4):
        t = (bar * 4 + beat) * BEAT
        put(tuba(roots[bar] if beat % 2 == 0 else fifths[bar], BEAT * 0.55), t, 0.9)
        if beat % 2 == 0: put(kick(), t, 0.9)
        else: put(clap(), t, 0.45)
        put(hat(), t + BEAT / 2, 0.18)
        if beat == 3 and bar % 2 == 1: put(cowbell(), t + BEAT / 2, 0.35)
# Melodía de kazoo, juguetona y saltada (corcheas = 0,5).
mel = [  # (nota midi o None, duración en tiempos)
    (67, .5), (64, .5), (67, .5), (69, .5), (67, .5), (64, .5), (60, 1),
    (65, .5), (69, .5), (72, .5), (69, .5), (65, .5), (69, .5), (72, 1),
    (71, .5), (67, .5), (74, .5), (71, .5), (67, .5), (62, .5), (67, .5), (69, .5),
    (72, .5), (None, .25), (72, .25), (71, .5), (67, .5), (64, .5), (62, .5), (60, 1),
]
t = 0.0
for note, beats in mel:
    if note is not None: put(kazoo(note, beats * BEAT * 0.82), t, 0.7)
    t += beats * BEAT
# «Ta-da» final: acorde de C con kazoo, tuba y campana, más un golpe de bombo.
T = 16 * BEAT
for note in (60, 64, 67, 72):
    put(kazoo(note, 1.8), T, 0.32)
put(tuba(36, 1.6), T, 1.0); put(kick(), T, 1.0)
n = int(2.2 * SR); put(additive(midi(84), n, BELL) * np.exp(-np.arange(n) / SR / 0.5) / 2, T, 0.35)
put(slide_whistle(1600, 2100, 0.25), T - 0.3, 0.2)

mix /= np.abs(mix).max() + 1e-9; mix *= 0.89
fade = int(0.6 * SR); mix[-fade:] *= np.linspace(1, 0, fade)
with wave.open(sys.argv[1], "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((mix * 32767).astype(np.int16).tobytes())
