# Spec: puntos por lado al final del partido (15 dic 2026)

**Estado:** aprobada. Rafael aprobó los criterios CA-1 a CA-14 y las decisiones P1 a P13 el 15 dic 2026, con CA-14 en la redacción de la revisión r7 de Codex. Las citas literales y el detalle están en §14.
**Autoría:** Claude Opus (claude-opus-5-5), por encargo de SC-PM. Es solo la spec: sin código, sin tests, sin Unity.
**Revisión:** Codex hizo la revisión cruzada r1 sobre `57e4da2b` y pidió cambios ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7749801997)); la respuesta está en §8. Hizo la r2 sobre `d68fbff9` y volvió a pedir cambios ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7750104435)); la respuesta está en §9. Hizo la r3 sobre `b1418de1` y pidió cambios otra vez ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7750480107)); la respuesta está en §10. Hizo la r4 sobre `e2ee7459` y pidió cambios ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7750796707)); la respuesta está en §11. Hizo la r5 sobre `647d5c83` y pidió cambios ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7751701300)); la respuesta está en §12. Hizo la r6 sobre `18e5d0c8` y pidió cambios ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7755218604)). Esta versión los atiende; la respuesta a cada hallazgo de r6 está en §13.
**Base:** `origin/main` en `59301ae7`, que incluye #226 (merge `28b8f80f`).
**Origen:** el 15 dic a las 17:51 (Chile) Rafael dijo, literal: «Perfecto. Avanza en esas mejoras. Empieza a desplegar.». SC-Lead priorizó esta mejora en tercer lugar: «Estadísticas por lado: puntos ganados con drive y con revés al final del partido, sobre #226. Cualquier umbral queda para Rafael.». La idea de la línea es de SC-Creativo y la de los porcentajes, del Game Designer.
**Citas de origen sin verificar.** Las dos citas anteriores (la de Rafael y la de SC-Lead) y las atribuciones a SC-Creativo y al Game Designer se copiaron del encargo de SC-PM (`sc-briefs/2026-12-15-stats-lado-brief.md:9-12`, local y no versionado), que las transmite. No hay un registro primario enlazable: ni el mensaje de Rafael ni el de SC-Lead están en el repositorio ni en otro registro verificable. La misma cita de Rafael aparece en `docs/superpowers/specs/2026-12-15-devolver-reto.md:11` (en `origin/main`), que también la toma de un encargo de SC-PM, así que no es una fuente primaria. Lo único versionado es la tarea en la cola: «Puntos por lado en porcentaje», en `docs/roadmap.md:89` (§«Después de TestFlight», ya en la base `59301ae7`), sin ninguna de las dos citas. Por eso las dos citas quedan como **no verificadas**. No cambian ningún CA ni ninguna P.

Las rutas de código se entienden bajo `Assets/SquashClash/`.

## 1. Contexto: qué hay hoy

### 1.1 La línea «Tus puntos» de la tarjeta de resultado (#144)
- `Core/Rally/PointSummary.cs:5-37` cuenta en memoria los puntos del jugador de un partido en tres categorías: largos, cortos y errores del rival. Usa las mismas cadenas que la métrica `point-end` (`Core/Rally/PointEndFields.cs:10-23`). Solo sirve para mostrar: ninguna regla del juego la lee.
- `OnPoint(winner, cause, bounce)` (`PointSummary.cs:25-34`) ignora los puntos que no gana el humano. `Line` (`:12-22`) arma «Tus puntos: {0}» (`Core/Localization/LocStrings.cs:103-109`).
- En `Runtime/Rally/RallyHud.cs`:
  - el campo está en `:37`;
  - la tarjeta `match-result-card` se arma en `:168-191`, con sus hijos en este orden: `match-result-head`, `-last`, `-summary`, `-duration`, `-longest`, `-highlight`, `-record`, la línea del Reto, los botones y la fila del Reto;
  - el conteo se reinicia por `MatchScore` en `SyncStrokes` (`:396`) y se alimenta en `OnStrokePointEnded` (`:419-431`);
  - se muestra al terminar el partido (`:724-751`, en particular `:740`), solo con `ExtendedCardOn` (`:21`). Esa tarjeta es común a todo partido con resultado: partido rápido, Reto y Camino a Los Ángeles.
- La capa `match-result` (`RallyHud.cs:168`, estilo `.sc-result-layer` y `--compact` en `Runtime/Resources/Visual/Hud.uss:263-268,302`) es una columna con `justify-content: flex-end`: la tarjeta queda abajo. La píldora de repetición vive fuera de la tarjeta (`BuildReplayRow`, `RallyHud.Replay.cs:33-45`), con `position: absolute; top: 0` (`Hud.uss:324`).

### 1.2 Oráculos vigentes sobre la tarjeta (no se tocan)
- `Tests/PlayMode/ZPointSummaryTests.cs:140` compara el texto exacto de `match-result-summary` con «Tus puntos: …».
- `ZPointSummaryTests.cs:212-215` exige que `match-result-summary` vaya justo después de `match-result-last` y que `match-result-duration` vaya justo después de `match-result-summary`, entre los hijos de la tarjeta.
- `ZPointSummaryTests.cs:197-236` (criterio (d) de #144) mide el encaje en los **seis** tamaños de `ZDeviceFixture.Phones` (`Tests/PlayMode/ZDeviceFixture.cs:30-41`) por los tres estilos de rival de `Styles` (`ZPointSummaryTests.cs:30`), con el récord de cuatro partes (b3) y el de cinco partes (c).
- `ZPointSummaryTests.cs:312-340` (criterio (e)) compara la transcripción de métricas de dos corridas del mismo código, con `ExtendedCardOn` apagado y encendido. Enmascara marcas de tiempo, `matchId` y campos de reloj (`:345-369`), con una tolerancia de 1e-6 ms (`:26-28`).
- `Tests/PlayMode/ZReplayButtonTests.cs:204` compara **la lista exacta de descendientes con nombre** de `match-result-card` con el árbol de `main` más la fila del Reto. `ZReplayButtonTests.cs:104-110,272-283,494-498` toma una foto de toda la capa `match-result` (nombres, clases, textos, visibilidad y posición) y la compara antes y después de ver la repetición.

Otras comprobaciones vigentes sobre la capa `match-result`, que tampoco se tocan (las cita la revisión r2):
- `ZReplayButtonTests` abre el resultado con `autopilot=false` y sin golpes del humano (`:64-80`): en esas fotos el humano no tiene puntos con lado.
- `Tests/PlayMode/ZRacketGreetingTests.cs:374-401` compara, al activar el saludo con raqueta, los textos y el `display` de toda la capa, el **número de elementos del árbol raíz** y las cajas de la tarjeta y de sus botones.
- `Tests/PlayMode/ZChallengeTests.cs:274-316` y `Tests/PlayMode/ZCareerLayoutTests.cs:122-144` comprueban el encaje de la capa con el Reto y con «Siguiente etapa», en los seis teléfonos y en los dos idiomas, y que la tarjeta no tape `boot-header`. `AssertFits` (`ZDeviceFixture.cs:137-163`) exige que cada texto y cada botón visibles de la capa quepan en la zona segura, pero solo comprueba solapamientos **entre botones**.
- **«Copiado» del Reto.** Es un `Label` hijo de la tarjeta (`match-result-copied`), solo existe en la tarjeta con el botón del Reto y se ve 2,5 s tras compartir (`RallyHud.Challenge.cs:30,39-46,56-60`). Flota sobre el borde superior de la tarjeta: `position: absolute; top: -40px; height: 32px; left: 15%; right: 15%` (`Hud.uss:321`). Ocupa la franja que va de 40 a 8 unidades por encima del borde superior de la tarjeta, según el estilo; la medida que manda es la de `worldBound` (CA-10(b)).

### 1.3 El lado de cada golpe del humano
- **Lado geométrico.** `StrokeSide { Drive, Backhand }` está en `Core/Shot/BodyFrame.cs:5`. `BodyFrame.SideFor(ball)` (`:17`) da `Drive` si `ball.x <= body.x` para un diestro. En la física el humano es siempre diestro (`BodyFrame.From` pasa `rightHanded=true`, `:13-16`).
- **Mano elegida.** «Mano: diestro/zurdo» (`Runtime/Visual/Handedness.cs:7-13`, se cambia en `FirstRunFlow.cs:866`) es solo visual en la física, pero **elige qué atributo actúa**. El lado dibujado cruza el brazo: para el diestro, el `Backhand` geométrico es su revés; para el zurdo, lo es el `Drive` geométrico (`Core/Players/PlayerTraits.cs:59-66`, `Runtime/Shot/SwingView.cs:89`). `FatigueArm.ForSide` (`Core/Shot/FatigueArm.cs:21-26`) aplica el rating `Forehand` o `Backhand` según ese lado dibujado. El director pasa `Handedness.Left` en cada golpe (`Runtime/Rally/RallyDirector.cs:429-430`).
- **Lado que aplicó los atributos.** `CausalQuality.Solve` y `SolveBoast` (`Core/Shot/CausalQuality.cs:95` y `:112`) calculan `arm.ForSide(body.SideFor(contact))`. Usan el cuerpo en el paso de contacto (`ShotController.cs:332`: `reference.BodyAt(contact.Step)`, con `reference = UsedCausalReference ?? CausalReference`) y el punto de contacto real.
- **Lado que queda escrito.** `ShotRecord.Side` (`Core/Shot/ShotRecord.cs:53`, un `string`) sale del contacto **planeado**: `Plan.Side` (`ShotController.cs:445`) o, en una volea, el plan de volea (`:289`). Se calcula en `PStar`, el punto del plan (`Core/Shot/ContactPlanner.cs:54`). El registro también guarda el contacto real: `ContactX/Y/Z` en `FillSolution` (`ShotController.cs:393-396`) y `ContactStep` en `FillDecision` (`:447-450`). `UsedCausalReference` es público (`:67`), apunta al de volea cuando hay volea (`:284`) y se limpia al empezar cada recepción (`:143`).
- **Lado que se dibuja.** `SwingView` toma la pose del lado **planeado**: `SwingIntent` lleva `used.Side` (`ShotController.cs:285`, `SwingView.cs:115-120`) y la presentación lleva `record.Side` (`Core/Shot/ShotPresentation.cs:44-46`, `SwingView.cs:128`). En el rally, el impacto se ancla al punto real de contacto (`SwingView.cs:132-134`). Si la pelota cruza la línea del cuerpo entre `T*` y el contacto real, la pose puede mostrar un lado y los atributos actuar con el otro.

### 1.4 Qué golpes acepta el juego
- `ShotController.ShotResolved` (`:119`) entrega el registro con `Applied` del host (`:398-416`). Lo escuchan el HUD (`RallyHud.cs:131`, `:411-418`) y el director (`RallyDirector.cs:140`, `:396-404`), con **filtros distintos**:
  - HUD: `rally.Active && rally.Match != null && Phase == HumanReception` (`RallyHud.cs:414`);
  - director: `Active && Phase == HumanReception && record.LaunchId == flightLaunchId` (`RallyDirector.cs:398`).
- El director guarda el registro y **después**, en `Tick`, acepta o rechaza el contacto: `PointRules.RacketContact(PlayerId.Human)` (`RallyDirector.cs:491-509`, aceptación en `:498`). Un `Applied` rechazado suma `SystemFaults` y no es golpe.
- `PointRules.RacketContact` (`Core/Rally/PointRules.cs:143-147`) incrementa `Shots` y fija `Striker`. `Begin` y `BeginServe` (`:107-118`) los reinician. `PointResult` (`RallyDirector.cs:16-24`, creado en `:623-638`) entrega el ganador, la causa y el total de golpes, pero **no** el último contacto humano aceptado. `Rules.Striker` dice quién actuó último: puede ser el sacador o el rival.
- **Demo.** El piloto automático encola órdenes sin toque y sin `SideAim` (`RallyDirector.cs:481-488`), así que no hace dos paredes. Con la volea elegida por toque (volea v2, el modo por defecto: `HumanVolleyMode = 3`, `RallyParams.cs:72`), el controlador descarta la volea que ningún toque eligió (`ShotController.cs:280-282`). Por eso, **con esa configuración, un partido de Demo no produce voleas ni dos paredes del humano**. El modo DEV de volea v1 usa un plan sin selector (`RallyDirector.cs:337-347`, `ShotController.cs:280-284`), y en él la Demo sí puede volear.
- **Cuándo se acepta, dentro de un mismo `Tick`.** Si `RacketContact(PlayerId.Human)` acepta el golpe, el director pasa a `RivalReception` y llama a `PlanRival()` y a `TickRival()` en el **mismo** llamado (`RallyDirector.cs:498-504`). Ese `TickRival` puede golpear por el rival y relanzar (`:603-616`, con `Rules=committed.Clone()` en `LaunchToHuman`, `:362`) o cerrar el punto y emitir `PointEnded` (`:620-621,623-638`) antes de que vuelva el `Tick`. Una lectura de `Rules` hecha por el test **después** del `Tick` puede, entonces, no ver al humano como `Striker`.
- **El corte por `MaxShots` deja candidatos sin evaluar.** `Tick` revisa `committed.Shots >= Params.MaxShots` **antes** de entrar en `TickHuman` (`RallyDirector.cs:417`). Si el último contacto aceptado fue del rival, ese contacto relanzó hacia el humano (`:603-616`). Un `Applied` de ese lanzamiento publicado antes del `Tick` siguiente (`ShotResolved` sale en `controller.ProcessPending()`, antes de `rally.Tick()`, como en `ZDeviceFixture.Drive`, `Tests/PlayMode/ZDeviceFixture.cs:116`) queda en `resolved`, pero el `Tick` corta el punto sin ganador y **nunca llama** a `RacketContact(PlayerId.Human)` para ese candidato. No es aceptado ni rechazado, y no suma `SystemFaults`. El corte y un rechazo del humano no pueden darse en el mismo punto: un rechazo no cambia `Shots` (`:507`) y, tras él, el humano no vuelve a recibir. `SystemFaults` también sube cuando las reglas rechazan un contacto del **rival** (`:618`). El límite por defecto es 200 (`Core/Rally/RallyParams.cs:28`) y el comentario del código dice que nunca se vio con timing humano; los tests lo bajan con `rally.SetParams(new RallyParams{MaxShots=…})` (`ZRallyDirectorTests.cs:62`, `ZPointEndFreezeTests.cs:84`).
- **Lo que sí da el código para contar golpes aceptados sin el código nuevo.**
  - Los contactos aceptados alternan siempre: `RacketContact` exige `who == ToHit` y después invierte `ToHit` (`PointRules.cs:138,143-147`). En un partido, `BeginServe` (`:118`) deja como primero en golpear al que resta, y el saque no es un `RacketContact`.
  - `PointResult.Shots` (`RallyDirector.cs:632`) es el total de contactos aceptados del punto y llega dentro de `PointEnded`.
  - El sacador del punto se lee en `RallyStarted`, como hace `FirstRunFlow.OnFirstMatchRallyStarted` (`FirstRunFlow.cs:1139-1142`). `Match.Server` cambia al adjudicar el punto.
  - Cada recepción del humano es un lanzamiento distinto del host (`LaunchToHuman`, `RallyDirector.cs:357-359`), con su `LaunchId`. Durante el modo, `host.LaunchId` es igual al `flightLaunchId` privado del director: si difieren, `Tick` detiene el modo (`:412`).
  - Si un `Applied` se rechaza, el director suma `SystemFaults` y no le da la pelota al rival (`:507`). Por eso, en ese punto, el humano no vuelve a recibir.
- **El saque del humano no tiene lado.** El director lo lanza solo (`RallyDirector.cs:303`). El gesto únicamente elige `ServeType.Lob` o `ServeType.Drive` (`:233`), y ese `Drive` es un tipo de saque, no el lado del golpe. `PlayerAttribute.Drive` (`Core/Players/PlayerCatalog.cs:11`) es otro atributo del laboratorio DEV. Los identificadores nuevos usan `Forehand`/`Backhand` o `StrokeSide`, nunca un `Drive` suelto.

### 1.5 Perfiles, tanteo y geometría
- `PlayerProfile` (`PlayerCatalog.cs:16`) expone `Rating(PlayerAttribute)` (`:35`). El par `Forehand`/`Backhand` suma 100 (`:104-105`). En `Editor/PlayerSelection/Players.v1.json` (`59301ae7`): Completo 50/50, Fondista 50/50, **Definidor 65/35** y **Estratega 30/70**. El perfil del partido se identifica con `rally.MatchProfileId` (`RallyDirector.cs:56`; el HUD ya lo usa en `RallyHud.cs:404`).
- En español el juego dice «Drive» y «Revés» (`LocStrings.cs:26-27`, `trait.forehand` y `trait.backhand`); en inglés, «Forehand» y «Backhand».
- Un partido es un game a 7 **por dos de diferencia, sin tope** (`Core/Rally/MatchScore.cs:7,16-24`). El humano puede terminar con 0 puntos (0-7) o con más de 7 (por ejemplo 12-10).
- **Geometría.** Cerca del 70 % de los **golpes** del humano caen en el lado `Backhand` geométrico. El dato es el 70,62 % en Completo (`docs/validation/2026-12-15-a1/a1-M/sides.tsv:2-3`), y es el **lado planeado** de los contactos que el experimento incluye: `PlayerSideExperiment` toma `own.Contact.Side` del plan en cada decisión (`Tests/Experiments/EditMode/PlayerSideExperiment.cs:47-58`) y solo cuenta las recepciones con contacto, con plan existente y con vectores (`:148-151`). No es el lado del contacto real de P5(b) ni pasa por la mano. **No hay medición de puntos por lado.** Que los puntos se repartan parecido a 30/70 es una hipótesis. P8 la mide como dato, sin que el resultado cambie criterios.

### 1.6 Lo que falta (trabajo nuevo)
- Un registro, por punto, del lado del **último golpe humano aceptado por las reglas**, y un conteo de puntos por lado en el partido.
- Una fila en la tarjeta de resultado que no rompa los oráculos de §1.2 (P7).
- Un registro de referencia de métricas tomado sobre la base, para CA-11.

## 2. Alcance

**Dentro**
- Una fila a la vista del jugador, al terminar el partido, con los puntos que ganó por lado (Drive o Revés). El formato sale de P1, P4 y P6 y la ubicación, de P7.
- La regla de qué cuenta (P2) y de qué lado es cada golpe (P5).
- El destaque del lado fuerte del perfil (P3).
- Textos en español neutro, tuteando, y en inglés.
- Los tests de §3 y §4, con RED guardado antes de implementar.

**Fuera**
- Cualquier cambio de juego: física, solver, timing, contrato de contacto, reloj, gesto, IA del rival, `DefaultPreset.json`, `RallyParams` y atributos. Los hashes de §5 de AGENTS no cambian.
- La pose animada: si P5 elige el lado del contacto real, `SwingView` no se cambia para igualarla.
- Métricas: ningún campo ni línea nuevos (P10).
- Estadísticas entre partidos, récords, carrera y Game Center.
- Modos de práctica, que no tienen tarjeta de resultado de partido.
- Cambiar «Tus puntos» de #144 o cualquiera de los oráculos de §1.2.
- Umbrales. Si aparece alguno, lo decide Rafael.

## 3. Criterios de aceptación

Donde un CA depende de una P, lleva entre corchetes la opción recomendada. Si Rafael elige otra, el CA se reescribe y vuelve a revisión antes del RED. Con la eficacia de P1(c), CA-1, CA-4, CA-5 y CA-7 se reescriben enteros.

- **CA-1. Conteo puro (EditMode).** Una clase nueva de Core, sin Unity (por ejemplo `Core/Rally/SidePointTally.cs`), recibe:
  - el inicio de cada punto;
  - cada **candidato** del humano que el director evalúa, con su lado dibujado y con el valor que devolvió `RacketContact(PlayerId.Human)` (aceptado o rechazado). Un `Applied` que el corte por `MaxShots` deja sin evaluar (§1.4) no se entrega: no es aceptado ni rechazado;
  - el fin del punto, con su ganador.

  El filtro de entrega vive en esta clase: solo un candidato aceptado cambia el último lado. Cuenta solo los puntos que gana el humano y tienen lado [P2(b)]. Otro golpe aceptado en el mismo punto reemplaza al anterior. El inicio de un punto borra el lado pendiente. Un punto del rival, un punto sin ganador o un punto del humano sin golpe aceptado no suman a ningún lado; este último suma a «sin lado». Expone, además, cuántos candidatos aceptados y cuántos rechazados recibió en el partido (para CA-7). `Reset` deja todo en cero. Casos obligatorios:
  - un candidato rechazado no cambia el último lado, ni como primer candidato del punto ni después de uno aceptado;
  - un error del rival tras un golpe humano cuenta para el lado de ese golpe;
  - un saque humano directo queda «sin lado»;
  - una falta de saque del rival queda «sin lado»;
  - una volea y un dos paredes cuentan por su lado.
- **CA-2. Lado dibujado (EditMode).** Para las cuatro combinaciones (lado geométrico `Drive`/`Backhand` × diestro/zurdo), el lado mostrado coincide con el atributo que aplica `FatigueArm.ForSide` (`PlayerTraits.cs:64`). Diestro: `Drive`→Drive y `Backhand`→Revés. Zurdo: `Drive`→Revés y `Backhand`→Drive [P5(b)].
- **CA-3. Lado del contacto real (EditMode y PlayMode).**
  - (a) EditMode: la función de lado devuelve `BodyFrame.SideFor(contacto real)` con el cuerpo en `ContactStep`. Hay un caso construido de **cruce**: el plan da un lado y el contacto real, el otro. La función sigue al contacto real, no a `ShotRecord.Side` [P5(b)].
  - (b) PlayMode, partido de Demo con semilla fija: por cada golpe aceptado del humano, el lado geométrico usado es igual a `reference.BodyAt(record.ContactStep).SideFor(new Vector3(record.ContactX, record.ContactY, record.ContactZ))`. `reference` y la mano se capturan **dentro** del callback de `ShotResolved` de ese golpe (`UsedCausalReference ?? CausalReference` y `Handedness.Left`). El test informa cuántos golpes cruzaron de lado entre plan y contacto. Es un dato, sin umbral.
- **CA-4. Texto (EditMode).** En español «Por lado: Drive 67 % · Revés 33 %» y en inglés «By side: Forehand 67% · Backhand 33%» [P1(b), P7]. Los porcentajes son enteros y suman 100 [P6]. Los nombres salen de `trait.forehand` y `trait.backhand`. Se fijan con valores exactos 6/3, 1/0, 0/1, 1/7, 4/4, 1/2 y 9/3; el último es un tanteo por encima de 7.
- **CA-5. Muestras chicas (EditMode).** Sin ningún punto con lado (0 puntos, 0-7, o solo «sin lado»), la fila queda oculta. Con un solo lado se muestran los dos, con 0 % en el otro. No hay mínimo de puntos [P4]. Nada depende de que el partido termine en 7.
- **CA-6. Lado fuerte (EditMode y PlayMode).** La elección compara solo `PlayerProfile.Rating(Forehand)` con `Rating(Backhand)`, sin umbral [P3(b)]. Con **diestro y con zurdo**, el Definidor destaca «Drive», el Estratega destaca «Revés» y Completo, Fondista y `null`/referencia no destacan nada. En PlayMode se comprueba sobre la fila real que solo el elemento de ese lado lleva la clase de destaque (por ejemplo `sc-result-side--strong`).
- **CA-7. Cuadra con un recuento independiente (PlayMode).** El test hace su propio recuento, sin usar el código nuevo y **sin leer `Rules` después del `Tick`** (§1.4). Todo se lee dentro de los eventos, que el director emite de forma síncrona:
  - **Bucle propio.** El test avanza el partido con su propio bucle, igual que `ZDeviceFixture.Drive` (`Host.Advance`, `controller.ProcessPending()`, `rally.Tick()`, `ZDeviceFixture.cs:116`), y numera cada llamado a `rally.Tick()`. Al empezar cada llamado anota la fase del director y `app.Host.LaunchId`.
  - **En `RallyStarted`:** guarda el sacador del punto (`rally.Match.Server`) y `rally.SystemFaults`, y vacía la lista de candidatos del punto.
  - **En `ShotResolved`:** registra cada registro con `Applied` que pasa el mismo filtro del director (`RallyDirector.cs:398`): `rally.Active`, `rally.Match != null`, `rally.Phase == HumanReception` y `record.LaunchId == app.Host.LaunchId` (el `flightLaunchId` privado es igual a `host.LaunchId` mientras el modo sigue activo, §1.4). Guarda `LaunchId`, `AttemptId`, `ContactStep`, `ContactX/Y/Z`, `Side` y la referencia y la mano capturadas dentro del callback. Si un mismo `LaunchId` trae más de un `Applied` que pase el filtro, el test falla con los `AttemptId` en el mensaje: es una sorpresa, y se detiene (§2 de AGENTS).
  - **En `PointEnded`:** con `result.Shots` y el sacador calcula k, los contactos aceptados del humano en el punto. Como los contactos alternan y el primero es del que resta (§1.4): si sacó el rival, k = ⌈Shots/2⌉; si sacó el humano, k = ⌊Shots/2⌋. Sea n el número de `LaunchId` distintos de la lista del punto. El punto está **cortado por `MaxShots`** si no tiene ganador y `result.Shots >= rally.Params.MaxShots` (`RallyDirector.cs:417`, `:66`). Sea ΔF el aumento de `rally.SystemFaults` desde el inicio del punto. El punto se clasifica así, y cualquier otro caso falla con los `LaunchId` y `AttemptId` en el mensaje:
    - n = k: sin candidato sobrante;
    - n = k + 1, sin corte y con ΔF ≥ 1: el sobrante es un **rechazo** de las reglas;
    - n = k + 1, con corte y con ΔF = 0: el sobrante quedó **sin evaluar** (§1.4). No cuenta como aceptado ni como rechazado;
    - n = k + 1 sin corte y con ΔF = 0, o con corte y con ΔF ≥ 1, o n > k + 1, o n < k: falla.

    Los aceptados son los k primeros en orden de llegada; el último aceptado es el k-ésimo. Si k > 0 y el último contacto del punto, por paridad, es del humano, se exige además que `rally.Rules.Striker == Human` leído **dentro** del `PointEnded` (en ese momento, `Rules` es el del cierre, `:625`).
  - El lado de cada punto que gana el humano es el del k-ésimo candidato (con su referencia y su mano, como CA-3(b)). Si k = 0, es «sin lado».
  - **Cierre en el mismo `Tick`.** Un punto se cuenta como cerrado en el mismo `Tick` que aceptó el último golpe humano si se cumplen todas estas condiciones: `PointEnded` llega dentro de un llamado a `rally.Tick()` que empezó en `HumanReception`; k ≥ 1; el `LaunchId` del k-ésimo candidato es el que tenía el host al empezar ese llamado; y, por paridad, el último contacto del punto es del humano.

  Debe cumplirse:
  - Drive + Revés + «sin lado» = `rally.Match.Human`, y cada cifra coincide con la del código nuevo;
  - la suma de k sobre el partido es igual al número de candidatos aceptados que recibió la clase de CA-1, y el número de sobrantes clasificados como **rechazo** es igual al de rechazados. Los sobrantes **sin evaluar** no entran en ninguna de las dos sumas: se informan aparte;
  - hay **al menos un** punto cerrado en el mismo `Tick` que aceptó el último golpe humano. Si no hay ninguno, el test falla: no informa cero como resultado.

  **Semilla y escenarios, fijados antes del RED y declarados en su README.**
  - **Cómo se publica el `Applied` y cuánto avanza el host.** Dos hechos del código mandan sobre los dos escenarios de abajo:
    - si el contacto del humano es inmediato, el `Applied` sale en `controller.ProcessPending()` (`ApplyShot`, `ShotController.cs:314-318`); si quedó **programado** (`ContactStep` posterior al paso actual), sale **durante** `Host.Advance`, cuando el host llega al paso de contacto (`ScheduleShot`, `ShotController.cs:303-312`; `BallSimulationHost.cs:106-112`). Repetir `ProcessPending()` sin avanzar el host no lleva la pelota a ese paso. Por eso los escenarios esperan el `Applied` observado en `ShotResolved`, no una llamada concreta;
    - una llamada a `Host.Advance` ejecuta a lo más `SimClock.MaxStepsPerFrame` = 8 pasos de simulación (`SimClock.cs:6,42-54`); los que sobran se descartan (`DroppedSteps`). Un solo avance grande no garantiza llegar al final del vuelo.
  - **Avance con `Tick` retenido** (el montaje de los dos escenarios): el test no llama a `rally.Tick()` y repite, en este orden, `app.Host.Advance(StepReal)` (el mismo paso que `ZDeviceFixture.Drive`, `ZDeviceFixture.cs:45,116`) y `controller.ProcessPending()`, hasta una condición declarada en el README del RED, y recién entonces llama a `rally.Tick()`. Cada escenario lleva un **tope de iteraciones** declarado en el README; si se alcanza sin la condición, el test falla. Este montaje **no es un cuadro largo real**: un cuadro real es un solo `Host.Advance` (a lo más 8 pasos) seguido de `ProcessPending()` y de `Tick` (ver el punto siguiente). El test registra, en cada cierre, cuál de los tres orígenes lo dio (los cuadros de `Drive` con la semilla, un cuadro largo real o el montaje con `Tick` retenido) y cuántos pasos retuvo `Tick`, y los informa por separado.
  - **Cuadro largo real, definido por avances entre dos `Tick`.** El test cuenta las llamadas a `Host.Advance` desde el `Tick` anterior. Un cierre se atribuye a un cuadro largo real solo si entre el `Tick` anterior y el `Tick` del cierre hubo **una única** llamada a `Host.Advance`, de a lo más 8 pasos, seguida de **una** llamada a `controller.ProcessPending()` y del `Tick`, en el orden de `ZDeviceFixture.Drive` (`ZDeviceFixture.cs:116`). El `Applied` del k-ésimo candidato tiene que observarse dentro de ese mismo ciclo: durante ese `Host.Advance` si el contacto estaba programado (`BallSimulationHost.cs:106-112`) o en ese `ProcessPending()` si es inmediato. El test no mira si hubo `Applied` para decidir si avanza otra vez: hace el ciclo entero y llama a `Tick`. Si hizo falta más de un `Host.Advance` entre los dos `Tick` (por ejemplo, porque el `Applied` salió dentro del primer avance y el test avanzó otra vez antes de `Tick`), ese cierre **no** es un cuadro largo real: se cuenta como montaje con `Tick` retenido, con el número de avances y de pasos retenidos. El tope de 8 pasos es por llamada (`SimClock.cs:42-54`), así que dos llamadas pueden sumar hasta 16 pasos y no valen como un cuadro.
  - El caso del mismo `Tick`: una semilla de la Demo en la que ocurra de forma natural, con los cuadros de `Drive`. Si ninguna lo da, se prueba primero un **cuadro largo real**, tal como se define arriba: un único `Host.Advance` de a lo más 8 pasos entre dos `Tick`, seguido de `ProcessPending()` y de `Tick`, con el `Applied` del humano publicado dentro de ese ciclo. Si eso tampoco lo da, se usa el **avance con `Tick` retenido**, desde que se observa el `Applied` del humano hasta que el host deja de correr (`Host.IsRunning` en falso, `BallSimulationHost.cs:29,114-116`) u otra condición del estado público del host declarada en el README. Se declara cuántos cierres hubo de cada origen.
  - El corte por `MaxShots`: un escenario PlayMode aparte, con `MaxShots` bajo vía `rally.SetParams` (como `ZRallyDirectorTests.cs:62`), con una copia de `rally.Params.Clone()` (`Core/Rally/RallyParams.cs:128`) en la que solo cambia ese límite. El test deja que el contacto del rival alcance el límite y, **antes** del `Tick` siguiente, inyecta un gesto del humano para el lanzamiento nuevo (`controller.Enqueue` con `ClosedGesture`, como `ShotControllerTests.cs:282`) y hace el **avance con `Tick` retenido** hasta observar en `ShotResolved` el `Applied` de ese lanzamiento, sea inmediato o programado. Después llama a `Tick`. Se exige: el punto termina sin ganador; ΔF = 0; el oráculo clasifica el sobrante como **sin evaluar**; y la clase de CA-1 no cambia sus aceptados ni sus rechazados.
  - **Lo que distingue el corte de un rechazo real.** La clasificación de arriba es una función pura del test, en el ensamblado de tests y no en producción. Casos EditMode con datos construidos: (n = k + 1, corte, ΔF = 0) da «sin evaluar»; (n = k + 1, sin corte, ΔF = 1) da «rechazo»; (n = k + 1, sin corte, ΔF = 0), (n = k + 1, corte, ΔF = 1), n = k + 2 y n = k − 1 fallan. Así el corte y el rechazo se distinguen aunque ningún test de PlayMode logre provocar un rechazo (CA-8(c)).
  - Si en la semilla elegida no aparece un error del rival tras golpe humano o un punto «sin lado», se agrega un escenario PlayMode que lo produzca.
  - Si alguno de estos escenarios no se puede construir sin tocar producción, se detiene y la spec vuelve a revisión. No se reemplaza por un dato informado en cero.

  El test informa cuántos puntos hubo de cada clase: ganador, no llega, error del rival tras golpe humano, «sin lado», con sobrante rechazado, con sobrante sin evaluar, y cerrados en el mismo `Tick` que aceptó el último golpe humano.
- **CA-8. Casos que la Demo no produce (PlayMode).**
  - (a) Una **volea** del humano elegida por toque, como en los tests de volea existentes: el lado contado es el del contacto real con la referencia de volea.
  - (b) Un **dos paredes** del humano (orden con `SideAim`, como en `ZStrokeBoastTests`/`ZBoastTests`): el lado contado es el del contacto real.
  - (c) Un **`Applied` rechazado** por las reglas no cuenta, y el último lado del punto sigue siendo el del golpe aceptado anterior, o «sin lado». Hoy ningún test de PlayMode provoca ese rechazo: los que leen `SystemFaults` exigen que sea cero (`ZRallyDirectorTests.cs:78,133,221`, `ZVolleyV2Tests.cs:82`). Antes del RED se busca una forma de provocarlo con lo que el código ya expone, sin tocar producción para el test. Si no la hay, el caso se cubre así, y la PR lo declara como límite:
    - el filtro de entrega está en la clase de CA-1, que lo prueba en EditMode con candidatos rechazados;
    - el director entrega a esa clase **el valor que devolvió** `RacketContact(PlayerId.Human)`, en las dos ramas (la de aceptación, `:498`, y la de `SystemFaults++`, `:507`), sin una condición propia. Se guarda ese valor en una variable local antes del `if`; la decisión del director no cambia (CA-12);
    - CA-7 compara en PlayMode los aceptados que recibió la clase con k, y sus rechazados con los sobrantes que el oráculo clasifica como rechazo (los sin evaluar por `MaxShots` no entran);
    - la rama del rechazo queda **sin evidencia en ejecución**. La PR lo dice así y no lo presenta como probado.
- **CA-9. Ciclo de vida y modos (PlayMode).** La revancha y salir del modo empiezan de cero, como `SyncStrokes` (`RallyHud.cs:396`). Con `ExtendedCardOn` apagado, la fila no se ve [P11]. La fila aparece en las mismas tarjetas que «Tus puntos»: partido rápido, Reto y Camino a Los Ángeles [P13].
- **CA-10. Encaje y convivencia en la capa (PlayMode, tests nuevos).** Los tests de §1.2 no se modifican (CA-13); estos se agregan aparte. En todos, la fila está **visible**; salvo en (d), con su texto más largo (inglés y español). Las medidas se toman tras estabilizar el layout (`Settle`).
  - (a) **Matriz de #144.** Los seis tamaños de `ZDeviceFixture.Phones` por los tres estilos de `ZPointSummaryTests.Styles`, con el texto más largo de «Tus puntos» y el golpe del partido. Con el récord de cuatro partes (b3) **y** con el de cinco partes (c), siguen pasando los límites vigentes de §5.2 (d) de la spec 2026-12-02 y de `ZPointSummaryTests` (`AssertResultFits`, `AssertFiguresClear`). La fila ocupa un renglón y no tapa a los jugadores ni `boot-header`. Los jugadores se miden con las cajas proyectadas de `ProjectBox`, en el mismo modo que `AssertFiguresClear` usa para cada récord (`ZPointSummaryTests.cs:260-283`): cuerpo entero salvo la sombra con (b3), y torso, cabeza y raqueta con (c). Con P7(e), el `worldBound` de `match-result-card` es igual con y sin la fila. **La píldora no se mide aquí:** en la Demo no es elegible (`RallyHud.Replay.cs:76-80` exige `!autopilotSeen && !rally.Autopilot`), así que el cruce con ella se mide en (b) y (c), con la píldora visible.
  - (b) **«Copiado».** El escenario de `ZChallengeTests.FullResultAndCopyNotice_FitEveryPhone` (`:274-316`: Reto con línea de comparación, oferta de práctica de recepción, golpe del partido y récord de cinco partes), en los seis teléfonos y los dos idiomas, con la fila visible y la píldora de repetición visible, se pulsa «Retar a un amigo» para que se vea «Copiado». Se exige:
    - la fila queda **encima** de «Copiado» sin superponerse: `fila.yMax ≤ copiado.yMin + 0,5`. El 0,5 es la **tolerancia de solapamiento** de `AssertFits` entre botones (`apart` admite hasta 0,5 unidades de cruce, `ZDeviceFixture.cs:159-163`), no un margen de separación;
    - los dos se leen completos: el texto de cada uno mide lo mismo o menos que su `contentRect` (+1,5, como `ZChallengeTests.cs:311-312`);
    - la fila está en el mismo lugar con el aviso visible y sin él;
    - siguen pasando `AssertFits("match-result", …)` y la tarjeta queda bajo `boot-header`, como en `:315-316`, y la fila también;
    - la fila queda **bajo** la píldora (`match-result-replay-row`) sin cruzarse con ella: `fila.yMin ≥ píldora.yMax − 0,5`, con la misma tolerancia de solapamiento de 0,5 unidades de `AssertFits` (P7(e));
    - la fila no se cruza con las cajas proyectadas de los dos jugadores, con `ProjectBox` y en el modo del récord de cinco partes de #144 (torso, cabeza y raqueta, `ZPointSummaryTests.cs:268-272`), porque este escenario lleva ese récord. Con los jugadores no hay tolerancia: se usa `Overlaps` estricto, como `AssertClear` (`ZPointSummaryTests.cs:282-283`).
  - (c) **«Siguiente etapa».** El escenario de `ZCareerLayoutTests.ResultCard_WithNextStage_FitsInsideTheSafeArea` (`:122-144`), en los seis teléfonos y los dos idiomas, con la fila visible y la píldora visible: `AssertFits`, los botones de la tarjeta en la zona segura, la tarjeta y la fila bajo `boot-header`, la fila bajo la píldora sin cruzarse con ella (como en (b)) y la fila sin cruzarse con las cajas proyectadas de los dos jugadores (con `Overlaps` estricto, como en (b)). En las dos mediciones de abajo, (c1) y (c2), el test comprueba además, justo antes de medir, que «Siguiente etapa» (`match-result-next-stage`) se ve y tiene el texto de `career.next` en el idioma de la prueba, como el fixture citado (`ZCareerLayoutTests.cs:139-140`).
    - **Estado del récord, fijado y comprobado antes de medir.** Este escenario sí puede mostrar un récord: el fixture borra las preferencias con `ZCareerPrefs.SaveAndClear` (como el `[SetUp]` de `ZCareerLayoutTests.cs:18`), la partida de etapa se juega desde el menú y sin piloto automático, y el HUD llama a `PersonalRecords.Apply` y muestra su línea (`RallyHud.cs:745-751`). Con las preferencias limpias, la victoria ya rompe al menos el récord de diferencia (`PersonalRecords.cs:70-71`). El punto real que hace elegible la píldora puede romper además el de rally más largo (`:55-58`). Con un único punto real, como en el montaje de ejemplo de abajo, **no** puede añadir la línea de racha de puntos: `Match.PointWon` solo llena el marcador (`Core/Rally/MatchScore.cs:40-49`); el HUD alimenta la racha con los puntos que cierra el director (`RallyHud.cs:651-659`), y `Apply` solo celebra una racha de al menos dos puntos seguidos (`PersonalRecords.cs:26,76-81`), que un único punto real no da. Si el README del RED declara más puntos reales, (c1) igual cuenta las partes que de verdad se ven.
    - **Interruptor de récords, fijado por el fixture.** `PersonalRecords.Enabled` es un campo estático, no una preferencia (`PersonalRecords.cs:28-29`): `SaveAndClear` no lo toca, y el panel DEV puede dejarlo apagado; apagado, `Apply` no escribe nada y la tarjeta no muestra récord (`:54`). Por eso el fixture, como `ZPlayerLocalizationTests` (`:119,123` y `:85`), guarda su valor, lo **enciende antes de arrancar el partido** y lo **restaura al terminar**, en el desmontaje, pase o falle el test.
    - Se mide en **dos estados**, los dos con la fila y la píldora visibles:
      - (c1) **El récord que la partida de verdad produce.** Después de todo el montaje, justo antes de medir, el test comprueba de nuevo que `PersonalRecords.Enabled` sigue encendido (lo encendió el fixture antes del partido), que `match-result-record` se ve, que su texto no está vacío y que contiene la línea de diferencia (`records.line.margin`) de ese marcador. Cuenta sus partes (separadas por « · ») y mide a los jugadores en el modo de #144 para ese número: cuerpo entero salvo la sombra con cuatro partes o menos (`ZPointSummaryTests.cs:274-275`), y torso, cabeza y raqueta con cinco (`:268-272`). Si el récord no se ve, el test falla: el escenario no es el declarado.
      - (c2) **Récord de cinco partes.** Es un caso de carga, no «la tarjeta más alta posible»: `Apply` puede romper cinco récords en una partida (`PersonalRecords.cs:54-81`), pero la altura depende del texto, que admite saltos de línea (`white-space: normal`, `Hud.uss:298`). El texto queda **fijado por idioma**, con los mismos cinco valores de `ZChallengeTests.cs:300-304` (23 golpes, 2 victorias, 7 puntos, 4:12 y 12 seguidos), construido con `Loc` en el idioma de la prueba. Con las cadenas de la base (`Core/Localization/LocStrings.cs:178-192`) da:
        - español: «¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 2 victorias · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12 · Racha de puntos: 12 seguidos»;
        - inglés: «New record! Longest rally: 23 shots · Best streak: 2 wins · Biggest margin: 7 points · Fastest win: 4:12 · Point streak: 12 in a row».

        El test lo pone con `SetVisibleText`, igual que `ZChallengeTests.cs:297-306`, espera a `Settle`, comprueba que `match-result-record` se ve y que su texto es **exactamente** esa cadena, y repite todas las medidas de (c), con los jugadores en el modo de cinco partes (torso, cabeza y raqueta). El README del RED copia las dos cadenas.
      - En los dos estados, la altura de la tarjeta medida es la de la tarjeta que se muestra con ese récord.
  - **Cómo se llega a (b) y (c).** Los dos escenarios llenan el marcador con `Match.PointWon` (`ZChallengeTests.cs:73-85`, `ZCareerLayoutTests.cs:134`), así que no hay puntos con lado reales:
    - la fila se muestra con su texto más largo con lo que el código ya expone, igual que esos tests fijan el golpe del partido y el récord (`SetVisibleText`, `ZChallengeTests.cs:297-306` y `:319`). El conteo real lo prueba (d);
    - la píldora tiene que ser **elegible de verdad** (`ReplayState`, `RallyHud.Replay.cs:76-80`: sin piloto automático, grabador con selección y al menos dos cuadros). Antes del RED se fija y se declara cómo, con lo que el código ya expone, por ejemplo grabando el punto real que se juega hasta `MatchOver`, como `ZReplayButtonTests.OpenResult` (`:64-80`). No se muestra a mano. Si no se logra sin tocar producción, se detiene y la spec vuelve a revisión.
  - **Dato para la PR, sin umbral.** En (b) y (c), por teléfono e idioma, se informan las distancias verticales entre `boot-header` y la fila, entre la píldora y la fila, entre la fila y «Copiado» (en (b)) y entre la fila y la caja más cercana de cada jugador. En (c) se informan por separado los dos estados del récord, con el número de partes del récord de (c1). Así se ve cuánto sobra o falta en cada teléfono.
  - (d) **Restauración con la fila visible.** Como `ZReplayButtonTests` (`:269-283` y `:491-499`), pero con la fila visible a partir del **conteo real** del partido (golpes del humano aceptados, inyectados como en los tests de volea), no con texto puesto a mano. La foto de toda la capa (mismo formato que `Snapshot()`, `:104-110`) es igual tras «Saltar», tras ver la repetición hasta el final y tras pausar y reanudar. La fila, con su texto, clases, estado y caja, está en la foto. Como una foto igual antes y después también puede repetir un solapamiento, en la primera foto se exige además que la fila no se cruce con la píldora visible ni con `boot-header`, con la tolerancia de 0,5 de (b).
    - **Texto de los dos lados contra el recuento independiente.** En esa primera foto, el texto de la fila es **exactamente** el que dan las cadenas de CA-4 en el idioma de la prueba (`trait.forehand`, `trait.backhand` y el redondeo de P6), aplicadas a los puntos con lado que da el recuento independiente de CA-7 para ese partido: el sacador en `RallyStarted`, los candidatos en `ShotResolved` con el filtro del director y con la referencia y la mano capturadas en el callback, k en `PointEnded` y el lado del k-ésimo candidato. Ese recuento no usa el código nuevo, y cualquier punto que su clasificación no admita hace fallar el test, como en CA-7. Se comprueban los dos porcentajes, cada uno junto al nombre de su lado. La exigencia de CA-7 de al menos un cierre en el mismo `Tick` es de CA-7 y no se repite aquí.
    - **Reparto desigual.** El partido de (d) da, según ese recuento, porcentajes distintos para los dos lados (Drive % ≠ Revés %), de modo que una fila que intercambie los lados al dibujarse no pasa. El test exige esa desigualdad **antes** de comparar el texto; si el partido no la da, falla. Cómo se inyectan los golpes para lograrla se fija antes del RED y se declara en su README. Si no se logra sin tocar producción, se detiene y la spec vuelve a revisión.
    - Es la comprobación equivalente a la de «Tus puntos», que compara el texto y la visibilidad de su línea con un oráculo propio (`AssertMatchesCurrentScore`, `ZPointSummaryTests.cs:121-141`).
  - (e) **Saludo con raqueta.** Como `ZRacketGreetingDeviceTests.CardIsTheSame` (`ZRacketGreetingTests.cs:383-401`), con la fila visible: los textos y el `display` de la capa, el número de elementos del árbol raíz y las cajas de la tarjeta y sus botones no cambian al activar el saludo. Para eso, la fila existe en el árbol durante toda la tarjeta: se muestra o se oculta con `display`, sin entrar ni salir del árbol mientras la tarjeta está abierta.
    - **La fila frente a las figuras.** El test nuevo mide además la caja de la fila (`worldBound` de `match-result-sides`) contra las cajas de los dos cuerpos en los dos cuadros del test vigente de visibilidad, `ZRacketGreetingDeviceTests.GreetingIsVisible` (`ZRacketGreetingTests.cs:407-418`): con la **raqueta arriba** (`RacketWeight` ≥ 0,999 en las dos figuras, `:413`) y **al final** del saludo (tras `RacketGreetingPose.Seconds`, con `TurnWeight` = 1 y `RacketWeight` = 0, `:415-416`).
    - Las cajas de los cuerpos son las de ese test: cuerpo entero salvo la sombra (`BodyBox`, `:340-353`; §3.4 de la spec 2026-12-02), que con la raqueta arriba la incluye. Se usa `Overlaps` estricto, sin tolerancia, como P7(e) para los jugadores (`Rect.Overlaps` exige cruce estricto en los dos ejes, igual que `Crosses`, `:354`).
    - Se mide en los mismos teléfonos y estilos (`Phones` × `Styles`, `:299,407`), en vista de jugador y con cada uno de los contenidos (b1), (b2) y (b3) de `ClearWithEveryContent` (`:367-372`): la altura de la tarjeta cambia con el contenido, y con ella la posición de la fila. El test vigente, que mide la tarjeta y el encabezado, no se modifica (CA-13).
- **CA-11. Métricas iguales a la base (PlayMode, guarda).**
  - **Identidad sintética común.** `MetricsLog` toma `installId` de `install-id.txt` en su carpeta, si es un GUID válido, y si no lo crea; lo escribe en cada línea (`Core/Diagnostics/MetricsLog.cs:40-49`). La app usa la carpeta `Application.persistentDataPath/metrics` (`Runtime/App/AppBootstrap.cs:239`). El fixture de la guarda nueva escribe en ese archivo un GUID sintético fijo (por ejemplo `00000000-0000-4000-8000-000000000233`) **antes** de arrancar la app, y al terminar deja el archivo como estaba: restaura sus bytes anteriores, byte a byte, o lo borra si no existía. La grabación de la referencia usa el mismo GUID, fijado de la misma forma. El GUID queda escrito en el README del RED.
  - **Preset de arranque común.** `AppBootstrap` toma de `presets/last-active.txt` el nombre y el hash del preset de arranque (`AppBootstrap.cs:235-236`, `Core/Config/PresetStore.cs:43-55`). `ZDeviceFixture.Boot` carga después los valores por defecto en `Tuning` (`ZDeviceFixture.cs:79-81`), pero esa identidad queda, y las líneas de métricas la llevan como `presetName` y `presetFileHash` (las del rally la toman de `app.ActivePresetName`, y las del golpe, del registro que la copia de ahí, `Runtime/Shot/ShotController.cs:431,440`). Por eso las dos corridas, la grabación de la referencia y la de la rama, arrancan con la **misma selección controlada**: sin `last-active.txt`. Así `LoadStartup` da `presetName` «Default» y `presetFileHash` es el hash del texto de `DefaultPreset.json` (`PresetStore.cs:46,50`, `AppBootstrap.cs:236`). El fixture guarda los bytes del archivo original **antes** de arrancar la app, lo borra, y al terminar, después de destruir la app, lo deja como estaba: restaura esos bytes o lo deja borrado si no existía. El precedente de quitar y restaurar la selección es `I6aAppIntegrationTests` (`Tests/PlayMode/I6aAppIntegrationTests.cs:17-27`), pero ese test guarda y restaura **texto** (`File.ReadAllText` y `File.WriteAllText`). La restauración **byte a byte** (por ejemplo con `File.ReadAllBytes` y `File.WriteAllBytes`) es una exigencia propia del fixture nuevo, más estricta que el precedente, y la misma que para `install-id.txt`. Al terminar, el test comprueba que los bytes restaurados son iguales a los guardados. Si en esa ruta hay algo que no es un archivo (por ejemplo una carpeta), el test falla sin tocarlo. El README del RED declara la selección usada y el `presetFileHash` esperado.
  - **Interruptor de la tarjeta, fijado por el fixture.** Con `ExtendedCardOn` apagado la fila no se muestra (P11, CA-9), y un evento que la rama agregara por error al mostrarla quedaría fuera de la comparación. Por eso el fixture guarda el valor de `RallyHud.ExtendedCardOn`, lo fija en `true` antes de arrancar la app y lo restaura en el desmontaje, pase o falle el test, como `ZPointSummaryTests` (`:58` guarda, `:62` fija, `:68` restaura). La grabación de la referencia sobre la base lo fija igual, en `true`: las dos corridas tienen el mismo interruptor, como la guarda (e) fija el suyo en cada una de sus corridas (`:317` y `:324`). El README del RED lo declara.
  - **La fila se muestra en la rama antes de comparar.** En la corrida de la rama, con la tarjeta de resultado abierta (`hud.Tick(RallyHud.ResultInSeconds)` y `Settle`, como `FinishDemo`, `ZPointSummaryTests.cs:110-115`) y **antes** de comparar las transcripciones, el test exige que `RallyHud.ExtendedCardOn` sigue en `true`, que el humano ganó **al menos un punto con lado** según el recuento independiente de CA-7 (la parte que se lee en los eventos, sin el bucle propio) y que `match-result-sides` se ve, con texto no vacío. Si falta algo, falla sin comparar: el escenario no es el declarado. Ese recuento de eventos no necesita el código nuevo, así que también se corre al grabar la referencia sobre la base: si el escenario de la guarda (e) no da ningún punto con lado, se detiene antes de grabar y la spec vuelve a revisión. El escenario no se cambia para que pase.
  - Antes de implementar, con el lock de Unity, se graba la transcripción de métricas de la base `59301ae7` en el escenario de la guarda (e): Demo, `Phones[2]`, semilla y estilo por defecto de `StartDemo`. Se guarda versionada como referencia del RED.
  - Un test nuevo compara la corrida de la rama con esa referencia. Usa la normalización de `MatchTranscript` (`ZPointSummaryTests.cs:345-369`) y la tolerancia de 1e-6 ms. Además enmascara **solo** los campos que identifican la build (etiqueta, SHA, número), enumerados en el README del RED. **`installId` no se enmascara**: el test exige que cada línea de la referencia y de la corrida lleve exactamente el GUID sintético. **`presetName` y `presetFileHash` tampoco se enmascaran**: se comparan como el resto, y el test exige además que cada línea de las dos lleve el `presetName` y el `presetFileHash` declarados en el README del RED («Default» y el hash del texto de `DefaultPreset.json`).
  - Cualquier otra diferencia, en número, orden, nombre o valor de líneas, falla.
  - La guarda (e) existente se conserva íntegra, sin cambios.
- **CA-12. Juego idéntico (guarda).**
  - El diff no toca `ShotController`, `SwingView`, `OpportunityContract`, `ClockMap`, `SimClock`, física, solver, `DefaultPreset.json`, `RallyParams` ni la IA.
  - Lo que se agregue a `RallyDirector` o a `RallyHud` solo lee y no cambia ninguna decisión. En `RallyDirector`, el lado se calcula en `OnResolved` (`:396-404`), en el mismo momento en que ya se arma `CausalShotTrace`, y se entrega en `TickHuman` con el valor de `RacketContact`, guardado en una variable local (CA-8(c)).
  - Pasan sin cambios los tests que fijan los hashes de §5 (`RivalAiTests`, `ServeReceptionMarginTests`, `ServeTests`), además de EditMode y PlayMode completos en el Mac del PO.
- **CA-13. Oráculos intactos (guarda).** `PointSummaryTests`, `ZPointSummaryTests`, `ZReplayButtonTests`, `ZRacketGreetingTests`, `ZChallengeTests` y `ZCareerLayoutTests` pasan **sin modificarse**, incluidos los de §1.2. Si la ubicación que elija Rafael exige cambiar alguno, ese cambio necesita su sí explícito y se registra como cambio de criterio (P7(b)).
- **CA-14. En el iPhone (observación).** Rafael ve la fila en un partido real con el Definidor o el Estratega en el que **gane al menos un punto en el que haya hecho un golpe aceptado por las reglas**. El lado se toma del último golpe aceptado **del humano**. Si todos sus puntos quedan «sin lado», CA-5 oculta la fila con razón y esa partida no sirve para observar la lectura ni el destaque: se juega otra. En la partida válida, la lee sin cortes y el destaque marca el lado del perfil. Es observación, no un Pass automático.

## 4. Qué se prueba sin iPhone y qué con iPhone

- **EditMode** (`scripts/test.sh editmode <filtro>`): CA-1, CA-2, CA-3(a), CA-4, CA-5, la parte pura de CA-6 y los casos de la clasificación del oráculo de CA-7 (código de test).
- **PlayMode** (`scripts/test.sh playmode <filtro>`, gate oficial en el Mac del PO): CA-3(b), CA-6 sobre la fila, CA-7, CA-8, CA-9, CA-10, CA-11 y CA-13.
- **AutoQA:** no aplica, porque el cambio no toca timing, gesto ni contrato (AGENTS §3). Si la implementación tuviera que tocar `ShotController` o el contrato, se detiene: es zona protegida (§4).
- **check-release:** sí, como en toda fusión.
- **Con iPhone:** solo CA-14, en una build de TestFlight o en una ventana coordinada (§8).
- **Medición informativa (P8):** un experimento `Explicit` en `Tests/Experiments`, fuera de la regresión, en la línea de `PlayerSideExperiment.cs`. Se corre durante la implementación, **después** del sí de Rafael y del RED; no es condición de nada. Mide, por perfil y por mano:
  - el reparto de puntos ganados por lado;
  - la eficacia por lado, con las poblaciones candidatas de P1(c);
  - la frecuencia de cruces entre el lado del plan y el del contacto real.

  Los resultados van en la PR solo como dato. No reabren ni cambian criterios aprobados (P8).

## 5. Reglas de AGENTS que aplican

- **TDD (§3):** primero los tests nuevos y un esqueleto neutro que compile (la fila vacía y ningún destaque), más la referencia de CA-11 grabada sobre la base. El RED tiene que fallar por aserción; un error CS no es RED. Se corre y se guarda antes de implementar, en `docs/validation/evidence/2026-12-XX-puntos-por-lado/red/`, solo `README.md`, XML y la referencia de CA-11: nunca `.log`, identificadores del teléfono ni rutas privadas. Después, GREEN con los mismos filtros y las puertas completas. Cero tests, XML viejo, `NotEvaluated` o una corrida incompleta no cuentan como aprobado.
- **Un solo Unity (§3):** el lock `/Users/rafaallendes/sc-unity.lock`.
- **Zonas protegidas (§4):** no se tocan; esta mejora solo lee.
- **Hashes de §5:** no cambian. Si cambiara alguno, se detiene y se informa.
- **Criterios y oráculos existentes (§3, §7):** no se cambian para pasar. Cambiar un oráculo vigente (P7(b)) o fijar un umbral es decisión exclusiva de Rafael.
- **Idioma (§3):** código, identificadores y commits en inglés; documentación en español. Los textos del juego van en español neutro, tuteando, y en inglés. En español es «Drive», no «Derecha».
- **Una PR por incremento (§2),** con fusión con puertas sobre el head exacto integrado con `main`.
- **Autoría y revisión:** si implementa un subagente Sonnet, la revisión de Opus no es independiente y se declara.
- **Ante un defecto o sorpresa:** se registra y se detiene, sin reintentar para obtener Pass (§2).

## 6. Decisiones

- **P1. Formato.**
  - (a) Conteo: «Drive 6 · Revés 3».
  - (b) Reparto en %: qué parte de tus puntos con lado se ganó con cada lado; suman 100.
  - (d) Reparto con el conteo entre paréntesis.
  - (c) Eficacia por lado. **Solo se puede elegir junto con tres decisiones más**, porque cambia la población de P2:
    - (c1) Población: qué puntos perdidos entran. Por ejemplo, los puntos con un último golpe humano aceptado, se ganen o se pierdan. Falta decidir si una derrota porque no llegaste a la pelota siguiente se carga al lado de tu golpe anterior.
    - (c2) Denominador por lado: los puntos de esa población cuyo último golpe tuyo fue de ese lado.
    - (c3) Qué se muestra en un lado sin muestra, por ejemplo «—».

    Si Rafael elige (c), elige también c1–c3 en el mismo sí, y CA-1, CA-4, CA-5 y CA-7 se reescriben y vuelven a revisión antes del RED.

  Hoy solo hay medición de golpes (≈70 % al revés). El reparto de puntos de (a), (b) y (d) podría quedar cerca de 30/70 con cualquier perfil; no hay medición de puntos. (c) divide por los puntos que terminaron con cada lado, así que normaliza el volumen de la muestra de cada lado. No corrige que las pelotas de un lado sean más fáciles o más difíciles que las del otro. Es más larga de explicar y, en un partido a 7, se apoya en pocos puntos por lado.
  *Recomendación: (b).* Esta recomendación no depende de la medición de P8.
- **P2. Qué cuenta**, para (a), (b) y (d).
  - (a) Solo los golpes ganadores tuyos (`winner` y `unreachable`).
  - (b) Cualquier punto que ganas en el que hubo un último golpe tuyo **aceptado por las reglas**, con el lado de ese golpe: ganadores, «no llega» y errores del rival (tin, fuera, no sube) después de tu golpe.

  En los dos casos:
  - las voleas y los dos paredes cuentan por su lado;
  - el saque no tiene lado, así que un saque directo, un error al restarlo o una falta de saque del rival quedan «sin lado»;
  - los puntos que pierdes no cuentan.

  *Recomendación: (b).*
- **P3. Destaque del lado fuerte.**
  - (a) Sin destaque.
  - (b) Marcar con estilo el nombre del lado con mayor rating del perfil, igual con diestro y con zurdo; con empate, nada.
  - (c) Destacar según el resultado frente a lo esperado, lo que necesita un umbral de Rafael.

  *Recomendación: (b), sin umbral.*
- **P4. Muestras chicas.** El humano puede tener desde 0 puntos hasta más de 7, porque se gana por dos sin tope.
  - Sin puntos con lado, la fila se oculta.
  - Con un solo lado, se muestran los dos.
  - Un mínimo de puntos sería un umbral, y lo decide Rafael.

  *Recomendación: ocultar con 0, mostrar siempre los dos lados y no poner mínimo.*
- **P5. Lado de cada golpe.**
  - (a) El del plan (`ShotRecord.Side`). Es el que muestra la pose animada.
  - (b) **El del contacto real según la mano elegida.** Se calcula `BodyFrame.SideFor` en el punto `ContactX/Y/Z`, con el cuerpo de `UsedCausalReference ?? CausalReference` en `ContactStep` (la referencia de volea en una volea). Después se pasa al lado dibujado con `Handedness.Left` leído en ese golpe. Es exactamente el lado cuyo rating (`Forehand` o `Backhand`) aplicó `FatigueArm.ForSide`.
  - (c) El geométrico, sin la mano.

  Con (b), en un cruce entre plan y contacto (§1.3), la pose puede mostrar un lado y el conteo registrar el otro. La pose no se cambia (fuera de alcance). CA-3(b) y P8 informan cuántas veces pasa, como dato.
  *Recomendación: (b), porque cuenta el lado que de verdad usó los atributos; (a) si Rafael prefiere que coincida siempre con la animación.*
- **P6. Redondeo.** Drive = ⌊100·d/n + 0,5⌋ y Revés = 100 − Drive.
  *Recomendación: esa regla.*
- **P7. Ubicación de la fila.** No hay ninguna ubicación **dentro** de la tarjeta que conserve los dos oráculos de §1.2:
  - un elemento con nombre dentro de la tarjeta rompe `ZReplayButtonTests.cs:204`;
  - uno entre «Tus puntos» y la duración rompe `ZPointSummaryTests.cs:212-215`;
  - meterlo en el texto de «Tus puntos» rompe `ZPointSummaryTests.cs:140` y el máximo de dos renglones de #144 §5.2 (d).

  Opciones:
  - (a) **Fuera de la tarjeta**, en la capa `match-result`, como hermana anterior a `match-result-card`, con el nombre `match-result-sides` y un estilo propio (por ejemplo el vidrio de la píldora). Con `flex-end` queda encima de la tarjeta sin moverla. Conserva los dos oráculos: la tarjeta no gana descendientes y la foto de la capa compara el mismo código antes y después.
    - **«Copiado».** Pegada a la tarjeta, la fila caería en la franja de «Copiado», que va de 40 a 8 unidades por encima de la tarjeta (§1.2): solo quedan 8 unidades libres, menos que un renglón. Por eso la fila deja libre esa franja **siempre**, con un margen inferior que pone su borde de abajo en el borde de arriba del aviso o por encima, haya Reto o no. «Sin superponerse» se entiende como en CA-10(b): `fila.yMax ≤ copiado.yMin + 0,5`, donde 0,5 es la tolerancia de solapamiento de `AssertFits` (`ZDeviceFixture.cs:159-163`), que admite hasta 0,5 unidades de cruce; no es un margen de separación. Así no cambia de lugar cuando aparece el aviso, y el aviso no se toca. CA-10(b) lo comprueba con los dos visibles.
    - **Su riesgo es de encaje.** Al subir para dejar libre la franja, la fila se acerca a los jugadores y a `boot-header`. CA-10 lo cubre en los seis teléfonos: la tarjeta no se mueve, y la fila no tapa a los jugadores, el encabezado, la píldora ni «Copiado», con las condiciones de CA-10. La tolerancia de 0,5 unidades vale **solo** donde CA-10 la define expresamente: «Copiado» en (b) y la píldora en (b) y (c), y la píldora y `boot-header` en la primera foto de (d). Con los jugadores no hay tolerancia: se usa `Overlaps` estricto, como el oráculo de #144 para las figuras (`AssertClear`, `ZPointSummaryTests.cs:282-283`), también en (e).
    - Si algún test vigente de la capa falla sin cambios, o CA-10 falla en algún teléfono, se detiene y vuelve a Rafael. Entonces puede elegir (b) o (a2).
  - (a2) Como (a), pero pegada a la tarjeta y **oculta mientras se ve «Copiado»** (2,5 s). Ocupa menos alto, pero la fila desaparece por un momento y el resultado del Reto cambia de aspecto. Es una decisión de producto de Rafael. No se recomienda.
  - (b) Dentro de la tarjeta, con nombre, después de `match-result-record`. Exige que Rafael autorice ampliar el oráculo de `ZReplayButtonTests.cs:204`, como se hizo con la fila del Reto en #208. Hasta su sí, el oráculo no se toca.
  - (c) Dentro de la tarjeta, **sin nombre**. Pasaría la comparación literal, pero esquiva la intención del oráculo («the card holds exactly this and nothing else that is named»). **Descartada.**
  - (d) Dentro del texto de «Tus puntos». **Descartada** por lo dicho arriba.
  - (e) **Fuera de la tarjeta, arriba: bajo la cabecera y la píldora** (enmienda del 16 dic). La fila es la misma de (a) (`match-result-sides`, hermana anterior a `match-result-card`, mismo estilo de vidrio), pero fuera del flujo (`position: absolute`), centrada. Con la píldora de repetición visible va 8 unidades bajo ella; sin la píldora, arriba de la capa, en el lugar de la píldora. Se recalcula en cada `Refresh`. La tarjeta, la píldora y «Copiado» no cambian, y la franja de «Copiado» deja de reservarse, porque la fila ya no está junto a la tarjeta. Con los jugadores se usa `Overlaps` estricto, sin tolerancia, como en (a). Si algún test vigente de la capa falla sin cambios, o CA-10 falla en algún teléfono, se detiene y vuelve a Rafael.

  *Recomendación (enmienda del 16 dic): (e). (a) se detuvo por su condición de parada: la fila pisa a los jugadores en CA-10(c) y (e) (enmienda del 16 dic, §1). Si Rafael prefiere la fila dentro de la tarjeta, (b) con su sí explícito al cambio de oráculo.*
- **P8. Medición informativa** (§4). El orden es este:
  1. Rafael aprueba primero los CA y las P (§7). Ese sí no espera a ninguna medición.
  2. Durante la implementación, después del RED, se corre el experimento de §4, por perfil y por mano.
  3. La PR informa los resultados **solo como dato**.
  4. Los datos no reabren ni cambian ningún CA ni ninguna P aprobados, y no son condición para fusionar. Ninguna cifra decide por sí sola una opción: no hay una regla del tipo «si el reparto distingue los perfiles, se elige tal formato».
  5. Si Rafael, al ver los datos, quiere otra opción, es una decisión nueva suya: se escribe una revisión nueva de esta spec, con su propia revisión cruzada, fuera de esta PR.

  *Recomendación: correr la medición como dato, en ese orden.*
- **P9. Demo y piloto automático.** Contar igual que `PointSummary`, que también cuenta en Demo.
  *Recomendación: igual que `PointSummary`.*
- **P10. Métricas.** No agregar el lado a ninguna línea de métricas.
  *Recomendación: no agregar; CA-11 lo guarda.*
- **P11. Interruptor.** Depende de `ExtendedCardOn`, como «Tus puntos».
  *Recomendación: `ExtendedCardOn`.*
- **P12. Fuente del golpe aceptado.**
  - (a) El director entrega a la clase de CA-1 el candidato que evalúa en `TickHuman`, con el valor que devolvió `RacketContact(PlayerId.Human)` (`RallyDirector.cs:498` y `:507`) y con el lado calculado en `OnResolved` para ese registro (`resolved`). Solo lectura; el filtro vive en la clase (CA-1, CA-8(c)).
  - (b) El HUD usa el último `Applied` de `ShotResolved`. Cuenta los `Applied` rechazados, y su filtro difiere del director (§1.4).

  *Recomendación: (a).*
- **P13. Modos.** La fila aparece en toda tarjeta de resultado donde aparece «Tus puntos»: partido rápido, Reto y Camino a Los Ángeles. La otra opción es mostrarla solo en el partido rápido.
  *Recomendación: en todas, como «Tus puntos».*

## 7. Pendiente de aprobación de Rafael

Se pide su sí literal a cada punto, o la opción que elija. Este sí va **primero** y no espera a la medición de P8, que se hace después, durante la implementación, y se informa solo como dato (P8):

- CA-1 a CA-14 (§3), tal como quedan con las opciones recomendadas.
- P1 a P13 (§6). En particular:
  - P7: la ubicación fuera de la tarjeta, con la franja de «Copiado» libre; o (a2), la fila oculta mientras se ve «Copiado»; o su sí explícito a cambiar el oráculo de `ZReplayButtonTests.cs:204` si prefiere la fila dentro de ella;
  - P8: que la medición sea informativa y no reabra lo aprobado;
  - P5: el lado del contacto real, que puede diferir de la pose en un cruce;
  - P1(c): si se elige eficacia, junto con c1–c3.
- Cualquier umbral (un mínimo en P4, un margen en P3(c)) es exclusivo de Rafael. Esta spec no propone ninguno.

Esta spec no aprueba, no acepta etapas ni autoriza implementar, fusionar o instalar (AGENTS §2, §7 y §8).

## 8. Respuesta a la revisión r1 de Codex

1. **Ubicación (bloqueante): aceptado.** Se comprobó en `RallyHud.cs:168-197`, `ZPointSummaryTests.cs:140,212-215` y `ZReplayButtonTests.cs:204`. Ninguna ubicación dentro de la tarjeta conserva los dos oráculos. P7(a) la saca de la tarjeta y los conserva. P7(b) queda como decisión de Rafael con los oráculos intactos mientras tanto. Se descarta esquivar el oráculo con un elemento sin nombre. CA-13 protege los tres archivos de test.
2. **Golpes aceptados: aceptado.**
   - CA-7 define una fuente independiente: la subida de `Rules.Shots` con `Striker == Human`, con referencia y mano capturadas por golpe.
   - CA-8 agrega volea, dos paredes y el `Applied` rechazado.
   - CA-1 cubre el error del rival tras un golpe humano y los puntos «sin lado».
   - §1.4 deja escrito que la Demo no produce voleas ni dos paredes (`RallyDirector.cs:481-488`, `ShotController.cs:280-282`).
3. **Lado real frente a la pose: aceptado.** P5(b) queda definido paso a paso. §1.3 explica la diferencia con `SwingView`. CA-3(a) exige un caso de cruce y CA-3(b) informa cuántos hay. CA-6 exige el destaque con las dos manos. CA-2 ata el lado mostrado al atributo que aplica `FatigueArm`.
4. **Encaje: aceptado.** CA-10 usa los seis `Phones` por los tres `Styles` y exige el récord de cinco partes con la fila visible, sin cambiar los límites vigentes.
5. **Métricas: aceptado.** CA-11 compara con una referencia grabada sobre la base `59301ae7`, con la normalización y la tolerancia vigentes. Solo se enmascaran además los campos que identifican la build, enumerados antes del RED. La guarda (e) se conserva.
6. **Eficacia y 30/70: aceptado.** P1(c) queda condicionada a c1–c3 y a reescribir los CA afectados. El 30/70 de puntos queda como hipótesis que P8 comprueba.

Observaciones menores, todas aceptadas:
- `Rating` es de `PlayerProfile` (§1.5).
- `ContactStep` viene de `FillDecision` (§1.3).
- Los filtros del HUD y del director difieren (§1.4; la versión anterior decía lo contrario).
- La mano elige el atributo (§1.3, CA-2).
- Los tanteos pueden pasar de 7 (§1.5, CA-4, P4).
- Los modos Reto y Camino a Los Ángeles quedan en P13 y CA-9.

## 9. Respuesta a la revisión r2 de Codex

Revisión sobre `d68fbff9`, el head revisado en r2 (su encabezado todavía decía «borrador r1»), veredicto CAMBIOS SOLICITADOS ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7750104435)). Las decisiones de producto de esta ronda son de SC-PM, por encargo. Todo se verificó contra el código de la base `59301ae7`, en lectura estática, sin Unity.

1. **CA-7 pierde golpes aceptados dentro del mismo `Tick`: aceptado.**
   - Se confirmó: tras aceptar, `TickHuman` llama a `PlanRival()` y `TickRival()` en el mismo llamado (`RallyDirector.cs:498-504`). Ese `TickRival` puede relanzar con el rival como `Striker` (`:603-616`, `:362`) o emitir `PointEnded` (`:620-638`) antes de que el test lea `Rules`.
   - CA-7 deja de leer `Rules` después del `Tick`. El oráculo nuevo lee dentro de los eventos síncronos: el sacador en `RallyStarted` (como `FirstRunFlow.cs:1139-1142`), los candidatos en `ShotResolved` con el filtro del director y su `LaunchId` y `AttemptId`, y `PointResult.Shots` en `PointEnded`. Como los contactos aceptados alternan (`PointRules.cs:138,143-147`) y el saque no es contacto, el sacador y `Shots` dan k, los aceptados del humano. Los aceptados son los k primeros `LaunchId` del punto. Un candidato de más solo se admite con `SystemFaults` en aumento o con el corte de `MaxShots`. Más de un `Applied` por `LaunchId` es una sorpresa que detiene.
   - El test compara también los aceptados y rechazados que recibió la clase nueva con k y n − k, e informa cuántos puntos se cerraron en el mismo `Tick` que aceptó el golpe.
   - **CA-8(c) y el filtro de entrega.** El filtro pasa a la clase de CA-1, que ahora recibe cada candidato con el valor de `RacketContact`, también los rechazados. CA-1 lo prueba en EditMode. El director entrega ese valor en las dos ramas, sin condición propia. Ningún test de PlayMode provoca hoy un rechazo (los que leen `SystemFaults` exigen cero). Si antes del RED no aparece una forma de provocarlo sin tocar producción, la PR declara que la rama del rechazo queda sin evidencia en ejecución.
2. **La fila comparte espacio con «Copiado»: aceptado.**
   - Se confirmó: el aviso es hijo de la tarjeta, con `top: -40px; height: 32px` (`Hud.uss:321`). Se ve 2,5 s tras compartir (`RallyHud.Challenge.cs:56-60`). Pegada a la tarjeta, la fila lo pisaría: solo quedan 8 unidades. `AssertFits` no compara textos entre sí (`ZDeviceFixture.cs:137-163`).
   - P7(a) se mueve: la fila deja siempre libre la franja del aviso. No cambia de lugar con el aviso y conserva los oráculos de §1.2. P7(a2) (ocultarla mientras se ve el aviso) queda como opción de Rafael, no recomendada.
   - CA-10 se divide en (a)–(e). (b) repite el escenario de `ZChallengeTests.cs:274-316` con la fila visible y exige que la fila y el aviso no se crucen y se lean completos. (c) repite `ZCareerLayoutTests.cs:122-144`. (d) repite las fotos de `ZReplayButtonTests` con la fila visible por el conteo real. (e) repite `ZRacketGreetingTests.cs:383-401`, y por eso la fila queda en el árbol toda la tarjeta y se oculta con `display`.
   - CA-13 agrega esos tres archivos a los que no se modifican.
3. **`installId` sin controlar en CA-11: aceptado, con identidad sintética.**
   - Se confirmó: `MetricsLog` lee o crea `install-id.txt` y lo escribe en cada línea (`MetricsLog.cs:40-49`), en `persistentDataPath/metrics` (`AppBootstrap.cs:239`).
   - El fixture de la guarda nueva y la grabación de la referencia fijan el mismo GUID sintético en ese archivo antes de arrancar, y lo dejan como estaba al terminar. `installId` **no se enmascara**: el test exige el GUID sintético en cada línea. La guarda (e) se conserva íntegra.
4. **Orden del sí y de la medición: aceptado.**
   - P8 se reescribe: Rafael aprueba primero los CA y las P, y la medición se hace después, durante la implementación. Sus datos van en la PR solo como dato, sin reabrir ni cambiar nada aprobado ni condicionar la fusión. §4 y §7 lo dicen igual.
   - P1 ya no recomienda pasar a (c) «si P8 muestra que (b) no distingue los perfiles»: la recomendación es (b), sin regla de selección. Se suprime que la eficacia «neutraliza la geometría»: normaliza el volumen de la muestra de cada lado, no la dificultad de cada lado.
   - Los umbrales (mínimo de P4, margen de P3(c)) siguen reservados a Rafael.

Observaciones menores, todas aceptadas:
- El encabezado de `b1418de1` dice «borrador r3». El de `57e4da2b` decía solo «borrador», y el de `d68fbff9`, el head revisado en r2, todavía decía «borrador r1» (precisión pedida en r3; ver §10).
- §1.6 cita CA-11 para la referencia de métricas.
- §1.4 acota la afirmación sobre la Demo a la volea elegida por toque (v2, el modo por defecto). En el modo DEV de volea v1 la Demo sí puede volear (`RallyDirector.cs:337-347`, `ShotController.cs:280-284`). CA-8(a) sigue pidiendo una volea elegida por toque.
- §8 se conserva tal cual, como registro de la respuesta a r1; donde difiere de esta versión (la fuente de CA-7 y el papel de P8), manda §9.

## 10. Respuesta a la revisión r3 de Codex

Revisión sobre `b1418de1`, veredicto CAMBIOS SOLICITADOS ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7750480107)). Las decisiones de producto de esta ronda son de SC-PM, por encargo. Todo se verificó contra el código de la base `59301ae7`, en lectura estática, sin Unity. Ningún test, oráculo, umbral ni margen existente se afloja; lo nuevo solo agrega exigencias.

1. **Alta · CA-7 sumaba como rechazado un `Applied` que `MaxShots` deja sin evaluar: aceptado.**
   - Se confirmó: `Tick` revisa `committed.Shots >= Params.MaxShots` antes de `TickHuman` (`RallyDirector.cs:417`). Un `Applied` publicado tras el relanzamiento del rival (`:603-616`) y antes de ese `Tick` queda en `resolved` y nunca pasa por `RacketContact(PlayerId.Human)` (`:491-507`). No suma `SystemFaults`. CA-1 y P12 solo reciben candidatos evaluados, así que CA-7, tal como estaba, contaba un rechazo que la clase nunca vería. Además, `SystemFaults` también sube con un rechazo del rival (`:618`), y el corte y un rechazo humano no pueden coincidir en un punto (§1.4).
   - CA-7 clasifica cada sobrante con (n − k, corte, ΔF): **rechazo** solo sin corte y con ΔF ≥ 1; **sin evaluar** solo con corte y ΔF = 0; el resto falla. Los sin evaluar quedan fuera de las sumas de aceptados y rechazados y se informan aparte. CA-1 dice que el director no los entrega.
   - Caso que distingue el corte de un rechazo real (decisión de SC-PM): la clasificación es una función pura del test con casos EditMode construidos para los dos lados de la frontera y para los casos que fallan. Hay además un escenario PlayMode con `MaxShots` bajo (`rally.SetParams`, como `ZRallyDirectorTests.cs:62`) que produce el sobrante y exige ΔF = 0, «sin evaluar» y la clase sin cambios.
   - **Mismo `Tick`** (decisión de SC-PM): CA-7 define con su propio bucle qué es un cierre en el mismo `Tick` que aceptó el último golpe humano y **exige al menos uno**; con cero, falla. La semilla o el escenario se eligen antes del RED y se declaran en su README. Hoy no se puede elegir con evidencia sin abrir Unity, que esta tarea no permite. Si ninguna semilla lo da, el escenario usa lo que el código ya expone: avanzar el host tras el `Applied` y antes del `Tick`, como un cuadro largo. Si no se puede construir sin tocar producción, se detiene y vuelve a revisión.
2. **Media · CA-10 no medía dos cruces de P7(a): aceptado.**
   - Se confirmó: la píldora no es elegible con piloto automático (`RallyHud.Replay.cs:76-80`), así que en la matriz (a), sobre la Demo, el cruce con ella era vacío. La foto de (d) compara antes y después, y un solapamiento igual en las dos pasaría. (b) y (c) no medían a los jugadores ni la píldora. Además, esos dos escenarios llenan el marcador con `Match.PointWon`, así que no tienen puntos con lado reales ni una píldora elegible por sí solos.
   - (b) y (c) exigen ahora, en los seis teléfonos y los dos idiomas, con la fila y la píldora visibles (decisión de SC-PM): que la fila no se cruce con la píldora ni con las cajas proyectadas de los dos jugadores (`ProjectBox`, en el modo que #144 usa según el récord); y, en (b), que la fila quede encima de «Copiado» sin superponerse, es decir, `fila.yMax ≤ copiado.yMin + 0,5`: hasta 0,5 unidades de cruce, la tolerancia de `AssertFits` (precisión de r4, §11). La píldora tiene que ser elegible de verdad, por un camino declarado antes del RED; no se muestra a mano. La fila se muestra con su texto más largo, como esos tests ya fijan el golpe del partido y el récord; el conteo real lo prueba (d).
   - (a) aclara que ahí no se mide la píldora. (d) exige, en la primera foto, que la fila no se cruce con la píldora ni con `boot-header`.
   - Las distancias de cada teléfono van a la PR como dato, sin umbral. Si la franja sobre «Copiado» no cabe en algún teléfono, CA-10 falla, se detiene y vuelve a Rafael (P7).
3. **Media · CA-11 dependía del preset de arranque: aceptado.**
   - Se confirmó: `AppBootstrap` toma nombre y hash de `last-active.txt` (`AppBootstrap.cs:235-236`, `PresetStore.cs:43-55`). `ZDeviceFixture.Boot` carga los valores por defecto en `Tuning` pero no cambia esa identidad (`ZDeviceFixture.cs:79-81`; solo `SetPresetIdentity` la cambia, `AppBootstrap.cs:83-86`), y las métricas la escriben como `presetName` y `presetFileHash`.
   - Las dos corridas arrancan sin `last-active.txt` (decisión de SC-PM): «Default» y el hash del texto de `DefaultPreset.json`. El fixture guarda los bytes del archivo antes y lo deja como estaba después, con `I6aAppIntegrationTests.cs:17-27` como precedente y el mismo trato que `install-id.txt` (r4 precisó que ese precedente restaura texto y que el byte a byte es exigencia del fixture nuevo, §11). `presetName` y `presetFileHash` siguen en la comparación, sin máscara, y el test exige los valores declarados en el README del RED.

Observaciones menores, todas aceptadas:
- §9 precisa que `d68fbff9` fue el head revisado en r2 y que su encabezado todavía decía «borrador r1». Se comprobó con `git show d68fbff9`.
- CA-10(b) aclara el signo del 0,5: es la tolerancia de solapamiento de `AssertFits` (`ZDeviceFixture.cs:159-163`), que admite hasta 0,5 unidades de cruce, no un margen de separación. Se escribe como `fila.yMax ≤ copiado.yMin + 0,5`. Es la misma tolerancia que r3 citaba «como `AssertFits`»; no se afloja.
- §1.5 identifica el 70,62 % como el **lado planeado** de los contactos que incluye el experimento (`own.Contact.Side`, `PlayerSideExperiment.cs:47-58`; solo recepciones con contacto, plan y vectores, `:148-151`).
- §9 y §8 se conservan como registro de sus rondas. Donde difieren de esta versión, manda §10.

## 11. Respuesta a la revisión r4 de Codex

Revisión sobre `e2ee7459`, veredicto CAMBIOS SOLICITADOS ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7750796707)). Las decisiones de producto de esta ronda son de SC-PM, por encargo. La elección de medir los dos estados de récord en CA-10(c) es una elección de diseño de Claude, autor de la spec (corrección de r5, §12: antes la atribuía, por error, a una delegación de SC-PM). Todo se verificó contra el código de la base `59301ae7`, en lectura estática, sin Unity. Ningún test, oráculo, umbral ni margen existente se afloja; lo nuevo solo agrega exigencias.

Los tres hallazgos de r3 quedan resueltos según r4 (CA-7, CA-10 y CA-11). La sugerencia de partir de `rally.Params.Clone()` para bajar `MaxShots` se incorporó a CA-7.

1. **Media · CA-10(c) daba por ausente un récord que el escenario genera: aceptado.**
   - Se confirmó: `ZCareerLayoutTests` borra las preferencias en su `[SetUp]` (`ZCareerLayoutTests.cs:18`, `ZCareerPrefs.cs:19-35`). La partida de etapa cuenta (`MenuMatch` sin piloto automático) y el HUD llama a `PersonalRecords.Apply` y muestra la línea (`RallyHud.cs:745-751`). Con las preferencias limpias, el margen de la victoria ya rompe un récord (`PersonalRecords.cs:70-71`). La línea cambia la altura de la tarjeta y, con ella, el espacio para la fila.
   - Se eligen las dos vías a la vez (elección de diseño de Claude como autor de la spec; corregido en r5, §12). (c1) mide el récord que la partida de verdad produce, comprobado justo antes de medir: se ve, no está vacío y contiene la línea de diferencia. El modo de medir a los jugadores sale del número de partes, como en #144. (c2) fija explícitamente el récord de cinco partes, la tarjeta más alta que una victoria de etapa puede mostrar (`Apply` puede romper cinco récords, `PersonalRecords.cs:54-81`), y mide con el modo de cinco partes. En los dos casos, la altura medida es la de una tarjeta que el juego puede mostrar. Si el récord de (c1) no se ve, el test falla.
2. **Baja · CA-7 describía de forma imprecisa el avance del host: aceptado.**
   - Se confirmó: un contacto programado publica su `Applied` durante `Host.Advance` (`ShotController.cs:303-312`, `BallSimulationHost.cs:106-112`), así que repetir `ProcessPending()` no basta. Además, una llamada a `Host.Advance` ejecuta a lo más 8 pasos (`SimClock.cs:6,42-54`).
   - CA-7 define el **avance con `Tick` retenido**: pasos de `Host.Advance(StepReal)` seguidos de `ProcessPending()`, sin `Tick`, hasta una condición y con un tope de iteraciones, los dos declarados en el README del RED. Los dos escenarios esperan el `Applied` observado en `ShotResolved`. El montaje queda separado de un **cuadro largo real**, que es un solo `Host.Advance` de a lo más 8 pasos seguido de `Tick`. Para el caso del mismo `Tick`, el orden es: semilla natural, cuadro largo real y, si ninguno lo da, el montaje. El test informa los cierres de cada origen por separado. La condición exigida no cambia: al menos un cierre en el mismo `Tick`; con cero, falla.

Observaciones menores, todas aceptadas:
- **«Sin superponerse» en P7(a) y §10.** Ahora dice lo mismo que CA-10(b): `fila.yMax ≤ copiado.yMin + 0,5`, que admite hasta 0,5 unidades de cruce por la tolerancia de `AssertFits` (`ZDeviceFixture.cs:159-163`). No es una separación estricta ni un margen de separación. P7(a) ya no dice «por encima» a secas.
- **Precisión de CA-11.** `I6aAppIntegrationTests` guarda y restaura la selección como texto (`ReadAllText`/`WriteAllText`, `:17-27`). CA-11 lo cita como precedente, no como patrón idéntico. La restauración byte a byte de `last-active.txt` y de `install-id.txt` es una exigencia del fixture nuevo, y el test comprueba al final que los bytes restaurados son iguales a los guardados.
- §10, §9 y §8 se conservan como registro de sus rondas, con las dos precisiones de r4 anotadas en §10. Donde difieren de esta versión, manda §11.

## 12. Respuesta a la revisión r5 de Codex

Revisión sobre `647d5c83`, veredicto CAMBIOS SOLICITADOS ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7751701300)). Encargo de SC-PM para esta ronda: atender todos los hallazgos como los pidió Codex. Todo se verificó contra el código de la base `59301ae7`, en lectura estática, sin Unity. Ningún test, oráculo, umbral ni margen existente se afloja; lo nuevo solo agrega exigencias o precisa las que había.

Según r5, CA-11 y la mención de P7(a) y §10 de r4 quedan resueltos; CA-10(c) y CA-7 quedaban parcialmente resueltos y se completan aquí.

1. **Media · CA-10(c1) comprobaba `PersonalRecords.Enabled` demasiado tarde: aceptado.**
   - Se confirmó: `Enabled` es un campo estático (`PersonalRecords.cs:28-29`), no una preferencia, así que `ZCareerPrefs.SaveAndClear` no lo limpia (`ZCareerPrefs.cs:23-35` solo recorre claves de `PlayerPrefs`). Si llega apagado, `Apply` devuelve la lista vacía sin escribir (`PersonalRecords.cs:54`), la tarjeta queda sin récord y (c1) fallaría por el estado previo del editor, no por la rama.
   - CA-10(c) agrega el **interruptor de récords, fijado por el fixture**: guarda el valor, lo enciende antes de arrancar el partido y lo restaura en el desmontaje, pase o falle el test, como `ZPlayerLocalizationTests` (`:119` guarda, `:123` enciende, `:85` restaura). La comprobación de (c1) justo antes de medir se conserva: ahora confirma que sigue encendido.
2. **Media · CA-7 podía atribuir a un cuadro largo un cierre que empleó dos avances: aceptado.**
   - Se confirmó: un contacto programado publica su `Applied` durante `Host.Advance` (`BallSimulationHost.cs:106-112`), y el tope de 8 pasos se aplica por llamada (`SimClock.cs:42-54`). La secuencia anterior («tras el `Applied`, una sola llamada a `Host.Advance` y después `Tick`») podía sumar el avance en que salió el `Applied` y uno más antes del `Tick`: hasta 16 pasos contados como un cuadro.
   - CA-7 define el **cuadro largo real por los avances entre dos `Tick`**: una única llamada a `Host.Advance` de a lo más 8 pasos, una a `ProcessPending()` y el `Tick`, en el orden de `ZDeviceFixture.Drive` (`ZDeviceFixture.cs:116`), con el `Applied` del k-ésimo candidato observado dentro de ese ciclo. El test no decide avanzar otra vez al ver el `Applied`. Si hizo falta otro avance antes del `Tick`, el cierre cuenta como **montaje con `Tick` retenido**, con sus avances y pasos retenidos. La exigencia de al menos un cierre en el mismo `Tick` no cambia.
3. **Baja · CA-10(c) atribuía al montaje una racha y una altura máxima que no acredita: aceptado.**
   - Se confirmó: `Match.PointWon` solo cambia el marcador (`MatchScore.cs:40-49`); la racha del HUD se alimenta con `rally.LastPoint` cuando el director cierra un punto (`RallyHud.cs:651-659`), y `Apply` solo celebra una racha de dos o más (`PersonalRecords.cs:26,76-81`). Un único punto real no la produce. Se quitó esa posibilidad de (c); se conserva la de rally más largo, que un punto real sí puede romper (`:55-58`).
   - (c2) se llama ahora **«récord de cinco partes»** y es un caso de carga, no «la tarjeta más alta posible»: la línea usa `white-space: normal` (`Hud.uss:298`), así que su altura depende del texto. El texto queda fijado por idioma con los cinco valores de `ZChallengeTests.cs:300-304`; CA-10(c2) copia las dos cadenas resultantes, el test exige que el texto sea exactamente esa cadena y el README del RED las repite.
   - En (c1) y en (c2), justo antes de medir, el test comprueba que «Siguiente etapa» se ve con el texto de `career.next` en el idioma de la prueba, como `ZCareerLayoutTests.cs:139-140`.

Observaciones menores, todas aceptadas:
- **0,5 unidades en P7(a).** P7(a) acota la tolerancia a las comparaciones donde CA-10 la define expresamente: «Copiado» en (b) y la píldora en (b) y (c), y la píldora y `boot-header` en la primera foto de (d). Con los jugadores se usa `Overlaps` estricto, como el oráculo de #144 (`AssertClear`, `ZPointSummaryTests.cs:282-283`); CA-10(b) y (c) lo dicen ahora explícitamente. Ese oráculo no cambia.
- **Descripción de la PR.** Se actualizó para pedir el sí a CA-1–CA-14 y P1–P13, como §7.
- **Registro de la elección de r4.** §11 decía que medir los dos estados de récord fue una decisión delegada a Claude por SC-PM. No lo fue: fue una elección de diseño de Claude como autor de la spec. Se corrigió en §11.
- §11, §10, §9 y §8 se conservan como registro de sus rondas. Donde difieren de esta versión, manda §12.

## 13. Respuesta a la revisión r6 de Codex

Revisión sobre `18e5d0c8`, veredicto CAMBIOS SOLICITADOS ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7755218604)). Encargo de SC-PM para esta ronda: atender todos los hallazgos tal como los pidió Codex. Todo se verificó contra el código de la base `59301ae7`, en lectura estática, sin Unity. Ningún test, oráculo, umbral ni margen existente se afloja; lo nuevo solo agrega exigencias o corrige citas.

Según r6, los hallazgos de r5 (CA-10(c1), CA-7, CA-10(c), P7(a), la descripción y la atribución) quedan corregidos, y el menor heredado de CA-11 sigue resuelto.

1. **Media · Faltaba comprobar en PlayMode los porcentajes que ve el jugador: aceptado.**
   - Se confirmó: CA-4 fija el formato en EditMode, CA-7 compara contadores y CA-10(d) compara la foto de la capa antes y después de la repetición. Una fila que intercambiara los porcentajes al dibujarse pasaría las tres. «Tus puntos» sí compara su texto y su visibilidad con un oráculo propio (`ZPointSummaryTests.cs:121-141`).
   - CA-10(d) exige ahora, en la primera foto, el texto exacto de los dos lados, calculado con las cadenas de CA-4 y el redondeo de P6 a partir del recuento independiente de CA-7 (eventos, sin el código nuevo), con cada porcentaje junto al nombre de su lado. Exige también un **reparto desigual** (Drive % ≠ Revés %), comprobado antes de comparar el texto; si el partido no lo da, falla. La forma de inyectar los golpes se fija antes del RED; si no se logra sin tocar producción, se detiene y vuelve a revisión.
2. **Media · CA-11 podía pasar con la fila apagada: aceptado.**
   - Se confirmó: la guarda nueva fijaba preset, identidad, semilla y estilo, pero no `ExtendedCardOn`, y P11 oculta la fila con el interruptor apagado. La guarda (e) vigente sí lo fija en cada corrida (`ZPointSummaryTests.cs:317,324`), y su fixture lo guarda y lo restaura (`:58,62,68`).
   - CA-11 agrega dos puntos. El fixture guarda `ExtendedCardOn`, lo fija en `true` en la grabación de la referencia y en la corrida de la rama, y lo restaura en el desmontaje, pase o falle. Antes de comparar, la rama exige que el interruptor siga encendido, al menos un punto ganado con lado según el recuento de eventos de CA-7 y `match-result-sides` visible con texto. Como ese recuento no necesita el código nuevo, también se corre al grabar la referencia: si el escenario de (e) no da ningún punto con lado, se detiene antes de grabar y vuelve a revisión, sin cambiar el escenario.
3. **Baja · CA-10(e) no medía el cruce de la fila con las figuras durante el saludo: aceptado.**
   - Se confirmó: `CardIsTheSame` (`ZRacketGreetingTests.cs:383-404`) compara textos, número de elementos y cajas de la tarjeta y sus botones, pero no la caja de la fila frente a los cuerpos. `GreetingIsVisible` (`:407-418`) aporta los dos cuadros, con la raqueta arriba (`:413`) y al final (`:415-417`), y mide los cuerpos (`BodyBox`, `:340-353`) solo contra la tarjeta y el encabezado (`:355-365`). Es el criterio (e) de la spec del saludo (`2026-12-02-tarjeta-compacta-saludo.md:188`).
   - CA-10(e) agrega, en el test nuevo, la caja de la fila contra los dos cuerpos en esos dos cuadros, con `Overlaps` estricto y sin tolerancia, como P7(a) para los jugadores. Usa los mismos teléfonos y estilos y los contenidos (b1)–(b3), porque la altura de la tarjeta mueve la fila. El test vigente no se modifica.

Observaciones menores, todas aceptadas:
- **«Copiado» en P7(a) y §12.** Ahora dicen: «“Copiado” en (b) y la píldora en (b) y (c)». «Copiado» solo existe con el botón del Reto (§1.2) y no se mide en Carrera.
- **Cita del `Overlaps`.** Las aserciones están en `ZPointSummaryTests.cs:282-283`; `:280` es la firma de `AssertClear`. La cita se corrigió en CA-10(b), en P7(a) y en §12.
- **CA-14.** Exige una partida en la que Rafael gane al menos un punto con lado. Si todos quedan «sin lado», CA-5 oculta la fila y esa partida no sirve para observar la lectura ni el destaque.
- **Citas de origen.** Se buscaron en el repositorio (`git grep` en `origin/main`) y en los encargos. No hay registro primario enlazable de la cita de Rafael ni de la de SC-Lead: las dos vienen del encargo de SC-PM, que no está versionado, y la copia en `2026-12-15-devolver-reto.md:11` sale de otro encargo de SC-PM. El repositorio solo registra la tarea en la cola (`docs/roadmap.md:89`). El encabezado las marca como **no verificadas**. No se inventó ningún enlace.
- **Precisión propia.** CA-10(e) nombra la clase real de los dos tests del saludo, `ZRacketGreetingDeviceTests`, que vive en `ZRacketGreetingTests.cs` (`:294`).
- §12 se editó solo en la observación de 0,5 unidades, a pedido de r6 (redacción de «Copiado» y cita de `:282-283`). §12, §11, §10, §9 y §8 se conservan, por lo demás, como registro de sus rondas. Donde difieren de esta versión, manda §13.

## 14. Aprobación de Rafael

Rafael aprobó la spec el 15 dic 2026, en la tarjeta de pregunta del chat de SC-Lead, respondida entre las 22:07 y las 22:39 (hora de Chile).

- Opción que eligió en la tarjeta, literal: «Sí, CA-1–CA-14 y P1–P13, con CA-14 en la redacción de Codex».
- Como la transmitió SC-Lead, literal: «Sí, apruebo CA-1 a CA-14 y P1 a P13 de Puntos por lado, con CA-14 en la redacción de Codex».

Alcance: los criterios CA-1 a CA-14 (§3) y las decisiones P1 a P13 (§6). La respuesta no elige ninguna alternativa, así que, tal como lo planteaba §7, rigen las opciones recomendadas en §6.

**CA-14 quedó con la redacción de Codex.** La revisión cruzada r7 de Codex, sobre `54109ca4`, dio **APROBADO CON OBSERVACIONES** ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7755386836)). Su único hallazgo nuevo, de severidad baja, era que CA-14 podía descartar una partida válida: «un golpe suyo aceptado como último golpe del punto» deja fuera los puntos que el humano gana por un error del rival después de su golpe, que CA-1 y P2(b) sí cuentan. CA-14 dice ahora que la partida sirve si Rafael gana al menos un punto en el que haya hecho un golpe aceptado por las reglas, y que el lado se toma del último golpe aceptado del humano. El resto de CA-14 no cambia. Ningún otro CA ni ninguna otra P cambió respecto de r7.

Con este sí se cumple la condición de §7 para abrir RED. La spec no autoriza por sí misma fusionar ni instalar (AGENTS §2, §7 y §8). Los umbrales de P3(c) y P4 siguen sin proponerse y son de Rafael. La medición de P8 es informativa y no reabre lo aprobado. P7(b) no se eligió, así que los oráculos de `ZPointSummaryTests.cs` y `ZReplayButtonTests.cs:204` no cambian.

## 15. Enmienda P7(e): aprobación de Rafael

Rafael aprobó la enmienda el 16 dic 2026 a las 10:02 (hora de Chile), en el chat de SC-Lead. Literal: «Sí, apruebo la enmienda P7(e) de Puntos por lado: la fila arriba, 8 u bajo la píldora de repetición (o arriba de la capa si no hay píldora); los textos nuevos de P7 y CA-10(a), (b), (c) y (e), con CA-10(b) y (c) exigiendo la fila bajo la píldora; y el arreglo del arnés de CA-10(a) sin cambiar lo que exige».

La propuesta, con el motivo, las mediciones y los textos de antes y de después, es [2026-12-16-puntos-por-lado-enmienda-opcion-c.md](2026-12-16-puntos-por-lado-enmienda-opcion-c.md).

Alcance: P7 (opción (e) nueva y recomendación) y CA-10(a), (b), (c) y (e), con los textos literales de §4 de la propuesta, ya aplicados aquí, más el arreglo del arnés de CA-10(a) de su §5. Ningún otro criterio, decisión, umbral ni tolerancia cambia. Este sí no autoriza por sí mismo fusionar ni instalar (AGENTS §2, §7 y §8).
