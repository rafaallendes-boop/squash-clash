# GREEN de «Entrena tu golpe», PR 2

Corridas del 4 dic 2026 en el Mac del PO, bajo el lock de Unity. HEAD `34f8a14ced2d24f66af7ab9a9575682f06a660cd`. SHA del árbol `6ec46a7a9f3708890eb4bd65d9e204e2a9027ddc`.

| Comando | Total | Pasaron | Fallaron | Omitidos | Errores CS |
|---|---:|---:|---:|---:|---:|
| `./scripts/test.sh playmode ShotDrillMenu` | 51 | 51 | 0 | 0 | 0 |
| `./scripts/test.sh playmode Guard_ProdMenu` | 1 | 1 | 0 | 0 | 0 |
| `./scripts/test.sh editmode` | 1170 | 1170 | 0 | 0 | 0 |
| `./scripts/test.sh playmode` | 1060 | 1060 | 0 | 0 | 0 |
| `./scripts/check-release.sh` | OK (dev y prod, build 1329) | | | | |
| `./scripts/autoqa.sh mvp` | PASS, 102/102, nivel de escalación 1 | | | | |

Cada comando salió con código 0 y generó XML nuevo. Las dos corridas filtradas se hicieron antes del commit final de la tolerancia (`34f8a14`) solo en el sentido de que el cambio ya estaba aplicado en el árbol de trabajo; las cuatro puertas completas corrieron sobre el head final. La vuelta DEV de `Menu_EntryFitsUnderJugar` corrió y pasó (nunca había corrido porque prod fallaba antes).

Los XML se conservan con las rutas privadas reemplazadas por `<local>`; se excluyeron los `.log`. Se verificó la ausencia de rutas privadas e identificadores del iPhone.
