# RED 2 — ronda 1 de la revisión cruzada de Codex sobre `8e1524d` (#161), 6 dic 2026

Hallazgos 1–4 del brief de cambios (el 5 es solo de AGENTS). Tests nuevos, escritos antes de corregir; una corrida de cada una bajo el lock. Esqueleto de EditMode: `UserMetrics.BeginReplay`, `ReplaySlowUsed` y `EndReplay` compilan y no hacen nada (`Replay(...)` sigue como estaba).

## EditMode — `UserMetricsReplayTests` (4 nuevos; los 4 viejos pasan)
`./scripts/test.sh editmode UserMetricsReplayTests` → total=8 passed=4 failed=4. XML: `editmode-UserMetricsReplay-red2.xml`. Los 4 nuevos fallan por aserción («one line per replay…: Expected 1 But was 0»; «Expected is Boolean[2]…»).
La primera corrida de estos tests tenía uno que fallaba por excepción (`Single()` sobre una secuencia vacía): se cambió para que asertara el conteo antes y se corrió de nuevo; esta es la corrida válida.

## PlayMode — `ZReplayButtonTests` (4 tests: 3 nuevos o reforzados que fallan, 1 que pasa)
`./scripts/test.sh playmode "<los 4 nombres>"` → total=4 passed=1 failed=3. XML: `playmode-ZReplayButton-red2.xml`.
| Hallazgo | Test | Resultado |
|---|---|---|
| 1 (alta) ID del partido de origen | `ARematchUnderTheReplay_…` (reforzado) | **falla por aserción**: «the line points at the previous match-end»: la línea lleva el ID del `match-start` nuevo |
| 2 Demo con la repetición abierta | `DemoSwitchedOnUnderAnOpenReplay_CutsIt_GivesTheCardBack_AndWritesOneLine` (nuevo) | **falla por aserción**: «the Demo cuts the replay that is open: Expected False But was True» |
| 4 cierre ordenado | `AnOrderlyClose_WithAnOpenReplay_WritesItsLine_BeforeTheSessionEnd` (nuevo) | **falla por aserción**: «the replay that was open leaves its line: Expected 1 But was 0» |
| 3 jingle | `TheEndJingle_DoesNotSoundAgain_ButTheContactsDo` (reforzado: jingle del último punto pedido, y `AudioScape` avanzado antes, durante y después) | **pasa sin RED**: el código ya era correcto; era un test débil. Es endurecimiento (como los de la PR 4), no una corrección de producción |
