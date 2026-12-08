# SP-57 — comprobación de fugas de (f)

Experimento, no regresión. Base: head `ea497267a78874227bdf95b113f759ea46caa1ca`. En `Runtime/Shot/ShotDrillMode.cs` (`catch` de `LaunchServe`, que devuelve a neutro los tres valores pendientes del controlador) se quitó **una** línea por corrida, sin commitear, y se corrió solo la prueba de rechazo: `./scripts/test.sh playmode Rejection_OnTheFirstBall` (2 casos: rechazo del host y excepción de `BuildServe`). Después de cada corrida el archivo se restauró con `git checkout`; el árbol volvió al head. 8 dic 2026, 20:24–20:25 Chile, con el lock.

| Línea quitada | RESULT | Aserción que falló | XML |
|---|---|---|---|
| `controller.SetNextReceptionBody(null);` | total=2 passed=1 failed=1 | `body path leaked at step 0` (`ZServeDrillTests.cs:517`) | `leak1-without-SetNextReceptionBody-playmode-Rejection_OnTheFirstBall-results.xml` |
| `controller.SetNextReceptionServe(false);` | total=2 passed=1 failed=1 | `serve mark leaked`, esperaba `False` y fue `True` (`ZServeDrillTests.cs:507`) | `leak2-without-SetNextReceptionServe-playmode-Rejection_OnTheFirstBall-results.xml` |
| `controller.SetNextServeReceptionEarlyMs(0);` | total=2 passed=1 failed=1 | `margin leaked`, esperaba `0` y fue `25.0` (`ZServeDrillTests.cs:509`) | `leak3-without-SetNextServeReceptionEarlyMs-playmode-Rejection_OnTheFirstBall-results.xml` |

En las tres corridas falla `Rejection_OnTheFirstBall_LeavesNothingForTheNextLaunch(False)` (el rechazo del host ocurre después de poner los tres valores) y pasa el caso `(True)`: con `BuildServe` lanzando, la excepción sale antes de poner ningún valor, así que ahí no hay nada que fugar. Cada fuga la detecta la aserción de su propio valor.

Nota de método: la primera corrida de la fuga 1 se interrumpió por un error de mi script de shell (patrón de zsh al nombrar el XML) antes de copiar el XML; el archivo quedó modificado y lo restauré con `git checkout` antes de repetir las tres corridas con un script de bash. El XML de la fuga 1 que se guarda es el de la repetición (mismo resultado).
