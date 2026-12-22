# RAL-211 — Zonas táctiles de 44 pt en el iPhone SE

22 dic 2026 · base `bea9ff95` · head probado `6280d9e6` · [spec](../superpowers/specs/2026-12-22-touch-targets-44pt.md) · [evidencia](../validation/evidence/2026-12-22-touch-targets-44pt/)

**Estado: detenido a la espera de una decisión.** PlayMode completo tiene 2 fallos en tests existentes de `main`, causados por este cambio.

**Autoría y revisión.** Auditoría, spec y diseño: Claude (`claude-opus-5-6`) con `/frontend-design`. Tests e implementación: subagente `claude-sonnet-5-6`; la captura la escribió Opus. Falta la revisión de una sesión nueva de Claude. Sin Codex.

## Resultados

| Corrida | Resultado |
|---|---|
| RED (`0dccb063`, 08:01) | 48 tests, 44 fallan por aserción |
| 10:17–10:18, tres arranques | **NotEvaluated**, total=0. No compiló (CS0103 `RallyPhase`): faltaba un `using` en el archivo nuevo de captura. Se agregó esa línea |
| GREEN `ZTouchTargetTests` (11:48) | 48/48 |
| Capturas en el SE, antes y después | 20 + 20 |
| EditMode completo | 2142/2142 |
| PlayMode completo (11:52) | **2481/2483, 2 fallos** |
| AutoQA mvp y check-release | No se corrieron: el turno se detuvo en PlayMode |

## El choque

Ambos en Mini 375×812, rival Fondista, tarjeta con cinco récords:

- `ZPointSummaryTests.LongestSummaryFitsWithTheStrokeAndRecords`: el torso del rival entra 1,04 u en la tarjeta de resultado.
- `ZSidePointLayoutTests.CA10a_TheRowFitsAboveTheLongestCard`: entra 0,83 u.

La spec sube de 2 a 3 u el margen superior de los botones de resultado, para que dos filas seguidas queden a 51 u y cada una tenga sus 44 pt. Eso agranda la tarjeta 1 u por fila. Los dos tests pasan en el PlayMode completo de `polish-ral212-clips` (`4c02e001`, 2443/2443), que sale de la misma base y no toca esa hoja de estilos. No se corrió PlayMode completo sobre `bea9ff95`.

## Propuesta, sin aplicar

Bajar de 2 a 1 u el margen superior del contenedor de botones en la tarjeta compacta (`.sc-result-card--compact .sc-result-buttons`). Con una fila, la tarjeta recupera su altura de `main`. Con dos filas o con la fila de reto sigue creciendo 1 u por fila adicional. Es una deducción por la hoja de estilos: hay que comprobarla con todas las puertas. No cambia tests ni criterios, solo la tabla de §2 de la spec de esta rama.

La alternativa es revertir el margen: los tests vuelven a su geometría, pero dos filas seguidas quedan a 50 u (43,6 pt) y T1 no se cumple en esas tarjetas.

## Lo que cambia a la vista

Etapas de Camino de 48 a 51 u; botones de «Entrena», reto, desafío diario, fin de tanda y «Compartir» del clip de 50 a 51 u; tarjeta de resultado, 1 u por fila. El resto del dibujo conserva su tamaño.
