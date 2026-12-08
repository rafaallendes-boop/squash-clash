# SP-57 — comprobación de fugas de (f)

Experimento, no regresión. Base: head `ea497267a78874227bdf95b113f759ea46caa1ca`. En `Runtime/Shot/ShotDrillMode.cs` (`catch` de `LaunchServe`, que devuelve a neutro los tres valores pendientes del controlador) se quitó **una** línea por corrida, sin commitear, y se corrió solo la prueba de rechazo: `./scripts/test.sh playmode Rejection_OnTheFirstBall` (2 casos: rechazo del host y excepción de `BuildServe`). Después de cada corrida el archivo se restauró con `git checkout`; el árbol volvió al head. 8 dic 2026, 20:24–20:25 Chile, con el lock.

| Línea quitada | RESULT | Aserción que falló | XML |
|---|---|---|---|
| `controller.SetNextReceptionBody(null);` | total=2 passed=1 failed=1 | `body path leaked at step 0` (`ZServeDrillTests.cs:517`) | `leak1-without-SetNextReceptionBody-playmode-Rejection_OnTheFirstBall-results.xml` |
| `controller.SetNextReceptionServe(false);` | total=2 passed=1 failed=1 | `serve mark leaked`, esperaba `False` y fue `True` (`ZServeDrillTests.cs:507`) | `leak2-without-SetNextReceptionServe-playmode-Rejection_OnTheFirstBall-results.xml` |
| `controller.SetNextServeReceptionEarlyMs(0);` | total=2 passed=1 failed=1 | `margin leaked`, esperaba `0` y fue `25.0` (`ZServeDrillTests.cs:509`) | `leak3-without-SetNextServeReceptionEarlyMs-playmode-Rejection_OnTheFirstBall-results.xml` |

En las tres corridas falla `Rejection_OnTheFirstBall_LeavesNothingForTheNextLaunch(False)` (el rechazo del host ocurre después de poner los tres valores) y pasa el caso `(True)`: con `BuildServe` lanzando, la excepción sale antes de poner ningún valor, así que ahí no hay nada que fugar. Cada fuga la detecta la aserción de su propio valor.

Nota de método: la primera corrida de la fuga 1 se interrumpió por un error de mi script de shell (patrón de zsh al nombrar el XML) antes de copiar el XML; el archivo quedó modificado y lo restauré con `git checkout` antes de repetir las tres corridas con un script de bash. El XML de la fuga 1 que se guarda es el de la repetición (mismo resultado).

## Ronda de correcciones r1: experimentos para las aserciones nuevas

Mismo método: cambio temporal sin commitear, corrida del filtro afectado una vez, XML copiado, `git checkout` del archivo. Base: tests de `1a50710` (los cuatro cambios sobre el árbol con ese test commiteado salvo la mutación). 8 dic 2026, 20:37–20:38 Chile, con el lock.

| Experimento (defecto simulado) | Filtro | RESULT | Aserción que falló | XML |
|---|---|---|---|---|
| e1: se quita `controller.SetNextReceptionBody(null);` del `catch` de `LaunchServe` (`ShotDrillMode.cs`) | `StartFailure_OnTheFirstBallOfServe` | total=4 passed=2 failed=2 | `body path leaked at step 0` en `("start",False)` y `("repeat",False)` (`ZServeDrillTests.cs:517`, llamado desde `:662`); los dos casos de `BuildServe` (True) pasan porque la excepción sale antes de poner ningún valor | `r1-e1-body-path-without-SetNextReceptionBody-results.xml` |
| e2: `ApplyDrill` escribe siempre, aunque haya menos «Perfecto» (`PersonalRecords.cs`, `if(broken\|\|!best.HasValue)` → `if(true)`) | `Records_ARepeatWithFewerPerfectsKeepsTheRecord` | total=1 passed=0 failed=1 | texto de la tarjeta: esperaba «Tu récord: 3 Perfectos», fue «Tu récord: 1 Perfecto» (`:848`) | `r1-e2-worse-run-overwrites-the-record-results.xml` |
| e3: el interruptor apagado se ignora (se quitan `if(!Enabled)return…` en `ApplyDrill` y `if(!PersonalRecords.Enabled)return;` en `ShowDrillRecord`) | `Records_TheSwitchOffWritesNothing_InAServeRun` | total=1 passed=0 failed=1 | `the switch off writes no key` (`:861`) | `r1-e3-switch-off-is-ignored-results.xml` |
| e4: un corte de la tanda escribe el récord (`ApplyDrill` en `CutRun`) | `Records_ACutServeRunCreatesNoKey` | total=3 passed=0 failed=3 | `a cut run does not set a record` en `exit`, `rally` y `foreign-launch` (`:884`) | `r1-e4-cut-run-writes-the-record-results.xml` |

El árbol volvió al head tras cada experimento. Las otras aserciones nuevas de la ronda (`Screen == None` al inicio de la recuperación y `played == 1` en la métrica del fallo de `BuildServe`) son una precondición y una lectura de la métrica que ya escribe el código; no tienen un defecto de producción natural que las haga fallar, así que no se les hizo experimento.
