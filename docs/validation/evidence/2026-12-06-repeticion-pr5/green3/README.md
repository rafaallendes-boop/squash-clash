# GREEN 3 — layout del botón (decisión de SC-Lead, 6 dic 16:15), sobre `5fc7f13` + implementación

Corridas focalizadas, una de cada una, bajo el lock. **No se corrieron los gates completos** (el brief pide esperar).
- PlayMode `ZReplayButtonTests`: **48/48**, a la primera (`playmode-ZReplayButton-green3.xml`): los 31 de antes y los 17 que estaban en rojo (`TheCard_IsTheOneOfMain_…` ×8, `ThePill_IsInAFreeStrip_…` ×8 y el ajuste de `Button_IsShown_…`).
- **Los 52 casos de la tarjeta compacta con la píldora visible** (`playmode-CompactCard-with-pill-forced.xml`): copia temporal de `ZCompactResultCardTests` (clase `ZTmpCompactWithPillTests`, borrada después, **no es una puerta**) que, tras abrir el resultado con Demo, fuerza `match-result-replay-row` visible y comprueba que se ve; los criterios (a), (b1–b3), (c), (d), (e) y (f) son los de `main`, sin cambios. **52/52**. Antes, con la fila dentro de la tarjeta, la misma copia daba 32/52 (`measure/`).
Los tests de `main` no se editaron ni sus umbrales.
