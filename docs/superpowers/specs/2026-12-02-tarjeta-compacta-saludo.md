# Tarjeta final compacta, saludo con raqueta y línea de resumen (RAL-191)

2 dic 2026. Base `main` `8673d65` (#135). **Solo spec**: esta fase no implementa, no corre Unity, no abre PR, no fusiona ni instala. Roles, fusión e instalación según AGENTS §2, §7 y §8. No cambia reglas, umbrales, criterios ni specs aprobadas.

**Decisiones ya tomadas (se citan, no se reabren):**
- Plan del día, aprobado por Rafael el 1 dic 22:37: «Tarjeta final compacta y saludo con raqueta (RAL-191), con Claude. Necesita spec. Se ajusta según lo que Rafael vea en la build 1323».
- Candidato B de la tanda 2: «al terminar, la tarjeta baja y se achica, los jugadores se saludan con la raqueta (RAL-191) y una línea dice cómo se ganaron los puntos (largo/corto, golpe ganador o error), con datos de point-end».
- SC-Lead: el saludo es **mudo**, sin «buen partido» ni texto.

**Qué propone esta spec, en corto:**
- **3 PR, en este orden:** (1) tarjeta compacta abajo; (2) saludo; (3) línea de resumen.
- La tarjeta baja al borde seguro inferior y se achica de unas 323 u a unas 163 u. Con eso los dos cuerpos quedan **a la vista** en los 4 perfiles, que era el bloqueo P1 del saludo.
- El saludo conserva el gesto de `8b40c3b`, pero cambia su implementación: una vista aparte, como `PointReactionPose` (#133), sin tocar `CharacterView`. También se corrige uno de sus criterios (§4.3).

Unidades: **u** son unidades del panel de UI Toolkit (lo que el USS llama `px`); **pt**, puntos de iOS; **m**, metros de la cancha. Citas `archivo:línea` sobre `8673d65`. Rutas cortas: `RallyHud.cs` y `RallyDirector.cs` en `Runtime/Rally/`; `Hud.uss` en `Runtime/Resources/Visual/`; `CharacterView.cs` en `Runtime/Visual/`; `PlaceholderPlayers.cs`, `PointReactionPose.cs` y `SafeAreaLayout.cs` en `Runtime/App/`; los tests, en `Tests/PlayMode/`.

## 1. Contexto

### 1.1 La tarjeta de `MatchOver` hoy

- **Capa** `match-result` (`.sc-result-layer`), hija de la raíz. No recibe toques, ocupa todo, centra su contenido y no tiene fondo (`RallyHud.cs:125`; `Hud.uss:235-240`). Su `top` se fija 8 u bajo el encabezado al aparecer (`RallyHud.cs:574-575`) y abajo respeta el área segura (`:127`; `SafeAreaLayout.cs:46`).
- **Tarjeta** `match-result-card` (`RallyHud.cs:126`): 340 u de ancho, 92 % como máximo, relleno de 16 u (12 abajo), filo superior de 6 u y fondo `--plaster-card`, **opaco** (`Hud.uss:10`, `:242-253`).
- **La clase `.sc-result-card` la comparte la tarjeta de pausa** (`FirstRunFlow.cs:433`). Cambiar esa regla cambiaría la pausa.
- **Contenido, en orden** (`RallyHud.cs:128-140`): `kicker` (VICTORIA/DERROTA), `title`, `score` (52 px), `last` («Último punto: …»), `duration`, `longest`, `highlight` («Golpe del partido»), `record` («¡Nuevo récord! …», que incluye «Mejor racha» y «Racha de puntos», `PersonalRecords.cs:64`, `:77`), la nota fija «PAR a 7 · diferencia de 2» (sin nombre) y la fila de botones de 46 u (`Hud.uss:258-260`): «Revancha» o «Revancha 5–7», «Volver al inicio» y, solo en DEV, «Práctica» (`RallyHud.cs:559`).
- **No hay «Seguir» en esta tarjeta.** «Seguir» existe solo en `PointOver` (`RallyHud.cs:159`, `:561`) y hay un test que exige que esté oculto en `MatchOver` (`ZSeguirThumbTests.cs:104-106`). Los botones de la tarjeta son «Revancha» y «Volver al inicio».
- **Entrada:** fundido de 0,28 s con escala de 0,88 a 1 (`RallyHud.cs:58`, `:474-478`, `:590`). Los botones se pueden tocar desde el primer `Refresh`.
- Toda la UI se dibuja encima de la escena 3D: «detrás de la tarjeta» es, literalmente, tapado.

### 1.2 Tamaño y opacidad en los 4 perfiles (estimado, sin Unity)

**Método.** Perfiles de `ZDeviceFixture.cs:30-36`; panel 390×844 con `match` 0,5 (`AppPanelSettings.asset:21-29`); cámara (3,2; 8; 14,75) que mira a (3,2; 0,4; 0) con FOV vertical de 90° (`CourtCameraRig.cs:19-21`; `DefaultPreset.json:58-72`). La proyección reproduce el borde de la cancha (610,1 / 673,1 / 674,5 / 673,4 u) y el pie del frontis de la spec de «Seguir» (§5). El alto de la tarjeta sale de las fuentes Rubik reales y de un dato medido: una línea de 14 px ocupa 24,2–25,1 u, y 40,7–42,2 u si corta en dos (diagnóstico de `ZStrokeOfTheMatchLayoutTests.cs:48`, corrida del 30 nov sobre `4de35fe`; las reglas `.sc-result-*` no cambiaron desde entonces). Encabezado de jugador: 200 u de alto (medido en la captura `docs/visual/2026-11-18-menu-visual/after/11-match-over-prod.png`).

| | SE | Mini | Pro | ProMax |
|---|---|---|---|---|
| Panel (u) | 430,2×765,2 | 389,9×844,2 | 389,1×846,0 | 389,7×844,7 |
| Área segura y | 0–765 | 52–809 | 60–813 | 53–814 |
| Cuerpos en espera, y (caja con raqueta arriba, 3 estilos) | 406–496 | 448–548 | 449–549 | 448–548 |
| Cuerpos en espera, x | 169–259 | 145–243 | 144–243 | 145–243 |
| **Tarjeta hoy, x** | 45–385 | 25–365 | 25–365 | 25–365 |
| **Tarjeta hoy, y** (sin récord ni golpe, jugador) | 326–659 | 373–696 | 379–702 | 376–699 |
| ¿Tapa los dos cuerpos enteros? | Sí | Sí | Sí | Sí |
| Opacidad | 1 tras 0,28 s | 1 | 1 | 1 |
| **Espacio libre** entre los cuerpos y el piso seguro − 8 u | **261** | **252** | **256** | **257** |

- En DEV la tarjeta es más alta: los tres botones no caben en una fila (≈366 u frente a 308 u de contenido).
- `8b40c3b` había estimado 233–305 u de alto. Esta medición da más (≈323 u sin récord), porque usa el alto real de las etiquetas. **La conclusión es la misma: los cuerpos quedan tapados en los 4 perfiles.**
- Los números de esta tabla son una estimación; el test de PR 1 los mide de verdad.

### 1.3 Qué dejó la spec del saludo (`8b40c3b`)

`git show origin/feat/saludo-raquetas:docs/superpowers/specs/2026-12-01-saludo-raquetas.md`, sobre `54ffd7e`, con la aprobación **pendiente**:
- La pose es viable sin rig: giro del cuerpo y raqueta arriba, en 1,2 s o menos, solo en `MatchOver`.
- **P1, bloqueante:** con la tarjeta actual los dos cuerpos quedan enteros detrás de ella. Su criterio (d) no dejaba tocar la tarjeta. Este candidato sí la cambia, en un PR previo.
- P2–P5 siguen abiertas, con su recomendación (§10).

### 1.4 Qué cambió en `main` desde `54ffd7e`

- **`PointReactionPose` (#133)**: pose muda en `PointOver`, en un componente propio por figura que corre **después** de `CharacterView` (`[DefaultExecutionOrder(50)]`, `PointReactionPose.cs:13`) y escribe solo piezas hijas (`:108-130`). Se engancha con una línea en `PlaceholderPlayers.cs:45`. En `MatchOver` no actúa (`:66`, `:86`).
- **`point-end` (#131)**: `PointEndFields.Cause/Bounce` (`Core/Rally/PointEndFields.cs:10-23`) y `PointRules.ShotBounce` (`PointRules.cs:99`).
- **Racha de puntos (#134)**: `PointStreak` y una quinta parte posible en la línea de récord.

## 2. Alcance y división en PR

| PR | Qué | Depende de | Rama sugerida |
|---|---|---|---|
| **1** | Tarjeta compacta abajo. Vale por sí sola: se ve la cancha y a los jugadores al terminar. | — | `feat/tarjeta-compacta` |
| **2** | Saludo con raqueta. | PR 1 fusionado | `feat/saludo-raquetas-2` |
| **3** | Línea de resumen «cómo se ganaron los puntos». | PR 1 fusionado | `feat/resumen-puntos` |

PR 2 y PR 3 no comparten archivos. Van en serie por «un solo Unity» (AGENTS §3) y, si hay que recortar el día, se cae primero PR 3.

**Fuera de alcance / prohibido en los tres:**
- N2, `RallyParams`, umbrales, presets, `DefaultPreset.json`, SimulationKey, hashes de AGENTS §5.
- Tests existentes, specs aprobadas, escenarios, tolerancias, oráculos. Si un test existente falla, se registra y se para, sin reintentar y sin editarlo.
- `RallyDirector.cs`, `SwingView.cs`, `PlayerBody.cs`, `SafeAreaLayout.cs`, `FirstRunFlow.cs`, `CharacterView.cs`, `PointReactionPose.cs`.
- Encabezado, tarjeta de pausa, banner, árbitro, «Seguir», nota del golpe, cámara (AX-1).
- Textos existentes, sonido, botones nuevos, pasos o toques nuevos. La tarjeta sigue opaca y aparece desde el primer `Refresh` de `MatchOver`.
- Las líneas de métricas: byte a byte iguales.
- `scripts/*.sh`, `scripts/device.env`, #126, RallyIQ.

## 3. PR 1: tarjeta compacta

### 3.1 Posición y tamaño

- **Ancho:** 92 % del panel (SE 395 u; Mini, Pro y ProMax 358 u). Sobran 16–17 u a cada lado; un test existente exige ≥ 8 (`ZStrokeOfTheMatchLayoutTests.cs:76`).
- **Posición:** centrada en horizontal y **pegada abajo**: su borde inferior va 8 u sobre el piso seguro. Crece hacia arriba. El `top` de la capa no cambia, así que nunca cubre el encabezado.
- **Solo en DEV:** `dev-toggle` mide 40×28 u y flota en la esquina inferior derecha (`DevPanelView.cs:55`, `:87`), encima de la tarjeta. Si está visible, el borde inferior sube hasta 4 u sobre él (≈38 u sobre el piso seguro), con la misma idea que `PlaceNext` usa para `dev-bar` (`RallyHud.cs:414-430`). Con el panel DEV abierto no se mide, igual que en «Seguir».
- **Caso extremo:** con los cinco récords a la vez la tarjeta crece hacia arriba y puede tapar los pies (criterio c).

Altos estimados con el diseño de §3.2 (Pro; el SE suma ≈4 %):

| Contenido | Alto | Caja y, jugador | Caja y, DEV |
|---|---|---|---|
| Sin golpe ni récord | 163 | 642–805 | 612–775 |
| + golpe del partido + récord en 1 línea | 199 | 606–805 | 576–775 |
| + golpe + 4 récords (primer partido ganado, 3 líneas) | 230 | 575–805 | 545–775 |
| + golpe + 5 récords (4 líneas) | 245 | 560–805 | 530–775 |
| Lo anterior + línea de resumen de PR 3 | 264 | 541–805 | 511–775 |

**Margen justo, declarado:** con la línea de PR 3, el caso de 4 récords mide ≈249 u (≈259 en el SE) frente a 252 u libres en el Mini y 261 en el SE. La caja de cuerpos usada es holgada (raqueta extendida); en espera terminan entre 4 y 18 u más arriba. Si al medir no cabe, se registra y se para: no se cambia el criterio.

Los cuerpos terminan en y ≤ 549 en el Pro. Por perfil, la caja sin golpe ni récord queda en y ≈ 587–757 (SE), 637–800 (Mini), 642–805 (Pro), 642–805 (ProMax).

### 3.2 Contenido y disposición

Todo lo que hay hoy se conserva, con los mismos nombres y textos, salvo la nota fija (Q3):

1. **Cabecera en una fila:** a la izquierda `kicker` (12 px) sobre `title` (18 px); a la derecha `score` (40 px). «¡Ganaste el partido!» mide 179 u a 18 px y quedan 188 u con el marcador más ancho probable («12 – 10», 134 u).
2. `match-result-last`, una línea.
3. `duration` y `longest` **en la misma fila** (100 + 175 u de 330); si no caben, cortan a dos.
4. `highlight`, una línea: 311 u, que hoy corta en 308 u de contenido y pasa a caber en 330.
5. `record`, 13 px en vez de 14.
6. Botones: los mismos, **46 u de alto**, crecen para llenar la fila («Revancha» primero, en rojo). Relleno lateral de 8 u y margen de 1 u para que los tres de DEV quepan en una fila (≈324 u de 330). En DEV con «Revancha 10–12» puede cortar a dos filas: se acepta.

**Cómo, en código:**
- Una clase **nueva** `sc-result-card--compact`, solo en `match-result-card`, y sus descendientes; `.sc-result-card` **no se toca**, porque la usa la pausa. En la capa, `sc-result-layer--compact` con `justify-content: flex-end`.
- La tarjeta pasa a fila con corte (`flex-direction: row; flex-wrap: wrap`), y cada línea ocupa el 100 % salvo `duration` y `longest`. Así `longest`, `highlight` y `record` siguen siendo **hijas directas y consecutivas** de la tarjeta, como exige `ZStrokeOfTheMatchTests.cs:78`.
- Las etiquetas de la tarjeta compacta pierden el relleno vertical por defecto (≈7,6 u por línea). Cada una sigue midiendo al menos su tamaño de letra (`ZDeviceFixture.cs:138`).
- Rubik y colores, los de hoy (`ZUiLookTests.cs:37`). Sin tipografía ni color nuevos. El diseño fino lo hace Claude con `/frontend-design` dentro de estos límites.
- **Sin transición** de la tarjeta grande a la chica (Q1): aparece ya compacta, con el fundido de 0,28 s que existe.
- Textos en español neutro con «tú»; ninguno nuevo en este PR.

Archivos: `RallyHud.cs` (construcción de la tarjeta y margen inferior), `Hud.uss`, y nuevo `Tests/PlayMode/ZCompactResultCardTests.cs`.

### 3.3 Tests existentes que acotan el diseño (no se editan)

`ZDeviceLayoutTests.cs:145-148` y `AssertFits` (`ZDeviceFixture.cs:125-153`); `ZStrokeOfTheMatchLayoutTests`; `ZStrokeOfTheMatchTests.cs:70-79`; `ZPointStreakLayoutTests.cs:110-156`; `ZMatchCardTests`; `ZRecordsTests.cs:101-116`; `ZRallyHudTests.cs:166-175`; `ZRallyHudFeelTests.cs:141-156`; `ZFirstRunMatchFlowTests.cs:63-89`; `ZUiLookTests`; `ZSeguirThumbTests.cs:104-106`; `ZDeviceLifecycleTests.cs:126-130`.

### 3.4 Criterios de aceptación de PR 1

PlayMode, los 4 perfiles de `ZDeviceFixture.Phones`. Partido de Demo llevado a `MatchOver`, como en `ZDeviceLayoutTests.cs:145`, y luego hasta que `rally.Human.Phase` y `rally.Rival.Phase` son `Waiting`. **Caja de un cuerpo** = las esquinas de `MeshRenderer.bounds` de las piezas de su `Figure` (sin `Contact shadow` ni la estela), proyectadas con `Camera.main` al panel igual que `RallyHud.cs:233-238`.

- **(a) Abajo y más chica.** La tarjeta queda centrada (≤ 0,5 u); su borde inferior, a 8 u del piso seguro (±1 u) con `dev-toggle` oculto, o por encima de `dev-toggle` si está visible; su ancho, en el 92 % del panel (±1 u).
- **(b) Se ven los dos cuerpos enteros.** Las dos cajas no se cruzan con `match-result-card` ni con `boot-header`, con los tres estilos de rival (`rally.StyleOverride`, `RallyDirector.cs:63`) y estos contenidos: (b1) el del partido; (b2) golpe más largo + récord de una línea; (b3) golpe más largo + los 4 récords del primer partido ganado. Vista de jugador (`DevTools` apagado, `dev-toggle` oculto). En DEV con `dev-toggle` visible se exige (b1) y (b2).
- **(c) Caso extremo.** Con `FiveRecords` (`ZPointStreakLayoutTests.cs:13`) y el golpe más largo, en vista de jugador, la tarjeta no cubre `Torso`, `Head` ni `Racket` de ninguno. Puede cubrir piernas y pies.
- **(d) Área segura y contenido.** `AssertFits("match-result", …)` pasa con (b1), (b2), (b3) y (c). Siguen visibles `kicker`, `title`, `score`, `last`, `duration`, `longest` y los botones, y `highlight` y `record` cuando tienen texto. Los botones miden ≥ 44 u de alto, no se pisan y ninguno queda bajo `dev-toggle`.
- **(e) La pausa no cambia.** `pause-card` no tiene la clase compacta, sigue centrada y conserva ancho (340 u o 92 %), relleno y filo.
- **(f) Nada más lento.** En el primer `Refresh` de `MatchOver` un solo clic en `match-result-rematch` sale de `MatchOver`; opacidad 1 a los 0,28 s; mismo evento de menú `result`.

| Criterio | Test (nuevo, `ZCompactResultCardTests`) | RED sobre `8673d65` |
|---|---|---|
| a | `Card_SitsAtTheSafeBottom` | Falla por aserción (hoy va centrada) |
| b | `BothBodies_AreClearOfTheCard` (perfil × estilo × contenido) | Falla por aserción (hoy la tarjeta los tapa) |
| c | `WorstCase_LeavesTorsoHeadAndRacketClear` | Falla por aserción |
| d | `EverythingFits_AndNoButtonHidesUnderTheDevToggle` | Guarda: puede pasar hoy |
| e | `PauseCard_IsUntouched` | Guarda: pasa hoy |
| f | `OneTap_FromTheFirstFrame` | Guarda: pasa hoy |

Las guardas se declaran como guardas en el README: no cuentan como RED.

## 4. PR 2: saludo con raqueta

### 4.1 Qué se mantiene de `8b40c3b`

- Alcance: solo vista; mudo; solo en `MatchOver` de un Partido; 1,2 s como máximo desde que arranca; sin tiempo ni toques nuevos; sin rig, clips, Animator, sonido ni texto.
- Gesto: las dos figuras se giran para mirarse y levantan la raqueta por encima de la cabeza; a los 0,45 s está arriba, se sostiene hasta 0,85 s y baja.
- P2 (i): arranca cuando los dos cuerpos están en `Waiting`. P3 (i): después quedan mirándose, con la raqueta en descanso. P4: interruptor solo estático, para tests. P5: también en Demo y «Partido» DEV. Pendientes de confirmar (Q6).
- Criterios (b) y (c) de esa spec, en lo que ve el jugador.

### 4.2 Qué cambia

| En `8b40c3b` | Ahora | Por qué |
|---|---|---|
| Vive en `CharacterView.Animate`, con un caso nuevo en la cadena de la raqueta | **Componente nuevo** `RacketGreetingPose` (`Runtime/App/`), `[DefaultExecutionOrder(60)]`, una línea más en `PlaceholderPlayers.cs:45` | Ya hay precedente en `main` (#133). No toca `CharacterView` ni la ventana de contacto E1 |
| Gira el transform `Figure` | Gira **las piezas hijas**, rígidas, alrededor del eje vertical de la figura; `Figure` queda en la identidad | Con `Figure` girado, `Animate` convertiría mal la raqueta de `SwingView` y la mirada en el cuadro siguiente (`InverseTransformPoint`, `CharacterView.cs:338`, `:377`) |
| Raqueta: pose nueva suavizada dentro de `CharacterView` | Giro rígido de brazo, antebrazo y raqueta desde el hombro, la técnica de `PointReactionPose.cs:108-128` | Conserva el agarre; el hombro está a ≈1,21 m y la raqueta a ≈0,6 m de él, así que alcanza a pasar sobre la cabeza (≈1,63 m) |
| Salida: hay que restablecer `racketPosition`, `yaw` y `headYaw` | `CharacterView` redibuja sola en el cuadro siguiente | `Animate` reescribe torso, cabeza, piernas, brazos y raqueta en cada cuadro (`:332`, `:342`, `:355`, `:404-405`, `:438`) |
| — | **Ojo:** a los zapatos y a la sombra `Animate` no les escribe la rotación (`:356`, `:111-112`). El componente la fija siempre en forma absoluta: giro mientras saluda, identidad al salir | Si no, quedarían torcidos tras la Revancha |
| Criterio (a): tras 1,2 s los transforms quedan iguales con ≤ 1e-4 m | Corregido en 4.3 (a) | No se puede cumplir: la respiración mueve el torso hasta 8 mm (`CharacterView.cs:322`), ≈3e-4 m por cuadro |
| Criterio (d): la tarjeta de hoy no cambia | El saludo no cambia la **tarjeta compacta** de PR 1 | PR 1 la cambia antes |
| P1 bloqueante | Resuelto por PR 1; lo comprueba 4.3 (e) | — |

**Diseño.** `greeting = Enabled && rally.Active && rally.Phase==MatchOver && !PointEndFreeze.Active`, y arranca una vez por `Match` cuando los dos cuerpos están en `Waiting` y ninguna figura está golpeando (`CharacterView.Swinging`, `:54`). Reloj propio de presentación, parado con `app.Clock.Paused`. El rumbo sale de las posiciones de `app.Players.Human/Rival` (`PlaceholderPlayers.cs:12-13`). Mientras gira, la cabeza va al frente de la figura (no sigue la pelota). Lee solo estado público; escribe solo piezas hijas de su `Figure`. `Apply(float dt)` público, a lo más una vez por cuadro (`PointReactionPose.cs:76-81`). Lecturas para tests: `Greeting`, `TurnWeight`, `RacketWeight`. No choca con `PointReactionPose`, que en `MatchOver` tiene peso 0.

Archivos: nuevos `RacketGreetingPose.cs` y `ZRacketGreetingTests.cs`; una línea en `PlaceholderPlayers.cs`.

### 4.3 Criterios de aceptación de PR 2

PlayMode, con el arnés de `ZPointReactionPoseTests` (vistas a mano: `Animate` y luego `Apply`; `PointEndFreeze.Now` falso).

- **(a) Solo en `MatchOver` de un Partido, en 1,2 s o menos.**
  - Con los dos en `Waiting` y terminado el congelado, las dos figuras saludan. En algún cuadro de [0; 1,2] s, a la vez: el frente horizontal de cada `Torso` queda a ≤ 15° del otro jugador, y el centro de `Racket` queda por encima de `Head.position.y + 0,17 m`.
  - Desde 1,2 s: `TurnWeight` = 1 y `RacketWeight` = 0, constantes, y cada pieza es la de `CharacterView` de ese cuadro girada por el mismo ángulo (≤ 1e-4 m, ≤ 0,1°).
  - En Práctica, Rally, recepciones y `PointOver`: pesos 0 y pose igual a la de `CharacterView` (`PartPoses.Same`, como `ZPointReactionPoseTests`).
- **(b) Revancha o «Volver al inicio» lo cortan en el acto**, en el primer cuadro del saludo, a 0,6 s y después de 1,2 s: en el primer cuadro siguiente los pesos son 0, la pose es la de `CharacterView`, `ShoeL/R` y la sombra están en la identidad y el padre de cada figura está en la posición del cuerpo simulado. En la Revancha, el saludo vuelve a poder ocurrir una vez al terminar ese partido.
- **(c) Sin tiempo ni toques.** Con un solo clic en el primer cuadro y a 0,6 s: «Revancha» deja 0–0 fuera de `MatchOver`; «Volver al inicio» deja `Menu`; un solo evento `result` por clic; la cantidad de `Button` visibles es igual con y sin saludo.
- **(d) La tarjeta no cambia.** Con `Enabled` sí/no, en los 4 perfiles: misma `worldBound` de la tarjeta y los botones (0,5 u), mismos textos y ningún `VisualElement` nuevo.
- **(e) Se ve.** En el cuadro de raqueta arriba y al final, las cajas de los dos cuerpos (§3.4) no se cruzan con la tarjeta ni el encabezado, en 4 perfiles × 3 estilos, con los contenidos (b1), (b2) y (b3), en vista de jugador.

| Criterio | Test (`ZRacketGreetingTests`) | RED |
|---|---|---|
| a | `Greets_FacesAndLifts_WithinTheCap`, `SettledPose_IsTheSamePoseTurned` | Con el esqueleto (pesos 0): falla por aserción |
| a (negativos), c, d | `NeverOutsideMatchOver`, `AddsNoTimeOrTaps`, `CardIsTheSame` | Guardas |
| b | `LeavingCutsItAtOnce` | Falla por aserción: la premisa «estaba saludando» |
| e | `GreetingIsVisible` | Falla por aserción: la premisa «peso de raqueta = 1» |

## 5. PR 3: línea de resumen

### 5.1 Diseño

- **De dónde sale.** De la misma clasificación que `point-end`, **en memoria**, no del archivo: la métrica es solo observación y el juego no la lee (`UserMetrics.cs:66`). `RallyHud.OnStrokePointEnded` (`RallyHud.cs:340`) ya recibe cada punto; ahí se llama a `PointEndFields.Cause(...)` y `PointEndFields.Bounce(rally.Rules?.ShotBounce, court)`, como `AppBootstrap.cs:371-372`.
- **Conteo puro en Core**, `PointSummary`, como `PointStreak` y `StrokeOfTheMatch`. Se reinicia con `SyncStrokes` (`RallyHud.cs:331`). Solo cuenta **puntos que ganó el jugador**:
  - `winner` o `unreachable` → golpe ganador, **largo** o **corto** según el bote;
  - `error` o `tin` → **error del rival**.
- Como todo punto ganado cae en una de esas causas y un doble bote siempre tiene bote (`PointRules.cs:123`, `:154-158`), **largos + cortos + errores = puntos del jugador**.
- **Texto** (etiqueta nueva `match-result-summary`, entre `last` y `duration`, estilo de `.sc-result-last`): «Tus puntos: 3 largos · 1 corto · 3 errores del rival» (311 u de 330, una línea). Singular y plural. Las categorías en 0 no se nombran. Sin puntos del jugador, oculta. Se apaga con `ExtendedCardOn` (`RallyHud.cs:19`).
- Archivos: nuevo `Core/Rally/PointSummary.cs`, `RallyHud.cs`, `Hud.uss` si hace falta, tests nuevos.

### 5.2 Criterios de aceptación de PR 3

- **(a)** `PointSummary.Line` da los textos: singular/plural, categorías en 0 omitidas, vacío sin puntos del jugador; `tin` y saque fallado del rival son errores; un punto sin ganador o ganado por el rival no cuenta; `Reset` limpia. *EditMode `PointSummaryTests`.*
- **(b)** En un partido de Demo completo, largos + cortos + errores = `rally.Match.Human`, y cada cifra coincide con el recuento independiente de las líneas `point-end` de ese `matchId` (lectura como en `ZPointEndMetricTests.cs:20-21`). *PlayMode `ZPointSummaryTests`.*
- **(c)** Revancha y salir empiezan de cero; con `ExtendedCardOn` apagado no se ve. *PlayMode.*
- **(d)** Con el texto más largo («Tus puntos: 10 largos · 10 cortos · 10 errores del rival»), el golpe más largo y el récord de 4 partes, pasan 3.4 (b3), (c) y (d) en los 4 perfiles, y la línea ocupa dos renglones como máximo. *PlayMode.*
- **(e)** Las líneas de métricas del partido son las mismas, con los mismos campos, en número y orden. *PlayMode, guarda.*

RED: (a) y (b) fallan por aserción contra un esqueleto que devuelve ""; (c) y (d) fallan en la premisa «la línea se ve». (e) es guarda.

## 6. Cómo se demuestra el RED (los tres PR)

1. Primer commit: tests nuevos + esqueleto neutro mínimo para compilar (PR 1 no necesita esqueleto). Un error CS **no** es RED.
2. Se corre **y se guarda antes de implementar** (lección de #131, AGENTS §6): `scripts/test.sh playmode ZCompactResultCard` (o `ZRacketGreeting`, `ZPointSummary`) y, en PR 3, `scripts/test.sh editmode PointSummary`.
3. Evidencia en `docs/validation/evidence/2026-12-0X-<tema>/red/`: **solo `README.md` y los XML; nunca `.log`**. El README lleva head, SHA del árbol, comando, total/pasaron/fallaron, 0 errores CS, qué tests son RED por aserción y cuáles son guardas (formato de `2026-12-01-entrena-tu-golpe/red/README.md`). Antes de versionarlos se revisa que los XML no traigan identificadores del teléfono ni rutas privadas.
4. GREEN con los mismos filtros y después los gates completos.

## 7. Qué se prueba sin iPhone y qué con iPhone

**Sin iPhone:** todos los criterios de §3–§5, en el Mac del PO, con áreas seguras simuladas.

**Con iPhone** (después de fusionar, en la ventana de AGENTS §8). Lista corta para Rafael, en el 16 Pro:
1. Termina un partido. ¿Ves a los dos jugadores enteros sobre la tarjeta?
2. ¿Alcanzas «Revancha» con el pulgar sin cambiar la mano, y no la tocas sin querer por venir jugando?
3. ¿Se lee bien todo en la tarjeta chica (marcador, récord, golpe del partido)?
4. (PR 2) ¿Se entiende como saludo y no como un golpe? ¿Se ve bien la raqueta de los dos?
5. (PR 2) Pulsa «Revancha» a mitad del saludo: ¿arranca normal, sin poses raras?
6. (PR 3) ¿La línea de resumen dice algo que reconoces del partido?

## 8. Gates

| Gate | PR 1 | PR 2 | PR 3 |
|---|---|---|---|
| `./scripts/test.sh editmode` | Sí | Sí | Sí |
| `./scripts/test.sh playmode` | Sí | Sí | Sí |
| `./scripts/check-release.sh` | Sí | Sí | Sí |
| `./scripts/autoqa.sh mvp` | No | No | No |

AutoQA solo si el cambio toca timing, gesto o contrato; ninguno lo hace. Si la implementación tuviera que tocar `RallyDirector`, `ShotController`, el reloj o el gesto, se detiene, se declara y AutoQA pasa a ser obligatorio. Una corrida de cada gate, un solo Unity a la vez. **Antecedente:** `ZBoastPreviewTests.TheView_OnlyReads…` falló de forma intermitente el 1 dic (`docs/reviews/2026-12-01-entrena-playmode-956-957.md`); si reaparece, se registra y se para, sin reintentar.

## 9. Reglas de AGENTS que aplican

- **§2:** un incremento = una rama y una PR; registrar y detenerse ante un defecto; fusión con head exacto, `--match-head-commit` y worktrees retirados sin `--force`; el front lo hace Claude con `/frontend-design`; Claude implementa con Sonnet y su revisión no es independiente (se declara); revisión cruzada de Codex.
- **§3:** no cambiar criterios para pasar; AX-1 y cámara conservadas; TDD con RED por aserción; gate oficial de PlayMode en el Mac del PO; AutoQA solo si toca timing, gesto o contrato; un solo Unity; código en inglés y documentación en español; sin abstracciones fuera de la necesidad; nada de logs, `device.env` ni identificadores versionados (el remoto es público).
- **§4:** ninguna zona protegida. El reloj del saludo es de presentación.
- **§5:** hashes sin cambios.
- **§7:** aceptar etapas, umbrales y criterios es exclusivo del PO.
- **§8:** sin ventana coordinada no hay build ni instalación.

## 10. Ajuste con lo que vea Rafael en la 1323

Todavía no hay observación (instalada el 1 dic 21:49; trae la tarjeta de hoy). En el 16 Pro, la cuenta de §1.2 dice que con los jugadores **quietos** no debería asomar nada.

| Si Rafael ve… | Entonces |
|---|---|
| Nadie asoma | Confirma §1.2. El plan sigue igual. |
| Asoman **mientras caminan** (por abajo o los lados) y después desaparecen | Esperado. El plan sigue igual; respalda Q6 (saludar al llegar). |
| Asoma una **parte** ya quietos (raqueta, pies) | La tarjeta real es más chica o está más arriba que lo estimado. El diseño no cambia; se anota cuánto y se recalcula §3.1 con la medición del primer test. |
| Los dos se ven **enteros** ya quietos | Contradice la geometría: se para y se mide antes de implementar. PR 2 podría ir antes que PR 1. |
| Le gusta la tarjeta grande y central | PR 1 pasa a pregunta para SC-Lead; sin PR 1, PR 2 vuelve a quedar bloqueado. |
| La tarjeta ya le estorba al final del punto | Refuerza PR 1; Q1 sigue igual. |

Solo cubre el perfil Pro. Los otros tres los cubren los tests.

## 11. Preguntas abiertas para SC-Lead

- **Q1. ¿La tarjeta «baja y se achica» como animación, o aparece ya compacta?** (i) ya compacta, con el fundido actual; (ii) aparece grande y baja. *Recomendación: (i); (ii) demora la vista del saludo y mueve los botones mientras se pueden tocar.*
- **Q2. ¿3 PR en el orden tarjeta → saludo → resumen?** (i) 3 PR; (ii) 2 PR, con tarjeta y resumen juntos. *Recomendación: (i), una funcionalidad por PR.*
- **Q3. ¿Se quita de la tarjeta «PAR a 7 · diferencia de 2»?** (i) se quita (la meta ya está en el tutorial, #116); (ii) se queda, +17 u, y el caso (b3) con la línea de PR 3 deja de caber en los 4 perfiles. *Recomendación: (i).*
- **Q4. Caso extremo (5 récords a la vez): ¿se acepta que la tarjeta tape piernas y pies?** (i) sí, criterio (c); (ii) récord en 2 líneas como máximo con «…». *Recomendación: (i); es muy raro y (ii) escondería récords.*
- **Q5. En DEV, ¿la tarjeta sube ≈30 u para no quedar bajo `dev-toggle`?** (i) sí; (ii) igual que en prod, con «Práctica» parcialmente bajo el botón DEV. *Recomendación: (i); Rafael usa la build DEV.*
- **Q6. ¿Se confirman P2 (i), P3 (i), P4 y P5 de `8b40c3b`, y el cambio a componente propio (§4.2)?** *Recomendación: sí a todo.*
- **Q7. Resumen: ¿`unreachable` («no llega») cuenta como golpe ganador del que pegó?** (i) sí; (ii) aparte. *Recomendación: (i); para el jugador es lo mismo y la línea queda en un renglón.*
- **Q8. Resumen: ¿solo los puntos del jugador, también si pierde?** (i) sí; (ii) si pierde, cómo ganó el rival. *Recomendación: (i); la otra lectura suena a reproche.*
- **Q9. Texto del resumen.** (i) «Tus puntos: 3 largos · 1 corto · 3 errores del rival»; (ii) «Tus puntos: 4 ganadores (3 largos, 1 corto) · 3 errores del rival» (400 u: dos renglones). *Recomendación: (i).*

**Observación, sin pregunta:** los botones de 46 u equivalen a ≈40 pt en el SE (1,147 u por pt), como hoy. No se cambia; llegar a 44 pt costaría 5 u.

## 12. Aprobación

_Pendiente._ Esta fase no aprueba, no acepta la etapa ni autoriza implementar, fusionar o instalar (AGENTS §2, §7 y §8).
