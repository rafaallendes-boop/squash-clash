# Repetición del mejor punto, PR 3: `ReplayRecorder` sin interfaz (6 dic 2026)

**Rama:** `feat/repeticion-pr3`, desde `8ed0631` (`main` con #156).
**Spec:** `docs/superpowers/specs/2026-12-04-repeticion-mejor-punto.md`, §2, §3, §5 punto 3, §6 y §8. Brief: `~/sc-briefs/2026-12-06-repeticion-pr3.md`.

## Qué hace

`Runtime/Visual/ReplayRecorder.cs`, solo vista, sin interfaz. `LateUpdate` con `[DefaultExecutionOrder(1000)]`; lee transforms y eventos y nunca escribe en el juego (precedente `PointEndFreeze`).

- Graba por cuadro en el `ReplayBuffer` de #154: pelota (posición y si está oculta); por figura, la raíz, el TRS local de las 15 piezas y la estela (encendida, alfa, 8 puntos). Eventos: contacto (superficie y velocidad), golpe humano (Perfecto, volea, dos paredes), swing del rival y fin del punto.
- Graba solo con `rally.Active && Match != null`, desde `RallyStarted` hasta como máximo 1 s después de `PointEnded` (entran la congelada y la reacción).
- Dos búferes (`Current` y `Best`) que se intercambian en O(1) cuando `BestPoint` (PR 2) elige el punto recién cerrado; el intercambio ocurre al terminar la cola de 1 s o al empezar el siguiente punto. Las reglas de §3 y §8.1–8.2 son las del `BestPoint`; el grabador lo alimenta con la misma puerta que «Golpe del partido».
- Según §7.6 y §8.6, un partido en el que el piloto automático (Demo) tuvo alguna parte no graba ni deja selección; tampoco la práctica ni un rally sin partido. El piloto se vigila en cada cuadro, como lo recuerda el HUD (`autopilotSeen`): encenderlo a mitad de partido descarta el punto en curso y la selección y deja fuera el resto del partido; apagarlo no habilita grabar los puntos siguientes; un partido nuevo o una revancha empieza limpio. Interruptor DEV `ReplayRecorder.Enabled` (por defecto encendido), que se lee al empezar cada punto y vale para ese punto entero.
- Los dos búferes (7,1 MB en total, 1475 B por cuadro) se reservan al empezar el primer punto grabado, no al arrancar la app; después solo se limpian.
- Cableado: una línea en `AppBootstrap` (`AddComponent<ReplayRecorder>().Initialize(...)`).

## Hallazgos de #154 atendidos

- **L3:** el grabador escribe todos los campos en cada cuadro (raíz, 15 piezas con TRS, estela y alfa, 8 puntos, pelota y su ocultamiento). El test `RecordedFrame_AfterTheRingWrapped_IsTheLivePose_WithNoStaleData` graba `Capacity+300` cuadros cuya pose viva cambia por completo en cada uno y compara el último cuadro grabado (en una ranura que ya había usado otro cuadro) con la pose viva; `RecordedFrame_IsTheLivePose_DuringAMatch` lo hace en partido con 300+ cuadros.
- **N2:** `Current.Clear()` en cada `RallyStarted`. `EveryPoint_StartsFromACleanBuffer` comprueba, en ≥6 puntos y con intercambios reales de búfer, que el primer cuadro de cada punto está solo en su búfer y con reloj 0.

## Tests (PlayMode, `ZReplayRecorderTests`, 13)

(a) `Simulation_Starts_Ends_AndMetrics_AreIdentical_WithTheRecorderOnAndOff` (modelo: arnés de `ZPointReactionPoseTests.cs:402-444`); (b) `RecordedFrame_IsTheLivePose_DuringAMatch` y el de L3; (c) `BestPoint_IsTheOneAnIndependentObserverPicks_…` y `BestPoint_IsTheLongestRally_…_WithoutTheAutopilot` (un observador que cuenta con sus propios eventos y su propio orden, sin `BestPoint`); (d) revancha, partido nuevo, `StopMode`, práctica y rally sin partido, piloto/Demo y el interruptor; N2; (e) `Capture_AllocatesNothing_PerFrame` (0 B en 1200 cuadros, con control positivo de 4 MB; contador `GC.GetTotalMemory`, como pidió la revisión de #154).

## RED y GREEN

- **RED** sobre `7a130c3` (esqueleto que compila y no graba): 13/13 fallan por aserción, 0 errores CS. Evidencia en `docs/validation/evidence/2026-12-06-repeticion-pr3/red/`. Una primera corrida no cuenta: falló por compilación del test.
- **GREEN** sobre `ef48bd3`: ver abajo y `.../green/README.md`. Dos correcciones del propio test, ambas declaradas ahí.

## Resultados del GREEN, sin maquillar

| Corrida | Resultado |
|---|---|
| GREEN 1 | 12/13: falló (c) |
| GREEN 2 (test corregido) | 12/13: falló (a) |
| Gate PlayMode completo | 1227/1227 (a) pasa |

1. **Falló (c) en GREEN 1:** el punto elegido dura 46,18 s, más que el tope de 40 s; el búfer pierde el primer golpe humano, que es lo que acepta §6. Defecto de la expectativa del test. Se corrigió para contar solo los golpes de la ventana de 40 s. Ni la spec ni el tope cambiaron.
2. **Falló (a) en GREEN 2, intermitente:** difiere `DeltaMs` en 1,4e-11 ms en 1 de 653 líneas de métricas (Expected, apagado: 28.37042684636515; But was, encendido: 28.37042684637936; la primera versión de este informe los tenía al revés, corregido tras la revisión de Codex); `Trace`, `Ends`, `Starts` y los bins de tiempo real coincidían. En GREEN 1 y en el gate pasó. Hipótesis (no comprobada): 1 ulp de un double de entre 64 y 128 s, del origen de tiempo real de cada lanzamiento, que el arnés no controla por completo. El grabador no toca reloj, host, director ni controlador. **No se reintentó para obtener un Pass y (a) no se declara «siempre verde»:** el XML del rojo está en `.../green/`. Queda para la revisión independiente.

## Puertas (ver `.../gates/README.md`)

EditMode 1249/1249; PlayMode 1227/1227 (`config=207da8f2c636`; `767d11f3bc2c` solo en `DevPanelViewTests`, como en `main`); check-release OK (build 1445). AutoQA no corrido. Las puertas corrieron sobre la base `8ed0631`; `main` avanzó luego con #140–#142 (documentación, una herramienta de métricas y comentarios), sin tocar estos archivos.

## Hashes de AGENTS §5

Sin cambios: ningún archivo de Core, preset, `DefaultPreset.json`, `RallyParams` ni física cambia (el diff desde la base son 9 archivos: el grabador, su test, una línea de `AppBootstrap` y evidencia). Defaults `207da8f2c636`, SimulationKey `166a96e319c7`, RallyParams `249979628e7c`.

## Desvíos y decisiones a revisar

1. **Interruptor de prueba `IncludeAutopilot` (público, estático, apagado por defecto; desde la ronda 2 solo existe en el editor y en builds DEV, y se excluye del jugador de producción).** (a) pide un partido con piloto automático con el grabador encendido, y §8.6 dice que el piloto no graba; sin una costura de prueba, (a) sería vacío (no grabaría nada). Con la costura apagada, §8.6 se cumple, y un test lo demuestra. No es una pregunta de producto: es un mecanismo de prueba. Se deja a la revisión decidir si prefiere otro.
2. **Memoria.** Los 7,1 MB se aceptaron en #154 y aquí se reservan de forma perezosa. No se adelgazó el búfer: la medición en el iPhone (sin build en esta PR) sigue pendiente, como dice la spec.
3. **Tope de 40 s.** En el partido de piloto automático con la semilla 3, el mejor punto dura 46 s y pierde su principio. Con humanos reales se verá; no es un defecto del grabador (§6 lo acepta).
4. **Puntos sin ganador** (falta del sistema): se cuentan como en «Golpe del partido» (`humanWon=false`) y pueden quedar como «rally más largo». Sin regla expresa en §3; borde que la revisión de Codex dejó abierto. (El desfase del número de punto por el piloto a mitad de partido ya no existe: ese partido no graba.)
5. **Colores y grosor de la estela** (Perfecto, fallo) no se graban: el `ReplayBuffer` solo tiene encendido y alfa. Si el PR 4 los quiere, habrá que ampliar el búfer.
6. **`dt` en el juego:** el anillo guarda `Time.unscaledDeltaTime` acotado a 0,25 s para que un tirón (la app en segundo plano) no desplace el anillo, pero la cola de 1 s se mide con el tiempo real sin acotar (ronda 2, hallazgo 2); se salta el cuadro con el reloj en pausa. `LateUpdate` solo llama a `Tick(float)`, que los tests alimentan con saltos de cuadro; el orden de ejecución 1000 no se prueba en vivo.
7. **Presupuesto de CPU (<0,1 ms/cuadro) y memoria en el iPhone:** no medidos (sin build, según el brief).

## Autoría y revisión

Implementó Claude (Sonnet). Revisión independiente: pendiente (Codex, en solo lectura, a cargo de SC-PM). Este informe no es una revisión.

## Ronda 2: cambios pedidos por la revisión cruzada de Codex (CAMBIOS SOLICITADOS sobre `1b503d6`)

Revisión en `~/sc-briefs/2026-12-06-revision-cruzada-repeticion-pr3-resultado.md`. Seguimiento en `~/sc-briefs/2026-12-06-repeticion-pr3-cambios.md`. RED 2 en `docs/validation/evidence/2026-12-06-repeticion-pr3/red2/`; GREEN 3 en `.../green3/`; gates en `.../gates2/`.

1. **Hallazgo 1 (bloqueante), piloto/Demo a mitad de partido: atendido.** `ReplayRecorder` vigila `rally.Autopilot` en cada cuadro (y al empezar cada punto) y recuerda por partido si se usó, como el HUD. Encenderlo durante un punto humano descarta ese punto y toda selección y cierra el resto del partido; apagarlo en un partido iniciado con piloto no habilita grabar; un partido nuevo o una revancha empieza limpio. Tests nuevos (RED por aserción en el RED 2): `Demo_SwitchedOnDuringAHumanPoint_…`, `Demo_SwitchedOnAfterAPointWasKept_…`, `Demo_SwitchedOff_InAMatchStartedWithIt_…`. El test `TheAutopilotAndDemo_AreNotRecorded_UntilTheyAreSwitchedOff` esperaba lo contrario (grabar al apagar el piloto); es un test mío de esta PR, no uno existente de `main`, y se reemplazó por `TheAutopilotAndDemo_AreNotRecorded_FromTheStartOfAMatch` (con una guarda no vacía: un partido nuevo con el piloto apagado sí graba).
2. **Hallazgo 2 (bloqueante), cola de 1 s real: atendido.** La cola de 1 s se mide con el reloj real; solo el delta guardado en el anillo se acota a 0,25 s. `LateUpdate` pasa por `Tick(float)`. (En la ronda 3 la cola pasó a medirse desde el evento, ver abajo.) Tests nuevos (RED por aserción): `TheTail_NeverRecordsPastOneRealSecond_EvenAfterAFrameJump` (0,9 s dentro de la cola y luego 0,3 s: cierra, sin cuadro nuevo) y `TheTail_ClosesOnABigJumpRightAfterTheEnd` (un salto de 1,2 s).
3. **Hallazgo 4 (baja), hueco de L3: atendido.** Test nuevo `RecordedTrailFlagAndAlpha_AfterTheRingWrapped_…`: patrón de estela con períodos 7 y 13 (no dividen `CapacityFrames`), 200 cuadros comparados con `AssertLive` tras reutilizar ranuras, con una cuenta «no vacío» de que cada cuadro difería del anterior ocupante. Prueba de que cierra el hueco: con una mutación que escribe la estela solo en la primera vuelta, el test viejo de L3 pasa y el nuevo falla (`red2/`). Las mutaciones no están en ningún commit.
4. **Hallazgo 3 (baja), `IncludeAutopilot` global: atendido sin riesgo.** Sigue siendo una propiedad estática, pero con `#if UNITY_EDITOR || SQUASH_DEV`; en el jugador de producción es una constante `false`. Mismo precedente que `RallySim.ForMobilityTrial`. No cambia comportamiento ni criterios. No pasó a `internal` porque el ensamblado de tests de runtime no tiene `InternalsVisibleTo`.
5. **Transposición Expected/But was: corregida** en este informe y en `green/README.md`.

**Intermitencia de (a), sin cambios en la lectura.** Codex la atribuye al origen de reloj real del arnés heredado (`ZPointReactionPoseTests.cs:364-444`), no al grabador, y recomienda no repetir (a) hasta pasar. No se modificó el arnés ni la comparación. Registro de todas las corridas de (a) con esta lógica: GREEN 1 pasa; GREEN 2 falla (índice 339); gate de PlayMode pasa; RED 2 falla (índice 231); GREEN 3 falla (mismos valores e índice 339 que GREEN 2). Dato nuevo: en las corridas filtradas la falla es reproducible con la misma firma; en el gate completo (a se ejecuta mucho después de arrancar el editor) pasó. **Pendiente de decisión de SC-PM/SC-Lead** (por ejemplo, fijar el mismo origen de reloj en ambos brazos en el arnés, en otra PR).

## Ronda 3: re-revisión de Codex sobre `ac9cfca` (CAMBIOS SOLICITADOS, 2 bloqueantes)

Resultado en `~/sc-briefs/2026-12-06-re-revision-repeticion-pr3-resultado.md`; seguimiento en `~/sc-briefs/2026-12-06-repeticion-pr3-cambios2.md`. RED 3 (`89bb607`) en `.../red3/`; GREEN 4 en `.../green4/`; gates en `.../gates3/`.

1. **Demo tocado después de `MatchOver` (bloqueante): atendido.** `WatchPilot` ignora la fase `MatchOver`: el piloto que se enciende en la pantalla de resultado no pudo haber jugado ese partido, así que `Tally`, `Best` y `Current` se conservan. Un partido nuevo o una revancha respeta el estado de Demo de ese momento (si está encendido en `RallyStarted`, el partido queda fuera; si no, graba). Un piloto observado durante el juego (incluida la pausa entre puntos de un partido en curso) sigue excluyendo el partido, como en la ronda 2. Tests (RED por aserción en el RED 3): `Demo_SwitchedOnAfterTheMatchEnded_KeepsTheReplayOfAHumanMatch` y `AfterAHumanMatchEnded_ARematchAndANewMatch_FollowTheNewStateOfDemo`.
2. **Tiempo de cola anclado a `PointEnded` (bloqueante): atendido.** Al llegar `PointEnded` se guarda `ReplayRecorder.Now()` (tiempo real sin escala, reemplazable por tests como `PointEndFreeze.Now`); cada `Capture` cierra la cola si `Now()-evento > 1 s`, **antes** de mirar la pausa, y solo entonces graba. (i) Una pausa de cabecera no la estira: pasada 1 s real, cierra aunque el reloj siga pausado, y el primer cuadro tras reanudar no se graba. (ii) `PointEnded` ocurre en `Update`; en el `LateUpdate` del mismo cuadro la cola vale ≈0 s, así que un tirón anterior al evento ya no la cierra ni omite la reacción. El delta acotado (0,25 s) se usa solo para el tiempo guardado. Tests (RED por aserción): `TheTail_ClosesWhenOneRealSecondPassesDuringAPause_…` y `TheTail_IsNotChargedTheFrameDeltaThatPrecedesTheEvent`; los dos tests de cola de la ronda 2 ahora avanzan el reloj inyectado junto con los `Tick` (siguen siendo RED→GREEN de la ronda 2).
3. **Arnés de mis tests:** `ZReplayRecorderTests` ahora avanza `ReplayRecorder.Now` con cada paso simulado y separa `SimStep` de la captura. No se tocó el arnés heredado de (a) ni su comparación.

**Observaciones no bloqueantes de Codex, registradas sin cambio:** `IncludeAutopilot` estática en editor/DEV con riesgo residual si una interrupción deja el test sin teardown (la fixture la reinicia al entrar y salir); la detección del piloto es por muestreo (cada cuadro y al empezar cada punto) y no certifica cambios entre muestras; el tope de 40 s se aplica al tiempo guardado (con tirones puede abarcar más tiempo de pared); sigue abierta la elegibilidad de un rally sin ganador en el fallback «rally más largo» (§3 sin regla expresa).

**(a):** historial completo en `.../green4/README.md`. Pasó en GREEN 4 y falló en RED 3; sin cambios en el arnés ni la comparación.

## Ronda 4: ronda 3 de Codex sobre `fb4afd8` (CAMBIOS SOLICITADOS, 1 bloqueante)

Resultado en `~/sc-briefs/2026-12-06-re-revision2-repeticion-pr3-resultado.md`; seguimiento en `~/sc-briefs/2026-12-06-repeticion-pr3-cambios3.md`. RED 4 (`0391705`) en `.../red4/`; GREEN 5 en `.../green5/`; gates en `.../gates4/`.

1. **Contacto fuera del plazo de 1 s (bloqueante): atendido.** `ContactRaised` llega en `Update`, antes de que `LateUpdate` cierre la cola, y el host puede seguir simulando tras `PointEnded`. `OnContact` aplica ahora el mismo corte que `Capture`: con la cola abierta y `Now()-tailEndAt > 1 s` el contacto no se guarda (`EventCount` no crece). Test (RED por aserción, esperado 11, fue 12): `AContact_InsideTheTail_IsRecorded_ButNotOnePastTheOneSecondDeadline_EvenBeforeLateUpdate`, con control positivo (un contacto a 0,4 s del evento sí se guarda). Entrega el evento invocando el delegado del host por reflexión, como lo hace `BallSimulationHost.cs:103`, con `ReplayRecorder.Now` inyectado.
2. **Precondición del test del tirón (no bloqueante): atendido** solo agregando aserciones: la fase es `PointOver` o `MatchOver` y hay exactamente un evento `PointEnd` grabado.
3. **(a):** falló en RED 4 y en GREEN 5 (mismo índice 231 y misma firma; en GREEN 5 el par de valores aparece invertido). Sin cambios en el arnés ni la comparación.

## Ruido conocido de la prueba (a)

`Simulation_Starts_Ends_AndMetrics_AreIdentical_WithTheRecorderOnAndOff` (a, aislamiento del grabador encendido/apagado) muestra una **diferencia observada** de ≈1,4e-11 ms en `DeltaMs` **en corridas filtradas**: 1 ulp de un double en el rango 64–128 s convertido a ms (`1,4210854715202004e-11`); en los dos pares observados son 4000 y 2000 ulps de `DeltaMs`.

**Hipótesis, no causa demostrada.** La que mejor explica la firma, respaldada por la evidencia y por Codex, es el redondeo del reloj real del arnés heredado (`ZPointReactionPoseTests`, `Host.LaunchRealTime`, `ZPointReactionPoseTests.cs:364-444`). Codex reprodujo la firma con un ejemplo numérico, sin reconstruir el lanzamiento observado. Tampoco se descartó el grabador: su trabajo síncrono podría desplazar la hora de pared que lee el host en un lanzamiento posterior (ver «Falló (a) en GREEN 2» más arriba y `docs/validation/evidence/2026-12-06-repeticion-pr3/green/README.md`).

- **Firma:** dos listas de 653 líneas de métricas; los XML muestran el **primer índice distinto** (no que las demás líneas coincidan): el 339, con `28.37042684636515` frente a `28.37042684637936`. En otras corridas el índice es 231 (`−37.175340912682489` frente a `−37.175340912668278`) y los valores de apagado/encendido aparecen intercambiados (p. ej. en GREEN 5 respecto de RED 4).
- **Historial de las corridas de (a)** (detalle en `docs/validation/evidence/2026-12-06-repeticion-pr3/`):

| Corrida | (a) |
|---|---|
| GREEN 1 | pasa |
| GREEN 2, RED 2, GREEN 3, RED 3 | fallan (corridas filtradas) |
| GREEN 4 | pasa |
| RED 4, GREEN 5 | fallan |
| Gates completos 1–4 (`gates/` a `gates4/`) | pasan (EditMode y PlayMode completos) |

- **El bloque de (a) es idéntico byte a byte** al de `1b503d6` (comprobado sobre el método de test): ni la prueba ni su comparación cambiaron en ninguna ronda.
- **Decisión del PO (6 dic, 12:00):** «No toquen producción; dejen documentado el ruido de la prueba (a)». No se toca producción ni el arnés; se descartó la costura propuesta (`ReadRealTime` en `BallSimulationHost`). Registro literal en [`docs/reviews/2026-11-18-po-approvals.md`](2026-11-18-po-approvals.md) (entrada del 6 dic).
- **Regla de lectura:** si (a) falla en un PlayMode completo, cuenta como fallo: no se declara verde ni se repite para obtener Pass. En corridas filtradas se informa tal cual.
