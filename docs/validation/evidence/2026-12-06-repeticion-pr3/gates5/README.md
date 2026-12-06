# Gates 5 — check-release sobre `a563c51`, una vez más (6 dic 2026)

Autorización del PO (Rafael, 6 dic 12:00, vía SC-Lead): «Sí, corre check-release una vez más sobre a563c51; si falla, se detiene».

- Comando: `./scripts/check-release.sh`, **una sola vez**, bajo el lock de Unity (`/Users/rafaallendes/sc-unity.lock`, tomado y liberado), 15:02:09Z a 15:02:42Z.
- Árbol de código: `a563c51` (`git diff --name-only a563c51 HEAD` lista solo archivos bajo `docs/validation/evidence/`; HEAD `c65133b`, árbol limpio).
- Resultado: **EXIT 0**. `IOS-EXPORT-CHECK: dev build=1455 … flags=OK`; `IOS-EXPORT-CHECK: prod build=1455 … flags=OK`; `RELEASE-CHECK: OK`.
- Contexto: esta corrida es la repetición autorizada tras el `Segmentation fault: 11` del compilador Burst en la exportación prod de `gates4/` (build 1454, mismo código). No se editó ningún script. La causa del segfault no se investigó; con el mismo código la corrida siguiente pasó, lo que es coherente con un fallo transitorio de la herramienta pero no lo demuestra.
- Los demás gates de `gates4/` (EditMode 1249/1249, PlayMode 1238/1238) siguen vigentes: el código no cambió.
