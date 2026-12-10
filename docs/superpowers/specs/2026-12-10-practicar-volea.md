# «Practicar volea»: oferta tras un partido en que la volea fue el golpe que más falló

10 dic 2026. Base `main` `fc2a790` (#176). **Solo spec:** sin tests, sin RED, sin implementación y sin Unity. Escribió Claude (Opus) como arquitecto (AGENTS §2), por encargo de SC-PM en Orca (task `task_c77cb29ee66f`).

**Revisión 2 (10 dic).** Corrige los hallazgos 1–7 de la revisión independiente de Codex sobre `3437ccc` ([comentario en #180](https://github.com/rafaallendes-boop/squash-clash/pull/180#issuecomment-7590744670)). Cada hallazgo se verificó contra el código citado antes de corregir. Los cambios están en §1, §3, §4, §5, §6, §8, §10 y §11.

**Revisión 3 (10 dic).** Corrige los hallazgos nuevos del re-chequeo de Codex sobre `ac5acd8` ([comentario en #180](https://github.com/rafaallendes-boop/squash-clash/pull/180#issuecomment-7591118398)): B1 (prioridad de la recepción del saque en la tabla de §3.2 y en los criterios 5, 6, 8 y 10), B2 (`Unreachable` de una orden de volea es un caso defensivo: §3.1, §3.2, criterio 6 y P9), el criterio 17 (control sin oferta) y el alcance de las pruebas y de AutoQA (§6 y criterios 21, 22 y 25). No cambia la numeración de los criterios ni de las decisiones P.

**Revisión 4 (10 dic).** Atiende el hallazgo 6 del re-chequeo de Codex ([comentario en #180](https://github.com/rafaallendes-boop/squash-clash/pull/180#issuecomment-7591118398)): agrega `ShotDrillMode.OnShotResolved` a los lectores actuales de `LastOpportunity` en §3.1 (punto 2) y ajusta el recuento de §2 de cuatro a cinco. No cambia criterios de §8 ni decisiones P1–P10.

**Estado: pendiente de aprobación.** Hay que aprobar los criterios de §8 y las decisiones P1–P10 de §11; qué se aprueba y cómo está en §10. Nada de esta spec se implementa ni se prueba antes de esa aprobación literal. Todo lo marcado **PROPUESTA** espera la decisión explícita de Rafael (o de SC-Lead, si ese día Rafael delegó).

**Dependencia: #178 sin fusionar.** Esta spec supone fusionada la PR [#178](https://github.com/rafaallendes-boop/squash-clash/pull/178) («feat: enlaza Jugar con la práctica de recepción», rama `codex/practice-after-first-match`). El 10 dic seguía **abierta**; se leyó su head **`4417277b23a05d46325b6aaf09a5fb50deeda33d`** (`gh pr view 178`, `gh pr diff 178`, `git show`). #178 no trae un archivo de spec: su comportamiento se toma del cuerpo de la PR y del código de ese head. Si #178 cambia antes de fusionarse, o no se fusiona, esta spec se vuelve a leer contra lo que quede en `main` antes de empezar el RED.

Rutas cortas. Las citas `archivo:línea` son de `main` `fc2a790`, salvo las marcadas «#178», que son del head `4417277b`:
- `FirstRunFlow.cs` = `Assets/SquashClash/Runtime/Menu/FirstRunFlow.cs`; `FirstMatchHints.cs` en la misma carpeta
- `RallyHud.cs` = `Assets/SquashClash/Runtime/Rally/RallyHud.cs`; `RallyDirector.cs` en la misma carpeta
- `ShotController.cs`, `GesturePreview.cs` y `VolleyBurstView.cs` en `Assets/SquashClash/Runtime/Shot/`
- `ReplayRecorder.cs` = `Assets/SquashClash/Runtime/Visual/ReplayRecorder.cs`
- `BallSimulationHost.Shot.cs` = `Assets/SquashClash/Runtime/Ball/BallSimulationHost.Shot.cs`
- `StrokeOfTheMatch.cs`, `BestPoint.cs`, `PointEndFields.cs`, `PointSummary.cs`, `PointRules.cs`, `HumanVolley.cs`, `RallyContext.cs`, `RallyParams.cs` y `RallySim.cs` en `Assets/SquashClash/Core/Rally/`
- `ContactContract.cs` y `ShotDrills.cs` en `Assets/SquashClash/Core/Shot/`
- `AppBootstrap.cs` = `Assets/SquashClash/Runtime/App/AppBootstrap.cs`; `UserMetrics.cs` = `Assets/SquashClash/Core/Diagnostics/UserMetrics.cs`
- `Hud.uss` = `Assets/SquashClash/Runtime/Resources/Visual/Hud.uss`; `ZFirstMatchPracticeTests.cs` = `Assets/SquashClash/Tests/PlayMode/ZFirstMatchPracticeTests.cs` (#178)

## 1. Contexto

- «Entrena tu golpe» ya tiene una tanda de volea: `new ShotDrill("volley", "Volea", 6, 6, 6, 6, 6, 6, 6, 6)` (`ShotDrills.cs:44`), ocho pelotas de la receta de volea.
- #178 agrega el primer enlace entre partido y tanda. Vigila **el primer partido elegible iniciado desde «Jugar»**, no cualquier primer partido:
  - solo se vigila si lo inicia «Jugar» (`StartMatch(fromPlay)`), la instalación todavía no está evaluada y el saque nuevo está encendido (#178 `FirstRunFlow.cs:664-672`);
  - la instalación cuenta como evaluada si la clave `sc.firstRun.receivingPracticeSeen` vale 1. `ReadPriorHistory` la pone en 1 antes del primer partido si ya hay historial de récords, así que una instalación con partidos anteriores no recibe la oferta (#178 `:788-799`);
  - deja de vigilarlo, sin gastar la evaluación, si el partido se abandona o se reemplaza (una revancha crea otro `MatchScore`), si la Demo juega en algún momento o si se usa el saque viejo (#178 `:818-824`).
- Al terminar ese partido, si el jugador perdió al menos 2 saques del rival sin devolverlos (#178 `:807-817`), la tarjeta de resultado ofrece «Practicar recepción» junto a «Revancha». El botón abre la tanda `serve`, y su tarjeta de fin ofrece «Volver a jugar». Mecanismo, en el head `4417277b`:
  - `RallyHud.ReceptionPracticeMatch` (#178 `RallyHud.cs:61`) guarda el `MatchScore` cuya tarjeta muestra la oferta; `ReceptionPracticeRequested` (#178 `:62`) es el evento del botón;
  - `ShowPracticeOffer(bool)` (#178 `:67`) inserta el botón `match-result-practice-reception` (#178 `:166`) y acorta los textos a «Revancha» · «Practicar recepción» · «Inicio». La fila usa la clase `sc-result-buttons--practice` (#178 `:65`; #178 `Hud.uss:286-287`);
  - del lado del menú, `FirstRunFlow.OpenReceptionPractice` (#178 `FirstRunFlow.cs:760`) lanza la tanda con `LaunchDrill` (#178 `:723`) y marca `receptionLinked`. Luego `PlaceDrillEndActions` (#178 `:828`) pone «Volver a jugar» y «Repetir» en una fila, y `PlayAgainFromDrill` (#178 `:775`) inicia un partido nuevo con la dificultad guardada.
- Esta spec agrega una segunda oferta con el mismo mecanismo: **«Practicar volea»**, cuando en un partido la volea fue claramente el golpe que más falló.

## 2. Alcance y fuera de alcance

**Alcance:**
- Contar en memoria, durante un partido, los puntos que perdió el jugador y atribuirlos a un tipo de golpe (§3). Ese conteo solo sirve para decidir la oferta.
- Ofrecer «Practicar volea» en la tarjeta de resultado cuando se cumple el corte (§4), como máximo una vez por sesión (§5).
- Abrir la tanda existente `volley` desde esa oferta. En su tarjeta de fin, «Volver a jugar», igual que en #178.
- Convivir con la oferta de recepción de #178 (§6), reutilizando su mecanismo en `FirstRunFlow.cs` y `RallyHud.cs`.

**Fuera de alcance:**
- Otros golpes: no hay ofertas nuevas de drive, dos paredes ni saque. Los demás tipos de golpe solo se cuentan para comparar (§3.3).
- Un historial contra el rival o entre partidos: el conteo vive solo durante un partido y se descarta.
- Cambios de física, timing, contrato de contacto, solver, `BallSimulationHost`, el margen de 25 ms (`HumanServeEarlyMs`), `RallyParams`, presets, `DefaultPreset.json`, dificultad, la IA del rival y la tanda `volley` misma (recetas, conteo y récord). Tampoco se toca `ShotController`: solo se lee su estado, como ya lo hacen otros cinco lectores (§3.1).
- Líneas nuevas o cambiadas de métricas. Lo único que aparece en las métricas es el evento `menu` que ya emite todo botón de la tarjeta (`RallyHud.Add`, `app.UserEvents?.Menu("result", name)`), ahora con el nombre del botón nuevo. El formato de la línea no cambia.
- Claves nuevas en `PlayerPrefs`: la regla de sesión vive en memoria (§5).
- La oferta de #178 no cambia: ni su regla de primer partido elegible, ni la clave `sc.firstRun.receivingPracticeSeen`, ni sus exclusiones, ni su conteo `firstMatchMisses` con su predicado (#178 `FirstRunFlow.cs:800-817`). Solo cambia lo que dice §6.

## 3. «Punto perdido por volea»: lo que existe en el código y lo que falta

### 3.1 Lo que existe

**No existe en el código una atribución de un punto perdido a un tipo de golpe.** Se buscó en `main` `fc2a790` y en el head de #178. Lo que hay:

1. **Cómo terminó el punto y quién pegó último, sin tipo de golpe.**
   - `PointEndFields.Cause(cause, tinTouched, reception)` (`PointEndFields.cs:10-19`) clasifica el cierre en `tin` / `error` / `unreachable` / `winner` / `none`.
   - `PointRules.Striker` (`PointRules.cs:88`) dice quién pegó último.
   - Con eso se escribe la línea `point-end` (`AppBootstrap.cs:369-375`, spec `2026-12-01-point-end-metric.md`) y se arma «Tus puntos» (`PointSummary.cs`). **Ninguno de los dos dice si el golpe fue volea, bote o dos paredes.**
   - `PointResult.Reception` solo se llena cuando la causa es `DoubleBounce` (`RallyDirector.cs:604`). El director la deduce del registro de la última recepción del jugador en `HumanReceptionResult` (`RallyDirector.cs:496-505`): `Air`/`Late`, `Unreachable`, `NoSwing` (para `NoOrder` o para un registro de otro vuelo), `SystemFault` y, para todo lo demás, `NotEvaluable`.
2. **El tipo del intento del jugador y el ciclo del controlador.**
   - `ShotController.LastOpportunity` (`ShotController.cs:67`) vale `Volley` o `Bounce`. Se fija al procesar una orden (`Process`, `:279`, `OpportunityContract.Select`) y se reinicia a `Bounce` en cada lanzamiento del host (`OnLaunched`, `:139`).
   - `LastStrokeBoast` (`:95`) se calcula en `Finish` (`:400`). Vale `true` para un golpe aplicado `Perfect` o `Valid` cuya resolución autoritativa usó el resolvedor de dos paredes sin caer al frontis (`:344`). También se borra en cada lanzamiento (`:139`).
   - **El golpe aplicado del jugador no lanza de nuevo:** reemplaza la predicción del vuelo y emite `ShotApplied` (`BallSimulationHost.Shot.cs:129-144`). La devolución del rival sí lanza: `LaunchToHuman` (`RallyDirector.cs:581-587`) llama a `Host.Launch` (`:331`).
   - Por eso, si el propio golpe del jugador cierra el punto (tabla, fuera, no llega al frontis), el estado del controlador sobrevive hasta `PointEnded`. Si el rival devolvió, ya no.
   - Igualmente, todos los lectores actuales capturan el estado dentro del callback, y la propuesta hace lo mismo:
     - `RallyHud.OnStrokeResolved` (`RallyHud.cs:344-351`, con la puerta en `:348`; comentario «Controller state is read inside the callback»);
     - `FirstMatchHints.OnShotResolved` (`FirstMatchHints.cs:202-211`);
     - `ReplayRecorder.OnStroke` (`ReplayRecorder.cs:100-108`);
     - `VolleyBurstView.OnDelivered`, en `PresentationDelivered` (`VolleyBurstView.cs:34-40`);
     - `ShotDrillMode.OnShotResolved` (`Assets/SquashClash/Runtime/Shot/ShotDrillMode.cs:176-184`, suscrito a `ShotResolved` en `:50`; lee `LastOpportunity` en `:183`).
   - **Volea y dos paredes no se excluyen en el código:**
     - el gesto puede apuntar a la lateral en cualquier recepción de un partido: `M24.AllowSide` (`GesturePreview.cs:107-108`) lo abre `SideAimGate=()=>Active` (`RallyDirector.cs:132`);
     - el resolvedor elige el dos paredes por `order.Side` (`ShotController.cs:333-344`), sin mirar `LastOpportunity` (`:279`);
     - por eso un mismo golpe aplicado puede ser volea y dos paredes. `StrokeOfTheMatch` y `BestPoint` cuentan las dos marcas por separado, sin excluirlas.
3. **Precedentes de atribuir un punto a un tipo de golpe: solo puntos ganados.**
   - `StrokeOfTheMatch` (`StrokeOfTheMatch.cs:3-4`, `:13-21`): «A two-wall winner is a point the player won whose last applied stroke was a two-wall one». Guarda el tipo del último golpe aplicado (`pendingBoast`) y lo resuelve en `OnPointEnded(humanWon)`. Cuenta las voleas aplicadas (`Volleys`), pero no las asocia a puntos ni a fallos.
   - `BestPoint` (`BestPoint.cs:27-47`) guarda las voleas aplicadas del punto que selecciona. Si no hay punto ganado, selecciona el rally más largo, aunque lo haya ganado el rival (`:43`). Aun así no les atribuye la derrota.
   - Ninguno atribuye un punto **perdido** a un tipo de golpe.
4. **Única atribución exacta de un punto perdido: la recepción del saque de #178.**
   - `FirstRunFlow.OnFirstMatchPointEnded` (#178 `FirstRunFlow.cs:807-813`) cuenta un saque perdido cuando se cumplen todas estas condiciones:
     - sacó el rival (`pointServer`, tomado en `RallyStarted`, #178 `:801-803`);
     - ganó el rival por `DoubleBounce`;
     - `point.Shots==0`;
     - `point.Reception != SystemFault`;
     - no hubo fallas del sistema en el punto (`rally.SystemFaults==pointFaults`).
   - **Del campo de recepción, solo excluye `SystemFault`.** Un saque del rival con `DoubleBounce`, cero golpes y recepción `NotEvaluable`, sin fallas nuevas del sistema, **sí cuenta** para #178.
5. **Los intentos sin orden y los dos orígenes de `Unreachable`.**
   - `CloseReception` (`ShotController.cs:411-419`) emite un `ShotResolved` cuando la recepción termina sin una orden aceptada (`!AttemptConsumed`, `:415`):
     - `NoOrder` si había plan de bote o volea ofrecida (`Plan.Exists||Volley.Exists`);
     - `Unreachable` si no había ninguno de los dos.
   - En los dos casos `LastOpportunity` queda en `Bounce`, porque esa orden nunca pasó por `Process`.
   - Si el jugador eligió la volea con el toque (volea v2: «the bounce of that reception is given up», `HumanVolley.cs:15-17`), `VolleyCommitted` queda en `true` (`ShotController.cs:54`, `:222`).
   - El otro origen de `Unreachable` es una orden **procesada** cuyo plan visible tiene `Exists==false` (`ContactContract.cs:76`, a través de `OpportunityContract.Decide`, `ShotController.cs:283`, y `Finish`, `:289`). Ahí `LastOpportunity` sí está fijado (`:279`).
   - **Con el contrato actual, ese `Unreachable` solo sale con `LastOpportunity==Bounce`** (hallazgo B2):
     - `Select` elige la volea solo si `volley.Exists` (`OpportunityContract.cs:12`), y `Exists` exige `Plan.Exists` (`VolleyPlanner.cs:20`);
     - el controlador solo presenta planes de volea que existen (`ShotController.cs:168-173`; la volea elegida, `:216`, `:222-223`);
     - sin un plan visible, el contrato da `NotEvaluable` (`ContactContract.cs:73-74`), y `Unreachable` solo cuando el plan visible tiene `Exists==false` (`:76`);
     - el plan de bote sí se presenta aunque no exista (`ShotController.cs:161`).
   - Por eso, una orden de volea `Unreachable` no la emite el controlador actual. En §3.2 se trata como **caso defensivo** del conteo puro (P9).
   - `AttemptConsumed` (`:270`, `:275`, `:415`) deja un solo `ShotResolved` por recepción.
   - El director solo acepta el registro del vuelo actual (`record.LaunchId==flightLaunchId`, `RallyDirector.cs:372`, `:499`).

Conclusión: no hay una definición fiable de «punto perdido por volea» que se pueda reutilizar sin agregar nada. Hace falta la pieza de §3.2, **sin implementarla en esta spec**.

### 3.2 PROPUESTA: qué haría falta (para aprobación)

Un conteo puro nuevo en `Core/Rally`, del mismo tipo que `StrokeOfTheMatch` y `PointSummary`. Nombre de trabajo: `MissedStrokeTally`. Es solo vista: nada del juego lo lee. Se alimenta en tres momentos.

**A. En `ShotResolved`**, con la misma puerta que `RallyHud.OnStrokeResolved` (`rally.Active && rally.Match!=null && rally.Phase==RallyPhase.HumanReception`, `RallyHud.cs:348`), se guarda **un solo intento: el último**, con su `record.LaunchId` y su tipo. El tipo se lee del controlador dentro del callback y es **uno solo**, decidido en este orden:
1. **Sin tipo**: `record.Result` es `SystemFault` o `NotEvaluable`.
2. **Volea**:
   - una orden procesada con `LastOpportunity==Opportunity.Volley`: fallada (`Failed`, `Air`/`Late`), `Unreachable` del contrato (**caso defensivo**: el controlador actual no lo emite, §3.1 punto 5; P9) o golpe aplicado, **también si fue un dos paredes** (`LastStrokeBoast==true`, P10);
   - o `NoOrder` con `VolleyCommitted==true`: el jugador eligió la volea, renunció al bote y no golpeó (P2).
3. **Dos paredes**: golpe aplicado con `LastStrokeBoast==true` y `LastOpportunity==Opportunity.Bounce`.
4. **Golpe tras bote**: todo lo demás, es decir:
   - una orden procesada con `LastOpportunity==Opportunity.Bounce`: fallada, `Unreachable` del contrato o aplicada sin dos paredes;
   - `NoOrder` sin volea elegida, aunque se haya ofrecido una;
   - `Unreachable` de `CloseReception`, sin plan ni volea (P9).

**B. En `RallyStarted`** se hacen tres cosas:
- se borra el intento guardado;
- se toman el sacador (`rally.Match.Server`) y `rally.SystemFaults`, como #178 (#178 `FirstRunFlow.cs:801-803`);
- se anota si el punto tiene la volea v2 del jugador, para la elegibilidad de §4.

**C. En `PointEnded`**, primero se decide cuál es el **intento terminal**. Es el intento guardado si su `LaunchId` es el lanzamiento del último vuelo del punto (`app.Host.LaunchId` cuando se emite `PointEnded`):
- el golpe del jugador no lanza de nuevo, así que su golpe aplicado que cierra el punto es terminal;
- la devolución del rival sí lanza, así que el registro de la recepción del jugador que cerró el punto es terminal;
- un intento de un vuelo anterior del mismo punto, por ejemplo una volea aplicada que el rival devolvió, **no es terminal** y se ignora.

Es la misma regla con la que el director acepta solo el registro del vuelo actual (`RallyDirector.cs:372`, `:499`). Si en el RED la lectura de `app.Host.LaunchId` en `PointEnded` no diera el vuelo final, se registra y se detiene: no se cambia el criterio.

Después, si ganó el rival, el punto perdido se atribuye a **una sola** categoría, en este orden:
1. **Sin atribuir**: cambió `rally.SystemFaults` durante el punto.
2. **Saque propio**: sacó el jugador y `Cause==ServiceFault`. El saque del jugador no pasa por `ShotResolved` (`ServeAim`, `ShotController.cs:97-99`, `:263`).
3. **Recepción del saque**: el predicado de #178 **tal cual**: sacó el rival, `DoubleBounce`, `Shots==0` y recepción distinta de `SystemFault` (#178 `FirstRunFlow.cs:811-812`); la condición de fallas ya la cubre el paso 1.
   - Incluye las recepciones `NotEvaluable`, `NoSwing`, `Unreachable`, `Air` y `Late`, y también la volea elegida sin golpe.
   - **#178 manda** (hallazgo 3): este paso va **antes** de descartar `NotEvaluable`. Así el conteo de «Recepción del saque» da lo mismo que `firstMatchMisses` de #178 con los mismos puntos.
4. **Sin atribuir**, en cualquiera de estos casos (solo se llega aquí **fuera del caso #178**: el paso 3 ya tomó los saques del rival no devueltos):
   - `Cause` es `None` o `LaunchFault`. Esas causas dejan `Winner` nulo (`PointRules.cs:185`), así que no deberían llegar aquí; se deja por defensa;
   - la recepción del punto es `SystemFault` o `NotEvaluable`;
   - el intento terminal es «sin tipo».
   - Los dos campos `NotEvaluable` van juntos: en un cierre `DoubleBounce`, un intento terminal `NotEvaluable` deja también la recepción en `NotEvaluable` (`RallyDirector.cs:498-504`). Dentro del caso #178 los dos dan Recepción del saque (paso 3); fuera de él, Sin atribuir.
5. **El tipo del intento terminal** (volea, dos paredes o golpe tras bote). Cubre dos situaciones:
   - el golpe aplicado del jugador que fue a la tabla, salió fuera o no llegó al frontis (`Striker==Human`, `Cause` ∈ {`Tin`, `Out`, `NotUp`});
   - el registro de la recepción que cerró el punto (`DoubleBounce`).
6. **Sin intento terminal**: golpe tras bote (P3), aunque en un vuelo anterior del punto haya habido una volea.

**Resultado por caso** (punto que ganó el rival, sin fallas nuevas del sistema). El «caso #178» es un saque del rival no devuelto que cumple el predicado del paso 3; **todo cierre que lo cumpla va a Recepción del saque, sea cual sea el intento**. Las filas marcadas «fuera del caso #178» valen solo cuando ese predicado no se cumple:

| Caso | Categoría |
|---|---|
| Orden con `LastOpportunity==Volley` fallada (`Air`/`Late`), cierre `DoubleBounce`, fuera del caso #178 | Volea |
| Volea aplicada que fue a la tabla, salió fuera o no llegó al frontis | Volea |
| Golpe aplicado que es volea **y** dos paredes (`LastStrokeBoast==true`) y pierde el punto | Volea (P10) |
| Dos paredes tras bote aplicado que pierde el punto | Dos paredes |
| Golpe tras bote aplicado que pierde el punto, o fallado fuera del caso #178 | Golpe tras bote |
| `NoOrder` con `VolleyCommitted==true` (volea elegida sin golpe), fuera del caso #178 | Volea (P2) |
| `NoOrder` sin volea elegida, con o sin volea ofrecida, fuera del caso #178 | Golpe tras bote |
| `Unreachable` del contrato con `LastOpportunity==Volley`, fuera del caso #178. **Caso defensivo**: el controlador actual no lo emite (§3.1 punto 5) | Volea (P9) |
| `Unreachable` del contrato con `LastOpportunity==Bounce`, fuera del caso #178 | Golpe tras bote |
| `Unreachable` de `CloseReception` (sin plan ni volea), fuera del caso #178 | Golpe tras bote (P9) |
| Volea aplicada en un vuelo anterior; el rival devolvió y el jugador falló tras bote | Golpe tras bote |
| Volea aplicada en un vuelo anterior; el punto cerró sin intento terminal | Golpe tras bote (P3); la volea anterior no cuenta |
| Saque del jugador con `ServiceFault` | Saque propio |
| Saque del rival no devuelto (`Shots==0`, `DoubleBounce`), con cualquier intento: volea elegida sin golpe, volea fallada, intento tras bote fallado, `NoOrder` sin volea elegida o `Unreachable` | Recepción del saque (#178) |
| Lo mismo con intento terminal `NotEvaluable` y recepción `NotEvaluable` (los dos campos juntos) | Recepción del saque (#178) |
| Saque del rival devuelto de volea (no cumple `Shots==0`) y esa volea fue a la tabla | Volea |
| Aumento de `SystemFaults` en el punto | Sin atribuir |
| Recepción `SystemFault` con intento terminal `SystemFault`, dentro o fuera del caso #178 (#178 excluye `SystemFault`) | Sin atribuir |
| Intento terminal `NotEvaluable` y recepción `NotEvaluable`, fuera del caso #178 | Sin atribuir |
| Punto que ganó el jugador | No cuenta |

**«Punto perdido por volea»** = un punto de un partido que ganó el rival y que el paso 5 atribuye a la volea. **Es una PROPUESTA, no una definición del código.**

### 3.3 Las categorías que se comparan

Volea, Golpe tras bote, Dos paredes, Recepción del saque y Saque propio. Son **mutuamente excluyentes**: cada punto perdido cae en una sola categoría o en ninguna (§3.2).
- Las tres primeras corresponden a lo que el código distingue para el intento del jugador (`Opportunity`, `LastStrokeBoast`). Cuando las dos señales coinciden, gana la volea (P10).
- Las dos últimas corresponden al sacador y a la regla de #178.
- Volea, golpe tras bote y recepción del saque tienen su tanda en `ShotDrills.All` (`volley`, `drive`, `serve`).

## 4. Disparador: «la volea falló claramente» (PROPUESTA para aprobación explícita de Rafael)

Al terminar un partido **elegible**, la tarjeta de resultado ofrece «Practicar volea» si se cumplen **las tres**:

- **(a)** al menos **3** puntos perdidos por volea (§3.2) en ese partido;
- **(b)** la volea es el golpe que más falló: su conteo es **estrictamente mayor** que el de **cada una** de las otras cuatro categorías de §3.3;
- **(c)** la oferta todavía no se mostró en esta sesión (§5).

**Desempate (PROPUESTA): si otra categoría empata con la volea en el máximo, no se ofrece «Practicar volea».** La regla es determinista: depende solo de los conteos del partido y no usa azar ni orden de llegada. Se elige porque «claramente» excluye el empate. La alternativa es un orden fijo de prioridad, con volea antes que golpe tras bote (P4).

**Aviso de la propuesta:** «golpe tras bote» junta casi todos los golpes del jugador, así que es probable que gane (b) en la mayoría de los partidos y que la oferta salga poco. Se deja así porque es lo que pide el encargo. La alternativa está en P5.

**Partido elegible** (todas):
- **Terminado** (`Match.Finished`, fase `MatchOver`): no cuentan los abandonados ni los que se dejan a medias.
- **Del flujo del menú** (`hud.MenuMatch`, `RallyHud.cs:40`): «Jugar», «Revancha» y «Volver a jugar». No cuentan la práctica libre ni el peloteo sin `Match`.
- **Sin piloto automático en ningún momento del partido.** Es el mismo criterio que `autopilotSeen` de los récords (`RallyHud.cs:532`, `:539`, `:633`): si la Demo se encendió en cualquier punto, el partido no es elegible, **aunque después se apague**.
- **Con la volea v2 del jugador en todos los puntos del partido.**
  - En cada `RallyStarted` se lee `rally.Params.VolleyEnabled!=0 && rally.Params.HumanVolleyMode>=2`. Es lo mismo que `RallyContext.HumanVolleyV2` (`RallyContext.cs:54`), leído desde `Params` como hace #178 con `OldServe` (#178 `FirstRunFlow.cs:824`).
  - Los cambios DEV de volea se aplican desde el punto siguiente (`RallyDirector.cs:172-185`, `:247-248`). Por eso, un partido en que algún punto se jugó sin volea o con v1 no es elegible, aunque al cierre la volea v2 esté encendida.
  - Por qué: la oferta se define para la volea que el jugador elige con el toque. Es el modo por defecto, `HumanVolleyMode=3` (`RallyParams.cs:71`), y P2 depende de `VolleyCommitted`, que solo existe en v2. En v1 la volea se ofrece sin toque (`RallyDirector.cs:321`).
- **El conteo es de un solo `MatchScore`**: una revancha crea un `MatchScore` nuevo (`RallyDirector.cs:239`) y empieza de cero, como `SyncStrokes` (`RallyHud.cs:343`).

## 5. Una vez por sesión

**Qué es una sesión en el código:** la vida del proceso de la app.
- `AppBootstrap` crea `UserMetrics` y llama a `StartSession()` una vez al arrancar el proceso (`AppBootstrap.cs:224`).
- `EndSession()` se llama al destruirse (`AppBootstrap.cs:383-385`).
- Pasar la app a segundo plano y volver no cierra la sesión: solo emite `background`/`foreground` (`UserMetrics.cs`, `ObserveBackground`).
- Si iOS termina el proceso, la próxima apertura es otra sesión. El archivo de métricas también es uno por sesión (`MetricsLog`).

**Regla (PROPUESTA):**
- El indicador es un campo **de instancia** de `FirstRunFlow`: no es `static` ni está en `PlayerPrefs`. Se enciende cuando la oferta **se muestra** en una tarjeta de resultado, aunque el jugador no la toque.
- Mientras el proceso siga vivo, ningún otro partido vuelve a mostrar «Practicar volea».
- Un proceso nuevo crea un `FirstRunFlow` nuevo, que empieza con el indicador apagado.
- Si la oferta calificaba pero no se mostró (§6), la regla no se consume.

**Cobertura del reinicio de sesión.** Una prueba no puede matar el proceso, así que se cubren las tres partes que lo componen:
- (i) la oferta no escribe ni cambia ninguna clave de `PlayerPrefs` (criterio 17);
- (ii) una instancia nueva del flujo empieza con el indicador apagado (criterio 17);
- (iii) en el iPhone se observa que cerrar la app y volver a abrirla es otra sesión (criterio 27).

## 6. Convivencia con «Practicar recepción» de #178

La oferta de #178 solo puede salir en el **primer partido elegible iniciado desde «Jugar»** de una instalación que no esté evaluada (§1; #178 `FirstRunFlow.cs:664-672`, `:788-799`, `:818-824`). Por eso las dos ofertas solo pueden coincidir en ese partido.

**Regla (PROPUESTA):** una tarjeta de resultado muestra **como máximo una** oferta de práctica. **Si califican las dos, gana «Practicar recepción»** y «Practicar volea» no se muestra ni consume la regla de §5: puede salir en un partido posterior de la misma sesión.

Por qué:
- la recepción del saque es la primera barrera del jugador nuevo, y #178 la evalúa una sola vez por instalación;
- con dos ofertas, la fila tendría cuatro botones. Hoy la fila de la tarjeta compacta puede envolver (`flex-wrap: wrap`, `Hud.uss:258`, `:284`, iguales en `main` y en #178). La prueba del SE de #178 verifica que cada botón quede dentro de la capa y mida al menos 44×44 (#178 `ZFirstMatchPracticeTests.cs:319-325`), pero **no** compara la posición vertical de los tres botones. Que «Revancha» · «Practicar recepción» · «Inicio» queden en una sola fila no está medido en #178, y cuatro botones lo harían menos probable.

**La fila única es un criterio a medir en la PR de implementación (#180 es solo spec), no un hecho heredado de #178:** criterio 21 en PlayMode y criterio 26 en el iPhone.

**Reutilización del mecanismo de #178** (diseño para la implementación, sin código en esta spec):
- `RallyHud.cs`: la oferta pasa a describir **qué tanda** ofrece (por ejemplo, el `MatchScore` junto con el id de tanda `serve` o `volley` y el texto del botón). `ShowPracticeOffer` muestra un solo botón de oferta con ese texto y la misma fila compacta.
  - Si se cambia el nombre `match-result-practice-reception`, se rompen las pruebas de #178. Por eso **se mantiene** para la recepción y se agrega `match-result-practice-volley` para la volea, construido igual y fuera del árbol mientras no se ofrece.
  - El evento genérico lleva el id de la tanda, o se agrega un segundo evento `VolleyPracticeRequested`. Lo decide la implementación, siempre que las pruebas de #178 pasen sin editarse.
- `FirstRunFlow.cs`: `OpenReceptionPractice` se generaliza a «abrir la tanda ofrecida» (`DrillIndex(id)`, `LaunchDrill(false)`), con las mismas guardas: pantalla `None`, `rally.Active`, fase `MatchOver` y el mismo `MatchScore`.
  - `receptionLinked` pasa a valer para cualquier tanda abierta desde una oferta, así que la tarjeta de fin de `volley` también muestra «Volver a jugar» con `PlaceDrillEndActions` y `PlayAgainFromDrill` sin cambios de comportamiento.
  - El predicado y el conteo de #178 (`OnFirstMatchRallyStarted`, `OnFirstMatchPointEnded` hasta `firstMatchMisses++`, `WatchFirstMatch`; #178 `:800-824`) **no se modifican**. Solo puede cambiar qué hace la línea que asigna la oferta al cerrar el partido (#178 `:815`) para describir la tanda.
  - **Recomendación:** que el conteo de §3.2 viva en `RallyHud`, junto a `StrokeOfTheMatch`, porque ahí ya se escucha `ShotResolved` con la puerta de `:348` (`RallyHud.cs:345-351`), y que `FirstRunFlow` decida la oferta al cerrar el partido.

## 7. Textos (español neutro, «tú»)

- Botón en la tarjeta de resultado: **«Practicar volea»**.
- Con la oferta, la fila queda como en #178: **«Revancha»** · **«Practicar volea»** · **«Inicio»**.
- Sin oferta, los textos de siempre («Revancha» o su variante, y «Volver al inicio»).
- Tarjeta de fin de la tanda `volley` abierta desde la oferta: **«Volver a jugar»** (acción principal) y **«Repetir»** en una fila; debajo, **«Elegir otra tanda»** y **«Volver al menú»**, como en #178.
- **Sin línea explicativa en la tarjeta**, por paridad con #178 y para no crecer la tarjeta en el SE. Si se quiere una (P6), el texto propuesto es: **«Se te escaparon N puntos con la volea.»** (con N = 3 o más; nunca singular, por (a)).

## 8. Criterios de aceptación

Todos se aprueban antes del RED (§10). Un criterio que no se pueda observar queda **sin observar**: no se da por cumplido y se registra.

**Sin iPhone, EditMode** (conteo puro de §3.2; cada caso con puntos simulados en que ganó el rival y sin fallas nuevas del sistema, salvo que se diga otra cosa):
1. Orden de volea fallada: un intento terminal con `Opportunity.Volley` que terminó en `Air` o `Late`, con cierre `DoubleBounce` y fuera del caso #178, cuenta 1 en Volea.
2. Volea aplicada perdedora: un golpe aplicado con `Opportunity.Volley` que fue a la tabla, salió fuera o no llegó al frontis (`Striker==Human`, `Cause` ∈ {`Tin`, `Out`, `NotUp`}) cuenta 1 en Volea.
3. Volea y dos paredes (hallazgo 1, P10):
   - un golpe aplicado con `Opportunity.Volley` y `LastStrokeBoast==true` que pierde el punto cuenta 1 en Volea y 0 en Dos paredes;
   - un dos paredes tras bote (`Opportunity.Bounce`, `LastStrokeBoast==true`) que pierde el punto cuenta 1 en Dos paredes.
4. Intento terminal (hallazgo 2, P3):
   - tras una volea aplicada en un vuelo anterior, el rival devolvió y el jugador perdió con un intento tras bote: cuenta 1 en Golpe tras bote y 0 en Volea;
   - tras una volea aplicada en un vuelo anterior, el punto cerró sin intento terminal: cuenta 1 en Golpe tras bote y 0 en Volea.
5. `NoOrder` (P2), fuera del caso #178 (dentro de él, criterio 8):
   - con `VolleyCommitted==true` cuenta 1 en Volea;
   - sin volea elegida, con o sin volea ofrecida, cuenta 1 en Golpe tras bote.
6. `Unreachable` (P9), fuera del caso #178 (dentro de él, criterio 8):
   - desenlaces que el controlador actual puede emitir:
     - del contrato con `Opportunity.Bounce` cuenta 1 en Golpe tras bote;
     - de `CloseReception`, sin plan ni volea, cuenta 1 en Golpe tras bote;
   - **caso defensivo, en una prueba aparte:** un registro `Unreachable` con `Opportunity.Volley`, simulado en el conteo puro, cuenta 1 en Volea. El controlador actual no lo emite (§3.1 punto 5), así que esta prueba no afirma que ocurra en un partido.
7. Saque propio: un saque del jugador con `ServiceFault` cuenta 1 en Saque propio, sin ningún `ShotResolved` en el punto.
8. Recepción del saque (hallazgo 3): un saque del rival con el predicado de #178 cuenta 1 en Recepción del saque y 0 en Volea en cada uno de estos casos:
   - el jugador eligió la volea y no golpeó;
   - la volea falló;
   - el intento fue tras bote;
   - no hubo orden y no se eligió la volea (`NoOrder`);
   - el intento fue `Unreachable` (del contrato con `Opportunity.Bounce` o de `CloseReception`);
   - el intento terminal y la recepción fueron `NotEvaluable` (los dos campos juntos).
9. Saque del rival devuelto de volea (no cumple `Shots==0`), con esa volea a la tabla: cuenta 1 en Volea.
10. Puntos que no cuentan en ninguna categoría:
    - un punto con aumento de `SystemFaults`;
    - uno con intento terminal y recepción `SystemFault`, dentro o fuera del caso #178 (#178 excluye `SystemFault`);
    - **fuera del caso #178**, uno con intento terminal y recepción `NotEvaluable` (los dos campos juntos), por ejemplo un punto con golpes previos que cerró por `DoubleBounce`. Dentro del caso #178, el mismo par cuenta en Recepción del saque (criterio 8);
    - un punto que ganó el jugador.
11. Exclusión: en una secuencia mixta con todos los casos de 1–10, la suma de las cinco categorías más los puntos sin atribuir es igual al número de puntos perdidos.
12. El corte de §4:
    - con 3 en Volea y 2 en cada una de las otras cuatro hay oferta;
    - con 2 en Volea no hay;
    - con 3 en Volea y 3 en Golpe tras bote (empate) no hay;
    - con 3 en Volea y 3 en Recepción del saque (empate) no hay;
    - con 4 en Volea y 5 en Golpe tras bote no hay.
13. El conteo se reinicia con cada `MatchScore` nuevo (revancha incluida).

**Sin iPhone, PlayMode** (flujo y vista). En los casos positivos se usan órdenes de prueba con la Demo **apagada desde el inicio del partido y nunca encendida en él**, como `ZFirstMatchPracticeTests` de #178, y la volea v2 encendida en todos los puntos:
14. Un partido elegible, terminado, que cumple (a) y (b) muestra el botón `match-result-practice-volley` con el texto «Practicar volea», en la fila con «Revancha» e «Inicio».
15. Tocar «Practicar volea» cierra el partido y abre la tanda `volley` en la cancha. Su tarjeta de fin muestra «Volver a jugar» y «Repetir» en una fila, y «Volver a jugar» inicia un partido nuevo con la dificultad guardada.
16. En la misma sesión (la misma instancia de `FirstRunFlow`), un segundo partido elegible que también cumple (a) y (b) **no** muestra la oferta.
17. Reinicio de sesión (§5):
    - la aparición de la oferta no crea ni cambia ninguna clave de `PlayerPrefs`. El cierre del partido ya escribe claves heredadas en el mismo refresco (`sc.firstRun.receivingPracticeSeen` de #178, #178 `FirstRunFlow.cs:814`; récords, #178 `RallyHud.cs:651-652`), así que no basta un antes/después del cierre. Se usa un **control sin oferta**: el mismo partido, desde el mismo estado de `PlayerPrefs` restaurado antes de cada corrida, una vez con la oferta y otra sin ella (por ejemplo, con la regla de §5 ya consumida); al cierre, las claves y sus valores son idénticos en las dos corridas;
    - una instancia nueva del flujo, la que crea un proceso nuevo, vuelve a mostrar la oferta en un partido elegible que cumple (a) y (b).
    - Si el arnés de PlayMode no permite crear esa instancia nueva sin tocar producción ni pruebas existentes, se registra y se detiene, sin cambiar el criterio.
18. No muestran la oferta, aunque el conteo cumpla (a) y (b):
    - un partido abandonado;
    - uno en que la Demo estuvo encendida en algún punto y después se apagó;
    - uno en que la volea se apagó, o se pasó a v1, desde DEV a mitad del partido (efectivo desde el punto siguiente);
    - uno que empezó sin volea v2 y la encendió a mitad del partido.
19. Si en el primer partido elegible desde «Jugar» califican las dos ofertas, la tarjeta muestra solo «Practicar recepción». Un partido posterior de la misma sesión que califica para la volea sí muestra «Practicar volea».
20. Sin oferta, la tarjeta de resultado y la tarjeta de fin de cualquier tanda abierta desde el menú conservan exactamente el árbol de `main` más #178.
21. Fila única, a medir en la PR de implementación (#180 es solo spec):
    - en la resolución del iPhone SE que usan las pruebas de #178, «Revancha», «Practicar volea» e «Inicio» tienen la misma posición vertical (`worldBound.y`, con la tolerancia de redondeo a píxeles que se declare en el RED);
    - cada botón mide al menos 44×44 y queda dentro de la capa.
22. La oferta de #178 conserva su comportamiento:
    - las pruebas de `ZFirstMatchPracticeTests` pasan **sin editarse**;
    - el diff de la PR de implementación no cambia el predicado ni el conteo de #178 (#178 `FirstRunFlow.cs:800-814`, `:818-824`), lo que se verifica con `git diff`;
    - si el arnés permite provocar sin tocar producción una recepción `NotEvaluable` de un saque del rival, se agrega el caso en PlayMode: con 2 saques perdidos, uno de ellos `NotEvaluable`, sale «Practicar recepción». Si no lo permite, se declara y la cobertura de ese caso queda en el criterio 8 y en el diff.
23. Todas las pruebas existentes, incluidas las de `StrokeOfTheMatch`, `BestPoint`, `PointSummary` y `point-end`, pasan **sin editarse**. EditMode y PlayMode completos en el Mac del PO; check-release OK.
24. Ninguna línea de métricas cambia de formato. La única aparición nueva es el evento `menu` con `match-result-practice-volley`.
25. AutoQA: no aplica si la implementación no toca timing, gesto ni contrato (AGENTS §3); esta spec no cambia `ShotController`. Cambiar `ShotController` queda fuera de alcance (§2, §9): si la implementación lo necesitara, se detiene y se consulta. La obligatoriedad de AutoQA que traería ese cambio no lo autoriza.

**Con iPhone** (observación en la ventana de §8 de AGENTS):
26. En el iPhone SE (o el tamaño más chico disponible) y en el iPhone 16 Pro, la fila «Revancha» · «Practicar volea» · «Inicio» cabe en **una** línea, sin texto cortado, y no tapa otras líneas de la tarjeta.
27. Flujo real en el iPhone:
    - en una sesión nueva (app cerrada desde el selector y abierta de nuevo), con un partido elegible (§4) en que la oferta aparezca y la de recepción no compita, tocar «Practicar volea» abre la tanda `volley`, y «Volver a jugar» devuelve a un partido sin pasar por el menú;
    - el iPhone no muestra el conteo y esta spec no agrega líneas de métricas. Por eso, que la oferta salga exactamente cuando se cumplen (a) y (b), con ventaja estricta sobre cada categoría, se prueba en los criterios 12 y 14, no aquí;
    - si en la ventana no sale la oferta, el criterio 27 queda sin observar.

## 9. Reglas de AGENTS que aplican

- **No cambia:** tests existentes, umbrales, criterios, oráculos, física P2, solver, timing, contrato de contacto, reloj, el margen de 25 ms, `BallSimulationHost`, `ShotController`, `RallyParams`, presets, `DefaultPreset.json`, defaults `207da8f2c636`, SimulationKey `166a96e319c7` ni los demás hashes de AGENTS §5.
- Zonas protegidas (§4): no se tocan. Si la implementación necesitara tocar el contrato de contacto o el reloj, se detiene y se consulta.
- TDD (§3): el RED se corre y se guarda antes de implementar, con fallo por aserción; luego GREEN. No se declara éxito con cero tests ni con XML viejo.
- Un incremento = una rama y una PR. Si implementa Claude, con Sonnet, y la revisión de Claude no es independiente; revisión cruzada de Codex (§2).
- Ante un defecto o sorpresa: se registra y se detiene, sin reintentar para obtener Pass.
- Fusión e instalación según §2, §7 y §8 de AGENTS. Esta spec no acepta etapas.

## 10. Aprobación

**Antes de escribir tests o de iniciar el RED tienen que quedar aprobados, de forma literal:**
1. **Los criterios 1–27 de §8**, uno por uno o en bloque.
2. **Las decisiones P1–P10 de §11**, cada una con la opción PROPUESTA o con su alternativa:
   - P1 (corte), P2 (volea elegida sin golpe), P3 (sin intento terminal), P4 (desempate), P5 (comparación), P6 (línea explicativa), P7 (convivencia), P8 (sesión), P9 (`Unreachable`) y P10 (volea frente a dos paredes);
   - si alguna se decide por la alternativa, se actualizan la spec y los criterios afectados, y esos criterios se vuelven a aprobar antes del RED.
3. **Las PROPUESTAS de §3.2** (conteo e intento terminal), **§4** (corte y elegibilidad), **§5** (sesión) y **§6** (convivencia), que dependen de esas decisiones.

La aprueba Rafael, o SC-Lead si Rafael delegó ese día. En ese caso se registra como decisión DELEGADA en `docs/reviews/2026-11-18-po-approvals.md`. **Sin esa aprobación no se escribe código ni tests.** Además, #178 tiene que estar fusionada, o la spec releída contra `main` (encabezado).

Estado al escribir: **sin aprobación**.

## 11. Preguntas abiertas

- **P1. Corte (a).** ¿3 puntos perdidos por volea en el partido? (PROPUESTA: 3.)
- **P2. Volea elegida sin golpe.** Si el jugador eligió la volea con el toque (renunció al bote) y no golpeó (`NoOrder` con `VolleyCommitted==true`), fuera del caso #178, ¿cuenta como punto perdido por volea? (PROPUESTA: sí, porque renunció al bote por la volea. Hoy el código no lo marca como volea: §3.1, punto 5. Alternativa: golpe tras bote.)
- **P3. Punto perdido sin intento terminal.** Si el último vuelo del punto no tiene intento del jugador, aunque un vuelo anterior haya tenido una volea, ¿va a golpe tras bote (PROPUESTA, §3.2 paso 6) o queda sin atribuir?
- **P4. Desempate.** ¿Empate = sin oferta (PROPUESTA) u orden fijo de prioridad?
- **P5. Comparación (b).** ¿Se compara la volea con todas las categorías de §3.3 (PROPUESTA, del encargo), o solo con la proporción de voleas falladas sobre las intentadas, para que «golpe tras bote» no tape casi siempre a la volea?
- **P6. Línea explicativa.** ¿Se agrega «Se te escaparon N puntos con la volea.» a la tarjeta? (PROPUESTA: no.)
- **P7. Convivencia.** Cuando califican las dos, ¿gana la recepción (PROPUESTA) y la volea queda disponible para un partido posterior de la sesión?
- **P8. Sesión.** ¿Basta «una vez por proceso», o Rafael prefiere «una vez por día» (que requeriría una clave persistente)?
- **P9. `Unreachable`.** Tiene dos orígenes (§3.1, punto 5):
  - una orden de volea que el contrato da por inalcanzable, ¿cuenta como fallo de la volea? (PROPUESTA: sí, como #178 cuenta las recepciones `Unreachable`). **Caso defensivo:** con el contrato actual el controlador no lo emite, porque solo presenta planes de volea que existen (§3.1 punto 5); se decide para el conteo puro y se prueba aparte (criterio 6);
  - `Unreachable` de `CloseReception`, cuando no había plan ni volea: no hubo volea ofrecida. ¿Va a golpe tras bote (PROPUESTA) o queda sin atribuir?
- **P10. Volea y dos paredes en el mismo golpe.** Si un golpe aplicado es volea (`LastOpportunity==Volley`) y dos paredes (`LastStrokeBoast==true`) a la vez y pierde el punto, ¿cuenta como Volea (PROPUESTA) o como Dos paredes? Razón de la propuesta: la oferta es de la volea, la tanda `volley` entrena ese momento de contacto, y la oportunidad se define para todo intento, incluidos los fallados, mientras que `LastStrokeBoast` solo existe para golpes aplicados.
