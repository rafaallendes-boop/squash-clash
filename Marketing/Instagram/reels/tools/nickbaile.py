"""Reel «Nick + baile» (18 dic 2026): la jugada al nick (4,9 s, sonidos del juego), el baile con música graciosa original y un cierre corto.
Videos de origen: rama reel/nick-baile del repo, Recordings/reel-nick-baile/ (copias en material/nick-baile/).
Uso: python3 -I nickbaile.py"""
import os, sys, subprocess, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from reelkit import *

OUT = os.path.join(ROOT, "reels")
SRC = os.path.join(MAT, "nick-baile")
NICK, DANCE, CARD, DUR = 4.9, 7.2, 2.5, 14.6
T_DANCE, T_CARD = NICK, NICK + DANCE

def frames(video, name):
    d = os.path.join(tempfile.gettempdir(), "nickbaile-" + name); os.makedirs(d, exist_ok=True)
    if not os.listdir(d):
        subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-i", os.path.join(SRC, video), "-vf", f"fps={FPS}", "-q:v", "2",
                        os.path.join(d, "%04d.jpg")], check=True)
    return d, sorted(os.listdir(d))

class Clip:
    """Video a 30 fps entre start y end; el último cuadro se mantiene si falta."""
    def __init__(self, start, end, video, name, fade_in=0.0, flash=False):
        self.start, self.end, self.fade_in, self.flash = start, end, fade_in, flash
        self.dir, self.files = frames(video, name)
    def render(self, t):
        i = min(len(self.files) - 1, int(round((t - self.start) * FPS)))
        return Image.open(os.path.join(self.dir, self.files[i])).convert("RGBA")

def sound(path):
    a = os.path.join(MAT, "audio"); music = os.path.join(tempfile.gettempdir(), "nickbaile-music.wav")
    subprocess.run([sys.executable, "-I", os.path.join(HERE, "music_funny.py"), music], check=True)
    # Jugada: música del partido bajita que se apaga antes del nick, golpe, pared frontal, el nick y la ovación.
    sfx = [("impact-perfect.wav", 0.60, 1.0), ("scape-front-wall.wav", 1.05, 0.9), ("scape-front-wall.wav", 2.70, 1.0),
           ("scape-bounce-floor.wav", 2.74, 0.9), ("scape-applause-ovation.wav", 3.05, 0.8), ("scape-point-won.wav", 3.0, 0.6)]
    args = ["ffmpeg", "-loglevel", "error", "-y", "-i", os.path.join(a, "music-match.wav"), "-i", music]
    for f, _, _ in sfx: args += ["-i", os.path.join(a, f)]
    fl = ["[0:a]atrim=0:2.7,volume=0.22,afade=t=out:st=2.2:d=0.5[m]",
          f"[1:a]adelay={int(T_DANCE * 1000)}|{int(T_DANCE * 1000)},volume=0.95[f]"]
    labels = "[m][f]"
    for i, (_, t, v) in enumerate(sfx, 2):
        ms = int(t * 1000); fl.append(f"[{i}:a]adelay={ms}|{ms},volume={v}[s{i}]"); labels += f"[s{i}]"
    fl.append(f"{labels}amix=inputs={len(sfx) + 2}:normalize=0:duration=longest,apad,atrim=0:{DUR},aresample=44100,"
              f"loudnorm=I=-14:TP=-1.5:LRA=11,aresample=44100,pan=stereo|c0=c0|c1=c0[out]")
    args += ["-filter_complex", ";".join(fl), "-map", "[out]", "-t", str(DUR), path]
    subprocess.run(args, check=True)

def main():
    sc = [
        Clip(0.0, T_DANCE, "01-nick.mp4", "nick"),
        Clip(T_DANCE, T_CARD + 0.25, "02-baile.mp4", "baile", flash=True),
        Card(T_CARD, DUR, end_card(), fade_in=0.25),
    ]
    tx = [
        Text(0.15, NICK - 0.1, "CUANDO METES UN NICK...", 170, 100, WHITE, band=True),
        Text(2.75, NICK - 0.1, "...Y SALE RASANTE", 320, 100, YEL, band=True),
        Text(T_DANCE + 0.5, T_CARD - 0.1, "CELEBRACIÓN\nOBLIGATORIA", 150, 110, YEL, band=True),
    ]
    # reelkit.render arma el audio con una sola música: aquí se reemplaza por la mezcla propia.
    import reelkit
    reelkit.audio = lambda spec, dur, out: sound(out)
    mp4 = render("04-nick-baile", DUR, sc, tx, {}, OUT)
    # Portada: el baile con los brazos arriba y el gancho completo.
    c = sc[1].render(T_DANCE + 4.3)
    for line in (Text(0, 99, "CUANDO METES UN NICK...", 170, 100, WHITE, band=True, anim="none"),
                 Text(0, 99, "...Y SALE RASANTE", 320, 100, YEL, band=True, anim="none")):
        line.draw(c, 1.0)
    c.convert("RGB").save(os.path.join(OUT, "04-nick-baile-portada.jpg"), quality=92)
    return mp4

if __name__ == "__main__":
    print(main())
