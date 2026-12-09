# «Recepción del saque»: tanda nueva de «Entrena tu golpe» (SP-57)

8 dic 2026. Base `main` `5dfdbef` (#168). Solo spec: sin código, sin Unity, sin lock. Escribió Claude (Opus) como arquitecto (AGENTS §2).

**Origen.** Ítem 3 del plan del 8 dic, según el brief de SC-PM: ««Recepción del saque» como una tanda nueva dentro de Entrena tu golpe, reusando las tandas, el contador y el récord. Es pulir, no un modo nuevo. Va con spec y RED. No cambia física, timing ni el margen de 25 ms. Las decisiones de la spec las toma SC-Lead hoy.» Delegación de Rafael, 8 dic 11:02, literal según el brief: «Hoy puedes tomar decisiones por mi». Las decisiones de §9 quedan registradas como **DELEGADAS a SC-Lead**. La aceptación de First Rally y First Match sigue siendo de Rafael (AGENTS §7).

**Estado (8 dic, tras la ronda 7): aprobada e implementada en esta PR (#170).** Decisiones P1–P10 DELEGADAS a SC-Lead (8 dic 11:20 y ~11:57); revisión de Codex de la ronda 7: «APROBADO CON OBSERVACIONES»; opción (a) de P10 DELEGADA a SC-Lead. La implementación (RED-1, implementación, RED-2, `catch` de P10, GREEN y fugas) está en esta rama, con la evidencia en `docs/validation/evidence/2026-12-08-recepcion-del-saque/`. Las puertas finales las corre SC-PM. **Fusión pendiente del sí delegado de SC-Lead** (AGENTS §2 y §8); no se acepta ninguna etapa. No cambia ningún criterio.

**Estado de la ronda 7 (histórico): ronda 7.** Paso rutinario de spec autorizado por SC-PM, que no cambia el diseño ni P1–P10 ni los criterios: atiende la revisión de Codex sobre `844ea18` (CAMBIOS SOLICITADOS), hallazgo 10 (parcial), sobre la evidencia de RED-1 (§4, «RED-1»):
- las corridas de RED-1 suman `./scripts/test.sh playmode ShotDrill` y `./scripts/test.sh playmode DrillRecords`, como ya hace RED-2, para guardar antes de implementar el XML de los fallos por aserción de los cuatro métodos de PlayMode de P6;
- regla de traza para los dos métodos que usan `AssertRow`: el README y el XML de RED-1 identifican la aserción del helper en `ZDrillRecordsTests.cs:263` y la llamada autorizada de P6 en `:239` o `:253`.

**Ronda 6.** Paso rutinario de spec autorizado por SC-PM, que no cambia el diseño ni P1–P10: atiende la revisión de Codex sobre `7ea2c58` (CAMBIOS SOLICITADOS), hallazgos 9 (parcial) y 10 (nuevo), los dos sobre la evidencia RED de P10 (§4, «RED»):
- el RED pasa a dos etapas en orden: RED-1 (catálogo y criterios nuevos, con esqueleto) y RED-2 (P10, con `serve` seleccionable, una tanda que puede terminar y las costuras `HostLaunch`, `BuildServe` y `LaunchPractice` alcanzables, todavía sin el `catch` de `StartDrill`); el `catch` va en un commit propio después;
- en las tres tandas, con «Empezar» y «Repetir», el XML de RED-2 (`./scripts/test.sh playmode StartFailure`) muestra que `Assert.Throws` pasó y que la aserción que falla es `Screen == Drills`;
- los cinco tests que contienen las líneas de P6 quedan fuera de las guardas verdes de RED-1: están en rojo por la línea de P6 y pasan a verde en RED-2;
- (k) figura explícitamente en las puertas de §5;
- **adenda P1b** (SC-Lead, **DELEGADA**, 8 dic 12:08, transmitida por SC-PM): el saque globo cambia a P1b en otra rama, que se fusiona a `main` antes de la implementación. La implementación parte de una rama actualizada con ese `main` (que incluye P1b y #171), y los esperados de los saques globo se calculan desde los `RallyParams` de ese `main`, nunca con números del globo antiguo (§1, «Base de la implementación»). Esta ronda no toca `RallyParams`, presets ni los hashes de AGENTS §5.

**Ronda 5.** P1–P9 decididas por SC-Lead (**DELEGADAS**, 8 dic 11:20; §9 y §10). La ronda 2 atendió la revisión de Codex sobre `95c94e4`; la ronda 3, la revisión sobre `1eed723`; la ronda 4, la revisión sobre `bb21005`. La ronda 5 atendió la revisión de Codex sobre `9c584f4` (CAMBIOS SOLICITADOS):
- hallazgo 1 (recuperación: identificar la pelota que salió): en `Launched` del lanzamiento de la recuperación, la posición y la velocidad iniciales se comparan con `PracticeLaunchDefinitions.At(cfg, recetaPrevia).Initial`, como (e) hace para P4 ((f), «recuperación», paso 3);
- hallazgo 9 (fallo de la primera pelota sin salida en prod): **opción (a)**, `StartDrill` vuelve al selector con el aviso existente `drills-error` y «Volver» disponible, en cualquier tanda, al «Empezar» y al «Repetir» (§3.3, (f), (k) y §6). Cambia levemente Drive y Volea, solo en ese caso de fallo. Recomendada por SC-PM y **decidida por SC-Lead, DELEGADA (8 dic ~11:57)**, con tres condiciones: RED del fallo en Drive, Volea y Recepción; el camino normal de Drive y Volea sin cambios, con sus tests actuales en verde y sin editar; y nadie atascado en prod (P10, §9 y §10; registro en `docs/reviews/2026-11-18-po-approvals.md`);
- no bloqueantes: la frase de §4 sobre el hash de configuración ya no lo atribuye a los parámetros del director (`EffectiveConfig.Hash` viene de `Source`), y las pruebas llaman a `ReceptionCaptionView.Tick()` antes de leer `IsShown` ((f)).

Ninguna decisión de P1–P9 cambia, ni el orden de P4. P10 es una decisión adicional. Queda pendiente que Codex revise la ronda 7; la implementación no empieza hasta entonces.

**Relación con la spec del modo.** Esta es la tanda que la spec de «Entrena tu golpe» dejó para su PR 5 (`docs/superpowers/specs/2026-12-01-entrena-tu-golpe.md`, §10, P2 (i) aprobada el 1 dic): «con el saque real del rival (`ServePlanner`) y el mismo margen que en partido». No cambia esa spec ni las adendas del PR 2, PR 3 y PR 4. La única excepción a la spec del modo es el orden de P4 (§9), decidida por SC-Lead y registrada como tal.

Las citas `archivo:línea` son sobre `5dfdbef` y cuelgan de `Assets/SquashClash/`.

**Base de la implementación (adenda P1b de la ronda 6; SC-Lead, DELEGADA, 8 dic 12:08).** El saque globo pasa a P1b (miras y velocidades nuevas en `RallyParams.ServeKindLob*`, y con ellas hashes nuevos de `RallyParams`) en otra rama, que se fusiona a `main` antes de implementar esta spec. Por eso:
- **la implementación parte de una rama actualizada con el `main` que ya incluye P1b (y #171)**, no de `5dfdbef`. Las citas `archivo:línea` de esta spec se vuelven a comprobar sobre esa base; si una de las líneas exactas de P6 cambió de contenido (no solo de número), se para y se pregunta;
- **los valores esperados de los saques globo** (índices 0, derecha globo, y 1, izquierda globo) **no se fijan con los números del globo antiguo**: se calculan en el test desde los `RallyParams` vigentes en ese `main`, leídos de la fuente (`new RallyParams()`, con `ctx.Serve(cuadro, tipo)`, como ya dice la referencia independiente de §4), sin literales. Lo mismo vale para los saques rápidos. Esta spec no tiene literales de miras ni velocidades de ningún saque;
- **el hash de `RallyParams`** que se comprueba en (j) es el vigente en AGENTS §5 de ese `main` (ya con P1b), no `249979628e7c`; igual para los demás hashes de §5. Esta PR no los cambia;
- los porcentajes de la simulación citados en la recomendación de P4 (93,5 % frente a 86,6 %) son del globo antiguo: se conservan como historial de la recomendación y no fijan ningún esperado;
- esta spec **no** toca `RallyParams`, presets ni los hashes de AGENTS §5. Nada más cambia: diseño, P1–P10 y el orden de P4. No hay plan en `docs/superpowers/plans/` para este ítem: los planes que hay ahí son los de First Ball y First Shot. El plan del día es el que cita el brief.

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
- cambiar Drive o Volea, salvo la salida ante el fallo de la primera pelota (P10 (a), decidida por SC-Lead, DELEGADA; §3.3): `StartDrill` es compartido, así que ese caso de fallo cambia en las tres tandas. El camino normal de Drive y Volea no cambia.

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

En índices de §3.1: `0, 3, 2, 1, 0, 3, 2, 1`. Lo que vale es esa lista y esa secuencia; sus propiedades, verificadas sobre ella:
- el cuadro alterna en cada pelota (derecha, izquierda, derecha, izquierda…);
- el tipo **no** alterna: sigue globo, rápido, rápido, globo, así que hay dos rápidos seguidos (2.ª y 3.ª, 6.ª y 7.ª) y dos globos seguidos (4.ª y 5.ª, de cuadros distintos);
- nunca vienen dos saques iguales (mismo cuadro y mismo tipo) seguidos, y cada uno de los cuatro sale dos veces.

Es determinista. A unos 5–7 s por pelota (estimado, sin medir), la tanda dura menos de un minuto.

### 3.3 Lanzamiento y relanzamiento

**Principio: la tanda solo reconoce los lanzamientos que ella misma autoriza.** Hay exactamente dos: el de `Begin` y el avance automático entre pelotas. Todo lo demás es ajeno y corta la tanda con `foreign-launch`, como hoy.

**El gancho.** `PracticeMode` gana un único gancho opcional, `LaunchOverride` (`Func<bool>`), que **solo** se consulta en el avance automático de `Tick` (`PracticeMode.cs:71`): si existe y devuelve `true`, ese avance no llama a `app.LaunchCurrent()`. `waiting=0` se pone **antes** de consultar el gancho, en el mismo punto que hoy, para que una excepción del gancho no deje la espera cumplida y el cuadro siguiente no reintente de inmediato. `TryLaunchCurrent` y `LaunchCurrent` **no** lo consultan. Lo pone `ShotDrillMode` solo durante una tanda `Serve` y lo quita en `Stop()`, en `CutRun`, al terminar la última pelota y en `OnDestroy`. Sin tanda `Serve` vale `null` y la rama original queda intacta, así que la práctica DEV, Drive, Volea y AutoQA siguen bit a bit iguales.

**El lanzamiento propio** (`ShotDrillMode.LaunchServe`, privado), en este orden:
1. Prepara todo sin efectos: la configuración efectiva, el `RallyContext`, la pelota con la costura `BuildServe` (por defecto `ServeDrillBalls.Build`, ver más abajo) y la configuración del lanzamiento, `config.With(human.x/z = BodyAtContact).With(rival.x/z = cuadro)`. Si la configuración no es P2 o la práctica está apagada, no lanza, corta con `foreign-launch` y devuelve `false` (el avance sigue entonces la ruta original con la receta ya restaurada, igual que hoy).
2. Pone los valores del siguiente lanzamiento con los setters públicos que ya existen: `controller.SetNextReceptionBody(recorrido)`, `SetNextReceptionServe(true)` y `SetNextServeReceptionEarlyMs(margen)`. No se cambia código de `ShotController`. Sin `SetNextVolley`, la recepción ofrece solo el bote (P2 (i)).
3. Enciende la marca propia `launchingServe` (como el `launching` del director, `RallyDirector.cs:330-332`) y llama a la costura `HostLaunch` (por defecto `app.Host.Launch`) con `(cfgLanzamiento, pelota, StepHz*10, SecondFloorBounce)`, como `RallyDirector.cs:327-331`. La marca se apaga en un `finally`.
4. **Cualquier excepción de los pasos 1 a 3 se trata igual**: la de `ServeDrillBalls.Build` (por ejemplo `InvalidOperationException` de `ServePlanner.Typed` con una configuración DEV de física o cancha que invalide el saque, `Core/Rally/ServePlanner.cs:67`), la de la configuración o el contexto, y el rechazo del host (cualquier excepción de `Host.Launch`). En un único `catch` que envuelve los tres pasos, en este orden:
   1. deja **los tres** valores pendientes en su valor neutro, que es el que dejan tras consumirse: `SetNextReceptionBody(null)`, `SetNextReceptionServe(false)` y `SetNextServeReceptionEarlyMs(0)` (`ShotController.cs:134-138`). Se hace siempre, aunque la excepción haya llegado antes del paso 2: es inocuo, y también lo es si el controlador ya los consumió;
   2. llama a `Stop()`, que con la tanda activa escribe la línea `drill-run` con `stopped`, deja `Current` en `null` (la tanda ya no está activa) y quita el gancho;
   3. relanza la excepción, como `Begin` hace hoy (`ShotDrillMode.cs:63-67`).

   Así ningún valor de saque llega a un lanzamiento posterior y la tanda no queda activa.

**La excepción en el avance.** Si ocurre en el avance automático, sale del gancho y de `PracticeMode.Tick` (no se traga). Como `waiting` ya volvió a 0 y `Stop()` quitó el gancho, **`Tick` no vuelve a intentar el saque**: ni en ese cuadro ni en los siguientes se llama otra vez a `LaunchServe` ni a `BuildServe`. Desde ahí la práctica sigue la ruta original con la receta restaurada, igual que después de un corte con `foreign-launch`: la espera vuelve a contar desde 0, así que **antes** de `practice.repeatSeconds` no hay ningún lanzamiento (`LaunchId` no cambia) y, **cumplida** la espera, `Tick` relanza una vez la receta de `practice.launch`, sin valores de saque. Si `waiting=0` quedara después del gancho, la espera seguiría cumplida y el cuadro siguiente relanzaría de inmediato; (f) lo detecta. Al empezar, la misma excepción sale de `Begin`; `StartDrill` la atiende como se describe abajo («Al empezar») y la vuelve a lanzar.

**Lo que ve el jugador si falla el lanzamiento.** No se agrega ningún texto de juego: solo se reutiliza «Tanda cortada», que ya existe (`Runtime/Menu/FirstRunFlow.cs:801`).
- **En un avance (pelotas 2 a 8).** `Stop()` deja `EndReason` en `stopped` y `Current` en `null`, pero `drillSession` de `FirstRunFlow` sigue encendida: solo la apagan `OpenMenu`, el paso al partido y la tarjeta de fin (`FirstRunFlow.cs:620`, `:720` y `:746`). Hoy `Refresh` muestra «Tanda cortada» solo con `foreign-launch` (`FirstRunFlow.cs:785` y `:801`). Con `stopped`, la barra seguiría diciendo «Recepción», sin contador, mientras la práctica lanza su receta: diría que la tanda sigue cuando ya terminó. Por eso la implementación amplía esa condición de `Refresh`: la tanda cuenta como cortada con `EndReason` `foreign-launch` **o** `stopped`. El jugador ve entonces:
  - en la barra de la cabecera, «Tanda cortada», sin «Pelota k de 8» y con el botón «Salir», que lo lleva al menú;
  - sin la leyenda del anillo blanco (la marca de saque quedó en `false`);
  - sin tarjeta de fin (`TickDrillEnd` exige una tanda terminada, `FirstRunFlow.cs:725-726`);
  - pasado `practice.repeatSeconds`, la receta que tenía antes de la tanda, con su cuerpo fijo, repetida como en la práctica normal.

  Para Drive y Volea el cambio es inerte: hoy `stopped` solo llega con «Salir» (que pasa por `OpenMenu` y apaga `drillSession`, `FirstRunFlow.cs:619-620`) o fuera del flujo, así que la barra nunca está visible con `stopped`. Los tests de «Tanda cortada» con `foreign-launch` (`ZShotDrillSummaryTests.cs:83`, `ZShotDrillMenuTests.cs:351`, `ZShotDrillMenuLayoutTests.cs:96`) no cambian. La comparación no asigna memoria, así que la guarda de `Refresh` sigue valiendo.
- **Al empezar (primera pelota): P10, opción (a), recomendada por SC-PM y decidida por SC-Lead, DELEGADA (8 dic ~11:57).** *El problema (hallazgo 9 de Codex sobre `9c584f4`):* hoy la excepción sale de `Begin` y de `StartDrill` antes de que se encienda `drillSession` (`FirstRunFlow.cs:693`). `StartDrill` ya cerró el selector y quitó la pausa (`:690-691`), así que el jugador queda en la cancha de práctica sin barra de tanda, sin «Salir» y sin el aviso `drills-error`, que solo aparece cuando `Begin` devuelve `false` (`:694` y `:799`). Fuera de un partido, el HUD de prod tampoco ofrece volver al menú: no tiene salida. Pasa al «Empezar» (desde el selector) y al «Repetir» (desde la tarjeta de fin, `:274`), que llaman al mismo `StartDrill`.

  *La opción (a).* `StartDrill`, que es compartido por todas las tandas, envuelve la llamada a `drillMode.Begin(drill)` en un `try`/`catch`. Si `Begin` lanza una excepción, la atiende **igual que cuando `Begin` devuelve `false`** (la rama `else` de hoy, `:702-707`) y luego la vuelve a lanzar, en este orden:
  1. `drillSession=false` y `drillStartFailed=true` (la asignación de `:693` no ocurrió, porque `Begin` lanzó);
  2. si venía de «Repetir», `drillMode.Stop()`, como hoy (`:704`); es inocuo, porque `Begin` ya llamó a `Stop()` al fallar (`ShotDrillMode.cs:63-67`);
  3. `app.Clock.Paused=true` y `Screen=FirstRunScreen.Drills`;
  4. `Refresh()`;
  5. relanza la excepción: no se traga, igual que `Begin` hoy y que el avance (§3.3, «La excepción en el avance»).

  El jugador ve entonces el selector, con el aviso existente «No se pudo empezar la tanda. Vuelve al menú e inténtalo otra vez.» (`drills-error`, `:235`), «Empezar» y «Volver» (`drills-back`, que lo lleva al menú por `CloseDrills`, `:240` y `:670-673`). Es lo mismo que ve hoy cuando `Begin` devuelve `false` (`Empezar_RejectedStaysOnTheChooser`, `ZShotDrillMenuTests.cs:136-160`). **No se agrega texto de juego.** La tanda queda cortada: `Begin` ya escribió la línea `drill-run` con `stopped` y dejó `Current` en `null`.

  *Efecto en Drive y Volea.* **Cambia levemente Drive y Volea, solo en ese caso de fallo** (que `Begin` lance una excepción al empezar, por ejemplo un rechazo del host en `app.LaunchCurrent()`): en vez de quedar en la cancha sin salida, el jugador vuelve al selector con el aviso. **El camino normal de Drive y Volea no cambia** (condición 2 de P10): sin excepción, `StartDrill` hace exactamente lo de hoy. **No cambia lo que afirma ningún test existente**: verificado sobre `9c584f4`, ningún test de `Tests/` provoca una excepción en `StartDrill` ni en `Begin` ni afirma lo que queda en pantalla después (no hay `Assert.Throws` en los tests de tandas), y los tests de `drills-error` (`ZShotDrillMenuTests.cs:136-160` y `:276-286`, `ZShotDrillMenuLayoutTests.cs:61-70`) usan la rama de `false`, que no cambia. Los tests actuales de Drive y Volea tienen que seguir en verde **sin editarlos**, fuera de las líneas de P6; si alguno cambiara, se para.

  *Nadie queda atascado en prod* (condición 3 de P10). Invariante, verificable en (k): cuando `StartDrill` termina, normalmente o con una excepción, se cumple una de dos cosas: (1) la tanda está en curso, con `drillSession` encendida y la barra de tanda visible con `drill-exit` («Salir») visible y habilitado; o (2) `flow.Screen` es `Drills`, con `drills-back` («Volver») visible y habilitado. Nunca queda `flow.Screen` en `None` sin barra de tanda. Vale en el perfil prod, sin herramientas DEV.

  Lo que hace el despacho de eventos de la interfaz con la excepción relanzada tras un toque no se prueba; las pruebas llaman a `flow.StartDrill()` directamente (ver (f) y (k)).

En `serve`, las dos situaciones solo ocurren con una configuración DEV que invalide el saque o con un rechazo del host, como en §3.3, paso 4.

**Costuras para las pruebas.** `ShotDrillMode` expone tres delegados mínimos, como `PointEndFreeze.Now` o `TouchInputAdapter.ReadRealTime`:
- `HostLaunch` (por defecto `app.Host.Launch`), que usa `LaunchServe`;
- `BuildServe` (`Func<RallyContext, int, ServeDrillBall>`, por defecto `ServeDrillBalls.Build`), que usa `LaunchServe`;
- `LaunchPractice` (`Action`, por defecto `app.LaunchCurrent`), que usa **solo** `Begin` para la primera pelota de una tanda `Practice` (Drive y Volea), en el lugar exacto de la llamada de hoy (`ShotDrillMode.cs:61`). Con el valor por defecto la llamada es la misma, así que el camino normal de Drive y Volea no cambia; el avance de `PracticeMode` sigue llamando a `app.LaunchCurrent()` sin pasar por ella. Existe para provocar el fallo al empezar de Drive y Volea en (k) (condición 1 de P10).

Producción no los cambia; el test los reemplaza y los restaura en el `TearDown`. Así se provoca el rechazo y la excepción de `Build` sin tocar el host ni depender de una configuración DEV frágil.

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
- *precisión de la ronda 4, que se sigue de «la tanda `serve` no escribe `practice.launch`»:* para `Kind.Serve`, `OnShotResolved` tampoco escribe la pelota siguiente en `practice.launch` (hoy lo hace para `Practice`, `ShotDrillMode.cs:109-112`), porque la siguiente la lanza el gancho. Así la configuración efectiva no cambia entre pelotas, y la comprobación del lado del cálculo (§4, «El cansancio del arnés») lo verifica en cada pelota;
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

Salvo que se diga otra cosa, los tests son de PlayMode sobre `ZFirstRunFixture`, con la trampa del PR 2: llamar a `practice.Tick` a mano, sin ceder cuadros a mitad de una cuenta. **Cada llamada a mano a `practice.Tick` va detrás de `practice.isActiveAndEnabled`**, como `CloseBall` de `ZShotDrillMenuTests.cs:502`: el ciclo del test (el «ciclo normal») es `Cycle(dt)` = `app.Host.Advance(dt)`; `practice.Tick(dt)` solo si `practice.isActiveAndEnabled`; `flow.TickDrillEnd(dt)`. Así un componente apagado no avanza, igual que Unity no llama a su `Update`. Los textos se comparan literales, con el nombre «Recepción» de P5.

**Notas del arnés (revisión de Codex sobre `bb21005`).** `Boot` deshabilita el host, la app, el controlador, el director, el HUD, el flujo y el sonido (`Tests/PlayMode/ZFirstRunFixture.cs:60`), así que sus `Update` no corren. Por eso:
- toda orden sintética (`controller.Enqueue(...)`) va seguida de `controller.ProcessPending()`, como `ZShotDrillMenuTests.cs:225-229`; sin eso la orden no se procesa;
- toda lectura del contador, de la barra de tanda, de `drills-error` o de la pantalla va después de `flow.Refresh()`, como `ZShotDrillSummaryTests.cs:81-84`; sin eso se lee el estado del refresco anterior.

Entre la excepción de un avance y el lanzamiento neutral, la prueba de recuperación de (f) no cede cuadros: el tiempo lo da solo `Cycle(dt)`. Si cediera cuadros, el `Update` de `PracticeMode`, que sigue encendido, sumaría tiempo real a la espera y la medición de `repeatSeconds` dejaría de estar controlada.

**Alcance de la paridad con el partido (para (a) y (c)).** Se afirma solo para el saque tipado con «Saque nuevo» encendido (`new RallyParams()`), energía llena, la misma configuración efectiva por defecto (`DefaultPreset.json`, cansancio encendido y su factor sin efecto con energía llena) y la misma fábrica P2 (`AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold)`). Con interruptores DEV del director cambiados no se afirma nada.

**El cansancio del arnés.** `ZFirstRunFixture` apaga `fatigue.enabled` al arrancar (`Tests/PlayMode/ZFirstRunFixture.cs:55`), y el preset por defecto lo enciende (`Runtime/Resources/DefaultPreset.json:7`). Además, `fatigue.enabled` es de clase `NextLaunch` (`Core/Config/ParamCatalog.cs:11`): `Set` solo lo deja pendiente, y `Applied` no cambia hasta `ApplyPending()` (`Core/Config/TuningState.cs:36-41`). Por eso las pruebas nuevas de PlayMode (`ZServeDrillTests`), después de `Boot` y justo antes de `Begin` (o del toque en «Empezar»), hacen en este orden:
1. restauran el valor del preset con `app.Tuning.Set("fatigue.enabled", app.Tuning.Defaults.Get("fatigue.enabled"))`, y afirman que ese valor es 1;
2. aplican lo pendiente y toman la configuración: `cfg = EffectiveConfig.From(app.Tuning.ApplyPending())`;
3. afirman la precondición **ya aplicada**: `app.Tuning.Applied.GetBool("fatigue.enabled")` es `true` y `cfg.Source.GetBool("fatigue.enabled")` es `true`. Afirmar `Applied` antes del paso 2 fallaría siempre, y afirmarlo sobre `Visible` no probaría que se aplicó.

No se edita `ZFirstRunFixture` ni ningún test existente. Con `cfg` se arma la referencia. La configuración se comprueba en los dos lados del lanzamiento, en cada pelota de (c), de (e) y del paso 4 de P9:
- **Lado del cálculo (`BuildServe`).** El test reemplaza la costura `BuildServe` (§3.3) por un delegado que registra `ctx.Config.Hash` y el índice, y después delega en `ServeDrillBalls.Build(ctx, index)` sin cambiar nada. Tras cada lanzamiento, el test afirma que el delegado se llamó exactamente una vez más, con el índice esperado de la secuencia, y que el hash registrado es igual a `cfg.Hash`: `EffectiveConfig.Hash` es el de su `Source` (`Core/Config/EffectiveConfig.cs:11`), y el contexto de la tanda se arma antes de fijar `human.x/z` y `rival.x/z` (§3.1). El delegado se restaura en el `TearDown`, como las otras costuras. Esto detecta una tanda que pasara a `BuildServe` la configuración anterior del host (con el cansancio apagado por `Boot`) y a `HostLaunch` la restaurada: con energía llena las dos pueden dar el mismo plan, así que solo el lado del host no lo detectaría. Los `RallyParams` del cálculo se verifican aparte, en P9.
- **Lado del lanzamiento (host).** El test afirma que `app.Host.ActiveConfig.Hash` es igual al hash de `refCfg.Source.With("rival.x", box.x).With("rival.z", box.y)` del saque esperado (`box` = `ServePlanner.BoxPosition(ctx, cuadro)`), y que `app.Host.ActiveConfig.Source.GetBool("fatigue.enabled")` es `true`.

Como los dos lados salen de la misma fuente que la referencia, una tanda que leyera otra configuración efectiva en cualquiera de los dos (por ejemplo, la anterior del host, sin el cansancio restaurado) da otro hash. El hash solo depende de `Source` (`Core/Config/EffectiveConfig.cs:11`): los `RallyParams` no entran en él, así que leer los parámetros del director no lo cambia. Eso lo cubre P9 ((f)), que verifica los saques que salen con el interruptor del director apagado.

**Referencia independiente.** La referencia de (a) y (c) se calcula en el test a partir de las entradas del director, con las llamadas de `RallyDirector.cs:268-277` y `:300-331` escritas en el test. **No** usa `ServeDrillBalls` ni `ShotDrillMode` como oráculo. `cfg` es, en (a) (EditMode), la configuración efectiva de los defaults de `DefaultPreset.json`, con el cansancio encendido; en PlayMode, la que se toma justo antes de `Begin` con el cansancio del preset restaurado (ver «El cansancio del arnés»):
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
  - la configuración del cálculo (`BuildServe`) y la del lanzamiento (host) son las de la referencia, con el cansancio del preset restaurado y aplicado (ver «El cansancio del arnés»: las dos comprobaciones, en cada pelota);
  - `controller.Plan.Exists` es `true`, y `Plan.KIn`, `Plan.TStarStep` y `Plan.KOut` son iguales a los del plan fijo de referencia para ese saque;
  - **latencia controlada:** la orden sintética lleva el tiempo del evento igual al tiempo observado del host en el paso de la suelta (sin retraso de entrada), y la suelta se calcula sobre el plan **presentado** (`controller.Plan`): `release = K-in_real − 0,0125 + timing.latencyCompMs/1000`, con `K-in_real` de `ClockMap.TrySimToReal(Plan.KIn)`. Esa suelta da `Valid` + `EarlyGeometry`, no `Failed` `before-k-in`;
  - control del límite: cada saque sale dos veces en la tanda; en su primera aparición se usa la suelta anterior, y en la segunda, `release = K-in_real − 0,0375 + timing.latencyCompMs/1000`, que da `Failed` `before-k-in`: el margen es 25 ms, no más. Cada pelota recibe una sola orden.

  El test no fija `legal.minHeight` ni juega contra un estilo: usa la configuración por defecto y no ajusta la suelta al bote observado.
- **(d) La leyenda.** En una pelota de la tanda, `ReceptionCaptionView.IsShown` está encendida mientras se ve el anillo blanco; en Drive y Volea no se enciende nunca.
- **(e) Una tanda real, desde el selector y en orden.**
  - **Arranque por el selector**, como el helper `Start(id)` de `ZShotDrillMenuTests.cs:467-473`: `flow.OpenDrills()`, toque en `drills-item-serve` y toque en `drills-start`. Se afirma que `drillMode.Active` es `true` y que la barra de tanda está visible con el nombre «Recepción» (eso exige `drillSession` encendida, `FirstRunFlow.cs:693` y `:784`). **No** se llama a `Begin(serve)` directamente en esta prueba: con `Begin` solo, `drillSession` queda apagada y `TickDrillEnd` sale de inmediato (`FirstRunFlow.cs:725`), así que la tarjeta de fin nunca se probaría.
  - **El orden de P4, sin falsos positivos.** En cada lanzamiento (capturado en `Launched`), la posición **y** la velocidad iniciales de la pelota (`app.Host.Current` leído dentro del manejador de `Launched`, que es el estado inicial: `BallSimulationHost.cs:70-71`) son iguales, campo por campo, a las de `ctx.Serve(cuadro, tipo)` de la referencia independiente para el saque esperado en ese lugar de la secuencia `0, 3, 2, 1, 0, 3, 2, 1`, y `rival.x/z` del lanzamiento es `ServePlanner.BoxPosition(ctx, cuadro)`. La posición sola no basta, porque el globo y el rápido del mismo cuadro salen del mismo punto. Precondición discriminante, afirmada antes de la tanda: las velocidades iniciales de los cuatro saques de la referencia son distintas dos a dos. En cada lanzamiento se hacen también las dos comprobaciones de configuración de §4 («El cansancio del arnés»);
  - cada `LaunchId` cuenta una sola vez;
  - con órdenes sintéticas que den `Perfect`, `Valid` y `Failed`, y una pelota sin orden, los conteos son los de `Classify`;
  - el contador va de «Pelota 1 de 8» a «Pelota 8 de 8»;
  - **sin novena pelota:** tras resolverse la octava, `app.Practice.enabled` es `false` (lo apaga `ShotDrillMode.cs:117-118`) y `EndReason` es `finished`. Desde ahí el test **no** llama a `practice.Tick` directamente: avanza con `Cycle(dt)` (ver el comienzo de §4), con dt que sumen al menos `observeMaxSeconds + repeatSeconds` + 0,1 s, y además cede cuadros (`yield return null`) para que corra el `Update` de los componentes encendidos. `LaunchId` no cambia y no se llama a `LaunchServe`;
  - **tarjeta de fin:** con ese mismo `Cycle`, `TickDrillEnd` cumple la observación y `practice.repeatSeconds` (`FirstRunFlow.cs:723-749`); entonces la pantalla es `DrillEnd`, el título es «Recepción», el texto es «8 pelotas jugadas.», las filas son las del resumen (sin «Después del bote») y el récord es el de P7. Sigue sin haber novena pelota.
- **(f) Cortes, rechazo y restauración.**
  - «Salir» a mitad, `rally.StartMatch()` y un `Host.Launch` directo dan `stopped`, `rally` y `foreign-launch`;
  - **cada punto DEV** de §3.3 a mitad de la tanda («Lanzar» con `app.LaunchCurrent()`, «Repetir» con `app.ReplayCurrent()` y «Aplicar y relanzar» con el botón `apply-relaunch` del panel) da `foreign-launch`, y el lanzamiento resultante es la receta de `practice.launch` con `ServeReception` `false` y `ServeReceptionEarlyMs` 0;
  - **rechazo del host**, en la primera pelota (sale de `Begin`) y en un avance (sale de `practice.Tick`, llamado con `isActiveAndEnabled` encendido, dentro de `Assert.Throws`). El test reemplaza `HostLaunch` por un delegado que lanza `ArgumentOutOfRangeException` (lo que lanza el host al validar, `BallSimulationHost.cs:45-55`) **después** de que `LaunchServe` haya puesto los tres valores (paso 2), y lo restaura antes del lanzamiento neutral. Se afirma:
    - la excepción sale; `drillMode.Active` es `false`, `Current` es `null`, `EndReason` es `stopped` y `LaunchOverride` es `null`;
    - el lanzamiento neutral es, en la primera pelota, uno explícito (`app.LaunchCurrent()`) y, en el avance, el automático de la **recuperación** (ver más abajo). Ninguno de los dos hereda **ninguno** de los tres valores, con una aserción propia para cada uno, de modo que olvidar cualquiera de las tres limpiezas haga fallar la prueba por su aserción:
      - **marca de saque:** `controller.ServeReception` es `false` y `ReceptionCaptionView.IsShown` no se enciende. Como `IsShown` se actualiza en `LateUpdate` (`Runtime/Shot/ReceptionCaptionView.cs:24-30`) y estas pruebas no ceden cuadros, el test llama a `ReceptionCaptionView.Tick()` antes de cada lectura de `IsShown`;
      - **margen:** `controller.ServeReceptionEarlyMs` es 0;
      - **cuerpo:** la referencia causal del lanzamiento neutral usa su propio cuerpo fijo. Cuando el plan presentado queda mapeado y `controller.CausalReference` existe (`ShotController.cs:162-165`), para cada paso de la trayectoria `CausalReference.BodyAt(step)` es igual, campo por campo, a `controller.Plan.Body` (el cuerpo fijo de la configuración del lanzamiento; `CausalQuality.cs:173`). Precondición discriminante, afirmada en el test: el recorrido del cuerpo del saque rechazado, tomado de la referencia independiente para ese saque (el `body` del paso 3, movido con `MoveTo` como en `RallyDirector.cs:300-308`, que parte de `ServePlanner.ReceiverPosition(ctx, cuadro)`), evaluado en los pasos de la trayectoria neutral, difiere de `controller.Plan.Body` en al menos uno de ellos; así, un recorrido filtrado daría otro cuerpo y la aserción fallaría;
  - **excepción de `ServeDrillBalls.Build` en el avance:** con la costura `BuildServe` reemplazada por un delegado que lanza `InvalidOperationException` (el tipo de `ServePlanner.cs:67`) a partir de la segunda pelota, la excepción sale de `practice.Tick` (dentro de `Assert.Throws`). Se afirma:
    - `drillMode.Active` es `false`, `EndReason` es `stopped`, `LaunchOverride` es `null` y hay una sola línea `drill-run`, con `stopped` y `played` 1;
    - la **recuperación** (abajo) se cumple: sin lanzamiento antes de `repeatSeconds`, un lanzamiento neutral limpio cumplida la espera, con las mismas tres aserciones del rechazo, y el contador de llamadas del delegado sigue en el valor que tenía justo después de la excepción (`Tick` no reintenta el saque);
    - el mismo delegado en la primera pelota hace salir la excepción de `Begin`, con el mismo estado final;
  - **recuperación tras el fallo de un avance** (hallazgo 1 de la revisión de Codex sobre `bb21005`). Se aplica a los dos fallos en un avance: el rechazo del host y la excepción de `BuildServe`. La tanda arranca por el selector, como en (e), para que `drillSession` esté encendida. El test cuenta los lanzamientos con un manejador propio de `app.Host.Launched` y no cede cuadros desde la excepción hasta el final de la recuperación (comienzo de §4):
    1. *precondición:* `R = app.Tuning.Applied.Get("practice.repeatSeconds")` es al menos 0,5 (el mínimo del catálogo, `ParamCatalog.cs:35`; el preset da 1,5). Se afirma que `practice.isActiveAndEnabled` sigue encendido tras la excepción y se guardan `id0 = app.Host.LaunchId` y el contador de `BuildServe`;
    2. *antes de la espera:* se avanza con `Cycle(0.05)` hasta sumar `R − 0,1` s. Después de **cada** `Cycle`, `app.Host.LaunchId` es `id0`, el manejador no vio ningún lanzamiento y el contador de `BuildServe` no subió. Si `waiting=0` quedara después del gancho, la espera seguiría cumplida y el primer `Cycle` relanzaría: la prueba falla aquí, por aserción;
    3. *cumplida la espera:* un `Cycle(0.2)` más. El manejador vio **exactamente un** lanzamiento y `app.Host.LaunchId` es distinto de `id0`. Ese lanzamiento es obligatorio, no «si lo hay»: es la receta de `practice.launch`, cuyo valor es el previo a la tanda (`recetaPrevia`, guardada antes de empezar; `app.Host.ActiveConfig.Source.GetInt("practice.launch")` es `recetaPrevia`). **Identificación de la pelota que salió** (hallazgo 1 de la revisión sobre `9c584f4`): el índice de `practice.launch` no basta, porque se conserva también durante un saque y una recuperación que repitiera la última pelota del host con los valores pendientes limpios lo pasaría. Por eso el manejador de `Launched` lee `app.Host.Current` (el estado inicial, `BallSimulationHost.cs:70-71`, como en (e)) y el test afirma que su posición **y** su velocidad son iguales, campo por campo, a las de `PracticeLaunchDefinitions.At(cfg, recetaPrevia).Initial`, con `cfg` la configuración de la referencia (§4, «El cansancio del arnés»). Precondición discriminante, afirmada antes de la tanda: esa posición inicial o esa velocidad inicial difieren de las de cada uno de los cuatro saques de la referencia, así que repetir un saque haría fallar la aserción. Cumple además las tres aserciones del rechazo (marca de saque `false` y sin leyenda, con `Tick()` antes de leer `IsShown`; margen 0; y cuerpo fijo propio de la receta, con su precondición discriminante);
    4. *después:* `LaunchOverride` sigue en `null`, el contador de `BuildServe` no subió y hay una sola línea `drill-run`, con `stopped`;
    5. *lo que ve el jugador* (§3.3, «Lo que ve el jugador si falla el lanzamiento»): después de `flow.Refresh()`, en los pasos 1 y 3, `drill-bar-name` dice «Tanda cortada», `drill-bar-count` está oculto y `drill-exit` está visible. `flow.Screen` sigue siendo `None` hasta el final, sin tarjeta de fin (el `Cycle` llama a `TickDrillEnd`);
  - **fallo en la primera pelota de `serve`, visto por el jugador (P10 (a), decidida por SC-Lead, DELEGADA; §3.3, «Al empezar»).** Lo común a las tres tandas está en (k); aquí van los casos propios de `serve`. El test llama a `flow.StartDrill()` dentro de `Assert.Throws`; no usa el toque en `drills-start` ni en `drill-end-repeat`, porque la excepción saldría dentro del despacho de eventos de la interfaz y no está comprobado que llegue a `Assert.Throws`. Dos entradas, cada una con el rechazo del host y con la excepción de `BuildServe` (cuatro casos):
    - **«Empezar»:** por el selector hasta la selección de `serve` (`flow.OpenDrills()` y `flow.SelectDrill` con el índice de `serve`), con la costura reemplazada, y `flow.StartDrill()`;
    - **«Repetir»:** una tanda `serve` terminada hasta la tarjeta de fin (`flow.Screen` es `DrillEnd`, como en (e)); luego se reemplaza la costura y se llama a `flow.StartDrill()`.

    En los cuatro casos se afirma, después de `flow.Refresh()`:
    - la excepción sale (`Assert.Throws`, con el tipo que lanza el delegado);
    - `flow.Screen` es `Drills`, `app.Clock.Paused` es `true`, `drillMode.Active` es `false` y `drillMode.Current` es `null`;
    - `drills-error` está visible con su texto de hoy, la barra de tanda está oculta, y `drills-start` y `drills-back` están visibles y habilitados;
    - `LaunchOverride` es `null`, y los tres valores pendientes del controlador quedaron en su valor neutro (`ServeReception` `false`, `ServeReceptionEarlyMs` 0 y sin recorrido del cuerpo; se comprueban con un lanzamiento explícito, como en el rechazo);
    - la tanda fallida dejó una sola línea `drill-run` propia, con `stopped` (en «Repetir», además de la línea `finished` de la tanda anterior);
    - **«Volver» funciona:** un toque en `drills-back` deja `flow.Screen` en `Menu`;
    - **y se puede reintentar:** en un caso de cada entrada, con la costura restaurada, `flow.StartDrill()` empieza `serve` (`drillMode.Active` es `true`, `drills-error` oculto), como `Empezar_RejectedStaysOnTheChooser`;
  - **comprobación de que las aserciones de fuga detectan cada fuga** (experimento, no regresión): en la implementación, una vez por cada limpieza del paso 4.1 de §3.3, se quita solo esa línea y se corre solo la prueba de rechazo; tiene que fallar **por la aserción de ese valor**. Las tres corridas se registran en la evidencia `fugas/` (ver «RED») con el nombre de la aserción que falló; esos cambios no se commitean;
  - en todos los casos, una sola línea `drill-run` con `drill="serve"`;
  - después de cada corte, `LaunchOverride` es `null`, `practice.launch` sigue en el valor previo y «Práctica (dev)» relanza su receta;
  - **transición a práctica neutral:** tras una tanda `serve` terminada y tras una cortada, `rally.StartMode()` y su lanzamiento dan `ServeReceptionEarlyMs` 0, `ServeReception` `false`, y la suelta de K-in − 12,5 ms da `Failed` `before-k-in`, como `ZServeReceptionMarginTests.cs:92-98`;
  - **transición a partido:** tras una tanda `serve` terminada, `rally.StartMatch()` da margen 0 en el saque propio y 25 en el del rival (mismas aserciones que `ZServeReceptionMarginTests.cs:42-51`, en un test nuevo). El test existente sigue en verde sin editar;
  - **P9:** `rally.SetNewServe(false)` solo programa el cambio (`pendingNewServe`, `RallyDirector.cs:188-196`); se aplica al empezar un punto (`RallyDirector.cs:250`). Por eso la prueba:
    1. llama a `rally.SetNewServe(false)` y empieza un punto (`rally.StartMatch()`) para que el cambio se aplique;
    2. vuelve a la práctica con `rally.StopMode()` y afirma `rally.Params.ServeKindOn == 0` **antes** de iniciar `serve` (el cambio sigue aplicado en el director);
    3. afirma, como precondición discriminante, que con esos parámetros del director `new RallyContext(cfg, rally.Params, fábrica).Serve(cuadro, tipo)` da, en cada cuadro, una velocidad inicial distinta de la del saque tipado de la referencia (el saque automático de `RallyContext.cs:107`);
    4. inicia `serve` y afirma que los 8 lanzamientos son los saques tipados de la referencia con `new RallyParams()`, en el orden de P4, con posición **y** velocidad iniciales y las dos comprobaciones de configuración, como en (e).

    Así, una tanda que leyera por error los parámetros activos del director daría el saque automático y fallaría en el paso 4.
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
- **(k) Fallo al empezar en las tres tandas: nadie queda atascado (P10 (a), decidida por SC-Lead, DELEGADA; sus tres condiciones).** Tests nuevos en `Tests/PlayMode/ZDrillStartFailureTests.cs`, sobre `ZFirstRunFixture`, con `app.DevTools = false` (perfil prod) en todos los casos y, además, en dev en un caso por tanda:
  - **condición 1, RED en Drive, Volea y Recepción:** para cada tanda (`drive`, `volley`, `serve`) y cada entrada («Empezar» desde el selector; «Repetir» desde la tarjeta de fin de una tanda de la misma clase terminada sin swing), se provoca el fallo de la primera pelota: en `drive` y `volley`, reemplazando `LaunchPractice` por un delegado que lanza `ArgumentOutOfRangeException` (lo que lanza el host al validar, `BallSimulationHost.cs:45-55`); en `serve`, reemplazando `HostLaunch` igual (los casos de `BuildServe` están en (f)). El test llama a `flow.StartDrill()` dentro de `Assert.Throws` y, después de `flow.Refresh()`, afirma: `flow.Screen` es `Drills`; `app.Clock.Paused` es `true`; `drillMode.Active` es `false` y `Current` es `null`; `drills-error` visible con su texto de hoy (`ErrorText` de `ZShotDrillMenuTests`); barra de tanda oculta; `drills-start` y `drills-back` visibles y habilitados; y la tanda fallida dejó una sola línea `drill-run` propia, con `stopped`;
  - **condición 3, nadie atascado en prod:** en cada caso, el invariante de §3.3 («Nadie queda atascado en prod») se afirma tal cual: o la barra de tanda y `drill-exit` están visibles y habilitados, o `flow.Screen` es `Drills` con `drills-back` visible y habilitado; nunca `Screen` `None` sin barra. Y la salida funciona: un toque en `drills-back` deja `flow.Screen` en `Menu` con `menu-drill` habilitado, y desde ahí un toque en `menu-drill` vuelve a abrir el selector. Además, en una tanda por entrada, con el delegado restaurado, `flow.StartDrill()` empieza la tanda (`drillMode.Active` es `true`, `drills-error` oculto);
  - **condición 2, el camino normal de Drive y Volea no cambia:** se comprueba con los tests actuales de Drive y Volea (`ZShotDrillMenuTests`, `ZShotDrillSummaryTests`, `ZShotDrillMenuLayoutTests`, `ZShotDrillSummaryLayoutTests`, `ZDrillRecordsTests`, `ZDrillRecordsLayoutTests` y `ShotDrillTests`) en verde **sin editarlos**, salvo las líneas exactas de P6, y con (g). La rama de `false` (`Empezar_RejectedStaysOnTheChooser` y `End_Buttons` con `repeat-rejected`) sigue en verde sin editar.
- **(j) Nada más cambia.**
  - el diff solo toca los archivos de §6;
  - EditMode existente en verde: los hashes de `RallyParams`, defaults y SimulationKey son los vigentes en AGENTS §5 del `main` de partida, que ya incluye P1b (§1, «Base de la implementación»), y esta PR no los cambia. Sobre `5dfdbef` eran `RallyParams` `249979628e7c`, defaults `207da8f2c636` y SimulationKey `166a96e319c7`; el de `RallyParams` cambia con P1b y no se usa como esperado;
  - los tests existentes en verde sin editar, salvo las líneas exactas de P6;
  - `Refresh` sigue sin asignar memoria: guardas `ZShotDrillMenuTests` y `ZShotDrillSummaryTests`.

### RED

*Ronda 6 (hallazgos 9, parcial, y 10 de la revisión de Codex sobre `7ea2c58`).* El RED va en **dos etapas, en este orden**: RED-1 acredita el catálogo y los criterios nuevos con un esqueleto; RED-2 acredita P10 con todo lo demás ya implementado y **sin** el `catch` de `StartDrill`. Un fallo por ausencia de `serve` en el catálogo acredita el criterio de catálogo, no P10. No cambia el diseño, ni P1–P10, ni los criterios: solo el orden y el contenido de la evidencia RED.

**Orden de los commits de la implementación:**
1. **RED-1** (primer commit): los tests nuevos, las líneas aprobadas en P6 y el esqueleto de abajo.
2. **Implementación sin el `catch` de P10** (uno o más commits): todo §3 y §6 salvo el `try`/`catch` de `StartDrill`. Desde RED-1 no se edita ningún test, salvo para corregir uno que haya fallado de una forma que invalida el RED (en RED-1 o en RED-2, según las reglas de abajo), sin cambiar lo que afirma. Su último commit es el head de **RED-2**.
3. **Evidencia de RED-2**: un commit solo de `docs/validation/` con el README y los XML de RED-2, que citan el SHA del head de RED-2.
4. **Verde de P10**: un commit que **solo** agrega el `try`/`catch` de `StartDrill` (§3.3, «Al empezar») en `Runtime/Menu/FirstRunFlow.cs`. Así el diff entre RED-2 y el verde de P10 es exactamente el `catch`.

**Nombres de las pruebas de P10.** Son de P10 todos los tests de `ZDrillStartFailureTests` ((k)) y los cuatro casos de (f) «fallo en la primera pelota de `serve`, visto por el jugador», que en `ZServeDrillTests` se nombran con el prefijo `StartFailure_`. El filtro `StartFailure` (Unity aplica `-testFilter` como expresión regular sobre el nombre completo) los selecciona a todos y a nada más: `ZDrillStartFailureTests` contiene `StartFailure` en el nombre de la clase, y ningún test existente lo contiene (se verifica en el XML: el número de casos es el esperado). En cada uno de esos tests, en este orden:
1. `var ex = Assert.Throws<T>(() => flow.StartDrill())`, con `T` el tipo que lanza el delegado;
2. inmediatamente, `Debug.Log($"[P10] throws-ok {ex.GetType().Name} drill={id} entry={start|repeat} profile={prod|dev}")`. La línea queda en el `<output>` de ese caso del XML (el XML de PlayMode de Unity guarda ahí los `Debug.Log` de cada test, como `docs/validation/evidence/2026-12-07-repeticion-pr6/red/playmode-results.xml`);
3. `flow.Refresh()`;
4. la **primera** aserción es `Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills), "P10 screen")`; las demás aserciones de (f) y (k) van después.

Todo lo anterior al paso 1 (llegar al selector con la tanda elegida, o terminar una tanda hasta `DrillEnd`, y reemplazar la costura) son precondiciones afirmadas, que tienen que pasar antes de `StartDrill`.

#### RED-1: catálogo y criterios nuevos, con esqueleto

El primer commit trae los tests nuevos, las líneas aprobadas en P6 y un esqueleto que compila y **no lanza excepciones** en el camino de los tests:
- `ServeDrillBall` existe; `ServeDrillBalls.Build` devuelve `default(ServeDrillBall)` para cualquier índice (sin validar ni lanzar);
- `ShotDrill` tiene `Kind` y el constructor con `Kind`, pero no valida los índices de `Serve` contra la tabla;
- `serve` no está en el catálogo;
- `PracticeMode.LaunchOverride` existe y nadie lo pone; `ShotDrillMode.HostLaunch` existe y apunta a `app.Host.Launch`; `ShotDrillMode.BuildServe` existe y apunta a `ServeDrillBalls.Build`;
- `ShotDrillMode.LaunchPractice` existe, apunta a `app.LaunchCurrent` y `Begin` ya la usa en el lugar de la llamada de hoy (es inerte: el camino normal de Drive y Volea es el mismo, y las guardas lo comprueban desde el RED);
- `StartDrill` **sin** el `try`/`catch` de P10, igual que en `main`.

Reglas para que cada test falle **por aserción**:
- los tests buscan `serve` con `FirstOrDefault`/`SingleOrDefault` y afirman primero `Is.Not.Null` (como `ShotDrillTests.cs:64-65`); nunca `Single` ni `First` sobre el catálogo;
- (a) compara la estructura vacía del esqueleto con la referencia: falla en la primera comparación, no en una excepción;
- los casos de excepción esperada usan `Assert.Throws`, que falla por aserción si el esqueleto no lanza;
- los PlayMode que arrancan con `Begin(serve)` afirman `Is.True` sobre su resultado antes de seguir; los que arrancan por el selector afirman `drillMode.Active` después del toque en «Empezar». Los casos de fallo al empezar afirman la excepción con `Assert.Throws`.

Corridas de RED-1, cada una con más de cero tests y 0 errores CS, y todas tienen que fallar **por aserción**: `./scripts/test.sh editmode ServeDrill`, `./scripts/test.sh editmode ShotDrill`, `./scripts/test.sh playmode ServeDrill`, `./scripts/test.sh playmode StartFailure`, `./scripts/test.sh playmode ShotDrill` y `./scripts/test.sh playmode DrillRecords` (*ronda 7, hallazgo 10 de Codex sobre `844ea18`:* las dos últimas, como en RED-2, guardan el XML de los fallos por aserción de los cuatro métodos de PlayMode de P6 antes de implementar). En `playmode ShotDrill` y `playmode DrillRecords` fallan exactamente los métodos de P6 que cada filtro selecciona (`Chooser_ListsTheCatalog_AndVolverComesBack` en la primera; `RecordsScreen_ShowsTheDrillRow`, `RecordsScreen_ShowsARecordSetByARun` y `RecordsScreen_FitsWithAndWithoutDrillRecords` en la segunda); los demás tests de esas corridas son guardas de RED-1 (abajo) y tienen que pasar. El XML de RED se revisa: si algún test falla con una excepción no esperada en vez de una aserción, el RED no vale y se corrige el test antes de implementar.

Lo que acredita RED-1 en las pruebas de P10: en `drive` y `volley`, ya debe verse la firma de RED-2 (abajo). En `serve`, los casos fallan en la precondición `Is.Not.Null` del catálogo: eso acredita el catálogo, **no** P10, y el README lo dice así.

**Guardas verdes de RED-1** (pasan desde el inicio y se declaran como **guarda**): (g), (j) y la condición 2 de (k) (los tests actuales de Drive y Volea), **excepto** los tests que contienen las líneas de P6. Esas líneas ya esperan el tercer elemento, así que en RED-1 están **en rojo, por la aserción de la línea de P6**, y quedan **fuera** de la lista de guardas. Son exactamente estos cinco métodos (todos sus casos, en dev y prod y en los cuatro teléfonos cuando el test los recorre):
- `ShotDrillTests.CatalogUsesOnlyTheApprovedRecipesInOrder` (`Tests/EditMode/Shot/ShotDrillTests.cs:18`);
- `ZShotDrillMenuTests.Chooser_ListsTheCatalog_AndVolverComesBack` (`:96` y `:100`);
- `ZDrillRecordsTests.RecordsScreen_ShowsTheDrillRow` (`:239`, `:241` y `:243`);
- `ZDrillRecordsTests.RecordsScreen_ShowsARecordSetByARun` (`:253`);
- `ZDrillRecordsLayoutTests.RecordsScreen_FitsWithAndWithoutDrillRecords` (`:64`).

El README de RED-1 los lista como «rojo esperado de P6» con la línea donde falló cada uno, que tiene que ser una de las de P6. Pasan a verde en RED-2 (abajo). Si alguno falla en otra línea, o pasa en RED-1, se para.

*Regla de traza de `AssertRow` (ronda 7, hallazgo 10 de Codex sobre `844ea18`).* `RecordsScreen_ShowsTheDrillRow` y `RecordsScreen_ShowsARecordSetByARun` comparan el texto en el helper `AssertRow`, así que la aserción que falla no está en la línea de P6 sino en el helper. Para esos dos métodos, el README y el XML de `red/red1/playmode-DrillRecords-results.xml` tienen que identificar **las dos** líneas: la aserción del helper, `Assert.That(value.text, Is.EqualTo(expected))` en `ZDrillRecordsTests.cs:263`, y, en la misma traza, la llamada autorizada de P6 que la invocó: `:239` en `RecordsScreen_ShowsTheDrillRow` (la primera llamada con el texto nuevo; `:237` sigue esperando «—» y pasa) y `:253` en `RecordsScreen_ShowsARecordSetByARun`. Si la traza apunta a otra aserción del helper (`:258`, `:260` u otra) o a otra llamada, el rojo no es el de P6: se para.

#### RED-2: P10, con todo lo demás implementado y sin el `catch`

Sobre el head de RED-2, `serve` ya es seleccionable en el catálogo, una tanda `serve` puede terminar hasta la tarjeta de fin (y por eso «Repetir» se puede preparar), y el rechazo inyectado es alcanzable por las tres costuras: `HostLaunch` y `BuildServe` en Recepción, `LaunchPractice` en Drive y Volea. Solo falta el `try`/`catch` de `StartDrill`.

Corrida que acredita P10: **`./scripts/test.sh playmode StartFailure`**. Tiene que fallar, con más de cero tests y 0 errores CS, y fallan **exactamente** las pruebas de P10:
- (k), en `drive`, `volley` y `serve`, con «Empezar» y con «Repetir», en prod, y el caso dev de cada tanda;
- (f), los cuatro casos de `serve` (`StartFailure_*`: rechazo del host y excepción de `BuildServe`, con «Empezar» y con «Repetir»).

En **cada** uno de esos casos, el XML tiene que mostrar las dos cosas:
- **`Assert.Throws` pasó:** el `<output>` del caso contiene la línea `[P10] throws-ok <tipo>` del paso 2, con el tipo que lanza el delegado (`ArgumentOutOfRangeException` o `InvalidOperationException`), y el `drill`, la `entry` y el `profile` del caso;
- **la aserción que falla es `Screen == Drills`:** el `<failure>` tiene el mensaje «P10 screen» con «Expected: Drills» y «But was: None», y su traza apunta a la línea de esa aserción en el test.

Si algún caso de P10 falla de otra forma (otra aserción, `NotImplementedException`, una excepción no esperada, la ausencia de `serve` en el catálogo o una precondición), o si pasa, RED-2 no vale: se para y se registra, sin implementar el `catch`. Si un test necesita corrección, se corrige y RED-2 se repite sobre el head nuevo.

Además, sobre el mismo head de RED-2, para mostrar que «el resto ya está presente»:
- `./scripts/test.sh playmode ServeDrill`: fallan solo los `StartFailure_*` de `ZServeDrillTests`, con la misma firma; todo lo demás, en verde;
- `./scripts/test.sh editmode ServeDrill` y `./scripts/test.sh editmode ShotDrill`: en verde, incluido `CatalogUsesOnlyTheApprovedRecipesInOrder` (P6);
- `./scripts/test.sh playmode ShotDrill` y `./scripts/test.sh playmode DrillRecords`: en verde, incluidos los cuatro métodos de PlayMode de P6 y la rama de `false` de (k), condición 2.

Si cualquier otro test falla en RED-2, es un defecto: se registra y se para.

Después del commit del `catch` (paso 4 del orden), `./scripts/test.sh playmode StartFailure` tiene que dar todo en verde; eso, y las puertas de §5, cierran P10.

#### Evidencia

Va en `docs/validation/evidence/2026-12-08-recepcion-del-saque/red/` y lleva solo `README.md` y XML, **nunca `.log`**:
- `red/README.md`: un único README para las dos etapas, con el SHA de cada una, cada corrida (modo y filtro), su `RESULT:` y, por cada test que falló, el nombre, el mensaje y la línea; en RED-2, además, la línea `[P10] throws-ok` de cada caso de P10;
- `red/red1/` y `red/red2/`: un XML por corrida, llamado `<modo>-<filtro>-results.xml` (por ejemplo `red/red2/playmode-StartFailure-results.xml`). `scripts/test.sh` escribe siempre `Logs/<modo>-results.xml`, así que se copia justo después de cada corrida, antes de la siguiente.

Solo después de RED-1 se implementa, y solo después de RED-2 se agrega el `catch`.

La comprobación de fugas de (f) (una corrida por cada limpieza quitada, con la implementación ya hecha) va aparte, en `docs/validation/evidence/2026-12-08-recepcion-del-saque/fugas/`, también solo con `README.md` y XML. Es un experimento separado de la regresión (AGENTS §3): los cambios temporales no se commitean y, al terminar, el árbol vuelve al head que se prueba.

## 5. Puertas, Mac e iPhone

**En el Mac del PO**, todos los criterios de §4: (a) a (i), (j) y **(k)** (el fallo al empezar en las tres tandas, P10; `ZDrillStartFailureTests` y los `StartFailure_*` de `ZServeDrillTests`, que corren dentro de la puerta completa de PlayMode), con las puertas oficiales, un Unity a la vez y el lock:

| Puerta | Qué tiene que dar |
|---|---|
| `./scripts/test.sh editmode` | todo en verde |
| `./scripts/test.sh playmode` | todo en verde en el Mac del PO, incluido (k) |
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
  4. ¿El globo se siente más fácil que el rápido? ¿Ayuda que vengan mezclados, sin dos saques iguales seguidos (P4)?
  5. Después de una o dos tandas, juega un partido: ¿la recepción del saque del rival se siente distinta?

## 6. Archivos que tocará la implementación

- Nuevos: `Core/Shot/ServeDrillBalls.cs` y tests `Tests/EditMode/Shot/ServeDrillBallsTests.cs`, `Tests/PlayMode/ZServeDrillTests.cs`, `Tests/PlayMode/ZServeDrillLayoutTests.cs` y `Tests/PlayMode/ZDrillStartFailureTests.cs` (fallo al empezar en Drive, Volea y Recepción, (k)) (+ `.meta`).
- `Core/Shot/ShotDrills.cs`: `Kind`, el constructor con `Kind` y la tanda `serve`.
- `Runtime/Shot/ShotDrillMode.cs`: el camino `Serve` (`LaunchServe`, la marca `launchingServe`, la limpieza ante cualquier excepción del lanzamiento y las costuras `HostLaunch` y `BuildServe`), y la costura `LaunchPractice` en la llamada de `Begin` para `Practice`, con el mismo valor por defecto que la llamada de hoy (P10, condición 1).
- `Runtime/Shot/PracticeMode.cs`: solo `LaunchOverride` y su consulta en el avance automático de `Tick`.
- `Core/Shot/ShotDrillSummary.cs`: solo si hace falta para que `serve` no muestre `afterbounce`; hoy ya no lo muestra, porque solo `volley` lo hace.
- `Runtime/Menu/FirstRunFlow.cs`: el texto del detalle de `serve`; en `Refresh`, la condición de tanda cortada, que pasa a valer también con `stopped` (§3.3, «Lo que ve el jugador si falla el lanzamiento»); y el `try`/`catch` de `StartDrill` alrededor de `drillMode.Begin` (P10 (a), decidida por SC-Lead, DELEGADA; §3.3, «Al empezar»), que cambia levemente Drive y Volea solo cuando `Begin` lanza una excepción; su camino normal no cambia. Sin texto nuevo: se reutiliza `drills-error`.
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

Todas quedaron decididas por SC-Lead el 8 dic a las 11:20, con la delegación de Rafael de las 11:02 («Hoy puedes tomar decisiones por mi»). Son **DELEGADAS a SC-Lead**, no un sí literal del PO. Las opciones y recomendaciones se conservan como se escribieron en la ronda 1, salvo la lista de líneas de P6, que se corrigió con las líneas exactas (hallazgo 5 de Codex de la ronda 1), y la descripción del orden de P4, que la ronda 3 precisa sin cambiar el orden (hallazgo 6 de Codex de la ronda 2).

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
- **Decisión: EXCEPCIÓN de SC-Lead, opción (D), que no estaba entre las propuestas. DELEGADA a SC-Lead (8 dic 11:20).** 8 pelotas, 2 de cada saque, en un orden fijo y determinista, sin dos saques iguales seguidos: **derecha globo, izquierda rápido, derecha rápido, izquierda globo**, y esa secuencia se repite una vez. En índices de §3.1: `0, 3, 2, 1, 0, 3, 2, 1`.
  - *Precisión de la ronda 3 (hallazgo 6 de Codex; el orden no cambia):* la ronda 2 resumía este orden como «2 de cada tipo, en un orden fijo que alterna cuadro y tipo». Es impreciso: cada uno de los cuatro saques sale 2 veces (4 globos y 4 rápidos), y el cuadro alterna en cada pelota, pero el tipo sigue globo, rápido, rápido, globo, con dos rápidos seguidos y dos globos seguidos (de cuadros distintos). Lo que vale es la lista y la secuencia de índices de arriba (§3.2). El registro del 8 dic 11:20 (`docs/reviews/2026-11-18-po-approvals.md`) conserva el resumen tal como se transmitió; esta ronda no lo edita.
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

**P10 (nueva en la ronda 5). ¿Qué ve el jugador si falla la primera pelota de una tanda?**
- *Hechos* (hallazgo 9 de Codex sobre `9c584f4`): si `Begin` lanza una excepción, `StartDrill` ya cerró el selector y el jugador queda en la cancha sin barra, sin «Salir» y sin aviso; en prod no tiene cómo volver al menú. Pasa con «Empezar» y con «Repetir», en cualquier tanda.
- (a) `StartDrill`, compartido, vuelve al selector con el aviso existente `drills-error` y «Volver» disponible, igual que cuando `Begin` devuelve `false`, y relanza la excepción (§3.3, «Al empezar»). Cambia levemente Drive y Volea, solo en ese caso de fallo; no cambia lo que afirma ningún test existente.
- **Recomendación de SC-PM: (a).** Usa una salida que ya existe y un texto que ya existe.
- **Decisión: (a), arreglada en el `StartDrill` compartido. DELEGADA a SC-Lead (8 dic ~11:57).** SC-PM la recibió hacia las 11:57 (hora de Chile); SC-Lead la retransmitió con la referencia «Rafael 8 dic 11:40». Es una decisión de SC-Lead con la delegación de Rafael de las 11:02, no un sí literal del PO. Registro: `docs/reviews/2026-11-18-po-approvals.md`, entrada del 8 dic ~11:57. Condiciones:
  1. un RED para ese caso de fallo en **Drive, Volea y Recepción**, con tests nuevos ((k) y RED);
  2. el camino normal de Drive y Volea no cambia: se comprueba con sus tests actuales en verde y **sin editarlos**, fuera de las líneas de P6 ((k));
  3. nadie puede quedar atascado en prod: criterio explícito y verificable (§3.3, «Nadie queda atascado en prod», y (k)).
- **Alcance:** cambia levemente Drive y Volea, solo en ese caso de fallo. No agrega texto de juego.

**P9 (nueva en la ronda 2). ¿Qué saques usa la tanda si en el partido DEV está apagado «Saque nuevo»?**
- *Hechos:* con «Saque nuevo» apagado, el director juega el saque automático de antes, uno por cuadro, sin tipo (`RallyContext.cs:107`, `:114`). El interruptor es DEV (`RallyDirector.SetNewServe`) y viene encendido por defecto (`RallyParams.cs:38`).
- (i) La tanda siempre usa el saque nuevo: los cuatro saques tipados, con `new RallyParams()`, sin leer el interruptor del director.
- (ii) La tanda sigue al interruptor: con «Saque nuevo» apagado lanza el saque automático, y entonces solo hay dos saques distintos (uno por cuadro) para 8 pelotas.
- **Recomendación: (i).** Es lo que juega cualquier jugador, porque el interruptor solo existe en DEV y viene encendido. La tanda queda determinista y con los cuatro saques que nombra su detalle, y no depende de estado del director (la misma fuente única que VL1). Con (ii), el detalle «globo y rápido» sería falso en DEV y el récord no sería comparable entre sesiones. Si algún día se apaga «Saque nuevo» por defecto, se revisa la tanda.
- **Decisión: (i), la tanda siempre usa el saque nuevo. DELEGADA a SC-Lead (8 dic 11:20).** La prueba (f) lo verifica con el interruptor apagado.

## 10. Aprobación

**P1–P9 decididas el 8 dic 2026 a las 11:20 por SC-Lead, DELEGADAS; P10, el 8 dic hacia las 11:57, también DELEGADA** (delegación de Rafael, 8 dic 11:02, literal según el brief: «Hoy puedes tomar decisiones por mi»). Registro: `docs/reviews/2026-11-18-po-approvals.md`, entrada del 8 dic 11:20.

| Pregunta | Decisión |
|---|---|
| P1 | (i) saque real lanzado como pelota de práctica, figura quieta |
| P2 | (i) solo el bote; la volea sobre el saque queda para una v2 |
| P3 | (i) margen de 25 ms por el setter existente |
| P4 | **excepción (D)**: derecha globo, izquierda rápido, derecha rápido, izquierda globo, dos veces (índices `0, 3, 2, 1, 0, 3, 2, 1`) |
| P5 | (i) «Recepción»; (ii) «Saque» solo si no cabe en el SE |
| P6 | (i) solo las líneas exactas de §9 |
| P7 | (i) mayor número de «Perfecto» |
| P8 | (i) rival quieto en el cuadro |
| P9 | (i) la tanda siempre usa el saque nuevo |
| P10 | (a) si falla la primera pelota, `StartDrill` vuelve al selector con `drills-error` y «Volver»; con RED en las tres tandas, el camino normal de Drive y Volea sin cambios y nadie atascado en prod (**DELEGADA a SC-Lead, 8 dic ~11:57**) |

P10 se decidió aparte, el 8 dic hacia las 11:57, con la misma delegación (§9). Estas decisiones no aceptan ninguna etapa ni autorizan la fusión o la instalación: eso sigue AGENTS §2 y §8. La ronda 6 (§4, «RED», §5 y la adenda P1b de §1, «Base de la implementación») no cambia ninguna decisión de P1–P10. La ronda 7 (§4, «RED-1»: corridas `playmode ShotDrill` y `playmode DrillRecords`, y regla de traza de `AssertRow`) tampoco. La revisión de Codex de la ronda 7 dio «APROBADO CON OBSERVACIONES» y la opción (a) de P10 quedó DELEGADA a SC-Lead. **La implementación está en esta PR (#170); la fusión queda pendiente del sí delegado de SC-Lead.** Las puertas finales (EditMode y PlayMode completos, check-release y AutoQA si aplica) las corre SC-PM sobre el head final.
