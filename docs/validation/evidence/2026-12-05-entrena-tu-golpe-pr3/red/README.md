# RED de «Entrena tu golpe» PR 3

Commit del RED (tests nuevos, esqueleto que compila, cambio de aserción de Q1): `090032401c987b8ed7c62681375744a652f8945c`.
Todas las corridas con el lock compartido de Unity en el Mac del PO. Errores CS: 0 en las tres.

| Comando | Total | Pasan | Fallan | Omitidos | Guardas |
|---|---|---|---|---|---|
| `scripts/test.sh editmode ShotDrillSummary` | 7 | 0 | 7 | 0 | ninguna |
| `scripts/test.sh editmode UserMetricsDrillRun` | 7 | 1 | 6 | 0 | `OtherLines_DoNotChange_WhenADrillRunIsInTheMiddle` |
| `scripts/test.sh playmode ShotDrillSummary` | 22 | 1 | 21 | 0 | `Metric_NothingWithoutADrill` |

Los fallos son por aserción: `Expected/But was` en EditMode y `missing element drill-bar-count`, `missing element drill-end-summary`, `exactly one drill-run line` o `missing element drill-end-row-...` en PlayMode. Ningún fallo es `NullReferenceException` ni otra excepción. Las dos guardas pasan desde el inicio y se declaran guarda (las líneas existentes no cambian; la práctica DEV sin tanda no escribe `drill-run`).

Primera corrida, descartada: una prueba (`Refresh_AllocatesNothing_WithCounterAndSummary`) fallaba por un error del propio test (no alimentaba la pelota siguiente) y tres usaban `Single()`/`Last()`, que lanzan excepción en vez de aserción. Se corrigieron los tests y se repitió el RED; los XML de aquí son los de la segunda corrida.

Archivos: solo este README y los XML de resultados.

## RED adicional: la línea `quit` lleva los totales reales

Decisión del líder: `EndSession` debe cerrar la tanda con los últimos totales (`UserMetrics.UpdateDrill`, como `UpdateMatchScore`). Commit del RED: `db2978f` (esqueleto `UpdateDrill` vacío).
- `scripts/test.sh editmode UserMetricsDrillRun`: 9 total, 8 pasan, 1 falla, 0 errores CS. Falla por aserción `EndSession_QuitCarriesTheLastUpdatedTotals` («Expected: (quit, 12, 3) But was: (quit, 12, 0)»). `UpdateDrill_WithoutAnOpenRun_IsForgotten_AndDoesNotLeakIntoTheNextRun` pasa desde el inicio y es guarda.
- XML: `editmode-UserMetricsDrillRun-quit-totals.xml`.

## Cambio posterior al RED en un test nuevo

En `bcaf398`, ya después de implementar, cambió el plan sintético de `ZShotDrillSummaryTests.Summary_ShowsTheRunTotals_Drive`: los golpes «atrasados» pasaron a las recetas 2 y 4. En las recetas 0 y 1 la ventana se cierra unos 6 ms después de T*, así que una suelta tardía da `Failed` y no `ValidLate`. Las aserciones no cambiaron: el test sigue exigiendo al menos un caso de cada categoría. Tampoco cambió ninguna ventana ni ningún umbral; solo cambió el momento de la suelta sintética.

## Comprobación por mutación

`Metric_QuitMidRunCarriesTheTotals` es una guarda (cubre comportamiento ya existente), así que se comprobó que detecta una rotura. Sobre `76a78a1` se comentó temporalmente la llamada `Report(Current, null);` de `ShotDrillMode.cs` (:107, la que alimenta `UpdateDrill` tras cada `Record`), sin commitear.
- `scripts/test.sh playmode Metric_QuitMidRun`: 1 total, 0 pasan, 1 falla, 0 errores CS. Falla por aserción: «Expected: (drive, quit, 12, 2) But was: (drive, quit, 12, 0)».
- Con `Report(Current, null);` restaurada (`git checkout`), `git diff` de `ShotDrillMode.cs` queda vacío y el test pasa (25/25 en `playmode ShotDrillSummary`).
- Primer intento descartado: el `sed` de BSD no aplicó la mutación y el test pasó sin mutar; se repitió con la mutación aplicada de verdad.
