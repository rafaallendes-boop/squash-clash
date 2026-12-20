"""Carruseles 4:5 (1080x1350) de Squash Titans. python3 -I carousels.py"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from reelkit import YEL, DARK, WHITE, CORAL, CREAM, F_HEAD, F_BOLD, F_REG, font, load, ROOT
from PIL import Image, ImageDraw

CW, CH = 1080, 1350
GRAY = (170, 162, 180); PANEL = (48, 41, 56)
OUT = os.path.join(ROOT, "carruseles")

def canvas(bg=DARK): return Image.new("RGB", (CW, CH), bg)

def ctext(d, y, text, f, fill, x=CW // 2, anchor="ma"):
    d.text((x, y), text, font=f, fill=fill, anchor=anchor)

def wrap(d, text, f, width):
    words, lines, cur = text.split(), [], ""
    for w in words:
        t = (cur + " " + w).strip()
        if d.textlength(t, font=f) <= width: cur = t
        else: lines.append(cur); cur = w
    return lines + [cur]

def para(d, y, text, f, fill, width=880, gap=10, x=CW // 2, anchor="ma"):
    for l in wrap(d, text, f, width):
        d.text((x, y), l, font=f, fill=fill, anchor=anchor); y += f.size + gap
    return y

def footer(d, label):
    ctext(d, 1270, "SQUASH TITANS", font(F_BOLD, 26), CORAL)
    if label: ctext(d, 60, label, font(F_BOLD, 28), GRAY)

def avatar(size):
    im = load("06-elige-jugador.png").crop((375, 475, 825, 925)).resize((size, size), Image.LANCZOS)
    m = Image.new("L", (size, size), 0); ImageDraw.Draw(m).ellipse([0, 0, size - 1, size - 1], fill=255)
    return im, m

AXES = ["Velocidad", "Resistencia", "Drive", "Potencia", "Control", "Volea", "Revés", "Colocación"]
# Valores como los muestra el selector del juego (Players.v1.json: Speed, Endurance, Forehand, Power, Control, Volley, Backhand, Positioning).
PLAYERS = [
    ("COMPLETO", "Cambia de plan a mitad del punto.", "Puedes alternar entre el fondo y la red.", "Un especialista te supera en su terreno.", [50, 50, 50, 50, 50, 50, 50, 50]),
    ("FONDISTA", "Alarga el punto desde el fondo.", "Corre más rápido y casi no se cansa.", "Pega más suave y le cuesta llegar a la volea.", [65, 80, 50, 30, 50, 30, 50, 45]),
    ("DEFINIDOR", "Ataca la pelota antes del bote.", "Pega más fuerte, sobre todo de drive, con buen control, y llega a más voleas.", "Se cansa antes, vuelve lento a la T y su revés es más flojo que su drive.", [45, 25, 65, 80, 60, 70, 35, 20]),
    ("ESTRATEGA", "Abre la cancha y cambia la profundidad.", "Falla menos mal parado y su revés es mejor que su drive.", "Se cansa antes que Completo, pega más suave y su drive es más flojo que su revés.", [50, 45, 30, 35, 75, 40, 70, 55]),
]

def radar(d, cx, cy, r, vals):
    n = len(vals); pt = lambda i, k: (cx + r * k * math.sin(2 * math.pi * i / n), cy - r * k * math.cos(2 * math.pi * i / n))
    for k in (0.25, 0.5, 0.75, 1.0):
        d.polygon([pt(i, k) for i in range(n)], outline=(80, 72, 90))
    for i in range(n): d.line([pt(i, 0), pt(i, 1)], fill=(80, 72, 90), width=2)
    d.polygon([pt(i, 0.5) for i in range(n)], outline=GRAY)  # línea tenue = Completo
    poly = [pt(i, v / 100) for i, v in enumerate(vals)]
    ov = Image.new("RGBA", d.im.size if False else (CW, CH), (0, 0, 0, 0))
    return poly, pt

def player_slide(i):
    name, ident, strong, weak, vals = PLAYERS[i]
    c = canvas(); d = ImageDraw.Draw(c, "RGBA"); footer(d, f"TITÁN {i + 1} DE 4")
    ctext(d, 110, name, font(F_HEAD, 150), YEL)
    ctext(d, 275, ident, font(F_REG, 40), WHITE)
    cx, cy, r = CW // 2, 660, 215
    poly, pt = radar(d, cx, cy, r, vals)
    d.polygon(poly, fill=YEL + (90,), outline=YEL)
    for (x, y) in poly: d.ellipse([x - 7, y - 7, x + 7, y + 7], fill=YEL)
    for k, (ax, v) in enumerate(zip(AXES, vals)):
        x, y = pt(k, 1.28); f = font(F_REG, 30)
        lab = f"{ax} "; w = d.textlength(lab, font=f) + d.textlength(str(v), font=font(F_BOLD, 30))
        x0 = x - w / 2
        d.text((x0, y), lab, font=f, fill=WHITE, anchor="lm"); d.text((x0 + d.textlength(lab, font=f), y), str(v), font=font(F_BOLD, 30), fill=YEL, anchor="lm")
    y = 975
    d.text((90, y), "Fortaleza", font=font(F_BOLD, 32), fill=CORAL); y2 = para(d, y, strong, font(F_REG, 32), WHITE, 700, 8, 300, "la")
    y = max(y2, y + 50) + 30
    d.text((90, y), "Debilidad", font=font(F_BOLD, 32), fill=CORAL); para(d, y, weak, font(F_REG, 32), WHITE, 700, 8, 300, "la")
    return c

def titans():
    out = []
    c = canvas(); d = ImageDraw.Draw(c); footer(d, "")
    im, m = avatar(460); c.paste(im, ((CW - 460) // 2, 150), m)
    ctext(d, 660, "¿QUÉ TITÁN", font(F_HEAD, 190), WHITE); ctext(d, 850, "ERES?", font(F_HEAD, 190), YEL)
    ctext(d, 1080, "4 formas de jugar Squash Titans.", font(F_REG, 40), WHITE)
    ctext(d, 1140, "Desliza y elige el tuyo.", font(F_BOLD, 40), CORAL)
    out.append(c)
    out += [player_slide(i) for i in range(4)]
    c = canvas(); d = ImageDraw.Draw(c); footer(d, "")
    ctext(d, 200, "¿CUÁL", font(F_HEAD, 200), WHITE); ctext(d, 400, "ERES TÚ?", font(F_HEAD, 200), YEL)
    ctext(d, 680, "Comenta tu Titán:", font(F_BOLD, 46), WHITE)
    ctext(d, 750, "Completo, Fondista, Definidor o Estratega.", font(F_REG, 40), WHITE)
    ic = load("08-icono.png").resize((220, 220), Image.LANCZOS); c.paste(ic, ((CW - 220) // 2, 880))
    ctext(d, 1130, "Muy pronto en iPhone · @squashtitans", font(F_BOLD, 36), YEL)
    out.append(c)
    return "que-titan-eres", out

STAGES = [
    (1, "Liga del barrio", "Ñuñoa", "Checho Valdivia", "Fondista", "Fácil"),
    (2, "Abierto de verano", "Viña del Mar", "Nico Araneda", "Definidor", "Fácil"),
    (3, "Copa del Biobío", "Concepción", "Pancho Sanhueza", "Completo", "Fácil"),
    (4, "Regional Metropolitano", "Santiago", "Feña Riquelme", "Definidor", "Media"),
    (5, "Abierto de Cuyo", "Mendoza", "Facu Giménez", "Fondista", "Media"),
    (6, "Nacional", "Santiago", "Cote Errázuriz", "Completo", "Media"),
    (7, "Semifinal internacional", "Los Ángeles", "Juanca Villacís", "Definidor", "Difícil"),
    (8, "Gran final", "Los Ángeles", "Lucho Paredes", "Completo", "Difícil"),
]
LEVEL = {"Fácil": (120, 220, 160), "Media": YEL, "Difícil": CORAL}

def stage_row(d, y, s):
    n, cup, city, rival, style, lvl = s
    d.rounded_rectangle([70, y, CW - 70, y + 230], radius=28, fill=PANEL)
    d.ellipse([105, y + 55, 225, y + 175], fill=YEL); ctext(d, y + 115, str(n), font(F_HEAD, 90), DARK, x=165, anchor="mm")
    d.text((260, y + 40), cup, font=font(F_BOLD, 44), fill=WHITE)
    d.text((260, y + 100), city, font=font(F_HEAD, 56), fill=YEL)
    d.text((260, y + 170), f"Rival: {rival} · {style}", font=font(F_REG, 30), fill=GRAY)
    f = font(F_BOLD, 28); w = d.textlength(lvl, font=f)
    d.rounded_rectangle([CW - 110 - w - 30, y + 40, CW - 110, y + 88], radius=24, fill=LEVEL[lvl])
    d.text((CW - 110 - w - 15, y + 64), lvl, font=f, fill=DARK, anchor="lm")

def camino():
    out = []
    c = canvas(); d = ImageDraw.Draw(c); footer(d, "")
    shot = load("03-camino-los-angeles.png").crop((0, 150, 1206, 1350)).resize((603, 600), Image.LANCZOS)
    c.paste(shot, ((CW - 603) // 2, 650))
    ctext(d, 110, "DE ÑUÑOA", font(F_HEAD, 170), WHITE); ctext(d, 280, "A LOS ÁNGELES", font(F_HEAD, 150), YEL)
    ctext(d, 480, "8 partidos. Gana uno para abrir el siguiente.", font(F_REG, 38), WHITE)
    ctext(d, 545, "Desliza para ver el camino.", font(F_BOLD, 38), CORAL)
    out.append(c)
    for title, idx in (("EMPIEZA EN CASA", [0, 1, 2]), ("SUBE EL NIVEL", [3, 4, 5]), ("LA GRAN FINAL", [6, 7])):
        c = canvas(); d = ImageDraw.Draw(c); footer(d, "CAMINO A LOS ÁNGELES")
        ctext(d, 130, title, font(F_HEAD, 130), YEL)
        y = 330
        for k in idx: stage_row(d, y, STAGES[k]); y += 270
        out.append(c)
    c = canvas(); d = ImageDraw.Draw(c); footer(d, "")
    ctext(d, 220, "¿DESDE QUÉ", font(F_HEAD, 170), WHITE); ctext(d, 390, "CIUDAD JUEGAS?", font(F_HEAD, 150), YEL)
    para(d, 640, "Cuéntanos en los comentarios dónde juegas squash.", font(F_REG, 42), WHITE, 820)
    ic = load("08-icono.png").resize((220, 220), Image.LANCZOS); c.paste(ic, ((CW - 220) // 2, 880))
    ctext(d, 1130, "Muy pronto en iPhone · @squashtitans", font(F_BOLD, 36), YEL)
    out.append(c)
    return "camino-a-los-angeles", out

if __name__ == "__main__":
    for name, slides in (titans(), camino()):
        folder = os.path.join(OUT, name); os.makedirs(folder, exist_ok=True)
        for i, s in enumerate(slides, 1): s.save(os.path.join(folder, f"{i}.png"))
        prev = Image.new("RGB", (len(slides) * 360 + (len(slides) - 1) * 10, 450), WHITE)
        for i, s in enumerate(slides): prev.paste(s.resize((360, 450), Image.LANCZOS), (i * 370, 0))
        prev.save(os.path.join(folder, "preview.png")); print(folder, len(slides))
