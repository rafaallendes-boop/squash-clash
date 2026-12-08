# Evidencia SP-58: el saque globo y el vidrio (solo diagnóstico)

8 dic 2026, rama `sc/diag-saque-globo`, base `main` `796b780`. Defaults `207da8f2c636`, RallyParams `249979628e7c`, SimulationKey `166a96e319c7`. Informe: [2026-12-08-diagnostico-saque-globo.md](../../2026-12-08-diagnostico-saque-globo.md).

## Qué hay aquí

| Archivo | Qué es | SHA-256 |
|---|---|---|
| `lobsim.py` | Réplica en Python de P2-Analytic (`Core/Simulation/AnalyticBallSimulation.cs`) y de `ServePlanner.Typed`/`BoxPosition`. Desechable; no es código del producto ni lo usa el juego. | `2f2a26bd…242c` |
| `lobgrid.py` | Barrido de miras del frontis (x 0,5–5,9 y altura 1,9–4,5, cada 0,1 m) y velocidad horizontal (8–22 m/s, cada 0,5) desde los dos cuadros, con las reglas del saque aproximadas con margen. | `bf7158d1…d050` |
| `grid.tsv` | Salida de `lobgrid.py`: los 15.008 saques legales (7.504 por cuadro) con bote, toque del vidrio y segundo bote. | `c6c1e292…5d26` |
| `cases.py` / `cases.tsv` | Trazas completas de contactos de los saques de hoy, de las tres propuestas y del control. | `c53a086a…b08c` / `b34301d6…47e6` |

Reproducir (sin Unity): `python3 -I lobgrid.py > grid.tsv` y `python3 -I cases.py > cases.tsv` desde esta carpeta (unos 25 s).

## Cómo se hizo y cuánto vale

- **Sin Unity.** Este worktree no tiene `Library/`, y la importación no cabía en el plazo. P2-Analytic es balística sin arrastre ni efecto: gravedad, restitución normal y un impulso de fricción tangencial por contacto, con choques simultáneos resueltos juntos. Se replicó línea a línea, con los valores del preset por defecto (`physics.*`: gravedad 9,81; piso e 0,45 y μ 0,3; frontis, laterales y fondo e 0,55 y μ 0,2; radio 0,02 m; 120 Hz; tope de 4 impactos por paso) y `m_BounceThreshold` 0,1 de `ProjectSettings/DynamicsManager.asset`.
- **Diferencia conocida:** Python calcula todo en double y el C# guarda posición y velocidad en float. También se simplificó la rodadura sobre el piso, que no aparece antes del segundo bote.
- **Control contra cifras de Unity ya registradas.** Con las miras anteriores a #124 (globo der. (3,6; 3,6), izq. (2,8; 3,45)) desde las posiciones actuales, la réplica da:
  - cuadro derecho: bote a 0,714 m de la lateral (Unity: 0,7135) y z 9,452 (Unity: 9,0521 + 0,4 = 9,4521);
  - cuadro izquierdo: bote a 0,544 m (Unity: 0,5442).
  - Fuente: `docs/reviews/2026-11-26-posiciones-saque.md`, fallos de `ServeTests` en `ae97194`.
  - La réplica coincide con Unity al milímetro.
- **Reglas aproximadas con margen** (`lobgrid.judge`):
  - frontis entre 1,88 y 4,52 m;
  - laterales por debajo de la línea de fuera menos 0,05 m;
  - fondo por debajo de 2,08 m;
  - primer bote ≥ 0,3 m dentro del cuarto (criterio de `ServePositionsTests`).
  - No sustituye a `ServePlanner.Forecast`: toda propuesta se vuelve a validar en Unity.
- **Definición de «sale del vidrio»:** 9,75 − z del segundo bote. Si la pelota no toca el vidrio antes del segundo bote, el campo `glass` vale 0.
- Ningún archivo de producto, preset, RallyParams, prueba ni script de `scripts/` se tocó. No se corrió Unity, así que no se tomó el lock.
