# «Recepción del saque»: tanda nueva de «Entrena tu golpe» (SP-57)

8 dic 2026. Base `main` `5dfdbef` (#168). Solo spec: sin código, sin Unity, sin lock. Escribió Claude (Opus) como arquitecto (AGENTS §2).

**Origen.** Ítem 3 del plan del 8 dic, según el brief de SC-PM: ««Recepción del saque» como una tanda nueva dentro de Entrena tu golpe, reusando las tandas, el contador y el récord. Es pulir, no un modo nuevo. Va con spec y RED. No cambia física, timing ni el margen de 25 ms. Las decisiones de la spec las toma SC-Lead hoy.» Delegación de Rafael, 8 dic 11:02, literal según el brief: «Hoy puedes tomar decisiones por mi». Las decisiones de §9 quedan registradas como **DELEGADAS a SC-Lead**. La aceptación de First Rally y First Match sigue siendo de Rafael (AGENTS §7).

**Estado: propuesta.** Las preguntas P1–P8 de §9 están abiertas. P6 bloquea la implementación porque se trata de tests existentes.

**Relación con la spec del modo.** Esta es la tanda que la spec de «Entrena tu golpe» dejó para su PR 5 (`docs/superpowers/specs/2026-12-01-entrena-tu-golpe.md`, §10, P2 (i) aprobada el 1 dic): «con el saque real del rival (`ServePlanner`) y el mismo margen que en partido». No cambia esa spec ni las adendas del PR 2, PR 3 y PR 4.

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
- `Begin` escribe `practice.launch` y lanza (`:60-61`).
- `OnLaunched` corta la tanda si el `practice.launch` del lanzamiento no es el esperado (`:88-93`).
- `OnShotResolved` cuenta una vez por `LaunchId`. Marca «después del bote» solo si la receta es VL1 (`:104-105`).
- La observación y la espera entre pelotas son de `PracticeMode`: relanza con `app.LaunchCurrent()` (`Runtime/Shot/PracticeMode.cs:69-71`), que pasa por `TryLaunchCurrent` y lee `practice.launch` (`:29-44`; `Runtime/App/AppBootstrap.cs:67-71`).

**Pantallas y récord** (PR 2, PR 3 y PR 4):
- El selector arma un botón por tanda de `ShotDrills.All` (`Runtime/Menu/FirstRunFlow.cs:220-227`) y el detalle tiene un texto por tanda (`:680-683`).
- El resumen muestra «Después del bote» solo en `volley` (`Core/Shot/ShotDrillSummary.cs:34-35`).
- El récord es el mayor número de «Perfecto» de una tanda terminada (`FirstRunFlow.cs:757`, `Runtime/Menu/PersonalRecords.cs:86-90`).
- «Tus récords» junta todas las tandas en una sola fila (`FirstRunFlow.cs:302-304`), y `AllKeys()` las recorre (`PersonalRecords.cs:34`).
- La métrica `drill-run` lleva el id de la tanda.

**El saque del rival en un partido** (`Runtime/Rally/RallyDirector.cs:268-277`, `:300-331`):
- El rival se pone en su cuadro (`ServePlanner.BoxPosition`) y el humano en el cuarto trasero opuesto (`ServePlanner.ReceiverPosition`; `Core/Rally/ServePlanner.cs:20-31`).
- Con «Saque nuevo», que viene encendido por defecto (`Core/Rally/RallyParams.cs:38`), hay **cuatro saques fijos**: globo o rápido, desde el cuadro derecho o el izquierdo (`RallyContext.Serve(box, type)`, `Core/Rally/RallyContext.cs:105-111`). El rival elige el tipo al azar según su estilo (`RallyParams.cs:47`).
- `LaunchToHuman(…, serve: true)` planifica la recepción con el cuerpo que se mueve (`ReceptionPlanner.Plan`). Además le pasa al controlador:
  - el recorrido del cuerpo (`SetNextReceptionBody`);
  - la marca de saque, que enciende la leyenda del anillo blanco «Anillo blanco: espera el bote y golpea.» (`SetNextReceptionServe`; `Runtime/Shot/ReceptionCaptionView.cs:27`, `Runtime/Shot/ReceptionRule.cs:8`);
  - el margen temprano (`SetNextServeReceptionEarlyMs`, `RallyDirector.cs:323-324`). Vale 25 ms solo si el humano recibe el saque del rival (`RallyContext.cs:43-44`, `RallyParams.cs:40`).
- **El plan de contacto del bote se calcula con un cuerpo fijo en `BodyAtContact`**: el lanzamiento lleva `human.x`/`human.z` en ese punto (`RallyDirector.cs:327-331`), el mismo mecanismo que usa la práctica.
- Con `HumanVolleyServe` = 1 (`RallyParams.cs:71`), el partido además ofrece la volea v2.2 sobre el saque: el anillo ámbar, que se elige con un toque.

**En práctica, el margen es 0.** Lo garantiza un test: `Tests/PlayMode/ZServeReceptionMarginTests.cs:92-98`.

### 1.3 Lo que esto obliga a resolver

1. **Una receta de práctica no es un saque.** Ninguna de las siete sale del cuadro, y `practice.launch` admite solo 0–6 (`Core/Config/ParamCatalog.cs:33`). Si se ampliara ese rango, cambiaría `ParamCatalog`, que está prohibido.
2. **El veredicto tiene que ser el del partido.** Si la tanda no aplica el margen de 25 ms, la misma suelta da «¡Temprano!» en la tanda y «Adelantado» en el partido. Ese era el motivo de P2 (i) en la spec del modo.
3. **Tests existentes fijan el catálogo y la fila de récords** (P6):
   - `Tests/EditMode/Shot/ShotDrillTests.cs:18` (`Is.EquivalentTo(new[] { "drive", "volley" })`);
   - `Tests/PlayMode/ZShotDrillMenuTests.cs:96` y `:100` (selección de dos botones);
   - `Tests/PlayMode/ZDrillRecordsTests.cs:237-243` y `:253`, y `Tests/PlayMode/ZDrillRecordsLayoutTests.cs:64` (textos literales de la fila de récords).

## 2. Alcance

**Dentro:**
- una tanda nueva en el catálogo, con el id `serve`, al final del selector, después de «Volea»;
- cada pelota es uno de los cuatro saques reales del rival, recibido con el mismo plan de bote, la misma leyenda y el mismo margen que en un partido (según P1–P3);
- el contador, el resumen, la tarjeta de fin, el récord y la métrica `drill-run` se reutilizan tal como están;
- tests nuevos y evidencia RED.

**Fuera:**
- jugar el punto después de la devolución (el rival no la devuelve);
- el ritual de saque del rival;
- la volea sobre el saque (P2);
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
- `ShotController.cs`, `ShotNoteView.cs`, `RallyDirector.cs` y `SafeAreaLayout.cs`;
- `scripts/*.sh` y `scripts/device.env`;
- los tests existentes, salvo lo que se decida en P6.

Si la implementación necesitara tocar algo de esta lista, se para y se pregunta.

## 3. Diseño (recomendación del arquitecto; supone P1 (i), P2 (i) y P3 (i))

### 3.1 La pelota: el saque real, lanzado por la tanda

Se agrega un módulo puro en Core, `Core/Shot/ServeDrillBalls.cs`. Tiene la tabla de los cuatro saques, `(ServiceBox, ServeType)`, con índices 0–3, y la función `ServeDrillBalls.Build(RallyContext ctx, int index)`. Esa función devuelve lo mismo que arma el director para ese saque, con las mismas llamadas:
- **pelota:** `ctx.Serve(box, type)`;
- **reglas:** `ctx.NewRules()` con `BeginServe(Rival, box)`;
- **cuerpo:** un `PlayerBody` que arranca en `ServePlanner.ReceiverPosition(ctx, box)`, con un retraso de `ctx.Steps(ReactionS)` (energía llena, sin pasos extra por cansancio). Con él, `ReceptionPlanner.Plan(...)`, `BodyAtContact` y el recorrido `PositionsAfter`;
- **margen:** `ctx.ServeReceptionEarlyMs(Human, reglas)`, que con los defaults da 25. No se escribe ningún literal;
- **rival:** `ServePlanner.BoxPosition(ctx, box)`, solo para dibujarlo (P8).

El `RallyContext` se arma con la configuración efectiva y `new RallyParams()`, la misma fuente única que ya usa VL1 (`PracticeMode.cs:48`). Los interruptores DEV del director, como «Saque nuevo», no afectan la tanda.

### 3.2 Catálogo

`ShotDrill` gana `Kind` (`Practice` o `Serve`). Para `Serve`, cada entrada de `Launches` es un índice de `ServeDrillBalls` (0–3), y el constructor lo valida contra esa tabla. Así `Launches.Count` sigue siendo N en todo el código (selector, contador, récord y métrica), y `ShotDrillRun` no cambia.

La tanda, recomendada en P4, sería `new ShotDrill("serve", <nombre P5>, Kind.Serve, 0,0,1,1,2,2,3,3)`, con este orden:
1. cuadro derecho, globo, dos veces;
2. cuadro izquierdo, globo, dos veces;
3. cuadro derecho, rápido, dos veces;
4. cuadro izquierdo, rápido, dos veces.

Son 8 pelotas. A unos 5–7 s por pelota (estimado, sin medir), la tanda dura menos de un minuto.

### 3.3 Lanzamiento y relanzamiento

- `PracticeMode` gana un único gancho opcional, `LaunchOverride`: si existe, `TryLaunchCurrent` lo usa en vez de la receta. Lo pone `ShotDrillMode` solo durante una tanda `Serve` y lo quita al terminar o cortar. **Sin tanda `Serve` vale `null`**, y entonces la práctica DEV y AutoQA siguen bit a bit iguales.
- El lanzamiento de una pelota `Serve` se hace en este orden:
  1. `controller.SetNextReceptionBody(recorrido)`, `SetNextReceptionServe(true)` y `SetNextServeReceptionEarlyMs(margen)`, que son los setters públicos que ya existen. No se cambia código de `ShotController`;
  2. después, `app.Host.Launch(config.With(human.x/z = BodyAtContact).With(rival.x/z = cuadro), pelota, StepHz*10, SecondFloorBounce)`, como `RallyDirector.cs:327-331`.
  
  Sin `SetNextVolley`, la recepción ofrece solo el bote (P2 (i)).
- `ShotDrillMode`, para `Kind.Serve`:
  - no escribe `practice.launch`;
  - reconoce su lanzamiento con una marca propia, como el `launching` del director, en vez de comparar `practice.launch`;
  - nunca marca «después del bote» (`:104-105` sigue limitado a `Practice` + VL1);
  - los cortes, `Stop()`, el fin y la métrica no cambian.
- La observación, la espera y la pausa son las de siempre (`PracticeMode.cs:59-71`).

### 3.4 Lo que ve el jugador

**En la cancha:**
- el rival quieto en el cuadro del saque (P8);
- la pelota sale de su mano, a la altura de `ServeHandHeight`;
- el humano está dibujado quieto donde golpeará: es la diferencia de P1;
- se ve el anillo blanco con su leyenda.

**Textos:**
- La palabra por golpe es la de hoy, de `ShotNoteView`.
- En el selector, el botón con el nombre de P5 y el detalle «8 saques del rival, globo y rápido, desde los dos cuadros. Espera el bote.» (P5). El número sale de `Launches.Count`.
- En la tarjeta de fin, las cinco filas de siempre, sin «Después del bote», más «Otros» solo si es mayor que 0.
- En la tarjeta, el récord de «Perfecto» (P7).
- En «Tus récords», la misma fila, con un tercer tramo: «Drive — · Volea — · <nombre> 5 de 8» (P6).

## 4. Criterios de aceptación

Salvo que se diga otra cosa, los tests son de PlayMode sobre `ZFirstRunFixture`, con la trampa del PR 2: llamar a `practice.Tick` a mano, sin ceder cuadros a mitad de una cuenta. Los textos se comparan literales.

- **(a) Saques = partido (EditMode, `ServeDrillBallsTests`).** Para los cuatro índices, `Build` da:
  - la pelota igual, campo por campo, a `ctx.Serve(box, type)`;
  - el cuerpo en `ReceiverPosition` al arrancar;
  - un `BodyAtContact` igual al de `ReceptionPlanner.Plan` con las mismas entradas que usa `RallyDirector.cs:303-306` con energía llena;
  - margen = `ctx.ServeReceptionEarlyMs(Human, BeginServe(Rival, box))` = `RallyParams.HumanServeEarlyMs`.

  Además, los cuatro saques pasan `ServePlanner.Forecast`, y un índice fuera de 0–3 lanza una excepción.
- **(b) Catálogo (EditMode).**
  - `serve` está al final de `ShotDrills.All`, con el nombre de P5, `Kind.Serve` y la secuencia de P4;
  - Drive y Volea quedan iguales y con `Kind.Practice`;
  - `new ShotDrill(..., Kind.Serve, 4)` lanza una excepción;
  - `ShotDrillSummary.Rows` de `serve` no tiene `afterbounce`.
- **(c) Plan y veredicto = partido (PlayMode).** Para cada saque de la tanda, con `controller` justo después del lanzamiento:
  - `ServeReception` es `true`, `ServeReceptionEarlyMs` es 25 y `Volley.Exists` es `false`;
  - `Plan.KIn`, `Plan.TStarStep` y `Plan.KOut` son iguales a los de la recepción de ese mismo saque en un partido: el rival saca ese tipo desde ese cuadro con energía llena. Si el director no se puede forzar sin cambiar producción, la comparación se hace contra el plan calculado en el test con las entradas de (a);
  - una suelta sintética 12,5 ms antes de K-in da `Valid` + `EarlyGeometry`, como en `ZServeReceptionMarginTests`, y no `Failed` `before-k-in`.
- **(d) La leyenda.** En una pelota de la tanda, `ReceptionCaptionView.IsShown` está encendida mientras se ve el anillo blanco; en Drive y Volea no se enciende nunca.
- **(e) Una tanda real, en orden.**
  - `Begin(serve)` lanza los 8 saques en el orden de P4;
  - cada `LaunchId` cuenta una sola vez;
  - con órdenes sintéticas que den `Perfect`, `Valid` y `Failed`, y una pelota sin orden, los conteos son los de `Classify`;
  - tras la octava pelota, y después de `observeMaxSeconds + repeatSeconds`, `LaunchId` no cambia y `EndReason` es `finished`;
  - el contador va de «Pelota 1 de 8» a «Pelota 8 de 8»;
  - la tarjeta muestra el resumen y el récord de P7.
- **(f) Cortes y restauración.**
  - «Salir» a mitad, `rally.StartMatch()` y un lanzamiento ajeno dan `stopped`, `rally` y `foreign-launch`, con una sola línea `drill-run` con `drill="serve"`;
  - después, `LaunchOverride` es `null`, `practice.launch` vuelve al valor previo y «Práctica (dev)» relanza su receta;
  - un partido jugado después de la tanda sigue dando margen 0 en el saque propio y 25 en el del rival: guarda `ZServeReceptionMarginTests` sin editar.
- **(g) Inerte sin tanda de saque.**
  - Sin `Begin(serve)`, `LaunchOverride` es `null` en todo momento;
  - la secuencia de `LaunchId` y `practice.launch` de la práctica DEV y de Drive y Volea es la misma de hoy;
  - `NeutralPracticeLaunch_HasNoAllowance` (`ZServeReceptionMarginTests.cs:92`) sigue en verde sin editar.
- **(h) Pantallas y layout.** Sobre `ZDeviceFixture`, en los cuatro teléfonos, dev y prod:
  - `AssertFits` del selector con tres botones (cada uno marcado), de la tarjeta de fin de `serve` y de «Tus récords» con las tres tandas en su texto más largo;
  - botones de al menos 44 unidades de panel;
  - contraste según `ZUiLookTests`;
  - si no cabe, se recortan solo márgenes y rellenos; si aun así no cabe, se para y se avisa.
- **(i) Récord (P7).** Para `serve`, las reglas de `ZDrillRecordsTests` (a)–(c) del PR 4 aplicadas a la clave `sc.records.drill.serve.perfect`, que entra en `AllKeys()`.
- **(j) Nada más cambia.**
  - el diff solo toca los archivos de §6;
  - EditMode existente en verde: `RallyParams` `249979628e7c`, defaults `207da8f2c636` y SimulationKey `166a96e319c7` sin cambios;
  - los tests existentes en verde sin editar, salvo los de P6;
  - `Refresh` sigue sin asignar memoria: guardas `ZShotDrillMenuTests` y `ZShotDrillSummaryTests`.

**RED.** El primer commit trae los tests nuevos, las líneas aprobadas en P6 y un esqueleto que compila:
- `ServeDrillBalls.Build` lanza `NotImplementedException`;
- `serve` no está en el catálogo;
- `LaunchOverride` existe y nunca se usa.

Luego `./scripts/test.sh editmode ServeDrill`, `./scripts/test.sh editmode ShotDrill` y `./scripts/test.sh playmode ServeDrill` tienen que fallar **por aserción**, con más de cero tests y 0 errores CS. Una excepción no es una aserción fallida y no vale como RED: el test de (a) afirma el valor esperado y no espera la excepción.

(g), (j) y las guardas pasan desde el inicio y se declaran como **guarda**. La evidencia va en `docs/validation/evidence/2026-12-08-recepcion-del-saque/red/` y lleva solo `README.md` y XML, **nunca `.log`**. Solo después se implementa.

## 5. Qué se prueba sin iPhone y qué lo necesita

**Sin iPhone**, todo de (a) a (j), con las puertas oficiales en el Mac del PO, un Unity a la vez y el lock:

| Puerta | Qué tiene que dar |
|---|---|
| `./scripts/test.sh editmode` | todo en verde |
| `./scripts/test.sh playmode` | todo en verde en el Mac del PO |
| `./scripts/check-release.sh` | OK, dev y prod |
| `./scripts/autoqa.sh mvp` | PASS 18/0/0/0 + canario, nivel 1. Es **obligatorio por dos reglas**: la del modo y AGENTS §3, porque la tanda conecta la entrada del contrato (el margen) en un camino nuevo |
| `./scripts/autoqa.sh mvp --suite volley` | PASS, nivel 1; recomendado, porque `PracticeMode` cambia |

**Con iPhone**, en una ventana coordinada (AGENTS §8; el perfil `f343a7d7` vence el **11 dic a las 11:58** de Chile). Es observación de producto, no puerta. Checklist para Rafael, de unos 5 minutos:
1. ¿Se lee el botón nuevo del selector sin apretar a los otros dos?
2. Juega la tanda completa: ¿los saques se sienten como los del partido? ¿molesta que tu jugador ya esté parado donde golpea (P1)?
3. ¿Se entiende la leyenda «Anillo blanco: espera el bote y golpea.»?
4. ¿El globo se siente más fácil que el rápido? ¿El orden de P4 ayuda?
5. Después de una o dos tandas, juega un partido: ¿la recepción del saque del rival se siente distinta?

## 6. Archivos que tocará la implementación

- Nuevos: `Core/Shot/ServeDrillBalls.cs` y tests `Tests/EditMode/Shot/ServeDrillBallsTests.cs`, `Tests/PlayMode/ZServeDrillTests.cs` y `Tests/PlayMode/ZServeDrillLayoutTests.cs` (+ `.meta`).
- `Core/Shot/ShotDrills.cs`: `Kind` y la tanda `serve`.
- `Runtime/Shot/ShotDrillMode.cs`: el camino `Serve`.
- `Runtime/Shot/PracticeMode.cs`: solo `LaunchOverride`.
- `Core/Shot/ShotDrillSummary.cs`: solo si hace falta para que `serve` no muestre `afterbounce`; hoy ya no lo muestra, porque solo `volley` lo hace.
- `Runtime/Menu/FirstRunFlow.cs`: el texto del detalle de `serve`.
- `Runtime/Resources/Visual/Hud.uss`: solo si el selector de tres botones no cabe.
- Los tests existentes de P6, solo con la aprobación de P6.
- La evidencia RED.

## 7. Reglas de AGENTS.md que aplican

- **§1:** la spec del modo y sus adendas mandan; esta spec no las cambia. Si difieren del registro del PO, manda el registro.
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
  - AutoQA obligatorio (§5);
  - un Unity a la vez;
  - código en inglés y documentación en español;
  - no se versionan logs ni `device.env`.
- **§4:** el timing y el contrato de contacto son de Codex.
  - La tanda **no** cambia código del contrato ni el valor del margen. Sí aplica el margen existente en un camino nuevo, por su setter público (P3).
  - Por eso la revisión cruzada de Codex tiene que cubrir ese cableado, y (c) lo prueba.
  - Si hiciera falta tocar `ShotController.cs` o `ContactContract.cs`, se para.
- **§5:** se declaran en el informe los hashes, que no cambian.
- **§7:** nada de esta spec es exclusivo del PO. La aceptación de etapas sigue siendo de Rafael. La aceptación de M1 al 93,80 % con 25 ms, que vale solo para la build de prueba, no se toca: la tanda no cambia M1.
- **§8:** sin ventana coordinada no hay build ni instalación.

## 8. División

Es una sola PR de implementación: Core, el camino de la tanda, el texto del selector y los tests. Cabe en un incremento porque reutiliza la pantalla, el contador, el resumen, el récord y la métrica sin cambios de estructura. Si P1 se decide (ii), no cabe y la spec se rehace.

## 9. Preguntas abiertas de producto (las decide SC-Lead por delegación)

**P1. ¿Cómo se ve la recepción en la tanda?**
- (i) Es el saque real, lanzado como una pelota de práctica: la misma pelota, el mismo plan de bote, la misma leyenda y el mismo margen. Tu jugador aparece **quieto donde golpeará**, no corre desde el fondo. El rival no hace el ritual ni devuelve.
- (ii) Es el punto real dentro del director: el jugador corre, hay ritual y volea v2.2, y el punto se corta tras la devolución.
- **Recomendación: (i).** El veredicto y el plan de contacto son los del partido, porque el director también calcula el plan del bote con el cuerpo fijo en `BodyAtContact` (`RallyDirector.cs:327-331`), y (c) lo prueba. Además es pulir: no toca `RallyDirector`. La (ii) es un modo nuevo dentro del director, con riesgo sobre el partido.
- **Diferencias aceptadas con (i):** la energía está llena, sin cansancio; no hay ritual; y la figura aparece quieta.

**P2. ¿Se ofrece la volea (anillo ámbar) sobre el saque en la tanda?**
- (i) No: solo el bote, con el anillo blanco y «Espera el bote».
- (ii) La volea v1, como en VL1, elegida por el momento de la suelta.
- (iii) La volea v2.2, como en el partido; exige P1 (ii).
- **Recomendación: (i).** Es el camino por defecto del partido: si no tocas durante el ámbar, se juega el bote. Fue también la recomendación del diagnóstico del 23 nov («un solo anillo en la recepción del saque»). La (ii) entrenaría una volea distinta a la del partido.

**P3. ¿La tanda aplica el margen de 25 ms del partido?**
- (i) Sí: el mismo valor de `RallyParams.HumanServeEarlyMs`, por el setter que ya existe, sin cambiar el contrato.
- (ii) No: margen 0, como el resto de la práctica.
- **Recomendación: (i).** Con (ii), la misma suelta da «¡Temprano!» en la tanda y «Adelantado» en el partido, que es justo lo que P2 de la spec del modo quería evitar. El valor no cambia.

**P4. ¿Qué saques y en qué orden?**
- (A) 8 pelotas, dos seguidas de cada una: derecha globo, izquierda globo, derecha rápido, izquierda rápido.
- (B) 12 pelotas, tres de cada uno, en el mismo orden.
- (C) 8 pelotas en orden al azar.
- **Recomendación: (A).** Va del globo al rápido: en la simulación, el globo se devolvió más que el rápido en la simulación (93,5 % frente a 86,6 %; en el iPhone del 23 nov fue al revés, 1 de 5 frente a 3 de 8, con muy pocos casos). Cubre los cuatro saques y dura menos de un minuto. El orden fijo permite comparar récords, igual que P3 de la spec del modo.

**P5. ¿Cómo se llama en el selector?**
- (i) «Recepción».
- (ii) «Saque».
- (iii) «Resto».
- El detalle en todos los casos: «8 saques del rival, globo y rápido, desde los dos cuadros. Espera el bote.»
- **Recomendación: (i)** si el test de layout (h) confirma que cabe en el SE con tres botones; si no, (ii). «Saque» solo puede leerse como «practica tu saque», y «Resto» no es de uso general en español neutro.

**P6 (bloquea). ¿Se autoriza editar los tests existentes que fijan el catálogo y la fila de récords?**
- **Líneas afectadas:**
  - `ShotDrillTests.cs:18`: agregar `"serve"` a la lista y, en las líneas siguientes, su nombre y su secuencia;
  - `ZShotDrillMenuTests.cs:96` y `:100`: los arreglos de selección pasan de dos a tres valores;
  - `ZDrillRecordsTests.cs:237-243` y `:253`, y `ZDrillRecordsLayoutTests.cs:64`: los textos literales suman « · <nombre> —» o « · <nombre> 8 de 8».
- **Opciones:**
  - (i) autorizar solo esas líneas, con el mismo alcance: no cambia ninguna otra aserción;
  - (ii) dejar `serve` fuera de `ShotDrills.All` y de «Tus récords», con una entrada propia en el menú.
- **Recomendación: (i).** Cambia solo lo que el alcance amplía (hasta ahora había dos tandas), igual que Q1 del PR 3. La (ii) igual chocaría con `ZShotDrillMenuTests.cs:94-96` si la tanda va en el selector, o agregaría una entrada al menú, que el PR 2 dejó justa de alto.

**P7. ¿Cuál es el récord de la tanda?**
- (i) El mayor número de «Perfecto», como en Drive y Volea.
- (ii) Las devoluciones: «Perfecto» + «Válido».
- **Recomendación: (i).** Reutiliza el récord tal como está, sin una regla nueva. El resumen ya muestra «Válido» al lado.

**P8. ¿Se dibuja al rival en el cuadro de saque?**
- (i) Sí, quieto en `ServePlanner.BoxPosition`. `rival.x`/`rival.z` solo dibujan (`Runtime/App/PlaceholderPlayers.cs:37`).
- (ii) No: queda donde esté, como en las otras tandas.
- **Recomendación: (i).** Muestra de dónde viene el saque, y es lo que el jugador verá en el partido. No toca nada del juego.

## 10. Aprobación

Pendiente. SC-Lead responde P1–P8 por delegación de Rafael (8 dic 11:02), y cada respuesta se registra aquí como **DELEGADA a SC-Lead**, con la hora. Esta aprobación no acepta ninguna etapa ni autoriza la fusión o la instalación: eso sigue AGENTS §2 y §8.
