# Pulido de RAL-212: franjas planas del clip 9:16 y pantalla encendida tras «Demo»

Fecha: 22 dic 2026. Base: `bea9ff95` (merge de #271), con `origin/main` `2e31b1d8` integrado (#272, solo `docs/roadmap.md`). Spec: [2026-12-21-best-point-vertical-share](../superpowers/specs/2026-12-21-best-point-vertical-share.md), sin cambios.

**Autoría y revisión.** Arquitectura, pruebas RED y revisión del diff: Claude Opus 5.6. Implementación: un subagente Claude Sonnet. Esta revisión **no es independiente** (AGENTS §2). Rafael pidió no usar Codex; la PR queda para la revisión de otra sesión de Claude y no se fusiona sin el sí de Rafael sobre el head exacto.

## Qué cambia

| Problema | Causa | Corrección |
|---|---|---|
| Franjas planas `#09171F` en «A ras de cancha», en las cuatro canchas | El panorama va de 2 a 20 m de alto. La cámara baja del 9:16 ve por debajo, por encima y un poco a los lados, y ahí solo hay color de fondo. | `ClipBackdrop` añade más cielo, alas laterales y un muro de terraza con los colores de cada cancha. |
| Tras activar «Demo» con el clip en «Preparando» o «Creando», la pantalla ya no se apagaba (builds de desarrollo) | `LeaveClip` cerraba la capa, que devolvía el valor original, y después `Discard` reponía `NeverSleep`. | `Discard` va primero y luego se cierra la capa. |

- El escenario nuevo existe solo mientras se dibuja el clip. La malla de la cancha y el partido en vivo no cambian: `CobreMesh_MatchesTheBaseline` pasa con el mismo hash.
- Sin cambios en `ReplayDirector` (cámaras y cortes), física, timing, contrato, presets, `scripts/*.sh`, spec, umbrales ni tests existentes.

## TDD

| Corrida (22 dic, hora de Chile) | Resultado |
|---|---|
| RED, `8adf3c42`, 08:02 | 13 pruebas: 7 fallan, todas por aserción, y 6 pasan |
| GREEN focalizado, 08:06 | PlayMode 135/135 |

- `NoFrameShowsTheVoidBehindTheScenery` pinta el fondo de magenta y cuenta los píxeles visibles en un punto sintético ancho. En RED, 259 709 px (12,52 %) en cada cancha; en GREEN, ninguno.
- `DemoSwitchedOnWhileCreating_LetsTheScreenSleepAgain` falla en RED en `Preparing` y `Rendering`. `Finishing` ya pasaba y queda como control positivo.
- [`red.tsv`](../validation/evidence/2026-12-22-clip-polish/red.tsv) · [`green.tsv`](../validation/evidence/2026-12-22-clip-polish/green.tsv)

## Capturas antes y después

La tarea quedó en cola por el lock de Unity desde las 08:11. Corrió una sola vez, de 10:05 a 10:16, y pasó: 40 imágenes. «Antes» es el mismo clip con el escenario nuevo desactivado.

| Píxeles `#09171F` (±1), «A ras de cancha» | Antes | Después |
|---|---|---|
| Mejor punto de un partido | 2,81 % | 0 % (1 px suelto en Noche) |
| Punto sintético ancho | 12,43 % | 0 % |

[Barrio](../validation/evidence/2026-12-22-clip-polish/capturas/barrio-antes-despues.jpg) · [Cobre](../validation/evidence/2026-12-22-clip-polish/capturas/cobre-antes-despues.jpg) · [Noche](../validation/evidence/2026-12-22-clip-polish/capturas/noche-antes-despues.jpg) · [Show Court](../validation/evidence/2026-12-22-clip-polish/capturas/show-antes-despues.jpg) · [medición completa](../validation/evidence/2026-12-22-clip-polish/capturas/fondo-plano.txt)

Vistas las cuatro canchas: el cielo continúa sin costura visible y el muro cierra el hueco lateral. El cierre también pierde su franja superior. «Vidrio trasero» y «Esquina de vidrio» se ven iguales.

## Puertas

Corren después de este commit, sobre el head final. Los resultados van en la PR, para no mover el head.

## Observaciones, sin tocar

1. **Repetición dentro del juego.** Usa la misma cámara, así que probablemente tiene las mismas franjas. No lo comprobé en pantalla y queda fuera de este encargo.
2. **Primer plano del punto ancho.** Abajo del cuadro se ve el final de las tablas de la terraza y un tramo liso. Es suelo que ya existía, no fondo vacío, y no sale en el punto real capturado.
3. **Letrero de la Show Court (D3 de la spec).** La etiqueta lo sigue tapando en parte. Falta la decisión.
4. **iPhone.** Ninguno de los dos arreglos se ha visto en el teléfono.
