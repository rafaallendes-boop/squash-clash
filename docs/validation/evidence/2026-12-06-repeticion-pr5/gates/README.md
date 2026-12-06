# Puertas — Repetición PR 5, 6 dic 2026

Sobre `2c417d5` (árbol limpio; lo posterior es solo documentación). Una vez cada una, bajo el lock de Unity, scripts oficiales sin modificar, sin reintentos.

| Puerta | Resultado | Evidencia |
|---|---|---|
| `./scripts/test.sh editmode` | **1257/1257** passed (1253 + 4 nuevos), 0 failed, 0 skipped | `editmode-full.xml` |
| `./scripts/test.sh playmode` | **1331/1331** passed (1301 + 30 nuevos), 0 failed, 0 skipped | `playmode-full.xml` |
| `./scripts/check-release.sh` | **RELEASE-CHECK: OK**, dev y prod, build **1510** (prod = módulos Core + Runtime; dev = Core + DevPanel + Runtime) | salida abajo |
| AutoQA | no corrido: no toca timing, gesto ni contrato | |

Hashes: `config=207da8f2c636` en 1110 líneas del log de PlayMode; la única aparición de `767d11f3bc2c` es la del test existente `DevPanelViewTests` (como en #144–#159). Las pruebas de EditMode que fijan SimulationKey `166a96e319c7` y RallyParams `249979628e7c` pasan. 0 errores CS en los dos logs. La prueba (a) de la PR 3 (`ZReplayRecorderTests`, aislamiento) no se tocó y pasó en la corrida completa.

```
RELEASE-CHECK: dev modules=g_SquashClash_Core_CodeGenModule,g_SquashClash_DevPanel_CodeGenModule,g_SquashClash_Runtime_CodeGenModule
IOS-EXPORT-CHECK: dev build=1510 icon=1024 launch=1290x2796 flags=OK
RELEASE-CHECK: prod modules=g_SquashClash_Core_CodeGenModule,g_SquashClash_Runtime_CodeGenModule
IOS-EXPORT-CHECK: prod build=1510 icon=1024 launch=1290x2796 flags=OK
RELEASE-CHECK: OK
```
Los XML traen rutas absolutas `/Users/...`.
