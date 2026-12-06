# «Entrena tu golpe»: tandas de práctica desde el menú

1 dic 2026. Base `main` `1f321da` (merge de #132). Plan tanda 2, §A (SC-Lead). Aprobación de arranque de Rafael, 1 dic 9:58 (hora de Chile): «Sí, arranquen «Entrena tu golpe» con Codex como modo del menú». Implementa Codex. Roles, fusión e instalación según AGENTS §2, §7 y §8. Esta spec no cambia reglas, umbrales ni criterios. Es la spec del modo completo, con el recorte del **PR 1**: tandas armadas con los lanzamientos que ya existen y su conteo.

Reglas fijas del encargo (no se reabren): no se cambian Judge, ventanas de timing ni umbrales, y el modo **solo muestra el veredicto que el juego ya da**; textos de jugador en español neutro con «tú»; cada PR de implementación lleva `./scripts/autoqa.sh mvp`; no se tocan N2, `RallyParams`, presets, hashes, `DefaultPreset.json`, SimulationKey ni tests existentes.

Todas las citas son `archivo:línea` sobre `1f321da`. Rutas cortas: `PracticeLaunchDefinitions.cs` = `Assets/SquashClash/Core/Shot/PracticeLaunchDefinitions.cs`; `PracticeMode.cs` = `Assets/SquashClash/Runtime/Shot/PracticeMode.cs`; `ShotController.cs` = `Assets/SquashClash/Runtime/Shot/ShotController.cs`; `ShotNoteView.cs` = `Assets/SquashClash/Runtime/Shot/ShotNoteView.cs`; `ContactContract.cs` = `Assets/SquashClash/Core/Shot/ContactContract.cs`; `FirstRunFlow.cs` = `Assets/SquashClash/Runtime/Menu/FirstRunFlow.cs`; `AppBootstrap.cs` = `Assets/SquashClash/Runtime/App/AppBootstrap.cs`; `RallyDirector.cs` = `Assets/SquashClash/Runtime/Rally/RallyDirector.cs`; `DefaultPreset.json` = `Assets/SquashClash/Runtime/Resources/DefaultPreset.json`.

## 1. Contexto y problema

El riesgo más viejo del juego es el timing humano, y el golpe es lo que más tiene que sentirse bien en el iPhone. Hoy el jugador solo puede entrenarlo jugando un partido: no hay una forma de repetir el mismo tipo de pelota varias veces y ver cómo le fue. La cancha de práctica existe, pero es una herramienta DEV.

### 1.1 Lo que ya existe

**Lanzamientos congelados** (`PracticeLaunchDefinitions.cs`). `practice.launch` elige la receta: SL1–SL6 son los índices 0–5 y VL1 es el 6 (`:19-21`). Cada receta fija la pelota inicial y el cuerpo del jugador (`BodyFrame`). Todas apuntan al frontis.

| Índice | Id | Sale de (x; y; z) | Frontis (alto) | Vel. horiz. | Cuerpo (x; z) | Lectura |
|---|---|---|---|---|---|---|
| 0 | SL1 | (mid−0,6; 1,2; 7) | 2,2 m | 15 m/s | (mid; 5,5) | desde la T, pelota de un lado (`:40`) |
| 1 | SL2 | (mid+0,6; 1,2; 7) | 2,2 m | 15 m/s | (mid; 5,5) | desde la T, del otro lado (`:41`) |
| 2 | SL3 | (0,35; 1,3; 7) | 1,5 m | 18 m/s | (1,3; 8,3) | fondo, pegada a la pared x=0 (`:42`) |
| 3 | SL4 | (W−0,35; 1,3; 7) | 1,5 m | 18 m/s | (W−1,3; 8,3) | fondo, pegada a la pared x=W (`:43`) |
| 4 | SL5 | (mid−0,6; 1; 3) | 0,7 m | 6 m/s | (mid; 1,6) | corta, adelante (`:44`) |
| 5 | SL6 | (mid+0,6; 1; 3) | 0,7 m | 6 m/s | (mid; 1,6) | corta, adelante, del otro lado (`:45`) |
| 6 | VL1 | (mid−0,6; 1,2; 5) | 4,2 m | 15 m/s | (mid−1,2; 8,25) | alta, ofrece **volea** (`:23-29`, `Volley=true`) |

`mid = W/2`; `W = 6,40` (AX-1). Ninguna receta es un saque: ninguna sale del cuadro de saque ni usa `ServePlanner`.

**El ciclo de práctica** (`PracticeMode.cs`). Fases `Reception → Resolved → Observing → Waiting` (`:9`).
- `TryLaunchCurrent` lee `practice.launch`, y si cambió de receta mueve `human.x`/`human.z` al cuerpo de la receta con `Tuning.Set` (`:29-44`, `:34-40`). VL1 además pasa el planificador de volea v1 (`:42`, `:46-54`).
- `Tick` cierra la recepción sin orden con `controller.CloseReception()` (`:59`), observa la salida hasta `practice.observeMaxSeconds` (`:62-67`) y relanza solo con `app.LaunchCurrent()` tras `practice.repeatSeconds`, si el reloj no está en pausa y la app tiene foco (`:69-71`).
- Defaults: `practice.enabled` 1, `practice.launch` 0, `practice.repeatSeconds` 1,5, `practice.observeMaxSeconds` 4, `timing.showNotes` 1 (`DefaultPreset.json:471-489`). Las cinco son `ApplyClass.Immediate` (`ParamCatalog.cs:32-36`); `Tuning.Set` no guarda nada en disco (`TuningState.cs:20-36`; los presets solo se guardan a mano, `DevPanel/PresetsSection.cs:45`).

**Un registro por lanzamiento.** `ShotController.ShotResolved` (`ShotController.cs:115`) sale una vez por recepción:
- con orden: `Finish` (`:397-403`), tras la decisión del contrato (`:283`) o el fallo de aplicación;
- sin orden: `CloseReception` (`:411-420`), con `NoOrder` si había plan o `Unreachable` si no;
- las órdenes descartadas (`Discard`, `:439-440`) no lo disparan, y `AttemptConsumed` impide un segundo intento.

**El veredicto que el juego ya da.** `enum ShotResult { Perfect, Valid, Failed, NoOrder, Unreachable, SystemFault, AttemptConsumed, NotEvaluable }` y `enum FailKind { None, Air, Late }` (`ContactContract.cs:7-8`). Con los defaults (`timing.validLimit` 0, `timing.earlyPolicy` 0, `timing.assistMs` 40; `DefaultPreset.json:423-437`; T3 pure, AGENTS §7):
- `Perfect`: dentro de ±40 ms de T* y no temprano geométrico (`ContactContract.cs:99`, `:125`);
- `Valid`: contacto legal fuera de ±A (`:125`);
- `Failed` + `Air`: suelta antes de K_in (`:86`), o fuera de V por delante si V está activo (`:98`);
- `Failed` + `Late`: suelta después de K_out (`:88`, `:92`), o fuera de V por detrás (`:98`).

**El texto que el jugador ya ve, por golpe** (`ShotNoteView.cs:33-35`), bajo la cancha, también en práctica (`ShotController.cs:399`, `:419`; visible con `timing.showNotes`, `:463`):

| `Result` / `Fail` | Texto | Tono |
|---|---|---|
| `Perfect` | «Perfecto» | perfect |
| `Valid`, `DeltaMs < 0` | «Adelantado» | valid |
| `Valid`, `DeltaMs ≥ 0` | «Atrasado» | valid |
| `Failed`, `Air` | «¡Temprano!» | failed |
| `Failed`, `Late` | «¡Tarde!» | failed |
| `Unreachable` | «No llega» | info |
| `NoOrder` | «Sin golpe» | info |
| `NotEvaluable` | «No evaluable» | info |
| otro (`SystemFault`) | «Fallo del sistema» | info |

El tutorial los nombra «Perfecto», «Válido» y «Fallido» (`FirstRunFlow.cs:265-267`). **«Válido» no aparece nunca por golpe**: el juego dice «Adelantado» o «Atrasado». Ver **P6**.

**La entrada DEV.** «Práctica (dev)» (`FirstRunFlow.cs:121`) llama a `ClosePractice()` (`:500-504`), que solo cierra el menú, quita la pausa y deja la cancha de práctica. En prod no se muestra (`:520`). **Queda igual** en todo este modo hasta un PR propio.

**Partido y práctica.** `RallyDirector.StartMode`/`StartMatch` apagan el componente `PracticeMode` (`RallyDirector.cs:142`, `:150`) y `StopMode` lo vuelve a encender y relanza (`:163-168`). Un lanzamiento que el director no pidió corta el modo (`:364-368`). El autopiloto («Demo») solo juega dentro de un rally (`RallyDirector.cs:337`, `:453`); en práctica no hay autopiloto.

### 1.2 Dos diferencias con el partido que la spec no corrige

- **Margen del saque.** En partido, el golpe del humano al recibir el saque del rival tiene 25 ms de margen temprano (`RallyParams.HumanServeEarlyMs`, #106), que solo pasa el director (`RallyDirector.cs:324` → `ShotController.cs:28-30`, `:134`). En práctica el margen es 0. Una tanda de «recepción del saque» con recetas de práctica daría otro veredicto que el partido para la misma suelta. Ver **P2**.
- **Volea v1 frente a v2.** En práctica, VL1 usa la volea v1: la oportunidad se elige por el momento de la suelta (`PracticeMode.cs:42`, `ShotController.cs:45-47`). En partido rige la v2: la volea se elige con un toque mientras se ve el anillo ámbar (`ShotController.cs:49-53`, `:276-278`). Ver **P7**.

### 1.3 `PracticeTask` no es este modo

`PracticeTask` (`Runtime/Shot/PracticeTask.cs`) es una tarea de observación provisional de First Shot (bandas de frontis, bote y potencia; `:12-28`), probada en `Tests/PlayMode/PracticeTaskTests.cs`. Sin `Select`, no hace nada (`:65`). Este modo no la usa ni la cambia.

## 2. Alcance y fuera de alcance

**El modo completo** (todos los PR): desde el menú, el jugador elige una tanda corta; la cancha le lanza N pelotas de un tipo, una tras otra; por cada golpe ve el veredicto que el juego ya da; al final, un resumen de la tanda.

**PR 1 (esta spec lo cierra):**
- Un catálogo de tandas en Core, armadas **solo** con índices existentes de `practice.launch` (0–6).
- La clasificación de cada registro en las categorías del veredicto existente, función pura en Core, igual 1 a 1 a `ShotNoteView.Show`.
- El conteo de una tanda en curso: pelotas jugadas, restantes, siguiente lanzamiento, totales por categoría, terminada.
- Un componente Runtime que corre una tanda sobre el ciclo de `PracticeMode`, sin UI: elige el lanzamiento de cada pelota, cuenta una vez por lanzamiento, no relanza después de la última y se corta ante un partido o un lanzamiento ajeno.
- Tests nuevos en EditMode y PlayMode.

**Fuera del PR 1** (van en los PR de §10):
- Entrada en el menú y pantalla de tanda (PR 2).
- Veredicto visible propio de la tanda, contador en pantalla, resumen y una métrica aditiva (PR 3).
- Récord por tanda (PR 4, opcional).
- Tanda «Recepción del saque» con saque real (PR 5; **P2**).
- Reemplazar o rediseñar «Práctica (dev)»: queda igual; PR propio posterior.

**Prohibido en todos los PR de este modo:** cambiar `ContactContract`, `OpportunityContract`, las ventanas, `timing.*`, el gesto o el reloj; agregar o cambiar recetas de `PracticeLaunchDefinitions` (en el PR 1); N2, `RallyParams`, presets, `DefaultPreset.json`, `ParamCatalog`, SimulationKey y los hashes de AGENTS §5; editar tests existentes; `scripts/*.sh` y `scripts/device.env`.

## 3. Diseño

### 3.1 Tandas del PR 1 (recomendación; decide SC-Lead en P1)

| Id | Nombre (provisional, P1) | Lanzamientos, en orden | Pelotas |
|---|---|---|---|
| `drive` | «Drive» | SL1, SL1, SL2, SL2, SL3, SL3, SL4, SL4, SL5, SL5, SL6, SL6 → `0,0,1,1,2,2,3,3,4,4,5,5` | 12 |
| `volley` | «Volea» | VL1 × 8 → `6,6,6,6,6,6,6,6` | 8 |

- **Orden fijo**, sin azar: el mismo cada vez, comparable entre sesiones y determinista en tests (**P3**).
- **Dos seguidas por receta**, como los bloques de la sesión 4.5 (`docs/validation/2026-11-16-first-shot-4-5-session-sheet.md:94`): el cuerpo se mueve cada dos pelotas, no en cada una.
- **Duración estimada, sin medir:** recepción ~1–2 s + observación ≤ 4 s + espera 1,5 s ≈ 5–7 s por pelota; 12 pelotas ≈ 1–1,5 min. Es una tanda corta.
- «Recepción del saque» **no** se arma en el PR 1 (**P2**).

### 3.2 Qué se reutiliza y qué es nuevo

**Se reutiliza tal cual:** las recetas y `PracticeLaunchDefinitions.At`; el ciclo de `PracticeMode` (relanzamiento, cierre de recepción, observación, espera); `ShotController` y su registro; `ShotNoteView` (sigue mostrando su palabra por golpe, como hoy en práctica); la pausa del reloj.

**Nuevo en Core** (`Assets/SquashClash/Core/Shot/ShotDrills.cs`, puro, sin Unity salvo tipos ya usados en Core):
- `ShotDrill { string Id; string Name; IReadOnlyList<int> Launches }` y `ShotDrills.All` (el catálogo de §3.1). Cada índice cumple `0 ≤ i ≤ PracticeLaunchDefinitions.VolleyIndex`.
- `enum ShotDrillVerdict { Perfect, ValidEarly, ValidLate, Early, Late, NoSwing, AfterBounce, Other }` y `ShotDrillVerdict Classify(ShotRecord r, bool afterBounce)`, con la misma regla que `ShotNoteView.Show` (`:33-34`) más la categoría propia `AfterBounce` (P8). `afterBounce` sale de `LastOpportunity` (`ShotController.cs:279-280`) o del dato equivalente que ya existe; no se agrega ningún campo al contrato:

  | Registro | Categoría | Texto que el juego ya muestra |
  |---|---|---|
  | `Perfect` | `Perfect` | «Perfecto» |
  | `Valid`, `DeltaMs < 0` | `ValidEarly` | «Adelantado» |
  | `Valid`, `DeltaMs ≥ 0` | `ValidLate` | «Atrasado» |
  | `Failed`, `Fail == "Air"` | `Early` | «¡Temprano!» |
  | `Failed`, otro `Fail` | `Late` | «¡Tarde!» |
  | `NoOrder` | `NoSwing` | «Sin golpe» |
  | `Unreachable`, `NotEvaluable`, `SystemFault`, cualquier otro | `Other` | «No llega» / «No evaluable» / «Fallo del sistema» |
  | `Perfect` o `Valid` con `afterBounce = true` (P8) | `AfterBounce` | la palabra de hoy sin cambios («Perfecto», «Adelantado» o «Atrasado»); la categoría solo ordena el conteo |

  Con `afterBounce = false` rigen las filas anteriores sin cambio. `Failed`, `NoOrder` y `Other` conservan su categoría aunque `afterBounce` sea `true`: «después del bote» solo reubica los golpes que el juez dio por buenos (`Perfect`/`Valid`), para que no sumen como volea.

  `ShotNoteView` no se toca ni se refactoriza para compartir la regla: se duplica en Core y un test la ata al texto (criterio b).
- `ShotDrillRun`: estado de una tanda en curso. `Drill`, `Played`, `Remaining`, `NextLaunch` (−1 al terminar), `Count(ShotDrillVerdict)`, `Finished`, y `bool Record(ShotDrillVerdict v)` que avanza una pelota y devuelve `false` (sin cambiar nada) si la tanda ya terminó.

**Nuevo en Runtime** (`Assets/SquashClash/Runtime/Shot/ShotDrillMode.cs`, `MonoBehaviour`, sin UI):
- `Initialize(AppBootstrap app, ShotController controller, PracticeMode practice, RallyDirector rally)`; se suscribe a `app.Host.Launched`, `controller.ShotResolved` y `rally.ModeChanged`.
- `bool Begin(ShotDrill drill)`: rechaza (`false`) si `rally.Active`, si `practice.enabled` (parámetro) está apagado o si el backend no es P2-Analytic. Si acepta: guarda el `practice.launch` previo, pone `practice.launch = Launches[0]` con `Tuning.Set` y llama a `app.LaunchCurrent()`. No toca `Clock.Paused` (eso es del PR 2, como `ClosePractice`).
- En cada `Launched` con tanda activa: si `practice.launch` del lanzamiento es el esperado, anota el `LaunchId` como pelota de la tanda; si no, **corta** la tanda (`foreign-launch`).
- En cada `ShotResolved` cuyo `LaunchId` es la pelota anotada y aún no contada: `Record(Classify(r))`, una sola vez por `LaunchId`. Si quedan pelotas, pone `practice.launch = NextLaunch` para que el relanzamiento normal de `PracticeMode` (`:69-71`) la use.
- Tras la última pelota: apaga el componente `PracticeMode` (como hace el director, `RallyDirector.cs:142`) para que no relance. Lo vuelve a encender `Stop()`, salvo que haya un rally activo (entonces es del director).
- `Stop()`: corta la tanda (`stopped`) o cierra una terminada; restaura el `practice.launch` previo (**P5**) y reenciende `PracticeMode` si lo apagó él.
- `rally.ModeChanged(true)` con tanda activa: corta la tanda (`rally`) sin tocar `PracticeMode` (lo maneja el director).
- Expone `Current` (`ShotDrillRun` o `null`), `Active` y `EndReason` (`""`, `finished`, `stopped`, `rally`, `foreign-launch`) para los tests y el PR 2.
- **Inerte sin tanda:** sin `Begin`, no escribe tuning, no lanza, no apaga nada y no tiene `Update`. Es la condición para que la práctica DEV y AutoQA (que carga `Main` real) sigan bit a bit iguales.
- **Nada se persiste en el PR 1:** ni métricas nuevas, ni `PlayerPrefs`, ni presets. Una tanda cortada se pierde. Las líneas `launch` y `shot` de cada pelota se siguen escribiendo como hoy en práctica.

**Cableado:** `AppBootstrap.cs` agrega el componente justo después de crear el `RallyDirector` (`:291-292`) y un accesor como `Practice`/`Rally` (`:58-59`).

**Efecto conocido, no nuevo:** cambiar de receta mueve `human.x`/`human.z` en memoria (`PracticeMode.cs:37-38`), y el hash efectivo de cada lanzamiento depende del recorrido (`2026-11-16-first-shot-4-5-session-sheet.md:60`). Pasa igual con «Práctica (dev)». No afecta los hashes de AGENTS §5, que salen de los defaults.

## 4. Criterios de aceptación

### PR 1 (tandas y conteo): (a)–(g)

- **(a) Catálogo.** EditMode:
  - `ShotDrills.All` contiene exactamente las tandas que decida P1 (recomendación: `drive` = `0,0,1,1,2,2,3,3,4,4,5,5` y `volley` = `6` × 8), con ids únicos y esas secuencias literales;
  - cada índice está en `0…PracticeLaunchDefinitions.VolleyIndex` y `PracticeLaunchDefinitions.At(defaults, i)` devuelve la receta con el id esperado (SL1…SL6, VL1);
  - `PracticeLaunchDefinitions.cs` no aparece en el diff del PR.
- **(b) Clasificación = texto del juego.** EditMode, con `ShotRecord` sintéticos:
  - un caso por fila de la tabla de §3.2, incluidos `Valid` con `DeltaMs` −0,1 / 0 / +0,1 y `Failed` con `Air` y `Late`;
  - un caso por cada valor de `Enum.GetValues(typeof(ShotResult))`: todos caen en una categoría definida;
  - para cada caso, la categoría coincide con el texto que da la regla de `ShotNoteView.cs:33-34` (la tabla de §3.2 se escribe en el test como dato literal, sin instanciar la vista).
- **(c) Conteo.** EditMode, con `ShotDrillRun` y las tandas del catálogo:
  - tras k `Record`: `Played = k`, `Remaining = N − k`, `NextLaunch = Launches[k]` (−1 en k = N) y la suma de `Count` por categoría (incluida `AfterBounce`) = k;
  - `Finished` solo en k = N; un `Record` después devuelve `false` y no cambia nada;
  - **después del bote (P8), en la tanda «Volea»:** un golpe después del bote (`Classify(r, afterBounce: true)` con `r` `Perfect` o `Valid`) cuenta para N (`Played` +1, `Remaining` −1), incrementa `Count(AfterBounce)` y **no** incrementa `Count(Perfect)`, `Count(ValidEarly)` ni `Count(ValidLate)`, aunque el juez hubiera dado `Perfect` o `Valid`; un golpe de volea (antes del bote, `afterBounce: false`) se sigue clasificando como hasta ahora (`Perfect`, `ValidEarly`, `ValidLate`, …). Un test EditMode lo cubre con registros sintéticos.
- **(d) Una tanda real, en orden y una vez por pelota.** PlayMode, `Main` real (como `ShotFeedbackTests.cs:49-50`, `ZVolleyTests.cs:35`):
  - `Begin(drive)`: el `practice.launch` de cada lanzamiento sigue la secuencia de la tanda, en orden;
  - con órdenes sintéticas (`controller.Enqueue` + `ProcessPending`) que den al menos `Perfect`, `Valid` y `Failed`, y una pelota sin orden que cierre `NoOrder`, cada `LaunchId` cuenta exactamente una vez y su categoría es `Classify` del `LastRecord` de ese lanzamiento;
  - tras la pelota N, avanzando `PracticeMode.Tick` más de `practice.observeMaxSeconds + practice.repeatSeconds`, `app.Host.LaunchId` no cambia y `EndReason = "finished"`;
  - lo mismo con `volley` en al menos dos pelotas (VL1).
- **(e) Cortes.** PlayMode, a mitad de una tanda:
  - `rally.StartMatch()` → `EndReason = "rally"`, no se cuenta nada más y `PracticeMode.enabled` queda como lo deja el director; al salir del partido la práctica relanza como hoy;
  - un lanzamiento ajeno (`practice.launch` cambiado a mano + `app.LaunchCurrent()`) → `EndReason = "foreign-launch"`;
  - `Stop()` → `EndReason = "stopped"`, `practice.launch` vuelve al valor previo a `Begin` (si P5 se aprueba así) y `PracticeMode.enabled` vuelve a `true`;
  - `Begin` con `rally.Active` devuelve `false` y no lanza.
- **(f) Nada más cambia.**
  - El diff del PR solo toca los archivos de §8;
  - sin `Begin`, el componente no escribe tuning ni lanza: en PlayMode, la secuencia de `LaunchId` y `practice.launch` de la práctica DEV es la misma que sin tanda;
  - los tests existentes pasan sin editarse, incluidos `ZRallyDirectorTests`, `ShotFeedbackTests`, `ZVolleyTests` y `PracticeTaskTests`;
  - `RallyParams`, defaults, SimulationKey y los hashes de AGENTS §5 sin cambios (EditMode existente en verde);
  - AutoQA mvp PASS 18/0/0/0 + canario, nivel 1 (§5).
- **(g) Prod igual.** `scripts/check-release.sh` OK; en prod no hay entrada nueva y «Práctica (dev)» sigue oculta (`FirstRunFlow.cs` fuera del diff).

### PR siguientes (se detallan en su propia spec o adenda; aquí solo el compromiso)

- **PR 2 (menú y pantalla):** entrada «Entrena tu golpe» en el menú, visible en dev y prod; elegir tanda, empezar y salir (salir llama a `Stop()` y vuelve al menú); «Práctica (dev)» sin cambios.
- **PR 3 (veredicto y resumen):** contador de pelota en pantalla; la palabra por golpe sigue siendo la de `ShotNoteView` (P6); tarjeta de resumen con los totales de `ShotDrillRun`; una línea aditiva en `UserMetrics` por tanda terminada o cortada, sin tocar las existentes (como `point-end`).
- **PR 4 (opcional):** récord por tanda (por ejemplo, más «Perfecto») en «Récords».
- **PR 5:** tanda «Recepción del saque» con el saque real y su margen (P2).

## 5. ¿Aplica AutoQA?

**Sí, en todos los PR de implementación, por regla fija del encargo:** `./scripts/autoqa.sh mvp` completo (suite `v` por defecto, `scripts/autoqa.sh:7`): 18 PASS (seis escenarios × tres) + canario con FAIL esperado, nivel 1. Sin escenarios nuevos ni cambios al catálogo.

**Por AGENTS §3 solo, el PR 1 no lo exigiría:** no toca timing, gesto ni contrato de contacto (`ContactContract`, `OpportunityContract`, `ShotController`, ClockMap/SimClock quedan fuera del diff). Igual aporta, por dos razones concretas:
- el driver de AutoQA carga `Main` real y relanza por el mismo camino que la tanda (`Tuning.Set("practice.launch", …)` + `LaunchCurrent()`, `Tests/AutoQA/DeterministicDriver.cs:33`), y desactiva `PracticeMode`, `ShotController`, el host y `AppBootstrap`, **pero no** un componente nuevo (`:35`). AutoQA en verde demuestra que el componente inerte no cambia la práctica;
- los seis escenarios cubren justo las categorías que cuenta la tanda: `Perfect` (PERFECT-EARLY10/LATE10, SL5), `Valid` temprano (VALID-EARLY, SL1), `Failed` tarde (FAILED-LATE, SL1), sin golpe (NOPULL, SL1) y rechazo (REJECTED, SL1) (`docs/autoqa/README.md:16`, `Scenarios/mvp.json`).

Como la tanda «Volea» usa VL1, se recomienda correr además la suite existente `--suite volley` (VL1, `Scenarios/volley.json`) en el PR 1 y el PR 3. Es una suite que ya existe, no un escenario nuevo.

El PR 5 (saque) toca la entrada del contrato (margen del saque en práctica, zona de Codex en AGENTS §4) y lleva AutoQA por las dos reglas.

## 6. Qué se prueba sin iPhone y qué con iPhone

**Sin iPhone.** Gates oficiales en el Mac del PO, un Unity a la vez (AGENTS §3):

| Gate | Qué cubre en el PR 1 |
|---|---|
| `./scripts/test.sh editmode` | (a), (b), (c) y los hashes de (f). |
| `./scripts/test.sh playmode` | (d), (e) y la parte inerte de (f); los existentes en verde sin editar. |
| `./scripts/autoqa.sh mvp` | (f): 18 PASS + canario, nivel 1. Recomendado: `--suite volley`. |
| `./scripts/check-release.sh` | (g): dev y prod compilan. |

**El RED se demuestra antes de implementar** (lección de #131). Primer commit del PR 1: los tests nuevos y un esqueleto que compila con valores neutros (`ShotDrills.All` vacío, `Classify` devuelve `Other`, `Record` no avanza, `Begin` devuelve `false`). Se corren `./scripts/test.sh editmode ShotDrill` y `./scripts/test.sh playmode ShotDrill`; tienen que fallar **por aserción**, con 0 errores CS y más de cero tests. El XML y el log se guardan en `Logs/evidence/red-entrena-golpe-<sha>/` (ignorado), y el PR cita el SHA, el número de tests y el número de fallos. Solo después se implementa (GREEN). Los tests de guarda de (f), que protegen lo existente, pasan desde el inicio y se declaran como guarda, no como RED.

**Con iPhone.** El PR 1 no tiene nada visible: no necesita instalación. Se espera a la build que traiga el PR 2 o el PR 3, en una ventana coordinada (AGENTS §8). Allí, como observación de producto y no como gate: si el golpe se siente bien en tanda, si la duración por pelota es cómoda y si se entiende la palabra del veredicto.

## 7. Reglas de AGENTS que aplican

- **§2:** un incremento = una rama/worktree y una PR; commits pequeños. Implementa Codex; si implementara Claude, con Sonnet, y su revisión se declara no independiente y la cruzada la hace Codex. Ante un defecto o sorpresa, registrar y detenerse. Fusión con head exacto, segundo padre = head aprobado, `--match-head-commit`, worktrees retirados sin `--force`; autonomía de fusión con revisión aprobada y puertas en verde.
- **§3:** no modificar spec, escenarios, umbrales ni criterios para pasar; una sola autoridad de la pelota (la tanda solo elige `practice.launch` y llama a `LaunchCurrent`); `DefaultPreset.json` única fuente de defaults; TDD con RED por aserción (§6); no declarar éxito con cero tests, XML viejo ni errores CS; gate oficial de PlayMode en el Mac del PO; AutoQA (§5); un solo Unity; código y commits en inglés, documentación en español; sin abstracciones fuera de la necesidad; no versionar `scripts/device.env`, logs ni builds.
- **§4:** timing, contrato de contacto y reloj son de Codex; física P2, solver, M2-4, `DefaultPreset.json` y SimulationKey solo con autorización del PO. El PR 1 no toca ninguno. Si la implementación necesitara tocarlos, se para y se pregunta.
- **§5:** defaults `207da8f2c636`, SimulationKey `166a96e319c7`, `RallyParams` `249979628e7c` y anclas AutoQA (SL5 T3 `d09119d6321b`, V `28e63d17dfbf`, SL5 V `8ec4deffc6c1`, VL1 `24531a50618a`) sin cambios, declarados en el informe.
- **§7:** nada del PR 1 es exclusivo del PO. No se cambian umbrales ni criterios.
- **§8:** sin ventana coordinada con Rafael no hay build ni instalación.

## 8. Archivos que se tocarán en el PR 1 (fase de implementación)

- Nuevo: `Assets/SquashClash/Core/Shot/ShotDrills.cs` (+ `.meta`): `ShotDrill`, `ShotDrills.All`, `ShotDrillVerdict`, `Classify`, `ShotDrillRun`.
- Nuevo: `Assets/SquashClash/Runtime/Shot/ShotDrillMode.cs` (+ `.meta`).
- `Assets/SquashClash/Runtime/App/AppBootstrap.cs`: crear e inicializar el componente después del `RallyDirector` (`:291-292`) y un accesor (`:58-59`). Solo se agregan líneas.
- Nuevos: `Assets/SquashClash/Tests/EditMode/Shot/ShotDrillTests.cs` y `Assets/SquashClash/Tests/PlayMode/ZShotDrillModeTests.cs` (+ `.meta`).

No se tocan `PracticeMode.cs`, `PracticeTask.cs`, `PracticeLaunchDefinitions.cs`, `ShotController.cs`, `ShotNoteView.cs`, `ContactContract.cs`, `OpportunityContract.cs`, `RallyDirector.cs`, `FirstRunFlow.cs`, `ParamCatalog.cs`, `DefaultPreset.json`, presets, `scripts/*` ni ningún test existente.

## 9. Preguntas abiertas para SC-Lead

**P1. ¿Cuántas tandas, cuántas pelotas y con qué nombre?**
- *Opciones:*
  - (A) Dos tandas: «Drive», 12 pelotas (SL1–SL6, dos seguidas cada una), y «Volea», 8 pelotas (VL1).
  - (B) Cuatro tandas por zona, 8 pelotas cada una: «Desde la T» (SL1/SL2), «Desde el fondo» (SL3/SL4), «Adelante» (SL5/SL6) y «Volea» (VL1).
  - (C) Como (A), con una tercera tanda «Recepción del saque» hecha con SL3/SL4.
- *Recomendación:* **(A)**. Es el menor número de opciones para el jugador que cubre todas las recetas que existen; 12 y 8 pelotas dan tandas de ~1 min; (B) se puede armar después sin tocar código de Runtime, solo el catálogo. (C) no, por P2. Los nombres son provisionales y se fijan en el PR 2.

**P2. «Recepción del saque»: ¿se arma ahora con lanzamientos existentes?**
- *Hechos:* ninguna receta es un saque (§1.1) y en práctica el margen de 25 ms del saque es 0 (§1.2). SL3/SL4 dejan el cuerpo en el cuarto trasero, donde se recibe el saque desde #124, pero la pelota es un golpe al frontis a 1,5 m, no un saque.
- *Opciones:* (i) dejarla para el PR 5, con el saque real del rival (`ServePlanner`) y el mismo margen que en partido; (ii) rotular SL3/SL4 como «Recepción del saque» ya en el PR 1.
- *Recomendación:* **(i)**. Con (ii), el modo mostraría para la misma suelta un veredicto distinto al del partido, y el nombre prometería una pelota que no es. El PR 5 toca la entrada del contrato (zona de Codex) y lleva AutoQA.

**P3. ¿Orden fijo o al azar?**
- *Recomendación:* **fijo**, dos seguidas por receta. Es comparable entre sesiones (útil para un récord en el PR 4), determinista en tests y no mueve el cuerpo en cada pelota. Un orden al azar se puede evaluar después con datos de la métrica del PR 3.

**P4. ¿Qué cuenta como pelota? ¿Se repite una pelota «Sin golpe» o «Fallo del sistema»?**
- *Recomendación:* **cada lanzamiento de la tanda cuenta una vez, sea cual sea el resultado, y nada se repite.** «Sin golpe» (`NoSwing`) es parte del entrenamiento; `Other` (`Unreachable`, `NotEvaluable`, `SystemFault`) va aparte en el conteo para que el PR 3 lo muestre sin mezclarlo con el timing. El total de la tanda queda fijo y el resumen es comparable. Si `Other` aparece seguido en el iPhone, se revisa como defecto, no repitiendo pelotas.

**P5. Salir a medias, partido, Demo y pausa.**
- *Hechos:* el autopiloto («Demo») solo juega en rally (`RallyDirector.cs:337`, `:453`), así que en tanda no juega nunca; empezar un partido apaga la práctica (`:142`, `:150`).
- *Recomendación:*
  - salir a medias (`Stop()`), empezar un partido o un lanzamiento ajeno **cortan** la tanda; en el PR 1 no se guarda nada; en el PR 3 la métrica la registra como cortada, con las pelotas jugadas;
  - la pausa del reloj **suspende** la tanda: `PracticeMode` no relanza en pausa (`PracticeMode.cs:69`) y la tanda sigue al reanudar;
  - al terminar o cortar, `practice.launch` vuelve al valor previo, para que «Práctica (dev)» quede como estaba. Si un DEV movió `human.x`/`human.z` a mano antes, la receta del siguiente lanzamiento los reposiciona, igual que hoy al cambiar de receta.

**P6. Textos del veredicto.**
- *Hechos:* por golpe el juego ya dice «Perfecto», «Adelantado», «Atrasado», «¡Temprano!», «¡Tarde!», «Sin golpe», «No llega», «No evaluable» y «Fallo del sistema» (`ShotNoteView.cs:33-34`). «Válido» solo aparece en el tutorial (`FirstRunFlow.cs:266`). «Temprano» y «tarde» del plan son `Failed`, no `Valid`.
- *Opciones:* (i) por golpe, la palabra de hoy sin cambios; en el resumen, «Perfecto», «Válido» (con «Adelantado» y «Atrasado» debajo), «¡Temprano!», «¡Tarde!» y «Sin golpe»; (ii) en tanda, cambiar la palabra por golpe de «Adelantado»/«Atrasado» a «Válido».
- *Recomendación:* **(i)**. El modo solo muestra lo que el juego ya da; (ii) cambia un texto existente y quita la pista de hacia dónde se fue el golpe, que es justo lo que se entrena. La clasificación del PR 1 separa `ValidEarly` y `ValidLate`, así que sirve para las dos opciones. Se decide en el PR 3.

**P7. Volea: ¿v1 de práctica o v2 de partido?**
- *Hechos:* VL1 en práctica usa la v1 (la oportunidad se elige por el momento de la suelta) y el partido la v2 (toque durante el anillo ámbar) (§1.2).
- *Opciones:* (i) usar VL1 tal cual; (ii) pasar la tanda a v2, lo que exige cablear `SetNextVolleyCommit` en práctica (`ShotController.cs:51`), zona de gesto y contrato.
- *Recomendación:* **(i) en el PR 1**, sin tocar gesto ni contrato. Si en el iPhone la tanda «Volea» se siente distinta a la volea del partido, (ii) va como PR propio de Codex con AutoQA `--suite volley`.

**P8. ¿La tanda cuenta en la tanda «Volea» un golpe después del bote?**
- *Hechos:* en VL1, si la suelta cae en el tramo del bote, el golpe se juega tras el bote (`ShotController.cs:279-280`, `LastOpportunity`).
- *Recomendación original:* **sí, cuenta como pelota con su veredicto**, igual que P4; la separación «de volea» y «tras el bote» quedaba para el PR 3.
- **Resuelto (SC-Lead, 1 dic, con cambio; ver §11):** «En squash, volea es antes del bote». Un golpe después del bote cuenta como pelota jugada para N, pero no como volea: va en su propia categoría `AfterBounce` («después del bote») y no suma a Perfecto ni a Válido de la volea. Entra al PR 1 en §3.2 y en el criterio (c).

## 10. División en PR

El modo no cabe en un PR: mezcla Core puro, cableado, UI y métricas, y cada parte tiene su gate. Cada PR deja el juego jugable y con «Práctica (dev)» igual.

| PR | Contenido | Toca UI | AutoQA | Necesita iPhone |
|---|---|---|---|---|
| **1** | Catálogo de tandas, clasificación, conteo y componente sin UI (esta spec, (a)–(g)) | no | `mvp` (+ `volley` recomendado) | no |
| **2** | Entrada «Entrena tu golpe» en el menú (dev y prod), pantalla para elegir tanda, empezar y salir | sí (`/frontend-design`) | `mvp` | sí, en ventana |
| **3** | Contador y veredicto visibles durante la tanda, resumen final, línea aditiva en `UserMetrics` | sí | `mvp` (+ `volley`) | sí |
| **4** (opcional) | Récord por tanda en «Récords» | sí | `mvp` | sí |
| **5** | «Recepción del saque» con saque real y margen de 25 ms (P2) | mínimo | `mvp` + `volley`, obligatorio por contrato | sí |
| posterior | Reemplazar o retirar «Práctica (dev)» | sí | `mvp` | sí |

Razones del orden: el PR 1 fija el contrato de datos (catálogo, categorías y conteo) que usan el 2 y el 3, y se prueba entero sin pantalla. El 2 antes del 3 permite probar en el iPhone la tanda con la palabra por golpe que ya existe, antes de agregar resumen y métrica. El 5 va aparte porque es el único que entra en la zona de Codex del contrato.

## 11. Aprobación

**Aprobado** el 1 dic 2026, 10:14 (hora de Chile), por SC-Lead, con la delegación de Rafael del t222u y su sí de las 9:58: la spec `2901a12`, con estos puntos.

- Criterios **(a)–(g)** aprobados. AutoQA `mvp` **y** `--suite volley` en el PR 1: ya no es solo recomendado, queda exigido.
- **P1 (A):** «Drive», 12 pelotas (SL1–SL6 ×2), y «Volea», 8 pelotas (VL1).
- **P2 (i):** «Recepción del saque» va en el PR 5, con saque real.
- **P3, P4 y P5:** sí, según la recomendación de la spec.
- **P6 (i)** y **P7 (i).**
- **P8, con cambio de SC-Lead** (no es la recomendación original): «En squash, volea es antes del bote». Un golpe después del bote cuenta como pelota jugada para N, pero no como volea: va en su propia categoría, «después del bote» (`AfterBounce`), y no suma a Perfecto ni a Válido de la volea. Se agregó al criterio (c) con un test EditMode y a §3.2; (a), (b), (d), (e), (f) y (g) no cambian, ni umbrales, Judge ni ventanas.
- **P8, precisión de SC-Lead del 1 dic 2026 a las 10:18 (hora de Chile).** «AfterBounce solo reubica Perfect y Valid; Failed, NoOrder y Other conservan su categoría (un fallo sigue siendo fallo)»

Esta aprobación no acepta la etapa ni autoriza fusión o instalación (AGENTS §2, §7 y §8). No lanza la implementación.
