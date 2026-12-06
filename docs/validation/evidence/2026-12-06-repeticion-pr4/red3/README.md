# RED 3 — cambios de la ronda 2 de la revisión de #159, 6 dic 2026

Comando: `./scripts/test.sh playmode "ZReplayPlayerTests;ZReplayDevTriggerTests"`, bajo el lock de Unity (esperé el de otro proceso con `until mkdir`, sin tocarlo), sobre `186ae45` más los tests nuevos (producción sin cambios).
Resultado: total=26 passed=24 failed=2. 0 errores CS. Las dos fallas son por aserción.

| Hallazgo | Test | Falla por |
|---|---|---|
| 1 (media), reloj en pausa | `DemoSwitchedOn_UnderAPausedReplay_CutsIt` | «the replay of a point that no longer exists is cut even while paused» (esperado false, fue true) |
| 1 (media), cuadro final | `DemoSwitchedOn_OnTheLastFrame_CutsIt_NotAFinishedReplay` | «it was cut, not seen to the end» (`Ended(true)` en vez de `Ended(false)`) |

Pasan sin RED (declarado):
- `DestroyingThePlayer_WhileItPlays_GivesTheLiveViewsBack`, endurecido (hallazgo 2, baja): ahora exige que `aids.StandIn` vuelva a ser el mismo delegado que instaló el ritual (leído del campo privado `previousStandIn`, con control de que no es el del reproductor) y que la raíz del escenario, guardada antes, esté destruida tras el frame. El código ya cumplía; es endurecimiento de un test de esta PR.
- `FromTheDevButtons_TheOnlyMetricsAreTheTwoDevControlLinesOfEachClick` (hallazgo 4, evidencia): desde el botón, el archivo de métricas conserva todo su prefijo, cada clic agrega exactamente las dos líneas `dev-control` del propio botón (`activation` y `result`) y reproducir hasta el final, reproducir y cortar no agregan ninguna. No decide la pregunta abierta: no toca `ReplayDevSection` ni `DevControlLog`.
