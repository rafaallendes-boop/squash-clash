# «Practicar volea»: oferta tras un partido en que la volea fue el golpe que más falló

10 dic 2026. Base `main` `fc2a790` (#176). **Solo spec:** sin tests, sin RED, sin implementación y sin Unity. Escribió Claude (Opus) como arquitecto (AGENTS §2), por encargo de SC-PM en Orca (task `task_c77cb29ee66f`).

**Estado: pendiente de aprobación de los criterios (§9).** Nada de esta spec se implementa hasta la aprobación literal de §9. Todo lo marcado **PROPUESTA** espera la decisión explícita de Rafael (o de SC-Lead, si ese día Rafael delegó).

**Dependencia: #178 sin fusionar.** Esta spec supone fusionada la PR [#178](https://github.com/rafaallendes-boop/squash-clash/pull/178) («feat: enlaza Jugar con la práctica de recepción», rama `codex/practice-after-first-match`). El 10 dic seguía **abierta**; se leyó su head **`4417277b23a05d46325b6aaf09a5fb50deeda33d`** (`gh pr view 178`, `gh pr diff 178`). #178 no trae un archivo de spec: su comportamiento se toma del cuerpo de la PR y del código de ese head. Si #178 cambia antes de fusionarse, o no se fusiona, esta spec se vuelve a leer contra lo que quede en `main` antes de empezar el RED.

Rutas cortas. Las citas `archivo:línea` son de `main` `fc2a790`, salvo las marcadas «#178», que son del head `4417277b`:
- `FirstRunFlow.cs` = `Assets/SquashClash/Runtime/Menu/FirstRunFlow.cs`
- `RallyHud.cs` = `Assets/SquashClash/Runtime/Rally/RallyHud.cs`
- `RallyDirector.cs` = `Assets/SquashClash/Runtime/Rally/RallyDirector.cs`
- `ShotController.cs` = `Assets/SquashClash/Runtime/Shot/ShotController.cs`
- `StrokeOfTheMatch.cs`, `PointEndFields.cs`, `PointSummary.cs`, `PointRules.cs`, `HumanVolley.cs` en `Assets/SquashClash/Core/Rally/`
- `ShotDrills.cs` = `Assets/SquashClash/Core/Shot/ShotDrills.cs`
- `AppBootstrap.cs` = `Assets/SquashClash/Runtime/App/AppBootstrap.cs`; `UserMetrics.cs` = `Assets/SquashClash/Core/Diagnostics/UserMetrics.cs`

## 1. Contexto

- «Entrena tu golpe» ya tiene una tanda de volea: `new ShotDrill("volley", "Volea", 6, 6, 6, 6, 6, 6, 6, 6)` (`ShotDrills.cs:44`), ocho pelotas de la receta de volea.
- #178 agrega el primer enlace entre partido y tanda. Al terminar el **primer** partido completado desde «Jugar», si el jugador perdió al menos 2 saques del rival sin devolverlos, la tarjeta de resultado ofrece «Practicar recepción» junto a «Revancha». El botón abre la tanda `serve` y su tarjeta de fin ofrece «Volver a jugar». Mecanismo, en el head `4417277b`:
  - `RallyHud.ReceptionPracticeMatch` (#178 `RallyHud.cs:61`), el `MatchScore` cuya tarjeta muestra la oferta, y el evento `ReceptionPracticeRequested` (#178 `:62`);
  - `ShowPracticeOffer(bool)` (#178 `:67`), que inserta el botón `match-result-practice-reception` (#178 `:166`) y acorta los textos a «Revancha» · «Practicar recepción» · «Inicio»; la fila usa la clase `sc-result-buttons--practice` (#178 `:65`, `Hud.uss`);
  - del lado del menú, `FirstRunFlow.OpenReceptionPractice` (#178 `FirstRunFlow.cs:760`) lanza la tanda con `LaunchDrill` (#178 `:723`) y marca `receptionLinked`. Luego `PlaceDrillEndActions` (#178 `:828`) pone «Volver a jugar» y «Repetir» en una fila, y `PlayAgainFromDrill` (#178 `:775`) inicia un partido nuevo con la dificultad guardada.
- Esta spec agrega una segunda oferta con el mismo mecanismo: **«Practicar volea»**, cuando en un partido la volea fue claramente el golpe que más falló.

## 2. Alcance y fuera de alcance

**Alcance:**
- Contar en memoria, durante un partido, los puntos que perdió el jugador y atribuirlos a un tipo de golpe (§3), solo para decidir la oferta.
- Ofrecer «Practicar volea» en la tarjeta de resultado cuando se cumple el corte (§4), como máximo una vez por sesión (§5).
- Abrir la tanda existente `volley` desde esa oferta. En su tarjeta de fin, «Volver a jugar», igual que en #178.
- Convivir con la oferta de recepción de #178 (§6), reutilizando su mecanismo en `FirstRunFlow.cs` y `RallyHud.cs`.

**Fuera de alcance:**
- Otros golpes: no hay ofertas nuevas de drive, dos paredes ni saque. Los demás tipos de golpe solo se cuentan para comparar (§3.3).
- Un historial contra el rival o entre partidos: el conteo vive solo durante un partido y se descarta.
- Cambios de física, timing, contrato de contacto, solver, `BallSimulationHost`, el margen de 25 ms (`HumanServeEarlyMs`), `RallyParams`, presets, `DefaultPreset.json`, dificultad, la IA del rival y la tanda `volley` misma (recetas, conteo y récord).
- Líneas nuevas o cambiadas de métricas. Lo único que aparece en las métricas es el evento `menu` que ya emite todo botón de la tarjeta (`RallyHud.Add`, `app.UserEvents?.Menu("result", name)`), ahora con el nombre del botón nuevo. El formato de la línea no cambia.
- Claves nuevas en `PlayerPrefs`: la regla de sesión vive en memoria (§5).
- La oferta de #178, su regla de primer partido, su clave `sc.firstRun.receivingPracticeSeen` y sus exclusiones no cambian. Solo cambia lo que dice §6.

## 3. «Punto perdido por volea»: lo que existe en el código y lo que falta

### 3.1 Lo que existe

**No existe en el código una atribución de un punto perdido a un tipo de golpe.** Se buscó en `main` `fc2a790` y en el head de #178. Lo que hay:

1. **Cómo terminó el punto y quién pegó último, sin tipo de golpe.** `PointEndFields.Cause(cause, tinTouched, reception)` (`PointEndFields.cs:10-19`) clasifica el cierre en `tin` / `error` / `unreachable` / `winner` / `none`, y `PointRules.Striker` (`PointRules.cs:88`) dice quién pegó último. Con eso se escribe la línea `point-end` (`AppBootstrap.cs:369-375`, spec `2026-12-01-point-end-metric.md`) y se arma «Tus puntos» (`PointSummary.cs`). **Ninguno de los dos dice si el golpe fue volea, bote o dos paredes.**
2. **El tipo del intento del jugador, solo dentro de su callback.** `ShotController.LastOpportunity` (`ShotController.cs:67`) vale `Volley` o `Bounce`. Se fija al procesar la orden (`:279`, `OpportunityContract.Select`) y **se reinicia a `Bounce` en cada lanzamiento del host** (`OnLaunched`, `:139`). `LastStrokeBoast` (`:95`, `:400`) dice si el golpe aplicado fue un dos paredes y también se borra en cada lanzamiento. Por eso el código solo los lee **dentro del callback `ShotResolved`**: ver el comentario de `RallyHud.OnStrokeResolved` (`RallyHud.cs:344-350`), «Controller state is read inside the callback», y el de `LastStrokeBoast` (`ShotController.cs:93-94`). En `PointEnded` ya no sirven: el golpe del jugador lanzó la pelota otra vez.
3. **Único precedente de atribuir un punto a un tipo de golpe, solo para puntos ganados.** `StrokeOfTheMatch` (`StrokeOfTheMatch.cs:3-4`, `:13-20`): «A two-wall winner is a point the player won whose last applied stroke was a two-wall one». Guarda el tipo del último golpe aplicado (`pendingBoast`) y lo resuelve en `OnPointEnded(humanWon)`. Cuenta las voleas aplicadas (`Volleys`), pero no las asocia a puntos ni a fallos.
4. **Única atribución exacta de un punto perdido: la recepción del saque de #178.** `FirstRunFlow.OnFirstMatchPointEnded` (#178 `FirstRunFlow.cs:807-818`) cuenta un saque perdido cuando sacó el rival (`pointServer`, tomado en `RallyStarted`, #178 `:801`), ganó el rival por `DoubleBounce`, el jugador no devolvió (`point.Shots==0`), la recepción no es `SystemFault` y no hubo fallas del sistema en el punto (`rally.SystemFaults==pointFaults`).
5. **La volea elegida sin golpe.** En la volea v2 el jugador elige la volea con un toque durante el anillo ámbar; entonces «the bounce of that reception is given up» (`HumanVolley.cs:15-17`) y queda `VolleyCommitted=true` (`ShotController.cs:54`, `:222`). Si después no golpea, `CloseReception` emite un `NoOrder` (`:411-419`) con `LastOpportunity` en `Bounce`, porque esa orden nunca pasó por `Process`. Para el código actual, ese fallo **no es una volea**.

Conclusión: no hay una definición fiable de «punto perdido por volea» que se pueda reutilizar sin agregar nada. Hace falta la pieza de §3.2, **sin implementarla en esta spec**.

### 3.2 PROPUESTA: qué haría falta (para aprobación)

Un conteo puro nuevo en `Core/Rally`, del mismo tipo que `StrokeOfTheMatch` y `PointSummary`. Nombre de trabajo: `MissedStrokeTally`. Es solo vista: nada del juego lo lee. Se alimenta igual que `StrokeOfTheMatch`:

- **En `ShotResolved`**, con la misma puerta que `RallyHud.OnStrokeResolved` (`rally.Active && rally.Match!=null && rally.Phase==RallyPhase.HumanReception`, `RallyHud.cs:347`), se lee el estado del controlador dentro del callback y se guarda el **tipo del último intento del jugador en el punto**:
  - **Volea**: la orden usó `LastOpportunity==Opportunity.Volley`; **o** el resultado es `NoOrder` con `VolleyCommitted==true` (eligió volea, renunció al bote y no golpeó). La segunda rama está sujeta a P2.
  - **Dos paredes**: golpe aplicado con `LastStrokeBoast==true`.
  - **Golpe tras bote**: cualquier otro intento.
- **En `RallyStarted`** se reinicia el tipo guardado y se toman el sacador (`rally.Match.Server`) y `rally.SystemFaults`, como #178 (#178 `FirstRunFlow.cs:801-805`).
- **En `PointEnded`**, si ganó el rival, el punto perdido se atribuye a **una sola** categoría, en este orden:
  1. **Sin atribuir** (no cuenta): `Cause` es `None` o `LaunchFault`; la recepción es `SystemFault` o `NotEvaluable`; o cambió `rally.SystemFaults` durante el punto.
  2. **Saque propio**: sacó el jugador y `Cause==ServiceFault`.
  3. **Recepción del saque**: la condición exacta de #178 (punto 4 de §3.1). Si el jugador intentó volear el saque y no lo devolvió, cuenta aquí y no como volea: #178 manda.
  4. **El tipo del último intento guardado** (volea, dos paredes o golpe tras bote). Eso incluye un golpe aplicado que el jugador mandó a la tabla, fuera o que no llegó al frontis (`Striker==Human` y `Cause` ∈ {`Tin`, `Out`, `NotUp`}), y un intento fallido o sin golpe en la recepción que cerró el punto (`DoubleBounce`, recepción `Air`/`Late`/`NoSwing`/`Unreachable`).
  5. Si el punto lo perdió el jugador sin ningún intento guardado y sin caer en 1–3: golpe tras bote (P3).

**«Punto perdido por volea»** = un punto de un partido que ganó el rival y que el paso 4 atribuye a la volea. **Es una PROPUESTA, no una definición del código.**

### 3.3 Las categorías que se comparan

Volea, Golpe tras bote, Dos paredes, Recepción del saque y Saque propio. Las tres primeras corresponden a lo que el código ya distingue para el intento del jugador (`Opportunity`, `LastStrokeBoast`). Las dos últimas, al sacador y a la regla de #178. Cada una de volea, golpe tras bote y recepción del saque tiene su tanda en `ShotDrills.All` (`volley`, `drive`, `serve`).

## 4. Disparador: «la volea falló claramente» (PROPUESTA para aprobación explícita de Rafael)

Al terminar un partido que **califica**, la tarjeta de resultado ofrece «Practicar volea» si se cumplen **las tres**:

- **(a)** al menos **3** puntos perdidos por volea (§3.2) en ese partido;
- **(b)** la volea es el golpe que más falló: su conteo es **estrictamente mayor** que el de cada otra categoría de §3.3;
- **(c)** la oferta todavía no se mostró en esta sesión (§5).

**Desempate (PROPUESTA): si otra categoría empata con la volea en el máximo, no se ofrece «Practicar volea».** La regla es determinista: depende solo de los conteos del partido y no usa azar ni orden de llegada. Se elige porque «claramente» excluye el empate. La alternativa es un orden fijo de prioridad, con volea antes que golpe tras bote (P4).

**Aviso de la propuesta:** «golpe tras bote» junta casi todos los golpes del jugador, así que es probable que gane (b) en la mayoría de los partidos y que la oferta salga poco. Se deja así porque es lo que pide el encargo. La alternativa está en P5.

**Partido que califica:**
- **Terminado** (`Match.Finished`, fase `MatchOver`): no cuentan los abandonados ni los que se dejan a medias.
- **Del flujo del menú** (`hud.MenuMatch`, `RallyHud.cs:40`): «Jugar», «Revancha» y «Volver a jugar». No cuentan la práctica libre ni el peloteo sin `Match`.
- **Sin piloto automático en ningún momento** (`rally.Autopilot`, el mismo criterio que ya usan los récords con `autopilotSeen`, `RallyHud.cs:633`): no cuenta la Demo.
- **Con la volea disponible para el jugador** (`RallyContext.HumanVolleyV2`, `RallyContext.cs:54`): con la volea apagada desde DEV no hay oferta.
- **El conteo es de un solo `MatchScore`**: una revancha crea un `MatchScore` nuevo (`RallyDirector.cs:239`) y empieza de cero, como `SyncStrokes` (`RallyHud.cs:343`).

## 5. Una vez por sesión

**Qué es una sesión en el código:** la vida del proceso de la app.
- `AppBootstrap` crea `UserMetrics` y llama a `StartSession()` una vez al arrancar el proceso (`AppBootstrap.cs:224`).
- `EndSession()` se llama al destruirse (`AppBootstrap.cs:383-385`).
- Pasar la app a segundo plano y volver no cierra la sesión: solo emite `background`/`foreground` (`UserMetrics.cs`, `ObserveBackground`).
- Si iOS termina el proceso, la próxima apertura es otra sesión. El archivo de métricas también es uno por sesión (`MetricsLog`).

**Regla (PROPUESTA):**
- Un indicador en memoria del flujo del menú (campo de `FirstRunFlow`, sin `PlayerPrefs`) se enciende cuando la oferta **se muestra** en una tarjeta de resultado, aunque el jugador no la toque.
- Mientras el proceso siga vivo, ningún otro partido vuelve a mostrar «Practicar volea».
- Un proceso nuevo empieza con el indicador apagado.
- Si la oferta calificaba pero no se mostró (§6), la regla no se consume.

## 6. Convivencia con «Practicar recepción» de #178

La oferta de #178 solo puede salir en el **primer** partido evaluado de la instalación (#178 `FirstRunFlow.cs:664-672`, `:795-799`), así que las dos ofertas solo pueden coincidir en ese partido.

**Regla (PROPUESTA):** una tarjeta de resultado muestra **como máximo una** oferta de práctica. **Si califican las dos, gana «Practicar recepción»** y «Practicar volea» no se muestra ni consume la regla de §5: puede salir en un partido posterior de la misma sesión.

Por qué:
- la fila de #178 ya pone tres botones de 46 px en una línea, con textos cortos y menos relleno lateral (#178 `Hud.uss`, `sc-result-buttons--practice`), y un cuarto no cabe en el iPhone SE;
- la recepción del saque es la primera barrera del jugador nuevo, y #178 la evalúa una sola vez por instalación.

**Reutilización del mecanismo de #178** (diseño para la implementación, sin código en esta spec):
- `RallyHud.cs`: la oferta pasa a describir **qué tanda** ofrece (por ejemplo, el `MatchScore` junto con el id de tanda `serve` o `volley` y el texto del botón). `ShowPracticeOffer` muestra un solo botón de oferta con ese texto y la misma fila compacta.
  - Si se cambia el nombre `match-result-practice-reception`, se rompen las pruebas de #178. Por eso **se mantiene** para la recepción y se agrega `match-result-practice-volley` para la volea, construido igual y fuera del árbol mientras no se ofrece.
  - El evento genérico lleva el id de la tanda, o se agrega un segundo evento `VolleyPracticeRequested`. Lo decide la implementación, siempre que las pruebas de #178 pasen sin editarse.
- `FirstRunFlow.cs`: `OpenReceptionPractice` se generaliza a «abrir la tanda ofrecida» (`DrillIndex(id)`, `LaunchDrill(false)`), con las mismas guardas: pantalla `None`, `rally.Active`, fase `MatchOver` y el mismo `MatchScore`.
  - `receptionLinked` pasa a valer para cualquier tanda abierta desde una oferta, así que la tarjeta de fin de `volley` también muestra «Volver a jugar» con `PlaceDrillEndActions` y `PlayAgainFromDrill` sin cambios de comportamiento.
  - El conteo de §3.2 se alimenta desde `FirstRunFlow`, que ya escucha `RallyStarted` y `PointEnded` desde #178, o desde `RallyHud`, que ya escucha `ShotResolved` y `PointEnded` para `StrokeOfTheMatch`. **Recomendación:** que el conteo viva en `RallyHud`, junto a `StrokeOfTheMatch`, porque `ShotResolved` solo se lee ahí, y que `FirstRunFlow` decida la oferta al cerrar el partido.

## 7. Textos (español neutro, «tú»)

- Botón en la tarjeta de resultado: **«Practicar volea»**.
- Con la oferta, la fila queda como en #178: **«Revancha»** · **«Practicar volea»** · **«Inicio»**.
- Sin oferta, los textos de siempre («Revancha» o su variante, y «Volver al inicio»).
- Tarjeta de fin de la tanda `volley` abierta desde la oferta: **«Volver a jugar»** (acción principal) y **«Repetir»** en una fila; debajo, **«Elegir otra tanda»** y **«Volver al menú»**, como en #178.
- **Sin línea explicativa en la tarjeta**, por paridad con #178 y para no crecer la tarjeta en el SE. Si se quiere una (P6), el texto propuesto es: **«Se te escaparon N puntos con la volea.»** (con N = 3 o más; nunca singular, por (a)).

## 8. Criterios de aceptación

**Sin iPhone, EditMode** (conteo puro de §3.2):
1. En un partido simulado, un punto que ganó el rival tras una orden del jugador con `Opportunity.Volley` que terminó en `Air` o `Late` (`DoubleBounce`) cuenta como 1 punto perdido por volea.
2. Un golpe de volea aplicado que el jugador mandó a la tabla, fuera o que no llegó al frontis (`Striker==Human`, `Cause` ∈ {`Tin`, `Out`, `NotUp`}) cuenta como 1 punto perdido por volea.
3. Si después de una volea aplicada el rival devolvió y el jugador perdió el punto con un golpe tras bote, ese punto **no** cuenta como volea: cuenta como golpe tras bote.
4. Un saque del rival que el jugador no devolvió con la condición de #178 cuenta como «Recepción del saque», aunque el intento haya sido una volea.
5. Un punto con `SystemFault`, `NotEvaluable`, causa `None` o `LaunchFault`, o con un aumento de `SystemFaults`, no cuenta en ninguna categoría.
6. Un punto que ganó el jugador no cuenta en ninguna categoría.
7. El corte de §4: con 3 voleas y 2 en cada otra categoría hay oferta. Con 2 voleas no hay. Con 3 voleas y 3 golpes tras bote (empate) no hay. Con 4 voleas y 5 golpes tras bote no hay.
8. El conteo se reinicia con cada `MatchScore` nuevo (revancha incluida).

**Sin iPhone, PlayMode** (flujo y vista, con el piloto automático apagado después de preparar el partido o con órdenes de prueba, como `ZFirstMatchPracticeTests` de #178):
9. Un partido del menú, terminado y que cumple (a) y (b), muestra el botón `match-result-practice-volley` con el texto «Practicar volea» y la fila con «Revancha» y «Inicio».
10. Tocar «Practicar volea» cierra el partido y abre la tanda `volley` en la cancha. Su tarjeta de fin muestra «Volver a jugar» y «Repetir» en una fila, y «Volver a jugar» inicia un partido nuevo con la dificultad guardada.
11. En la misma sesión, un segundo partido que también cumple (a) y (b) **no** muestra la oferta.
12. Un partido abandonado, uno de la Demo (con el piloto automático en algún momento) y uno con la volea del jugador apagada desde DEV no muestran la oferta.
13. Si en el primer partido califican las dos ofertas, la tarjeta muestra solo «Practicar recepción». Un partido posterior de la misma sesión que califica para la volea sí muestra «Practicar volea».
14. Sin oferta, la tarjeta de resultado y la tarjeta de fin de cualquier tanda abierta desde el menú conservan exactamente el árbol de `main` (más #178).
15. Todas las pruebas existentes, incluidas `ZFirstMatchPracticeTests` de #178 y las de `StrokeOfTheMatch`, `PointSummary` y `point-end`, pasan **sin editarse**. EditMode y PlayMode completos en el Mac del PO; check-release OK.
16. Ninguna línea de métricas cambia de formato. La única aparición nueva es el evento `menu` con `match-result-practice-volley`.
17. AutoQA: no aplica si la implementación no toca timing, gesto ni contrato (AGENTS §3). Si al leer el estado del controlador dentro de `ShotResolved` hubiera que cambiar algo de `ShotController`, AutoQA pasa a ser obligatorio y se declara.

**Con iPhone** (observación en la ventana de §8 de AGENTS):
18. En el iPhone SE (o el tamaño más chico disponible) y en el iPhone 16 Pro, la fila «Revancha» · «Practicar volea» · «Inicio» cabe en una línea, sin texto cortado, y no tapa otras líneas de la tarjeta.
19. En una partida real con al menos 3 voleas falladas, la oferta aparece y «Volver a jugar» devuelve al partido sin pasar por el menú.

## 9. Reglas de AGENTS que aplican

- **No cambia:** tests existentes, umbrales, criterios, oráculos, física P2, solver, timing, contrato de contacto, reloj, el margen de 25 ms, `BallSimulationHost`, `RallyParams`, presets, `DefaultPreset.json`, defaults `207da8f2c636`, SimulationKey `166a96e319c7` ni los demás hashes de AGENTS §5.
- Zonas protegidas (§4): no se tocan. Si la implementación necesitara tocar el contrato de contacto o el reloj, se detiene y se consulta.
- TDD (§3): el RED se corre y se guarda antes de implementar, con fallo por aserción; luego GREEN. No se declara éxito con cero tests ni con XML viejo.
- Un incremento = una rama y una PR. Si implementa Claude, con Sonnet, y la revisión de Claude no es independiente; revisión cruzada de Codex (§2).
- Ante un defecto o sorpresa: se registra y se detiene, sin reintentar para obtener Pass.
- Fusión e instalación según §2, §7 y §8 de AGENTS. Esta spec no acepta etapas.

## 10. Aprobación

**La fase RED y la implementación parten SOLO tras la aprobación literal de los criterios de §8** y de las PROPUESTAS de §3.2, §4, §5 y §6. La aprueba Rafael, o SC-Lead si Rafael delegó ese día; en ese caso se registra como decisión DELEGADA en `docs/reviews/2026-11-18-po-approvals.md`. **Sin esa aprobación no se escribe código ni tests.** Además, #178 tiene que estar fusionada (o la spec releída contra `main`, como dice el encabezado).

Estado al escribir: **sin aprobación**.

## 11. Preguntas abiertas

- **P1. Corte (a).** ¿3 puntos perdidos por volea en el partido? (PROPUESTA: 3.)
- **P2. Volea elegida sin golpe.** Si el jugador eligió la volea con el toque (renunció al bote) y no golpeó (`NoOrder` con `VolleyCommitted`), ¿cuenta como punto perdido por volea? (PROPUESTA: sí, porque renunció al bote por la volea. Hoy el código no lo marca como volea: §3.1, punto 5.)
- **P3. Punto perdido sin intento guardado.** ¿Va a golpe tras bote, como propone §3.2 paso 5, o queda sin atribuir?
- **P4. Desempate.** ¿Empate = sin oferta (PROPUESTA) u orden fijo de prioridad?
- **P5. Comparación (b).** ¿Se compara la volea con todas las categorías de §3.3 (PROPUESTA, del encargo), o solo con la proporción de voleas falladas sobre las intentadas, para que «golpe tras bote» no tape casi siempre a la volea?
- **P6. Línea explicativa.** ¿Se agrega «Se te escaparon N puntos con la volea.» a la tarjeta? (PROPUESTA: no.)
- **P7. Convivencia.** Cuando califican las dos, ¿gana la recepción (PROPUESTA) y la volea queda disponible para un partido posterior de la sesión?
- **P8. Sesión.** ¿Basta «una vez por proceso», o Rafael prefiere «una vez por día» (que requeriría una clave persistente)?
- **P9. `Unreachable`.** Un intento de volea que el contrato da por inalcanzable, ¿cuenta como fallo de la volea? (PROPUESTA: sí, como #178 cuenta las recepciones `Unreachable`.)
