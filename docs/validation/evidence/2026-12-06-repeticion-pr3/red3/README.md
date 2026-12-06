# RED 3 — re-revisión de Codex sobre `ac9cfca` (bloqueantes de la ronda 2), 6 dic 2026

Base: `ac9cfca`. Cambio de producción antes del RED: solo la costura `ReplayRecorder.Now` (fuente de tiempo real reemplazable, como `PointEndFreeze.Now`), sin uso todavía. En los tests: mi arnés avanza `ReplayRecorder.Now` con cada paso simulado (el arnés heredado de (a) no se toca) y los dos tests de cola de la ronda 2 avanzan ese reloj junto con los `Tick`. `./scripts/test.sh playmode ZReplayRecorderTests`, bajo el lock. 0 errores CS.

**23 tests: 18 pasan, 5 fallan.**

| Test | Caso | Resultado |
|---|---|---|
| Demo_SwitchedOnAfterTheMatchEnded_KeepsTheReplayOfAHumanMatch | 1 | **RED por aserción**: «the selection of a match already closed is kept», esperado True, fue False |
| AfterAHumanMatchEnded_ARematchAndANewMatch_FollowTheNewStateOfDemo | 1 | **RED por aserción**: «the closed match keeps its replay», esperado True, fue False |
| TheTail_ClosesWhenOneRealSecondPassesDuringAPause_AndNothingIsRecordedAfterwards | 2 (i) | **RED por aserción**: «the tail does not stay open through a pause», esperado False, fue True |
| TheTail_IsNotChargedTheFrameDeltaThatPrecedesTheEvent | 2 (ii) | **RED por aserción**: «a hitch before the event does not close the tail in the same frame», esperado True, fue False |
| Simulation_Starts_Ends_AndMetrics_AreIdentical_WithTheRecorderOnAndOff | (a) | falla, **sin relación con estos casos**: `DeltaMs` en el índice 231 de 653, **los mismos valores que en el RED 2** (Expected, apagado, −37.175340912682489). No se tocó el arnés ni se repitió para obtener Pass. |

Los otros 18, incluidos los tests de cola de la ronda 2 con el reloj inyectado y los cinco de Demo de la ronda 2, pasan con el código actual.
