"""Música original para los reels de humor (Squash Titans). Todo sintetizado con numpy, sin samples ni material de terceros.
  sad    : trombón triste «wah-wah», coro dramático y un «ba-dum-tss» final (reel del tin).
  smooth : groove relajado de «lo tenía planeado», con fanfarria y acorde final (reel del boast).
  lounge : música de ascensor que se repite, con gruñidos cuando el que espera se enoja (reel del calentamiento).
  whistle: silbato que cae, golpe al suelo y un silbido «inocente» (reel de la zancadilla).
El golpe final de cada pieza cae cuando entra la tarjeta de cierre.
Uso: python3 -I music_humor.py sad|smooth salida.wav (sad|smooth|lounge|whistle)"""
import os, sys, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from music_funny_lib import SR, midi, env, additive, bandnoise

KIND = sys.argv[1]
TOTAL, HIT = {"sad": (7.9, 5.4), "smooth": (7.9, 5.4), "lounge": (16.5, 14.0), "whistle": (10.15, 7.65)}[KIND]
N = int(TOTAL * SR)
mix = np.zeros(N)
def put(sig, t, gain=1.0):
    i = int(t * SR); j = min(N, i + len(sig))
    if 0 <= i < N: mix[i:j] += gain * sig[: j - i]

TROMBONE = [1, .8, .7, .55, .45, .3, .22, .15, .1]
CHOIR = [1, .5, .35, .12, .08, .05]
EPIANO = [1, .25, .08, .04]
BRASS = [1, .9, .8, .6, .45, .3, .2, .12]

def trombone(note, dur, wobble=0.0):
    n = int(dur * SR); t = np.arange(n) / SR
    s = additive(midi(note), n, TROMBONE, vib=0.004 + wobble, vib_rate=5.5 if not wobble else 7.5)
    bright = 0.6 + 0.4 * np.minimum(1, t / 0.12)
    return s * bright * env(n, a=0.04, d=0.3, s=0.85, r=0.12) / 3.5

def choir(note, dur):
    n = int(dur * SR); t = np.arange(n) / SR
    s = sum(additive(midi(note) * d, n, CHOIR, vib=0.006, vib_rate=5 + k) for k, d in enumerate((1, 1.003, .997)))
    return s * np.minimum(1, t / 0.9) * np.clip((dur - t) / 0.6, 0, 1) / 6

def rimshot_set():
    out = []
    for f, d in ((150, .12), (110, .14)):                      # «ba-dum»: dos golpes de tom
        n = int(.25 * SR); t = np.arange(n) / SR
        fr = f * (1 + .6 * np.exp(-t / .02)); ph = 2 * np.pi * np.cumsum(fr) / SR
        out.append(np.sin(ph) * np.exp(-t / d))
    n = int(1.2 * SR); t = np.arange(n) / SR                    # «tss»: platillo
    out.append(bandnoise(n, 5000, 16000) * np.exp(-t / .35) * .6)
    return out

def snap():
    n = int(.08 * SR); t = np.arange(n) / SR; return bandnoise(n, 2000, 6500) * np.exp(-t / .015)

def kick():
    n = int(.22 * SR); t = np.arange(n) / SR
    ph = 2 * np.pi * np.cumsum(48 + 80 * np.exp(-t / .03)) / SR; return np.sin(ph) * np.exp(-t / .1)

def bass(note, dur):
    n = int(dur * SR); return additive(midi(note), n, [1, .5, .25, .1]) * env(n, a=.008, d=.12, s=.5, r=.05) / 1.5

def epiano(notes, dur):
    n = int(dur * SR); t = np.arange(n) / SR
    s = sum(additive(midi(x), n, EPIANO) for x in notes) * (1 + .15 * np.sin(2 * np.pi * 5 * t))
    return s * env(n, a=.01, d=.5, s=.4, r=.15) / (2.5 * len(notes))

def brass(note, dur):
    n = int(dur * SR); return additive(midi(note), n, BRASS, vib=.004) * env(n, a=.03, d=.2, s=.8, r=.08) / 3.5

def sad():
    # Trombón triste: cuatro notas que bajan, la última larga y temblorosa (cuando cae de rodillas).
    for i, (note, dur, wob) in enumerate(((58, .45, 0), (57, .45, 0), (56, .45, 0), (55, 1.5, .02))):
        put(trombone(note, dur, wob), .55 + .5 * i, .9)
    # Coro dramático en Do menor cuando mira al cielo.
    for note in (48, 55, 60, 63, 67):
        put(choir(note, 2.2), 3.4, .55)
    n = int(2.0 * SR); t = np.arange(n) / SR                    # timbal grave
    put(np.sin(2 * np.pi * 55 * t) * np.exp(-t / .6) * .8, 3.7, .7)
    # «Ba-dum-tss» al entrar el cierre.
    a, b, c = rimshot_set(); put(a, HIT - .32, .8); put(b, HIT - .16, .8); put(c, HIT, .55); put(kick(), HIT, .6)

def smooth():
    beat = .6                                                   # 100 BPM
    prog = [((50, 53, 57, 60), 38), ((55, 59, 62, 65), 43)]     # Dm7, G7 (raíces graves para el bajo)
    for b in range(9):
        t = b * beat; chord, root = prog[(b // 2) % 2]
        if b % 2 == 0: put(epiano(chord, beat * 1.9), t, .8); put(kick(), t, .7)
        else: put(snap(), t, .55)
        put(bass(root if b % 2 == 0 else root + 7, beat * .45), t, .9)
        put(bass(root + 12, beat * .25), t + beat * .5, .5)
    # Fanfarria cuando saluda como si lo hubiera planeado.
    for note, at, dur in ((67, 2.8, .22), (67, 3.05, .22), (72, 3.3, .9)):
        for harm in (0, 4, 7): put(brass(note + harm - 7 if harm else note, dur), at, .45 if harm else .6)
    # Acorde final con la tarjeta.
    for note in (50, 57, 60, 65, 69): put(epiano((note,), 2.4), HIT, .9)
    for note in (62, 69, 74): put(brass(note, 1.6), HIT, .35)
    put(kick(), HIT, .8)

def growl(dur):
    n = int(dur * SR); t = np.arange(n) / SR
    f = midi(40) * (1 + .04 * np.sin(2 * np.pi * 23 * t)); ph = 2 * np.pi * np.cumsum(f) / SR
    s = sum(w * np.sin(k * ph) for k, w in enumerate([1, .9, .8, .7, .6, .5, .4, .3], 1))
    return s * env(n, a=.03, d=.2, s=.8, r=.1) / 4

def pluck(note, dur):
    n = int(dur * SR); t = np.arange(n) / SR
    return additive(midi(note), n, [1, .4, .2, .1]) * np.exp(-t / .18) / 1.5

def whistle_note(note, dur, glide=None):
    n = int(dur * SR); f = midi(note)
    s = additive(f, n, [1, .05], vib=.012, vib_rate=6, glide=(f, midi(glide)) if glide else None)
    s += .03 * bandnoise(n, 1500, 6000)
    return s * env(n, a=.03, d=.2, s=.85, r=.05)

def lounge():
    beat = .55                                                  # bossa de ascensor, un compás de 2 acordes que se repite
    chords = [((53, 57, 60, 64), 41), ((52, 55, 59, 62), 40)]  # Fmaj7, Em7
    b = 0
    while b * beat < HIT - .01:
        t = b * beat; chord, root = chords[(b // 4) % 2]
        if b % 4 == 0: put(epiano(chord, beat * 3.8), t, .7)
        put(bass(root if b % 2 == 0 else root + 7, beat * .5), t, .7)
        put(snap(), t + beat * .5, .25)
        b += 1
    melody = [(72, 1), (69, 1), (71, 2), (69, 1), (67, 1), (64, 2)]   # la misma frase una y otra vez
    t = 0.0
    while t < HIT - .5:
        for note, beats in melody:
            if t >= HIT - .5: break
            put(epiano((note,), beats * beat * .9), t, .5); t += beats * beat
    for at in (1.75, 6.2, 10.95):                               # se enoja, cada vez más
        put(growl(.55), at, .7 + .1 * (at > 6) + .1 * (at > 10))
    for note in (53, 57, 60, 64, 69): put(epiano((note,), 2.4), HIT, .9)
    put(kick(), HIT, .8)

def whistle():
    # Tiempos locales: la música entra a los 2,35 s del clip de 10 s (zancadilla, versión exagerada).
    put(slide_whistle_down(), .05, .6)                          # tropiezo y vuelo
    n = int(.5 * SR); t = np.arange(n) / SR
    for at, g in ((1.35, 1.0), (1.8, .5)):                      # cae al suelo y rebota
        put(np.sin(2 * np.pi * np.cumsum(70 + 60 * np.exp(-t / .03)) / SR) * np.exp(-t / .15), at, g)
        put(bandnoise(n, 100, 900) * np.exp(-t / .08) * .5, at, .8 * g)
    tune = [(79, .3), (76, .3), (79, .3), (84, .6), (83, .3), (79, .3), (76, .6)]
    t0 = 2.95                                                    # silbido «yo no fui»
    for note, d in tune:
        put(whistle_note(note, d * .9), t0, .5); t0 += d
    for i in range(4): put(pluck(48 if i % 2 == 0 else 55, .4), 2.95 + i * .6, .45)
    t0 = 6.55                                                    # vuelve a silbar tras mirar de reojo
    for note, d in ((77, .3), (79, .3), (81, .4)):
        put(whistle_note(note, d * .9), t0, .5); t0 += d
    put(whistle_note(72, .5, glide=84), HIT - .45, .4)
    for note in (60, 64, 67, 72): put(pluck(note, 1.8), HIT, .5)
    put(kick(), HIT, .7)

def slide_whistle_down():
    n = int(.75 * SR); s = additive(1800, n, [1, .15], glide=(1800, 350), vib=.01, vib_rate=9)
    return s * env(n, a=.02, d=.3, s=.9, r=.08)

{"sad": sad, "smooth": smooth, "lounge": lounge, "whistle": whistle}[KIND]()
mix /= np.abs(mix).max() + 1e-9; mix *= .89
f = int(.5 * SR); mix[-f:] *= np.linspace(1, 0, f)
with wave.open(sys.argv[2], "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix * 32767).astype(np.int16).tobytes())
