# RED del reloj visual del saludo (RAL-191), PR #139

Corrida del 3 dic 2026, en el Mac del PO bajo el lock de Unity, antes de cambiar el runtime. Responde al bloqueo de la revisión cruzada de Codex sobre §4.3 (a).
HEAD al correr: `620b384795ff7d69ba804620d56c962dbce2e116` (runtime sin cambios).
SHA del árbol exacto de fuentes (HEAD más el test nuevo y su `.meta`): `0a2dc06afb6fb7a8c0475b3f320961b68f0074f8`.

| Comando | Total | Pasaron | Fallaron | Omitidos | Errores CS |
|---|---:|---:|---:|---:|---:|
| `./scripts/test.sh playmode ZGreetingVisualClock` | 1 | 0 | 1 | 0 | 0 |

Se corrió una vez. Terminó con código 1 y generó XML nuevo.

## RED por aserción

`ZGreetingVisualClockTests.LongFrames_FinishTheGreetingInRealTime` usa cuadros reales de Unity de unos 100 ms y el `LateUpdate` de producción (`CharacterView` y `RacketGreetingPose` encendidos); no llama a `Apply` a mano.

Falla en la aserción final: tras 1,250582 s de presentación real en 11 cuadros, `RacketWeight` de la figura 0 es 1 y se esperaba 0. Las premisas anteriores pasan (partido terminado, ambos cuerpos esperando, saludo empezado, tiempo real cumplido y cuadros efectivamente largos).

Causa: `RacketGreetingPose.LateUpdate` recorta cada delta a 50 ms.

## Saneado

Los `.log` no se versionan (AGENTS §3). En el XML se sustituyeron las rutas privadas por `REPO/` y `HOME/`, y el nombre de compañía de la ruta de datos de Unity por `COMPANY`. No trae identificadores del teléfono.
