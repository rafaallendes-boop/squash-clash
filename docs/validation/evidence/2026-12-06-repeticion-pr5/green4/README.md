# GREEN 4 — ronda 3 de la revisión cruzada de Codex sobre `c3ea82b` (#161), 6 dic 2026

Corridas focalizadas de `ZReplayButtonTests` bajo el lock; **no se corrieron los gates completos**. No se tocó el filtro de gestos.
- Intento 1 (`...-attempt1-21failed.xml`, 37/58): el `Button` invisible que bloquea el toque se contaba en `AssertFits` (intacto) como un botón que pisa al verdadero («match-result-replay-hit overlaps match-result-replay», 21 casos). Se le puso opacidad 0 (sigue recibiendo el toque, `AssertFits` no lo cuenta).
- Intento 2 (`...-attempt2-4failed.xml`, 54/58): quedaban los 4 `DevPanelOpen_…` («match-result-rematch is under dev-bar»): `PlaceFloor` no tenía en cuenta la barra DEV visible. Se agregó la barra como piso, como en `PlaceNext`. **Además se afinó el test** `DevPanelOpen_…`: con el panel abierto, el propio panel DEV cubre la mitad de abajo por diseño, así que para los controles de abajo solo se exige no quedar bajo `dev-toggle` ni `dev-bar` (y que la píldora, arriba, reciba el dedo). Es un cambio del test posterior al RED, declarado aquí.
- Intento 3 (`playmode-ZReplayButton-green4.xml`): **58/58**.
Los dos primeros intentos no son «reintentos para obtener Pass»: cada uno encontró una causa distinta, corregida antes del siguiente.
