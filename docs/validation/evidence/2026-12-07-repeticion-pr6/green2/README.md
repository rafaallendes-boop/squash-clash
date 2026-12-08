# GREEN de b10, b11 y b12 (repetición PR 6, spec #166), camino (a) de SC-PM

- Código probado: **`8da7263`**, el commit de código de este GREEN (`feat(replay): the HUD's replay asks for the automatic slow window`; árbol limpio salvo `scripts/device.env`, copiado sin leer, ignorado y borrado al terminar). RED en `6eee59c` (evidencia en `../red2/`). `73a3c35` es solo documentación sobre `8da7263`. Evidencia anterior: [`../red/`](../red/README.md) y [`../green/`](../green/README.md) (histórica, head `42a34a8`). Evidencia posterior de la ronda de arreglo: [`../red3/`](../red3/README.md) y [`../green3/`](../green3/README.md). La evidencia anterior (`../red/`, `../green/`) se conserva sin cambios.
- Cambio de producción de este commit: una línea, `RallyHud.Replay.cs:104`, `PlayBest(ReplayPlayer.NormalSpeed, autoSlow:true)` (el cableado de §5 de la spec). Nada más.
- Filtros, una vez cada uno, con el lock de Unity:
  - `scripts/test.sh playmode "ZReplayAutoSlow"`: **19/19** (0 fallas, 0 omitidas). Son los 15 de `ZReplayAutoSlowTests` y los 4 de `ZReplayAutoSlowHudTests` (b13a y b10–b12). XML: `playmode-autoslow-results.xml`.
  - `scripts/test.sh playmode "ZReplayButton"`: **58/58** (0 fallas, 0 omitidas), como comprobación de que el cableado no afecta a ningún test existente de la capa. XML: `playmode-button-results.xml`.
- No se corrieron EditMode ni PlayMode completos ni check-release (los ordena SC-PM). El filtro EditMode `ReplaySlowWindowTests` no se repitió: este commit no toca `Core/`.

## Qué es RED y qué es guarda

- **b10 (N):** RED por aserción en `red2/` (la automática no actúa al abrir desde el HUD); ahora pasa.
- **b11 y b12 (G con precondición N):** su RED vino de la precondición (el HUD no pedía la ventana). **El resto de sus aserciones (línea `replay` con `slow=false`/`true`, música en `ReplayDuck` y de vuelta a 1) nunca se vio fallar**: se ejercitan por primera vez en este GREEN, junto con el cableado. Se declaran como guardas; no demuestran que esas aserciones puedan fallar.

## Reflexión

b10–b12 usan reflexión: tras el partido del piloto ponen `rally.Autopilot=false` y limpian el campo privado `RallyHud.autopilotSeen` (`OpenPilotResult` en `ZReplayAutoSlowHudTests.cs`). Motivo: el HUD no ofrece el botón si vio el piloto (`RallyHud.Replay.cs:75`) y el piloto es la única forma que tiene el arnés de conseguir un «Mejor punto» que ganó el humano. El test comprueba que el campo existe y valía `true` antes de limpiarlo, y que el botón queda habilitado. Sin costura ni cambio de producción (P13). A evaluar por Codex.

## Observaciones (no criterios)

- b13b (partido real, mismo del piloto): punto 5; 11 golpes aplicados, 10 `HumanStroke` en el búfer antes del fin (`truncated=True`, así que la igualdad exacta sigue sin ejercitarse); `w` = 1,731 s; ancla → `PointEnd` = 1,231 s; ancla en 37,744 s; giro máximo de la pelota dibujada (134,7°) en +0,150 s del ancla. **Difiere de la corrida de `green/`** (ancla en 37,770 s, giro de 145,3° a +0,033 s): `w` y ancla → `PointEnd` coinciden, pero el desfase ancla-giro no se repite entre corridas. No se investigó la causa; es una observación, no un criterio. **Registro de la revisión de Codex (ronda de arreglo):** el giro máximo quedó a **+0,033 s** (`green/`) y a **+0,150 s** (`green2/`) del ancla, con la misma ventana de 1,731 s y la misma distancia al `PointEnd` de 1,231 s. El método busca el mayor giro angular de la pelota dibujada en ±1 s alrededor del ancla y no identifica qué contacto lo causa; ambos valores se conservan como observación **sin causa establecida** y sin cambiar el criterio. Esta corrida (`truncated=True`) quedó superada por `../green3/` para la igualdad exacta.
- b13a: punto 1, `Winner=Rival`, 1 golpe, último swing del rival fue un contacto (sin ventana; el test pasa).
