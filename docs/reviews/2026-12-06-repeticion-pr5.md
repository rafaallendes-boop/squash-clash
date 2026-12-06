# Repetición del mejor punto, PR 5: botón «Ver repetición» y capa (6 dic 2026)

Spec `docs/superpowers/specs/2026-12-04-repeticion-mejor-punto.md` §4, §5.5, §6 y §8 (respuestas del PO). Brief de SC-PM del 6 dic (SP-50). Implementó Claude (Sonnet) con `/frontend-design`; **sin revisión independiente todavía**: SC-PM lanzará la revisión cruzada de Codex (§2 de AGENTS). Base `3ce9276` (`origin/main`, #159). PR [#161](https://github.com/rafaallendes-boop/squash-clash/pull/161).

## Qué hace
- **Línea en la tarjeta de resultado** (`RallyHud.Replay.cs`, parcial nuevo): `match-result-replay-row`, hija directa de la tarjeta **después de la línea de récord** (así «Golpe del partido» y el récord siguen consecutivos, como exige `ZStrokeOfTheMatchTests`), antes de los botones. A la izquierda el rótulo, «Mejor punto» o «Rally más largo» (según `BestPoint.Kind`), y debajo «Punto N · K golpes»; a la derecha el botón `match-result-replay` «Ver repetición» (contorno, 46 u: el rojo de la tarjeta es «Revancha»).
- **Cuándo se ve y cuándo funciona.** Visible solo con un mejor punto ya guardado (`Tally.HasSelection`, el grabador cerró su cola y su búfer tiene cuadros) y nunca si el partido lo tocó el piloto automático (`autopilotSeen`) ni con Demo encendido (también si se enciende sobre el resultado). **Habilitado** solo cuando el saludo de raquetas terminó (`RacketGreetingPose.Finished`, propiedad nueva de solo lectura; con el saludo apagado por el interruptor DEV no hay nada que esperar). Tocarlo deshabilitado no hace nada.
- **Capa** `match-replay` (vidrio, como el banner del punto; la marca roja es la línea de la cancha): etiqueta bajo la cabecera «REPETICIÓN · Punto N · K golpes» con un punto rojo que late despacio (lo único que se mueve solo) y, en la zona del pulgar, «Cámara lenta» (alterna 0,5×/1× con `SetSpeed`; encendida se pinta del amarillo de la pelota) y «Saltar» (`Cut()`, en rojo). Mientras reproduce, la capa de la tarjeta se oculta; al terminar, saltar o cortarse (punto nuevo, cambio de modo, Demo) vuelven **los mismos elementos**: la tarjeta no se reconstruye ni se vuelve a animar, y no se re-aplican los récords.
- **Música:** `MusicPlayer.ReplayDuck`=0,3: mientras `ReplayPlayer.Playing`, los lazos suenan al 30 % y vuelven con el mismo fundido (0,6 s). **El jingle no se repite:** `ReplayPlayer` solo pide contactos; el jingle sale de `PointEnded`, que la repetición no emite.
- **Métrica:** `UserMetrics.BeginReplay`/`ReplaySlowUsed`/`EndReplay` (y `Replay` como atajo) escriben **una línea aditiva `replay`** al terminar cada repetición: `{matchId, kind: best|longest, point, shots, opened: true, skipped, slow}` (`skipped` = no se vio entera, incluidos los cortes; `slow` = se usó la cámara lenta en algún momento). No cambia ni reordena líneas ni campos existentes.
- Texto en español neutro con «tú» (el juego no tiene textos nuevos con segunda persona: solo rótulos).

## Decisiones mías (a revisar)
1. **Los botones de la repetición no escriben línea `menu`.** Los demás botones de la tarjeta pasan por `Add`, que escribe `menu result <nombre>`. Para que «las demás líneas no cambian» sea literal, estos tres usan un botón sin esa línea; la información está en `replay`. Si se prefiere la convención, es una línea de cambio.
2. **`opened: true` siempre.** La línea existe solo si se abrió; el campo cumple la letra de §8.8 («si se abrió, si se saltó o se vio entera…») y no cuesta nada.
3. **La línea se escribe al terminar** (o, con la app cerrándose, al cerrar la sesión: ver ronda 1).
4. **No se ata a `ExtendedCardOn`** (el interruptor DEV de «la tarjeta como estaba»): la spec no lo pide.

## Criterios (PlayMode, `ZReplayButtonTests`, 30 tests; EditMode, `UserMetricsReplayTests`, 4)
| # | Criterio | Tests |
|---|---|---|
| 1 | `AssertFits` de la tarjeta con el botón (deshabilitado, habilitado y con «Golpe del partido» + 4 récords) y de la capa (1× y cámara lenta), **4 perfiles × jugador/DEV** | `Card_WithTheButton_Fits` (8), `Layer_Fits` (8); ni el botón ni la capa quedan bajo `dev-toggle` |
| 2 | oculto sin mejor punto; visible con él; «Rally más largo»/«Mejor punto»; línea propia bajo «Golpe del partido» | `Button_IsHidden_WithoutABestPoint`, `Button_IsShown_…`, `TheLabel_IsMejorPunto_…` |
| 3 | «Saltar» devuelve la tarjeta intacta (elementos, clases, textos, estado y posición, comparados uno a uno) | `Skip_GivesTheCardBackIntact_AndSoDoesTheEnd` (saltar y ver entera), `ARematchUnderTheReplay_…` |
| 4 | deshabilitado hasta el saludo; oculto con piloto automático y Demo | `Button_IsDisabled_UntilTheRacketGreetingEnds`, `…_WhenTheGreetingIsSwitchedOff`, `…_WithTheAutopilotAndTheDemo`, `…_WhenTheDemoIsSwitchedOnOverTheResult` |
| 5 | «Cámara lenta» alterna 1×/0,5× | `SlowMotion_Alternates_…`, `TheLayer_SaysWhichPointItIs` |
| 6 | la música baja y vuelve (saltando y al terminar); el jingle no suena | `Music_GoesDownWhileTheReplayPlays_…`, `TheEndJingle_DoesNotSoundAgain_ButTheContactsDo` (con control positivo: los contactos sí suenan) |
| 7 | una línea `replay` por repetición; las demás líneas idénticas | `OneReplayLine_PerReplay_…` (3 repeticiones: saltada, entera con cámara lenta, cámara lenta encendida y apagada) y los 4 de EditMode |

RED 4/4 + 30/30 (29 por «missing element», que es una aserción de NUnit; 1 por mi helper, corregido y vuelto a correr: ver `red/README.md`). GREEN 4/4 + 30/30; la primera corrida dio 8/30 por mi arnés y por el alto del botón (44 u medía 43,8–43,95), ver `green/README.md`. El rótulo «Mejor punto» no se puede producir con un partido real sin gestos del humano: el test reemplaza la selección en el `Tally` público del grabador.

## Puertas
Sobre `2c417d5` (lo posterior es documentación): EditMode **1257/1257**; PlayMode **1331/1331**; check-release **OK**, build **1510**; AutoQA no corrido (no toca timing, gesto ni contrato). Defaults `207da8f2c636`, SimulationKey `166a96e319c7`, RallyParams `249979628e7c` sin cambios. No se tocó `BallSimulationHost`, `RallyParams`, presets, `DefaultPreset.json`, física, timing, contrato, `ReplayRecorder`/`ReplayBuffer` ni la prueba (a) de la PR 3. Cambios fuera de la UI: `UserMetrics.Replay` (Core, observación), `RacketGreetingPose.Finished` (lectura), `MusicPlayer` (factor de volumen). Ningún test existente se editó (`git diff 3ce9276 -- Assets/SquashClash/Tests`: 0 líneas `-`). Evidencia en `docs/validation/evidence/2026-12-06-repeticion-pr5/` (`red/`, `green/`, `gates/`, `measure/`).

## Desvío que necesita una decisión: la tarjeta con la línea tapa a los cuerpos en los casos con récords
Medición (`measure/`, copia temporal de `ZCompactResultCardTests` con la línea forzada a verse; **no es una puerta**): los criterios de la tarjeta compacta que mantienen los cuerpos a la vista, con la línea nueva (46 u + márgenes ≈ 55 u):
- (b1) el partido sin «Golpe del partido» ni récord: **pasa** en los 4 perfiles y 3 estilos (jugador y DEV).
- (b2) con «Golpe del partido» y una línea de récord: **falla** en el Mini con el Fondista (jugador: el cuerpo del rival) y, en DEV, en el SE (3 estilos) y el Mini con el Fondista.
- (b3) con «Golpe del partido» y cuatro récords: **falla** en los 4 perfiles.
- (c) el caso extremo, cinco récords: la tarjeta cubre el **torso** del jugador en los 4 perfiles (la spec solo admite piernas y pies).
El margen que la spec de la tarjeta compacta dejó era 252 u libres frente a ≈249 u de la tarjeta de (b3): no había espacio para una línea de 46 u. Esos tests siguen pasando en la regresión porque corren con Demo, que no muestra el botón. No cambié ningún criterio ni tolerancia.

**Pregunta para el PO** (la spec §8.3 fija «línea propia» y la spec de la tarjeta fija que los cuerpos no queden tapados; no pueden cumplirse las dos con récords): ¿se acepta que, cuando el partido deja «Golpe del partido» y una o más líneas de récord, la tarjeta cubra parte de los cuerpos (en la mayoría de los partidos, sin récord, no pasa), o se prefiere (a) poner el botón en la fila de «Revancha» y «Volver al inicio» en vez de una línea propia, o (b) ocultar la línea de récord mientras haya repetición? Recomiendo aceptar y mirarlo en el iPhone: los récords aparecen solo al batir uno, y el saludo ya terminó cuando se ve la tarjeta.

## Otras observaciones
- **Tinte de la estela** (de la PR 4): no se reproduce el dorado de un «Perfecto»; sigue para la PR 6.
- No hay captura de la capa ni de la tarjeta: no se corrió en el iPhone ni se generó imagen; lo visual se verificó con `AssertFits` y con las mediciones de arriba.

## Qué mirar en el iPhone
1. Un partido jugado a mano hasta el final: la línea «Mejor punto» o «Rally más largo» bajo «Golpe del partido»; el botón apagado durante el saludo y encendido después.
2. «Ver repetición»: la tarjeta se va, aparece la etiqueta «REPETICIÓN · Punto N · K golpes» bajo la cabecera y los dos botones abajo; el punto rojo late.
3. «Cámara lenta» se pinta de amarillo y la pelota va a la mitad; otra vez, vuelve a 1×.
4. La música baja mientras dura y vuelve; no suena el jingle del punto.
5. «Saltar» y ver hasta el final: la misma tarjeta, sin parpadeo ni salto.
6. Un partido con Demo encendido: sin botón. Con récord batido: mirar si la tarjeta tapa a los jugadores (la pregunta de arriba).
7. En el SE (si se tiene) y con la barra DEV visible: la capa y la tarjeta no pisan el botón DEV.

## Ronda 1 de la revisión cruzada de Codex (CAMBIOS SOLICITADOS sobre `8e1524d`)
RED en `red2/` (commit `e1bf965`), GREEN en `green2/`. Corrida focalizada: EditMode `UserMetricsReplayTests` **8/8** (4 viejos + 4 nuevos) y PlayMode `ZReplayButtonTests` **32/32** (30 + 2 nuevos). **Los gates completos no se corrieron**: dependen de la decisión del PO sobre la tarjeta.
1. **Alta, ID del partido en una revancha:** `UserMetrics` guarda el ID al abrir (`BeginReplay`) y la línea lo usa, así que apunta al `match-end` anterior y no al `match-start` nuevo. El HUD abre con `BeginReplay`, marca la cámara lenta con `ReplaySlowUsed` y cierra con `EndReplay`. Test: `ARematchUnderTheReplay_…` (reforzado; RED por aserción: el ID era el del `match-start` nuevo) y `BeginReplay_KeepsTheMatchIdItWasOpenedWith_…`.
2. **Media, Demo con la repetición abierta:** `RallyHud.RefreshReplay` corta (`Cut()`) una repetición abierta si el piloto o el Demo se enciende; vuelve la tarjeta (sin botón) y se escribe una sola línea de corte. Test nuevo `DemoSwitchedOnUnderAnOpenReplay_…` (RED: la repetición seguía).
3. **Media, jingle:** el test ahora cuenta cada `PointEnded` con ganador, avanza `AudioScape` hasta que todos los jingles del partido (el del último punto incluido) se pidieron y los iguala a las peticiones, y sigue avanzándolo durante y después de la repetición. **Pasó sin RED**: el código ya era correcto, el test era débil (endurecimiento, no corrección de producción).
4. **Desvío 2, cierre de la sesión:** `UserMetrics.EndSession` cierra una repetición abierta como saltada antes de la línea de fin, como ya hace con la partida y la tanda de entrenamiento. Test nuevo `AnOrderlyClose_…` (destruye la app como lo hace el cierre real; RED: sin línea) y `EndSession_WithAnOpenReplay_…`. La línea de fin de la sesión sigue siendo la última.
5. **Desvío 5, registro de #126:** AGENTS §6 cita ahora el «APROBADO CON OBSERVACIONES» de Codex sobre `9b63760` y su procedencia (informe local de la vuelta 4, línea 3, fuera del repositorio).
**No se cambió el layout ni la posición del botón:** la pregunta de la tarjeta compacta va al PO (SC-PM). La medición de `measure/` queda tal cual.
