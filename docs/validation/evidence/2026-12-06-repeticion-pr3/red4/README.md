# RED 4 — ronda 3 de Codex sobre `fb4afd8` (contacto fuera del plazo de 1 s), 6 dic 2026

Base: `fb4afd8`. Solo se agregan tests (sin cambio de producción). `./scripts/test.sh playmode ZReplayRecorderTests`, bajo el lock. Un primer intento no compiló (`Is.AnyOf` no existe en este NUnit; error mío, 0 tests corridos, no cuenta); el RED es la corrida siguiente, 0 errores CS.

**24 tests: 22 pasan, 2 fallan.**

| Test | Caso | Resultado |
|---|---|---|
| AContact_InsideTheTail_IsRecorded_ButNotOnePastTheOneSecondDeadline_EvenBeforeLateUpdate | bloqueante | **RED por aserción**: «a contact past the one-second deadline is not stored, although Capture has not run yet», esperado 11, fue 12. El control positivo (un contacto a 0,4 s del evento sí se guarda) pasó. El contacto se entrega por el delegado del host, como en `BallSimulationHost.cs:103`, 1,6 s tras `PointEnded` y antes de `Capture`. |
| TheTail_IsNotChargedTheFrameDeltaThatPrecedesTheEvent (precondición reforzada, no bloqueante) | 2 | pasa: ahora aserta `PointOver` o `MatchOver` y exactamente un evento `PointEnd` grabado. Solo se agregaron aserciones. |
| Simulation_Starts_Ends_AndMetrics_AreIdentical_WithTheRecorderOnAndOff | (a) | falla, **sin relación**: `DeltaMs` en el índice 231 de 653, el mismo índice y valor «Expected» (−37.175340912682489) que en RED 2 y RED 3. No se tocó el arnés ni se repitió para obtener Pass. |
