# Línea `point-end` en las métricas de uso

1 dic 2026. Base `main` `54ffd7e` (merge de #129). Ítem 3 del plan del 1 dic. Solo métricas: una línea aditiva por punto cerrado. Roles, fusión e instalación según AGENTS §2, §7 y §8. Esta spec no cambia reglas, umbrales ni criterios.

Decisiones ya tomadas por SC-Lead (no se reabren): el bote se clasifica en **dos bandas** (largo/corto), no en tres, y la métrica **no se muestra en pantalla**.

Todas las citas son `archivo:línea` sobre `54ffd7e`. Rutas cortas: `UserMetrics.cs` = `Assets/SquashClash/Core/Diagnostics/UserMetrics.cs`; `MetricsLog.cs` = `Assets/SquashClash/Core/Diagnostics/MetricsLog.cs`; `AppBootstrap.cs` = `Assets/SquashClash/Runtime/App/AppBootstrap.cs`; `RallyDirector.cs` = `Assets/SquashClash/Runtime/Rally/RallyDirector.cs`; `PointRules.cs` = `Assets/SquashClash/Core/Rally/PointRules.cs`.

## 1. Contexto y problema

Hoy no se puede saber, por partido, **cómo termina cada punto**: quién pegó el último golpe, si ese golpe botó largo o corto, y si el punto fue un golpe ganador, un error, una tabla o una pelota a la que no se llegó. Esa información existe en el juego en el momento en que se cierra el punto, pero no queda escrita con el `matchId` del partido.

### 1.1 `UserMetrics` y su línea `match-end`

**Escritor.** `UserMetrics` es observación de producto: «Its real-time durations never drive the simulation or the gesture» (`UserMetrics.cs:5-6`). Recibe un `Action<string,string> write` y un reloj (`:15`, `:19-20`). Cada evento se emite como `write(kind, JsonUtility.ToJson(value))` (`:21`).

**Dónde se escribe.** `AppBootstrap` crea el `MetricsLog` y el `UserMetrics` al arrancar (`AppBootstrap.cs:222-223`). Su escritor `WriteUserEvent` (`:353-359`) llama a `MetricsLog.Write(kind, cfg, presetName, presetFileHash, pending, seed, metricsValid, dropped, payload)`. `MetricsLog` agrega una línea JSONL por evento al archivo `metrics/metrics-<UTC>-<guid>.jsonl` de la sesión (`MetricsLog.cs:30`, `:47-51`). Cada línea es un `Record` con `ts, kind, phase, build, presetName, presetFileHash, effectiveHash, payload, installId, pending, seed, metricsValid, droppedSinceRestart` (`MetricsLog.cs:10-14`). El `payload` va escapado como texto, así que cada evento ocupa una sola línea física (`MetricsLog.cs:50`). Los errores de E/S se tragan y quedan en `LastError` (`MetricsLog.cs:53`).

**Esquema de `match-start` / `match-end`.** Los dos usan `MatchLine {matchId, difficulty, hand, result, humanPoints, rivalPoints, durationSeconds, abandoned}` (`UserMetrics.cs:11`, armada en `:53`).

**Cómo se identifica un partido.**
- `BeginMatch` cierra como abandonado un partido que siguiera abierto, abre uno nuevo y le da `matchId=Guid.NewGuid().ToString("D")` (`UserMetrics.cs:47-51`, `:49`).
- Lo llama `OnUserRallyStarted` solo cuando `rally.Match` es un objeto nuevo (`AppBootstrap.cs:360-364`). Una revancha crea un `MatchScore` nuevo (`RallyDirector.cs:239`), así que tiene otro `matchId`.
- `UpdateMatchScore` solo actúa con un partido abierto (`UserMetrics.cs:52`).
- `EndMatch` escribe `match-end` una sola vez y cierra el partido (`UserMetrics.cs:54-58`). La llaman:
  - el fin normal, desde `OnUserPointEnded` cuando `Match.Finished` (`AppBootstrap.cs:365-370`);
  - el abandono, desde `OnUserModeChanged(false)` (`AppBootstrap.cs:371-375`), que dispara `StopMode` (`RallyDirector.cs:163-166`);
  - el cierre de sesión (`UserMetrics.cs:37`, `AppBootstrap.cs:378`).
- Precedente de líneas aditivas con `matchId`: `hint` y `serve-choice` (`UserMetrics.cs:60-62`), agregadas sin cambiar las líneas de antes (test `UserMetricsHintTests.cs:44-50`).

**Línea vecina que ya existe, `rally-point`** (no es de `UserMetrics`). `RallyDirector.WriteMetrics` escribe en cada punto `winner, cause, reception, shots, humanPoints, rivalPoints, server, box, serveType, style, level, causal…` (`RallyDirector.cs:637-646`). **No lleva `matchId`, ni autor del último golpe, ni dónde botó.** Se escribe justo antes de `PointEnded` (`RallyDirector.cs:609-610`), también fuera de partido. Esta spec no la toca.

### 1.2 Los eventos de fin de punto que ya existen

**El evento.** `RallyDirector.PointEnded` (`Action<PointResult>`, `RallyDirector.cs:112`) se dispara una vez al final de `EndPoint` (`:595-611`, `:610`). `EndPoint` pasa la fase a `PointOver` o `MatchOver` (`:597`, `:603`), y en `PointOver` no se vuelve a llamar (`Tick`, `:391-394`).

**El resultado.** `PointResult {Winner, Cause, Shots, Reception, TinTouched}` (`RallyDirector.cs:14-22`). `Reception` solo viene con `DoubleBounce` (`:604`).

**Las causas del motor** (`PointRules.cs:9`): `enum PointEndCause { None, DoubleBounce, Tin, Out, NotUp, LaunchFault, ServiceFault }`. Las cierra `PointRules.Close` (`PointRules.cs:176-182`): el ganador es el rival del que pierde (`:181`).

| `PointEndCause` | Dónde se cierra | Quién pierde |
|---|---|---|
| `DoubleBounce` | segundo bote, o pelota muerta tras un bote (`PointRules.cs:152-153`) | el que debía devolver (`ToHit`) |
| `Tin` | el golpe da en la tabla antes de botar (`:160`) | el que pegó (`Striker`) |
| `Out` | fuera antes o después del bote (`:161`, `:167`), o por encima de la pared (`:169-175`) | `Striker` |
| `NotUp` | bota antes de llegar al frontis (`:150`) | `Striker` |
| `ServiceFault` | saque fallado (`:116-131`, `:172`) | el que sacó (`Striker`) |
| `LaunchFault` | falla del lanzamiento neutro: sin ganador (`:179-180`) | nadie |
| `None` | tope de golpes, `EndPoint(null)` con `Rules=committed.Clone()` (`RallyDirector.cs:391`): sin ganador | nadie |

**Por qué el que debía devolver no devolvió** (`ReceptionResult`, `RallySim.cs:11`): `{ Contact, Air, Late, Unreachable, NoSwing, SystemFault, NotEvaluable }`.
- Humano: sin gesto para ese lanzamiento = `NoSwing`; falló de tiempo = `Air`/`Late`; `ShotResult.Unreachable` = `Unreachable` (`RallyDirector.cs:496-505`).
- Rival: si decide no pegar, `NoSwing` si llegaba y `Unreachable` si no (`RallyDirector.cs:524`); si pega y falla, `Air`/`Late`/`Unreachable`/`SystemFault`/`NotEvaluable` (`:548-549`).

**La tabla.** `PointRules.TinTouched` es verdadero en un `Tin` de peloteo **o** en un `ServiceFault` cuyo contacto con el frontis el juez de línea llama tabla (`PointRules.cs:98-99`). Viaja en `PointResult.TinTouched` (`RallyDirector.cs:19-21`, `:604`) y es lo que hace cantar «¡Tin!» al árbitro (`RefereeCall.cs:7`, `:10-16`).

**Las cuatro causas del encargo frente al código** (verificado, sin inferir intenciones):

| Causa pedida | Evento que ya existe | Estado |
|---|---|---|
| **tabla** | `Cause==Tin`, o `TinTouched` (saque a la tabla) | existe |
| **error** | `Cause` ∈ {`Out`, `NotUp`, `ServiceFault` sin tabla}: pierde el que pegó | existe |
| **no llega** | `Cause==DoubleBounce` con `Reception==Unreachable` | existe (es el texto «no llega» de `RallyText.cs:39`) |
| **golpe ganador** | **no hay evento propio.** Lo único que existe es `DoubleBounce`; qué recepciones cuentan como golpe ganador no está definido en el código | **pregunta P1** |

`LaunchFault` y `None` no caen en ninguna de las cuatro (**pregunta P2**). En partido, `LaunchFault` no ocurre: el lanzamiento neutro solo se usa sin `Match` (`RallyDirector.cs:264`); con `Match`, cada punto empieza con un saque (`:268-269`).

### 1.3 Quién dio el último golpe y dónde botó

**Autor.** `PointRules.Striker` (`PointRules.cs:87-88`) es el que pegó la pelota en vuelo:
- en el saque, el que saca (`BeginServe` → `Begin(server, …)`, `:115`);
- en cada golpe aceptado, `RacketContact` lo cambia al que pegó (`:139-143`, `:142`);
- es nulo solo con el lanzamiento neutro, que no ocurre en partido.

`RallyDirector.Rules` (público, `RallyDirector.cs:80`) es la evaluación que cerró el punto: `Evaluate` clona las reglas confirmadas y les pasa los contactos canónicos del vuelo (`:438-449`). `EndPoint` usa ese mismo `Rules` (`:597`) y nada lo reasigna antes de `PointEnded` (`:597-610`). Así, quien escuche `PointEnded` puede leer `rally.Rules.Striker`.

**Bote del último golpe.** **No hay un evento ni una propiedad que lo guarde.**
- `PointRules` solo cuenta botes (`FloorBounces`, `:90`, `:121`, `:153`).
- Guarda el punto del contacto **que cerró** el punto (`TerminalSurface`, `TerminalPoint`, `:96-97`, `:178`). En `DoubleBounce`, ese contacto es el segundo bote, no el primero.
- El dato está en los contactos canónicos del host: `BallSimulationHost.CanonicalContacts` (`BallSimulationHost.Shot.cs:38`, se vacía en cada lanzamiento, `:51`). Cada `ContactEvent` lleva `Surface`, `Point`, `Step` y `Persistent` (`ContactEvent.cs:5-17`). `PointRules.OnBallContact` recibe esos mismos contactos en orden (`RallyDirector.cs:441-446`).

El primer contacto con el piso que `PointRules` procesa después del último golpe y antes de cerrar es **el bote de ese golpe**:
- en el saque, `:120-121`;
- en el peloteo, `:150` si bota antes del frontis (`NotUp`), y `:153` si bota después.

Si el punto se cierra antes de que bote (tabla, fuera en el aire, saque a la pared lateral), ese golpe **no tiene bote**.

### 1.4 La línea corta del piso

- Ejes: el frontis está en z = 0 y el piso en y = 0 (`AnalyticBallSimulation.cs:129`); el piso se mide en (x, z) (`CourtDimensions.cs:23`).
- Cancha: `Length = 9,75`; `ShortLineNearBackEdgeFromBack = 4,26` (`CourtDimensions.cs:8`, `:10`).
- La línea corta se dibuja con su **borde trasero** en `shortFar = Length − ShortLineNearBackEdgeFromBack = 5,49 m` del frontis, y un ancho `LineWidth = 0,05` hacia el frontis (`CourtLines.cs:25-26`). La pintura va de z = 5,44 a z = 5,49.
- El juez de saque ya usa ese borde: un saque que bota en `z ≤ shortFar` no está en el cuarto trasero (`PointRules.cs:50`).

**Largo** = el bote cae detrás de la línea: `z > shortFar`. **Corto** = delante o sobre la línea: `z ≤ shortFar`. Es geometría de la cancha, no un umbral nuevo. No se usa `FrontDeepDrive.MaxFirstBounceZ = 8,5` (`FrontDeepDrive.cs:37`), que es el tope de largo de otro golpe. Sobre la línea, ver **P3**.

## 2. Alcance y fuera de alcance

**Alcance:**
- Una línea nueva `point-end` en `UserMetrics`, una por cada punto cerrado **dentro de un partido** (con `matchId`).
- Un dato de solo lectura en `PointRules` con el punto del bote del último golpe (§3.2; ver **P4**).
- La llamada desde `AppBootstrap.OnUserPointEnded`.
- Tests nuevos en EditMode y PlayMode.

**Fuera de alcance / prohibido:**
- Mostrar la métrica en pantalla (decidido por SC-Lead).
- `RivalAi`, el castigo al drive suelto, VolleySteal/VolleyBias, N2, `RallyParams`, umbrales, presets, `DefaultPreset.json`, SimulationKey y los hashes de AGENTS §5.
- Las líneas existentes: `app-session`, `menu`, `tutorial-step`, `match-start`, `match-end`, `pause`, `hint`, `serve-choice` (`UserMetrics.cs:8-14`, `:21-62`), `rally-point` y el resto de `RallyDirector` y `MetricsLog`. Quedan **byte a byte iguales**.
- Tests existentes: no se editan. Si uno falla, se registra y se para.
- Práctica y peloteo libre (sin `Match`): no escriben `point-end`.
- `scripts/*.sh`, `scripts/device.env`, `scripts/metrics-summary.py`, #126, RallyIQ/`entrenador-app` y el worktree `sc-chirrido`.

## 3. Diseño

### 3.1 La línea

`kind = "point-end"`. El payload es un `[Serializable] PointEndLine` nuevo en `UserMetrics`, con estos campos en este orden:

| Campo | Tipo | Valores | Fuente |
|---|---|---|---|
| `matchId` | string | el GUID del partido abierto | `UserMetrics.matchId` (`:49`) |
| `point` | int | 1, 2, 3… dentro del `matchId` | contador propio de `UserMetrics`, a 0 en `BeginMatch` |
| `winner` | string | `human`, `rival` (`none` según P2) | `PointResult.Winner` |
| `cause` | string | `winner`, `error`, `tin`, `unreachable` (`none` según P2) | §3.3 |
| `striker` | string | `human`, `rival` | `rally.Rules.Striker` (§1.3) |
| `bounce` | string | `long`, `short`, `none` (golpe sin bote) | §3.2 y §1.4 |
| `reception` | string | el `ToString()` de `ReceptionResult` (`Air`, `Late`, `NoSwing`, `Unreachable`, …), o `""` si el punto no es `DoubleBounce` | `PointResult.Reception` (agregado de P1) |

Ejemplo: `{"matchId":"…","point":3,"winner":"human","cause":"winner","striker":"human","bounce":"long","reception":"NoSwing"}`.

Valores en minúsculas, como `left`/`right`, `win`/`loss` y `abandoned` de `match-end`, salvo `reception`, que usa el `ToString()` de `ReceptionResult` (igual que `rally-point`) para poder juntar las dos líneas después.

### 3.2 El bote del último golpe

`PointRules` gana una propiedad de solo lectura, `Vector3? ShotBounce`:
- se anota en el **primer contacto con el piso** que procesa después de `Begin` o `RacketContact` y antes de `Closed`: en el saque, `:120-121`; en el peloteo, `:150-153`;
- se borra en `Begin` (`:108`) y en `RacketContact` (`:142`);
- se copia en `Clone` (`:183-189`).

No cambia ninguna decisión de `PointRules`: no lee la propiedad, ni cambian `Closed`, `Winner`, `Cause`, `Striker`, `FloorBounces` ni `TinTouched`.

**Banda:** `bounce = ShotBounce==null ? "none" : ShotBounce.z > court.Length − court.ShortLineNearBackEdgeFromBack ? "long" : "short"`. La función es pura y estática, en Core.

### 3.3 La causa (mapeo aprobado, P1 y P2)

Orden de evaluación:
1. Si `TinTouched` → `tin`.
2. Si `Cause` ∈ {`Out`, `NotUp`, `ServiceFault`} → `error`.
3. Si `Cause==DoubleBounce` y `Reception==Unreachable` → `unreachable`.
4. Si `Cause==DoubleBounce` (cualquier otra recepción) → `winner` (P1, opción (i)).
5. `LaunchFault` / `None` → `none` (P2).

Con este mapeo se cumple un invariante: `winner`/`unreachable` ⇔ el ganador es `striker`; `tin`/`error` ⇔ el ganador es el otro.

**Campo `reception` (P1, agregado de SC-Lead).** Además de `cause`, cada línea guarda el motivo crudo del `DoubleBounce` en un campo propio, para poder reclasificar después (un `Air` en squash es más error del que recibe que winner del que pega) sin perder datos. El valor es el mismo `ToString()` que ya usa `rally-point` (`RallyDirector.cs:641-644`: `r.Reception?.ToString()??""`): `Air`, `Late`, `NoSwing`, `Unreachable`, `Contact`, `SystemFault` o `NotEvaluable`. Si el punto no es `DoubleBounce`, el campo es `""`. La recepción cruda sigue también en `rally-point`, escrita justo antes.

### 3.4 Escritura

- Nuevo método de `UserMetrics`: `PointEnd(string winner, string cause, string striker, string bounce, string reception)`.
  - Si no hay partido abierto (`!matchOpen`), no escribe nada (igual que `UpdateMatchScore`, `:52`).
  - Si lo hay, incrementa `point` y emite `point-end`.
  - Recibe strings, como `Hint` y `ServeChoice` (`:61-62`).
- El paso de `PointResult` y `PointRules` a esos strings es una función estática pura en Core (por ejemplo, `PointEndFields`), probada en EditMode.
- `AppBootstrap.OnUserPointEnded` (`:365-370`) la llama **primero**, antes de `UpdateMatchScore` y `EndMatch`. Así, en el último punto, `point-end` sale antes que `match-end`.
- **Abandono:** `point-end` solo nace de `PointEnded`, y `PointEnded` solo sale de `EndPoint`. Abandonar a mitad de un punto (`StopMode` → `ModeChanged(false)` → `EndMatch(true)`) no escribe ninguna `point-end`. Una `PointEnd` que llegara con el partido ya cerrado no escribe nada.
- **No se toca:** `RallyDirector.cs`, `MetricsLog.cs`, las clases `*Line` existentes ni los métodos existentes de `UserMetrics`.

## 4. Criterios de aceptación (a–d)

- **(a) Una por punto cerrado, ninguna a medias.**
  - PlayMode, partido completo con autopiloto (como `ZUserMetricsFlowTests.cs:27-43`):
    - número de `point-end` = `rally.PointsPlayed`;
    - `point` = 1…N sin huecos ni repetidos;
    - todas con el `matchId` de `match-start`;
    - la última va antes que `match-end`.
  - PlayMode, partido abandonado con «Pausa» → «Menú» (como `ZUserMetricsFlowTests.cs:55-62`) a mitad de un punto, después de al menos un punto cerrado:
    - número de `point-end` = puntos cerrados antes de abandonar;
    - ninguna `point-end` después de `match-end`.
  - EditMode: `PointEnd` sin partido abierto, o después de `EndMatch`, no escribe nada.
- **(b) Campos correctos.** EditMode, con escritor falso (`UserMetrics(fakeWrite, fakeClock)`, como `UserMetricsTests.cs:26`):
  - con la función de mapeo, un caso por cada causa: `winner`, `error`, `tin` (de peloteo y de saque), `unreachable`;
  - el campo `reception` trae el `ToString()` crudo en cada `DoubleBounce` (`Air`, `Late`, `NoSwing`, `Unreachable`, y al menos un caso más) y `""` en `tin` y `error`;
  - con `PointRules` y `ContactEvent` sintéticos, un bote `long` (z > 5,49), un bote `short` (z ≤ 5,49) y un golpe sin bote (`none`);
  - en cada caso, `matchId`, `point`, `winner` y `striker` tienen los valores esperados.
- **(c) Las líneas existentes no cambian.**
  - EditMode: dos `UserMetrics` con el mismo reloj y la misma secuencia de llamadas, uno con `PointEnd` intercaladas. Quitando las filas `point-end` y cambiando cada `matchId` por un marcador fijo, las demás filas (kind y payload) son idénticas byte a byte.
  - Los tests existentes de métricas siguen en verde sin editarse: `UserMetricsTests`, `UserMetricsHintTests.CurrentLines_StayTheSame` y `ZUserMetricsFlowTests`.
  - `git diff 54ffd7e` sobre `UserMetrics.cs` solo agrega líneas, y `MetricsLog.cs` y `RallyDirector.cs` no aparecen en el diff.
- **(d) El juego no lee la métrica.**
  - Ni `PointEnd` ni el contador agregan API pública de lectura.
  - `git grep` en `Assets/SquashClash/{Core,Runtime,DevPanel}` no encuentra lecturas del archivo de métricas (hoy solo se lee `install-id.txt`, `MetricsLog.cs:44`) ni del kind `point-end`.
  - `ShotBounce` no lo lee ninguna decisión de `PointRules` ni de `RallyDirector`.
  - `RallyParams`, defaults, SimulationKey y los hashes de AGENTS §5 no cambian (EditMode existente en verde).

## 5. ¿Aplica AutoQA?

**Recomendación: no.**

- **AGENTS §3** obliga a correr AutoQA si el cambio toca timing, gesto o contrato. El «contrato» es el **contrato de contacto**: la zona de Codex en §4, junto con el timing y el reloj (ClockMap/SimClock). Es `ContactContract` (`Core/Shot/ContactContract.cs:7-16`: `ShotResult`, `FailKind`, ventanas de `TimingSettings`) y el paso del gesto a la orden de contacto. Esta spec no toca ninguno de los dos, ni el reloj.
- **Contrato de métricas.** Existe en la práctica, y lo forman los lectores del JSONL:
  - AutoQA filtra por kind (`shot-plan`, `shot`, `shot-gesture`, `shot-presentation`, `m24-gesture`, `shot-presentation-discrepancy`: `AutoQAScenarioRuns.cs:73`, `:85-90`; `PocObservation.cs:45-59`);
  - `scripts/metrics-summary.py` acepta cualquier kind y solo agrega los que conoce (`:62-64`, `:90`, `:116-139`);
  - los tests leen kinds concretos.

  Una línea aditiva con un kind nuevo no cambia nada de eso. Lo protege el criterio (c), no AutoQA.
- **AutoQA no puede ver este cambio.** `scripts/autoqa.sh` corre solo el ensamblado `SquashClash.AutoQA` (`:154`). Su driver usa el **modo práctica**: `practice.launch` y `LaunchCurrent()` (`DeterministicDriver.cs:33-35`), sin `RallyDirector` ni partido. Por eso nunca se llama `BeginMatch`, no hay `matchId` y no se escribiría ninguna `point-end`. Lo que sí comprueba (resultado del contacto, presentación, predicción bit a bit, hash efectivo y SimulationKey `166a96e319c7`, `AutoQAScenarioRuns.cs:65-71`, `:92-107`) no depende de este cambio.
- **`ShotBounce` en `PointRules`.** Es un dato de solo lectura en las reglas del punto, no en el contrato de contacto. Además, AutoQA no usa `PointRules`. Si SC-Lead elige la alternativa de P4 (sin tocar `PointRules`), el argumento queda igual.

**Sí corren** en la fase de implementación: `scripts/test.sh editmode` y `scripts/test.sh playmode` oficiales (Mac del PO), y `scripts/check-release.sh` para confirmar que los perfiles dev y prod compilan.

## 6. Qué se prueba sin iPhone y qué con iPhone

**Sin iPhone.** Gates oficiales en el Mac del PO, una corrida de cada uno y un solo Unity a la vez (AGENTS §3):

| Gate | Qué cubre |
|---|---|
| `./scripts/test.sh editmode` | (b), la parte EditMode de (a), (c) byte a byte y (d) por hashes. Los tests nuevos: escritor falso de `UserMetrics`, mapeo de causas, `PointRules.ShotBounce` con contactos sintéticos y banda largo/corto. Sigue en verde todo lo existente, incluidos `UserMetricsTests`, `UserMetricsHintTests` y las regresiones de `RallySim`, `RallyParams`, defaults y SimulationKey. |
| `./scripts/test.sh playmode` | (a) con partido real (autopiloto) y abandono, en un archivo nuevo. Sigue en verde `ZUserMetricsFlowTests` (un solo `match-end`, `rally-point` = `PointsPlayed`). |
| `./scripts/check-release.sh` | Dev y prod compilan. La línea se escribe en las dos, igual que `match-end`. |
| `./scripts/autoqa.sh mvp` | No aplica (§5). |

**Con iPhone.** No hace falta una instalación para esta PR. Se espera a la build grande de la tarde, en una ventana coordinada según AGENTS §8. Allí, como observación y no como gate:
- después de un partido, la métrica nueva del teléfono, que trae el respaldo de `scripts/install-ios.sh`, tiene una `point-end` por punto, con el `matchId` de su `match-start`;
- presets y métricas anteriores siguen idénticos byte a byte en el cotejo habitual.

## 7. Reglas de AGENTS que aplican

- **§2:**
  - un incremento = una rama/worktree y una PR (`feat/point-end-metric`);
  - commits pequeños;
  - ante un defecto o sorpresa, registrar y detenerse;
  - fusión con head exacto, merge commit con segundo padre = head aprobado, `--match-head-commit` y worktrees retirados sin `--force`;
  - autonomía de fusión con revisión aprobada y puertas en verde;
  - implementa Codex, o Claude con Sonnet; si implementa Claude, su revisión no es independiente, se declara y la revisión cruzada la hace Codex.
- **§3:**
  - no modificar spec, escenarios, umbrales ni criterios para pasar;
  - TDD con `scripts/test.sh`: RED válido por aserción con **tests nuevos**, luego GREEN. Los tests de (c) que protegen lo existente pasan desde el inicio y se declaran como tests de guarda, no como RED;
  - no declarar éxito con cero tests, XML viejo ni errores CS;
  - el gate oficial de PlayMode es el Mac del PO;
  - AutoQA no aplica (§5);
  - un solo Unity a la vez;
  - código y commits en inglés, documentación en español;
  - sin abstracciones fuera de la necesidad;
  - no versionar `scripts/device.env`, logs ni builds.
- **§4:** no se tocan timing, contrato de contacto ni reloj (Codex), ni física P2, solver, M2-4, `DefaultPreset.json` y SimulationKey. Si la implementación tuviera que tocar alguno, se para y se pregunta.
- **§5:** los hashes vigentes (defaults `207da8f2c636`, SimulationKey `166a96e319c7`, RallyParams `ebf8f717f8c5`) no cambian, y se declaran sin cambios en el informe.
- **§7:** nada de esta spec es exclusivo del PO. No se cambian umbrales ni criterios.
- **§8:** sin ventana coordinada con Rafael no hay build ni instalación. Esta fase no instala.

## 8. Archivos que se tocarán (fase de implementación)

- `Assets/SquashClash/Core/Diagnostics/UserMetrics.cs`: `PointEndLine`, el contador `point` (a 0 en `BeginMatch`) y `PointEnd(...)`. Solo se agregan cosas.
- `Assets/SquashClash/Core/Rally/PointRules.cs`: `ShotBounce`, que se anota, se borra y se copia en `Clone`. Solo se agregan cosas; ninguna decisión cambia (ver P4).
- Nuevo, en Core: la función pura de mapeo y la banda (por ejemplo, `Assets/SquashClash/Core/Rally/PointEndFields.cs`), con su `.meta`.
- `Assets/SquashClash/Runtime/App/AppBootstrap.cs`: una llamada en `OnUserPointEnded` (`:365-370`), antes de `UpdateMatchScore`.
- Nuevos: `Assets/SquashClash/Tests/EditMode/Diagnostics/UserMetricsPointEndTests.cs` y `Assets/SquashClash/Tests/PlayMode/ZPointEndMetricTests.cs`, con sus `.meta`.

No se tocan `RallyDirector.cs`, `MetricsLog.cs`, `RivalAi`, `RallyParams`, `DefaultPreset.json`, presets, `scripts/*` ni ningún test existente.

## 9. Preguntas para SC-Lead (resueltas el 1 dic 2026, hora de Chile)

Las cuatro preguntas se resolvieron así:

- **P1: sí, con un agregado.** Todo `DoubleBounce` que no sea `Unreachable` es `winner` (opción (i)), incluidos `Air`, `Late` y `NoSwing`. Además, cada línea guarda el motivo crudo del `DoubleBounce` (`Air`, `Late`, `NoSwing`, etc.) en el campo propio `reception`. El campo es aditivo y entra en el test (b).
- **P2: sí.** Los puntos sin ganador se escriben igual, con `winner:"none"` y `cause:"none"`.
- **P3: sí.** Un bote sobre la línea cuenta como corto si cae a 5,49 m o menos del frontis, igual que el juez de saque.
- **P4: sí.** El bote se guarda en `PointRules.ShotBounce` de solo lectura, sin tocar `RallyDirector`.

Texto original de las preguntas, para el registro:

**P1. ¿Qué es un «golpe ganador»?** El código no tiene un evento propio. Lo único que existe es `DoubleBounce` con su `Reception` (`RallyDirector.cs:496-505`, `:524`, `:548-549`). `Unreachable` ya es «no llega».
- *Opciones:*
  - (i) Todo `DoubleBounce` que no sea `Unreachable` es `winner`: `NoSwing`, `Air`, `Late`, y también `SystemFault`/`NotEvaluable` si aparecen.
  - (ii) Solo `NoSwing` es `winner`; `Air`/`Late` son `error` del que recibía.
- *Recomendación:* **(i)**. Mantiene el invariante de §3.3: `winner`/`unreachable` → gana el autor; `tin`/`error` → pierde el autor. Así `error` siempre es del que pegó, y no se mezcla con fallos del que recibía. La recepción cruda sigue en `rally-point`, para separarla después si hace falta.

**P2. Puntos sin ganador** (`LaunchFault`, `None` por tope de golpes, `RallyDirector.cs:391`). En partido, `LaunchFault` no ocurre (§1.2). `None` es posible pero «never seen with human timing» (`RallyDirector.cs:390`).
- *Recomendación:* escribirlos igual, con `winner:"none"` y `cause:"none"`, para que (a) se cumpla al pie de la letra (una por punto cerrado, y `point` coincide con `PointsPlayed`). La alternativa es no escribirlos; entonces (a) pasa a decir «una por punto con ganador».

**P3. Bote sobre la línea corta.** La pintura va de z = 5,44 a 5,49 m.
- *Recomendación:* sobre la línea cuenta como **corto** (`z ≤ 5,49`, el borde trasero), igual que el juez de saque, para el que un bote en la línea no está detrás de ella (`PointRules.cs:50`). Se usa el punto del contacto, sin la huella de la pelota.

**P4. ¿Dónde se guarda el bote?**
- *Opciones:*
  - (A) `PointRules.ShotBounce` de solo lectura (§3.2). Es el lugar donde ya se cuentan los botes, se prueba en EditMode con contactos sintéticos y no toca `RallyDirector`.
  - (B) `RallyDirector` lo calcula en `EndPoint` recorriendo `CanonicalContacts` desde `flightStartStep` (privado) hasta el contacto de cierre, y lo expone. No toca `PointRules`, pero duplica el recorrido de `Evaluate` y toca `RallyDirector`.
- *Recomendación:* **(A)**. Es aditivo y no cambia decisiones, y las regresiones de `RallySim` lo comprueban en EditMode. Si prefieres no tocar Core/Rally, (B) también cumple a–d.

## 10. Aprobación

**Aprobado** el 1 dic 2026 (hora de Chile), por SC-Lead, con la delegación de Rafael del t222u: criterios (a)–(d) de la spec `5781a9e`, con el agregado de P1 (campo `reception`) y P2–P4 como en §9. Esta aprobación no acepta la etapa ni autoriza fusión o instalación (AGENTS §2, §7 y §8). La implementación puede escribirse ahora; los tests en Unity y los gates oficiales corren después de fusionar #130, uno a la vez, porque el lock está ocupado con el chirrido.
