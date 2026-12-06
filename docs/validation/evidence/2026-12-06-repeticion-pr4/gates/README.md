# Puertas — Repetición PR 4, 6 dic 2026

Una corrida de cada puerta oficial, bajo el lock de Unity, sobre `9524fa8` (el código de la PR; lo posterior es solo documentación). Resultado completo en los `.out` de esta carpeta.

| Puerta | Resultado |
|---|---|
| `./scripts/test.sh editmode` | 1249/1249 (sin tests nuevos de EditMode: el cambio es de vista) |
| `./scripts/test.sh playmode` | 1256/1256 (1238 de main más 18 nuevos: `ZReplayPlayerTests` 16 y `ZReplayDevTriggerTests` 2) |
| `./scripts/check-release.sh` | OK, build 1467; módulos dev = Core, DevPanel, Runtime; módulos prod = Core, Runtime |
| AutoQA | no corrido (no toca timing, gesto ni contrato) |

0 errores CS. `config=207da8f2c636` en 1031 líneas de arranque; una sola línea trae `767d11f3bc2c`, igual de `767d11f3bc2c`, igual que en #152 y #154, donde AGENTS §6 la atribuye a `DevPanelViewTests`; el log no nombra el test y no se verificó aquí (`playmode-config-hashes.txt`). La cifra base de PlayMode, 1238, es la de las puertas de #158 (`2026-12-06-repeticion-pr3/gates4`).
`dev-trigger-absent-in-prod.txt`: el export dev nombra `ReplayDevSection` en 7 archivos de IL2CPP y el de prod en 0.

La rama partió de `efdb36e`; `origin/main` avanzó después con 7 commits de solo documentación (AGENTS.md, `docs/reviews/…`). No se incorporaron: no tocan nada de lo que esta PR cambia.
