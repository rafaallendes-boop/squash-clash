# Gates 4 — ReplayRecorder (Repetición PR 3), ronda 4, 6 dic 2026

Sobre `a563c51` (base `8ed0631`), árbol limpio, en el Mac del PO, una vez cada gate, bajo el lock de Unity.

- `scripts/test.sh editmode`: **1249/1249**.
- `scripts/test.sh playmode`: **1238/1238** (1214 de #154 + 24 de `ZReplayRecorderTests`). `config=207da8f2c636` en 1013 casos; la única aparición de `767d11f3bc2c` es la de `DevPanelViewTests.PresetsSaveVisibleRecoverOnBootExportImportAndRejectReservedName`, ya presente en `main`. (a) pasa en este gate.
- `scripts/check-release.sh`: **FALLÓ, EXIT 1; no es verde.** El perfil dev compiló y su exportación pasó (`IOS-EXPORT-CHECK: dev build=1454 … flags=OK`). La exportación del perfil prod terminó con `Segmentation fault: 11` del proceso de Unity, con la pila dentro de `Burst.Compiler.IL.Server.CompilerServer:CompileMethodGroup` (compilador Burst, «Burst Child Domain»). No llegó a `RELEASE-CHECK: prod` ni a `RELEASE-CHECK: OK`. Parece un fallo de la herramienta/entorno y no del código (el mismo código con el mismo perfil prod dio OK en la ronda 3, build 1451, y el diff de esta ronda es solo `OnContact` y tests), pero eso es una hipótesis: no está demostrado. **No se reintentó**, por la regla de AGENTS de registrar y detenerse sin reintentar para obtener Pass. Pendiente de decisión de SC-PM sobre si se vuelve a correr.
- AutoQA: no corrido (no toca timing, gesto ni contrato).
