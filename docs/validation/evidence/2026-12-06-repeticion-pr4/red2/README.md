# RED 2 — cambios de la ronda 1 de la revisión de #159, 6 dic 2026

Comando: `./scripts/test.sh playmode "ZReplayPlayerTests;ZReplayDevTriggerTests"`, bajo el lock de Unity, sobre `403d0b1` más los tests nuevos (código de producción sin cambios).
Resultado: total=23 passed=19 failed=4. 0 errores CS. Las cuatro fallas son por aserción.

| Hallazgo | Test | Falla por |
|---|---|---|
| 1 (alta) | `DestroyingThePlayer_WhileItPlays_GivesTheLiveViewsBack` | «the component is gone, the live views are back: live figure piece Torso» (esperado false, fue true) |
| 2 (alta) | `WithTheServeRitualOn_TheReplayShowsNoSecondBall_AndTheRitualComesBack` | «round 0, frame 0: … not drawn during the replay»: se dibujaban `ritual ball` y `ritual halo` |
| 3 (media) | `TheLastFrame_IsDrawn_BeforeTheStageGoes` | «it has not ended in the same frame that drew the last frame»: `Playing` ya era false |
| 5 (media) | `DemoSwitchedOnUnderAnOpenReplay_CutsIt` | «the replay of a point that no longer exists is cut» (esperado false, fue true) |

Pasan sin RED (declarado): `AModeChange_AndARematch_CutAnOpenReplay` (la checklist de Codex: `StopMode` y `Rematch` ya cortaban por `ModeChanged` y `RallyStarted`; queda como cobertura nueva) y la parte de `Playing_ChangesNeither…` que ahora compara `host.Current.Velocity` además de `Step` y `Position` (endurecimiento del hallazgo 4; el código ya cumplía).
Controles positivos: el test 2 comprueba antes de reproducir que `ritual.Showing` es true, que se dibujan exactamente la pelota y el halo del ritual y que la pelota viva está oculta por el ritual; el test 1, que el escenario existe, que la sombra sigue a la copia y que las vistas están ocultas mientras reproduce; el test 5, que el grabador vació `Best`.
Los 18 tests anteriores pasan.
