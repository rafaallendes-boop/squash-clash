"""Reelkit: arma reels 9:16 (1080x1920, 30 fps) de Squash Titans a partir de capturas fijas del juego.
Cámara con zoom y paneo sobre cada captura, textos animados, tarjeta final y audio propio del juego.
Uso: python3 -I reelkit.py  (desde cualquier carpeta; lee reels.py al lado de este archivo).
Requiere Pillow y ffmpeg."""
import math, os, subprocess, tempfile
from PIL import Image, ImageDraw, ImageFont

W, H, FPS = 1080, 1920, 30
YEL = (234, 250, 82); DARK = (33, 28, 38); WHITE = (255, 255, 255); CORAL = (243, 128, 92); CREAM = (251, 241, 220)
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))          # .../instagram
MAT = os.path.join(ROOT, "material")
F_HEAD = os.path.join(MAT, "fonts", "BarlowCondensed-ExtraBoldItalic.ttf")
F_BOLD = os.path.join(MAT, "fonts", "Rubik-Bold.ttf")
F_REG = os.path.join(MAT, "fonts", "Rubik-Regular.ttf")

def ease(x):
    x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)

def back_out(x):
    x = max(0.0, min(1.0, x)); c = 1.7; return 1 + (c + 1) * (x - 1) ** 3 + c * (x - 1) ** 2

_fonts = {}
def font(path, size):
    k = (path, size)
    if k not in _fonts: _fonts[k] = ImageFont.truetype(path, size)
    return _fonts[k]

_imgs = {}
def load(name):
    if name not in _imgs:
        p = name if os.path.isabs(name) else os.path.join(MAT, name)
        if not os.path.exists(p): p = os.path.join(ROOT, name)
        _imgs[name] = Image.open(p).convert("RGB")
    return _imgs[name]

# ---------- text ----------
_txt = {}
def text_img(text, size, fill, path=F_HEAD, stroke=0, band=False, spacing=0):
    k = (text, size, fill, path, stroke, band)
    if k in _txt: return _txt[k]
    f = font(path, size); lines = text.split("\n")
    d = ImageDraw.Draw(Image.new("RGBA", (1, 1)))
    boxes = [d.textbbox((0, 0), l, font=f, stroke_width=stroke) for l in lines]
    lh = int(size * 1.02) + spacing
    tw = max(b[2] - b[0] for b in boxes); th = lh * len(lines)
    pad = 40 if band else 16
    bw = max(tw + 2 * pad, W - 100) if band else tw + 2 * pad
    im = Image.new("RGBA", (bw, th + 2 * pad), (0, 0, 0, 0)); dr = ImageDraw.Draw(im)
    if band:
        dr.rounded_rectangle([0, 0, im.width - 1, im.height - 1], radius=36, fill=DARK + (250,))
    for i, (l, b) in enumerate(zip(lines, boxes)):
        x = (bw - (b[2] - b[0])) // 2 - b[0]; y = pad + i * lh - int(size * 0.08)
        if not band:  # sombra
            dr.text((x + 6, y + 8), l, font=f, fill=(0, 0, 0, 120), stroke_width=stroke, stroke_fill=(0, 0, 0, 120))
        dr.text((x, y), l, font=f, fill=fill + (255,) if len(fill) == 3 else fill, stroke_width=stroke, stroke_fill=DARK + (255,))
    _txt[k] = im; return im

class Text:
    """Texto entre t0 y t1 (s), centrado en x, con su borde superior en y. anim: pop | rise | none."""
    def __init__(self, t0, t1, text, y, size=130, fill=WHITE, path=F_HEAD, stroke=7, band=False, anim="pop", x=W // 2):
        self.__dict__.update(locals()); del self.__dict__["self"]
    def draw(self, canvas, t):
        if not (self.t0 <= t < self.t1): return
        im = text_img(self.text, self.size, self.fill, self.path, self.stroke, self.band)
        a_in = (t - self.t0) / 0.25; a_out = (self.t1 - t) / 0.2
        alpha = min(1.0, a_in, a_out); s = 1.0; dy = 0
        if self.anim == "pop": s = 0.6 + 0.4 * back_out(a_in) if a_in < 1 else 1.0
        if self.anim == "rise": dy = int(60 * (1 - ease(a_in)))
        if s != 1.0: im = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))), Image.BICUBIC)
        if alpha < 1:
            im = im.copy(); im.putalpha(im.getchannel("A").point(lambda v: int(v * max(0, alpha))))
        canvas.alpha_composite(im, (int(self.x - im.width / 2), int(self.y + dy + (1 - s) * im.height / 2)))

# ---------- scenes ----------
class Shot:
    """Captura con cámara: keys = [(fracción 0..1, cx, cy, ancho de recorte en px de la captura)].
    marks = [(t0, t1, 'ring'|'box', datos en px de la captura)]. fade_in: fundido desde la escena anterior."""
    def __init__(self, start, end, img, keys, marks=(), fade_in=0.0, fill=DARK, flash=False):
        self.__dict__.update(locals()); del self.__dict__["self"]
    def cam(self, t):
        f = (t - self.start) / (self.end - self.start); ks = self.keys
        if f <= ks[0][0]: return ks[0][1:]
        for a, b in zip(ks, ks[1:]):
            if f <= b[0]:
                u = ease((f - a[0]) / (b[0] - a[0]))
                return tuple(a[i] + (b[i] - a[i]) * u for i in (1, 2, 3))
        return ks[-1][1:]
    def render(self, t):
        im = load(self.img); cx, cy, cw = self.cam(t); ch = cw * H / W
        box = (cx - cw / 2, cy - ch / 2, cx + cw / 2, cy + ch / 2)
        fr = im.transform((W, H), Image.Transform.EXTENT, box, resample=Image.BICUBIC, fillcolor=self.fill).convert("RGBA")
        if self.marks:
            ov = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(ov)
            k = W / cw
            for t0, t1, kind, data in self.marks:
                if not (t0 <= t < t1): continue
                u = (t - t0); a = int(255 * min(1, u / 0.15, (t1 - t) / 0.2))
                if kind == "ring":
                    sx, sy, r = data; ox = (sx - box[0]) * k; oy = (sy - box[1]) * k
                    rr = r * k * (1.25 - 0.25 * ease(u / 0.35)) * (1 + 0.04 * math.sin(u * 8))
                    d.ellipse([ox - rr, oy - rr, ox + rr, oy + rr], outline=YEL + (a,), width=12)
                else:
                    x0, y0, x1, y1 = data
                    d.rounded_rectangle([(x0 - box[0]) * k, (y0 - box[1]) * k, (x1 - box[0]) * k, (y1 - box[1]) * k], radius=24, outline=YEL + (a,), width=12)
            fr.alpha_composite(ov)
        return fr

class Card:
    """Escena dibujada: fn(canvas, segundos desde el inicio)."""
    def __init__(self, start, end, fn, fade_in=0.0, flash=False, bg=DARK):
        self.__dict__.update(locals()); del self.__dict__["self"]
    def render(self, t):
        c = Image.new("RGBA", (W, H), self.bg + (255,)); self.fn(c, t - self.start); return c

def picture_card(img, zoom=(1.0, 1.06), bg=CREAM):
    """Una imagen (p. ej. una lámina 4:5 del carrusel) centrada sobre un color, con zoom lento."""
    def fn(c, u):
        im = load(img); s = W / im.width * (zoom[0] + (zoom[1] - zoom[0]) * min(1, u / 4))
        r = im.resize((int(im.width * s), int(im.height * s)), Image.BICUBIC)
        c.paste(r, ((W - r.width) // 2, (H - r.height) // 2))
    return fn, bg

def end_card(tagline="MUY PRONTO EN IPHONE"):
    icon = load("08-icono.png")
    def fn(c, u):
        s = 0.7 + 0.3 * back_out(u / 0.45); size = int(430 * s)
        c.paste(icon.resize((size, size), Image.BICUBIC), ((W - size) // 2, 560 - size // 2))
        Text(0.15, 99, "SQUASH TITANS", 850, 170, WHITE, stroke=0, anim="pop").draw(c, u)
        Text(0.45, 99, tagline, 1060, 92, YEL, stroke=0, anim="rise").draw(c, u)
        Text(0.75, 99, "@squashtitans", 1200, 58, WHITE, path=F_BOLD, stroke=0, anim="rise").draw(c, u)
    return fn

# ---------- render ----------
def audio(spec, dur, out):
    """spec: {'music': (archivo, volumen), 'sfx': [(archivo, segundo, volumen)]}"""
    a = os.path.join(MAT, "audio"); args = ["ffmpeg", "-loglevel", "error", "-y"]
    music, mv = spec["music"]
    args += ["-stream_loop", "-1", "-i", os.path.join(a, music)]
    for f, _, _ in spec["sfx"]: args += ["-i", os.path.join(a, f)]
    fl = [f"[0:a]atrim=0:{dur},volume={mv},afade=t=in:d=0.4,afade=t=out:st={dur - 1.2}:d=1.2[m]"]
    labels = "[m]"
    for i, (_, t, v) in enumerate(spec["sfx"], 1):
        ms = int(t * 1000); fl.append(f"[{i}:a]adelay={ms}|{ms},volume={v}[s{i}]"); labels += f"[s{i}]"
    fl.append(f"{labels}amix=inputs={len(spec['sfx']) + 1}:normalize=0:duration=first,aresample=44100,loudnorm=I=-14:TP=-1.5:LRA=11,aresample=44100,pan=stereo|c0=c0|c1=c0[out]")
    args += ["-filter_complex", ";".join(fl), "-map", "[out]", "-t", str(dur), out]
    subprocess.run(args, check=True)

def render(name, dur, scenes, texts, sound, outdir, cover_t=None):
    os.makedirs(outdir, exist_ok=True)
    wav = os.path.join(tempfile.gettempdir(), name + ".wav"); audio(sound, dur, wav)
    mp4 = os.path.join(outdir, name + ".mp4")
    p = subprocess.Popen(["ffmpeg", "-loglevel", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
                          "-i", wav, "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-pix_fmt", "yuv420p", "-profile:v", "high",
                          "-c:a", "aac", "-b:a", "192k", "-shortest", "-movflags", "+faststart", mp4], stdin=subprocess.PIPE)
    n = int(round(dur * FPS))
    for i in range(n):
        t = i / FPS; frame = None
        for sc in scenes:
            if not (sc.start <= t < sc.end): continue
            fr = sc.render(t)
            if frame is None: frame = fr
            else:
                a = 1.0 if sc.fade_in <= 0 else min(1, (t - sc.start) / sc.fade_in)
                frame = Image.blend(frame, fr, a) if a < 1 else fr
            if sc.flash and t - sc.start < 0.18:
                frame = Image.blend(frame, Image.new("RGBA", (W, H), (255, 255, 255, 255)), 0.85 * (1 - (t - sc.start) / 0.18))
        if frame is None: frame = Image.new("RGBA", (W, H), DARK + (255,))
        for tx in texts: tx.draw(frame, t)
        if cover_t is not None and i == int(cover_t * FPS): frame.convert("RGB").save(os.path.join(outdir, name + "-portada.jpg"), quality=92)
        p.stdin.write(frame.convert("RGB").tobytes())
    p.stdin.close(); p.wait()
    if p.returncode: raise SystemExit(f"ffmpeg falló en {name}")
    os.remove(wav); return mp4
