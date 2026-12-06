# Gates 3 — ReplayRecorder (Repetición PR 3), ronda 3, 6 dic 2026

Sobre `c89b75f` (base `8ed0631`), árbol limpio, en el Mac del PO, una vez cada gate, bajo el lock de Unity.

- `scripts/test.sh editmode`: 1249/1249.
- `scripts/test.sh playmode`: 1237/1237 (1214 de #154 + 23 de `ZReplayRecorderTests`). `config=207da8f2c636` en 1012 casos; la única aparición de `767d11f3bc2c` es la de `DevPanelViewTests.PresetsSaveVisibleRecoverOnBootExportImportAndRejectReservedName`, ya presente en `main`. (a) pasa en este gate.
- `scripts/check-release.sh`: OK, dev y prod, build 1451.
- AutoQA: no corrido (no toca timing, gesto ni contrato).
