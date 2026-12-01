# RED de «Entrena tu golpe», PR 1

Corridas del 1 dic 2026, en el Mac del PO bajo el lock de Unity, antes de implementar.
HEAD al correr: `9f63db7fed10af5fed8d0fce974814989cfdbb0b`.
SHA del árbol exacto de fuentes con los tests y el esqueleto: `14a97eb6d036c33a6ba065e291b6a86c28ae50bf`.

| Comando | Total | Pasaron | Fallaron | Omitidos | Errores CS |
|---|---:|---:|---:|---:|---:|
| `./scripts/test.sh editmode ShotDrill` | 26 | 9 | 17 | 0 | 0 |
| `./scripts/test.sh playmode ShotDrill` | 10 | 2 | 8 | 0 | 0 |

Ambos comandos terminaron con código 1 y generaron XML nuevo. Todos los fallos
son aserciones contra el esqueleto neutro. Pasaron las guardas PlayMode de
práctica DEV sin tanda y del menú de producción. Los XML conservan sus
recuentos y aserciones. En los logs se quitaron rutas personales y datos
locales del editor. Los logs de consola originales estaban vacíos.
