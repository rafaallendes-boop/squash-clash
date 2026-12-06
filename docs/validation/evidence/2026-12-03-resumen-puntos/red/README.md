# RED de la línea de resumen de puntos, PR 3

Corridas del 3 dic 2026 en el Mac del PO, bajo el lock de Unity, antes de implementar.
HEAD al correr: `aa5c1bf11c6993b69b3dd338acf81e21ca4c9e7b`.
SHA del árbol exacto con los tests nuevos y el esqueleto de `PointSummary`: `43906d0e06f94b3a53ca38bb1507cf7787806ffe`.

| Comando | Total | Pasaron | Fallaron | Omitidos | Errores CS |
|---|---:|---:|---:|---:|---:|
| `./scripts/test.sh editmode PointSummary` | 11 | 1 | 10 | 0 | 0 |
| `./scripts/test.sh playmode ZPointSummary` | 16 | 0 | 16 | 0 | 0 |

Cada comando se ejecutó una vez, salió con código 1 y produjo un XML nuevo. Se retiraron las rutas privadas de los XML y se comprobó que se pueden leer como XML y que no contienen identificadores del teléfono.

- **(a)** Diez casos fallaron por aserción al obtener la línea vacía del esqueleto. Pasó la guarda `StartsEmptyAndIgnoresRivalWinsAndReplayedPoints`.
- **(b)–(d)** Quince casos llegaron al resultado y fallaron en la aserción que pide la etiqueta `match-result-summary`. Es la primera aserción sobre la línea y precede al cotejo de cifras, los cambios de partido y las mediciones de espacio.
- **(e), guarda.** `ExtendedCardKeepsTheMatchMetricTranscript` pasó la comparación de cantidad de líneas y falló al cotejar la sexta línea de las dos transcripciones. El XML registra la posición del primer desacuerdo. La comparación ocurrió con el esqueleto y sin integración en el HUD.

El fallo de la guarda detuvo la entrega en RED, según AGENTS §2. Quedaron pendientes la implementación, GREEN, los gates completos y el PR.
