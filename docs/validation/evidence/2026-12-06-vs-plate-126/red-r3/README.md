# RED — vuelta 3 de #126 (6 dic 2026)

Base: `1dca4e9`, solo cambios a `ZVsPlateTests.cs` (tests de esta PR; ningún test de `main` tocado). Sin código de producción cambiado. Corrida filtrada `scripts/test.sh playmode ZVsPlateTests`, bajo el lock de Unity. XML: `playmode-ZVsPlateTests-red-r3.xml`. Total 20, 17 pasan, **3 fallan por aserción**.

| Test | Resultado | Lectura |
|---|---|---|
| `C7b_TouchAfterTheAgeReachedTheTotal_LogsTimeoutAndNeverTapped(true)` (nuevo, hallazgo 10; reloj de prueba a 1,5 s de edad, toque real del `Touchscreen` antes de cualquier refresco) | **FALLA** | «exactly one shown and one closing line, with the right reason»: se registra `tapped` en vez de `timeout`. |
| `C7b_…(false)` (nuevo; callback de la capa) | **FALLA** | Igual: `tapped` en vez de `timeout`. |
| `C7c_TouchJustBeforeTheTotal_StillLogsTapped` (nuevo, control del borde: 1,4 s) | pasa | Guarda: justo antes del total sigue siendo `tapped`. |
| `C4b_SwallowingLayerCoversOnlyTheTouchThatClosedThePlate` (nuevo, hallazgo 11) | **FALLA** | «the swallowing layer has its own small width, not the whole top area — Expected: in range (1,96) But was: 0.0f»: la capa que traga el toque no tiene caja propia, ocupa toda el área superior. |
| Los otros 17 (C1–C7 existentes) | pasan | Sin regresión. |
