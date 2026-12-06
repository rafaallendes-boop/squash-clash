# Repetición del mejor punto — spec (borrador)

4 dic 2026. Base `main` `ce0c6c3`. Estado: **respondida por el PO el 5 dic** (§8); la pregunta 9, el 6 dic. Las respuestas no cambian la partición de §5. Diseño de Claude (Opus, subagente arquitecto, solo lectura); revisión de Claude no independiente (§2 de AGENTS). Solo documentación: sin código ni Unity.

Rutas: `R/` = `Assets/SquashClash/Runtime/`, `C/` = `Assets/SquashClash/Core/`, `T/` = `Assets/SquashClash/Tests/`.

## 1. Punto de partida

- Hoy «Golpe del partido» (#118) es una línea de texto: `C/Rally/StrokeOfTheMatch.cs:5-31` (Perfectos > dos paredes ganadores > voleas, mínimo 3), alimentada en `R/Rally/RallyHud.cs:333-342` y dibujada en `:585-606`.
- **Pelota:** única autoridad en el host; lo dibujado es `RenderPosition` (`R/Ball/BallSimulationHost.cs:26`, interpolado en `:118-125`). El historial de rollback dura 100–500 ms (`BallSimulationHost.Shot.cs:23-24`): no sirve para repetir.
- **Jugadores:** `PlayerBody` (`C/Rally/PlayerBody.cs:37-39`) avanza en el director (`R/Rally/RallyDirector.cs:412-438`) y se coloca con `PlaceholderPlayers.Place` (`R/App/PlaceholderPlayers.cs:15`). **No queda historial**, y `point-end` (#131) no guarda posiciones.
- **Pose:** `CharacterView` arma la figura en código cada cuadro, sin Animator (`R/Visual/CharacterView.cs:11-14`, `:88-122`, `:201-207`); encima escriben `PointReactionPose` (orden 50) y `RacketGreetingPose` (orden 60).
- **Cámara:** fija por defecto. La repetición **no mueve la cámara principal**.

## 2. Captura: grabar lo dibujado, no re-simular

La re-simulación se descarta: el golpe humano depende de la hora real vía `ClockMap` (zona protegida de Codex, §4), el reloj determinista no está fusionado (`origin/feat/reloj-determinista` solo tiene RED), exigiría una segunda autoridad de la pelota (§3) y las poses suavizan con el dt de cada cuadro.

`ReplayRecorder` (solo vista): `LateUpdate` con `[DefaultExecutionOrder(1000)]`, después de cámara y poses 50/60. Lee transforms y nunca escribe en el juego (precedente: `R/Visual/PointEndFreeze.cs`).

- Por cuadro: dt; posición de la pelota y si está oculta; por figura, raíz + TRS local de 15 piezas + estela (encendida, 8 puntos, alfa).
- Eventos: contacto (superficie, velocidad), golpe humano (Perfecto, volea, dos paredes), swing del rival, fin del punto.
- Búfer circular, estructura de arreglos reservada una vez, tope **40 s**; dos búferes (actual y mejor) intercambiados en O(1) al cerrar el punto.
- Graba solo con `rally.Active && Match!=null`, desde `RallyStarted` hasta ≤1 s después de `PointEnded` (entra la congelada y la reacción).
- Presupuesto: ≈1,1 KB/cuadro × 60 fps × 40 s ≈ 2,6 MB por búfer, **≈5,3 MB total**, 0 B de GC por cuadro, **<0,1 ms/cuadro** medido en el iPhone.
  - **Nota del líder técnico (5 dic, PR 2):** el `ReplayBuffer` implementado guarda también la escala de cada pieza, así que ocupa 1475 B por cuadro: 3,55 MB por búfer y 7,1 MB en total, por encima de los ≈5,3 MB estimados. Se acepta para el PR 2. Si hace falta adelgazarlo, se decide en el PR 3, con la medición en el iPhone. Ni el diseño ni los criterios cambian.
- No toca timing, contrato, física, `DefaultPreset.json`, RallyParams ni hashes de §5.

## 3. Mejor punto

Clase pura `C/Rally/BestPoint.cs`, conteo por punto con las mismas reglas y la misma puerta que `StrokeOfTheMatch` (`RallyHud.cs:335-341`). Orden lexicográfico, sin umbrales nuevos (propuesta, sujeta a §7):

1. ganó el humano; 2. Perfectos; 3. terminó en dos paredes ganador; 4. voleas; 5. golpes del punto (`PointResult.Shots`); 6. empate → el más tardío.

**Respuesta del PO (5 dic):** solo cuentan los puntos que ganó el humano, con ese orden. Si el humano no ganó ningún punto, se muestra el rally más largo del partido, lo haya ganado quien sea, con el rótulo «Rally más largo» en vez de «Mejor punto».

Nota: el dos paredes ganador salió 0 de 35 en escena (spec Golpe §5.3), así que (3) casi no decide.

## 4. Reproducción

Capa en `Main.unity` construida en código (patrón `AppBootstrap.cs:284-304`), sin escena nueva.

- `ReplayStage`: pelota copia (malla y material compartidos, como `RivalServeRitualView.cs:17-28`); figuras `Instantiate` de cada «Figure» bajo padre inactivo, quitando `CharacterView`, `PointReactionPose` y `RacketGreetingPose` antes de activar; sombra vía `LegibilityAids.StandIn`.
- `ReplayPlayer`: cabezal en tiempo real × velocidad (1× o 0,5×), lerp/slerp, contactos con `AudioScape.BallContact`. Oculta pelota y figuras vivas (hace falta `PlaceholderPlayers.SetHidden`). No llama al director, al host ni al controlador.
- Entrada: botón «Ver repetición» (`match-result-replay`) en `MatchOver`, solo si hay mejor punto; por espacio (fila DEV ≈324 de 330 u), en línea propia bajo «Golpe del partido». Durante la repetición: «REPETICIÓN · Punto N · K golpes», «Cámara lenta», «Saltar»; al terminar vuelve la tarjeta.

## 5. Partición en PRs (cada una con tests en verde y hashes de §5 sin cambio)

1. **Esta spec** (solo documentación), con las respuestas del PO.
2. **Core puro:** `ReplayBuffer` y `BestPoint`. EditMode: anillo conserva los últimos N; interpolación y recorte; `Append` sin asignación (`GC.GetAllocatedBytesForCurrentThread`); tabla del orden lexicográfico; reglas del conteo; `Reset`.
3. **`ReplayRecorder` sin interfaz**, interruptor DEV `Enabled`. PlayMode: (a) aislamiento: partido con piloto automático con grabador encendido y apagado da mismos `Ends`, `Starts` y métricas (harness de `T/PlayMode/ZPointReactionPoseTests.cs:402-444`); (b) cuadro grabado = pose viva; (c) mejor punto = observador independiente; (d) reinicio en revancha, partido nuevo y `StopMode`, sin grabar en práctica; (e) 0 B de GC por cuadro.
4. **`ReplayStage` + `ReplayPlayer`** con disparo DEV. PlayMode: cuadro k del muñeco = cuadro k grabado; vistas vivas se ocultan y restauran; reproducir no cambia `Phase`, `Match`, `LaunchId`, `host.Current` ni líneas de métricas; 0,5× dura el doble; sin colliders ni componentes de juego; sin mallas ni materiales sueltos.

   > **Nota (interpretación, 6 dic; decisión de SC-Lead, no del PO):** el criterio «reproducir no cambia las líneas de métricas» se aplica a la reproducción misma. Los botones DEV siguen escribiendo sus dos líneas `dev-control` (convención `DevControlLog`; el disparo no existe en prod). La evidencia es el test existente: cada clic agrega exactamente dos líneas, y reproducir o cortar no agrega ninguna. El enunciado del criterio no cambia.
5. **Botón y capa** (front de Claude con `/frontend-design`). PlayMode: `AssertFits` en todos los perfiles de `ZDeviceFixture`; botón oculto sin mejor punto; «Saltar» devuelve la tarjeta intacta.
6. Opcional: efectos desde eventos y cámara lenta automática en el último golpe.

Puertas: EditMode, PlayMode y check-release en el Mac del PO; AutoQA como evidencia (no obligatoria: no toca timing, gesto ni contrato).

## 6. Riesgos

- `RivalServeRitualView.cs:37` llama `ballView.SetHidden(Showing)` cada cuadro y desharía el ocultamiento: `BallView` debe llevar motivos de ocultamiento separados.
- En `MatchOver` el juego sigue debajo (saludo, cuerpos): al salir se ve el estado vivo.
- El salto visual del rollback (`ShotApplyResult.JumpMeters`) aparece tal cual.
- Puntos de más de 40 s pierden el principio.
- La repetición se pausa si la app pasa a segundo plano.
- El test de aislamiento depende de la binada hasta que se fusione el reloj determinista.

## 7. Preguntas para el PO

1. ¿Solo puntos ganados por el humano? ¿El largo del rally pesa más que los Perfectos?
2. Si el humano no ganó ningún punto: ¿sin repetición o el rally más largo?
3. Botón: ¿línea propia, «Golpe del partido» tocable, o repetición automática antes de la tarjeta?
4. Cámara lenta: ¿interruptor o automática en el golpe final?
5. ¿Suenan contactos y jingle? ¿Baja la música?
6. ¿Cuentan partidos con piloto automático y la Demo?
7. ¿El botón se habilita solo después del saludo de raquetas?
8. ¿Métrica `replay` en `UserMetrics`?
9. Exportar o compartir video queda fuera de alcance: ¿confirmado?

## 8. Respuestas del PO (5 dic 2026)

El PO respondió en el chat con Claude, con la opción recomendada en cada caso:

1. **Mejor punto:** solo los puntos que ganó el humano, en el orden de §3 (Perfectos, dos paredes ganador, voleas, golpes del punto y, si hay empate, el más tardío).
2. **Sin puntos ganados:** se muestra el rally más largo del partido, con el rótulo «Rally más largo».
3. **Entrada:** el botón «Ver repetición» (`match-result-replay`) va en una línea propia, bajo «Golpe del partido».
4. **Cámara lenta:** un botón «Cámara lenta» a 0,5×, que se enciende y apaga durante la repetición. La cámara lenta automática en el golpe final queda para la PR 6, que es opcional.
5. **Sonido:** suenan los contactos de la pelota, la música baja de volumen mientras dura la repetición y el jingle de fin no se repite.
6. **Piloto automático y Demo:** no cuentan. No graban ni muestran el botón.
7. **Botón:** se habilita solo después del saludo de raquetas.
8. **Métrica:** se agrega una línea aditiva `replay` en `UserMetrics` por repetición: si se abrió, si se saltó o se vio entera, y si se usó cámara lenta.
9. **Exportar o compartir video:** el 5 dic el PO no marcó la confirmación. El 6 dic la confirmó en el chat con Claude: «Si fuera de alcance». Exportar o compartir la repetición como video queda **fuera de alcance**.

Estas respuestas no cambian umbrales, criterios ni hashes, y no autorizan fusiones ni instalaciones fuera de AGENTS §2 y §8.
