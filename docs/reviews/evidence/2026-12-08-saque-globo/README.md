# Evidencia SP-58: el saque globo y el vidrio (solo diagnóstico)

8 dic 2026, rama `sc/diag-saque-globo`, base `main` `796b780`. Defaults `207da8f2c636`, RallyParams `249979628e7c`, SimulationKey `166a96e319c7`. Informe: [2026-12-08-diagnostico-saque-globo.md](../../2026-12-08-diagnostico-saque-globo.md).

## Qué hay aquí

| Archivo | Qué es | SHA-256 |
|---|---|---|
| `lobsim.py` | Réplica en Python de P2-Analytic (`Core/Simulation/AnalyticBallSimulation.cs`) y de `ServePlanner.Typed`/`BoxPosition`. Desechable; no es código del producto ni lo usa el juego. | `2f2a26bd…242c` |
| `lobgrid.py` | Barrido de miras del frontis (x 0,5–5,9 y altura 1,9–4,5, cada 0,1 m) y velocidad horizontal (ensaya 8–22 m/s, cada 0,5; ningún saque de 8 a 10 m/s pasa el filtro, así que los admitidos van de 10,5 a 22 m/s) desde los dos cuadros, con las reglas del saque aproximadas con margen. | `bf7158d1…d050` |
| `grid.tsv` | Salida de `lobgrid.py`: los 15.008 saques legales (7.504 por cuadro) con bote, toque del vidrio y segundo bote. | `c6c1e292…5d26` |
| `cases.py` / `cases.tsv` | Trazas completas de contactos de los saques de hoy, de las tres propuestas y del control. | `c53a086a…b08c` / `b34301d6…47e6` |
| `r2.py` / `r2.tsv` | Ronda 2 (revisión de Codex): estadísticas del barrido (206 y 127, con mínimo, mediana y máximo de la velocidad normal al vidrio), traza por cuadro del globo de hoy con el origen actual y el anterior a #124, P1 frente a P1b (13,0 m/s), paso más cercano al restador y robustez con corte estricto ≤ 0,500 m. | `7b1a4fd0…ad62` / `f1ad5190…c296` |

Reproducir (sin Unity), desde esta carpeta: `python3 -I lobgrid.py > grid.tsv`, `python3 -I cases.py > cases.tsv` y `python3 -I r2.py > r2.tsv` (este último lee `grid.tsv`; unos 25 s en total).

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
- **Alcance de la réplica (ronda 2).** Los primeros botes coinciden con Unity al milímetro en los controles registrados. Las alturas y velocidades al vidrio y los segundos botes son solo de Python: se confirman en Unity con el control del §4 del informe. El barrido vale dentro de su rango y su resolución (mira cada 0,1 m, velocidad cada 0,5 m/s; ensaya 8–22 m/s y los admitidos van de 10,5 a 22 m/s); no es una regla universal.
- **Control adicional (ronda 2):** con las miras y el origen del diseño del 20 nov (anteriores a #124), la réplica da botes en z 9,712 / 9,320, los mismos 9,71 / 9,32 de `docs/superpowers/specs/2026-11-20-serve-design.md:137`.
- `r2.py`, función `closest`: distancia horizontal aproximada (±2 cm) al centro del restador (`ServePlanner.ReceiverPosition`) mientras la pelota va bajo 1,82 m, hasta el primer bote.
