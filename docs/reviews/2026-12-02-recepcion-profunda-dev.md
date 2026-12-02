# Recepción profunda DEV · resultado pareado

**2 de diciembre de 2026.** SC-Lead autorizó a las 19:26 una sola corrida bajo la delegación de Rafael. `ReplayDeepReceptions` se ejecutó bajo el lock de Unity sobre `aa16c41`, con las capturas de la matriz `2728ddd`. Se aplicó el protocolo predeclarado en `bcd94f1`. [Adenda O3](../validation/2026-12-02-movilidad-dev-recepcion-profunda-o3.md) · [Diseño experimental](../validation/2026-12-02-movilidad-dev-idea-1.md)

Se reconstruyeron **100/100 casillas** sin huecos de selección. Las cuatro conocidas proceden de dos partidos ya observados. En las nuevas quedaron **94/96 evaluables**. Las dos excluidas corresponden al lado izquierdo ante el rival Definidor, semilla 20261208, con cansancio encendido y apagado. En ambas el vuelo de entrada fue legal y los cuatro perfiles quedaron sin ventana legal de contacto. Hubo 98 gestos comunes registrados en las casillas profundas evaluables y cero sintéticos.

| Cohorte y perfil humano | Colocadas / evaluables | Gesto común · golpes | Gesto común · legales | Ideal propio · golpes | Ideal propio · legales |
|---|---:|---:|---:|---:|---:|
| Conocida · Actual, Completo y Definidor, cada uno | 2/4 | 4/4 | 4/4 | 4/4 | 4/4 |
| Conocida · Fondista | 3/4 | 4/4 | 4/4 | 4/4 | 4/4 |
| Nueva · cada uno de los cuatro perfiles | 67/94 | 85/94 | 85/94 | 94/94 | 94/94 |

En las casillas nuevas los cuatro perfiles coincidieron en la colocación y el desenlace de cada casilla. En el gesto común, los nueve intentos sin contacto de cada perfil cuentan en el denominador. Al paso ideal propio los cuatro devolvieron legalmente en las 94. La devolución se adjudicó en el vuelo de salida hasta el cierre por las reglas, sin una nueva raqueta. Cero golpes aplicados con falta.

## Cruces por par y colocación exclusiva

Un cruce O3 requiere que el primer perfil llegue colocado y devuelva legalmente, mientras su par llega estirado o pierde la devolución. Los recuentos de colocación por par coincidieron con los de cruce O3. Cada celda da cruces sobre evaluables y, entre paréntesis cuando difiere, sobre previstas.

| Perfil favorecido → par | Conocida · gesto común | Conocida · ideal propio | Nueva · gesto común | Nueva · ideal propio |
|---|---:|---:|---:|---:|
| Fondista → Completo | 1/4 | 1/4 | 0/94 (0/96) | 0/94 (0/96) |
| Completo → Fondista | 0/4 | 0/4 | 0/94 (0/96) | 0/94 (0/96) |
| Fondista → Definidor | 1/4 | 1/4 | 0/94 (0/96) | 0/94 (0/96) |
| Definidor → Fondista | 0/4 | 0/4 | 0/94 (0/96) | 0/94 (0/96) |
| Completo → Definidor | 0/4 | 0/4 | 0/94 (0/96) | 0/94 (0/96) |
| Definidor → Completo | 0/4 | 0/4 | 0/94 (0/96) | 0/94 (0/96) |

Los dos cruces conocidos corresponden a la misma pelota, semilla 20261204, mitad derecha. Fondista fue el único colocado al llegar justo en el paso ideal 2093. Completo y Definidor tuvieron llegada prevista 2094 y devolvieron estirados. Los tres golpearon en 2093 y devolvieron legalmente en ambos modos. Queda como señal exploratoria. En las nuevas hubo **0/94** colocaciones exclusivas (**0/96** previstas).

En el control corto de 1 m, todos llegaron colocados y devolvieron legalmente con ambos gestos. En el control largo de 6 m solicitados, los cuatro quedaron estirados. Fondista falló el gesto común sintético (paso 167) y devolvió con su ideal (174). Actual y Completo coincidieron en los resultados de las 200 comparaciones por casilla y gesto y en las cuatro de control, dos por modo. El arnés de repetición exporta filas por caso y gesto. La traza de cada paso del cuerpo corresponde al control de la matriz anterior.

**Evidencia.** Primera salida en `Logs/experiments/mobility-idea-1/deep-bIijJQQs/`. El manifiesto `cases.tsv` y `frozen-flights.jsonl` incluyen los dos controles, aparte del denominador profundo. `replays.tsv` contiene 816 filas. Repetición **1/1**, EditMode **1.197/1.197** y PlayMode **1.012/1.012** sobre el código de `aa16c41`, una corrida por puerta, cero fallos, omisiones o inconclusos.
