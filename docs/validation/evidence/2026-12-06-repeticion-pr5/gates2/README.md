# Puertas finales sobre `92544dc` (#161), 6 dic 2026 — NO VERDES: 1 falla en EditMode

Árbol limpio (0 archivos), `origin/main` en `3ce9276` (contenido en la rama, sin traer nada). Una corrida de cada puerta bajo el lock, en el orden del brief, sin reintentos. Las puertas que siguen a la falla corrieron igual (el guion no se detuvo); se registran, pero **la puerta de EditMode no está verde**.

| Puerta | Resultado |
|---|---|
| `./scripts/test.sh editmode` | **1260/1261, 1 falla** (`editmode-full.xml`) |
| `./scripts/test.sh playmode` | **1359/1359** (`playmode-full.xml`); `config=207da8f2c636` en 1138 líneas; única `767d11f3bc2c`: `DevPanelViewTests.PresetsSaveVisibleRecoverOnBootExportImportAndRejectReservedName` (ya presente en `main`) |
| `./scripts/check-release.sh` | OK, build **1518** (dev y prod); el export prod trae solo los módulos Core y Runtime, sin DevPanel: 0 apariciones de `ReplayDevSection` |
| `./scripts/autoqa.sh mvp` | **PASS**, 102/102 (18 PASS, 0 FAIL, 0 INCONCLUSIVE, 0 NOT_EVALUATED), nivel 1, `dirty: false`; run `20261206T200358Z-92544dc-v-25393` (`autoqa-summary.json`, `autoqa-report.md`) |

## La falla
`SquashClash.Core.Tests.Spike.SpikeRunTests.Benchmark_DiscardsWarmup`: «Expected: less than 1 But was: 2.5148». Es un benchmark de tiempo real con `FakeFactory{WarmupDelay=true}` (`SpikeRunTests.cs:24`); no usa nada de esta PR (el único cambio en Core es `UserMetrics.cs`). Durante la corrida la carga de la máquina era alta (load average ≈ 5, 71 usuarios/sesiones). Es del mismo tipo que la falla intermitente de benchmark de #121 (AGENTS §6), pero **la causa no está demostrada**. Por las reglas del brief (registrar y detenerse; sin reintentos para obtener Pass; sin editar tests de `main`) **no se repitió ni se tocó**. Rafael autorizó después (6 dic, 18:15 Chile, vía SC-Lead) **una sola** corrida nueva de EditMode sobre este head (registro en `docs/reviews/2026-11-18-po-approvals.md`). Ese reintento está **pendiente**: su resultado no consta aquí y se registrará aparte. Hasta entonces, EditMode sobre `92544dc` figura como 1260/1261, con esta falla.
