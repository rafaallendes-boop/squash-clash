# GREEN 4 — bloqueantes de la re-revisión de Codex sobre `ac9cfca`, 6 dic 2026

`./scripts/test.sh playmode ZReplayRecorderTests`, bajo el lock, con la implementación sobre el RED 3 (`89bb607`). 0 errores CS.

**23 tests, 23 pasan.** Pasan los 4 tests RED del RED 3 (Demo tras `MatchOver`, revancha/partido nuevo tras `MatchOver`, cola con pausa, cola con el tirón anterior al evento) y los otros 19.

(a) `Simulation_Starts_Ends_AndMetrics_AreIdentical_…` **pasó en esta corrida filtrada**. Historial de (a) con esta lógica, tal cual: GREEN 1 pasa; GREEN 2 falla; gate 1 pasa; RED 2 falla; GREEN 3 falla; gate 2 pasa; RED 3 falla; GREEN 4 pasa. No se tocó el arnés ni la comparación y no se repitió ninguna corrida para obtener Pass: cada corrida de arriba es la que tocaba por el proceso. Sigue pendiente de decisión de SC-PM/SC-Lead.
