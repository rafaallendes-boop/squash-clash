# «Recepción del saque»: tanda nueva de «Entrena tu golpe» (SP-57)

8 dic 2026. Base `main` `5dfdbef` (#168). Solo spec: sin código, sin Unity, sin lock. Escribió Claude (Opus) como arquitecto (AGENTS §2).

**Origen.** Ítem 3 del plan del 8 dic, según el brief de SC-PM: ««Recepción del saque» como una tanda nueva dentro de Entrena tu golpe, reusando las tandas, el contador y el récord. Es pulir, no un modo nuevo. Va con spec y RED. No cambia física, timing ni el margen de 25 ms. Las decisiones de la spec las toma SC-Lead hoy.» Delegación de Rafael, 8 dic 11:02, literal según el brief: «Hoy puedes tomar decisiones por mi». Las decisiones de §9 quedan registradas como **DELEGADAS a SC-Lead**. La aceptación de First Rally y First Match sigue siendo de Rafael (AGENTS §7).

**Estado: ronda 2.** P1–P9 decididas por SC-Lead (**DELEGADAS**, 8 dic 11:20; §9 y §10). Esta ronda atiende los 5 bloqueantes y los 2 no bloqueantes de la revisión de Codex sobre `95c94e4` (CAMBIOS SOLICITADOS); queda pendiente que Codex revise esta ronda. La implementación no empieza hasta entonces.

**Relación con la spec del modo.** Esta es la tanda que la spec de «Entrena tu golpe» dejó para su PR 5 (`docs/superpowers/specs/2026-12-01-entrena-tu-golpe.md`, §10, P2 (i) aprobada el 1 dic): «con el saque real del rival (`ServePlanner`) y el mismo margen que en partido». No cambia esa spec ni las adendas del PR 2, PR 3 y PR 4. La única excepción a la spec del modo es el orden de P4 (§9), decidida por SC-Lead y registrada como tal.

Las citas `archivo:línea` son sobre `5dfdbef` y cuelgan de `Assets/SquashClash/`. No hay plan en `docs/superpowers/plans/` para este ítem: los planes que hay ahí son los de First Ball y First Shot. El plan del día es el que cita el brief.

## 1. Contexto

### 1.1 El problema

El 23 nov Rafael dijo que «la recepción de saque está un poco difícil» (`docs/reviews/2026-11-23-recepcion-saque.md`). En el playtest devolvió 4 de 13 saques, frente a 22 de 28 recepciones del peloteo; 7 de los 9 fallos fueron tempranos. Desde entonces entraron tres cambios:
- el anillo blanco con su leyenda (#107 y #109);
- el margen de 25 ms (#106);
- las posiciones de saque (#124).

Hoy, la única forma de practicar la recepción del saque es jugar un partido y esperar a que saque el rival. Esta tanda deja repetirla desde «Entrena tu golpe».

### 1.2 Lo que ya existe

**Tandas** (`Core/Shot/ShotDrills.cs`):
- `ShotDrill(id, name, params int[] launches)` acepta solo índices de receta entre 0 y `PracticeLaunchDefinitions.VolleyIndex` (6) (`:12-23`).
- El catálogo tiene «Drive», con 12 pelotas, y «Volea», con 8 (`:30-34`).
- `ShotDrillRun` cuenta las pelotas sin saber de dónde vienen (`:56-80`).

**Ciclo de la tanda** (`Runtime/Shot/ShotDrillMode.cs`):
- `Begin` escribe `practice.launch` y lanza con `app.LaunchCurrent()`; si algo lanza una excepción, `Stop()` y la relanza (`:58-67`).
- `OnLaunched` corta la tanda con `foreign-launch` si el `practice.launch` del lanzamiento no es el esperado (`:88-93`).
- `OnShotResolved` cuenta una vez por `LaunchId`. Marca «después del bote» solo si la receta es VL1 (`:104-105`). Tras la última pelota apaga `PracticeMode` y restaura `practice.launch` (`:115-119`).
- La observación y la espera entre pelotas son de `PracticeMode`: relanza con `app.LaunchCurrent()` (`Runtime/Shot/PracticeMode.cs:69-71`), que pasa por `TryLaunchCurrent` y lee `practice.launch` (`:29-44`; `Runtime/App/AppBootstrap.cs:67-71`).
- Tras la última pelota, la tarjeta de fin la abre `FirstRunFlow.TickDrillEnd` después de la observación y de `practice.repeatSeconds` (`Runtime/Menu/FirstRunFlow.cs:723-749`).

**Otros puntos que lanzan** mientras hay una tanda (todos llegan al host):
- DEV «Lanzar»: `app.LaunchCurrent()` (`DevPanel/DevBar.cs:37`);
- DEV «Repetir»: `app.ReplayCurrent()`, que con la práctica encendida llama a `LaunchCurrent()` (`DevBar.cs:40`, `AppBootstrap.cs:72-75`);
- DEV «Aplicar y relanzar»: `app.LaunchCurrent()` (`DevPanel/DevPanelView.cs:30`);
- `Host.Launch` directo, por ejemplo el de AutoQA (`Tests/AutoQA/DeterministicDriver.cs:33`, vía `LaunchCurrent`) o el del director (`Runtime/Rally/RallyDirector.cs:330-332`).
- La repetición automática del lanzador (`AppBootstrap.TickRepeat`) no relanza con la práctica encendida (`AppBootstrap.cs:91`), así que no interviene en una tanda.

**El host** (`Runtime/Ball/BallSimulationHost.cs:43-72`) valida las entradas y crea las simulaciones **antes** de tocar el estado; si algo falla, lanza una excepción sin emitir `Launched`. Solo al final emite `Launched`, que es donde `ShotController.OnLaunched` consume los valores `SetNext*` (`Runtime/Shot/ShotController.cs:132-139`).

**Pantallas y récord** (PR 2, PR 3 y PR 4):
- El selector arma un botón por tanda de `ShotDrills.All` (`Runtime/Menu/FirstRunFlow.cs:220-227`) y el detalle tiene un texto por tanda (`:680-683`).
- El resumen muestra «Después del bote» solo en `volley` (`Core/Shot/ShotDrillSummary.cs:34-35`).
- El récord es el mayor número de «Perfecto» de una tanda terminada (`FirstRunFlow.cs:757`, `Runtime/Menu/PersonalRecords.cs:86-90`).
- «Tus récords» junta todas las tandas en una sola fila (`FirstRunFlow.cs:298-307`): un «—» único si no hay ningún récord; si hay alguno, «<nombre> <n> de <N>» o «<nombre> —» por tanda, unidos por « · ». `AllKeys()` las recorre (`PersonalRecords.cs:34`).
- La métrica `drill-run` lleva el id de la tanda.

**El saque del rival en un partido** (`Runtime/Rally/RallyDirector.cs:268-277`, `:300-331`):
- El rival se pone en su cuadro (`ServePlanner.BoxPosition`) y el humano en el cuarto trasero opuesto (`ServePlanner.ReceiverPosition`; `Core/Rally/ServePlanner.cs:20-31`).
- Con «Saque nuevo», que viene encendido por defecto (`Core/Rally/RallyParams.cs:38`), hay **cuatro saques fijos**: globo o rápido, desde el cuadro derecho o el izquierdo (`RallyContext.Serve(box, type)`, `Core/Rally/RallyContext.cs:105-111`). El rival elige el tipo al azar según su estilo (`RallyParams.cs:47-48`, `RallyContext.cs:113-114`). Con «Saque nuevo» apagado (DEV, `RallyDirector.SetNewServe(false)`), `Serve(box, type)` devuelve el saque automático de antes (`RallyContext.cs:107`).
- `LaunchToHuman(…, serve: true)` planifica la recepción con el cuerpo que se mueve (`ReceptionPlanner.Plan`). Además le pasa al controlador:
  - el recorrido del cuerpo (`SetNextReceptionBody`);
  - la marca de saque, que enciende la leyenda del anillo blanco «Anillo blanco: espera el bote y golpea.» (`SetNextReceptionServe`; `Runtime/Shot/ReceptionCaptionView.cs:27`, `Runtime/Shot/ReceptionRule.cs:8`);
  - el margen temprano (`SetNextServeReceptionEarlyMs`, `RallyDirector.cs:323-324`). Vale 25 ms solo si el humano recibe el saque del rival (`RallyContext.cs:43-44`, `RallyParams.cs:40`).
- **El plan de contacto del bote se calcula con un cuerpo fijo en `BodyAtContact`**: el lanzamiento lleva `human.x`/`human.z` en ese punto (`RallyDirector.cs:327-331`), el mismo mecanismo que usa la práctica. El controlador lo calcula con `ContactPlanner.Plan(Host.Prediction, Snapshot.Body, court, legal, 1)` (`ShotController.cs:143-144`).
- El director predice y planifica con su propia fábrica P2, `new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold)` (`RallyDirector.cs:131`), la misma construcción que usa el host (`AppBootstrap.cs:277`).
- Con `HumanVolleyServe` = 1 (`RallyParams.cs:71`), el partido además ofrece la volea v2.2 sobre el saque: el anillo ámbar, que se elige con un toque.

**En práctica, el margen es 0.** Lo garantiza un test: `Tests/PlayMode/ZServeReceptionMarginTests.cs:92-98`. Ese test arranca la práctica neutral con `rally.StartMode()`, sin pasar por ninguna tanda.

### 1.3 Lo que esto obliga a resolver

1. **Una receta de práctica no es un saque.** Ninguna de las siete sale del cuadro, y `practice.launch` admite solo 0–6 (`Core/Config/ParamCatalog.cs:33`). Si se ampliara ese rango, cambiaría `ParamCatalog`, que está prohibido.
2. **El veredicto tiene que ser el del partido.** Si la tanda no aplica el margen de 25 ms, la misma suelta da «¡Temprano!» en la tanda y «Adelantado» en el partido. Ese era el motivo de P2 (i) en la spec del modo.
3. **El lanzamiento de la tanda no puede confundirse con uno ajeno.** Todos los puntos de §1.2 pasan por `app.LaunchCurrent()` o por `Host.Launch`; si la tanda se colgara de esa ruta común, los botones DEV quedarían como lanzamientos propios y nunca darían `foreign-launch` (§3.3).
4. **Tests existentes fijan el catálogo y la fila de récords** (P6). Líneas exactas, verificadas sobre `5dfdbef`:
   - `Tests/EditMode/Shot/ShotDrillTests.cs:18` (`Is.EquivalentTo(new[] { "drive", "volley" })`);
   - `Tests/PlayMode/ZShotDrillMenuTests.cs:96` y `:100` (selección de dos botones);
   - `Tests/PlayMode/ZDrillRecordsTests.cs:239`, `:241`, `:243` y `:253`, y `Tests/PlayMode/ZDrillRecordsLayoutTests.cs:64` (textos literales de la fila de récords).

## 2. Alcance

**Dentro:**
- una tanda nueva en el catálogo, con el id `serve` y el nombre «Recepción» (P5), al final del selector, después de «Volea»;
- cada pelota es uno de los cuatro saques tipados del rival, recibido con el mismo plan de bote, la misma leyenda y el mismo margen que en un partido (P1–P3), en el orden de P4;
- el contador, el resumen, la tarjeta de fin, el récord y la métrica `drill-run` se reutilizan tal como están;
- tests nuevos y evidencia RED.

**Fuera:**
- jugar el punto después de la devolución (el rival no la devuelve);
- el ritual de saque del rival;
- la volea sobre el saque (P2: queda para una v2);
- el cansancio;
- tandas de saque propio;
- cambiar la palabra por golpe (P6 (i) de la spec del modo);
- recordar la última tanda;
- cambiar Drive o Volea.

**Prohibido** (regla del modo y del brief):
- física, timing, ventanas, `ContactContract`, `OpportunityContract`, el gesto y el reloj;
- el valor del margen de 25 ms;
- `RallyParams` (valores y hash), presets, `DefaultPreset.json`, `ParamCatalog`, N2, SimulationKey y los hashes de AGENTS §5;
- las recetas de `PracticeLaunchDefinitions.cs`;
- `ShotController.cs`, `ShotNoteView.cs`, `RallyDirector.cs`, `BallSimulationHost.cs` y `SafeAreaLayout.cs`;
- `scripts/*.sh` y `scripts/device.env`;
- los tests existentes, salvo las líneas exactas de P6.

Si la implementación necesitara tocar algo de esta lista, se para y se pregunta.

## 3. Diseño (P1 (i), P2 (i), P3 (i), P4 (D), P8 (i), P9 (i))

### 3.1 La pelota: el saque real, lanzado por la tanda

Se agrega un módulo puro en Core, `Core/Shot/ServeDrillBalls.cs`. Tiene la tabla de los cuatro saques, `(ServiceBox, ServeType)`, con estos índices:

| Índice | Cuadro | Tipo |
|---|---|---|
| 0 | `Right` | `Lob` (globo) |
| 1 | `Left` | `Lob` (globo) |
| 2 | `Right` | `Drive` (rápido) |
| 3 | `Left` | `Drive` (rápido) |

y la función `ServeDrillBalls.Build(RallyContext ctx, int index)`, que devuelve una estructura `ServeDrillBall` con lo que arma el director para ese saque, con las mismas llamadas:
- **pelota:** `ctx.Serve(box, type)`;
- **reglas:** `ctx.NewRules()` con `BeginServe(Rival, box)`;
- **cuerpo:** un `PlayerBody(Human, ServePlanner.ReceiverPosition(ctx, box), ctx.Move)`, con un retraso de `ctx.Steps(Params.ReactionS)` (energía llena: `FatigueEffects` con factor 0, sin pasos extra ni factor de movimiento). Con él, `ReceptionPlanner.Plan(...)`, `MoveTo(Stance, …)`, `BodyAtContact` y el recorrido `PositionsAfter`, como `RallyDirector.cs:300-308`;
- **margen:** `ctx.ServeReceptionEarlyMs(Human, reglas)`, que con los defaults da 25. No se escribe ningún literal;
- **rival:** `ServePlanner.BoxPosition(ctx, box)`, solo para dibujarlo (P8).

Un índice fuera de 0–3 lanza `ArgumentOutOfRangeException`.

**El contexto.** La tanda arma un `RallyContext` por lanzamiento, como el director lo arma por punto:
- configuración: la configuración efectiva de ese lanzamiento, `EffectiveConfig.From(app.Tuning.ApplyPending())`, antes de fijar `human.x/z` y `rival.x/z`;
- parámetros: `new RallyParams()`, la misma fuente única que ya usa VL1 (`PracticeMode.cs:48`). Con ellos `ServeKindOn` = 1, así que **la tanda siempre usa los cuatro saques tipados** (P9);
- fábrica: `new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold)`, la misma construcción del director y del host.

Los interruptores DEV del director, como «Saque nuevo» o «Cansancio fuerte», no afectan la tanda: sus `Params` son del director (`RallyDirector.cs:244-253`) y la tanda no los lee.

**Hash de configuración.** El lanzamiento lleva `human.x/z` y `rival.x/z` propios de cada saque, así que el hash de su configuración efectiva (el `config=` de las métricas) varía entre pelotas, igual que en un partido. Eso no es un cambio de los hashes protegidos de AGENTS §5 (defaults, P0, SimulationKey, RallyParams), que no se tocan y se verifican en (j). `SimulationKey` solo depende de `physics.*` y `court.*` (`Core/Config/EffectiveConfig.cs:43-48`), así que no cambia.

### 3.2 Catálogo

`ShotDrill` gana `Kind` (`Practice` o `Serve`) y un constructor con `Kind`; el de hoy queda igual y da `Practice`. Para `Serve`, cada entrada de `Launches` es un índice de `ServeDrillBalls` (0–3), y el constructor lo valida contra esa tabla. Así `Launches.Count` sigue siendo N en todo el código (selector, contador, récord y métrica), y `ShotDrillRun` no cambia.

La tanda, según P4 (D) (§9), es `new ShotDrill("serve", "Recepción", Kind.Serve, 0, 3, 2, 1, 0, 3, 2, 1)`:
1. derecha globo;
2. izquierda rápido;
3. derecha rápido;
4. izquierda globo;
5. a 8. la misma secuencia una vez más.

Nunca vienen dos saques iguales seguidos (tampoco entre la 4.ª y la 5.ª: izquierda globo y derecha globo) y cada uno sale dos veces. Es determinista. A unos 5–7 s por pelota (estimado, sin medir), la tanda dura menos de un minuto.

### 3.3 Lanzamiento y relanzamiento

**Principio: la tanda solo reconoce los lanzamientos que ella misma autoriza.** Hay exactamente dos: el de `Begin` y el avance automático entre pelotas. Todo lo demás es ajeno y corta la tanda con `foreign-launch`, como hoy.

**El gancho.** `PracticeMode` gana un único gancho opcional, `LaunchOverride` (`Func<bool>`), que **solo** se consulta en el avance automático de `Tick` (`PracticeMode.cs:71`): si existe y devuelve `true`, ese avance no llama a `app.LaunchCurrent()`. `TryLaunchCurrent` y `LaunchCurrent` **no** lo consultan. Lo pone `ShotDrillMode` solo durante una tanda `Serve` y lo quita en `Stop()`, en `CutRun`, al terminar la última pelota y en `OnDestroy`. Sin tanda `Serve` vale `null` y la rama original queda intacta, así que la práctica DEV, Drive, Volea y AutoQA siguen bit a bit iguales.

**El lanzamiento propio** (`ShotDrillMode.LaunchServe`, privado), en este orden:
1. Prepara todo sin efectos: la configuración efectiva, el `RallyContext`, `ServeDrillBalls.Build` y la configuración del lanzamiento, `config.With(human.x/z = BodyAtContact).With(rival.x/z = cuadro)`. Si la configuración no es P2 o la práctica está apagada, no lanza, corta con `foreign-launch` y devuelve `false` (el avance sigue entonces la ruta original con la receta ya restaurada, igual que hoy). Una excepción en este paso no deja nada pendiente.
2. Pone los valores del siguiente lanzamiento con los setters públicos que ya existen: `controller.SetNextReceptionBody(recorrido)`, `SetNextReceptionServe(true)` y `SetNextServeReceptionEarlyMs(margen)`. No se cambia código de `ShotController`. Sin `SetNextVolley`, la recepción ofrece solo el bote (P2 (i)).
3. Enciende la marca propia `launchingServe` (como el `launching` del director, `RallyDirector.cs:330-332`) y llama a `app.Host.Launch(cfgLanzamiento, pelota, StepHz*10, SecondFloorBounce)`, como `RallyDirector.cs:327-331`. La marca se apaga en un `finally`.
4. **Si el host rechaza el lanzamiento** (cualquier excepción de `Host.Launch`), `LaunchServe` deja los tres valores pendientes en su valor neutro, que es el que dejan tras consumirse (`SetNextReceptionBody(null)`, `SetNextReceptionServe(false)`, `SetNextServeReceptionEarlyMs(0)`; `ShotController.cs:134-138`), llama a `Stop()` (que escribe la línea `drill-run` con `stopped` y quita el gancho) y relanza la excepción, como `Begin` hace hoy (`ShotDrillMode.cs:63-67`). Así ningún valor de saque llega a un lanzamiento posterior. Dejar los valores en neutro es inocuo aunque el controlador ya los haya consumido.

**Quién llama a `LaunchServe`:** `Begin`, para la primera pelota (para `Kind.Serve` no escribe `practice.launch` ni llama a `app.LaunchCurrent()`), y el gancho, para cada avance.

**Lanzamientos ajenos.** Para `Kind.Serve`, `OnLaunched` reconoce el lanzamiento como propio **solo** si `launchingServe` está encendida; si no, corta con `foreign-launch`. Con eso:

| Punto de entrada durante una tanda `serve` | Ruta | Resultado |
|---|---|---|
| `Begin(serve)` | `LaunchServe` | propio |
| Avance automático (`PracticeMode.Tick`) | gancho → `LaunchServe` | propio |
| DEV «Lanzar» | `app.LaunchCurrent()` → receta de `practice.launch` | `foreign-launch` |
| DEV «Repetir» | `app.ReplayCurrent()` → `LaunchCurrent()` | `foreign-launch` |
| DEV «Aplicar y relanzar» | `app.LaunchCurrent()` | `foreign-launch` |
| `Host.Launch` directo | host | `foreign-launch` |
| `rally.StartMatch()` | `ModeChanged` | `rally`, como hoy |

Como la tanda `serve` no escribe `practice.launch`, un lanzamiento ajeno usa la receta que el jugador tenía, y tras el corte `practice.launch` sigue en su valor previo.

**Lo demás no cambia:**
- `OnShotResolved` nunca marca «después del bote» en `Serve` (`:104-105` sigue limitado a `Practice` + VL1);
- los cortes, el fin y la métrica son los de hoy; al terminar, `Kind.Serve` también apaga `PracticeMode`, quita el gancho y deja `practice.launch` como estaba;
- la observación, la espera, la pausa (`PracticeMode.cs:59-71`) y la tarjeta de fin (`TickDrillEnd`) son las de siempre.

### 3.4 Lo que ve el jugador

**En la cancha:**
- el rival quieto en el cuadro del saque (P8);
- la pelota sale de su mano, a la altura de `ServeHandHeight`;
- el humano está dibujado quieto donde golpeará (P1);
- se ve el anillo blanco con su leyenda.

**Textos:**
- La palabra por golpe es la de hoy, de `ShotNoteView`.
- En el selector, el botón «Recepción» y el detalle «8 saques del rival, globo y rápido, desde los dos cuadros. Espera el bote.» (P5). El número sale de `Launches.Count`.
- En la tarjeta de fin, las cinco filas de siempre, sin «Después del bote», más «Otros» solo si es mayor que 0.
- En la tarjeta, el récord de «Perfecto» (P7).
- En «Tus récords», la misma fila (P6):
  - sin ningún récord, el «—» único de hoy;
  - con algún récord, un tercer tramo: « · Recepción —» si la tanda nueva no tiene récord, o « · Recepción <n> de 8» si lo tiene.

## 4. Criterios de aceptación

Salvo que se diga otra cosa, los tests son de PlayMode sobre `ZFirstRunFixture`, con la trampa del PR 2: llamar a `practice.Tick` a mano, sin ceder cuadros a mitad de una cuenta. Los textos se comparan literales, con el nombre «Recepción» de P5.

**Alcance de la paridad con el partido (para (a) y (c)).** Se afirma solo para el saque tipado con «Saque nuevo» encendido (`new RallyParams()`), energía llena, la misma configuración efectiva por defecto (`DefaultPreset.json`, cansancio y su factor sin efecto con energía llena) y la misma fábrica P2 (`AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold)`). Con interruptores DEV del director cambiados no se afirma nada.

**Referencia independiente.** La referencia de (a) y (c) se calcula en el test a partir de las entradas del director, con las llamadas de `RallyDirector.cs:268-277` y `:300-331` escritas en el test. **No** usa `ServeDrillBalls` ni `ShotDrillMode` como oráculo:
1. `ctx = new RallyContext(cfg, new RallyParams(), new AnalyticBallSimulationFactory(Physics.bounceThreshold))`, con precondiciones `ctx.ServeKindOn` y `FatigueEffects.For(ctx.Fatigue.Factor(100), ctx.Fatigue)` con `ExtraSteps` 0 y `MovementFactor` 1;
2. `ball = ctx.Serve(box, type)`; `rules = ctx.NewRules()`, `rules.BeginServe(Rival, box)`;
3. `body = new PlayerBody(Human, ServePlanner.ReceiverPosition(ctx, box), ctx.Move)`; `delay = ctx.Steps(ctx.Params.ReactionS)`; `t = ctx.Predict(ball)`; `plan = ReceptionPlanner.Plan(ctx, t, rules, body, delay, 1)`;
4. `refCfg = EffectiveConfig.From(cfg.Source.With("human.x", plan.BodyAtContact.x).With("human.z", plan.BodyAtContact.y))`;
5. plan fijo de referencia: `ContactPlanner.Plan(t, BodyFrame.From(refCfg.Source), court, legal(refCfg), 1)`, con `legal` armado como en `ShotController.cs:143`.

**Criterios:**

- **(a) Saques = partido (EditMode, `ServeDrillBallsTests`).** Para los cuatro índices, con la referencia independiente:
  - `Build(...).Ball` es igual, campo por campo, a `ball`;
  - el cuerpo arranca en `ReceiverPosition(ctx, box)`;
  - `Build(...).BodyAtContact` es igual a `plan.BodyAtContact`, y `plan.Reachable` es `true`;
  - el plan fijo de referencia existe (`Exists`);
  - el margen es igual a `ctx.ServeReceptionEarlyMs(Human, rules)` y a `RallyParams.HumanServeEarlyMs` (25);
  - el tipo y el cuadro de cada índice son los de la tabla de §3.1.

  Además, los cuatro saques pasan `ServePlanner.Forecast`, y `Build` con los índices −1 y 4 lanza `ArgumentOutOfRangeException` (se afirma con `Assert.Throws`).
- **(b) Catálogo (EditMode).**
  - `serve` está al final de `ShotDrills.All`, con el nombre «Recepción», `Kind.Serve` y la secuencia `0, 3, 2, 1, 0, 3, 2, 1`;
  - en esa secuencia no hay dos índices iguales seguidos y cada índice sale dos veces;
  - Drive y Volea quedan iguales y con `Kind.Practice`;
  - `new ShotDrill(..., Kind.Serve, 4)` y `new ShotDrill(..., Kind.Serve, -1)` lanzan una excepción (`Assert.Throws`);
  - `ShotDrillSummary.Rows` de `serve` no tiene `afterbounce`.
- **(c) Plan y veredicto = partido (PlayMode).** Con host, controlador y tanda avanzados a mano con pasos deterministas (como `ZServeReceptionMarginTests.cs:35-39`), para cada pelota de la tanda, justo después de su lanzamiento:
  - `controller.ServeReception` es `true`, `controller.ServeReceptionEarlyMs` es 25 y `controller.Volley.Exists` es `false`;
  - `controller.Plan.Exists` es `true`, y `Plan.KIn`, `Plan.TStarStep` y `Plan.KOut` son iguales a los del plan fijo de referencia para ese saque;
  - **latencia controlada:** la orden sintética lleva el tiempo del evento igual al tiempo observado del host en el paso de la suelta (sin retraso de entrada), y la suelta se calcula sobre el plan **presentado** (`controller.Plan`): `release = K-in_real − 0,0125 + timing.latencyCompMs/1000`, con `K-in_real` de `ClockMap.TrySimToReal(Plan.KIn)`. Esa suelta da `Valid` + `EarlyGeometry`, no `Failed` `before-k-in`;
  - control del límite: cada saque sale dos veces en la tanda; en su primera aparición se usa la suelta anterior, y en la segunda, `release = K-in_real − 0,0375 + timing.latencyCompMs/1000`, que da `Failed` `before-k-in`: el margen es 25 ms, no más. Cada pelota recibe una sola orden.

  El test no fija `legal.minHeight` ni juega contra un estilo: usa la configuración por defecto y no ajusta la suelta al bote observado.
- **(d) La leyenda.** En una pelota de la tanda, `ReceptionCaptionView.IsShown` está encendida mientras se ve el anillo blanco; en Drive y Volea no se enciende nunca.
- **(e) Una tanda real, en orden.**
  - `Begin(serve)` lanza los 8 saques en el orden de P4 (cuadro y tipo de cada uno, leídos de la posición inicial de la pelota y de `rival.x/z` del lanzamiento);
  - cada `LaunchId` cuenta una sola vez;
  - con órdenes sintéticas que den `Perfect`, `Valid` y `Failed`, y una pelota sin orden, los conteos son los de `Classify`;
  - tras la octava pelota, y después de `observeMaxSeconds + repeatSeconds` de `practice.Tick`, `LaunchId` no cambia y `EndReason` es `finished`;
  - el contador va de «Pelota 1 de 8» a «Pelota 8 de 8»;
  - **tarjeta de fin:** se avanza `FirstRunFlow.TickDrillEnd` hasta cumplir la observación y `practice.repeatSeconds` (`FirstRunFlow.cs:723-749`); entonces la pantalla es `DrillEnd`, el título es «Recepción», el texto es «8 pelotas jugadas.», las filas son las del resumen (sin «Después del bote») y el récord es el de P7.
- **(f) Cortes, rechazo y restauración.**
  - «Salir» a mitad, `rally.StartMatch()` y un `Host.Launch` directo dan `stopped`, `rally` y `foreign-launch`;
  - **cada punto DEV** de §3.3 a mitad de la tanda («Lanzar» con `app.LaunchCurrent()`, «Repetir» con `app.ReplayCurrent()` y «Aplicar y relanzar» con el botón `apply-relaunch` del panel) da `foreign-launch`, y el lanzamiento resultante es la receta de `practice.launch` con `ServeReception` `false` y `ServeReceptionEarlyMs` 0;
  - **rechazo del host:** si el host rechaza un lanzamiento de la tanda antes de emitir `Launched`, la excepción sale de `Begin` (o del avance), `EndReason` es `stopped`, `LaunchOverride` es `null`, y el siguiente lanzamiento neutral (`app.LaunchCurrent()`) tiene `ServeReception` `false`, `ServeReceptionEarlyMs` 0 y ninguna leyenda. Para provocar el rechazo sin tocar el host, `ShotDrillMode` expone una costura mínima, `HostLaunch` (un delegado que por defecto es `app.Host.Launch`), como `PointEndFreeze.Now` o `TouchInputAdapter.ReadRealTime`; el test la reemplaza por una que lanza `ArgumentOutOfRangeException` y la restaura en el `TearDown`;
  - en todos los casos, una sola línea `drill-run` con `drill="serve"`;
  - después de cada corte, `LaunchOverride` es `null`, `practice.launch` sigue en el valor previo y «Práctica (dev)» relanza su receta;
  - **transición a práctica neutral:** tras una tanda `serve` terminada y tras una cortada, `rally.StartMode()` y su lanzamiento dan `ServeReceptionEarlyMs` 0, `ServeReception` `false`, y la suelta de K-in − 12,5 ms da `Failed` `before-k-in`, como `ZServeReceptionMarginTests.cs:92-98`;
  - **transición a partido:** tras una tanda `serve` terminada, `rally.StartMatch()` da margen 0 en el saque propio y 25 en el del rival (mismas aserciones que `ZServeReceptionMarginTests.cs:42-51`, en un test nuevo). El test existente sigue en verde sin editar;
  - **P9:** con `rally.SetNewServe(false)` antes de `Begin(serve)`, la tanda lanza los mismos cuatro saques tipados, en el mismo orden.
- **(g) Inerte sin tanda de saque.**
  - Sin `Begin(serve)`, `LaunchOverride` es `null` en todo momento;
  - la secuencia de `LaunchId` y `practice.launch` de la práctica DEV y de Drive y Volea es la misma de hoy;
  - `NeutralPracticeLaunch_HasNoAllowance` (`ZServeReceptionMarginTests.cs:92`) sigue en verde sin editar.
- **(h) Pantallas y layout.** Sobre `ZDeviceFixture`, en los cuatro teléfonos (SE, Mini, Pro y Pro Max) y en dev y prod:
  - `AssertFits` del selector con tres botones (cada uno marcado), de la tarjeta de fin de `serve` y de «Tus récords» con las tres tandas en su texto más largo;
  - botones de al menos 44 unidades de panel;
  - contraste según `ZUiLookTests`;
  - si no cabe, se recortan solo márgenes y rellenos; si aun así «Recepción» no cabe en el SE, se para, se registra la medición y se aplica P5 (ii) «Saque», ya decidido por SC-Lead, cambiando solo el literal del nombre en los tests nuevos y en las líneas de P6; se declara en el informe.
- **(i) Récord (P7).** Para `serve`, las reglas de `ZDrillRecordsTests` (a)–(c) del PR 4 aplicadas a la clave `sc.records.drill.serve.perfect`, que entra en `AllKeys()`. Además, en tests nuevos, la fila de «Tus récords»:
  - sin ningún récord: «—»;
  - solo con Drive o Volea: termina en « · Recepción —»;
  - con `serve` sembrado en 8: termina en « · Recepción 8 de 8»;
  - con `serve` en 5 y los demás sin récord: «Drive — · Volea — · Recepción 5 de 8».
- **(j) Nada más cambia.**
  - el diff solo toca los archivos de §6;
  - EditMode existente en verde: `RallyParams` `249979628e7c`, defaults `207da8f2c636` y SimulationKey `166a96e319c7` sin cambios;
  - los tests existentes en verde sin editar, salvo las líneas exactas de P6;
  - `Refresh` sigue sin asignar memoria: guardas `ZShotDrillMenuTests` y `ZShotDrillSummaryTests`.

### RED

El primer commit trae los tests nuevos, las líneas aprobadas en P6 y un esqueleto que compila y **no lanza excepciones** en el camino de los tests:
- `ServeDrillBall` existe; `ServeDrillBalls.Build` devuelve `default(ServeDrillBall)` para cualquier índice (sin validar ni lanzar);
- `ShotDrill` tiene `Kind` y el constructor con `Kind`, pero no valida los índices de `Serve` contra la tabla;
- `serve` no está en el catálogo;
- `PracticeMode.LaunchOverride` existe y nadie lo pone; `ShotDrillMode.HostLaunch` existe y apunta a `app.Host.Launch`.

Reglas para que cada test falle **por aserción**:
- los tests buscan `serve` con `FirstOrDefault`/`SingleOrDefault` y afirman primero `Is.Not.Null` (como `ShotDrillTests.cs:64-65`); nunca `Single` ni `First` sobre el catálogo;
- (a) compara la estructura vacía del esqueleto con la referencia: falla en la primera comparación, no en una excepción;
- los casos de excepción esperada usan `Assert.Throws`, que falla por aserción si el esqueleto no lanza;
- los PlayMode afirman `Is.True` sobre el resultado de `Begin(serve)` antes de seguir.

Luego `./scripts/test.sh editmode ServeDrill`, `./scripts/test.sh editmode ShotDrill` y `./scripts/test.sh playmode ServeDrill` tienen que fallar **por aserción**, con más de cero tests y 0 errores CS. El XML de RED se revisa: si algún test falla con una excepción no esperada en vez de una aserción, el RED no vale y se corrige el test antes de implementar.

(g), (j) y las guardas pasan desde el inicio y se declaran como **guarda**. La evidencia va en `docs/validation/evidence/2026-12-08-recepcion-del-saque/red/` y lleva solo `README.md` y XML, **nunca `.log`**. Solo después se implementa.

## 5. Puertas, Mac e iPhone

**En el Mac del PO**, todo de (a) a (j), con las puertas oficiales, un Unity a la vez y el lock:

| Puerta | Qué tiene que dar |
|---|---|
| `./scripts/test.sh editmode` | todo en verde |
| `./scripts/test.sh playmode` | todo en verde en el Mac del PO |
| `./scripts/check-release.sh` | OK, dev y prod |
| `./scripts/autoqa.sh mvp` | **obligatoria**: PASS con 18 PASS, 0 FAIL, 0 INCONCLUSIVE, 0 NOT_EVALUATED, el canario en FAIL esperado (`scripts/autoqa.sh:179-180`) y nivel 1 |
| `./scripts/autoqa.sh mvp --suite volley` | **obligatoria**, con las mismas condiciones |

Las dos AutoQA son obligatorias por la spec del modo (§10, PR 5: «`mvp` + `volley`, obligatorio por contrato») y por AGENTS §3, porque la tanda conecta la entrada del contrato (el margen) en un camino nuevo y `PracticeMode` cambia.

**Requisito de iPhone de la spec del modo** (§10, PR 5: «Necesita iPhone: sí»). Se reparte así:
- **En el Mac (arnés, puerta):** los cuatro tamaños de pantalla y los dos perfiles (dev y prod) se comprueban con `ZDeviceFixture` en (h): que todo quepa, los toques de 44 unidades y el contraste.
- **En el iPhone (observación de producto, no puerta):** la sensación de la recepción y la legibilidad durante el juego. Se hace en una ventana coordinada por SC-PM con Rafael (AGENTS §8; el perfil `f343a7d7` vence el **11 dic a las 11:58** de Chile), con una build del head probado, y se registra en el informe de la PR. Mientras no ocurra, el informe dice «falta observarlo en el iPhone», como en #149 y #152. Checklist para Rafael, de unos 5 minutos:
  1. ¿Se lee el botón «Recepción» del selector sin apretar a los otros dos?
  2. Juega la tanda completa: ¿los saques se sienten como los del partido? ¿molesta que tu jugador ya esté parado donde golpea (P1)?
  3. ¿Se entiende la leyenda «Anillo blanco: espera el bote y golpea.»?
  4. ¿El globo se siente más fácil que el rápido? ¿Ayuda que se alternen (P4)?
  5. Después de una o dos tandas, juega un partido: ¿la recepción del saque del rival se siente distinta?

## 6. Archivos que tocará la implementación

- Nuevos: `Core/Shot/ServeDrillBalls.cs` y tests `Tests/EditMode/Shot/ServeDrillBallsTests.cs`, `Tests/PlayMode/ZServeDrillTests.cs` y `Tests/PlayMode/ZServeDrillLayoutTests.cs` (+ `.meta`).
- `Core/Shot/ShotDrills.cs`: `Kind`, el constructor con `Kind` y la tanda `serve`.
- `Runtime/Shot/ShotDrillMode.cs`: el camino `Serve` (`LaunchServe`, la marca `launchingServe`, la limpieza del rechazo y la costura `HostLaunch`).
- `Runtime/Shot/PracticeMode.cs`: solo `LaunchOverride` y su consulta en el avance automático de `Tick`.
- `Core/Shot/ShotDrillSummary.cs`: solo si hace falta para que `serve` no muestre `afterbounce`; hoy ya no lo muestra, porque solo `volley` lo hace.
- `Runtime/Menu/FirstRunFlow.cs`: el texto del detalle de `serve`.
- `Runtime/Resources/Visual/Hud.uss`: solo si el selector de tres botones no cabe.
- Las líneas exactas de P6.
- La evidencia RED.

## 7. Reglas de AGENTS.md que aplican

- **§1:** la spec del modo y sus adendas mandan; esta spec no las cambia, salvo la excepción de orden de P4, decidida por SC-Lead. Si difieren del registro del PO, manda el registro.
- **§2:**
  - un incremento es una rama y una PR, con commits pequeños;
  - si implementa Claude, lo hace con Sonnet y `/frontend-design` para el selector; su revisión no es independiente y la revisión cruzada en solo lectura la hace Codex;
  - ante un defecto o una sorpresa, se registra y se para;
  - la fusión, con revisión aprobada y puertas en verde, el head exacto, merge commit, `--match-head-commit` y worktree retirado sin `--force`;
  - si se agota el límite de créditos de 5 horas, se detiene todo.
- **§3:**
  - no se modifican spec, escenarios, umbrales ni criterios para pasar;
  - una sola autoridad de la pelota: la tanda lanza por `Host.Launch` como el director;
  - `DefaultPreset.json` es la única fuente de defaults y `RallyParams` se lee de `new RallyParams()`;
  - TDD con RED por aserción;
  - AutoQA `mvp` y `--suite volley` obligatorias (§5);
  - un Unity a la vez;
  - código en inglés y documentación en español;
  - no se versionan logs ni `device.env`.
- **§4:** el timing y el contrato de contacto son de Codex.
  - La tanda **no** cambia código del contrato, de `ShotController` ni del director, ni el valor del margen. Aplica el margen existente en un camino nuevo, por su setter público (P3), y lo consume por lanzamiento como el director.
  - Por eso la revisión cruzada de Codex tiene que cubrir ese cableado y la limpieza del rechazo; (c) y (f) lo prueban.
  - Si hiciera falta tocar `ShotController.cs`, `ContactContract.cs` o `BallSimulationHost.cs`, se para.
- **§5:** se declaran en el informe los hashes protegidos, que no cambian; el hash de la configuración de cada lanzamiento varía con las posiciones (§3.1) y no es uno de ellos.
- **§7:** nada de esta spec es exclusivo del PO. La aceptación de etapas sigue siendo de Rafael. La aceptación de M1 al 93,80 % con 25 ms, que vale solo para la build de prueba, no se toca: la tanda no cambia M1.
- **§8:** sin ventana coordinada no hay build ni instalación.

## 8. División

Es una sola PR de implementación: Core, el camino de la tanda, el texto del selector y los tests. Cabe en un incremento porque reutiliza la pantalla, el contador, el resumen, el récord y la métrica sin cambios de estructura. Con P1 (i) decidida, no hace falta otro diseño.

## 9. Preguntas de producto (decididas por SC-Lead, DELEGADAS)

Todas quedaron decididas por SC-Lead el 8 dic a las 11:20, con la delegación de Rafael de las 11:02 («Hoy puedes tomar decisiones por mi»). Son **DELEGADAS a SC-Lead**, no un sí literal del PO. Las opciones y recomendaciones se conservan como se escribieron en la ronda 1, salvo la lista de líneas de P6, que se corrigió con las líneas exactas (hallazgo 5 de Codex).

**P1. ¿Cómo se ve la recepción en la tanda?**
- (i) Es el saque real, lanzado como una pelota de práctica: la misma pelota, el mismo plan de bote, la misma leyenda y el mismo margen. Tu jugador aparece **quieto donde golpeará**, no corre desde el fondo. El rival no hace el ritual ni devuelve.
- (ii) Es el punto real dentro del director: el jugador corre, hay ritual y volea v2.2, y el punto se corta tras la devolución.
- **Recomendación: (i).** El veredicto y el plan de contacto son los del partido, porque el director también calcula el plan del bote con el cuerpo fijo en `BodyAtContact` (`RallyDirector.cs:327-331`), y (c) lo prueba. Además es pulir: no toca `RallyDirector`. La (ii) es un modo nuevo dentro del director, con riesgo sobre el partido.
- **Diferencias aceptadas con (i):** la energía está llena, sin cansancio; no hay ritual; y la figura aparece quieta.
- **Decisión: (i). DELEGADA a SC-Lead (8 dic 11:20).**

**P2. ¿Se ofrece la volea (anillo ámbar) sobre el saque en la tanda?**
- (i) No: solo el bote, con el anillo blanco y «Espera el bote».
- (ii) La volea v1, como en VL1, elegida por el momento de la suelta.
- (iii) La volea v2.2, como en el partido; exige P1 (ii).
- **Recomendación: (i).** Es el camino por defecto del partido: si no tocas durante el ámbar, se juega el bote. Fue también la recomendación del diagnóstico del 23 nov («un solo anillo en la recepción del saque»). La (ii) entrenaría una volea distinta a la del partido.
- **Decisión: (i); la volea sobre el saque queda para una v2. DELEGADA a SC-Lead (8 dic 11:20).**

**P3. ¿La tanda aplica el margen de 25 ms del partido?**
- (i) Sí: el mismo valor de `RallyParams.HumanServeEarlyMs`, por el setter que ya existe, sin cambiar el contrato.
- (ii) No: margen 0, como el resto de la práctica.
- **Recomendación: (i).** Con (ii), la misma suelta da «¡Temprano!» en la tanda y «Adelantado» en el partido, que es justo lo que P2 de la spec del modo quería evitar. El valor no cambia.
- **Decisión: (i). DELEGADA a SC-Lead (8 dic 11:20).**

**P4. ¿Qué saques y en qué orden?**
- (A) 8 pelotas, dos seguidas de cada una: derecha globo, izquierda globo, derecha rápido, izquierda rápido.
- (B) 12 pelotas, tres de cada uno, en el mismo orden.
- (C) 8 pelotas en orden al azar.
- **Recomendación: (A).** Va del globo al rápido: en la simulación, el globo se devolvió más que el rápido en la simulación (93,5 % frente a 86,6 %; en el iPhone del 23 nov fue al revés, 1 de 5 frente a 3 de 8, con muy pocos casos). Cubre los cuatro saques y dura menos de un minuto. El orden fijo permite comparar récords, igual que P3 de la spec del modo.
- **Decisión: EXCEPCIÓN de SC-Lead, opción (D), que no estaba entre las propuestas. DELEGADA a SC-Lead (8 dic 11:20).** 8 pelotas, 2 de cada tipo, en un orden fijo que alterna cuadro y tipo, de modo que nunca vengan dos saques iguales seguidos: **derecha globo, izquierda rápido, derecha rápido, izquierda globo**, y esa secuencia se repite una vez. Es determinista. En índices de §3.1: `0, 3, 2, 1, 0, 3, 2, 1`.
  - Respecto de la spec del modo (P3: «fijo, dos seguidas por receta»), conserva el orden fijo y determinista y se aparta de «dos seguidas». Es la excepción que SC-Lead eleva y decide con la delegación (hallazgo 7 de Codex: «conservar el orden fijo aprobado o elevar el cambio»).

**P5. ¿Cómo se llama en el selector?**
- (i) «Recepción».
- (ii) «Saque».
- (iii) «Resto».
- El detalle en todos los casos: «8 saques del rival, globo y rápido, desde los dos cuadros. Espera el bote.»
- **Recomendación: (i)** si el test de layout (h) confirma que cabe en el SE con tres botones; si no, (ii). «Saque» solo puede leerse como «practica tu saque», y «Resto» no es de uso general en español neutro.
- **Decisión: (i) «Recepción», y (ii) «Saque» solo si no cabe en el SE. DELEGADA a SC-Lead (8 dic 11:20).** Los literales del RED usan «Recepción» (§4 (h) dice qué pasa si no cabe).

**P6 (bloqueaba). ¿Se autoriza editar los tests existentes que fijan el catálogo y la fila de récords?**
- **Líneas exactas** (verificadas sobre `5dfdbef`; coinciden con la lista de Codex):
  - `Tests/EditMode/Shot/ShotDrillTests.cs:18`: la lista pasa a `new[] { "drive", "volley", "serve" }`. El nombre y la secuencia de `serve` **no** se agregan a este test: los cubren tests nuevos ((b));
  - `Tests/PlayMode/ZShotDrillMenuTests.cs:96`: `new[] { true, false }` pasa a `new[] { true, false, false }`;
  - `Tests/PlayMode/ZShotDrillMenuTests.cs:100`: `new[] { false, true }` pasa a `new[] { false, true, false }`;
  - `Tests/PlayMode/ZDrillRecordsTests.cs:239`: «Drive 9 de 12 · Volea —» pasa a «Drive 9 de 12 · Volea — · Recepción —»;
  - `Tests/PlayMode/ZDrillRecordsTests.cs:241`: «Drive 9 de 12 · Volea 6 de 8» pasa a «Drive 9 de 12 · Volea 6 de 8 · Recepción —»;
  - `Tests/PlayMode/ZDrillRecordsTests.cs:243`: «Drive — · Volea 6 de 8» pasa a «Drive — · Volea 6 de 8 · Recepción —»;
  - `Tests/PlayMode/ZDrillRecordsTests.cs:253`: el literal «Drive — · Volea 1 de » + N pasa a terminar en « · Recepción —» (la concatenación con `Launches.Count` de `volley` se conserva);
  - `Tests/PlayMode/ZDrillRecordsLayoutTests.cs:64`: con récords, «Drive 12 de 12 · Volea 8 de 8» pasa a «Drive 12 de 12 · Volea 8 de 8 · Recepción 8 de 8». Es el único caso con «8 de 8» para `serve`, porque ese test siembra el máximo de cada tanda de `ShotDrills.All` (`:47-48`). Sin récords sigue siendo «—».
- **Lo que no cambia:** `ZDrillRecordsTests.cs:237` sigue esperando el «—» único sin ningún récord. La ronda 1 citaba el rango `:237-243`; las líneas que cambian son solo `:239`, `:241` y `:243` (`:238`, `:240` y `:242` siembran o borran claves y no se tocan).
- **Observaciones de la verificación** (no cambian la lista):
  - el bucle de `ShotDrillTests.cs:27-31` recorrerá también los índices de `serve` (0–3) y los comprobará como recetas SL1–SL4. Pasa, pero por coincidencia: no dice nada de la tanda nueva. No se edita (P6 no lo autoriza); la validez de los índices de `serve` la prueban (a) y (b);
  - `ZShotDrillMenuLayoutTests.cs:16`, `ZShotDrillSummaryLayoutTests.cs:17` y `ZDrillRecordsLayoutTests.cs:18` recorren `{ "drive", "volley" }` y no fallan; el layout de `serve` lo cubre el test nuevo (h);
  - los bucles sobre `ShotDrills.All` de `ZDrillRecordsTests.cs:45-106` incluyen `serve` sin editarse, siempre que su clave entre en `AllKeys()` ((i)).
- **Opciones:**
  - (i) autorizar solo esas líneas, con el mismo alcance: no cambia ninguna otra aserción;
  - (ii) dejar `serve` fuera de `ShotDrills.All` y de «Tus récords», con una entrada propia en el menú. Exigiría revisar el alcance de esta spec, porque saca la tanda del catálogo y de «Tus récords».
- **Recomendación: (i).** Cambia solo lo que el alcance amplía (hasta ahora había dos tandas), igual que Q1 del PR 3. La autorización del PR 3 cubría sus propias líneas; esta es aparte. La (ii) igual chocaría con `ZShotDrillMenuTests.cs:94-96` si la tanda va en el selector, o agregaría una entrada al menú, que el PR 2 dejó justa de alto.
- **Decisión: (i), solo esas líneas exactas, sin cambiar lo que afirma ningún otro test. DELEGADA a SC-Lead (8 dic 11:20).**

**P7. ¿Cuál es el récord de la tanda?**
- (i) El mayor número de «Perfecto», como en Drive y Volea.
- (ii) Las devoluciones: «Perfecto» + «Válido».
- **Recomendación: (i).** Reutiliza el récord tal como está, sin una regla nueva. El resumen ya muestra «Válido» al lado.
- **Decisión: (i). DELEGADA a SC-Lead (8 dic 11:20).**

**P8. ¿Se dibuja al rival en el cuadro de saque?**
- (i) Sí, quieto en `ServePlanner.BoxPosition`. `rival.x`/`rival.z` solo dibujan (`Runtime/App/PlaceholderPlayers.cs:37`).
- (ii) No: queda donde esté, como en las otras tandas.
- **Recomendación: (i).** Muestra de dónde viene el saque, y es lo que el jugador verá en el partido. No toca nada del juego.
- **Decisión: (i). DELEGADA a SC-Lead (8 dic 11:20).** La figura y el origen de la pelota quedan en el mismo X/Z; la alineación visual con la mano se mira en el iPhone (§5).

**P9 (nueva en la ronda 2). ¿Qué saques usa la tanda si en el partido DEV está apagado «Saque nuevo»?**
- *Hechos:* con «Saque nuevo» apagado, el director juega el saque automático de antes, uno por cuadro, sin tipo (`RallyContext.cs:107`, `:114`). El interruptor es DEV (`RallyDirector.SetNewServe`) y viene encendido por defecto (`RallyParams.cs:38`).
- (i) La tanda siempre usa el saque nuevo: los cuatro saques tipados, con `new RallyParams()`, sin leer el interruptor del director.
- (ii) La tanda sigue al interruptor: con «Saque nuevo» apagado lanza el saque automático, y entonces solo hay dos saques distintos (uno por cuadro) para 8 pelotas.
- **Recomendación: (i).** Es lo que juega cualquier jugador, porque el interruptor solo existe en DEV y viene encendido. La tanda queda determinista y con los cuatro saques que nombra su detalle, y no depende de estado del director (la misma fuente única que VL1). Con (ii), el detalle «globo y rápido» sería falso en DEV y el récord no sería comparable entre sesiones. Si algún día se apaga «Saque nuevo» por defecto, se revisa la tanda.
- **Decisión: (i), la tanda siempre usa el saque nuevo. DELEGADA a SC-Lead (8 dic 11:20).** La prueba (f) lo verifica con el interruptor apagado.

## 10. Aprobación

**P1–P9 decididas el 8 dic 2026 a las 11:20 por SC-Lead, DELEGADAS** (delegación de Rafael, 8 dic 11:02, literal según el brief: «Hoy puedes tomar decisiones por mi»). Registro: `docs/reviews/2026-11-18-po-approvals.md`, entrada del 8 dic 11:20.

| Pregunta | Decisión |
|---|---|
| P1 | (i) saque real lanzado como pelota de práctica, figura quieta |
| P2 | (i) solo el bote; la volea sobre el saque queda para una v2 |
| P3 | (i) margen de 25 ms por el setter existente |
| P4 | **excepción (D)**: derecha globo, izquierda rápido, derecha rápido, izquierda globo, dos veces |
| P5 | (i) «Recepción»; (ii) «Saque» solo si no cabe en el SE |
| P6 | (i) solo las líneas exactas de §9 |
| P7 | (i) mayor número de «Perfecto» |
| P8 | (i) rival quieto en el cuadro |
| P9 | (i) la tanda siempre usa el saque nuevo |

Estas decisiones no aceptan ninguna etapa ni autorizan la fusión o la instalación: eso sigue AGENTS §2 y §8. Pendiente: la revisión de Codex de esta ronda 2.
