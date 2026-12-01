# Reacción al cerrar el punto

1 dic 2026, tanda 2, carril Claude, funcionalidad 1. Base `origin/main` `1f321da` (merge de #132). Solo vista: una pose muda de las figuras en la pausa entre puntos. Roles, fusión e instalación según AGENTS §2, §7 y §8. Esta spec no cambia reglas, umbrales ni criterios, y no implementa nada.

**Decisiones de SC-Lead, ya tomadas (se citan, no se reabren):**
- La pose es **muda**: sin sonido ni texto.
- Es **el mismo gesto** para los dos estilos de rival y los tres niveles.
- **0,8 s es un tope visual**, no un umbral de juego.

Todas las citas son `archivo:línea` sobre `1f321da`. Rutas cortas: `RallyDirector.cs` = `Assets/SquashClash/Runtime/Rally/RallyDirector.cs`; `CharacterView.cs` = `Assets/SquashClash/Runtime/Visual/CharacterView.cs`; `PlaceholderPlayers.cs` = `Assets/SquashClash/Runtime/App/PlaceholderPlayers.cs`; `PointEndFreeze.cs` = `Assets/SquashClash/Runtime/Visual/PointEndFreeze.cs`.

## 1. Contexto y problema

RAL-191 mostró que se puede posar a las figuras sin rig, pero en `MatchOver` la tarjeta de resultado tapa a los jugadores. Entre puntos, en `PointOver`, la cancha está a la vista y hoy las dos figuras solo caminan de vuelta. Esta es la «pose de frustración» de SC-Creativo, ya filtrada por el GD: el ganador levanta un poco la raqueta y el que perdió baja la raqueta y la cabeza.

**Fases.** `enum RallyPhase { Off, HumanReception, RivalReception, PointOver, MatchOver }` (`RallyDirector.cs:13`).
- `EndPoint` (`:595-611`) pone `Phase=PointOver` (`:597`). Si el punto cierra el partido, la cambia a `MatchOver` (`:603`) **antes** de disparar `PointEnded` (`:610`). Quien escucha el evento ve, en ese momento, la fase definitiva del punto.
- **Práctica** (`PracticeMode`, «Práctica (dev)» del menú, `FirstRunFlow.cs:121`) corre con el rally apagado: `Tick` sale si `!Active` (`RallyDirector.cs:384`) y `EndPoint` no se llama, así que `PointEnded` nunca se dispara.
- **Rally sin partido** (`StartMode`, `:138-144`) tiene `Match==null` y sí pasa por `PointOver`.

**El evento y el resultado.**
- `public event Action<PointResult> PointEnded;` (`RallyDirector.cs:112`).
- `PointResult {Winner, Cause, Shots, Reception, TinTouched}` (`:14-22`). `Winner` es `PlayerId?`: es nulo en un punto sin ganador (corte por `MaxShots`, `:391`, o el `EndPoint(null)` de `:482`), que se repite (`:601`).
- `enum PointEndCause { None, DoubleBounce, Tin, Out, NotUp, LaunchFault, ServiceFault }` (`Core/Rally/PointRules.cs:9`). La «tabla» es `Tin`, y `TinTouched` también marca la falta de saque que el juez canta como tabla (`RallyDirector.cs:19-20`). El «golpe ganador» es un `DoubleBounce` que gana quien pegó último.
- Otros suscriptores, que esta spec no toca: `AppBootstrap` (métricas de uso, `AppBootstrap.cs:294`), `AudioScape` (resoplido, `AudioScape.cs:148`), `FirstMatchHints` (`FirstMatchHints.cs:79`) y `RallyHud` (golpe del partido, `RallyHud.cs:90`).

**El congelado del final del punto, `PointEndFreeze`.**
- Durante 100 ms de tiempo real sin escala, las vistas conservan la última pose dibujada. Es solo vista: no cambia simulación, reloj, `timeScale`, paso fijo, duración de la pausa ni inicio del punto siguiente (`PointEndFreeze.cs:5-8`, `Seconds=.1` en `:11`).
- `RallyDirector` se suscribe a su propio evento para empezarlo: `PointEnded+=_=>PointEndFreeze.Begin(WaitBetweenPoints,()=>Active&&(Phase==PointOver||Phase==MatchOver))` (`RallyDirector.cs:134`). `Begin` lo acorta a la pausa si esta es menor (`PointEndFreeze.cs:31`). `Active` se apaga si pasó el plazo o si la pausa terminó (`:19-27`).
- Lo respetan `PlaceholderPlayers.Place` (no mueve los cuerpos, `PlaceholderPlayers.cs:17`), `CharacterView.LateUpdate` (no anima, `CharacterView.cs:203`) y `RivalServeRitualView.Refresh` (`RivalServeRitualView.cs:34`).
- La simulación tiene su propio espejo del congelado, medido con el reloj de la pausa: `InPointEndFreeze => Enabled && waited < Math.Min(Seconds, WaitBetweenPoints)` (`RallyDirector.cs:615`).

**La pausa entre puntos.**
- `WaitBetweenPoints` (`RallyDirector.cs:92-93`) elige entre `ServeKindHumanPauseSeconds=3` (pausa antes del saque propio con «Saque nuevo»), `MatchPauseSeconds=2.5` (partido) y `RestartSeconds=1.6` (Rally sin partido) (`Core/Rally/RallyParams.cs:46`, `:32`, `:28`).
- `TickPointOver` (`RallyDirector.cs:616-635`) suma el tiempo a `waited` y empieza el punto cuando `waited >= WaitBetweenPoints` (`:619-623`). El tiempo es el real observado del host y vale **cero mientras el reloj está en pausa** (`:388`).
- `PauseElapsed => Active && Phase==PointOver ? Math.Min(waited, WaitBetweenPoints) : 0` (`:101`) es público: el reloj de la pausa, en segundos.
- Tras el congelado, el sacador se dibuja en su cuadro: el humano se teletransporta al cuadro en la pausa de su saque (`:625-630`), y la figura del rival se dibuja en el suyo en la pausa del rival (`:632-634`, `PlaceBodies` en `:636`).

**«Seguir» y la pausa del juego.**
- «Seguir» (`RallyHud.cs:159`) llama `SkipWait()`, que pone `waited` al máximo en `PointOver` (`RallyDirector.cs:161`). `PauseElapsed` pasa a valer `WaitBetweenPoints` en ese mismo instante, y el `Tick` siguiente empieza el punto.
- El toque que elige el saque propio también llama `SkipWait` y empieza el punto en la misma llamada (`ChooseHumanServe`, `:214-221`).
- Pausar: el menú detiene el rally y pausa el reloj (`FirstRunFlow.cs:475-476`). Al volver de segundo plano, `ResumeOverlay` pausa el reloj sin detener el rally (`ResumeOverlay.cs:32`).

**El ritual de saque del rival** (#114, spec 2026-11-24).
- `RivalServeRitual`: una pelota dibujada aparte pica dos veces y se queda quieta en el punto de saque. Ocupa los últimos `Lead=1,35` s de la pausa (`RivalServeRitual.cs:8`, `Start(pause)=pause−Lead` en `:13`) si cabe tras el congelado (`Fits`, `:14`).
- Con la pausa de partido (2,5 s), el ritual empieza a los **1,15 s** de la pausa.

**Las figuras.**
- `PlaceholderPlayers.Player` crea, por jugador, una cápsula de referencia que no se dibuja (`forceRenderingOff`, `PlaceholderPlayers.cs:41`) y una hija `Figure` con `CharacterView` (`:42-44`). `Place` solo coloca los cuerpos (`:15-20`).
- `CharacterView` no tiene rig, Animator ni huesos importados: es una figura de piezas simples, posada por código en cada cuadro (`CharacterView.cs:11-14`).
- Sus piezas son hijas de `Figure` con nombre fijo: `Torso`, `Head`, `ThighL/R`, `ShinL/R`, `ShoeL/R`, `UpperArmL/R`, `ForearmL/R` y `Racket` (`:93`, `:95`, `:105-107`, `:109`).
- `Animate` (`:211-441`) **reescribe en cada cuadro** la posición y la rotación de todas ellas:
  - torso (`:332`);
  - cabeza (`:342`);
  - raqueta (`:404-407`);
  - brazos, con IK de dos huesos (`:436-438`).
- `VisualKit.Bone` deja cada hueso con su origen en la articulación de partida: el brazo, en el hombro (`VisualKit.cs:193-198`).
- `LateUpdate` no anima mientras dura el congelado (`:203`). Con el reloj en pausa anima con `dt=0`, y la figura queda quieta (`:205-206`).
- Lecturas públicas útiles:
  - `Swinging` (`:54`): la figura está golpeando;
  - `RacketHand` (`:81`): qué mano lleva la raqueta;
  - `IsHuman` (`:50`).
- La ventana de contacto E1 aprobada fija la raqueta al `SwingView` mientras dura `contactLock` (`:259`, `:378`).
- En la espera del saque, la figura mira de frente y se queda quieta (`waitingToServe`, `:249-256`, `:312`, `:341`).

**Precedente de vistas que se enganchan solas.** `CharacterView.Resolve` toma `AppBootstrap.Instance` y se suscribe a los eventos del rally sin que `AppBootstrap` la cablee (`CharacterView.cs:138-153`). Los interruptores de pose son `static` en su propia clase, como `TiredPose.Enabled` y `RivalVolleyPose.Enabled` (`TiredPose.cs:5-6`, `RivalVolleyPose.cs:5-7`).

## 2. Alcance y fuera de alcance

**Alcance:**
- Al terminar el congelado del final del punto, en `PointOver` del Partido y del Rally, el ganador levanta un poco la raqueta y el que perdió baja la raqueta y la cabeza.
- Dura **0,8 s o menos**, vuelve a neutro antes del saque siguiente y es igual para los dos estilos y los tres niveles.
- Una vista nueva, `Assets/SquashClash/Runtime/App/PointReactionPose.cs`, enganchada desde `PlaceholderPlayers.cs`.
- Tests nuevos de EditMode y de PlayMode.

**Fuera de alcance / prohibido:**
- Variantes por estilo o por nivel.
- Rig o animaciones importadas: se posa por código, como `CharacterView`.
- Sonido (la pose es muda), texto en el HUD y banners.
- `MatchOver` y el saludo de fin de partido, que siguen siendo RAL-191.
- El ritual de saque del rival (`RivalServeRitual`, `RivalServeRitualView`): no se modifica, y la reacción no choca con él.
- La duración de la pausa: `WaitBetweenPoints`, `MatchPauseSeconds`, `ServeKindHumanPauseSeconds` y `RestartSeconds`. Si la reacción no cabe, se acorta o se omite; **nunca se alarga la pausa**.
- Práctica (`PracticeMode`) y métricas.
- Cambiar el comportamiento de `PlaceholderPlayers.Place`: la reacción es pose, no posición.
- No se tocan:
  - `RallyHud.cs`, `Hud.uss`, `FirstRunFlow.cs` y `AudioScape.cs`;
  - `RallyDirector.cs`, `AppBootstrap.cs`, `RallyParams.cs` y `DefaultPreset.json`;
  - `CharacterView.cs` (ver §3);
  - N2, umbrales, presets, hashes y tests existentes;
  - `scripts/*.sh` y `scripts/device.env`;
  - #126 y RallyIQ/entrenador-app;
  - la rama y el worktree de Codex.

## 3. Diseño (para la fase de implementación)

### 3.1 Enganche, sin tocar `RallyDirector.cs` ni `AppBootstrap.cs`

- `PlaceholderPlayers.Player` agrega **una línea**: después de crear la `CharacterView` (`PlaceholderPlayers.cs:42-44`), `figure.gameObject.AddComponent<PointReactionPose>().Initialize(figure,isHuman)`. Hay un componente por figura. `Place`, `Apply` y la cápsula no cambian.
- `PointReactionPose` se resuelve sola, con el mismo patrón que `CharacterView.Resolve`:
  - toma `AppBootstrap.Instance.Rally`;
  - se suscribe a `rally.PointEnded`;
  - se desuscribe en `OnDestroy`.
- No agrega suscripciones en `AppBootstrap` ni eventos en `RallyDirector`.
- Lo único que lee del juego son propiedades públicas de solo lectura: `Active`, `Phase`, `PauseElapsed`, `WaitBetweenPoints`, `RivalServePause` y `app.Clock.Paused`. **No escribe nada fuera de las piezas hijas de su `Figure`.**

### 3.2 Quién reacciona

- `OnPointEnded(PointResult r)`, pública como `AudioScape.ReceptionPlanned` para que las pruebas la llamen directo. Solo arma la reacción si, **en ese momento**:
  - `rally.Active`;
  - `rally.Phase==RallyPhase.PointOver`, lo que excluye `MatchOver` (`RallyDirector.cs:603`, `:610`);
  - `r.Winner.HasValue` (ver P1).
- En Práctica el evento no llega (§1).
- `static Role RoleFor(PlayerId? winner,bool isHuman)` devuelve `Winner`, `Loser` o `None` (si el ganador es nulo):
  - humano gana: la figura humana es `Winner` y la del rival, `Loser`;
  - rival gana: al revés.
- No mira `Cause`, `Style` ni `Level`: es el mismo gesto en todos los casos (decisión de SC-Lead).

### 3.3 La línea de tiempo: el reloj de la pausa, no un reloj propio

La reacción se mide con `rally.PauseElapsed` (`RallyDirector.cs:101`), el mismo reloj que decide cuándo empieza el punto siguiente. Con eso se cumplen de forma estructural (c) y (d):
- con el reloj en pausa no avanza (`:388`);
- con «Seguir» salta a `WaitBetweenPoints` en el acto (`:161`);
- en las pruebas que avanzan el host paso a paso es determinista.

Con `W = rally.WaitBetweenPoints`, leído en cada cuadro:
- **Inicio** `F = min(PointEndFreeze.Seconds, W)`. Es la fórmula del espejo del congelado (`RallyDirector.cs:615`), con la misma constante y sin un número nuevo. Además, la reacción no se aplica nunca mientras `PointEndFreeze.Active` (§3.5).
- **Fin** `E = min(F + MaxSeconds, W − NeutralBeforeServe, R)`:
  - `MaxSeconds = 0,8` es el tope visual decidido por SC-Lead;
  - `NeutralBeforeServe = 0,1` s es una holgura visual en neutro antes del saque (P3);
  - `R = RivalServeRitual.Start(W)` si `rally.RivalServePause && RivalServeRitual.Enabled && RivalServeRitual.Fits(W)`, y si no, infinito. Así la reacción termina antes de que empiece el ritual (`RivalServeRitual.cs:13-14`).
- **Si `E − F < MinSeconds` (0,3 s, visual; P3), la reacción se omite** en ese punto: no se estira nada.
- Con los valores por defecto la reacción ocupa **de 0,1 a 0,9 s** de la pausa en los tres casos:

| Pausa | `W` | `W − 0,1` | `R` | `E` | Holgura hasta el siguiente hito |
|---|---|---|---|---|---|
| Partido, saca el rival | 2,5 s | 2,4 s | 1,15 s | **0,9 s** | 0,25 s hasta el ritual |
| Partido, sacas tú (Saque nuevo) | 3 s | 2,9 s | — | **0,9 s** | 2,1 s hasta el saque automático |
| Rally sin partido | 1,6 s | 1,5 s | — | **0,9 s** | 0,7 s hasta el relanzamiento |

- **Peso** `w = Envelope(PauseElapsed, F, E)`, entre 0 y 1. Sube con una rampa suave, se sostiene y baja con otra rampa. Es 0 antes de `F` y desde `E` en adelante.
- Las rampas son visuales, de orden 0,2 s de subida y 0,25 s de bajada. Se reducen en proporción si la ventana es más corta que 0,8 s y nunca la pasan.
- Ninguno de estos números es un umbral de juego: no entran en `RallyParams`, presets ni hashes, y viven como `const` en `PointReactionPose`. Ajustarlos después de verlo en el iPhone no cambia los criterios, siempre que se respeten 0,8 s, `E` y las direcciones de (f).

### 3.4 La pose, sin rig y sin tocar `CharacterView.cs`

**Dónde se aplica.**
- `PointReactionPose` corre **después** de `CharacterView` en el mismo cuadro: `[DefaultExecutionOrder(50)]` en la clase, sin tocar `ProjectSettings`.
- Parte de la pose que `CharacterView` acaba de escribir (§1: `Animate` reescribe todas las piezas en cada cuadro) y le suma una desviación proporcional a `w`.
- Como `CharacterView` vuelve a escribir la pose en el cuadro siguiente, **con `w=0` la figura queda exactamente en lo que dibujó `CharacterView`**. La vuelta a neutro no depende de deshacer nada.

**Qué piezas mueve.** Solo hijas de `Figure`, nunca el `Figure` ni el jugador:
- **Raqueta** (las dos figuras):
  - se gira **como un bloque rígido** el brazo de la raqueta (`UpperArm`, `Forearm` y `Racket` del lado de `RacketHand`; el sufijo `R` es el índice 1, `CharacterView.cs:78-81`, `:361`) alrededor del hombro, que es el origen del brazo (`VisualKit.cs:193-198`);
  - el giro va en el plano vertical que contiene la línea del hombro a la raqueta;
  - **ganador:** hacia arriba, del orden de +25° × `w`;
  - **perdedor:** hacia abajo, del orden de −35° × `w`, con un tope para que la cabeza de la raqueta no baje del piso;
  - al ser un giro rígido, la mano no se separa de la raqueta: la raqueta queda igual en el marco del antebrazo, sin rehacer la IK.
- **Cabeza** (solo el perdedor): se inclina hacia abajo, del orden de 20° × `w`, alrededor de su centro (`CharacterView.cs:334`, `:342`).

**Lo que no hace.**
- No toca torso, piernas, sombra ni estela.
- No toca las lecturas públicas de `CharacterView` (`RacketLocalPosition`, `Yaw`, `Move`, `GripGap`…), porque no cambia su estado interno.

**Por qué no se modifica `CharacterView.cs`.**
- El encargo limita la implementación a `PlaceholderPlayers.cs` y la vista nueva.
- `CharacterView` contiene la ventana de contacto E1 aprobada.
- Una pasada posterior y aditiva deja esa lógica intacta y hace que «neutro» sea, por construcción, lo que dibujaría `main`.
- Si en el iPhone se viera que el giro rígido no se lee bien y hiciera falta entrar en `CharacterView`, eso es un cambio de alcance: se registra y lo decide SC-Lead, sin ampliar esta PR.

### 3.5 Cuándo no se aplica nada (`w` efectivo 0 y la pose de `CharacterView` intacta)

- Mientras `PointEndFreeze.Active`: `CharacterView` no reescribió la pose en ese cuadro, y aplicar encima la acumularía y alteraría la pose congelada.
- Si la `CharacterView` de esa figura no está habilitada y activa, por la misma razón. Además, **como máximo una aplicación por cuadro** (`Time.frameCount`).
- Si `!rally.Active` o `rally.Phase!=PointOver`. Así queda neutra en el mismo cuadro del cambio de fase, del toque de saque, de «Seguir» con el `Tick` ya hecho, o al abrir el menú (`StopMode`).
- Si `PauseElapsed ≥ E`, incluido el instante en que «Seguir» llama `SkipWait`, antes del `Tick` siguiente.
- Si `app.Clock.Paused`: la reacción de ese punto **se cancela** y no vuelve al reanudar. Se arma de nuevo en el `PointEnded` siguiente.
- Mientras la figura golpea (`CharacterView.Swinging`): la reacción no pisa el final del golpe ni la ventana de contacto E1. Cuando el golpe termina, entra con la misma rampa de subida, sin pasar de `E`. Si para entonces la ventana ya terminó, esa figura no reacciona en ese punto.
- Con `PointReactionPose.Enabled=false` (`static`, encendido por defecto, como `RivalVolleyPose.Enabled`). Es el interruptor que usan las pruebas de (d) y (e); el botón DEV es P2.

### 3.6 Convivencia

- **Ritual del rival.** Por `R`, la reacción termina antes de que aparezca la pelota del ritual. Mientras tanto, la figura del rival ya está dibujada en su cuadro y mirando de frente (`RallyDirector.cs:632-634`, `CharacterView.cs:249-256`). La reacción solo gira su brazo de raqueta y su cabeza; la pelota del ritual va del lado de la mano libre (`RivalServeRitual.cs:10`, `:20`) y todavía no existe.
- **El sacador va a su cuadro.** Justo después del congelado, el que saca aparece en su cuadro. La reacción se ve allí, no donde terminó el punto (P4).
- **Pistas y banners** (`FirstMatchHints`, `RallyHud`): no se leen ni se escriben.

## 4. Criterios de aceptación (a–g)

Archivos nuevos:
- **EditMode**: `Assets/SquashClash/Tests/EditMode/Visual/PointReactionPoseTests.cs`, con funciones puras (`RoleFor`, `End`, `Envelope`).
- **PlayMode**: `Assets/SquashClash/Tests/PlayMode/ZPointReactionPoseTests.cs`. Lleva:
  - una clase sobre `ZFirstRunFixture`, con el patrón de `ZPointEndFreezeTests`: `PointEndFreeze.Now` falso y las vistas deshabilitadas, llamadas a mano (`figure.Animate(dt)` y luego `reaction.Apply()`);
  - una clase de simulación con el patrón de `ZPointEndFreezeSimulationTests` (`ZPointEndFreezeTests.cs:116-155`) y de `ZRivalServeRitualTests.Simulation_IsIdentical…` (`:186-198`).
- **«Neutro»** significa que, después de `Apply()`, las posiciones y rotaciones locales de `Head`, `Racket`, `UpperArmL/R` y `ForearmL/R` son **idénticas** a las que dejó `Animate` en ese mismo cuadro.
- **«Pose de ganador / de perdedor»** se mide contra ese neutro del mismo cuadro.

- **(a) Solo en `PointOver` del Partido y del Rally; no en Práctica ni en `MatchOver`.**
  - Cada `Figure` de `app.Players` tiene un `PointReactionPose` con su `IsHuman`.
  - *Partido:* `StartMatch` con piloto automático y semilla fija. En el primer `PointOver` (no final), el peso máximo de las dos figuras dentro de la ventana es ≥ 0,99.
  - *Rally:* lo mismo con `StartMode`.
  - *Práctica:* con el rally apagado (`flow.ClosePractice()`) y lanzamientos de práctica durante 3 s de pasos, `Weight==0` y la pose es neutra en todos los cuadros.
  - *`MatchOver`:* un partido corto de prueba (`new RallyParams{MatchTarget=1,MatchMargin=1}` en una instancia del test, sin tocar `RallyParams.cs` ni defaults). En el punto final, `Phase==MatchOver`, y durante 2 s de pasos `Weight==0` y la pose es neutra.
- **(b) Arranca después de `PointEndFreeze` y no lo altera.**
  - Con `Now` falso:
    - tras `PointEnded`, `PointEndFreeze.Duration==0,1` (±1e-9);
    - `Active` sigue verdadero a +0,099 s y falso a +0,101 s, igual que `ZPointEndFreezeTests.cs:31-35`;
    - mientras `Active`, `Apply()` deja `Weight==0`, y las piezas de las dos figuras quedan idénticas cuadro a cuadro (la pose congelada no se mueve).
  - El primer cuadro con `Weight>0` tiene `PauseElapsed ≥ F` y `PointEndFreeze.Active==false`.
  - `ZPointEndFreezeTests` y `ZPointEndFreezeSimulationTests` siguen en verde sin editarse.
- **(c) Termina en neutro antes de que cambie la fase, también con «Seguir», con el toque de saque o al pausar.**
  - *Natural*, en las tres pausas de la tabla de §3.3:
    - `E ≤ W − 0,1`;
    - en la pausa del rival, `E ≤ RivalServeRitual.Start(W)`;
    - en todo cuadro con `PauseElapsed ≥ E`, `Weight==0` y la pose es neutra;
    - el último cuadro en `PointOver` antes del saque es neutro.
  - *«Seguir»:* con `Weight ≥ 0,99`, `rally.SkipWait()` y `Apply()` en el mismo cuadro dejan `Weight==0` y la pose neutra, antes del `Tick` siguiente. Después del `Tick`, `Phase!=PointOver` y sigue neutra.
  - *Toque de saque:* en la pausa de tu saque, con `Weight>0`, `ChooseHumanServe(...)` deja `Weight==0` y la pose neutra en el mismo cuadro.
  - *Pausa:* con `Weight ≥ 0,99`, `app.Clock.Paused=true` deja `Weight==0` y la pose neutra en el mismo cuadro. Al reanudar, sigue en 0 hasta el fin de esa pausa. En el punto siguiente, la reacción vuelve a verse.
  - *Menú:* `flow.OpenMenu()` (que hace `StopMode`) deja `Weight==0` y la pose neutra.
- **(d) No agrega tiempo: el saque siguiente sale en el mismo paso que en `main`.**
  - Arnés paso a paso, como `ZFirstMatchHintsTests.NoAddedTime_EachPointStartsAtTheSameContinuousStep_OnAndOff` (`:401-412`), con `Now` falso que avanza `StepReal` por paso. En cada paso:
    - `Host.Advance`, `ProcessPending`, `rally.Tick` y `scape.Tick`;
    - **las dos vistas**: `Animate(StepReal)` y luego `Apply()`.
  - Dos corridas idénticas, `PointReactionPose.Enabled` en `true` y en `false`. Con `false` el comportamiento es el de `main`: la vista no aplica nada, y el único otro cambio, el `AddComponent` de `PlaceholderPlayers`, no lee ni escribe la simulación.
  - *Partido:* ≥ 6 puntos, con saques de los dos jugadores, con «Saque nuevo» por defecto (pausas de 3 y de 2,5 s).
    - Son iguales, paso por paso, la traza de `ZPointEndFreezeSimulationTests` (paso, `LaunchId`, fase, cuerpos, marcador, `Paused`, `timeScale` y `fixedDeltaTime`), el paso continuo de cada `RallyStarted` con su saque, y el paso y el `WaitBetweenPoints` de cada `PointEnded`.
    - *No vacía:* la corrida encendida tuvo `Weight ≥ 0,99` en las dos figuras, en al menos un punto ganado por cada lado.
  - *Rally sin partido:* lo mismo con `StartMode` y ≥ 3 puntos (pausa de 1,6 s).
  - Si con el diseño de §3 esto no se cumpliera, **el ítem se cae**: se registra y se para, sin alargar la pausa ni tocar `RallyDirector`.
  - Siguen en verde sin editarse:
    - `ZFirstMatchHintsTests.NoAddedTime_*`;
    - `ZPointEndFreezeSimulationTests`;
    - `ZRivalServeRitualTests.Simulation_IsIdentical…`.
- **(e) No escribe métricas ni cambia `Place`.**
  - En la corrida de partido de (d), las líneas nuevas del archivo de métricas (`kind` + `payload`, con la máscara de `ZRivalServeRitualTests.cs:160`) son las mismas con la reacción encendida y apagada.
  - `PointReactionPose.cs` no nombra `Metrics`, `UserEvents` ni `MetricsLog`. Se verifica en revisión con `git grep`.
  - Con `Weight ≥ 0,99`, `app.Players.Place(a,b)` deja `Human.localPosition==(a.x,0.9,a.y)` y `Rival.localPosition==(b.x,0.9,b.y)` exactos, y `Figure.localPosition==(0,−0.9,0)`.
  - El cuerpo de `Place` (`PlaceholderPlayers.cs:15-20`) no cambia en el diff.
- **(f) El ganador y el perdedor salen bien en los 4 casos.**
  - *EditMode:* `RoleFor(Human,true)==Winner`, `RoleFor(Human,false)==Loser`, `RoleFor(Rival,true)==Loser`, `RoleFor(Rival,false)==Winner`, y `RoleFor(null,…)==None` (P1).
  - *PlayMode:*
    - En partido, en cuatro `PointOver` reales en los que ninguna figura golpea en `F`, se entrega a las dos vistas un `PointResult` construido en el mismo paso: humano gana por tabla, humano gana por golpe ganador, rival gana por tabla y rival gana por golpe ganador (`Tin` con `TinTouched=true`, o `DoubleBounce`).
    - En el cuadro de peso máximo (≥ 0,99), contra el neutro de ese cuadro:
      - **ganador:** la raqueta queda más alta en el mundo y la cabeza no cambia;
      - **perdedor:** la raqueta queda más baja y la cabeza mira más abajo (el frente de la cabeza, −Z local, baja);
      - **las dos:** la raqueta queda igual en el marco del antebrazo (±1e-4 m y ±0,01°), es decir, la mano no la suelta.
    - Además, en la corrida real de (d), el papel de cada figura en cada punto coincide con `RoleFor(r.Winner, …)`.
- **(g) Fuera de su ventana y mientras la figura golpea, la pose es exactamente la de `CharacterView`.** Criterio nuevo que no cambia el alcance: protege la ventana de contacto E1 aprobada.
  - En toda la corrida de (d), en los cuadros con fase distinta de `PointOver` y en los cuadros con `Swinging`, la pose después de `Apply()` es neutra.
  - En un `PointOver` real donde una figura sigue golpeando en `F`, su `Weight` es 0 mientras `Swinging` y solo sube después, sin pasar de `E`.

## 5. ¿Aplica AutoQA?

**No hace falta con este diseño.** AGENTS §3 exige `scripts/autoqa.sh mvp` si el cambio toca timing, gesto o contrato, y este no toca ninguno de los tres:
- es una vista que solo lee propiedades públicas del rally y escribe piezas hijas de `Figure`;
- no cambia `RallyDirector`, `ShotController`, `SwingView`, `GesturePreview`, `ClockMap`/`SimClock`, el contrato de contacto ni la pausa;
- (d) prueba que la simulación, la pausa y el inicio de cada punto son idénticos paso a paso con la reacción encendida y apagada.

Si en la implementación hiciera falta tocar `RallyDirector`, `CharacterView` (la ventana E1), el gesto o la pausa, AutoQA pasa a ser obligatorio (PASS/0/nivel 1) y se declara. Antes de eso, se registra y se para (§2 de AGENTS), porque sería otro alcance.

## 6. Qué se prueba sin iPhone y qué con iPhone

**Sin iPhone.** Gates oficiales en el Mac del PO, una corrida oficial de cada uno, sin reintentar para obtener un Pass, y **un solo Unity a la vez** en el Mac (`pgrep` con `[U]nity.app/...`). Codex trabaja en paralelo en otro worktree: SC-PM ordena las corridas.

| Gate | Qué cubre |
|---|---|
| `./scripts/test.sh editmode` | (f) en su parte pura (`RoleFor`) y la ventana: `End` con las tres pausas, el ritual, pausas cortas y la omisión bajo `MinSeconds`; `Envelope` en 0 fuera de [F, E], ≤ 1, con las rampas dentro de la ventana. También que no haya errores CS y que sigan las pruebas de hashes (defaults `207da8f2c636`, P0 `7a5972dacf1e`, SimulationKey `166a96e319c7`, `RallyParams` `249979628e7c`). |
| `./scripts/test.sh playmode` | (a)–(g) en `ZPointReactionPoseTests`. También que sigan en verde, sin editarse, `ZPointEndFreezeTests`, `ZRivalServeRitualTests`, `ZFirstMatchHintsTests` (NoAddedTime), `ZCharacterViewTests`, `ZE1ContactWindowTests`, `ZHandednessTests` y el resto. |
| `./scripts/check-release.sh` | **En la implementación, no en esta fase.** Los perfiles dev y prod se construyen; la reacción queda encendida en los dos. |

**Riesgo declarado:** la pasada posterior mueve piezas de la figura en `PointOver`. Las pruebas existentes que leen `Racket`, `Head` o los brazos (`ZCharacterFeelTests`, `ZE1*`, `ZHandednessTests`, `ZBackhand*`, `ZRivalVolleyPoseTests`, `SwingViewTests`) no miran `PointOver` según su texto. Aun así, si una falla, **se registra y se para**, sin editarla ni reintentar.

**El RED se corre y se guarda antes de implementar** (regla del día, lección de #131). En la fase siguiente:
1. **Commit 1, tests y esqueleto.** Los dos archivos de test nuevos, más un esqueleto de `PointReactionPose.cs` con la API de §3 que compila y no hace nada:
   - `RoleFor` devuelve `None`; `End` y `Envelope` devuelven 0;
   - `Apply` y `OnPointEnded` no hacen nada;
   - todavía sin el `AddComponent` en `PlaceholderPlayers`.

   El esqueleto existe para que el RED sea **por aserción y no por error CS**.
2. **Corrida RED:** `./scripts/test.sh editmode PointReactionPose` y `./scripts/test.sh playmode ZPointReactionPose`. El script termina con «Hay tests fallidos», que es lo esperado. Se comprueba que:
   - el XML es de esta corrida (el script lo valida);
   - el log no tiene `error CS`;
   - cada test que se declara RED falla con un mensaje de aserción de NUnit, no con una excepción.
   - Fallan en rojo:
     - (a), porque falta el componente y el peso máximo es 0;
     - (b) en su parte «primer cuadro con `Weight>0`»;
     - (c) y (d), por la aserción de «no vacía»;
     - (f);
     - (g) en su parte «sube después del golpe».
   - Los tests de guarda (neutro con `w=0`, `Place` intacto, freeze intacto) pueden pasar desde el inicio: se declaran como guarda, no como RED.
3. **Commit 2, evidencia del RED, antes de escribir una línea del verde.** En `docs/validation/evidence/2026-12-01-reaccion-punto/red/`:
   - los dos XML;
   - un `NOTE.md` con el SHA del commit 1, la hora, los comandos, los recuentos (total, fallidos, pasados), la lista de RED y de guarda con su mensaje de aserción, y la constancia de «sin error CS».
   - Los logs completos de Unity **no se versionan** (AGENTS §3): quedan en `Logs/evidence/red-<sha>/`, ignorado.
4. **Commits del verde.** La implementación y el `AddComponent`. Después, una corrida completa de EditMode y una de PlayMode sobre el head final, y `check-release`.

**Con iPhone** (después de fusionar, en la build grande de la tarde, dentro de una ventana coordinada según AGENTS §8; esta fase no instala). Hay que verlo en la mano:
- si la pose se **lee** desde la cámara de la cancha en figuras de este tamaño: la raqueta arriba o abajo se ve; la cabeza gacha puede ser sutil;
- si se siente **muda y breve** y no como una pausa más larga, en los tres tipos de pausa;
- si choca con el ritual del rival: la reacción tiene que terminar antes de que pique la pelota;
- si se ve rara en el cuadro de saque al que salta el sacador (P4);
- si «Seguir» y el toque de saque la cortan en seco y sin tirón visible;
- si después de un golpe propio a la tabla la pose de perdedor alcanza a verse (§3.5, golpe en curso).

## 7. Reglas de AGENTS que aplican

- **§2:**
  - un incremento = una rama/worktree (`feat/reaccion-punto`) y una PR, con commits pequeños;
  - ante un defecto o sorpresa, registrar y detenerse, sin corregir ni reintentar para obtener Pass;
  - fusión con head local/remoto exacto, árboles limpios, merge commit con segundo padre = head aprobado, `--match-head-commit` y worktrees retirados sin `--force`, preservando ignorados;
  - si Claude implementa, lo hace con **Sonnet** y su revisión no es independiente: se declara;
  - **la revisión cruzada de esta PR la hace Codex**, en solo lectura, y esa sí es independiente;
  - si se agota el límite de créditos de 5 horas de cualquier agente, se detiene todo hasta que se renueve.
- **§3:**
  - no modificar spec, escenarios, umbrales ni criterios para pasar;
  - TDD con `scripts/test.sh`: RED válido por aserción y luego GREEN. **El RED se corre y se guarda antes de implementar** (§6);
  - no declarar éxito con cero tests, XML viejo ni errores CS; `NotEvaluated`, cancelado o incompleto nunca es aprobado;
  - el gate oficial de PlayMode es el Mac del PO;
  - AutoQA solo si se toca timing, gesto o contrato (§5);
  - un solo Unity a la vez;
  - código, identificadores y commits en inglés; documentación en español;
  - sin abstracciones fuera de la necesidad;
  - no versionar `scripts/device.env`, logs, cachés ni builds.
- **§4:** no se tocan zonas protegidas: timing, contrato de contacto, reloj (ClockMap/SimClock), física P2, solver, M2-4, `DefaultPreset.json` ni SimulationKey.
- **§5:** los hashes no cambian:
  - `RallyParams` `249979628e7c` (y `45faf866376c` con «Saque nuevo» apagado);
  - defaults T3 `207da8f2c636`;
  - P0 `7a5972dacf1e`;
  - SimulationKey `166a96e319c7`;
  - SL5 T3 `d09119d6321b`, V `28e63d17dfbf`, SL5 V `8ec4deffc6c1` y ancla VL1 `24531a50618a`.
- **§7:** cambiar umbrales o criterios es exclusivo del PO, y esta spec no lo hace. Los 0,8 s no son un umbral de juego, y tampoco las constantes visuales de §3.3 y §3.4.
- **§8:** sin ventana coordinada no hay build ni instalación. Esta fase no instala.
- **Encargo del día:** no tocar N2, `RallyParams`, umbrales, presets, hashes ni tests existentes.

## 8. Archivos que se tocarán (fase de implementación; estimación)

**Nuevos:**
- `Assets/SquashClash/Runtime/App/PointReactionPose.cs` y su `.meta`:
  - el componente `[DefaultExecutionOrder(50)]` con `Initialize`, `OnPointEnded`, `Apply` y `LateUpdate`;
  - las lecturas `Weight`, `Current` e `IsHuman`;
  - el `static Enabled` y las funciones puras `RoleFor`, `End` y `Envelope`;
  - las constantes visuales.
- `Assets/SquashClash/Tests/EditMode/Visual/PointReactionPoseTests.cs` y su `.meta`.
- `Assets/SquashClash/Tests/PlayMode/ZPointReactionPoseTests.cs` y su `.meta`.
- `docs/validation/evidence/2026-12-01-reaccion-punto/red/`: los XML del RED y `NOTE.md`.

**Modificado:**
- `Assets/SquashClash/Runtime/App/PlaceholderPlayers.cs`: una línea en `Player` (`AddComponent<PointReactionPose>().Initialize(figure,isHuman)`). `Place`, `Apply`, `Capsule` y `OnDestroy` no cambian.

**No se tocan:**
- `RallyDirector.cs`, `AppBootstrap.cs` y `CharacterView.cs`;
- `PointEndFreeze.cs`, `RivalServeRitual.cs` y `RivalServeRitualView.cs`;
- `SwingView.cs`, `RallyHud.cs`, `Hud.uss`, `FirstRunFlow.cs` y `AudioScape.cs`;
- `RallyParams.cs`, `DefaultPreset.json` y los presets;
- `ProjectSettings/`, `DevPanel/` (salvo que P2 diga otra cosa) y ningún test existente;
- `scripts/*.sh` y `scripts/device.env`.

## 9. Preguntas para SC-Lead (resueltas el 1 dic, 10:16)

No se reabre lo ya decidido: pose muda, mismo gesto para estilos y niveles, y 0,8 s de tope visual.

1. **P1. ¿Qué pasa en un punto sin ganador?** — *Resuelta: (i), no reacciona nadie.*
   - *Evidencia:* `PointResult.Winner` es nulo cuando el punto se corta por `MaxShots` (`RallyDirector.cs:391`) o cierra sin reglas (`:482`). No suma a nadie y se repite desde el mismo cuadro (`:599-602`). Con tiempos humanos casi no ocurre (`:390`).
   - *Opciones:* (i) ninguna figura reacciona; (ii) las dos hacen la pose de perdedor.
   - *Recomendación:* **(i)**. Nadie ganó, así que no hay a quién mostrar ganando, y no se inventa un tercer gesto.
2. **P2. ¿Botón DEV para encenderla y apagarla?** — *Resuelta: (i), solo el `static Enabled`, sin botón.*
   - *Evidencia:* el congelado, el ritual, la pose de volea y la de cansancio tienen interruptor DEV. El encargo limita los archivos a `PlaceholderPlayers.cs` y la vista nueva, y un botón tocaría `DevPanel/`.
   - *Opciones:* (i) solo el `static Enabled` (encendido por defecto, sin recordarse), usado por las pruebas, sin botón; (ii) además un botón «Reacción al punto: sí/no» en el panel DEV.
   - *Recomendación:* **(i)** en esta PR. Si en el iPhone hace falta comparar con y sin, el botón es un PR chico aparte.
3. **P3. Pausas cortas: ¿mínimo visible y holgura antes del saque?** — *Resuelta: sí, `NeutralBeforeServe` 0,1 s y `MinSeconds` 0,3 s.*
   - *Evidencia:* con los valores por defecto la reacción siempre ocupa 0,1–0,9 s (§3.3). Las pausas cortas solo existen en pruebas o en partidas DEV con otros `RallyParams` (por ejemplo, `RestartSeconds=.5` o `.05` en `ZPointEndFreezeTests.cs:101`, `:134`).
   - *Propuesta:* `NeutralBeforeServe = 0,1` s (al menos 0,1 s en neutro antes del saque) y `MinSeconds = 0,3` s (por debajo se omite, para no mostrar un tirón). Las dos son constantes visuales, no umbrales.
   - *Recomendación:* **aceptar 0,1 y 0,3 s.** No afectan el juego por defecto y hacen que (c) se pueda verificar con un margen claro.
4. **P4. El sacador reacciona en su cuadro de saque.** — *Resuelta: (i), se acepta; se revisa en el iPhone.*
   - *Evidencia:* tras el congelado, el humano se teletransporta a su cuadro en la pausa de su saque (`RallyDirector.cs:625-630`), y la figura del rival se dibuja en el suyo en la pausa del rival (`:632-634`, `:636`). En ese momento empieza la reacción, así que la del sacador se ve en el cuadro y no donde terminó el punto.
   - *Opciones:*
     - (i) aceptarlo;
     - (ii) que el sacador no reaccione: rompe «mismo gesto» y deja sin pose a la mitad de los puntos;
     - (iii) retrasar el salto al cuadro: toca `RallyDirector`, queda fuera de alcance y obliga a AutoQA.
   - *Recomendación:* **(i)**, y mirarlo en el iPhone. Si se ve mal, se trata en otro PR sin ampliar este.

## 10. Aprobación

**Aprobado** el 1 dic 2026, 10:16 (hora de Chile), por SC-Lead, con la delegación de Rafael: criterios (a)–(g) tal como están en la spec `9d027e5`, sin cambios. P1–P4 como en §9 (resueltas). La fase roja (TDD) puede empezar. Esta aprobación no acepta etapas ni autoriza fusión o instalación (AGENTS §2, §7 y §8).
