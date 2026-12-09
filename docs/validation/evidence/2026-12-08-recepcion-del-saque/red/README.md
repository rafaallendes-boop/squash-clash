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


## Detalle por caso (generado de los XML guardados)

Cada fila sale del XML de su corrida; el mensaje se copia **completo**, compactado en una línea, y la línea es la primera de la traza dentro de `Tests/`. Los casos que pasan en una corrida se listan por nombre como guardas.

### RED-1

#### `editmode-ServeDrill` — 13 casos, 11 fallan, 2 pasan

| Caso | Mensaje | Línea |
|---|---|---|
| `AServeDrillRejectsAnIndexOutsideTheTable(4)` | Expected: <System.ArgumentOutOfRangeException> But was: null | `Tests/EditMode/Shot/ServeDrillBallsTests.cs:141` |
| `AServeDrillRejectsAnIndexOutsideTheTable(-1)` | Expected: <System.ArgumentOutOfRangeException> But was: null | `Tests/EditMode/Shot/ServeDrillBallsTests.cs:141` |
| `Build_IsTheServeOfTheMatch(0)` | ball position Expected: (0.90, 1.10, 5.79) But was: (0.00, 0.00, 0.00) | `Tests/EditMode/Shot/ServeDrillBallsTests.cs:67` |
| `Build_IsTheServeOfTheMatch(1)` | ball position Expected: (5.50, 1.10, 5.79) But was: (0.00, 0.00, 0.00) | `Tests/EditMode/Shot/ServeDrillBallsTests.cs:67` |
| `Build_IsTheServeOfTheMatch(2)` | ball position Expected: (0.90, 1.10, 5.79) But was: (0.00, 0.00, 0.00) | `Tests/EditMode/Shot/ServeDrillBallsTests.cs:67` |
| `Build_IsTheServeOfTheMatch(3)` | ball position Expected: (5.50, 1.10, 5.79) But was: (0.00, 0.00, 0.00) | `Tests/EditMode/Shot/ServeDrillBallsTests.cs:67` |
| `Build_RejectsAnIndexOutsideTheTable(-1)` | Expected: <System.ArgumentOutOfRangeException> But was: null | `Tests/EditMode/Shot/ServeDrillBallsTests.cs:106` |
| `Build_RejectsAnIndexOutsideTheTable(4)` | Expected: <System.ArgumentOutOfRangeException> But was: null | `Tests/EditMode/Shot/ServeDrillBallsTests.cs:106` |
| `Catalog_HasTheServeDrillLast` | Expected: not null But was: null | `Tests/EditMode/Shot/ServeDrillBallsTests.cs:115` |
| `Table_HasTheFourServes` | type 0 Expected: Lob But was: Auto | `Tests/EditMode/Shot/ServeDrillBallsTests.cs:97` |
| `TheServeSummaryHasNoAfterBounceRow` | Expected: not null But was: null | `Tests/EditMode/Shot/ServeDrillBallsTests.cs:148` |

Pasan (guardas): `Catalog_KeepsDriveAndVolleyAsPractice`, `TheFourServesAreLegal`

#### `editmode-ShotDrill` — 33 casos, 1 fallan, 32 pasan

| Caso | Mensaje | Línea |
|---|---|---|
| `CatalogUsesOnlyTheApprovedRecipesInOrder` | Expected: equivalent to < "drive", "volley", "serve" > But was: < "drive", "volley" > | `Tests/EditMode/Shot/ShotDrillTests.cs:18` |

Pasan (guardas): `AfterBounce_AppearsOnlyInTheVolleyDrill`, `Drive_ShowsTheFiveMainRows_InOrder_WithTheApprovedLabels`, `MainRows_AreShownEvenAtZero`, `Other_AppearsOnlyWhenGreaterThanZero_AndGoesLast`, `Valid_IsTheSumOfEarlyAndLate_AndTheSplitSaysBoth`, `VisibleRows_SumToPlayed("drive")`, `VisibleRows_SumToPlayed("volley")`, `ARunAdvancesEveryCategoryUntilTheLastRecipe("drive")`, `ARunAdvancesEveryCategoryUntilTheLastRecipe("volley")`, `ClassificationMatchesTheGameText(Perfect,None,0.0d,Perfect,"Perfecto")`, `ClassificationMatchesTheGameText(Valid,None,-0.1d,ValidEarly,"Adelantado")`, `ClassificationMatchesTheGameText(Valid,None,0.0d,ValidLate,"Atrasado")`, `ClassificationMatchesTheGameText(Valid,None,0.1d,ValidLate,"Atrasado")`, `ClassificationMatchesTheGameText(Failed,Air,0.0d,Early,"¡Temprano!")`, `ClassificationMatchesTheGameText(Failed,Late,0.0d,Late,"¡Tarde!")`, `ClassificationMatchesTheGameText(Failed,None,0.0d,Late,"¡Tarde!")`, `ClassificationMatchesTheGameText(NoOrder,None,0.0d,NoSwing,"Sin golpe")`, `ClassificationMatchesTheGameText(Unreachable,None,0.0d,Other,"No llega")`, `ClassificationMatchesTheGameText(NotEvaluable,None,0.0d,Other,"No evaluable")`, `ClassificationMatchesTheGameText(SystemFault,None,0.0d,Other,"Fallo del sistema")`, `ClassificationMatchesTheGameText(AttemptConsumed,None,0.0d,Other,"Fallo del sistema")`, `EveryShotResultHasADefinedCategory`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(Failed,Air,Early)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(Failed,Late,Late)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(NoOrder,None,NoSwing)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(SystemFault,None,Other)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(Unreachable,None,Other)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(NotEvaluable,None,Other)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(AttemptConsumed,None,Other)`, `VolleyCountsGoodShotsAfterTheBounceSeparately(Perfect,0.0d,Perfect)`, `VolleyCountsGoodShotsAfterTheBounceSeparately(Valid,-0.1d,ValidEarly)`, `VolleyCountsGoodShotsAfterTheBounceSeparately(Valid,0.1d,ValidLate)`

#### `playmode-ServeDrill` — 35 casos, 32 fallan, 3 pasan

| Caso | Mensaje | Línea |
|---|---|---|
| `Chooser_FitsThreeButtons_AndTheServeDetail(SE-375x667)` | SE-375x667 prod Expected is <System.String[3]>, actual is <System.Linq.Enumerable+SelectListIterator`2[UnityEngine.UIElements.Button,System.String]> Values differ at index [2] | `Tests/PlayMode/ZServeDrillLayoutTests.cs:46` |
| `Chooser_FitsThreeButtons_AndTheServeDetail(Mini-375x812)` | Mini-375x812 prod Expected is <System.String[3]>, actual is <System.Linq.Enumerable+SelectListIterator`2[UnityEngine.UIElements.Button,System.String]> Values differ at index [2] | `Tests/PlayMode/ZServeDrillLayoutTests.cs:46` |
| `Chooser_FitsThreeButtons_AndTheServeDetail(Pro-402x874)` | Pro-402x874 prod Expected is <System.String[3]>, actual is <System.Linq.Enumerable+SelectListIterator`2[UnityEngine.UIElements.Button,System.String]> Values differ at index [2] | `Tests/PlayMode/ZServeDrillLayoutTests.cs:46` |
| `Chooser_FitsThreeButtons_AndTheServeDetail(ProMax-430x932)` | ProMax-430x932 prod Expected is <System.String[3]>, actual is <System.Linq.Enumerable+SelectListIterator`2[UnityEngine.UIElements.Button,System.String]> Values differ at index [2] | `Tests/PlayMode/ZServeDrillLayoutTests.cs:46` |
| `EndCard_OfTheServeDrill_Fits(SE-375x667)` | missing element drills-item-serve Expected: not null But was: null | `Tests/PlayMode/ZDeviceFixture.cs:96` |
| `EndCard_OfTheServeDrill_Fits(Mini-375x812)` | missing element drills-item-serve Expected: not null But was: null | `Tests/PlayMode/ZDeviceFixture.cs:96` |
| `EndCard_OfTheServeDrill_Fits(Pro-402x874)` | missing element drills-item-serve Expected: not null But was: null | `Tests/PlayMode/ZDeviceFixture.cs:96` |
| `EndCard_OfTheServeDrill_Fits(ProMax-430x932)` | missing element drills-item-serve Expected: not null But was: null | `Tests/PlayMode/ZDeviceFixture.cs:96` |
| `Records_FitWithTheThreeDrills(SE-375x667)` | SE-375x667 prod Expected string length 48 but was 29. Strings differ at index 29. Expected: "Drive 12 de 12 · Volea 8 de 8 · Recepción 8 de 8" But was: "Drive 12 de 12 · Volea 8 de 8" ----------------------------------------^ | `Tests/PlayMode/ZServeDrillLayoutTests.cs:105` |
| `Records_FitWithTheThreeDrills(Mini-375x812)` | Mini-375x812 prod Expected string length 48 but was 29. Strings differ at index 29. Expected: "Drive 12 de 12 · Volea 8 de 8 · Recepción 8 de 8" But was: "Drive 12 de 12 · Volea 8 de 8" ----------------------------------------^ | `Tests/PlayMode/ZServeDrillLayoutTests.cs:105` |
| `Records_FitWithTheThreeDrills(Pro-402x874)` | Pro-402x874 prod Expected string length 48 but was 29. Strings differ at index 29. Expected: "Drive 12 de 12 · Volea 8 de 8 · Recepción 8 de 8" But was: "Drive 12 de 12 · Volea 8 de 8" ----------------------------------------^ | `Tests/PlayMode/ZServeDrillLayoutTests.cs:105` |
| `Records_FitWithTheThreeDrills(ProMax-430x932)` | ProMax-430x932 prod Expected string length 48 but was 29. Strings differ at index 29. Expected: "Drive 12 de 12 · Volea 8 de 8 · Recepción 8 de 8" But was: "Drive 12 de 12 · Volea 8 de 8" ----------------------------------------^ | `Tests/PlayMode/ZServeDrillLayoutTests.cs:105` |
| `AfterAServeDrill_TheMatchKeepsItsOwnAllowances` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |
| `AfterAServeDrill_TheNeutralPracticeHasNoAllowance` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |
| `Caption_ShowsOnTheWhiteRing_InTheServeDrill` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |
| `Cuts_ExitMatchAndDirectLaunch_EndTheRun` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |
| `DevEntryPoints_AreForeign_AndLaunchTheRecipe("launch")` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |
| `DevEntryPoints_AreForeign_AndLaunchTheRecipe("replay")` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |
| `DevEntryPoints_AreForeign_AndLaunchTheRecipe("apply-relaunch")` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |
| `RealRun_FromTheSelector_PlaysTheOrderOfP4_AndEndsWithTheCard` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |
| `Reception_IsTheMatchsPlanAndVerdict_ForEveryBall` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |
| `Records_RowShowsTheServeDrill` | Expected: String ending with " · Recepción —" But was: "Drive 9 de 12 · Volea —" | `Tests/PlayMode/ZServeDrillTests.cs:797` |
| `Records_TheServeKeyIsOneOfTheStoredKeys` | Expected: collection containing "sc.records.drill.serve.perfect" But was: < "sc.records.longestRally", "sc.records.bestStreak", "sc.records.streak", "sc.records.bestMargin", "sc.records.fastestWin", "sc.records.wins.easy", "sc.records.wins.medium", "sc.records.wins.hard", "sc.records.bestPointStreak", "sc.records.drill.drive.perfect", "sc.records.drill.volley.perfect" > | `Tests/PlayMode/ZServeDrillTests.cs:812` |
| `Rejection_InAnAdvance_ThrowsAndTheRecipeComesBack(False)` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |
| `Rejection_InAnAdvance_ThrowsAndTheRecipeComesBack(True)` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |
| `Rejection_OnTheFirstBall_LeavesNothingForTheNextLaunch(False)` | Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:522` |
| `Rejection_OnTheFirstBall_LeavesNothingForTheNextLaunch(True)` | Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:522` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("start",False)` | the catalog has the serve drill Expected: greater than or equal to 0 But was: -1 | `Tests/PlayMode/ZServeDrillTests.cs:612` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("start",True)` | the catalog has the serve drill Expected: greater than or equal to 0 But was: -1 | `Tests/PlayMode/ZServeDrillTests.cs:612` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("repeat",False)` | the catalog has the serve drill Expected: greater than or equal to 0 But was: -1 | `Tests/PlayMode/ZServeDrillTests.cs:612` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("repeat",True)` | the catalog has the serve drill Expected: greater than or equal to 0 But was: -1 | `Tests/PlayMode/ZServeDrillTests.cs:612` |
| `TheDrillAlwaysUsesTheTypedServes_EvenWithTheNewServeOff` | the catalog has the serve drill Expected: not null But was: null | `Tests/PlayMode/ZServeDrillTests.cs:178` |

Pasan (guardas): `Caption_NeverShowsInDriveOrVolley("drive")`, `Caption_NeverShowsInDriveOrVolley("volley")`, `WithoutAServeDrill_TheHookIsNeverSet`

#### `playmode-StartFailure` — 13 casos, 13 fallan, 0 pasan

| Caso | Mensaje | Línea |
|---|---|---|
| `FirstBallFailure_GoesBackToTheChooser("drive","start",False)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:157` |
| `FirstBallFailure_GoesBackToTheChooser("volley","start",False)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:157` |
| `FirstBallFailure_GoesBackToTheChooser("serve","start",False)` | the catalog has serve Expected: greater than or equal to 0 But was: -1 | `Tests/PlayMode/ZDrillStartFailureTests.cs:142` |
| `FirstBallFailure_GoesBackToTheChooser("drive","repeat",False)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:157` |
| `FirstBallFailure_GoesBackToTheChooser("volley","repeat",False)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:157` |
| `FirstBallFailure_GoesBackToTheChooser("serve","repeat",False)` | the catalog has serve Expected: greater than or equal to 0 But was: -1 | `Tests/PlayMode/ZDrillStartFailureTests.cs:142` |
| `FirstBallFailure_GoesBackToTheChooser("drive","start",True)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:157` |
| `FirstBallFailure_GoesBackToTheChooser("volley","start",True)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:157` |
| `FirstBallFailure_GoesBackToTheChooser("serve","start",True)` | the catalog has serve Expected: greater than or equal to 0 But was: -1 | `Tests/PlayMode/ZDrillStartFailureTests.cs:142` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("start",False)` | the catalog has the serve drill Expected: greater than or equal to 0 But was: -1 | `Tests/PlayMode/ZServeDrillTests.cs:612` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("start",True)` | the catalog has the serve drill Expected: greater than or equal to 0 But was: -1 | `Tests/PlayMode/ZServeDrillTests.cs:612` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("repeat",False)` | the catalog has the serve drill Expected: greater than or equal to 0 But was: -1 | `Tests/PlayMode/ZServeDrillTests.cs:612` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("repeat",True)` | the catalog has the serve drill Expected: greater than or equal to 0 But was: -1 | `Tests/PlayMode/ZServeDrillTests.cs:612` |

#### `playmode-ShotDrill` — 86 casos, 1 fallan, 85 pasan

| Caso | Mensaje | Línea |
|---|---|---|
| `Chooser_ListsTheCatalog_AndVolverComesBack` | Expected is <System.Boolean[3]>, actual is <System.Linq.Enumerable+SelectListIterator`2[UnityEngine.UIElements.Button,System.Boolean]> Values differ at index [2] | `Tests/PlayMode/ZShotDrillMenuTests.cs:96` |

Pasan: 85 casos (ver el XML).

#### `playmode-DrillRecords` — 22 casos, 6 fallan, 16 pasan

| Caso | Mensaje | Línea |
|---|---|---|
| `RecordsScreen_FitsWithAndWithoutDrillRecords(SE-375x667)` | SE-375x667 prod with drill records Expected string length 48 but was 29. Strings differ at index 29. Expected: "Drive 12 de 12 · Volea 8 de 8 · Recepción 8 de 8" But was: "Drive 12 de 12 · Volea 8 de 8" ----------------------------------------^ | `Tests/PlayMode/ZDrillRecordsLayoutTests.cs:64` |
| `RecordsScreen_FitsWithAndWithoutDrillRecords(Mini-375x812)` | Mini-375x812 prod with drill records Expected string length 48 but was 29. Strings differ at index 29. Expected: "Drive 12 de 12 · Volea 8 de 8 · Recepción 8 de 8" But was: "Drive 12 de 12 · Volea 8 de 8" ----------------------------------------^ | `Tests/PlayMode/ZDrillRecordsLayoutTests.cs:64` |
| `RecordsScreen_FitsWithAndWithoutDrillRecords(Pro-402x874)` | Pro-402x874 prod with drill records Expected string length 48 but was 29. Strings differ at index 29. Expected: "Drive 12 de 12 · Volea 8 de 8 · Recepción 8 de 8" But was: "Drive 12 de 12 · Volea 8 de 8" ----------------------------------------^ | `Tests/PlayMode/ZDrillRecordsLayoutTests.cs:64` |
| `RecordsScreen_FitsWithAndWithoutDrillRecords(ProMax-430x932)` | ProMax-430x932 prod with drill records Expected string length 48 but was 29. Strings differ at index 29. Expected: "Drive 12 de 12 · Volea 8 de 8 · Recepción 8 de 8" But was: "Drive 12 de 12 · Volea 8 de 8" ----------------------------------------^ | `Tests/PlayMode/ZDrillRecordsLayoutTests.cs:64` |
| `RecordsScreen_ShowsARecordSetByARun` | Expected string length 36 but was 22. Strings differ at index 22. Expected: "Drive — · Volea 1 de 8 · Recepción —" But was: "Drive — · Volea 1 de 8" ---------------------------------^ | `Tests/PlayMode/ZDrillRecordsTests.cs:263` |
| `RecordsScreen_ShowsTheDrillRow` | Expected string length 37 but was 23. Strings differ at index 23. Expected: "Drive 9 de 12 · Volea — · Recepción —" But was: "Drive 9 de 12 · Volea —" ----------------------------------^ | `Tests/PlayMode/ZDrillRecordsTests.cs:263` |

Pasan (guardas): `EndCard_FitsWithTheRecordLine(SE-375x667)`, `EndCard_FitsWithTheRecordLine(Mini-375x812)`, `EndCard_FitsWithTheRecordLine(Pro-402x874)`, `EndCard_FitsWithTheRecordLine(ProMax-430x932)`, `CutRuns_DoNotSetARecord("exit")`, `CutRuns_DoNotSetARecord("rally")`, `CutRuns_DoNotSetARecord("rally-while-closing")`, `CutRuns_DoNotSetARecord("foreign-launch")`, `DrillRecord_KeysAreCoveredByTheMatchPrefix`, `DrillRecord_OffWritesNothing`, `DrillRecord_RuleAndKeys`, `EndCard_AZeroFirstRunDoesNotCelebrate`, `EndCard_HiddenAndInertWhenRecordsAreOff`, `EndCard_ShowsAndUpdatesTheRecord`, `EndCard_UsesTheSingular`, `EndCard_VolleyAfterBounceDoesNotCount`

### RED-2

#### `playmode-StartFailure` — 13 casos, 13 fallan, 0 pasan

| Caso | Mensaje | Línea | `[P10] throws-ok` |
|---|---|---|---|
| `FirstBallFailure_GoesBackToTheChooser("drive start prod")` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:169` | `[P10] throws-ok ArgumentOutOfRangeException drill=drive entry=start profile=prod` |
| `FirstBallFailure_GoesBackToTheChooser("volley start prod")` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:169` | `[P10] throws-ok ArgumentOutOfRangeException drill=volley entry=start profile=prod` |
| `FirstBallFailure_GoesBackToTheChooser("serve start prod")` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:169` | `[P10] throws-ok ArgumentOutOfRangeException drill=serve entry=start profile=prod` |
| `FirstBallFailure_GoesBackToTheChooser("drive repeat prod")` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:169` | `[P10] throws-ok ArgumentOutOfRangeException drill=drive entry=repeat profile=prod` |
| `FirstBallFailure_GoesBackToTheChooser("volley repeat prod")` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:169` | `[P10] throws-ok ArgumentOutOfRangeException drill=volley entry=repeat profile=prod` |
| `FirstBallFailure_GoesBackToTheChooser("serve repeat prod")` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:169` | `[P10] throws-ok ArgumentOutOfRangeException drill=serve entry=repeat profile=prod` |
| `FirstBallFailure_GoesBackToTheChooser("drive start dev")` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:169` | `[P10] throws-ok ArgumentOutOfRangeException drill=drive entry=start profile=dev` |
| `FirstBallFailure_GoesBackToTheChooser("volley start dev")` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:169` | `[P10] throws-ok ArgumentOutOfRangeException drill=volley entry=start profile=dev` |
| `FirstBallFailure_GoesBackToTheChooser("serve start dev")` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZDrillStartFailureTests.cs:169` | `[P10] throws-ok ArgumentOutOfRangeException drill=serve entry=start profile=dev` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("start",False)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZServeDrillTests.cs:641` | `[P10] throws-ok ArgumentOutOfRangeException drill=serve entry=start profile=prod` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("start",True)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZServeDrillTests.cs:641` | `[P10] throws-ok InvalidOperationException drill=serve entry=start profile=prod` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("repeat",False)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZServeDrillTests.cs:641` | `[P10] throws-ok ArgumentOutOfRangeException drill=serve entry=repeat profile=prod` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("repeat",True)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZServeDrillTests.cs:641` | `[P10] throws-ok InvalidOperationException drill=serve entry=repeat profile=prod` |

#### `playmode-ServeDrill` — 35 casos, 4 fallan, 31 pasan

| Caso | Mensaje | Línea | `[P10] throws-ok` |
|---|---|---|---|
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("start",False)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZServeDrillTests.cs:641` | `[P10] throws-ok ArgumentOutOfRangeException drill=serve entry=start profile=prod` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("start",True)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZServeDrillTests.cs:641` | `[P10] throws-ok InvalidOperationException drill=serve entry=start profile=prod` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("repeat",False)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZServeDrillTests.cs:641` | `[P10] throws-ok ArgumentOutOfRangeException drill=serve entry=repeat profile=prod` |
| `StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser("repeat",True)` | P10 screen Expected: Drills But was: None | `Tests/PlayMode/ZServeDrillTests.cs:641` | `[P10] throws-ok InvalidOperationException drill=serve entry=repeat profile=prod` |

Pasan (guardas): `Chooser_FitsThreeButtons_AndTheServeDetail(SE-375x667)`, `Chooser_FitsThreeButtons_AndTheServeDetail(Mini-375x812)`, `Chooser_FitsThreeButtons_AndTheServeDetail(Pro-402x874)`, `Chooser_FitsThreeButtons_AndTheServeDetail(ProMax-430x932)`, `EndCard_OfTheServeDrill_Fits(SE-375x667)`, `EndCard_OfTheServeDrill_Fits(Mini-375x812)`, `EndCard_OfTheServeDrill_Fits(Pro-402x874)`, `EndCard_OfTheServeDrill_Fits(ProMax-430x932)`, `Records_FitWithTheThreeDrills(SE-375x667)`, `Records_FitWithTheThreeDrills(Mini-375x812)`, `Records_FitWithTheThreeDrills(Pro-402x874)`, `Records_FitWithTheThreeDrills(ProMax-430x932)`, `AfterAServeDrill_TheMatchKeepsItsOwnAllowances`, `AfterAServeDrill_TheNeutralPracticeHasNoAllowance`, `Caption_NeverShowsInDriveOrVolley("drive")`, `Caption_NeverShowsInDriveOrVolley("volley")`, `Caption_ShowsOnTheWhiteRing_InTheServeDrill`, `Cuts_ExitMatchAndDirectLaunch_EndTheRun`, `DevEntryPoints_AreForeign_AndLaunchTheRecipe("launch")`, `DevEntryPoints_AreForeign_AndLaunchTheRecipe("replay")`, `DevEntryPoints_AreForeign_AndLaunchTheRecipe("apply-relaunch")`, `RealRun_FromTheSelector_PlaysTheOrderOfP4_AndEndsWithTheCard`, `Reception_IsTheMatchsPlanAndVerdict_ForEveryBall`, `Records_RowShowsTheServeDrill`, `Records_TheServeKeyIsOneOfTheStoredKeys`, `Rejection_InAnAdvance_ThrowsAndTheRecipeComesBack(False)`, `Rejection_InAnAdvance_ThrowsAndTheRecipeComesBack(True)`, `Rejection_OnTheFirstBall_LeavesNothingForTheNextLaunch(False)`, `Rejection_OnTheFirstBall_LeavesNothingForTheNextLaunch(True)`, `TheDrillAlwaysUsesTheTypedServes_EvenWithTheNewServeOff`, `WithoutAServeDrill_TheHookIsNeverSet`

#### `editmode-ServeDrill` — 13 casos, 0 fallan, 13 pasan

Pasan (guardas): `AServeDrillRejectsAnIndexOutsideTheTable(4)`, `AServeDrillRejectsAnIndexOutsideTheTable(-1)`, `Build_IsTheServeOfTheMatch(0)`, `Build_IsTheServeOfTheMatch(1)`, `Build_IsTheServeOfTheMatch(2)`, `Build_IsTheServeOfTheMatch(3)`, `Build_RejectsAnIndexOutsideTheTable(-1)`, `Build_RejectsAnIndexOutsideTheTable(4)`, `Catalog_HasTheServeDrillLast`, `Catalog_KeepsDriveAndVolleyAsPractice`, `Table_HasTheFourServes`, `TheFourServesAreLegal`, `TheServeSummaryHasNoAfterBounceRow`

#### `editmode-ShotDrill` — 33 casos, 0 fallan, 33 pasan

Pasan (guardas): `AfterBounce_AppearsOnlyInTheVolleyDrill`, `Drive_ShowsTheFiveMainRows_InOrder_WithTheApprovedLabels`, `MainRows_AreShownEvenAtZero`, `Other_AppearsOnlyWhenGreaterThanZero_AndGoesLast`, `Valid_IsTheSumOfEarlyAndLate_AndTheSplitSaysBoth`, `VisibleRows_SumToPlayed("drive")`, `VisibleRows_SumToPlayed("volley")`, `ARunAdvancesEveryCategoryUntilTheLastRecipe("drive")`, `ARunAdvancesEveryCategoryUntilTheLastRecipe("volley")`, `CatalogUsesOnlyTheApprovedRecipesInOrder`, `ClassificationMatchesTheGameText(Perfect,None,0.0d,Perfect,"Perfecto")`, `ClassificationMatchesTheGameText(Valid,None,-0.1d,ValidEarly,"Adelantado")`, `ClassificationMatchesTheGameText(Valid,None,0.0d,ValidLate,"Atrasado")`, `ClassificationMatchesTheGameText(Valid,None,0.1d,ValidLate,"Atrasado")`, `ClassificationMatchesTheGameText(Failed,Air,0.0d,Early,"¡Temprano!")`, `ClassificationMatchesTheGameText(Failed,Late,0.0d,Late,"¡Tarde!")`, `ClassificationMatchesTheGameText(Failed,None,0.0d,Late,"¡Tarde!")`, `ClassificationMatchesTheGameText(NoOrder,None,0.0d,NoSwing,"Sin golpe")`, `ClassificationMatchesTheGameText(Unreachable,None,0.0d,Other,"No llega")`, `ClassificationMatchesTheGameText(NotEvaluable,None,0.0d,Other,"No evaluable")`, `ClassificationMatchesTheGameText(SystemFault,None,0.0d,Other,"Fallo del sistema")`, `ClassificationMatchesTheGameText(AttemptConsumed,None,0.0d,Other,"Fallo del sistema")`, `EveryShotResultHasADefinedCategory`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(Failed,Air,Early)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(Failed,Late,Late)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(NoOrder,None,NoSwing)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(SystemFault,None,Other)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(Unreachable,None,Other)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(NotEvaluable,None,Other)`, `FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(AttemptConsumed,None,Other)`, `VolleyCountsGoodShotsAfterTheBounceSeparately(Perfect,0.0d,Perfect)`, `VolleyCountsGoodShotsAfterTheBounceSeparately(Valid,-0.1d,ValidEarly)`, `VolleyCountsGoodShotsAfterTheBounceSeparately(Valid,0.1d,ValidLate)`

#### `playmode-ShotDrill` — 86 casos, 0 fallan, 86 pasan

Pasan: 86 casos (ver el XML).

#### `playmode-DrillRecords` — 22 casos, 0 fallan, 22 pasan

Pasan (guardas): `EndCard_FitsWithTheRecordLine(SE-375x667)`, `EndCard_FitsWithTheRecordLine(Mini-375x812)`, `EndCard_FitsWithTheRecordLine(Pro-402x874)`, `EndCard_FitsWithTheRecordLine(ProMax-430x932)`, `RecordsScreen_FitsWithAndWithoutDrillRecords(SE-375x667)`, `RecordsScreen_FitsWithAndWithoutDrillRecords(Mini-375x812)`, `RecordsScreen_FitsWithAndWithoutDrillRecords(Pro-402x874)`, `RecordsScreen_FitsWithAndWithoutDrillRecords(ProMax-430x932)`, `CutRuns_DoNotSetARecord("exit")`, `CutRuns_DoNotSetARecord("rally")`, `CutRuns_DoNotSetARecord("rally-while-closing")`, `CutRuns_DoNotSetARecord("foreign-launch")`, `DrillRecord_KeysAreCoveredByTheMatchPrefix`, `DrillRecord_OffWritesNothing`, `DrillRecord_RuleAndKeys`, `EndCard_AZeroFirstRunDoesNotCelebrate`, `EndCard_HiddenAndInertWhenRecordsAreOff`, `EndCard_ShowsAndUpdatesTheRecord`, `EndCard_UsesTheSingular`, `EndCard_VolleyAfterBounceDoesNotCount`, `RecordsScreen_ShowsARecordSetByARun`, `RecordsScreen_ShowsTheDrillRow`
