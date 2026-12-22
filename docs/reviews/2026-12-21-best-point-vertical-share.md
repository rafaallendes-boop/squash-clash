# RAL-212: compartir el «Mejor punto» en vertical 9:16

Fecha: 21 dic 2026. Spec: [2026-12-21-best-point-vertical-share](../superpowers/specs/2026-12-21-best-point-vertical-share.md).

**Autoría y revisión.** Implementó Claude (`claude-sonnet-5-6`, esfuerzo high). Una revisión hecha por Claude no es independiente (AGENTS §2). La PR queda para la revisión de Opus 5.6 que pidió la coordinación.

## Qué entra

- Botón «Compartir video» en la píldora del resultado, capa de exportación y aviso de error.
- Clip de 1080×1920, 30 fps, H.264 y sin sonido, con etiqueta, estela y cierre *Squash Titans*.
- Plugin iOS `SquashClipWriter.mm` y hoja de compartir solo con el video, sin permisos nuevos.
- Sin cambios en física P2, `ShotSolver`, `DefaultPreset.json`, `SimulationKey`, `RallyParams`, timing, `scripts/*.sh` ni privacidad.

## TDD

| Lote | RED | GREEN | Resultado focalizado |
|---|---|---|---|
| A, Core | `25c86dcf` | `3cb0d680` | EditMode 84/84, PlayMode 40/40 |
| B, dibujo y exportación | `52784347` | `c66a9b93` | 28/28; con las suites de repetición, 168/168 |
| C, interfaz | `6158a618` | `1ffc19ab` | 53/53; PlayMode 554/554 y EditMode 219/219 |
| D, nativo | `fa281d1a` | `40f22b6a` | EditMode 148/148, PlayMode 83/83, prueba nativa en macOS PASS |
| E, choque con Unity | `13b11c51` | `b2de5fd0` | RED 4/5 (falla la nueva), GREEN 5/5 |

Los TSV están en [la carpeta de evidencia](../validation/evidence/2026-12-21-best-point-vertical-share/). Los controles positivos que ya pasaban en RED constan en ellos.

### Defecto hallado por las puertas (lote E)

- En la primera ronda, sobre `4337ce38`, pasaron EditMode (2141/2141), PlayMode (2435/2435, sin repeticiones) y `check-release`. Falló la compilación sin firma del prod (§8.4 de la spec): `reference to 'Done' is ambiguous` en `SquashClipWriter.mm`.
- Causa: el `Prefix.pch` que exporta Unity declara `KeyboardStatus::Done` para todos los fuentes. Las compilaciones sueltas del lote D no usaban ese encabezado. Habría roto la build de TestFlight.
- Me detuve sin tocar el repositorio. La coordinación autorizó la corrección (opción A; no es un sí literal de Rafael).
- Arreglo: los seis enumeradores de `State` llevan prefijo `k`, con los mismos valores. La prueba nueva compila el plugin con ese `enum`.

### Sobre `scripts/device.env`

- No existía en este worktree antes de esta tarea. Se copió desde el clon principal sin leerlo, como permiten el brief y AGENTS, porque los scripts de las puertas lo exigen.
- Se borró antes de cada espera y al terminar, porque el brief lo ordenaba. `scripts/release.env` no se tocó.

## Capturas

Hojas de contacto en [`capturas/`](../validation/evidence/2026-12-21-best-point-vertical-share/capturas/). Los originales (80 PNG) quedan en `Logs/ral212-captures/run2/`, sin versionar.

- `pantallas-se.jpg` y `pantallas-16pro.jpg`: arriba ES y abajo EN. De izquierda a derecha: píldora, píldora con aviso y «Puntos por lado», «Creando» y «Listo».
- `clip-<cancha>.jpg`: arriba EN y abajo ES. De izquierda a derecha: vidrio trasero, cierre, ras de cancha y esquina de vidrio. Las líneas celestes son las zonas seguras de §4.3.

Vistas las hojas: no hay solapes ni textos cortados en las pantallas, y la etiqueta y el cierre quedan dentro de las zonas seguras.

### La corrida de capturas se repitió una vez

- **Primera corrida, fallida.** `ZDeviceCapture.ClipLooks` superó el límite de 2400 s del arnés, con 48 de 80 imágenes. Cada partido del autopiloto tarda unos 8 minutos en capturarse. Artefactos intactos en `Logs/ral212-captures/run1-failed/`.
- **Autorización.** Autorización expresa previa, **DELEGADA a SC-Lead**, 21 dic 2026 21:17 Chile, bajo delegación de Rafael del 21 dic 19:36 Chile. No es un sí literal de Rafael.
- **Cambio, solo del arnés** (`0cc424b3`): límite de 5400 s y un partido por idioma, con el inglés elegido desde «Ajustes» antes de jugar.
- **Segunda corrida:** pasó, 80 de 80, con Noche, Show Court y la paridad en inglés.
- En la primera, la tarjeta final en las capturas EN salía en español porque el arnés cambiaba el idioma después del partido. Con el idioma fijado antes, sale entera en inglés: no hay bug de producto.

## Observaciones para la revisión

1. **Franjas planas en los bordes del 9:16.** En el ángulo de esquina de vidrio se ve un rectángulo liso a la izquierda, donde falta escenario, y en algunos cuadros una franja arriba. Pasa en **las cuatro canchas**, no solo en Cobre. No se tocó el producto.
2. **Letrero (D3 de la spec).** En la Show Court la etiqueta tapa en parte el letrero «SQUASH TITANS». Falta decidirlo.
3. **Cuenta (D2).** Antes de publicar una build con el clip, Rafael confirma que `@squashtitans` existe y es suya.
4. **Desvíos de la spec.** La clave `clip.error.other` pasó a `clip.error.general`, porque la regla de plurales de `LocTests` toma `.other` como plural. `IClipEncoder` suma `Purge()`.
5. **Oráculo de un test.** En el lote A el RED esperaba 13 jugadas válidas y lo correcto eran 14. Se corrigió y consta en el commit.
6. Este Mac no lee BGRA32 desde la GPU. Se lee RGBA y se intercambian los canales.
7. Al exportar se corta el aplauso y la música baja, como en una repetición. La cámara del juego no dibuja detrás de la capa.
8. El estado de la hoja de compartir no tiene salida de respaldo si UIKit nunca llama a su cierre.
9. Sin iPhone no se probaron la hoja real, el tiempo de exportación ni la memoria. La lista está en §9 de la spec y en la PR.

## Puertas

Se corren sobre el head que contiene este informe y van en la PR, para no sumar commits después de ellas.
