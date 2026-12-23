# RAL-211 — Zonas táctiles de 44 pt en el iPhone SE

22 dic 2026 · base `bea9ff95`, con `main` integrado hasta `d7ce7694` (#276 y #281) · [spec](../superpowers/specs/2026-12-22-touch-targets-44pt.md) · [evidencia](../validation/evidence/2026-12-22-touch-targets-44pt/)

**Estado:** las puertas pasaron sobre `b0a1422f`, con `main` hasta #275. Después se integró `main` con #276 y #281; el resultado de las puertas sobre ese head se registra en la [PR #282](https://github.com/rafaallendes-boop/squash-clash/pull/282), para que el head probado sea el mismo que se sube. Faltan la revisión y el sí de Rafael sobre el head exacto.

**Autoría y revisión.** Auditoría, spec y diseño: Claude (`claude-opus-5-6`) con `/frontend-design`. Tests e implementación: subagente `claude-sonnet-5-6`. La captura y el ajuste del margen (`dd5952aa`) los escribió Opus. No hay revisión independiente todavía. Sin Codex.

## Resultados

Sobre `b0a1422f`, árbol limpio, un solo turno del lock (14:50–15:39), sin repeticiones:

| Corrida | Resultado |
|---|---|
| Filtrados: los dos métodos que fallaron, con todos sus casos, y `ZTouchTargetTests` | 84/84 |
| PlayMode completo | 2491/2491 |
| EditMode completo | 2142/2142 |
| check-release | OK |
| AutoQA mvp | PASS, nivel 1, 102/102 |

Antes:

| Corrida | Resultado |
|---|---|
| RED (`0dccb063`, 08:01) | 48 tests, 44 fallan por aserción; los otros 4 pasan, como estaba previsto |
| 10:17–10:18, tres arranques | **NotEvaluated**, total=0. No compiló (CS0103 `RallyPhase`): faltaba un `using` en el archivo nuevo de captura. Se agregó esa línea |
| GREEN `ZTouchTargetTests` (`6280d9e6`, 11:48) | 48/48 |
| Capturas en el SE, antes y después | 20 + 20 |
| EditMode completo (`6280d9e6`) | 2142/2142 |
| PlayMode completo (`6280d9e6`, 11:52) | **2481/2483, 2 fallos** |

## El choque y su ajuste

La spec sube de 2 a 3 u el margen superior de los botones de resultado, para que dos filas seguidas queden a 51 u y cada una tenga sus 44 pt. Eso agrandaba la tarjeta 1 u por fila, y fallaron dos tests existentes de `main` (Mini 375×812, rival Fondista, cinco récords):

- `ZPointSummaryTests.LongestSummaryFitsWithTheStrokeAndRecords`: el torso del rival entraba 1,04 u en la tarjeta.
- `ZSidePointLayoutTests.CA10a_TheRowFitsAboveTheLongestCard`: entraba 0,83 u.

El trabajo se detuvo y se consultó. **Decisión DELEGADA al lead (22 dic), no es un sí de Rafael:** bajar de 2 a 1 u el margen superior del contenedor de botones en la tarjeta compacta, sin cambiar tests ni criterios. Se aplicó en `dd5952aa`. Con una fila, la tarjeta recupera su altura de `main`; con más filas crece 1 u por fila adicional.

## Lo que cambia a la vista

Etapas de Camino de 48 a 51 u; botones de «Entrena», reto, desafío diario, fin de tanda y «Compartir» del clip de 50 a 51 u; tarjeta de resultado, 1 u por fila adicional. El resto del dibujo conserva su tamaño.

## Límites

- #276 y #281 se integraron sin conflictos; solo coincidía `FirstRunFlow.cs`. La pantalla «VS» de #276 se salta tocando en cualquier parte y no agrega botones, así que no necesita zonas nuevas.
- Las capturas «después» son de `6280d9e6`, anteriores al ajuste de 1 u de la tarjeta de resultado.
- Las medidas son del tamaño del SE en el editor. No se probó en un iPhone SE físico.
