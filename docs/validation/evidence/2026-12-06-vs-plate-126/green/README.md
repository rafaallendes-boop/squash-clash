# GREEN — vuelta 1 de #126 (6 dic 2026)

`playmode-ZVsPlateTests-green.xml`: `ZVsPlateTests` completo, **14/14 pasan** (0 fallos), corrida filtrada bajo el lock sobre el código del arreglo de C3.

Cambio de producción (hallazgo 2, C3): `RallyHud.VsPlateBlocksTouch` (`RallyHud.VsPlate.cs`) es verdadero solo mientras la placa está visible **y** la fase actual es `RivalReception`; `GesturePreview.OverUi` cuenta `vs-plate-layer` como bloqueante solo si esa propiedad es verdadera. Una placa que quedó un cuadro tarde (HUD antes que el director) ya no se traga el primer toque de `HumanReception`; el cierre de la placa (línea `phase`) sigue haciéndolo el HUD en su `Refresh`. Sin cambios en timing, física, reloj, presets ni hashes.

El RED de `C3c` (`red/playmode-ZVsPlateTests-red.xml`) pasó a verde sin tocar el test. C2 y C4 pasaban ya en RED (código correcto; los controles positivos y de mutación constan en `red/README.md`).
