# RED — vuelta 1 de #126 (6 dic 2026)

Base: `08dbbe9` (merge de `origin/main` `4a02ec2` en `92a1c13`) + solo cambios a `ZVsPlateTests.cs`. Sin código de producción cambiado. Corridas filtradas, bajo el lock de Unity, `scripts/test.sh playmode`.

## `playmode-ZVsPlateTests-red.xml` — `ZVsPlateTests` completo: 14 casos, 13 pasan, 1 falla

| Test | Resultado | Lectura |
|---|---|---|
| `C3c_HudRunsBeforeDirector_FirstTouchOfHumanReceptionOpensTheGesture` (nuevo) | **FALLA por aserción** | «the first touch of HumanReception is not filtered by a plate whose phase is over — Expected: <empty> But was: < (Began, suppressed-ui-or-contact) >». Con el HUD antes que el director, la placa sigue visible el cuadro en que empieza `HumanReception` (la precondición `VsPlateVisible` se cumple) y `OverUi` se traga el primer toque. RED válido: hallazgo 2 de Codex confirmado. |
| `C2_AddsNoTime_SameFirstLaunch…` (reforzado) | pasa | El código estaba bien; el test antes no lo demostraba. Ahora compara en el evento `Host.Launched`: id, paso, posición y velocidad de la pelota y tiempo desde «Jugar», del primer lanzamiento y de todos los de los tres puntos, más el paso/tiempo final y el `PointResult` completo (con `TinTouched`). **Controles positivos dentro del mismo test**, todos pasan: un paso de retraso tras «Jugar» cambia los tiempos de lanzamiento y el final; otra semilla y sigma cambian la traza; `Format` distingue `TinTouched`. |
| `C4_TapSuppressesGesture_…` (reforzado) | pasa | Toque real del `Touchscreen` (sin `PointerDownEvent` sintético): el toque cierra la placa con la línea `tapped`; el dedo original queda filtrado (Began, Moved, Moved, Ended, todos `suppressed-ui-or-contact`) y no abre gesto; el **siguiente** dedo, en un punto de la pared frontal que la placa cubría, llega por `SampleReceived` y `GesturePreview.Active` es verdadero. El panel entrega el toque real tras unos cuadros (el test espera hasta 10). |

## Controles de mutación de C4 (código de producción cambiado a mano y restaurado; nunca se commitea)
- `mutation-M1-no-tap-callback-C4.xml`: sin el `RegisterCallback<PointerDownEvent>` de la placa → C4 **falla**: «the touch itself closed the plate (waited 10 frames)».
- `mutation-M2-no-OverUi-plate-C4.xml`: sin `vs-plate-layer` en `GesturePreview.OverUi` → C4 **falla**: «no sample of that finger opens a gesture or an attempt — But was: < Began, Moved, Moved, Ended >».

Hallazgo de método: el centro de la tarjeta de la placa cae fuera de la pared frontal, así que M24 lo rechaza (`Rejected`) aunque nada lo filtre; por eso el gesto «de verdad» se abre en un punto de la pared frontal, verificado antes con el `Pick` del panel como cubierto por la capa.
