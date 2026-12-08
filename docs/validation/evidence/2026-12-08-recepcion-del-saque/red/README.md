# SP-57 «Recepción del saque» — evidencia RED

Base: `0fbfe39827515a458a0abebe9383659551709319` (rama `sc/recepcion-saque`, PR #170). Spec: `docs/superpowers/specs/2026-12-08-recepcion-del-saque.md` §4. Implementa Claude (Sonnet); evidencia = este README + los XML (nunca `.log`). Cada XML se copió justo después de su corrida desde `Logs/<modo>-results.xml`. Unity con el lock `/Users/rafaallendes/sc-unity.lock`, 8 dic 2026 (20:08–20:12 Chile).

## RED-1 (catálogo y criterios nuevos, con esqueleto)

Head de RED-1: el commit «test: SP-57 RED-1…» que contiene este README (su SHA completo lo registra la sección RED-2 al agregarse la evidencia de esa etapa).

El esqueleto compila (0 errores CS) y no lanza `NotImplementedException`: `ServeDrillBalls` devuelve `default`, `ShotDrillKind` y `PracticeMode.LaunchOverride` existen sin uso, las costuras `HostLaunch`/`BuildServe`/`LaunchPractice` ya están y `serve` **no** está en el catálogo. Se corrigió antes de esta corrida un error de compilación de los tests nuevos (`Physics.bounceThreshold` ambiguo con `SquashClash.Runtime.Physics`; ahora `UnityEngine.Physics`), sin cambiar lo que afirman.

| Corrida | RESULT | XML |
|---|---|---|
| `./scripts/test.sh editmode ServeDrill` | total=13 passed=2 failed=11 | `red1/editmode-ServeDrill-results.xml` |
| `./scripts/test.sh editmode ShotDrill` | total=33 passed=32 failed=1 | `red1/editmode-ShotDrill-results.xml` |
| `./scripts/test.sh playmode ServeDrill` | total=35 passed=3 failed=32 | `red1/playmode-ServeDrill-results.xml` |
| `./scripts/test.sh playmode StartFailure` | total=13 passed=0 failed=13 | `red1/playmode-StartFailure-results.xml` |
| `./scripts/test.sh playmode ShotDrill` | total=86 passed=85 failed=1 | `red1/playmode-ShotDrill-results.xml` |
| `./scripts/test.sh playmode DrillRecords` | total=22 passed=16 failed=6 | `red1/playmode-DrillRecords-results.xml` |

Revisión del XML: las 64 fallas son por aserción (`Expected … But was …`); ninguna por excepción inesperada ni `NotImplementedException`.

### Rojo esperado de P6 (línea donde falló cada método)

| Método | Línea de falla |
|---|---|
| `CatalogUsesOnlyTheApprovedRecipesInOrder` (editmode) | `ShotDrillTests.cs:18` — esperaba `drive, volley, serve`, obtuvo `drive, volley` |
| `Chooser_ListsTheCatalog_AndVolverComesBack` | `ZShotDrillMenuTests.cs:96` — el tercer botón no existe |
| `RecordsScreen_ShowsTheDrillRow` | helper `AssertRow` en `ZDrillRecordsTests.cs:263`, llamada de P6 en `:239` — esperaba «Drive 9 de 12 · Volea — · Recepción —», obtuvo «Drive 9 de 12 · Volea —» |
| `RecordsScreen_ShowsARecordSetByARun` | helper `ZDrillRecordsTests.cs:263`, llamada de P6 en `:253` — esperaba «Drive — · Volea 1 de 8 · Recepción —» |
| `RecordsScreen_FitsWithAndWithoutDrillRecords` (4 teléfonos, prod; el primero de cada teléfono falla antes de pasar a dev) | `ZDrillRecordsLayoutTests.cs:64` — esperaba «… · Recepción 8 de 8» |

En `playmode ShotDrill` y `playmode DrillRecords` fallan exactamente esos métodos; todo lo demás de esas corridas (85 de 86 y 16 de 22 casos) pasa y es **guarda** de RED-1.

### Tests nuevos

- `editmode ServeDrill` (11 fallas): `Build_IsTheServeOfTheMatch(0..3)` (posición de la pelota `(0,0,0)` frente al saque real), `Build_RejectsAnIndexOutsideTheTable(-1,4)` y `AServeDrillRejectsAnIndexOutsideTheTable(-1,4)` (no lanza), `Table_HasTheFourServes` (tipo `Auto` frente a `Lob`), `Catalog_HasTheServeDrillLast` y `TheServeSummaryHasNoAfterBounceRow` (no hay `serve`). Pasan: `Catalog_KeepsDriveAndVolleyAsPractice` (guarda) y `TheFourServesAreLegal` (comprueba `ServePlanner.Forecast` sin pasar por el esqueleto: guarda).
- `playmode ServeDrill`: las 32 fallas son por ausencia de `serve` en el catálogo (`Is.Not.Null` de la precondición, `ZServeDrillTests.cs:178`/`:522`/`:612`; `drills-item-serve` ausente en `ZDeviceFixture.cs:96`; fila de récords sin «Recepción» en `:797`; clave `sc.records.drill.serve.perfect` fuera de `AllKeys()` en `:812`; los tres botones, `ZServeDrillLayoutTests.cs:46`, y la fila de récords, `:105`). Eso acredita el catálogo y los criterios nuevos, **no** P10. Guardas que pasan (3): `Caption_NeverShowsInDriveOrVolley("drive")`, `Caption_NeverShowsInDriveOrVolley("volley")` y `WithoutAServeDrill_TheHookIsNeverSet` (criterio (g)).
- `playmode StartFailure` (13 fallas, 0 guardas): en `drive` y `volley` (6 casos de `ZDrillStartFailureTests` en prod/dev, empezar y repetir) ya se ve la firma de RED-2: la línea `[P10] throws-ok ArgumentOutOfRangeException drill=… entry=… profile=…` y la falla en la aserción «P10 screen» (`Expected: Drills / But was: None`, `ZDrillStartFailureTests.cs:157`). En `serve` (3 casos de `ZDrillStartFailureTests` y 4 de `ZServeDrillTests.StartFailure_*`) los casos fallan en la precondición del catálogo (`greater than or equal to 0, But was: -1`): eso acredita el catálogo, **no** P10.
