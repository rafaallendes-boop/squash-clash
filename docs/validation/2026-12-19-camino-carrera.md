# Camino a Los Ángeles · evidencia de EditMode

19 dic 2026, Mac del PO, hora de Chile. Se tomó el directorio de exclusión compartido antes de cada ejecución de Unity y se liberó al terminar. Sin repeticiones. Los XML y logs permanecen en `Logs/evidence/camino-carrera/{red,green}/` del worktree, fuera de Git. Los resúmenes siguientes permiten cotejarlos.

| Fase | Código | Inicio del XML | Casos | Pasan | Fallan | Omitidos o inconclusos |
|---|---|---|---:|---:|---:|---:|
| RED | `5933ac1b` (tests y esbozos) | 09:14:18 | 10 | 0 | 10 | 0 |
| GREEN | `05be41e1` | 09:19:21 | 190 | 190 | 0 | 0 |

El script verificó que cada XML era posterior al inicio de su ejecución. Se comprobó además la ausencia de errores CS en ambos logs y el resultado de cada caso. El RED se copió y cotejó antes de implementar.

## RED

`scripts/test.sh editmode CareerCampaignTests`

- Tres jefes con error de puntería normal de 0,42, 0,24 y 0,10 frente a los valores pedidos por la prueba de 0,357, 0,192 y 0,075.
- Capítulo 0 en lugar de 1. La primera victoria seguía como `1:1` en lugar de `2:10000000`.
- Dos finales cerradas al primer parcial y una bola de partido prematura.
- Faltaba el retrato en los dos idiomas.

SHA-256 del XML RED `46afb2e9d8376f707f0234c27608ef327f56412fff2116c1caef9a1a4069f260`.

## GREEN

```sh
scripts/test.sh editmode 'CareerCampaignTests;CareerLadderTests;CareerScoutTests;CourtThemeTests;MatchScoreTests;MatchScoreTiedTests;RefereeCallTests;ChallengeCodeTests;LocTests;CoreEnglishTests;RivalAiTests.RallyParams_ProjectionWithoutStyleFields_IsTheCurrentHash;EffectiveConfigTests'
```

El XML registra 10 casos de carrera nueva, 47 de escalera, 27 de consejos, 9 de canchas, 28 de marcador, 6 de árbitro, 27 de retos, 28 de idiomas, 1 de proyecciones de RivalAi y 7 de configuración efectiva. Defaults `207da8f2c636`, SimulationKey `166a96e319c7`, RallyParams `188e3c238238` y `39bfc6642a1d` sin Saque nuevo.

SHA-256 del XML GREEN `dc5b6ee09ec2afb497fae1eb3b3c7060005bba1f2ed8a3b0ea6b83cfb02b4295`.

La prueba de presentación construye los elementos, comprueba textos y presencia de retrato y copa, y llama al temporizador, al salto y a la cancelación. No renderiza la pantalla ni inyecta un toque físico. Falta verificar el recorrido en escena y el guardado real de PlayerPrefs. No se ejecutó la regresión completa.

## Ronda 2 · captura gráfica del 19 dic

Con el lock compartido, `scripts/capture.sh camino-carrera "$PWD/Recordings" ZDeviceCapture.CareerHighlights`. Evidencia local en `Logs/evidence/camino-carrera/`. El RED gráfico de `8be7d475` detectó 603 × 1311 en vez de 1206 × 2622. Durante el desarrollo faltó importar el espacio de nombres de SafeAreaLayout (CS0103, sin XML ni ejecución de tests, `capture-initial`). La primera captura de escena en `5d9a5323` pasó 1/1. Se conservan los originales en `capture-render/originals/`.

El RED de EditMode en `48e0a054` falló por la frase de Lucho sin salto tras la coma. XML guardado antes de implementar en `polish-red/`, SHA-256 `83bdc6dbeb0518d5a313c3583130201d3afe01416547ca42b67569c51b46cc66`. Filtro GREEN en `d0f352f3` con `CareerCampaignTests;CareerLadderTests;CareerScoutTests;MatchScoreTests;LocTests;CoreEnglishTests`.

El arnés abre las etapas 3, 6 y 8 desde el menú en español con progreso preparado. Deja terminar la entrada de Lucho, establece 1–1 y 3–2 con `MatchScore.PointWon` y completa la serie 2–1 para mostrar la copa. La cancha, el público, el marcador y las animaciones son de Main. No acredita un partido jugado de principio a fin ni una prueba física.

GREEN 118/118 y captura final 1/1 sin errores CS. Cinco PNG de 1206 × 2622 revisados y video de 804 × 1748, 300 cuadros a 30 fps. [Archivos de la PR](evidence/camino-carrera/) y originales en `Recordings/camino-carrera/`.

## Ronda 3 · 19 dic · Santi Tongoy y tres subjefes

Autoría y verificación de Codex G **no independiente**. Base `a6d41d5224bb6666911e3c79e6e1fe6db5473757`. La revisión del snapshot anterior no cubre este cambio. Evidencia local en `Logs/evidence/camino-carrera/r3/`, con los archivos anteriores en `previous/` dentro de cada corrida y las copias cotejadas byte a byte. El arnés toma el lock compartido antes de Unity y prevé liberarlo al salir.

- RED en `e6c7fd44499c299c8adbee48e40767abdee543bc`, `scripts/test.sh editmode CareerCampaignTests`. A las 16:43:52 de Chile se ejecutaron 20 casos, 3 pasaron y 17 fallaron por aserción. El recorrido todavía tenía ocho etapas, faltaba Santi, la ficha seguía abierta a los dos segundos y ambas lecturas antiguas dejaban dos victorias en vez de tres. Sin omisiones, inconclusos ni errores CS. XML guardado antes de implementar, SHA-256 `f3ebf512e01a6f8b80736867525d509ea26f33711a98024b2605d35dd0bd8148`.
- Código y arnés en `3be23863aa08efe24a235b6ecf25d267a5192698`. Los subjefes de las etapas 3, 7 y 10 usan factores 0,925, 0,90 y 0,875 sobre las desviaciones de puntería y potencia de su estilo y nivel. Los jefes 4, 8 y 11 conservan 0,85, 0,80 y 0,75. Solo la etapa 11 exige dos parciales ganados.
- Los índices de avance 0–8 de `1:N` y `2:` con ocho marcas pasan a 0, 1, 3, 4, 5, 7, 8, 10 y 11. Se acredita el subjefe si el jefe ya estaba disponible. La lectura conserva el valor almacenado. La próxima victoria nueva escribe `3:` con once marcas contiguas. El reinicio conserva `1:0`.

### EditMode completo interrumpido · sin GREEN

Se lanzó una sola vez `scripts/test.sh editmode` sobre `3be23863aa08efe24a235b6ecf25d267a5192698` a las 16:46:59 de Chile. El único cambio local era documentación. Coincidiendo con el corte de cuota, el log terminó a las 16:48:31 sin cierre de pruebas. El resumen quedó vacío. No se encontraron errores CS en el fragmento conservado. No hay resultado ni recuento válido para esta ejecución.

A las 19:07 se cotejó el XML disponible, de las 16:43:52. Es idéntico byte a byte al RED y a la copia previa al inicio. Queda excluido. En `r3/green/interrupted/` se guardaron ese XML como `stale-red.xml`, los logs y el inventario. SHA-256 del log incompleto `24d919ce2db394ebee0a470a15aef9a84cffcc01da40fbb2d9d4a596f7a3c3ff`. Se liberó con `rmdir` el lock de esta corrida tras cotejar su creación con las marcas del arnés y confirmar que los procesos habían terminado.

Por §2 se detuvo la validación, sin repetición ni capturas nuevas. Las imágenes de la ronda 2 corresponden al recorrido anterior. Se revisaron en código los textos ES/EN y la migración. Quedan pendientes la autorización para repetir EditMode completo, la comprobación en escena de las partidas antiguas y las capturas bilingües, además de la revisión del nuevo código y las puertas de integración.

### Captura puntual tras la renovación de cuota

A las 19:08 de Chile, en `5632c083` (mismo código de juego que `d43c3cc6`), `scripts/capture.sh once-etapas "$PWD/Recordings/camino-carrera" ZDeviceCapture.CareerHighlights` pasó 1/1. XML nuevo, sin errores CS ni omisiones. SHA-256 `d92b0020af044da99566b34d791e2d3eef2daf05e760b85da837b65e922a276a`. Evidencia en `Logs/evidence/camino-carrera/capture-once-etapas/`. El lock compartido se tomó con mkdir y se liberó con rmdir. El EditMode completo interrumpido sigue sin dictamen.

La escena Main cargó `1:2`, `2:11111000` y `2:11111110` para abrir los jefes de Chile, Sudamérica y Los Ángeles respectivamente sin reescribir al leer. Se verificó el inicio después de las fichas de los subjefes, la serie al mejor de tres y el guardado final `3:11111111111`. El marcador se preparó con `MatchScore.PointWon`. Se revisaron 16 PNG de 1206 × 2622, con las listas y las seis presentaciones en español e inglés, el tercer parcial y la copa en español.

La [selección de la PR](evidence/camino-carrera/once-etapas/) contiene solo los tres jefes en español, la final y la premiación. El video original de 13 s muestra también a los subjefes. El corte para la PR omite sus tres segmentos y un cuadro de transición en el que el marcador aún indicaba 0–0. Se decodificaron los 299 cuadros del corte de 9,97 s a 30 fps y 804 × 1748 y se revisaron los cambios de escena. Los originales quedan en `Recordings/camino-carrera/once-etapas/`.
