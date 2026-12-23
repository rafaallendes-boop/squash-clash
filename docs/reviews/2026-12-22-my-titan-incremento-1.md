# My Titan, incremento 1 — informe y traspaso

22 dic 2026 · RAL-214 · código en `26c11c0f`, base `ff14d82a` · [spec](../superpowers/specs/2026-12-22-my-titan.md) · [plan](../superpowers/plans/2026-12-22-my-titan-i1.md)

**Estado: puertas en verde sobre `26c11c0f`, que incluye `main` hasta `869e0d54`.** PR en borrador, sin fusionar. La primera corrida completa falló y sigue registrada como fallida. Falta probarlo en un iPhone.

**Autoría y revisión.** Spec, plan y diseño: Claude Opus 5.6. Código y tests: subagentes Claude Sonnet 5.6. Revisión: Claude Opus, **no independiente**. Sin Codex.

## Qué hace

- Crear un jugador propio: nombre, cuerpo, pelo, uniforme y estilo de juego. Se entra por «Tu jugador» › «Mi Titán».
- El Titán se ve en la cancha, la repetición, la intro «VS», el marcador (color), «Prepara el partido», el menú y las prácticas.
- Los partidos que cuentan y las prácticas completas dan XP, monedas y puntos de atributo. El resultado lo muestra.
- Los atributos se muestran y no cambian el partido. La ficha lo dice.
- Sin compras, anuncios ni red. No se tocaron `RallyParams`, física, timing, cansancio ni `RallyDirector`.

## Puertas

| Puerta | Primera, `a87db57b` | Segunda, `26c11c0f` |
|---|---|---|
| EditMode completo | 2409 de 2409 | 2409 de 2409 |
| PlayMode completo | **2775 de 2776, 1 fallo** | 2777 de 2777 |
| `check-release` | OK | OK |

La segunda corrida se hizo una sola vez, después de corregir el defecto. El coordinador de Rafael en Claude Duet le preguntó si autorizaba la corrección, sumar `main` y repetir la corrida completa con el `caffeinate` por 2 horas. Respuesta literal de Rafael, transmitida por el coordinador: «Deja el caffeinate 2 horas. En esas 2 horas si te responde, puedes continuar iterando.»

AutoQA no se corrió: el cambio no toca timing, gesto ni contrato.

Las mallas de los cuatro jugadores clásicos son idénticas a las de `ff14d82a` (hashes fijados antes del cambio).

## El fallo de la primera corrida

`ReticleVisibilityTests.LocalCancelLimitAndState_AreVisibleAndNeverCoverFrontis`: `NullReferenceException` en la línea 201.

- **Causa:** `TitanUi.Box` y `TitanUi.Label` crean elementos con `name = null` cuando no reciben nombre. El valor normal de Unity es el texto vacío. El test recorre toda la interfaz con `e.name.StartsWith(…)` y se cae con el primer elemento sin nombre.
- **No es de entorno ni intermitente:** esas capas se construyen siempre al arrancar.
- **Efecto en el juego:** no se encontró ninguno. El único código del juego que hace esa lectura, `AudioScape.ClickFor`, comprueba antes que el nombre no sea nulo.
- **Corrección (`e44ec643`):** `TitanUi` asigna el nombre solo si recibe uno. La prueba nueva `NoElementHasANullName` lo exige en el menú, la ficha y el creador. `ReticleVisibilityTests` no se tocó.
- **Por qué no se vio antes:** durante el trabajo solo se corrieron pruebas filtradas (AGENTS §3) y esa clase no estaba en el filtro.

## Decisiones DELEGADAS a Claude

- El estilo de juego del Titán es uno de los cuatro actuales. Los atributos no entran en `PlayerTraits`.
- La entrada es «Tu jugador»; el menú de inicio no cambia.
- Una práctica muestra al Titán en uso, porque le da XP.
- Los números de XP, monedas y atributos son de partida.

## Límites conocidos

- Nada se ha probado en un iPhone. El teclado sobre el nombre no se puede comprobar en el Editor.
- El Titán más cargado usa 5.240 triángulos de 5.500: poco margen para accesorios.
- El pelo negro y los shorts oscuros contrastan poco. «Cuerpo» deja un espacio vacío.
- En el SE, la tarjeta de resultado más llena tapa la mitad inferior de los jugadores.
- El Lead miró 10 de las 56 capturas; los subagentes, otra muestra.

## Traspaso

- **Worktree:** `~/orca/workspaces/squash-clash/my-titan`, rama `claude/my-titan-i1`. Carril de Unity propio: `~/sc-unity-mytitan.lock`.
- **Evidencia local, sin versionar:** `Logs/evidence/my-titan-i1/` (XML y registros) y `Logs/captures/my-titan/`.
- **Archivos clave:** `Core/Titan/`, `Runtime/Titan/`, `FirstRunFlow.Titan.cs`, `RallyHud.Titan.cs`, `AthleteLook.cs`.
- **Para escribir el guardado:** cambiar una copia de `TitanProfile.Load()` y llamar a `Save`. `InUse` es compartido y solo se lee.
- **Después de fusionar, incremento 2 (RAL-215):** catálogo, inventario y tienda. Empieza por subir el guardado a la versión 2 con migración.

## Para Rafael

Las preguntas sobre balance, entrada, monedas y versión ya tienen respuesta: [spec, §12](../superpowers/specs/2026-12-22-my-titan.md).

**En el iPhone, cuando haya build:** teclado sobre el nombre, si se reconoce al Titán desde la cámara del partido, y fluidez al cambiar piezas.
