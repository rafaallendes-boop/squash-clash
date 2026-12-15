# Spec: puntos por lado al final del partido (15 dic 2026)

**Estado:** borrador. Espera el sí de Rafael a los criterios (CA) y a las decisiones (P) de §7. Mientras no lo dé, no se abre RED ni se implementa.
**Autoría:** Claude Opus (claude-opus-5-5), por encargo de SC-PM. Es solo la spec: sin código, sin tests, sin Unity.
**Base:** `origin/main` en `59301ae7`, que incluye #226 (merge `28b8f80f`).
**Origen:** el 15 dic a las 17:51 (Chile) Rafael dijo, literal: «Perfecto. Avanza en esas mejoras. Empieza a desplegar.». SC-Lead priorizó esta mejora en tercer lugar: «Estadísticas por lado: puntos ganados con drive y con revés al final del partido, sobre #226. Cualquier umbral queda para Rafael.». La idea de la línea es de SC-Creativo y la de los porcentajes, del Game Designer.

## 1. Contexto: qué hay hoy

### 1.1 La línea «Tus puntos» de la tarjeta de resultado (#144)
- `Core/Rally/PointSummary.cs:5-37` cuenta en memoria los puntos del jugador de un partido en tres categorías: largos, cortos y errores del rival. Usa las mismas cadenas que la métrica `point-end` (`PointEndFields.Cause` y `.Bounce`, `Core/Rally/PointEndFields.cs:10-23`). Solo sirve para mostrar: ninguna regla del juego la lee.
- `OnPoint(winner, cause, bounce)` (`PointSummary.cs:25-34`) ignora los puntos que no gana el humano. `Line` (`:12-22`) arma «Tus puntos: {0}» (`LocStrings.cs:103`) con singular y plural (`:104-109`). Omite las categorías que están en 0 y queda vacía si el jugador no tiene puntos.
- En `Runtime/Rally/RallyHud.cs`:
  - el campo está en `:37` y la etiqueta `match-result-summary`, en `:41` y `:179`;
  - el conteo se reinicia por `MatchScore` en `SyncStrokes` (`:396`);
  - se alimenta en `OnStrokePointEnded` (`:419-431`; la llamada está en `:424-425`, y lee `rally.Rules?.ShotBounce`);
  - se muestra al terminar el partido (`:740`), solo con `ExtendedCardOn` (`:21`).
- Hay tests: EditMode `PointSummaryTests` y PlayMode `ZPointSummaryTests`, que juega un partido de Demo con semilla fija sobre pantallas simuladas. Los criterios están en `docs/superpowers/specs/2026-12-02-tarjeta-compacta-saludo.md` §5.2 (a)–(e).

### 1.2 El lado de cada golpe del humano
- `StrokeSide { Drive, Backhand }` está en `Core/Shot/BodyFrame.cs:5`. `BodyFrame.SideFor(ball)` (`:17`) da el lado **geométrico**: `Drive` si `ball.x <= body.x` para un diestro. En la física el humano es siempre diestro (`BodyFrame.From` pasa `rightHanded=true`, `:13-16`).
- «Mano: diestro/zurdo» (`Runtime/Visual/Handedness.cs:7-13`, se cambia en `FirstRunFlow.cs:866`) es **solo visual**. El revés dibujado es el lado que el brazo cruza: para el diestro, el `Backhand` geométrico, y para el zurdo, el `Drive` geométrico. La misma regla aparece en `SwingView.cs:89` (`Across`) y en `PlayerTraits.cs:61-66` (`SideOffset`). `FatigueArm.cs:21-26` la usa con `Handedness.Left`, que se lee en cada golpe (`RallyDirector.cs:429-430`).
- **Lado que aplicó los atributos.** `CausalQuality.Solve` y `SolveBoast` (`Core/Shot/CausalQuality.cs:95` y `:112`) calculan `arm.ForSide(body.SideFor(contact))` con el cuerpo en el paso de contacto (`ShotController.cs:332`: `reference.BodyAt(contact.Step)`) y el punto real de contacto. Es el lado en el que actuaron Drive/Revés del perfil (#223/#226).
- **Lado que queda escrito.** `ShotRecord.Side` (`Core/Shot/ShotRecord.cs:53`, un `string`) sale del **contacto planeado** `Plan.Side` (`ShotController.cs:445`) o, en una volea, del plan de volea (`:289`). Se calcula en `PStar`, el punto del plan (`ContactPlanner.cs:54`), así que puede no coincidir con el lado del contacto real si el golpe sale antes o después de `T*` y la pelota cruza la línea del cuerpo. El registro también guarda `ContactStep` y `ContactX/Y/Z` del contacto real (`ShotController.cs:393-396`). `RallyDirector.OnResolved` (`:396-404`) ya reconstruye `reference.BodyAt(record.ContactStep)` con `controller.UsedCausalReference ?? controller.CausalReference` (públicos, `ShotController.cs:67` y `:84`).
- El HUD recibe cada golpe por `ShotController.ShotResolved` (`:119`; se suscribe en `RallyHud.cs:131` y lo maneja en `:411-418`). Allí la condición es la misma que en el director.
- **Golpe aceptado por las reglas.** Un golpe con `Applied` solo es contacto si `PointRules.RacketContact(PlayerId.Human)` lo acepta (`RallyDirector.cs:498`). Si no lo acepta, cuenta como fallo del sistema (`SystemFaults++`).

### 1.3 Lo que falta (trabajo nuevo)
- `PointResult` (`RallyDirector.cs:16-24`) **no** trae lado ni quién pegó último. `PointRules.Striker` (`Core/Rally/PointRules.cs:88`) dice quién pegó último y se lee con `rally.Rules` (`RallyDirector.cs:88`) cuando se dispara `PointEnded`.
- **No existe** ningún campo, evento ni conteo que guarde el lado del último golpe aceptado del humano en el punto, ni un conteo de puntos por lado en el partido. Hay que crearlos.
- **El saque del humano no tiene lado.** `RallyDirector` lanza el saque solo (`:303`, `LaunchToRival(context.Serve(...))`). El gesto únicamente elige el tipo, `ServeType.Lob` o `ServeType.Drive` (`:233`). Ese `Drive` es un **tipo de saque**, no el lado del golpe. No hay `ShotRecord` del saque por `ShotResolved`.
- `PlayerAttribute.Drive` (`PlayerCatalog.cs:11`) es otro atributo del laboratorio DEV, distinto de `Forehand` (spec de tipos de jugador §13.2b). Los identificadores nuevos deben usar `Forehand`/`Backhand` o `StrokeSide`, nunca un `Drive` suelto.

### 1.4 Perfiles y lado fuerte
- El rating del par está en `Editor/PlayerSelection/Players.v1.json`, en los ejes `Forehand` y `Backhand` (índices 7 y 8), y suma 100 (`PlayerCatalog.cs:104-105`). Valores en `59301ae7`: Completo 50/50, Fondista 50/50, **Definidor 65/35** (fuerte de drive) y **Estratega 30/70** (fuerte de revés).
- El perfil del partido se lee con `rally.MatchProfileId` (`RallyDirector.cs:56`; el HUD ya lo usa en `RallyHud.cs:404`) y `PlayerCatalog.Rating` (`PlayerCatalog.cs:35`).
- En español el juego dice «Drive» y «Revés» (`LocStrings.cs:26-27`, `trait.forehand` y `trait.backhand`). En inglés dice «Forehand» y «Backhand».
- **Geometría.** Cerca del 70 % de los golpes del humano caen en el lado `Backhand` geométrico. Se midió entre 67 y 72 % (spec de tipos de jugador §12.1) y 70,62 % en Completo (`docs/validation/2026-12-15-a1/a1-M/sides.tsv`). Por eso el peso es 0,7/0,3 (`PlayerTraits.cs:12-15`). **No hay medición de puntos ganados por lado**: las cifras existentes cuentan golpes, no puntos.

## 2. Alcance

**Dentro**
- Una línea nueva en la tarjeta de resultado del partido, a la vista del jugador, con los puntos que ganó por lado (Drive o Revés). El formato sale de P1, P4 y P6.
- La regla de qué cuenta como punto de un lado (P2) y de qué lado es cada golpe (P5).
- El destaque del lado fuerte del perfil elegido (P3).
- Textos en español neutro, tuteando, y en inglés.
- Tests EditMode y PlayMode de §4, con RED guardado antes de implementar.

**Fuera**
- Cualquier cambio de juego: física, solver, timing, contrato de contacto, reloj, gesto, IA del rival, `DefaultPreset.json`, `RallyParams` y atributos. Los hashes de §5 de AGENTS no cambian.
- Métricas: no se agrega ningún campo a `point-end`, `shot` ni otra línea (P10).
- Estadísticas acumuladas entre partidos, récords, carrera, Reto y Game Center.
- Modos de práctica («Entrena tu golpe», «Practicar volea», «Practicar recepción»): no tienen tarjeta de resultado de partido.
- El lado de los golpes del rival y los puntos que pierde el humano (salvo que P2 diga otra cosa).
- Cambiar el texto o la lógica de «Tus puntos» de #144.
- Umbrales de cualquier tipo. Si alguno aparece (un mínimo de puntos, un margen para «lado fuerte»), lo decide Rafael (P3, P4).

## 3. Criterios de aceptación

Cada CA dice cómo se verifica. Donde un CA depende de una P, lleva la opción recomendada entre corchetes. Si Rafael elige otra, el CA se reescribe antes del RED.

- **CA-1. Conteo puro (EditMode).** Una clase nueva de Core, sin dependencias de Unity (por ejemplo `Core/Rally/SidePointSummary.cs`), recibe por punto el ganador y el lado dibujado del último golpe aceptado del humano en ese punto, o «sin lado». Cuenta solo los puntos que gana el humano y tienen lado [P2]. Un punto del rival, un punto sin ganador o un punto del humano sin lado no suman a ningún lado. `Reset` deja todo en cero.
- **CA-2. Lado dibujado (EditMode).** Para las cuatro combinaciones (lado geométrico `Drive`/`Backhand` × diestro/zurdo), el lado mostrado sigue la regla de `PlayerTraits.SideOffset` (`PlayerTraits.cs:64`). Diestro: `Drive`→Drive y `Backhand`→Revés. Zurdo: `Drive`→Revés y `Backhand`→Drive. La mano que vale es la del momento del golpe [P5].
- **CA-3. Mismo lado que aplicó los atributos (PlayMode).** En un partido de Demo completo con semilla fija, para cada golpe aceptado del humano, el lado geométrico que usa la función nueva es igual a `reference.BodyAt(record.ContactStep).SideFor(new Vector3(record.ContactX, record.ContactY, record.ContactZ))`, que es la fórmula de `CausalQuality.cs:95/112`. Incluye voleas y dos paredes si el partido los tiene; el test informa cuántos hubo [P5].
- **CA-4. Texto (EditMode).** En español la línea es «Por lado: Drive 67 % · Revés 33 %» y en inglés, «By side: Forehand 67% · Backhand 33%» [P1, P7]. Los porcentajes son enteros y suman 100 [P6]. «Drive», «Revés», «Forehand» y «Backhand» salen de `trait.forehand` y `trait.backhand`. Los casos se fijan con valores exactos: 6/3, 1/0, 0/1, 1/7, 4/4 y 1/2.
- **CA-5. Muestras chicas (EditMode).** Si no hay ningún punto con lado (0 puntos del humano, partido perdido 0-7, o solo puntos sin lado), la línea queda vacía y la etiqueta, oculta. Con un solo lado se muestran los dos («Drive 100 % · Revés 0 %») [P4]. No hay mínimo de puntos [P4].
- **CA-6. Lado fuerte (EditMode y PlayMode).** La función que elige el lado fuerte da Drive para el Definidor (65/35), Revés para el Estratega (30/70) y ninguno para Completo, Fondista y `null`/referencia. La elección compara solo los ratings, sin umbral [P3]. En PlayMode, con el Definidor y con el Estratega, solo el elemento de ese lado lleva la clase de destaque (por ejemplo `sc-result-side--strong`). Con Completo, ningún elemento la lleva. Con zurdo, el destaque sigue al lado dibujado.
- **CA-7. Cuadra con el marcador (PlayMode).** Al terminar un partido de Demo completo, Drive + Revés + «sin lado» = `rally.Match.Human`. El recuento por lado coincide con un recuento independiente hecho en el propio test: el test se suscribe a `ShotResolved` y `PointEnded`, toma el último golpe aceptado del humano en cada punto y calcula su lado con `BodyFrame.SideFor` desde `ContactStep` y `ContactX/Y/Z`.
- **CA-8. Ciclo de vida (PlayMode).** La revancha y salir del modo empiezan de cero, como `PointSummary` en `SyncStrokes` (`RallyHud.cs:396`). Con `ExtendedCardOn` apagado, la línea no se ve [P11].
- **CA-9. Encaje (PlayMode).** Se prueba con el texto más largo, en inglés y en español, junto con el texto más largo de «Tus puntos», el golpe del partido y el récord de 4 partes. En los 4 perfiles de pantalla de `ZPointSummaryTests` siguen pasando los criterios de encaje de la tarjeta (spec 2026-12-02 §5.2 (d) y los que esa sección cita), y la línea nueva ocupa un solo renglón.
- **CA-10. Métricas iguales (PlayMode, guarda).** Las líneas de métricas de un partido de Demo con semilla fija son las mismas, con los mismos campos, en número y orden, como en §5.2 (e) de la spec 2026-12-02.
- **CA-11. Juego idéntico (guarda).** El diff de la PR no toca `ShotController`, `OpportunityContract`, `ClockMap`, `SimClock`, física, solver, `DefaultPreset.json`, `RallyParams` ni la IA. Lo que se agregue a `RallyDirector` o `RallyHud` solo lee, y no cambia ninguna decisión. Pasan sin cambios los tests que fijan los hashes de §5 (`RivalAiTests`, `ServeReceptionMarginTests`, `ServeTests`). Pasan EditMode y PlayMode completos en el Mac del PO.
- **CA-12. #144 intacto (guarda).** `PointSummaryTests` y `ZPointSummaryTests` pasan sin modificarse, y el texto de «Tus puntos» no cambia.
- **CA-13. En el iPhone (observación).** Rafael ve la línea en la tarjeta de resultado de un partido real con un perfil fuerte de un lado (Definidor o Estratega), la lee sin cortes y el destaque marca el lado del perfil. Es observación, no Pass automático.

## 4. Qué se prueba sin iPhone y qué con iPhone

- **EditMode** (`scripts/test.sh editmode <filtro>`): CA-1, CA-2, CA-4, CA-5 y la parte pura de CA-6.
- **PlayMode** (`scripts/test.sh playmode <filtro>`, gate oficial en el Mac del PO): CA-3, CA-6 en la tarjeta, CA-7, CA-8, CA-9, CA-10 y CA-12.
- **AutoQA:** no aplica, porque el cambio no toca timing, gesto ni contrato (AGENTS §3). Si la implementación tuviera que tocar `ShotController` o el contrato, se detiene: es zona protegida (§4) y además haría obligatorio AutoQA.
- **check-release:** sí, como en toda fusión.
- **Con iPhone:** solo CA-13, en una build de TestFlight o en una ventana coordinada (§8). No hace falta una instalación aparte para esta mejora.
- **Medición opcional antes de aprobar el formato (P8):** un experimento `Explicit` en `Tests/Experiments`, fuera de la regresión, en la línea de `PlayerSideExperiment.cs`. Contaría puntos ganados por lado y por perfil, para que Rafael vea qué cifras verá un jugador típico.

## 5. Reglas de AGENTS que aplican

- **TDD (§3):** primero los tests nuevos y un esqueleto neutro que compile (la línea vacía y ningún destaque). El RED tiene que fallar por aserción; un error CS no es RED. Se corre y se guarda antes de implementar, en `docs/validation/evidence/2026-12-XX-puntos-por-lado/red/`, solo `README.md` y XML: nunca `.log`, identificadores del teléfono ni rutas privadas. Después, GREEN con los mismos filtros y las puertas completas. Cero tests, XML viejo, `NotEvaluated` o una corrida incompleta nunca cuentan como aprobado.
- **Un solo Unity (§3):** el lock `/Users/rafaallendes/sc-unity.lock` con `until mkdir …; do sleep 20; done` y `rmdir` al terminar.
- **Zonas protegidas (§4):** timing, contrato de contacto, reloj, física P2, solver, M2-4, `DefaultPreset.json` y SimulationKey no se tocan. Esta mejora solo lee.
- **Hashes de §5:** no cambian. Si alguno cambiara, se detiene y se informa.
- **No tocar spec, escenarios, umbrales ni criterios para pasar (§3).** Cualquier umbral nuevo lo decide Rafael (§7, «cambiar umbrales o criterios» es exclusivo del PO). Las P de esta spec no se presentan como un sí de Rafael.
- **Idioma (§3):** código, identificadores y commits en inglés; documentación en español. Los textos del juego van en español neutro, tuteando, y en inglés (#192/#201). En español es «Drive», no «Derecha» (spec de tipos de jugador §13.2b).
- **Una PR por incremento (§2),** con commits pequeños y fusión con puertas sobre el head exacto integrado con `main`.
- **Autoría y revisión:** si implementa un subagente Sonnet, la revisión de Opus no es independiente y se declara. Sin Codex desde el 13 dic.
- **Ante un defecto o sorpresa:** se registra y se detiene, sin reintentar para obtener Pass (§2).

## 6. Decisiones

- **P1. Formato.**
  - (a) Conteo: «Drive 6 · Revés 3».
  - (b) Reparto en %: «Drive 67 % · Revés 33 %», qué parte de tus puntos con lado se ganó con cada lado; suman 100.
  - (c) Eficacia por lado en %: de los puntos que se definieron después de tu último golpe de ese lado, cuántos ganaste. Necesita contar también los puntos perdidos.
  - (d) (b) con el conteo entre paréntesis.

  Hay dos lecturas posibles de la nota del Game Designer. Con (b), el 70 % geométrico pesa igual que en (a), y la mayoría verá algo cercano a 30/70 sea cual sea su perfil. Solo (c) corrige la geometría, pero es más larga de explicar y es ruidosa en un partido a 7.
  *Recomendación: (b), por simple y porque suma 100; si Rafael quiere que el lado fuerte «se note» en la cifra, (c).*
- **P2. Qué cuenta como punto de un lado.** Opciones: (a) solo golpes ganadores tuyos (`winner` y `unreachable`); (b) cualquier punto que ganas en el que existe un último golpe tuyo aceptado, con el lado de ese golpe. (b) incluye ganadores, «no llega» y errores del rival (tin, fuera, no sube) después de tu golpe. En los dos casos:
  - las voleas y los dos paredes cuentan por su lado;
  - el saque tuyo no tiene lado: un saque directo o un error del rival al restarlo queda «sin lado»;
  - una falta de saque del rival queda «sin lado»;
  - los puntos que pierdes no cuentan.

  *Recomendación: (b), porque se explica en una frase («ganaste el punto y tu último golpe fue de drive»).*
- **P3. Destaque del lado fuerte.** (a) Sin destaque. (b) Marcar con estilo (color o peso) el nombre del lado con mayor rating del perfil, sin texto que juzgue; con empate, nada. (c) Destacar según el resultado frente a lo esperado, lo que necesita un umbral.
  *Recomendación: (b), sin umbral: solo compara los ratings Forehand y Backhand del perfil. (c) solo con un umbral que fije Rafael.*
- **P4. Muestras chicas** (un partido a 7 deja de 0 a 7 puntos tuyos).
  - Sin puntos con lado (0 puntos, 0-7, o solo puntos «sin lado»): la línea se oculta.
  - Con un solo lado: se muestran los dos lados, con 0 % en el que no tiene puntos.
  - Mínimo de puntos para mostrar porcentajes (sería un umbral, de Rafael).

  *Recomendación: ocultar con 0, mostrar siempre los dos lados y no poner mínimo.*
- **P5. Lado de cada golpe.** (a) `ShotRecord.Side`, del contacto planeado (`ShotController.cs:445`/`:289`). (b) El lado del contacto real, con la fórmula que aplicó los atributos (`CausalQuality.cs:95/112`), llevado a la mano dibujada en el momento del golpe. (c) El lado geométrico, sin considerar la mano.
  *Recomendación: (b), porque es el lado en el que actuaron Drive/Revés del perfil.*
- **P6. Redondeo.** Drive = ⌊100·d/n + 0,5⌋ y Revés = 100 − Drive, en enteros.
  *Recomendación: esa regla.*
- **P7. Ubicación y texto.** (a) Etiqueta nueva `match-result-sides` debajo de «Tus puntos», con el mismo estilo, y el texto «Por lado: Drive 67 % · Revés 33 %» / «By side: Forehand 67% · Backhand 33%». (b) Agregarlo a la misma línea de «Tus puntos», que rompería el máximo de dos renglones de #144 §5.2 (d).
  *Recomendación: (a).*
- **P8. Medición previa.** Un experimento `Explicit` (§4) con puntos por lado y perfil antes de fijar P1 y P3, o pasar directo a implementar.
  *Recomendación: medir primero; es barato y convierte P1 y P3 en cifras.*
- **P9. Demo y piloto automático.** Contar igual que `PointSummary`, que también cuenta en Demo, o no mostrar la línea en Demo.
  *Recomendación: igual que `PointSummary`.*
- **P10. Métricas.** Agregar el lado a la línea `point-end` o no.
  *Recomendación: no; queda fuera de alcance y CA-10 lo guarda.*
- **P11. Interruptor.** Que la línea dependa de `ExtendedCardOn`, como «Tus puntos», o que tenga uno propio.
  *Recomendación: `ExtendedCardOn`.*
- **P12. Fuente del «último golpe aceptado».** (a) El director registra el lado cuando `RacketContact(PlayerId.Human)` es verdadero (`RallyDirector.cs:498`). Solo lectura, y lo reinicia el inicio de cada punto. (b) El HUD toma el último `ShotRecord` con `Applied` de `ShotResolved`. Falla en el caso raro de un golpe con `Applied` que las reglas rechazan (`SystemFaults`).
  *Recomendación: (a), con la condición de CA-11 de que no cambie ninguna decisión.*

## 7. Pendiente de aprobación de Rafael

Se pide su sí literal a cada punto, o la opción que elija:

- CA-1 a CA-13 (§3), tal como quedan con las opciones recomendadas.
- P1 (formato), P2 (qué cuenta), P3 (destaque, sin umbral), P4 (muestras chicas, sin mínimo), P5 (lado del contacto real con la mano dibujada), P6 (redondeo), P7 (ubicación y texto), P8 (medición previa), P9 (Demo), P10 (métricas), P11 (interruptor) y P12 (fuente del golpe aceptado).
- Cualquier umbral (mínimo de puntos en P4, margen en P3 (c)) es exclusivo de Rafael. Esta spec no propone ninguno.

Esta spec no aprueba, no acepta etapas ni autoriza implementar, fusionar o instalar (AGENTS §2, §7 y §8).
