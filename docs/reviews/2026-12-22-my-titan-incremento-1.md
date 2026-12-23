# My Titan, incremento 1 — informe y traspaso

22 dic 2026 · RAL-214 · código en `a87db57b`, base `ff14d82a` · [spec](../superpowers/specs/2026-12-22-my-titan.md) · [plan](../superpowers/plans/2026-12-22-my-titan-i1.md)

**Estado: no está listo para fusionar.** PlayMode completo dio 2775 de 2776. El fallo lo causa esta rama y no está corregido: AGENTS §2 pide registrar y parar. Falta la autorización de Rafael para corregir y repetir.

**Autoría y revisión.** Spec, plan y diseño: Claude Opus 5.6. Código y tests: subagentes Claude Sonnet 5.6. Revisión: Claude Opus, **no independiente**. Sin Codex.

## Qué hace

- Crear un jugador propio: nombre, cuerpo, pelo, uniforme y estilo de juego. Se entra por «Tu jugador» › «Mi Titán».
- El Titán se ve en la cancha, la repetición, la intro «VS», el marcador (color), «Prepara el partido», el menú y las prácticas.
- Los partidos que cuentan y las prácticas completas dan XP, monedas y puntos de atributo. El resultado lo muestra.
- Los atributos se muestran y no cambian el partido. La ficha lo dice.
- Sin compras, anuncios ni red. No se tocaron `RallyParams`, física, timing, cansancio ni `RallyDirector`.

## Puertas sobre `a87db57b`

| Puerta | Resultado |
|---|---|
| EditMode completo | 2409 de 2409 |
| PlayMode completo | **2775 de 2776, 1 fallo** |
| `check-release` | OK |
| AutoQA | No corrida: el cambio no toca timing, gesto ni contrato |

Las mallas de los cuatro jugadores clásicos son idénticas a las de `ff14d82a` (hashes fijados antes del cambio).

## El fallo

`ReticleVisibilityTests.LocalCancelLimitAndState_AreVisibleAndNeverCoverFrontis`: `NullReferenceException` en la línea 201.

- **Causa:** `TitanUi.Box` y `TitanUi.Label` crean elementos con `name = null` cuando no reciben nombre. El valor normal de Unity es el texto vacío. El test recorre toda la interfaz con `e.name.StartsWith(…)` y se cae con el primer elemento sin nombre.
- **No es de entorno ni intermitente:** esas capas se construyen siempre al arrancar.
- **Efecto en el juego:** no se encontró ninguno. El único código del juego que hace esa lectura, `AudioScape.ClickFor`, comprueba antes que el nombre no sea nulo.
- **Corrección propuesta, sin aplicar:** en `TitanUi`, asignar el nombre solo si se recibió uno, con un test que exija que ningún elemento de la interfaz tenga `name` nulo. El test que falló no se toca.
- **Por qué no se vio antes:** durante el trabajo solo se corrieron pruebas filtradas (AGENTS §3) y esa clase no estaba en el filtro.

## Decisiones DELEGADAS a Claude

- El estilo de juego del Titán es uno de los cuatro actuales. Los atributos no entran en `PlayerTraits`.
- La entrada es «Tu jugador»; el menú de inicio no cambia.
- Una práctica muestra al Titán en uso, porque le da XP.
- Las monedas nunca se venden (propuesta, falta que Rafael confirme).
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
- **`main` avanzó** a `869e0d54` durante las puertas, con documentos y CI. Falta integrarlo: el head final tiene que incluirlo.
- **Archivos clave:** `Core/Titan/`, `Runtime/Titan/`, `FirstRunFlow.Titan.cs`, `RallyHud.Titan.cs`, `AthleteLook.cs`.
- **Para escribir el guardado:** cambiar una copia de `TitanProfile.Load()` y llamar a `Save`. `InUse` es compartido y solo se lee.
- **Después de fusionar, incremento 2 (RAL-215):** catálogo, inventario y tienda. Empieza por subir el guardado a la versión 2 con migración.

## Para Rafael

1. ¿Autoriza la corrección y una nueva corrida completa sobre el head corregido?
2. ¿Los atributos deben llegar a cambiar el partido?
3. ¿Basta con entrar por «Tu jugador»?
4. ¿Confirma que las monedas nunca se venden?
5. ¿Sale como 1.1 o dentro de la 1.2?

**En el iPhone, cuando haya build:** teclado sobre el nombre, si se reconoce al Titán desde la cámara del partido, y fluidez al cambiar piezas.
