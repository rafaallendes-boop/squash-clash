# Puertas finales sobre el merge de `origin/main` (#126 en `0453ca3`), 6 dic 2026

Merge `18e7427` (merge commit, sin rebase ni force) sobre `a469af4`. Un solo conflicto, el esperado, en `docs/reviews/2026-11-18-po-approvals.md` (ambos añaden al final): se conservaron las tres entradas completas (dos de main y la de SC-Lead) sin editar su texto; comprobé por script que ninguna línea de ninguno de los dos lados se perdió. El merge no toca archivos de la repetición, `BallView`, `PlaceholderPlayers`, `RivalServeRitualView`, `DevPanel/` ni `scripts/` (`git diff a469af4 HEAD --name-only`).

Cada puerta se corrió **una vez**, bajo el lock de Unity (`until mkdir`, soltado al terminar), sin reintentos. Cero errores CS en los logs. AutoQA no corre.

| Puerta | Resultado |
|---|---|
| `./scripts/test.sh editmode` | **1253/1253**, 0 fallos, 0 omitidos |
| `./scripts/test.sh playmode` | **1301/1301**, 0 fallos, 0 omitidos |
| `./scripts/check-release.sh` | **OK**, build 1505; dev = Core, DevPanel, Runtime; prod = Core, Runtime |

Dentro del PlayMode completo: `ZRivalServeRitualTests` 10/10 (no se habían corrido desde el cambio de `Suppressed`), `ZReplayPlayerTests` 23/23 y `ZReplayDevTriggerTests` 3/3.

## Hashes de §5 (sin cambios)
- Defaults `207da8f2c636`: `config=207da8f2c636` en 1080 líneas de arranque del log de PlayMode; una línea trae `767d11f3bc2c` (la aparición que AGENTS §6 atribuye a `DevPanelViewTests`; el log no nombra el test y no lo verifiqué).
- SimulationKey `166a96e319c7` y RallyParams `249979628e7c`: aparecen en casos de EditMode que pasan (2 y 5 casos; `editmode-results.xml`), ninguno con otro resultado que Passed.
- Esta PR no toca `RallyParams`, presets, física ni `DefaultPreset.json`.

## El disparo DEV no está en prod
`grep -rl ReplayDevSection` sobre los exports de esta corrida: **`Builds/iOS-dev` 7 archivos, `Builds/iOS-prod` 0**. `ReplayPlayer` viaja en ambos, inerte en prod. check-release exige que prod no traiga más módulos que Core y Runtime y dio OK.

## Reemplazo de cifras
Estas cifras reemplazan a las de `9524fa8` (EditMode 1249, PlayMode 1256, build 1467), que valían solo para ese código. Los .xml y las salidas de las puertas están en esta carpeta; no se versiona ningún `.log`.
