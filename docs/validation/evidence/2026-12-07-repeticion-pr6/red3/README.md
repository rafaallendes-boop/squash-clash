# RED de la ronda de arreglo (hallazgos 2–6 de Codex sobre `73a3c35`) — repetición PR 6, spec #166

Método: los tests de la ronda (solo archivos de tests nuevos de esta PR; ningún test existente se editó) se corrieron **una vez** contra el código del head `73a3c35` **con una mutación temporal de producción** que quita las dos reglas que esos tests dicen proteger. La mutación **no se commitea** y se revirtió antes del commit (`runtime-after-revert.txt` vacío = `Assets/SquashClash/Runtime` sin cambios; el diff aplicado está en `mutation.diff`):

1. `ReplayPlayer.PlayBest`: `autoSlow&&recorder.Tally.Kind==BestPointKind.HumanWon` → `autoSlow` (sin el filtro de P1b).
2. `RallyHud.Replay.cs:75`: sin `!autopilotSeen&&` (el HUD ofrece la repetición de un partido que jugó el piloto).

Filtros, una vez cada uno, con el lock de Unity: `scripts/test.sh playmode "ZReplayAutoSlow"` y `scripts/test.sh editmode "ReplaySlowWindowTests"` (este último sin mutación; producción de `73a3c35`). XML: `playmode-autoslow-results.xml`, `editmode-results.xml`.

## Resultado

- **PlayMode: 20 casos, 15 pasan, 5 fallan, 0 omitidos.** Los 5 fallan por aserción:
  - `PlayBest_OnALongestRally_IgnoresAWindowThatPlayFindsInTheSameBuffer` (**hallazgo 2, RED de P1b**): «PlayBest only activates the window for a HumanWon selection», esperado False, fue True. Con el filtro puesto (producción real) este test pasa: ver `../green3/`.
  - `Sequence_OfTheSlowButton_AgainstTheAutomaticOne`, `Metric_SlowIsOnlyTheButton_AndTheCloseAddsExactlyOneLine` y `Music_StaysAtTheReplayDuck_AcrossTheWindow_AndComesBack` (**hallazgo 3**): «autopilot off but autopilotSeen still true: the replay row stays hidden», esperado None, fue Flex.
  - `RealMatch_BestPoint_HasAWindow_AnchoredOnTheHumansLastAppliedStroke` (**hallazgo 1**): ver el límite abajo. Esa versión del test (barrido de semillas) **no es la que quedó**.
- **EditMode: 9/9** pasan (a3, a5 y sus guardas son guardas G: el `found==20000` de a5 se cumple con el `Find` de dos recorridos de `73a3c35`).
- Los demás casos (b1–b9 reforzados, a1–a5) pasan con la mutación puesta: b7, b9, b11 y b12 reforzados son **guardas** (pasan con producción real; no se vieron fallar, no hay mutación barata que las toque). Se declaran como tales.

## Hallazgo 1 (b13b): el límite, con el barrido

La versión de b13b de esta corrida buscaba, con una lista fijada de antemano (semillas 3 a 20 del mismo escenario: piloto, Easy, Fondista, solo cambia la semilla), un «Mejor punto» ganado por el humano que el búfer retenga **entero** (segundos del punto + cola de 1 s + 2 cuadros < 40 s). **Ninguna de las 18 semillas lo da.** Cada «Mejor punto» elegido dura entre 42 y 163 s en el reloj del observador (la selección favorece los puntos con más «Perfecto», es decir, rallies largos) y el búfer guarda 40 s:

| semilla | punto | golpes aplicados | segundos |
|---|---|---|---|
| 3 | 5 | 11 | 46,2 |
| 4 | 4 | 10 | 42,3 |
| 5 | 6 | 37 | 149,0 |
| 6 | 11 | 13 | 54,5 |
| 7 | 9 | 41 | 162,8 |
| 8 | 7 | 15 | 58,4 |
| 9 | 9 | 15 | 58,9 |
| 10 | 8 | 34 | 139,8 |
| 11 | 5 | 16 | 65,1 |
| 12 | 11 | 25 | 102,8 |
| 13 | 15 | 21 | 87,1 |
| 14 | 7 | 19 | 75,0 |
| 15 | 7 | 14 | 54,5 |
| 16 | 11 | 19 | 75,7 |
| 17 | 7 | 40 | 162,4 |
| 18 | 5 | 22 | 85,8 |
| 19 | 7 | 10 | 42,5 |
| 20 | 6 | 29 | 120,1 |

Conseguir un punto corto exigiría **otro escenario** (nivel, estilo de rival o piloto), que no está aprobado, y no se inventa (P13, AGENTS §3). **Se eleva a Rafael.** Lo que el test final hace en su lugar, sobre el escenario aprobado (semilla 3), está en `../green3/README.md`: es más fuerte que el rango 1..N de la ronda anterior, pero **no es** la igualdad que pide la spec sobre un punto íntegramente retenido.
