# Gates — ReplayRecorder (Repetición PR 3), 6 dic 2026

Sobre `ef48bd3` (base `8ed0631`), árbol limpio, en el Mac del PO, una vez cada gate, bajo el lock de Unity (`~/sc-unity.lock`).

- `scripts/test.sh editmode`: 1249/1249 (sin tests nuevos de EditMode; el Core no cambió).
- `scripts/test.sh playmode`: 1227/1227 (1214 de #154 + 13 de `ZReplayRecorderTests`). `config=207da8f2c636` en 1002 casos; la única aparición de `767d11f3bc2c` es la de `DevPanelViewTests.PresetsSaveVisibleRecoverOnBootExportImportAndRejectReservedName`, ya presente en `main`. Los 13 tests nuevos pasan, incluido (a).
- `scripts/check-release.sh`: OK, dev y prod, build 1445.
- AutoQA: no corrido (no toca timing, gesto ni contrato).
- Los XML completos quedan en `Logs/evidence/2026-12-06-repeticion-pr3/gates/` del worktree (ignorado); aquí solo las salidas de `test.sh`.
