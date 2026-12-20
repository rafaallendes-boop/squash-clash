"""Tanda 1 de reels (18 dic 2026). python3 -I reels.py [nombre ...]"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from reelkit import *

OUT = os.path.join(ROOT, "reels")

def reel_tiempo():
    A, P = "02-rally-atrasado.png", "05-rally-perfecto.png"
    sc = [
        Shot(0.0, 3.7, A, [(0, 603, 1350, 1206), (1, 470, 1650, 800)]),
        Shot(3.5, 7.2, A, [(0, 470, 1650, 800), (0.55, 560, 2050, 900), (1, 600, 2160, 860)], marks=[(4.6, 7.2, "ring", (600, 2312, 190))], fade_in=0.2),
        Shot(7.0, 11.3, P, [(0, 585, 1700, 700), (0.4, 590, 1750, 800), (1, 600, 2100, 1000)], marks=[(7.0, 8.6, "ring", (585, 1650, 130)), (9.0, 11.3, "ring", (600, 2312, 190))], flash=True),
        Card(11.1, 15.2, picture_card("carrusel-como-se-juega/3_suelta.png")[0], fade_in=0.25, bg=CREAM),
        Card(15.0, 19.0, end_card(), fade_in=0.25),
    ]
    tx = [
        Text(0.15, 3.6, "¿LE PEGAS\nA TIEMPO?", 300, 175, WHITE, band=True),
        Text(3.8, 7.0, "SI SUELTAS TARDE...", 330, 120, WHITE, band=True, anim="rise"),
        Text(7.2, 11.1, "...O JUSTO\nA TIEMPO", 300, 160, YEL, band=True),
        Text(11.4, 15.0, "EL TRUCO", 95, 110, DARK, stroke=0, anim="rise"),
    ]
    snd = {"music": ("music-match.wav", 0.32), "sfx": [
        ("impact-valid.wav", 4.55, 0.9), ("scape-bounce-floor.wav", 5.1, 0.6), ("impact-perfect.wav", 7.0, 1.0),
        ("scape-front-wall.wav", 7.35, 0.8), ("scape-applause.wav", 7.7, 0.7), ("scape-ui-click.wav", 11.1, 0.6),
        ("scape-point-won.wav", 15.05, 0.8)]}
    return render("01-le-pegas-a-tiempo", 19.0, sc, tx, snd, OUT, cover_t=1.5)

def reel_titan():
    E = "06-elige-jugador.png"
    names = ["COMPLETO", "FONDISTA", "DEFINIDOR", "ESTRATEGA"]
    def lista(c, u):
        Text(0.0, 99, "4 FORMAS\nDE JUGAR", 260, 150, WHITE, stroke=0).draw(c, u)
        for i, n in enumerate(names):
            Text(0.35 + 0.4 * i, 99, n, 640 + i * 165, 130, YEL if n == "ESTRATEGA" else WHITE, stroke=0).draw(c, u)
        Text(2.2, 99, "¿CUÁL ERES TÚ?", 1340, 110, CORAL, stroke=0, anim="rise").draw(c, u)
    sc = [
        Shot(0.0, 4.1, E, [(0, 600, 786, 1206), (1, 600, 760, 1100)], marks=[(1.2, 4.1, "ring", (600, 700, 235))]),
        Shot(3.9, 8.4, E, [(0, 600, 1600, 900), (1, 600, 1628, 820)], fade_in=0.25),
        Shot(8.2, 12.2, E, [(0, 600, 2000, 1100), (1, 600, 2095, 1100)], marks=[(9.0, 12.2, "box", (40, 1830, 1170, 2140))], fade_in=0.25),
        Card(12.0, 15.6, lista, fade_in=0.25),
        Card(15.4, 19.0, end_card(), fade_in=0.25),
    ]
    tx = [
        Text(0.15, 3.9, "¿QUÉ TITÁN\nERES?", 280, 170, WHITE, band=True),
        Text(4.1, 8.2, "CADA TITÁN JUEGA\nDISTINTO", 200, 125, WHITE, band=True, anim="rise"),
        Text(8.4, 12.0, "Y TODOS TIENEN\nUN PUNTO DÉBIL", 300, 125, YEL, band=True, anim="rise"),
    ]
    snd = {"music": ("music-menu.wav", 0.35), "sfx": [
        ("scape-ui-click.wav", 1.2, 0.7), ("scape-ui-click.wav", 4.0, 0.5), ("scape-ui-click.wav", 8.3, 0.5)] +
        [("scape-ui-click.wav", 12.35 + 0.4 * i, 0.7) for i in range(4)] + [("scape-point-won.wav", 15.45, 0.8)]}
    return render("02-elige-tu-titan", 19.0, sc, tx, snd, OUT, cover_t=1.8)

def reel_camino():
    M, C, R = "01-menu.png", "03-camino-los-angeles.png", "04-repeticion.png"
    sc = [
        Shot(0.0, 3.6, M, [(0, 600, 900, 1206), (1, 600, 780, 1120)]),
        Shot(3.4, 10.2, C, [(0, 600, 1050, 1150), (0.25, 600, 1050, 1150), (0.85, 600, 1750, 1150), (1, 600, 1780, 1150)],
             marks=[(4.0, 6.0, "box", (70, 750, 1135, 950)), (8.6, 10.2, "box", (70, 2025, 1135, 2160))], fade_in=0.25, fill=CREAM),
        Shot(10.0, 14.4, R, [(0, 620, 1250, 1206), (1, 620, 1300, 760)], marks=[(11.6, 14.4, "box", (110, 2320, 560, 2470))], fade_in=0.25),
        Card(14.2, 18.0, end_card(), fade_in=0.25),
    ]
    tx = [
        Text(0.15, 3.4, "TU CARRERA EMPIEZA\nEN EL BARRIO", 300, 120, WHITE, band=True),
        Text(3.6, 6.8, "8 ETAPAS\nDESDE ÑUÑOA...", 300, 135, WHITE, band=True, anim="rise"),
        Text(6.9, 10.0, "...HASTA LA GRAN FINAL\nEN LOS ÁNGELES", 300, 115, YEL, band=True, anim="rise"),
        Text(10.2, 14.2, "REVIVE CADA PUNTO\nEN CÁMARA LENTA", 300, 120, WHITE, band=True),
    ]
    snd = {"music": ("music-match.wav", 0.32), "sfx": [
        ("scape-ui-click.wav", 3.5, 0.6), ("scape-ui-click.wav", 4.0, 0.6), ("scape-ui-click.wav", 8.6, 0.6),
        ("scape-applause-ovation.wav", 9.0, 0.5), ("impact-perfect.wav", 10.4, 0.9), ("scape-front-wall.wav", 10.8, 0.7),
        ("scape-point-won.wav", 14.25, 0.8)]}
    return render("03-camino-a-los-angeles", 18.0, sc, tx, snd, OUT, cover_t=1.5)

REELS = {"tiempo": reel_tiempo, "titan": reel_titan, "camino": reel_camino}
if __name__ == "__main__":
    for k in (sys.argv[1:] or REELS):
        print(REELS[k]())
