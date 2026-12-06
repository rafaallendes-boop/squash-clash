# GREEN 5 — contacto fuera del plazo de 1 s (ronda 3 de Codex), 6 dic 2026

`./scripts/test.sh playmode ZReplayRecorderTests`, bajo el lock, con la implementación sobre el RED 4 (`0391705`). 0 errores CS. Implementación: `OnContact` aplica el mismo corte que `Capture` (`tailOpen && Now()-tailEndAt > 1 s` no guarda el contacto).

**24 tests: 23 pasan, 1 falla.**
- `AContact_InsideTheTail_IsRecorded_ButNotOnePastTheOneSecondDeadline_EvenBeforeLateUpdate`: **pasa** (RED 4 → GREEN 5). Los otros 22 (incluida la precondición reforzada del test del tirón) pasan.
- (a) `Simulation_Starts_Ends_AndMetrics_AreIdentical_…`: **falla**, índice 231 de 653, `DeltaMs` con la misma diferencia de ≈1,4e-11 ms que en RED 2, RED 3 y RED 4 (−37.175340912668278 contra −37.175340912682489). Aquí el par de valores aparece **invertido** respecto de RED 4 (Expected/But was cambian de lado entre corridas): coherente con que el origen de reloj real del arnés heredado es fresco en cada lanzamiento y no con un efecto del grabador. No se tocó el arnés ni la comparación, y no se repitió para obtener Pass. Sigue pendiente de decisión de SC-PM/SC-Lead; es una falla de esta corrida filtrada, no un verde.
