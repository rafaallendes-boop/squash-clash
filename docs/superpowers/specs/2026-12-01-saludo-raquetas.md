# Saludo de raquetas al final del partido (RAL-191)

1 dic 2026. Base `main` `54ffd7e`. Solo spec: esta fase no implementa, no prueba, no aprueba ni fusiona. Roles, fusión e instalación según AGENTS §2, §7 y §8. Esta spec no cambia reglas, umbrales ni criterios existentes. Decisión de SC-Lead, ya tomada: es un **saludo mudo**, sin «buen partido» ni ningún texto en pantalla.

**Resultado de la comprobación previa (detalle en §5):**
- **La pose es viable sin rig.** La figura se posa por código en cada frame con piezas sueltas. La raqueta es un transform propio y el transform `Figure` se puede girar entero.
- **Hay un riesgo nuevo, y es bloqueante:** con la tarjeta de resultado tal como está, que el criterio (d) no deja tocar, los dos cuerpos quedan **enteros detrás de la tarjeta opaca** en los cuatro perfiles de iPhone. El saludo no se vería. Se pide decisión en P1 (§9).

Unidades: **u** son unidades del panel de UI Toolkit (lo que el USS llama `px`). **m** son metros de la cancha. «Espacio de la figura» es el espacio local de `CharacterView`: x lateral, y desde el piso, −z hacia el frontis.

## 1. Contexto y problema

Hoy, cuando termina el partido, los jugadores vuelven caminando a su posición de espera y se quedan mirando al frontis. En una cancha de verdad, los dos se giran y se saludan con la raqueta. RAL-191 pide ese gesto sin agregar pasos.

**Cómo están armados los cuerpos (`PlaceholderPlayers`).**
- Dos `GameObject`, `Human` y `Rival`, hijos de `PlaceholderPlayers` (`PlaceholderPlayers.cs:10`, `:25-26`, `:33-36`). Se exponen como `Human` y `Rival` (`:12-13`), y `AppBootstrap.Players` da acceso a ellos (`AppBootstrap.cs:60`).
- Cada uno lleva una cápsula de 1,80 m que ya no se dibuja (`forceRenderingOff`, `PlaceholderPlayers.cs:37-41`) y un hijo `Figure` con `CharacterView` (`:42-44`).
- `Place` y `Apply` escriben **solo `localPosition`** del padre (`:15-20`, `:27-28`). Nadie escribe su rotación. `Place` no hace nada durante el congelado de fin de punto (`:17`).
- El juego es dueño de la posición; `PlaceholderPlayers` solo dibuja (`:14`).

**Cómo está armada la figura (`CharacterView`).**
- «Una figura de piezas simples con color por vértice, posada en código en cada frame (IK de dos huesos para piernas y brazos) […] no tiene estado de juego, colisionadores, rigs ni Animator» (`CharacterView.cs:11-14`).
- Piezas, todas hijas directas del transform `Figure` (`:88-112`): `Torso`, `Head`, y por lado `Thigh`, `Shin`, `Shoe`, `UpperArm` y `Forearm` (`:102-108`). También `Racket`, que es **un transform propio con su malla** (`:109-110`), la sombra de contacto (`:111-112`) y la estela de la raqueta, un `LineRenderer` en espacio de mundo (`:114-117`).
- `Initialize` escribe solo `localPosition` de `Figure` (`:86`). La rotación de `Figure` no se escribe en ningún lado: en el archivo, `localRotation` aparece solo en el torso (`:332`), la cabeza (`:342`) y la raqueta (`:405`).
- **Giro del cuerpo.** El campo `yaw` (`:312`) rota el torso (`spine`, `:331-332`) y las caderas (`turn`, `:324`, `:350`). **No rota** la colocación de los pies (`:351`) ni los zapatos, a los que nunca se les escribe rotación (`:356`). Hoy `yaw` queda acotado: unos 62° por el desplazamiento (`:307-311`) más el giro del golpe (`:304`). La cabeza tiene su propio `headYaw`, que mira la pelota con tope de ±70° (`:336-342`).
- **Raqueta.** Su posición sale de `racketPosition`, en espacio de la figura. El destino lo elige una cadena de casos (`:363-398`): golpe del humano según `SwingView`, golpe del rival, preparación o descanso. Se suaviza (`:399`) y se aplica al transform `Racket` (`:404-407`). Las poses ya existentes son funciones de una línea (`RelaxedPose`, `ReadyPose`, `BackPose`, `HitPose`, `FollowPose`, `:129-137`; `VolleyBackPose`, `:68`). La cara de la raqueta mira a la cámara con un vector fijo, `ToCamera` (`:35`, `:403-405`).
- **Precedente de una pose que se impone al resto: `waitingToServe`** (`:249-256`). En la pausa del saque, la figura anula el desplazamiento y el golpe y fuerza `yaw=0` (`:312`) y `headYaw=0` (`:341`).
- **El humano lo maneja `SwingView` mientras no saca** (`swingDriven`, `:257`). En reposo copia la raqueta de `SwingView` sin suavizar (`preContactReference`, `:260`, `:381`, `:399`). El rig de `SwingView` cuelga del transform `Human`, hermano de `Figure` (`SwingView.cs:63`), y sus mallas están apagadas (`CharacterView.cs:261-265`).
- `LateUpdate` no hace nada durante el congelado (`:201-203`) y llama a `Animate`, que es **público** (`:211`) con un `dt` de tiempo real acotado a 0,05 s (`:206`). Los tests pueden llamar a `Animate(dt)` con un `dt` fijo.

**La fase `MatchOver` (`RallyDirector`).**
- `RallyPhase { Off, HumanReception, RivalReception, PointOver, MatchOver }` (`RallyDirector.cs:13`).
- Solo `EndPoint` entra en ella: `if(Match!=null&&Match.Finished)Phase=RallyPhase.MatchOver;` (`:603`). Requiere `Match`, así que solo hay `MatchOver` en un Partido.
- En el mismo `EndPoint`, los cuerpos reciben la orden de volver a su espera (`Human.MoveTo(context.WaitPosition(...))` y `Rival.MoveTo(RivalWait(),...)`, `:606-607`). Llegan con `BodyPhase.Waiting` (`PlayerBody.cs:5`, `:63`).
- En `MatchOver`, `Tick` sigue moviendo los cuerpos (`StepBodies`, `RallyDirector.cs:389`, `:412-423`; con la pelota muerta caminan al ritmo de siempre, `:418-420`) y los dibuja con `PlaceBodies` (`:395`, `:636`). No hay temporizador: la fase dura hasta que el jugador elige.
- `SkipWait` no actúa en `MatchOver` (`:161`). El congelado de 100 ms también corre al entrar en `MatchOver` (`:134`; `PointEndFreeze.cs:5-11`).
- Posiciones de espera: el humano en `T + (−0,40; 0)` y el rival en `T + (+0,40; 0…0,5)` según su estilo (`RallyContext.cs:82-84`, `RallyParams.cs:24`, `RivalAi.cs:88`). `T` está a 5,465 m del frontis (`RallyContext.cs:39`, `CourtDimensions.cs:8-10`).
- Los dos cuerpos quedan a 0,8–0,94 m uno del otro. Para mirarse, el humano tiene que girar entre 90° y 122°, y el rival entre 58° y 90°.

**La tarjeta de resultado (`RallyHud`).**
- Capa `match-result` (`.sc-result-layer`), hija de la raíz, que ocupa todo y no recibe toques (`RallyHud.cs:125`; `Hud.uss:235-240`, sin fondo).
- La tarjeta `match-result-card` mide 340 u de ancho (92 % como máximo), va **centrada** y tiene fondo `--plaster-card`, `rgb(248, 249, 248)`, **opaco** (`RallyHud.cs:126`; `Hud.uss:10`, `:242-253`).
- La capa empieza 8 u bajo el encabezado y llega al piso seguro (`RallyHud.cs:127`, `:551-553`).
- La muestra el mismo `Refresh` que ve `MatchOver` (`:545-548`). Entra con un fundido de 0,28 s, de opacidad 0 a 1 (`:58`, `:474-478`, `:568`).
- Toda la UI Toolkit se dibuja encima de la escena 3D. «Detrás de la tarjeta» quiere decir, literalmente, tapado por ella.
- Botones (`:137-140`): `match-result-rematch` «Revancha» (`rally.Rematch()`), `match-result-menu` «Volver al inicio» (`MenuRequested`) y, solo en DEV, `match-result-leave` «Práctica» (`:537`).
- Cada botón registra `UserEvents.Menu("result", name)` antes de su acción (`:343`). Se pueden tocar desde el primer `Refresh` de `MatchOver`, también durante el fundido.

**Revancha y «Volver al inicio».**
- `Rematch` (`RallyDirector.cs:239`): marcador a cero, `Match` nuevo y `BeginPoint()` en el acto. En `BeginPoint`, los cuerpos se colocan para el saque: el sacador en su cuadro y el restador en el cuarto trasero opuesto (`:258-259`, `:268-272`). El punto sale enseguida y `Phase` deja de ser `MatchOver`.
  - La **posición** de saque ya la pone el juego. Lo que el saludo no debe dejar es su **pose**: el giro de `Figure`, la raqueta arriba y el `yaw` interno.
- «Volver al inicio» llama a `FirstRunFlow.OpenMenu` (`FirstRunFlow.cs:77`, `:470-477`): `rally.StopMode()` (fase `Off`, `RallyDirector.cs:163-168`), reloj en pausa y pantalla `Menu`.

**Partido, Práctica y Rally.**
- **Práctica:** `rally.Active` es falso (`StopMode`, `RallyDirector.cs:166`).
- **Rally:** `StartMode` deja `Match=null` (`:142`), así que nunca llega a `MatchOver` (`:603`).
- **Partido:** `StartMatch` crea `Match` (`:150`). Lo usan el menú de inicio (`FirstRunFlow.cs:491-494`) y el botón DEV «Partido» (`RallyHud.cs:119`).
- En resumen: `rally.Active && rally.Phase==RallyPhase.MatchOver` solo es cierto al terminar un Partido.

## 2. Alcance y fuera de alcance

**Alcance (solo vista), sujeto a P1:**
- En `MatchOver` del Partido, las dos figuras se giran una hacia la otra y levantan la raqueta, en **1,2 s o menos**, detrás de la tarjeta de resultado. Sin texto.
- Con Revancha o «Volver al inicio», la pose del saludo desaparece en el primer frame.
- Pruebas nuevas de PlayMode con los criterios a–d.

**Fuera de alcance / prohibido:**
- Animaciones nuevas (clips, Animator), rig, huesos, poses de frustración, sonido y cualquier texto.
- La tarjeta de resultado, sus botones, su capa, su fundido y su posición (criterio d).
- Posiciones de los cuerpos: las sigue poniendo el juego. `RallyDirector`, `PlayerBody`, `PlaceholderPlayers`, `SwingView`, `RallyHud` y `FirstRunFlow` no se tocan.
- N2, `RallyParams`, umbrales, presets, `DefaultPreset.json`, la SimulationKey y los hashes de AGENTS §5.
- Tests existentes: no se editan. Si uno falla en la implementación, se registra y se para, sin reintentar y sin editarlo.
- `scripts/*.sh`, `scripts/device.env`, #126 y RallyIQ.

## 3. Diseño propuesto

Todo vive en la vista, dentro de `CharacterView.Animate` y de una clase estática nueva con la línea de tiempo, con el mismo patrón que `RivalServeRitual` (`RivalServeRitual.cs:6-12`): constantes, `Enabled` y `Reset`.

- **Cuándo.** `greeting = RacketGreeting.Enabled && rally!=null && rally.Active && rally.Phase==RallyPhase.MatchOver`. `rally` es el que `CharacterView` ya resuelve (`CharacterView.cs:143-146`).
- **Inicio.** Cuando terminó el congelado (que `LateUpdate` ya respeta, `:203`) y los dos cuerpos llegaron a su espera (`rally.Human.Phase` y `rally.Rival.Phase` en `BodyPhase.Waiting`). Ver P2.
- **Reloj del saludo.** Un `greetClock` de presentación que avanza con el `dt` de `Animate`, igual que `strokeClock` (`:246`). No es un reloj de juego. Con el juego en pausa, `dt` es 0 (`:205-206`), aunque en `MatchOver` no hay pausa del jugador (`FirstRunFlow.cs:456`).
- **Línea de tiempo (la fija la implementación dentro de la cota):**
  - de 0 a 0,45 s, giro y raqueta arriba (subida suave, como `Smooth`, `:208`);
  - hasta 0,85 s, se sostiene arriba;
  - hasta **1,2 s como máximo**, baja la raqueta al descanso.
  - Después, las figuras quedan quietas, mirándose, con la raqueta en descanso (ver P3). `RacketGreeting.Seconds ≤ 1,2` es una constante.
- **Giro.**
  - Se gira el **transform `Figure`** (el propio `CharacterView`): `transform.localRotation = Quaternion.Euler(0, w·yawToOther, 0)`, con `w` el peso del giro (0 a 1). `yawToOther = atan2(−dx, −dz)`, con la misma convención que `travelYaw` (`:309`). `(dx, dz)` va del padre propio (`transform.parent.position`, `:214`) al padre del otro (`app.Players.Human/Rival`, `AppBootstrap.cs:60`).
  - *Por qué `Figure` y no `yaw`:* `yaw` no rota pies ni zapatos (`:351`, `:356`). Con 90°–122° las piernas se cruzarían. Girar `Figure` mueve juntas todas sus piezas, que son hijas directas (`:88-112`).
  - *Por qué `Figure` y no el padre `Human`:* del padre cuelga el rig de `SwingView` (`SwingView.cs:63`), que no se toca.
  - Lo que se calcula en espacio de la figura sigue funcionando, porque usa `transform.InverseTransformPoint` (`:191`, `:338`, `:377`). La estela usa `TransformPoint` (`:449`).
  - Mientras dura el saludo, `yaw` y `headYaw` tienden a 0, como hace `waitingToServe` (`:312`, `:341`), y la cabeza no sigue la pelota. Así el giro no se suma dos veces y la cabeza mira al otro jugador.
- **Raqueta arriba.**
  - Un caso nuevo, **el primero** de la cadena de destino (`:374-398`): `target = Lerp(rest, GreetPose(holds), r)`, con `r` el peso de la raqueta (0 a 1).
  - `GreetPose` es una función de una línea en el estilo de las que ya existen (`:129-137`, `:68`): la cabeza de la raqueta por encima de la cabeza del jugador, del lado de la mano que la sostiene (`holds`, `:298`). Su valor exacto lo fija la implementación y lo comprueba el criterio (a).
  - Mientras dura el saludo, `swingDriven` es falso para el humano (`:257`). Así no copia la raqueta de `SwingView` (`:381`, `:399`), y el brazo la sigue con el IK existente (`:410-439`).
  - Es un destino más para un transform que ya existe. No es un rig, ni un hueso, ni un clip.
- **Salida (criterio b).** En el primer `Animate` con `greeting` falso (Revancha → `BeginPoint`; «Volver al inicio» → `StopMode`):
  - `Figure.localRotation = identity`, `greetClock = -1` y peso 0;
  - `racketPosition` salta al descanso de ese frame, sin suavizado, igual que `Initialize` lo pone en `RelaxedPose` (`:118`);
  - `yaw` y `headYaw` en 0.
  - La posición la pone el juego en ese mismo frame (`PlaceholderPlayers.Place`).
- **Lecturas para tests:** `CharacterView.Greeting` (bool) y `CharacterView.GreetWeight` (0 a 1), como las que ya existen (`:56-74`).
- **Sin cambios en** `RallyHud`, `FirstRunFlow`, `RallyDirector`, `PlaceholderPlayers` ni `SwingView`. El saludo no crea elementos de UI ni texto.

## 4. Criterios de aceptación (a–d)

PlayMode, partido real con `RallyDirector.StartMatch` llevado a `MatchOver`, como en los tests de partido existentes. La línea de tiempo se avanza con `CharacterView.Animate(dt)` (`:211`) y un `dt` fijo (por ejemplo, 1/60 s). Medidas en espacio de la figura salvo que se diga otra cosa.

- **(a) Solo en `MatchOver` del Partido, y dura 1,2 s o menos.**
  - En `MatchOver`, tras el congelado y con los dos cuerpos en `Waiting`, las dos figuras tienen `Greeting` verdadero.
  - En algún frame de `[0; 1,2] s` desde el inicio del saludo, se cumplen las dos cosas:
    - el frente de cada `Figure` (su −z en mundo) queda a ≤ 15° de la dirección horizontal hacia el otro jugador;
    - el centro de la cabeza de la raqueta (`Racket` en mundo) queda por encima de la parte de arriba de la cabeza del jugador (`Head.position.y` + 0,17 m).
  - A partir de **1,2 s** desde el inicio, la pose ya no cambia entre frames: los transforms `Figure`, `Torso`, `Head` y `Racket` quedan iguales con ≤ 1e-4 m y ≤ 0,1°.
  - En **Práctica** (`Active` falso), en **Rally** (`StartMode`, en `PointOver` y en recepción) y en `PointOver` de un Partido sin terminar, `Greeting` es falso. La rotación de `Figure` sigue siendo la identidad en todos los frames.
- **(b) Con Revancha, los cuerpos vuelven a su posición de saque, no a mitad del saludo.**
  - Se pulsa `match-result-rematch` en tres momentos: primer frame del saludo, a mitad (0,6 s) y después de 1,2 s.
  - En el primer frame que sigue, para las dos figuras:
    - `Greeting` es falso y `GreetWeight` es 0;
    - `Figure.localRotation` es la identidad;
    - la cabeza de la raqueta queda por debajo de la parte de arriba de la cabeza;
    - el transform padre de cada figura está en la posición del cuerpo simulado (`rally.Human.Position` y `rally.Rival.Position`), que es la de saque de `BeginPoint` (`RallyDirector.cs:269-272`).
  - Lo mismo con «Volver al inicio»: `Greeting` falso y rotación identidad.
- **(c) No agrega tiempo ni toques antes de Revancha o «Volver al inicio».**
  - En el **primer frame** de `MatchOver`, con el saludo habilitado, un solo clic en `match-result-rematch` deja la fase fuera de `MatchOver` con el marcador en 0–0, en ese mismo frame.
  - Lo mismo a mitad del saludo (0,6 s).
  - Con un solo clic en `match-result-menu`, `FirstRunFlow.Screen` queda en `Menu`.
  - Cada clic deja **un solo** evento de menú `result`, sin eventos extra.
  - El saludo no cambia `rally.Phase` ni `PointsPlayed`, no crea botones y no consume toques: la cantidad de `Button` visibles en el panel es la misma con el saludo habilitado y deshabilitado.
- **(d) La tarjeta y sus botones no cambian.**
  - Se compara el mismo `MatchOver` con `RacketGreeting.Enabled` verdadero y falso, en los cuatro perfiles de `ZDeviceFixture.Phones`. Son iguales:
    - el `worldBound` de `match-result-card` y de sus botones (holgura 0,5 u);
    - el texto, `display` y `enabledSelf` de `match-result-rematch`, `match-result-menu` y `match-result-leave`;
    - la opacidad de la tarjeta en cada frame del fundido.
  - El saludo no agrega ningún `VisualElement` ni `Label` al panel.

## 5. Riesgo de la pose sin rig, y un riesgo nuevo de visibilidad

**Pose sin rig: viable** (evidencia en §1):
- **Girar el cuerpo:** sí. `Figure` es un transform cuyas piezas son hijas directas (`CharacterView.cs:88-112`) y su rotación no la escribe nadie (`:86`; `localRotation` solo en `:332`, `:342`, `:405`). Girarlo mueve juntos el torso, las piernas, los zapatos, la raqueta y la sombra. El `yaw` interno no sirve para 90°–122°, porque no rota pies ni zapatos (`:351`, `:356`).
- **Levantar la raqueta:** sí. `Racket` es un transform propio con su malla (`:109-110`), y su destino lo elige código, no un rig (`:363-407`). El brazo la sigue con el IK existente (`:410-439`). La raqueta no está horneada con el brazo ni con el cuerpo.
- **Cómo vuelve con Revancha:** se restablecen la rotación identidad de `Figure`, el descanso de la raqueta y `yaw`/`headYaw` en 0, en el primer frame fuera de `MatchOver` (§3). La posición de saque ya la pone el juego.

**Riesgo nuevo, bloqueante: los dos cuerpos quedan detrás de la tarjeta opaca.**

Medido leyendo el código, sin Unity, con la misma cámara y los mismos paneles que la spec de «Seguir» (`2026-12-01-seguir-pulgar.md` §5).
- **Cámara:** en (3,2; 8; 14,75), mirando a (3,2; 0,4; 0), con FOV vertical de 90° (`CourtCameraRig.cs:19-21`; `DefaultPreset.json:58-72`; `camera.mode` 0, fija, `:183`).
- **Cuerpos:** caja de cada uno a ±0,45 m en x, ±0,30 m en z y 0 a 2,05 m de alto (raqueta arriba incluida), en las esperas del humano y de los tres estilos de rival.
- **Tarjeta:** centrada en la capa (8 u bajo el encabezado → piso seguro). Se probaron un encabezado de 90 a 160 u y una tarjeta de 233 a 305 u de alto (estimado con los estilos: marcador de 52 px, botones de 46 u, rellenos; `Hud.uss:242-260`).
- **Comprobación:** el borde de la cancha y el pie del frontis dan lo mismo que en «Seguir» (673 y 431 u en el Mini; 610 u de borde en el SE).

| Perfil | Cuerpos x (u) | Cuerpos y (u) | Tarjeta x (u) | Tarjeta y (u), rango de los casos | ¿Tapados enteros? |
|---|---|---|---|---|---|
| SE | 183–245 | 413–493 | 45–385 | 279–619 (el más chico: 350–583) | Sí, en los 4 casos |
| Mini | 160–228 | 456–544 | 25–365 | 327–667 (el más chico: 398–631) | Sí, en los 4 casos |
| Pro | 160–228 | 457–545 | 25–365 | 333–673 (el más chico: 404–637) | Sí, en los 4 casos |
| ProMax | 160–228 | 456–544 | 25–365 | 330–670 (el más chico: 401–634) | Sí, en los 4 casos |

**Conclusión:**
- Con la tarjeta tal como es, que (d) no deja cambiar, **el saludo queda tapado en los cuatro perfiles**.
- Solo se vería mientras la tarjeta entra en fundido (0,28 s, `RallyHud.cs:58`). Los primeros 0,1 s de ese fundido son el congelado, en el que la figura no se mueve. Además, el saludo espera a que los cuerpos lleguen a su espera.
- Para que se vea habría que mover la tarjeta, hacerla translúcida o retrasarla. Lo primero y lo segundo contradicen (d) y el «fuera de alcance»; lo tercero contradice (c).
- Esto equivale al riesgo del plan («si no se puede, el ítem se cae del día»), aunque la causa no es el rig.
- Es una estimación de geometría: la prueba de (a) no mide la oclusión. Ver P1 para confirmarlo sin costo.

## 6. Qué se prueba sin iPhone y qué con iPhone

**Sin iPhone.** Gates oficiales en el Mac del PO, una corrida de cada uno, un solo Unity a la vez (AGENTS §3). Esta fase no los corre.

| Gate | Qué cubre |
|---|---|
| `./scripts/test.sh editmode` | Nada de a–d (es vista, y el ensamblado de EditMode es de Core). Cuida que `RallyParams`, los defaults, la SimulationKey y los hashes de §5 no cambien, y que no haya errores CS. |
| `./scripts/test.sh playmode` | **a–d**, en un archivo nuevo (por ejemplo, `ZRacketGreetingTests.cs`; (d) sobre `ZDeviceFixture`, en los 4 perfiles). También que sigan en verde `ZCharacterViewTests`, `ZCharacterFeelTests`, `ZFirstRunMatchFlowTests`, `ZMatchCardTests`, `ZDeviceLayoutTests`, `ZRivalServeRitualTests` y `ZTiredPoseTests`. |
| `./scripts/check-release.sh` | **Sí.** Los perfiles dev y prod se construyen bien. El saludo entra en las dos, porque no depende de `SQUASH_DEV`. |
| `./scripts/autoqa.sh mvp` | **No aplica.** El cambio no toca timing (`SimClock`/`ClockMap`), gesto (`GesturePreview`, `TouchInputAdapter`, M2-4) ni contrato (`ShotController`, contacto). Vive en `CharacterView.LateUpdate`/`Animate`, que solo lee estado. AutoQA corre sin vistas (`PointEndFreeze.cs:8`). Si la implementación tuviera que tocar `RallyDirector`, `ShotController` o el reloj, AutoQA pasa a ser obligatorio y se declara. |

Si un test existente falla, se registra y se para, sin reintentar y sin editarlo (AGENTS §2, §3).

**Con iPhone** (después de fusionar en `main`, en una ventana coordinada según AGENTS §8; esta fase no instala):
- si el saludo **se ve** o queda tapado por la tarjeta (§5);
- si se ve, que se lea como saludo y no como un golpe, y cómo queda la raqueta con la cara fija hacia la cámara (`ToCamera`, `CharacterView.cs:35`) cuando la figura está girada;
- que no estorbe la tarjeta ni demore Revancha o «Volver al inicio».

## 7. Reglas de AGENTS que aplican

- **§2:**
  - un incremento = una rama/worktree y una PR; commits pequeños;
  - ante un defecto o sorpresa, registrar y detenerse;
  - fusión con head exacto, merge commit con segundo padre = head aprobado, `--match-head-commit` y worktrees retirados sin `--force`;
  - autonomía de fusión con revisión aprobada y puertas en verde;
  - el front lo hace Claude con `/frontend-design`; si implementa Claude, lo hace con Sonnet y su revisión no es independiente: se declara, y la revisión cruzada la hace Codex.
- **§3:**
  - no modificar spec, escenarios, umbrales ni criterios para pasar;
  - TDD con `scripts/test.sh`, con RED válido por aserción y luego GREEN;
  - no declarar éxito con cero tests ni con XML viejo;
  - el gate oficial de PlayMode es el Mac del PO;
  - AutoQA solo si se toca timing, gesto o contrato (aquí no, §6);
  - un solo Unity a la vez (`pgrep` con `[U]nity.app/...`);
  - AX-1: coordenadas y cámara conservadas (el saludo no mueve cuerpos ni cámara);
  - código en inglés, documentación en español;
  - sin abstracciones fuera de la necesidad;
  - no versionar `scripts/device.env`, logs ni builds.
- **§4:** no se tocan zonas protegidas (timing, contrato de contacto, reloj, física P2, solver, M2-4, `DefaultPreset.json`, SimulationKey). El reloj del saludo es de presentación, como `strokeClock`, no de juego.
- **§5:** los hashes vigentes no cambian.
- **§7:** aceptar etapas, umbrales y criterios es exclusivo del PO. Esta spec solo propone criterios nuevos para este ítem.
- **§8:** sin ventana coordinada con Rafael no hay build ni instalación.
- **Encargo:** no tocar `scripts/*.sh`, `scripts/device.env`, #126, RallyIQ ni otros worktrees.

## 8. Archivos que se tocarían (fase de implementación, solo si P1 sigue adelante)

- `Assets/SquashClash/Runtime/Visual/CharacterView.cs`: condición del saludo, giro de `Figure`, caso nuevo de la raqueta al principio de la cadena (`:374`), `GreetPose`, salida limpia y las lecturas `Greeting`/`GreetWeight`.
- Nuevo: `Assets/SquashClash/Runtime/Visual/RacketGreeting.cs` (con su `.meta`): constantes de la línea de tiempo, `Enabled` y `Reset`, como `RivalServeRitual.cs`.
- Nuevo: `Assets/SquashClash/Tests/PlayMode/ZRacketGreetingTests.cs` (con su `.meta`): criterios a–d.

No se tocan `PlaceholderPlayers.cs`, `RallyDirector.cs`, `RallyHud.cs`, `Hud.uss`, `FirstRunFlow.cs`, `SwingView.cs`, `ZDeviceFixture.cs` ni ningún test existente.

## 9. Preguntas para SC-Lead

1. **(Bloqueante) Con la tarjeta como está, el saludo queda tapado en los cuatro perfiles (§5).**
   - *Opciones:*
     - (i) el ítem se cae del día y vuelve al backlog con esta nota;
     - (ii) se implementa igual, sabiendo que casi no se ve;
     - (iii) se cambia la tarjeta (posición o transparencia). Contradice (d) y el alcance, y necesita una decisión nueva;
     - (iv) se retrasa la tarjeta. Contradice (c).
   - *Recomendación:* **(i)**. Antes, si quieres confirmarlo sin costo, Rafael puede mirar en el iPhone, al terminar cualquier partido con la build instalada, si los dos jugadores asoman alrededor de la tarjeta. Si alguno asoma, se reabre con esa evidencia.
2. **Cuándo empieza el saludo.** En `MatchOver`, los cuerpos siguen volviendo a su espera (`RallyDirector.cs:606-607`, `:418-420`).
   - *Opciones:* (i) cuando los dos llegan (`BodyPhase.Waiting`); (ii) apenas termina el congelado, girando mientras caminan.
   - *Recomendación:* **(i)**. Con la figura girada, el paso, que usa la dirección de marcha en mundo (`CharacterView.cs:318`, `:351`), saldría torcido. La cota de 1,2 s cuenta desde ese inicio.
3. **Qué queda después de 1,2 s.**
   - *Opciones:* (i) quietos, mirándose, con la raqueta en descanso; (ii) vuelven a mirar al frontis.
   - *Recomendación:* **(i)**. Volver al frontis sería otro movimiento y alargaría el saludo más allá de 1,2 s.
4. **Interruptor.** `RacketGreeting.Enabled` (por defecto, sí) para que (d) compare con y sin saludo.
   - *Recomendación:* **solo estático, para tests**, sin interruptor en el panel DEV. No se pidió y es una cosa menos que mantener.
5. **Partidos de Demo y el «Partido» DEV.** Llegan a `MatchOver` igual que el del menú.
   - *Recomendación:* que también saluden. Es la misma fase, y distinguirlos agregaría una condición sin valor para el jugador.

## 10. Aprobación

_Pendiente._ Esta fase no aprueba, no acepta la etapa ni autoriza fusión o instalación (AGENTS §2, §7 y §8).
