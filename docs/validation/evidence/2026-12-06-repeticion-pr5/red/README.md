# RED — botón «Ver repetición» y capa (Repetición PR 5), 6 dic 2026

Base `3ce9276` (`origin/main`). Una corrida de cada una, bajo el lock de Unity, scripts oficiales sin modificar.

## EditMode — `UserMetricsReplayTests` (línea `replay`)
`./scripts/test.sh editmode UserMetricsReplayTests` → total=4 passed=0 failed=4, 0 errores CS. XML: `editmode-UserMetricsReplay-red.xml`.
Esqueleto: `UserMetrics.Replay(...)` compila y no escribe nada. Las 4 fallan por aserción («one line per replay: Expected 1 But was 0»; «Expected 5 But was 3»).
La primera corrida (4/4 rojo) tenía un test que fallaba con una excepción (`Single()` sobre una secuencia vacía), no por aserción: se cambió el test para que aserte primero el conteo y se corrió de nuevo; esta es la corrida válida.

## PlayMode — `ZReplayButtonTests` (criterios 1–7)
`./scripts/test.sh playmode ZReplayButtonTests` → total=30 passed=0 failed=30, 0 errores CS. XML: `playmode-ZReplayButton-red.xml`.
Esqueleto: solo el de EditMode. La capa y el botón no existen: **29 de las 30 fallan en `Find(...)` («missing element match-result-replay…»), que es una aserción de NUnit, no una excepción**. Es un RED que discrimina por «no existe», como el de la PR 4; el contenido de cada test discrimina en el GREEN.
La trigésima, `Button_IsHidden_WithoutABestPoint`, falló por una razón equivocada: mi helper `OpenResult` llamaba a `ReplayRecorder.Reset()` y volvía a encender el grabador que el test había apagado («not vacuous: there is no best point»). Se arregló el helper (parámetro `recorderOn`) y se corrió sola de nuevo: falla por aserción en `match-result-replay` (`playmode-ZReplayButton-NoBestPoint-red.xml`).

| Criterio | Tests |
|---|---|
| 1 `AssertFits` tarjeta con botón y capa, 4 perfiles, jugador y DEV | `Card_WithTheButton_Fits` (8), `Layer_Fits` (8) |
| 2 oculto sin mejor punto, visible con él, «Rally más largo» / «Mejor punto» | `Button_IsHidden_WithoutABestPoint`, `Button_IsShown_…_SaysRallyMasLargo_…`, `TheLabel_IsMejorPunto_…` |
| 3 «Saltar» devuelve la tarjeta intacta | `Skip_GivesTheCardBackIntact_AndSoDoesTheEnd`, `ARematchUnderTheReplay_CutsIt_…` |
| 4 deshabilitado hasta el saludo; oculto con piloto automático y Demo | `Button_IsDisabled_UntilTheRacketGreetingEnds`, `Button_IsEnabled_WhenTheGreetingIsSwitchedOff`, `Button_IsHidden_WithTheAutopilotAndTheDemo`, `Button_IsHidden_WhenTheDemoIsSwitchedOnOverTheResult` |
| 5 «Cámara lenta» alterna 1×/0,5× | `SlowMotion_Alternates_…`, `TheLayer_SaysWhichPointItIs` |
| 6 música baja y vuelve; el jingle no se repite | `Music_GoesDownWhileTheReplayPlays_…`, `TheEndJingle_DoesNotSoundAgain_ButTheContactsDo` |
| 7 una línea `replay` por repetición, las demás no cambian | `OneReplayLine_PerReplay_…` y los 4 de EditMode |

Declarado: un partido que el humano no toca no es piloto automático, así que el grabador lo toma sin seam y su mejor punto es el rally más largo. El rótulo «Mejor punto» no se puede producir con un partido real sin gestos; el test `TheLabel_IsMejorPunto_…` reemplaza la selección del `Tally` público del grabador con un punto ganado por el humano (el buffer sigue siendo el grabado).
Los XML traen rutas absolutas `/Users/...` (como la evidencia de PR 3 y 4).
