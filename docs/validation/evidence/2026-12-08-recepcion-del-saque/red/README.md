# SP-57 «Recepción del saque» — evidencia RED

Base: `0fbfe39827515a458a0abebe9383659551709319` (rama `sc/recepcion-saque`, PR #170). Spec: `docs/superpowers/specs/2026-12-08-recepcion-del-saque.md` §4. Implementa Claude (Sonnet); evidencia = este README + los XML (nunca `.log`). Cada XML se copió justo después de su corrida desde `Logs/<modo>-results.xml`. Unity con el lock `/Users/rafaallendes/sc-unity.lock`, 8 dic 2026 (20:08–20:12 Chile).

## RED-1 (catálogo y criterios nuevos, con esqueleto)

Head de RED-1: `557b28c6cf3e46bf3d0616aa856ec30881e4cf44` («test: SP-57 RED-1…»; contiene este README en su primera versión y los seis XML de `red1/`).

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

### Después de RED-1: correcciones de los tests nuevos (no cambian lo que afirman)

Al correr RED-2 por primera vez (sobre `5bedbf2`, XML descartado y repetido sobre el head de abajo) aparecieron tres defectos de los **tests nuevos** y uno de la implementación del esqueleto de layout, todos vistos solo cuando `serve` ya existía. Se corrigieron sin cambiar ninguna aserción (spec §4, «RED»: se corrige un test que falló de una forma que invalida la etapa) y se repitió RED-2 completo:

1. `Shown()` necesita un cuadro de layout; los tests nuevos que afirman visibilidad (`RealRun_…`, `Rejection_InAnAdvance_…`, `StartFailure_OnTheFirstBallOfServe_…` y `FirstBallFailure_…`) eran síncronos y fallaban en `Shown(...)` aun con el comportamiento correcto. Pasan a `[UnityTest]` con `Settle()` (`Refresh` + 2 cuadros), igual que `ZShotDrillMenuTests`.
2. `[TestCase]` no se admite en un `[UnityTest]` («Method has non-void return value»): `Rejection_InAnAdvance_…` y `StartFailure_OnTheFirstBallOfServe_…` usan `[Values]` (mismos casos y nombres) y `FirstBallFailure_…` usa `[ValueSource]` con los mismos 9 casos; su nombre pasa de `("drive","start",False)` a `("drive start prod")`.
3. `Physics.bounceThreshold` era ambiguo con `SquashClash.Runtime.Physics` (error CS0234 en `ZServeDrillTests.cs` y en `ShotDrillMode.cs`): se calificó `UnityEngine.Physics` (en RED-1, solo el test).
4. **Hallazgo de layout (spec §4 (h)):** con la tercera tanda, la fila «Entrena tu golpe» de «Tus récords» pasa a dos líneas y en el SE se salía 4,6 unidades de la zona segura (`records-drills-value` y=695,3 alto 70,8 en una zona de 761,5), tanto en `ZServeDrillLayoutTests.Records_FitWithTheThreeDrills` como en la línea de P6 de `ZDrillRecordsLayoutTests.cs:64`. La spec prescribe recortar solo márgenes: `.sc-records-value { margin-bottom }` pasa de 8 px a 4 px en `Hud.uss` (precedente: PR 4 la bajó de 16 a 8). Con eso las dos pruebas pasan en los cuatro teléfonos, dev y prod. «Recepción» cabe en el SE: no se aplica P5 (ii).

## RED-2 (P10, con todo lo demás implementado y sin el `catch`)

Head de RED-2: `2f9033181994e0cf039d088588b0140dbff0f72f` (último commit de implementación; el `try`/`catch` de `StartDrill` **no** está). Los XML están en `red2/` y los guardó el commit de evidencia que sigue a este head.

| Corrida | RESULT | XML |
|---|---|---|
| `./scripts/test.sh playmode StartFailure` | total=13 passed=0 failed=13 | `red2/playmode-StartFailure-results.xml` |
| `./scripts/test.sh playmode ServeDrill` | total=35 passed=31 failed=4 | `red2/playmode-ServeDrill-results.xml` |
| `./scripts/test.sh editmode ServeDrill` | total=13 passed=13 failed=0 | `red2/editmode-ServeDrill-results.xml` |
| `./scripts/test.sh editmode ShotDrill` | total=33 passed=33 failed=0 | `red2/editmode-ShotDrill-results.xml` |
| `./scripts/test.sh playmode ShotDrill` | total=86 passed=86 failed=0 | `red2/playmode-ShotDrill-results.xml` |
| `./scripts/test.sh playmode DrillRecords` | total=22 passed=22 failed=0 | `red2/playmode-DrillRecords-results.xml` |

- `playmode StartFailure`: fallan **exactamente** los 13 casos de P10 (9 de `FirstBallFailure_GoesBackToTheChooser` —Drive, Volea y Recepción; «Empezar» y «Repetir» en prod y «Empezar» en dev— y 4 de `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser`), todos en la aserción «P10 screen» (`Expected: Drills / But was: None`; `ZDrillStartFailureTests.cs:169` y `ZServeDrillTests.cs:641`). Antes de esa aserción, cada caso pasó `Assert.Throws` y dejó en el XML la línea `[P10] throws-ok ArgumentOutOfRangeException|InvalidOperationException drill=… entry=… profile=…` (13 líneas: 9 de `ZDrillStartFailureTests` y 4 de `ZServeDrillTests`; en Drive y Volea siempre `ArgumentOutOfRangeException`, en Recepción `ArgumentOutOfRangeException` con el rechazo del host e `InvalidOperationException` con la excepción de `BuildServe`).
- `playmode ServeDrill`: fallan solo los 4 `StartFailure_*`, con la misma firma; los otros 31 pasan, incluidos (c), (d), (e), (f), (g), (h) —los tres botones, la tarjeta de fin y los récords en los cuatro teléfonos, dev y prod— (i) y P9.
- `editmode ServeDrill`, `editmode ShotDrill` y `playmode ShotDrill`, `playmode DrillRecords`: todo en verde, incluidos `CatalogUsesOnlyTheApprovedRecipesInOrder` y los cuatro métodos de PlayMode de P6, y la rama de `false` de (k), condición 2.
