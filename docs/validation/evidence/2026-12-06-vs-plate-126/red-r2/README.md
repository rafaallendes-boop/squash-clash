# RED — vuelta 2 de #126 (6 dic 2026)

Base: `159825d`, solo cambios a `ZVsPlateTests.cs` (tests de esta PR; ningún test de `main` tocado). Sin código de producción cambiado. Corrida filtrada `scripts/test.sh playmode ZVsPlateTests`, bajo el lock de Unity. XML: `playmode-ZVsPlateTests-red-r2.xml`. Total 16, 13 pasan, **3 fallan por aserción**.

| Test | Resultado | Lectura |
|---|---|---|
| `C3c_HudRunsBeforeDirector_…` (precondición cambiada: la placa ya cerrada, motivo `phase`, en el cuadro en que empieza `HumanReception`) | **FALLA** | «with the HUD first, the plate is already closed in the frame the phase changed — Expected: False But was: True». |
| `C3d_PlateHidden_InTheFrameHumanReceptionStarts_InBothOrders_ReasonIsPhase(True)` (nuevo, HUD→director) | **FALLA** | «hidden in that very frame (hudFirst=True) — Expected: False But was: True». |
| `C3d_…(False)` (nuevo, director→HUD) | pasa | Guarda del orden que ya funcionaba. |
| `C4_TapSuppressesGesture_…` (reforzado: sin esperar cuadros) | **FALLA** | «the Began closed the plate in its own frame — Expected: False But was: True». Antes el test toleraba hasta 10 cuadros. |
| `C2_…` (reforzado: partido completo hasta `MatchScore.Finished`) | pasa | El código ya cumplía; ahora el test lo demuestra con el partido entero. Controles positivos (todos pasan): un «Jugar» un paso más tarde cambia el primer lanzamiento (hora absoluta desde el inicio); un paso de retraso tras «Jugar» cambia lanzamientos y final; otra semilla y sigma cambian la traza; `Format` distingue `TinTouched`. **No apareció ninguna diferencia causada por el reloj de producción.** |

La parte de C4 que verifica que el toque no se cae a lo que hay bajo la capa («la capa lo sigue tomando hasta que el panel lo entrega») no se alcanzó en este RED porque la aserción anterior ya falló.
