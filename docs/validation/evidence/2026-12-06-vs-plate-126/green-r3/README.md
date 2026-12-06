# GREEN — vuelta 3 de #126 (6 dic 2026)

`scripts/test.sh playmode ZVsPlateTests` bajo el lock de Unity: **20/20**, 0 fallos, 0 omitidos (RED de la vuelta: 17/20, ver `../red-r3/`). XML: `playmode-ZVsPlateTests-green-r3.xml`.

Cambios de producción: `RallyHud.VsPlate.cs` (`TouchReason()`: el cierre por toque, tanto el callback de la capa como `CloseVsPlateByTouch`, evalúa la edad con `VsPlate.Now()` y registra `timeout` si ya alcanzó el total, `tapped` si no; la capa que traga el toque pasa a ser una caja de 64 px alrededor del punto que cerró la placa y se restablece al terminar y al mostrar una placa nueva) y `GesturePreview.cs` (`OverUi` pasa el punto del panel a `CloseVsPlateByTouch`). Primera corrida GREEN, sin ajustes de tests.
