# GREEN — vuelta 2 de #126 (6 dic 2026)

`scripts/test.sh playmode ZVsPlateTests` bajo el lock de Unity: **16/16**, 0 fallos, 0 omitidos (RED de la vuelta: 13/16, ver `../red-r2/`). XML: `playmode-ZVsPlateTests-green-r2.xml`.

Cambios de producción: `RallyHud.VsPlate.cs` (cierre `phase` desde `Host.Launched` y `PointEnded`; `CloseVsPlateByTouch` con la capa vacía que toma el toque 0,5 s o hasta que el panel lo entrega), `RallyHud.cs` (suscripciones), `GesturePreview.cs` (`OverUi` llama al cierre desde el camino del filtro). Una primera corrida GREEN dio 15/16: C3c usaba `FrontWallPoint()` (que exige la capa bajo el dedo) con la placa ya cerrada; se calcula ahora con la placa visible, antes del salto de fase. Ajuste del test de la PR, sin tocar el oráculo.
