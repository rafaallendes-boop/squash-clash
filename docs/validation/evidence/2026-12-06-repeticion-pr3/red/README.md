# RED — ReplayRecorder (Repetición PR 3), 6 dic 2026

Comando: `./scripts/test.sh playmode ZReplayRecorderTests`, bajo el lock de Unity. Base `8ed0631` (`origin/main` 8ed0631) más el esqueleto de `ReplayRecorder` (compila, no graba nada), su cableado en `AppBootstrap` y `ZReplayRecorderTests.cs`.

Resultado: total=13 passed=0 failed=13 skipped=0. 0 errores CS en el log. Todas las fallas son por aserción (ninguna es excepción).

La primera corrida no cuenta como RED: falló por compilación del test (faltaba `using UnityEngine.TestTools;`), sin XML. Se corrigió el `using` y se corrió de nuevo; esta es la corrida válida.

| Test | Criterio | Falla por |
|---|---|---|
| Simulation_Starts_Ends_AndMetrics_AreIdentical_WithTheRecorderOnAndOff | (a) | «not vacuous: with the recorder on, a best point was chosen» |
| RecordedFrame_IsTheLivePose_DuringAMatch | (b) | «a match the recorder takes is being recorded from RallyStarted» |
| RecordedFrame_AfterTheRingWrapped_IsTheLivePose_WithNoStaleData | (b), L3 | Recording esperado true |
| BestPoint_IsTheOneAnIndependentObserverPicks_WhenTheHumanWinsPoints | (c) | «human won»: sin mejor punto |
| BestPoint_IsTheLongestRally_WhenTheHumanWinsNothing_WithoutTheAutopilot | (c) | «a human match is recorded, with no test seam» |
| Rematch_StartsTheTallyAndTheBuffersOver | (d) | precondición: «a point was chosen and its buffer kept» |
| ANewMatch_StartsTheTallyAndTheBuffersOver | (d) | ídem |
| StopMode_StopsRecording_AndForgetsTheMatch | (d) | ídem |
| Practice_AndARallyWithNoMatch_AreNeverRecorded | (d) | la parte «práctica» pasa; falla la parte «no vacuo» (el mismo grabador sí graba un partido) |
| TheAutopilotAndDemo_AreNotRecorded_UntilTheyAreSwitchedOff | §8.6 | la parte «no graba con piloto» pasa; falla «apagado el piloto, el siguiente punto se graba» |
| TheSwitch_StopsRecording | interruptor | la parte «apagado no graba» pasa; falla «encendido, el siguiente punto se graba» |
| EveryPoint_StartsFromACleanBuffer | N2 | «not vacuous: several points began» (0) |
| Capture_AllocatesNothing_PerFrame | (e) | Recording esperado true |

Guardas que pasan sin RED (declaradas): en los tres últimos tests de «no graba», la mitad negativa pasa con el esqueleto; cada test tiene una mitad positiva que sí falla, así que no son vacíos.
Los XML traen rutas absolutas `/Users/...` (como la evidencia de #154).
