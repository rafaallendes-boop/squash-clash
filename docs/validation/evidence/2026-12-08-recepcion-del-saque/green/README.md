# SP-57 — GREEN

Head: `ea497267a78874227bdf95b113f759ea46caa1ca` («feat: SP-57 P10 try/catch in StartDrill…»). Diff contra el head de RED-2 (`2f9033181994e0cf039d088588b0140dbff0f72f`): solo el `try`/`catch` de `StartDrill` en `Runtime/Menu/FirstRunFlow.cs` (los commits entre los dos son solo la evidencia de RED-2). Árbol limpio (solo esta evidencia sin versionar). Unity con el lock, 8 dic 2026 (20:21–20:24 Chile). XML copiado justo después de cada corrida; no se guardan `.log`. Sin repeticiones: una corrida por filtro.

| Corrida | RESULT | XML |
|---|---|---|
| `./scripts/test.sh playmode StartFailure` | total=13 passed=13 failed=0 skipped=0 | `playmode-StartFailure-results.xml` |
| `./scripts/test.sh playmode ServeDrill` | total=35 passed=35 failed=0 skipped=0 | `playmode-ServeDrill-results.xml` |
| `./scripts/test.sh editmode ServeDrill` | total=13 passed=13 failed=0 skipped=0 | `editmode-ServeDrill-results.xml` |
| `./scripts/test.sh editmode ShotDrill` | total=33 passed=33 failed=0 skipped=0 | `editmode-ShotDrill-results.xml` |
| `./scripts/test.sh playmode ShotDrill` | total=86 passed=86 failed=0 skipped=0 | `playmode-ShotDrill-results.xml` |
| `./scripts/test.sh playmode DrillRecords` | total=22 passed=22 failed=0 skipped=0 | `playmode-DrillRecords-results.xml` |

Los atributos `skipped` e `inconclusive` de los seis XML son 0. Los 13 casos de P10 que fallaban en RED-2 en la aserción «P10 screen» (Drive, Volea y Recepción; «Empezar» y «Repetir») pasan ahora. **No** son las puertas finales: EditMode y PlayMode completos, check-release y AutoQA los corre SC-PM.

## Ronda de correcciones r1 (Codex sobre `dd1ed74`)

Head: `1a5071014186c74885cfba4988960e94a8310db3` («test: SP-57 r1…»). Solo cambió `ZServeDrillTests.cs` (el código de producción es el de `ea49726`), así que se repitieron una sola vez los dos filtros afectados y sus XML reemplazan a los anteriores en esta carpeta (los de `ea49726` siguen en el historial de git); los otros cuatro XML siguen siendo los de `ea49726`. 8 dic 2026, 20:38–20:39 Chile, con el lock.

| Corrida | RESULT | XML |
|---|---|---|
| `./scripts/test.sh playmode ServeDrill` | total=40 passed=40 failed=0 skipped=0 | `playmode-ServeDrill-results.xml` |
| `./scripts/test.sh playmode StartFailure` | total=13 passed=13 failed=0 skipped=0 | `playmode-StartFailure-results.xml` |

`playmode ServeDrill` pasa de 35 a 40 casos: `Records_ARepeatWithFewerPerfectsKeepsTheRecord`, `Records_TheSwitchOffWritesNothing_InAServeRun` y `Records_ACutServeRunCreatesNoKey` (exit, rally, foreign-launch). Antes de esta corrida, la misma suite dio 40/40 una vez sobre el árbol sin commitear (primer chequeo de compilación; no se repitió nada para obtener Pass).

## Ronda de correcciones r2 (Codex sobre `a96e083`)

Head del test: `1e4908a6b54adb398e6e1d035366448d60d2ff29`. Cambio único: la prueba de recuperación `Rejection_InAnAdvance_ThrowsAndTheRecipeComesBack` comprueba «Tanda cortada», el contador oculto y «Salir» visible en los dos puntos de §4 (f), paso 5: justo tras la excepción (sin ceder cuadros antes de capturar `LaunchId` y contadores, y verificando que no cambiaron) y al producirse el lanzamiento neutral. Las lecturas salen de los estilos que fija `flow.Refresh()`. El código de producción es el de `ea49726`. Una sola corrida, con el lock, 8 dic 2026, 20:46–20:47 Chile; se hizo sobre el árbol con ese test, que se commiteó justo después sin cambios (el XML reemplaza al de la ronda r1).

| Corrida | RESULT | XML |
|---|---|---|
| `./scripts/test.sh playmode ServeDrill` | total=40 passed=40 failed=0 skipped=0 | `playmode-ServeDrill-results.xml` |

`playmode StartFailure` no se corrió de nuevo: el filtro no cambió de archivo ni de código (su XML sigue siendo el de r1, 13/13).
