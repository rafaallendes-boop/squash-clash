# Spec: puntos por lado al final del partido (15 dic 2026)

**Estado:** borrador r1. Espera el sí de Rafael a los criterios (CA) y a las decisiones (P) de §7. Mientras no lo dé, no se abre RED ni se implementa.
**Autoría:** Claude Opus (claude-opus-5-5), por encargo de SC-PM. Es solo la spec: sin código, sin tests, sin Unity.
**Revisión:** Codex hizo la revisión cruzada r1 sobre `57e4da2b` y pidió cambios ([comentario](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7749801997)). Esta versión los atiende; la respuesta a cada hallazgo está en §8.
**Base:** `origin/main` en `59301ae7`, que incluye #226 (merge `28b8f80f`).
**Origen:** el 15 dic a las 17:51 (Chile) Rafael dijo, literal: «Perfecto. Avanza en esas mejoras. Empieza a desplegar.». SC-Lead priorizó esta mejora en tercer lugar: «Estadísticas por lado: puntos ganados con drive y con revés al final del partido, sobre #226. Cualquier umbral queda para Rafael.». La idea de la línea es de SC-Creativo y la de los porcentajes, del Game Designer.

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
- **Demo.** El piloto automático encola órdenes sin toque y sin `SideAim` (`RallyDirector.cs:481-488`). Si hay selector, el controlador descarta la volea que ningún toque eligió (`ShotController.cs:280-282`). Por eso **un partido de Demo no produce voleas ni dos paredes del humano**.
- **El saque del humano no tiene lado.** El director lo lanza solo (`RallyDirector.cs:303`). El gesto únicamente elige `ServeType.Lob` o `ServeType.Drive` (`:233`), y ese `Drive` es un tipo de saque, no el lado del golpe. `PlayerAttribute.Drive` (`Core/Players/PlayerCatalog.cs:11`) es otro atributo del laboratorio DEV. Los identificadores nuevos usan `Forehand`/`Backhand` o `StrokeSide`, nunca un `Drive` suelto.

### 1.5 Perfiles, tanteo y geometría
- `PlayerProfile` (`PlayerCatalog.cs:16`) expone `Rating(PlayerAttribute)` (`:35`). El par `Forehand`/`Backhand` suma 100 (`:104-105`). En `Editor/PlayerSelection/Players.v1.json` (`59301ae7`): Completo 50/50, Fondista 50/50, **Definidor 65/35** y **Estratega 30/70**. El perfil del partido se identifica con `rally.MatchProfileId` (`RallyDirector.cs:56`; el HUD ya lo usa en `RallyHud.cs:404`).
- En español el juego dice «Drive» y «Revés» (`LocStrings.cs:26-27`, `trait.forehand` y `trait.backhand`); en inglés, «Forehand» y «Backhand».
- Un partido es un game a 7 **por dos de diferencia, sin tope** (`Core/Rally/MatchScore.cs:7,16-24`). El humano puede terminar con 0 puntos (0-7) o con más de 7 (por ejemplo 12-10).
- **Geometría.** Cerca del 70 % de los **golpes** del humano caen en el lado `Backhand` geométrico (70,62 % en Completo, `docs/validation/2026-12-15-a1/a1-M/sides.tsv:2-3`). **No hay medición de puntos por lado.** Que los puntos se repartan parecido a 30/70 es una hipótesis que P8 tiene que comprobar.

### 1.6 Lo que falta (trabajo nuevo)
- Un registro, por punto, del lado del **último golpe humano aceptado por las reglas**, y un conteo de puntos por lado en el partido.
- Una fila en la tarjeta de resultado que no rompa los oráculos de §1.2 (P7).
- Un registro de referencia de métricas tomado sobre la base, para CA-10.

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
  - cada golpe humano **aceptado por las reglas**, con su lado dibujado;
  - el fin del punto, con su ganador.

  Cuenta solo los puntos que gana el humano y tienen lado [P2(b)]. Otro golpe aceptado en el mismo punto reemplaza al anterior. El inicio de un punto borra el lado pendiente. Un punto del rival, un punto sin ganador o un punto del humano sin golpe aceptado no suman a ningún lado; este último suma a «sin lado». `Reset` deja todo en cero. Casos obligatorios:
  - un candidato no aceptado no cambia el último lado;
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
- **CA-7. Cuadra con un recuento independiente (PlayMode).** El test hace su propio recuento, sin usar el código nuevo:
  - registra cada `ShotResolved` con `Applied`, junto con su `LaunchId`, `AttemptId`, `ContactStep` y `ContactX/Y/Z`, y la referencia y la mano capturadas dentro del callback;
  - da por **aceptado** un golpe cuando, en un paso posterior del test, `rally.Rules.Shots` sube con `rally.Rules.Striker == Human` dentro del mismo punto (`PointRules.cs:143-147`);
  - en cada `PointEnded`, toma el último golpe aceptado del punto.

  Debe cumplirse que Drive + Revés + «sin lado» = `rally.Match.Human` y que cada cifra coincide con la del código nuevo. El test informa cuántos puntos hubo de cada clase: ganador, no llega, error del rival tras golpe humano y «sin lado». Si en la semilla elegida no aparece un error del rival tras golpe humano o un punto «sin lado», se agrega un escenario PlayMode que lo produzca. La semilla y el escenario se fijan antes del RED y se declaran.
- **CA-8. Casos que la Demo no produce (PlayMode).**
  - (a) Una **volea** del humano elegida por toque, como en los tests de volea existentes: el lado contado es el del contacto real con la referencia de volea.
  - (b) Un **dos paredes** del humano (orden con `SideAim`, como en `ZStrokeBoastTests`/`ZBoastTests`): el lado contado es el del contacto real.
  - (c) Un **`Applied` rechazado** por las reglas no cuenta, y el último lado del punto sigue siendo el del golpe aceptado anterior, o «sin lado». Si no hay forma de provocar el rechazo en PlayMode sin tocar producción solo para el test, se declara en la PR y el caso queda cubierto por CA-1 en EditMode.
- **CA-9. Ciclo de vida y modos (PlayMode).** La revancha y salir del modo empiezan de cero, como `SyncStrokes` (`RallyHud.cs:396`). Con `ExtendedCardOn` apagado, la fila no se ve [P11]. La fila aparece en las mismas tarjetas que «Tus puntos»: partido rápido, Reto y Camino a Los Ángeles [P13].
- **CA-10. Encaje (PlayMode).** Se prueba en los seis tamaños de `ZDeviceFixture.Phones` por los tres estilos de `ZPointSummaryTests.Styles`, con la fila visible y su texto más largo (inglés y español), con el texto más largo de «Tus puntos» y el golpe del partido:
  - con el récord de cuatro partes (b3) **y** con el de cinco partes (c), siguen pasando los límites vigentes de §5.2 (d) de la spec 2026-12-02 y de `ZPointSummaryTests` (`AssertResultFits`, `AssertFiguresClear`);
  - la fila ocupa un renglón y no tapa a los jugadores, el encabezado ni la píldora de repetición;
  - con la ubicación P7(a), el `worldBound` de `match-result-card` es igual con y sin la fila.
- **CA-11. Métricas iguales a la base (PlayMode, guarda).**
  - Antes de implementar, con el lock de Unity, se graba la transcripción de métricas de la base `59301ae7` en el escenario de la guarda (e): Demo, `Phones[2]`, semilla y estilo por defecto de `StartDemo`. Se guarda versionada como referencia del RED.
  - Un test nuevo compara la corrida de la rama con esa referencia. Usa la normalización de `MatchTranscript` (`ZPointSummaryTests.cs:345-369`) y la tolerancia de 1e-6 ms. Además enmascara **solo** los campos que identifican la build (etiqueta, SHA, número), enumerados en el README del RED.
  - Cualquier otra diferencia, en número, orden, nombre o valor de líneas, falla.
  - La guarda (e) existente se conserva sin cambios.
- **CA-12. Juego idéntico (guarda).**
  - El diff no toca `ShotController`, `SwingView`, `OpportunityContract`, `ClockMap`, `SimClock`, física, solver, `DefaultPreset.json`, `RallyParams` ni la IA.
  - Lo que se agregue a `RallyDirector` o a `RallyHud` solo lee y no cambia ninguna decisión.
  - Pasan sin cambios los tests que fijan los hashes de §5 (`RivalAiTests`, `ServeReceptionMarginTests`, `ServeTests`), además de EditMode y PlayMode completos en el Mac del PO.
- **CA-13. Oráculos intactos (guarda).** `PointSummaryTests`, `ZPointSummaryTests` y `ZReplayButtonTests` pasan **sin modificarse**, incluidos los de §1.2. Si la ubicación que elija Rafael exige cambiar alguno, ese cambio necesita su sí explícito y se registra como cambio de criterio (P7(b)).
- **CA-14. En el iPhone (observación).** Rafael ve la fila en un partido real con el Definidor o el Estratega, la lee sin cortes y el destaque marca el lado del perfil. Es observación, no un Pass automático.

## 4. Qué se prueba sin iPhone y qué con iPhone

- **EditMode** (`scripts/test.sh editmode <filtro>`): CA-1, CA-2, CA-3(a), CA-4, CA-5 y la parte pura de CA-6.
- **PlayMode** (`scripts/test.sh playmode <filtro>`, gate oficial en el Mac del PO): CA-3(b), CA-6 sobre la fila, CA-7, CA-8, CA-9, CA-10, CA-11 y CA-13.
- **AutoQA:** no aplica, porque el cambio no toca timing, gesto ni contrato (AGENTS §3). Si la implementación tuviera que tocar `ShotController` o el contrato, se detiene: es zona protegida (§4).
- **check-release:** sí, como en toda fusión.
- **Con iPhone:** solo CA-14, en una build de TestFlight o en una ventana coordinada (§8).
- **Medición previa (P8):** un experimento `Explicit` en `Tests/Experiments`, fuera de la regresión, en la línea de `PlayerSideExperiment.cs`. Mide, por perfil y por mano:
  - el reparto de puntos ganados por lado;
  - la eficacia por lado, con las poblaciones candidatas de P1(c);
  - la frecuencia de cruces entre el lado del plan y el del contacto real.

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

    Con (c), CA-1, CA-4, CA-5 y CA-7 se reescriben y vuelven a revisión.

  Hoy solo hay medición de golpes (≈70 % al revés). Es posible que el reparto de puntos de (a), (b) y (d) quede cerca de 30/70 sea cual sea el perfil, pero falta comprobarlo con P8. (c) es la única opción que neutraliza la geometría, pero es más larga de explicar y es ruidosa en un partido a 7.
  *Recomendación: (b); pasar a (c) con c1–c3 si P8 muestra que (b) no distingue los perfiles.*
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

  Con (b), en un cruce entre plan y contacto (§1.3), la pose puede mostrar un lado y el conteo registrar el otro. La pose no se cambia (fuera de alcance), y P8 mide cuántas veces pasa.
  *Recomendación: (b), porque cuenta el lado que de verdad usó los atributos; (a) si Rafael prefiere que coincida siempre con la animación.*
- **P6. Redondeo.** Drive = ⌊100·d/n + 0,5⌋ y Revés = 100 − Drive.
  *Recomendación: esa regla.*
- **P7. Ubicación de la fila.** No hay ninguna ubicación **dentro** de la tarjeta que conserve los dos oráculos de §1.2:
  - un elemento con nombre dentro de la tarjeta rompe `ZReplayButtonTests.cs:204`;
  - uno entre «Tus puntos» y la duración rompe `ZPointSummaryTests.cs:212-215`;
  - meterlo en el texto de «Tus puntos» rompe `ZPointSummaryTests.cs:140` y el máximo de dos renglones de #144 §5.2 (d).

  Opciones:
  - (a) **Fuera de la tarjeta**, en la capa `match-result`, como hermana anterior a `match-result-card`, con el nombre `match-result-sides` y un estilo propio (por ejemplo el vidrio de la píldora). Con `flex-end` queda justo encima de la tarjeta sin moverla. Conserva los dos oráculos: la tarjeta no gana descendientes y la foto de la capa compara el mismo código antes y después. Su riesgo es de encaje, y lo cubre CA-10 (la tarjeta no se mueve, no tapa a los jugadores ni a la píldora). Si algún test vigente de la capa falla sin cambios, se detiene y vuelve a Rafael.
  - (b) Dentro de la tarjeta, con nombre, después de `match-result-record`. Exige que Rafael autorice ampliar el oráculo de `ZReplayButtonTests.cs:204`, como se hizo con la fila del Reto en #208. Hasta su sí, el oráculo no se toca.
  - (c) Dentro de la tarjeta, **sin nombre**. Pasaría la comparación literal, pero esquiva la intención del oráculo («the card holds exactly this and nothing else that is named»). **Descartada.**
  - (d) Dentro del texto de «Tus puntos». **Descartada** por lo dicho arriba.

  *Recomendación: (a); si Rafael prefiere la fila dentro de la tarjeta, (b) con su sí explícito al cambio de oráculo.*
- **P8. Medición previa** (§4) antes de fijar P1, P3 y P5.
  *Recomendación: medir primero.*
- **P9. Demo y piloto automático.** Contar igual que `PointSummary`, que también cuenta en Demo.
  *Recomendación: igual que `PointSummary`.*
- **P10. Métricas.** No agregar el lado a ninguna línea de métricas.
  *Recomendación: no agregar; CA-11 lo guarda.*
- **P11. Interruptor.** Depende de `ExtendedCardOn`, como «Tus puntos».
  *Recomendación: `ExtendedCardOn`.*
- **P12. Fuente del golpe aceptado.**
  - (a) El director avisa del golpe cuando `RacketContact(PlayerId.Human)` es verdadero (`RallyDirector.cs:498`), con el lado calculado del registro guardado (`resolved`). Solo lectura.
  - (b) El HUD usa el último `Applied` de `ShotResolved`. Cuenta los `Applied` rechazados, y su filtro difiere del director (§1.4).

  *Recomendación: (a).*
- **P13. Modos.** La fila aparece en toda tarjeta de resultado donde aparece «Tus puntos»: partido rápido, Reto y Camino a Los Ángeles. La otra opción es mostrarla solo en el partido rápido.
  *Recomendación: en todas, como «Tus puntos».*

## 7. Pendiente de aprobación de Rafael

Se pide su sí literal a cada punto, o la opción que elija:

- CA-1 a CA-14 (§3), tal como quedan con las opciones recomendadas.
- P1 a P13 (§6). En particular:
  - P7: la ubicación fuera de la tarjeta, o su sí explícito a cambiar el oráculo de `ZReplayButtonTests.cs:204` si prefiere la fila dentro de ella;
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
