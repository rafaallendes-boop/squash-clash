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
