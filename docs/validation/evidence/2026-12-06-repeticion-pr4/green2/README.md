# GREEN 2 — cambios de la ronda 1 de la revisión de #159, 6 dic 2026

Comando: `./scripts/test.sh playmode "ZReplayPlayerTests;ZReplayDevTriggerTests"`, bajo el lock de Unity (tomado solo para la corrida y soltado al terminar), sobre el código corregido.
Resultado: total=23 passed=23 failed=0 skipped=0, 0 errores CS. Primera y única corrida de esta ronda.

Qué cambió en producción:
- `ReplayPlayer.OnDestroy` (hallazgo 1): devuelve las vistas vivas (pelota, figuras), destruye el escenario y restaura el `StandIn` de la sombra (solo si sigue siendo el suyo). No anuncia `Ended`.
- `RivalServeRitualView.Suppressed` (hallazgo 2): mientras la repetición reproduce, el ritual conserva su estado (`Showing`, pelota viva oculta tras él, posición al día) pero no dibuja su pelota ni su halo; `ReplayPlayer` lo activa en `Play` y lo suelta al terminar, cortar o destruirse. Con `Suppressed=false` el ritual es exactamente el de antes.
- `ReplayPlayer.Tick` (hallazgo 3): al llegar al final dibuja el último cuadro y el escenario se retira en el `Update` siguiente (`atEnd`). La duración sube un cuadro; `HalfSpeed_LastsTwiceAsLong` sigue en verde sin tocarlo.
- `ReplayPlayer.Show` (hallazgo 5): si `Sample` devuelve false (el grabador vació el búfer por Demo, spec 8.6) la repetición se corta con `Ended(false)` y devuelve las vistas, en vez de congelarse en una pose obsoleta.
Hallazgo 4: ver `docs/reviews/2026-12-06-repeticion-pr4.md` y el resultado de la ronda; la parte que choca con la convención del DevPanel queda como pregunta, sin decidir.
