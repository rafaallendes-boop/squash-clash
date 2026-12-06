# RED — ReplayStage + ReplayPlayer (Repetición PR 4), 6 dic 2026

Comando: `./scripts/test.sh playmode "ZReplayPlayerTests;ZReplayDevTriggerTests"`, bajo el lock de Unity. Base `efdb36e` (`origin/main`) más el esqueleto (compila, no hace nada) y los dos archivos de test.

Resultado: total=17 passed=0 failed=17 skipped=0. 0 errores CS en el log. Todas las fallas son por aserción (ninguna es excepción).

La primera corrida no cuenta como RED: no compiló el test (faltaba `using SquashClash.Runtime.Menu;` en `ZReplayPlayerTests.cs`, error CS0103 por `PersonalRecords` y `FirstMatchHints`) y no generó XML. Se corrigió el `using` y se corrió de nuevo; esta es la corrida válida. Un intento posterior de lanzar la corrida con el archivo sin corregir (un `sed` de BSD falló y el comando siguiente arrancó igual) se detuvo antes de que Unity compilara; no produjo resultado.

Esqueleto del RED: `BallHideReason` y `BallView.SetHidden(razón, bool)` (ignora la razón: mismo comportamiento de hoy), `PlaceholderPlayers.SetHidden` (no hace nada), `ReplayStage` y `ReplayPlayer` (`Play`/`PlayBest` devuelven false), el cableado en `AppBootstrap`. No existe la sección DEV.

| Test | Criterio | Falla por |
|---|---|---|
| Stage_Frame_K_IsTheRecorded_Frame_K | 1 | «a recorded point plays»: `Play` no reproduce |
| PlayBest_ShowsTheFramesTheRecorderKept | 1 | «the best point plays» |
| LiveViews_AreHiddenWhilePlaying_AndRestoredWhenItEnds | 2 | `Play` devuelve false |
| LiveViews_AreRestoredWhenCut | 2 | ídem |
| TheServeRitual_AndTheReplay_DoNotUndoEachOther | 2 | ídem |
| BallView_HidingReasons_AreIndependent | 2 | «the ritual lifting its hiding does not lift the replay's»: sin motivos, la última llamada pisa |
| Players_SetHidden_HidesTheFigures_AndKeepsTheCapsuleOff | 2 | «Torso»: `SetHidden(true)` no oculta nada |
| Playing_ChangesNeitherThePhase_… | 3 | `PlayBest` devuelve false (el partido con mejor punto sí se grabó: la precondición pasa) |
| HalfSpeed_LastsTwiceAsLong | 4 | `Play` devuelve false |
| Stage_HasNoColliders_NorGameComponents | 5 | ídem |
| Stage_LeavesNoLooseMeshesNorMaterials | 6 | ídem |
| TheDevTrigger_LivesOnlyInTheDevAssembly_… | 7 | «the DEV trigger is a DevPanel section»: el tipo no existe |
| DevPanel_HasTheReplayControls_AndTheyDriveThePlayer | 7 | «DEV panel has replay-dev-play» |
| Contacts_Sound_ThroughTheScape_OnceEach_AtAnySpeed | contactos (§4) | `Play` devuelve false |
| APausedClock_HoldsTheHead | spec §6 | ídem |
| AHitch_DoesNotSkipTheReplay | spec §6 | ídem |
| Play_IsRefused_WhileAPointIsBeingRecorded_AndANewPointCutsIt | guarda propia | ídem |

Declarado: la mayoría de las fallas del RED son «`Play` devuelve false» porque el esqueleto no reproduce; discriminan de verdad en el GREEN. Los dos tests que discriminan por sí mismos en el RED son `BallView_HidingReasons_AreIndependent` y `Players_SetHidden_…`.
Los XML traen rutas absolutas `/Users/...` (como la evidencia de #154 y #158).

## RED 2 — `SetSpeed` (añadido antes del GREEN)

La API `SetSpeed` (cambiar 1× o 0,5× durante la repetición, que usará «Cámara lenta» de la PR 5) se decidió después del primer RED. Para no escribir código sin test fallido se agregó `SetSpeed_ChangesTheSpeedInTheMiddle_WithoutJumpingTheHead` y un `SetSpeed` de esqueleto que devuelve false.
Comando: `./scripts/test.sh playmode ZReplayPlayerTests.SetSpeed_ChangesTheSpeedInTheMiddle_WithoutJumpingTheHead`. Resultado: total=1 passed=0 failed=1, 0 errores CS, por aserción («Expected: True But was: False» en `Play`, que el esqueleto no reproduce). XML: `playmode-ZReplayPlayer-SetSpeed-red.xml`.
Con esto, los 18 tests de la PR están en rojo por aserción antes de implementar.
