> **EVIDENCIA HISTÓRICA** (ronda 1). Corresponde al head `42a34a8`, antes del cableado del HUD y de las rondas de arreglo. Evidencia posterior, sin reemplazar esta: [`../red2/`](../red2/README.md) y [`../green2/`](../green2/README.md) (b10–b12, cableado del HUD, `8da7263`) y [`../red3/`](../red3/README.md) y [`../green3/`](../green3/README.md) (ronda de arreglo tras la revisión de Codex de la implementación). Lo de abajo se conserva tal como estaba; su observación de b13b (`truncated=True`, rango 1..N) quedó superada por `green3`.

# GREEN de la repetición PR 6 (cámara lenta automática, spec #166)

- Head probado: `42a34a892dcdf65d6054281847d43958c2019716` (árbol limpio; `scripts/device.env` copiado sin leer, ignorado, borrado al terminar). RED en `cee40d8` (evidencia en `../red/`).
- Mismos filtros que el RED, una vez cada uno, con el lock de Unity: `scripts/test.sh editmode "ReplaySlowWindowTests"` y `scripts/test.sh playmode "ZReplayAutoSlow"`. XML: `editmode-results.xml`, `playmode-results.xml`.
- **EditMode 9/9** (0 fallas, 0 omitidas). **PlayMode 16/16** (0 fallas, 0 omitidas). Los 18 que fallaban en el RED pasan; las 7 que pasaban siguen pasando.
- No se corrieron EditMode ni PlayMode completos ni check-release (los ordena SC-PM sobre el head final, tras la revisión de Codex). Ningún test existente se editó.
- Código tocado: `Core/Rally/ReplaySlowWindow.cs` (nuevo) y `Runtime/Visual/ReplayPlayer.cs`. Sin cambios en grabación, `BestPoint`, física, `RallyParams`, presets, hashes de §5, la línea `replay` ni scripts.

## Observaciones (no criterios)

- **b13a** (semilla 9, selección «Rally más largo»): el punto elegido es el 1, `Winner=Rival`, 1 golpe, y el último swing del rival fue un contacto. Sin ventana; la repetición dura `Duration`. En el RED ya pasaba (con los cuerpos neutros no hay ventana), así que no aportó RED.
- **b13b** (partido real del piloto con `IncludeAutopilot`; «Mejor punto» ganado por el humano): punto 5; 11 golpes aplicados que vio el observador y 10 `HumanStroke` en el búfer antes del fin; el punto pasa de los 40 s que guarda el búfer (`truncated=True`), así que se aplicó la rama `InRange(1, observados)` y **la igualdad exacta no se ejercitó**. `w` = 1,731 s; ancla → `PointEnd` = 1,231 s; ancla en 37,770 s del búfer; la pelota dibujada gira más (145,3°) en 37,803 s, a +0,033 s del ancla (es decir, el contacto del evento cae un par de cuadros antes del giro de la pelota dibujada).
- b5 (`PlayBest` sin `autoSlow` sobre ese punto real), b6, b7, b8 y b9 pasan; b9 midió 0 B por `Tick` fuera y dentro de la ventana, con control positivo.

## Pendiente (P13)

b10 (secuencia con clics en `match-replay-slow`), b11 (métrica `replay` con ventana) y b12 (música con ventana) no se escribieron: necesitan la capa del HUD con un «Mejor punto» real con golpe del humano y el arnés no lo da (`autopilotSeen`). Por eso **`RallyHud.Replay.cs:104` no se tocó** (`PlayBest(NormalSpeed, autoSlow:true)` no está cableado): sin esos tests, ese cambio no tiene RED. Hasta que Rafael responda, la repetición del HUD sigue como en `main`.
