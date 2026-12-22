# Pase Pro 3D + Show Court — lotes 1, 2, 4 y 5 — 22 dic 2026

**EditMode 2272/2272 y PlayMode 2589/2589 sobre `224a1f19`, una corrida de cada una, sin repetir.** No está fusionado: faltan la revisión de otra sesión de Claude y el sí de Rafael sobre el head exacto.

Spec: [2026-12-21-pase-pro-3d-show-court.md](../superpowers/specs/2026-12-21-pase-pro-3d-show-court.md). Evidencia: [carpeta](../validation/evidence/2026-12-21-pase-pro-3d-show-court/).

## Qué cambia para quien juega

- **Luz de los jugadores** distinta en cada cancha (lote 1).
- **Final del golpe**: la raqueta termina el gesto y vuelve a la T sin saltos (lote 2).
- **Piso de la Show Court**: barniz que refleja los focos y el rojo de la chapa (lote 4), y una mancha suave que nace en los pies de cada jugador, también en la repetición (lote 5).
- **Celebración del punto**: ahora participa el tronco y los pies quedan quietos. Es más amplia tras un peloteo largo o al cerrar un juego (lote 5).

Los lotes 3 (equipación y raqueta) y 6 (etiqueta de la Show Court en el Camino) no están hechos: no eran parte del encargo.

## Autoría

Implementación: Claude (Opus 5.6). AGENTS §2 pide Sonnet para implementar; la excepción está declarada en la spec §3. Sin Codex, por instrucción de Rafael de las 07:14. La autocomprobación de esta sesión no es una revisión independiente.

## Pruebas

| Corrida | Código | Resultado |
|---|---|---|
| Primera del lote 5 ([lot5.tsv](../validation/evidence/2026-12-21-pase-pro-3d-show-court/lot5.tsv)) | `4aaa1a13` | EditMode 25/25, PlayMode **45/46, fallida** |
| RED de los tests agregados ([red-lot5-look.tsv](../validation/evidence/2026-12-21-pase-pro-3d-show-court/red-lot5-look.tsv)) | ver archivo | fallan por aserción, como se esperaba |
| GREEN filtrado ([green-lot5.tsv](../validation/evidence/2026-12-21-pase-pro-3d-show-court/green-lot5.tsv)) | ver archivo | 34/34 y 21/21; tras el ajuste visual, 36/36 y 14/14 |
| Suites completas ([full-lot5.tsv](../validation/evidence/2026-12-21-pase-pro-3d-show-court/full-lot5.tsv)) | `224a1f19` | **2272/2272 y 2589/2589** |

Los 16 fallos que quedaban atribuidos al lote 5 pasan. `lot2-run1.tsv`, `lot2-run3.tsv` y `lot5.tsv` siguen registradas como fallidas.

**Tests que cambiaron después de fallar, ambos con autorización de Rafael** ([registro](2026-11-18-po-approvals.md)):

1. El arnés de `ZPointReactionPoseSimulationTests` controla el instante del saque. Es el único test de `main` que se modifica; su comparación sigue siendo exacta.
2. `TheShader_DrawsBothPlayers_AsTheArithmeticSays`, agregado hoy, comparaba el píxel con un punto a 2 cm del que muestra. Solo cambió ese punto. El RED de este test es posterior a la implementación: se obtuvo quitando los jugadores del shader durante una corrida.

## Capturas

18 antes y 18 después, iPhone SE y 16 Pro. Mirarlas destapó dos defectos que ningún test veía, corregidos con su propio RED (`FloorLookTests`):

- Las letras de la chapa salían en el piso como un código de barras. Ahora es rojo liso.
- La camiseta aparecía como un parche suelto, lejos de los pies. Ahora la mancha nace en ellos y se apaga hacia la cámara.

Dos avisos al compararlas:

- En algunas capturas de «peloteo» falta el anillo de impacto o la estela que sí sale en la de antes. Ambos se apagan con el reloj real y la captura avanza por cuadros simulados. Esta rama no toca ese código.
- El conteo del color exacto de la pelota da entre 3 y 10 píxeles en las capturas reducidas, demasiado pocos para acreditar que su tamaño no cambia (criterio 3). El contraste de la pelota con el piso sí lo comprueba un test.

## Rendimiento: sin acreditar

Medido en el Mac, con otros dos Unity en marcha ([perf-show-on-off.jsonl](../validation/evidence/2026-12-21-pase-pro-3d-show-court/perf-show-on-off.jsonl)). «Apagado» quita el reflejo del piso y la luz por cancha.

| | Apagado 1 | Encendido 1 | Apagado 2 | Encendido 2 |
|---|---|---|---|---|
| Cuadro p95 (ms) | 4,85 | 4,99 | 3,30 | 2,91 |
| GPU p95 (ms) | 6,4 | 7,7 | 7,6 | 8,1 |
| Dibujos por cuadro | 39,2 | 39,3 | 39,3 | 39,4 |

- No añade dibujos. La GPU sube entre 0,5 y 1,3 ms en cada par, pero dos corridas iguales difieren hasta 1,2 ms, así que ese costo no queda bien medido.
- Estas cifras no se comparan con las del lote 0 (`perf-show-before.json`: cuadro p95 0,83 ms, GPU 3,8 ms). `perf-show-after.json` es de `63020182`, anterior al ajuste visual y también con otros Unity en marcha.
- **El p95 en el iPhone, que es el criterio de la spec (§4.3), no está medido.** Si no cumple, la spec ya fija qué se quita primero.

## Pendiente

- Revisión de otra sesión de Claude y el sí de Rafael sobre el head exacto.
- `main` avanzó a `0d84fd88` (#282) durante PlayMode. La fusión de prueba no da conflictos y no hay archivos en común, pero **las suites no cubren esa combinación**.
- No se corrieron AutoQA ni `check-release`. AGENTS §2 pide `check-release` antes de fusionar; AutoQA no es obligatorio aquí, aunque la spec lo recomienda.
- Ver en el iPhone el piso, la celebración y el p95.
