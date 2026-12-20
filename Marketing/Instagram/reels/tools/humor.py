"""Reels de humor (18 dic 2026): «chapa en el match ball» (en Chile, «chapa» = tin) y «boast por accidente».
Clips de 9 s de la rama reel/nick-baile (Recordings/reel-humor/, copias en material/humor/): jugada con sonidos del juego
hasta el corte de los 3,6 s, reacción con música original (music_humor.py) y tarjeta de cierre.
Uso: python3 -I humor.py [tin|boast]"""
import os, sys, subprocess, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from reelkit import *
import reelkit, nickbaile

OUT = os.path.join(ROOT, "reels")
CLIP, CARD, CUT = 9.0, 2.5, 3.6
nickbaile.SRC = os.path.join(MAT, "humor")

def sound(path, kind, sfx, dur, music_at=CUT, match_until=CUT):
    a = os.path.join(MAT, "audio"); music = os.path.join(tempfile.gettempdir(), f"humor-{kind}.wav")
    subprocess.run([sys.executable, "-I", os.path.join(HERE, "music_humor.py"), kind, music], check=True)
    args = ["ffmpeg", "-loglevel", "error", "-y", "-i", os.path.join(a, "music-match.wav"), "-i", music]
    for f, _, _ in sfx: args += ["-i", os.path.join(a, f)]
    ms = int(music_at * 1000)
    mu = max(match_until, 0.6)
    fl = [f"[0:a]atrim=0:{mu},volume={0.22 if match_until > 0 else 0},afade=t=out:st={mu - 0.5}:d=0.5[m]", f"[1:a]adelay={ms}|{ms},volume=0.95[f]"]
    labels = "[m][f]"
    for i, (_, t, v) in enumerate(sfx, 2):
        d = int(t * 1000); fl.append(f"[{i}:a]adelay={d}|{d},volume={v}[s{i}]"); labels += f"[s{i}]"
    fl.append(f"{labels}amix=inputs={len(sfx) + 2}:normalize=0:duration=longest,apad,atrim=0:{dur},aresample=44100,"
              f"loudnorm=I=-14:TP=-1.5:LRA=11,aresample=44100,pan=stereo|c0=c0|c1=c0[out]")
    args += ["-filter_complex", ";".join(fl), "-map", "[out]", "-t", str(dur), path]
    subprocess.run(args, check=True)

def build(name, video, kind, sfx, texts, cover_t, cover_texts, clip=CLIP, tagline="DISPONIBLE EN IPHONE", music_at=CUT, match_until=CUT):
    dur = clip + CARD
    sc = [nickbaile.Clip(0.0, clip + 0.25, video, name), Card(clip, dur, end_card(tagline), fade_in=0.25)]
    reelkit.audio = lambda spec, d, out: sound(out, kind, sfx, dur, music_at, match_until)
    mp4 = render(name, dur, sc, texts, {}, OUT)
    c = sc[0].render(cover_t)
    for tx in cover_texts: tx.draw(c, 1.0)
    c.convert("RGB").save(os.path.join(OUT, name + "-portada.jpg"), quality=92)
    return mp4

def tin():
    sfx = [("impact-valid.wav", 0.70, 1.0), ("scape-front-wall.wav", 2.02, 1.0), ("scape-ui-click.wav", 2.04, 0.8),
           ("scape-bounce-floor.wav", 3.35, 0.8)]
    tx = [Text(0.15, CUT - 0.1, "CUANDO LE PEGAS A LA CHAPA...", 170, 88, WHITE, band=True),
          Text(2.05, CUT - 0.1, "...EN EL MATCH BALL", 320, 100, CORAL, band=True),
          Text(5.6, CLIP - 0.1, "NOOOOOOO", 170, 150, CORAL, band=True)]
    cover = [Text(0, 99, "CUANDO LE PEGAS A LA CHAPA...", 170, 88, WHITE, band=True, anim="none"),
             Text(0, 99, "...EN EL MATCH BALL", 320, 100, CORAL, band=True, anim="none")]
    return build("05-chapa", "03-tin.mp4", "sad", sfx, tx, 6.4, cover)

def boast():
    sfx = [("impact-valid.wav", 0.70, 0.9), ("scape-front-wall.wav", 1.20, 0.9), ("scape-front-wall.wav", 2.00, 1.0),
           ("scape-bounce-floor.wav", 2.50, 0.8), ("scape-bounce-floor.wav", 2.90, 0.6), ("scape-applause.wav", 3.0, 0.7)]
    tx = [Text(0.15, CUT - 0.1, "CUANDO TE SALE UN BOAST\nPOR ACCIDENTE...", 170, 100, WHITE, band=True),
          Text(4.0, CLIP - 0.1, "...Y ACTÚAS COMO SI\nLO HUBIERAS PLANEADO", 170, 100, YEL, band=True)]
    cover = [Text(0, 99, "CUANDO TE SALE UN BOAST\nPOR ACCIDENTE...", 170, 100, WHITE, band=True, anim="none")]
    return build("06-boast", "04-boast.mp4", "smooth", sfx, tx, 7.4, cover)

def calentamiento():
    sfx = []
    for n in range(13):
        t = n * 1.1
        sfx += [("impact-valid.wav", t, 0.7), ("scape-front-wall.wav", t + 0.495, 0.6), ("scape-bounce-floor.wav", t + 0.8, 0.35)]
    counts = [1, 2, 3, 4, 12, 58, 127, 240, 388, 516, 702, 888, 1000]
    tx = [Text(0.15, 14.0 - 0.1, "EL CALENTAMIENTO\nCON ESE AMIGO...", 150, 100, WHITE, band=True)]
    for n, c in enumerate(counts):
        t0 = n * 1.1 + 0.05; t1 = 14.0 - 0.1 if n == len(counts) - 1 else (n + 1) * 1.1 + 0.05
        tx.append(Text(t0, t1, f"PARALELA N.º {c}", 1560, 110 if c < 1000 else 130, YEL if c < 1000 else CORAL, band=True, anim="pop" if c == 1000 else "none"))
    cover = [Text(0, 99, "EL CALENTAMIENTO\nCON ESE AMIGO...", 150, 100, WHITE, band=True, anim="none"),
             Text(0, 99, "PARALELA N.º 1000", 1560, 130, CORAL, band=True, anim="none")]
    return build("07-calentamiento", "05-calentamiento.mp4", "lounge", sfx, tx, 6.35, cover, clip=14.0,
                 tagline="MUY PRONTO EN IPHONE", music_at=0.0, match_until=0.0)

def zancadilla():
    sfx = [("impact-valid.wav", 0.0, 0.9), ("scape-front-wall.wav", 1.3, 0.9), ("scape-bounce-floor.wav", 2.75, 0.7),
           ("scape-bounce-floor.wav", 4.2, 0.5), ("scape-applause.wav", 3.85, 0.5)]
    tx = [Text(0.15, 3.9, "CUANDO TU RIVAL VA\nA LA PELOTA Y TÚ...", 150, 100, WHITE, band=True),
          Text(4.0, 10.0 - 0.1, "...FUE SIN QUERER", 150, 120, YEL, band=True)]
    cover = [Text(0, 99, "CUANDO TU RIVAL VA\nA LA PELOTA Y TÚ...", 150, 100, WHITE, band=True, anim="none")]
    return build("08-zancadilla", "06-zancadilla.mp4", "whistle", sfx, tx, 4.6, cover, clip=10.0,
                 tagline="MUY PRONTO EN IPHONE", music_at=2.35, match_until=2.4)

if __name__ == "__main__":
    for n in sys.argv[1:] or ["tin", "boast", "calentamiento", "zancadilla"]: print({"tin": tin, "boast": boast, "calentamiento": calentamiento, "zancadilla": zancadilla}[n]())
