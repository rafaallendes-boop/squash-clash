# RED 4 — ronda 3 de la revisión cruzada de Codex sobre `c3ea82b` (#161), 6 dic 2026

Tests nuevos o endurecidos de esta PR, escritos antes de corregir. Una corrida completa de `ZReplayButtonTests` bajo el lock: total=58, passed=45, failed=13 (`playmode-ZReplayButton-red4.xml`). La primera vez no compiló (dos errores de mi test: `using` de `TouchPhaseKind` y un `string where=phone`); se corrigió y es la segunda corrida la que vale.

| Hallazgo | Test | Resultado |
|---|---|---|
| 1 (media) toque sobre la píldora | `AFingerOnThePill_NeverStartsAGesture_OnTheLabelTheBackgroundOrTheButton` (Touchscreen, adaptador y picking reales; rótulo, rótulo del punto, fondo, borde y botón; control positivo en un punto libre de la cancha) | **falla por aserción**: «label: no sample reaches the gesture: Expected 0 But was 2». Defecto real: el rótulo cae en el contenedor, que el filtro `OverUi` no reconoce |
| 2 (baja) panel DEV abierto | `DevPanelOpen_ThePillTheCardAndTheLayer_FitAndAreClearOfTheDevControls` ×4 | **fallan por aserción** (4): «match-result-menu overlaps match-result-replay» (`AssertFits`). Defecto real: con el panel abierto el `dev-toggle` sube a la parte alta y `PlaceFloor` lo toma como piso, así que levanta la tarjeta casi hasta arriba y pisa la píldora |
| 2 (baja) «Pausa»→«Reanudar» | `PauseAndResume_LeaveTheResultAsItWas` | pasa (no hay defecto; queda el test) |
| 2 (baja) cabecera que cambia de alto | `AHeaderThatGrows_WithTheResultOrTheReplayOpen_…` ×4 | pasan (no hay defecto; el anclaje sigue a la cabecera; queda el test) |
| 3 (baja) controles implícitos | `TheCard_IsTheOneOfMain_…` ×8 endurecido (árbol de `main` por nombre y orden; la píldora sigue oculta en la segunda lectura) y `ThePill_IsInAFreeStrip_…` ×8 (peso de la raqueta ≈ 1 y saludo terminado; cada lectura del saludo parte de un dibujo nuevo de `CharacterView`, sin acumular pose) | pasan en esta corrida, salvo el primero de ellos: mi comparación incluía la propia tarjeta en la lista de nombres y falló 8 veces **por un error del test**, no del producto; corregido (`playmode-TheCard-red4-test-fixed.xml`, 8/8). Son endurecimiento, no corrección de producción |
Los 45 que pasan son los 48 de antes (todos pasan) menos los 8 de `TheCard_…` que fallaron por el error del test, más los 5 nuevos que pasan (`PauseAndResume` y 4 de la cabecera). Ningún test de `main` se tocó.
