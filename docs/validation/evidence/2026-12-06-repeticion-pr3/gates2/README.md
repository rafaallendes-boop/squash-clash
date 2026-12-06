# Gates 2 — ReplayRecorder (Repetición PR 3), ronda 2, 6 dic 2026

Sobre `3785d39` (base `8ed0631`), árbol limpio, en el Mac del PO, una vez cada gate, bajo el lock de Unity.

- `scripts/test.sh editmode`: 1249/1249.
- `scripts/test.sh playmode`: 1233/1233 (1214 de #154 + 19 de `ZReplayRecorderTests`). `config=207da8f2c636` en 1008 casos; la única aparición de `767d11f3bc2c` es la de `DevPanelViewTests.PresetsSaveVisibleRecoverOnBootExportImportAndRejectReservedName`, ya presente en `main`. (a) pasa en este gate; en las corridas filtradas falló (ver `green3/README.md` y el informe).
- `scripts/check-release.sh`: OK, dev y prod, build 1448 (el jugador de producción compila con `IncludeAutopilot` excluido).
- AutoQA: no corrido (no toca timing, gesto ni contrato).
