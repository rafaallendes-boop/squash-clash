# RAL-210 · Ángulos tipo PSA en la repetición del mejor punto

21 dic 2026 · base `main` `88a404d7` · rama `rafaallendes-boop/feat/psa-replay-angles`. Encargo RAL-210 (brief de SC-PM a Claude). Arquitectura, spec y diseño del HUD: Claude (Opus 5.5) con `/frontend-design`. El código lo escribe un subagente Claude Sonnet (AGENTS §2, 22 nov), así que una revisión de Claude no es independiente. Las decisiones de diseño de este documento son **DELEGADAS a Claude** dentro del brief, y Rafael puede cambiarlas.

Rutas: `R/` = `Assets/SquashClash/Runtime/`, `C/` = `Assets/SquashClash/Core/`, `T/` = `Assets/SquashClash/Tests/`.

## 1. Punto de partida

- La repetición (spec [2026-12-04](2026-12-04-repeticion-mejor-punto.md), PR 4–6) dibuja un `ReplayBuffer` grabado sobre un `ReplayStage` (copias de la pelota y de las figuras), con el cabezal de `ReplayPlayer` en tiempo real × velocidad y la cámara lenta automática de la PR 6 (`ReplaySlowWindow`).
- La cámara de la repetición es `ReplayLens` (`R/Visual/ReplayLens.cs`): una cámara propia, `Replay camera`, que copia la de juego, dibuja encima y deja la de juego con `cullingMask = 0`. Hoy es **un solo plano fijo** por repetición, detrás del vidrio trasero (x desplazada hacia el lado de la última pelota visible, y 3,8 m, z = largo + 6,4 m), con un campo de visión que encuadra todos los cuadros grabados (`Compose` y `Fit`, fijados por `ArenaReactionTests.ReplaySeat…` y `ZReplayLensTests`).
- La arena (Show Court #264, Cobre, Barrio, Noche) está construida **para mirar hacia el frontis**: galería y parrilla de luces detrás del frontis, panorama al fondo. Detrás del vidrio trasero no hay escenografía. Por eso **todas las cámaras de este documento están detrás del vidrio trasero (z > largo) y miran hacia el frontis**. Una cámara dentro de la cancha mirando hacia atrás vería el vacío.
- Autoridad de la pelota: la repetición solo lee lo grabado. Este trabajo no la toca.

## 2. Qué es

Un **director de cámara determinista** que reparte la repetición en planos con tres ángulos de transmisión y corta entre ellos en momentos limpios del peloteo. Más una etiqueta discreta en el HUD que nombra la cámara en el aire.

| Ángulo (`ReplayAngle`) | Nombre en pantalla | Qué es | Plano |
|---|---|---|---|
| `BackGlass` | «Vidrio trasero» / «Back glass» | La cámara principal de una transmisión PSA: alta y centrada detrás del vidrio trasero. Es el plano de hoy. | Fijo |
| `GlassCorner` | «Esquina de vidrio» / «Glass corner» | Desde una esquina trasera, a media altura, cruzando la cancha en diagonal hacia el frontis. Luce las laterales, la parrilla de la Show Court y la movilidad de los jugadores. | Fijo |
| `CourtLevel` | «A ras de cancha» / «Court level» | Bajo, a la altura de los ojos de un espectador pegado al vidrio, y sigue el peloteo con suavidad. Es el plano del golpe final: luce al jugador 3D (#266) y la cámara lenta. | Seguimiento suave |

## 3. Qué no es

- **No cambia el juego.** No toca física P2, `ShotSolver`, solver, timing, contrato de contacto, `ClockMap`/`SimClock`, E1, IA, reglas, `RallyParams`, `DefaultPreset.json`, SimulationKey, umbrales ni `scripts/*.sh` (AGENTS §3, §4, §7). Ningún hash de §5 cambia. AX-1 se conserva: coordenadas y cámara de juego intactas.
- **No mueve la cámara de juego.** Sigue la regla de la spec de 4 dic: la cámara principal conserva etiqueta, viewport, transform y proyección. Solo se mueve `Replay camera`.
- **No cambia la grabación.** `ReplayRecorder` no cambia. `ReplayBuffer` solo gana un lector puro, `FrameTime(frame)`.
- **No exporta video.** Exportar el mejor punto en 9:16 es un bloque aparte. Este trabajo deja la lógica de cámaras lista para reutilizarla (§5.3).
- No cambia los textos, botones ni métricas de la repetición. La línea `replay` de `UserMetrics` no cambia.

**Sería un fracaso aunque funcione si** un corte tapa la pelota o deja fuera a un jugador, si los cortes marean (cortes seguidos o un plano que tiembla), o si la etiqueta ensucia la cancha o se mete con «Cámara lenta» y «Saltar».

## 4. Reglas de corte (deterministas)

El plan depende **solo del búfer**: ni del aspecto, ni de la velocidad, ni de los cuadros por segundo del dispositivo. Tiempos en segundos grabados, desde el cuadro más antiguo (el eje de `ReplayBuffer.Sample`).

Constantes: `MinDwell` = 1,6 s; `FinaleLead` = 0,5 s (igual a `ReplayPlayer.AutoSlowBefore`); `FinaleMin` = 1,0 s.

1. **Primer plano:** `BackGlass` desde 0. La repetición abre con el plano general de siempre.
2. **Final:** el ancla es el último `HumanStroke` antes del primer `PointEnd` (la misma ancla que `ReplaySlowWindow`); si no hay, el último `RivalSwing` antes del primer `PointEnd` (rally más largo que perdió el humano sin golpe propio). `F = max(0, t(ancla) − FinaleLead)`. Hay final solo si hay ancla, `F ≥ MinDwell` y `Duration − F ≥ FinaleMin`. El final es `CourtLevel` y dura hasta el fin. Cuando hay cámara lenta automática, el corte al final cae **exactamente** donde empieza la cámara lenta.
3. **Cortes del peloteo:** solo en contactos de la pelota con el **frontis** (`Contact` con superficie `FrontWall`) anteriores al primer `PointEnd`. En ese instante la pelota está en un lugar conocido, lejos de los cuerpos, y los dos jugadores están detrás: es el corte más limpio. Se recorren en orden y se acepta un contacto `t` si `t − último corte ≥ MinDwell` y `límite − t ≥ MinDwell`, donde `límite` es `F` si hay final y `Duration` si no.
4. **Ángulos del peloteo:** alternan `GlassCorner`, `BackGlass`, `GlassCorner`… a partir del primer corte.
5. Los planos son contiguos y cubren `[0, Duration]`. Ningún plano dura menos de `MinDwell`, salvo el final, que dura al menos `FinaleMin` (y a 0,5× se ve el doble de largo).
6. Corte seco entre planos, como en televisión: sin fundidos ni barridos. La suavidad va dentro del plano (§5.2).

## 5. Encuadre

### 5.1 Una regla de legibilidad para los tres ángulos

En cada cuadro grabado de su plano, la pelota visible y el centro de cada jugador (raíz + 1 m) se proyectan dentro de la cámara (profundidad positiva) con viewport `x ∈ [0,01; 0,99]` e `y ∈ [0,15; 0,85]`. La franja superior y la inferior quedan libres para la etiqueta y para «Cámara lenta» / «Saltar» en vertical. Es la misma franja que ya cumple el plano de hoy (`Fit`: margen de 0,24 m para la pelota y 0,69 m para los jugadores, tangente mínima 0,52 y el 68 % de la mitad vertical). El campo de visión de un plano es **constante** dentro del plano (sin «respirar») y es el mínimo que cumple la regla en todos sus cuadros. Vale para iPhone SE (aspecto 0,5625) y 16 Pro (0,46).

### 5.2 Posición de cada ángulo

Con `m` = mitad del ancho y `L` = largo de la cancha. Valores iniciales; el GREEN puede afinarlos mirando las capturas, siempre que cumplan §5.1 y §7.

- **`BackGlass`.** Exactamente `ReplayLens.Compose` de hoy, aplicado al intervalo del plano: x = `m` + 0,45 × (x de la última pelota visible del plano − `m`), acotado a ±0,45 `m`; y 3,8; z `L` + 6,4; mira a (`m`, 1,32, 0,52 `L`); incluye las esquinas superiores del frontis (y 4,57). Aplicado a toda la repetición da el mismo resultado que hoy, así que `Compose` queda como atajo de `BackGlass` sobre el búfer entero.
- **`GlassCorner`.** Lado `s` = signo de (`m` − x media de la pelota visible del plano), y si no hay pelota visible, de (`m` − x media del humano); 0 cuenta como +1. Es decir, la cámara se pone en la esquina contraria a donde se juega, para cruzar la cancha. Posición (`m` + 0,8 `s m`, 2,9, `L` + 5,6); mira a (`m` − 0,18 `s m`, 1,15, 0,5 `L`).
- **`CourtLevel`.** Centro `c(t)` = 0,5 pelota + 0,25 humano + 0,25 rival (sin pelota visible: la media de los dos jugadores). `c̄(t)` = media **en el tiempo** de `c` sobre `[t − 0,4; t + 0,4] ∩ [0; Duration]`, con `c` interpolado linealmente entre cuadros grabados, como `Sample` (ventana centrada: se puede mirar «adelante» porque todo está grabado). *Aclaración tras la revisión de Codex r1 (21 dic): la primera redacción decía «media sobre los cuadros», que salta cuando el grabador deja huecos de hasta `MaxFrameSeconds` (0,25 s); la media en el tiempo es continua. En los extremos la ventana se recorta, no se desplaza.* Posición (x de `c̄` acotada a `[0,25 ancho; 0,75 ancho]`, 1,45, `L` + 5,2); mira a (x de `c̄`, 1,05, z de `c̄`). La pose depende solo de `t`, así que es igual a 60, 120 o 30 cuadros por segundo y no tiembla.

Las tres posiciones están detrás del vidrio trasero (z > `L`) y la de `CourtLevel` está al menos 1,5 m más baja que la de `BackGlass`.

### 5.3 Arquitectura

- **Core puro** (`C/Rally/`, sin `Camera`, sin `MonoBehaviour`):
  - `ReplayAngle` (enum) y `ReplayPlan`: `ReplayPlan.For(ReplayBuffer)` aplica §4. Lectura: `Count`, `Shot(i)` (`From`, `To`, `Angle`), `IndexAt(t)`.
  - `ReplayCameraPose` (posición, rotación, campo de visión vertical) y `ReplayDirector`: `new ReplayDirector(ReplayBuffer, CourtDimensions, float aspect)` arma el plan y precalcula los encuadres fijos y el campo de visión de cada plano una sola vez. `Pose(t)` y `AngleAt(t)` no asignan memoria.
  - `ReplayBuffer.FrameTime(frame)`: segundos desde el cuadro más antiguo.
- **Runtime:** `ReplayLens` sigue dueño de `Replay camera` y de la máscara de la cámara de juego; arma un `ReplayDirector` con el aspecto de su cámara y en cada cuadro aplica `Pose(head)`. `ReplayPlayer` llama a la lente en `Show()` y expone `Angle` (el ángulo en el aire, para el HUD) y `Director`.
- **Reutilización para exportar en 9:16:** el exportador arma `new ReplayDirector(buffer, court, 9f/16f)` y aplica `Pose(t)` a su propia cámara fuera de pantalla. No hace falta tocar el plan ni el encuadre.

## 6. HUD: la etiqueta de cámara (diseño con `/frontend-design`)

**Idea.** En una transmisión, la luz roja (*tally*) marca qué cámara está en el aire. La etiqueta de la repetición ya lleva el punto rojo que late («se está reproduciendo»). Debajo del título se agrega **una sola línea** con el nombre de la cámara, precedida por una barra roja corta: el *tally*. Es el rojo de las líneas de la Show Court y del punto que ya existe. Nada más se agrega a la pantalla.

```
          ┌──────────────────────────────────────┐
          │ ●  REPETICIÓN · Punto 4 · 9 golpes    │   ← título de hoy, sin cambios
          │    ▍ Esquina de vidrio                │   ← línea nueva: tally + cámara
          └──────────────────────────────────────┘
                 (cancha: franja 15–85 % libre)
          ┌──────────────┬───────────────────────┐
          │ Cámara lenta │        Saltar          │   ← barra de hoy, sin cambios
          └──────────────┴───────────────────────┘
```

| Token | Valor | Uso |
|---|---|---|
| Vidrio | `var(--glass)` / `var(--glass-edge)` | Fondo y borde de la etiqueta, como hoy |
| Tally | `var(--line-hover)` | Barra de 3 × 11 px y el punto que ya existe |
| Texto de cámara | blanco al 74 % | Rubik Regular 11 px, espaciado 0,3 px, en frase (no mayúsculas) |
| Título | sin cambios | Rubik Bold 14 px |

- La etiqueta crece una línea (≈ 15 px) y sigue bajo el encabezado. *Corrección tras la revisión de Codex r1 (21 dic): en el 16 Pro el borde inferior de la etiqueta pasa del ~21 % al ~23 % de la altura, mientras que el encuadre de §5.1 solo deja libre el 15 % superior. Lo mismo pasa en `main` con el título solo, y las líneas de fuera del frontis quedan visibles bajo la etiqueta en los tres ángulos (capturas). Queda como observación abierta (§8).*
- **Movimiento:** solo responde al corte. Cuando cambia la cámara, la línea nueva (barra y nombre) aparece con un fundido de 0,18 s (opacidad 0 → 1). El resto no se mueve; el punto sigue latiendo como hoy.
- Nombres en frase, sin mayúsculas ni puntos medios nuevos: «Vidrio trasero», «Esquina de vidrio», «A ras de cancha» / «Back glass», «Glass corner», «Court level». Claves `replay.camera.backGlass`, `replay.camera.glassCorner`, `replay.camera.courtLevel`.
- Elementos: `match-replay-camera` (fila, `PickingMode.Ignore`), con `match-replay-tally` y la etiqueta `match-replay-camera-name`. El título y el punto conservan sus nombres.

Revisión contra el genérico: se descartó una «chapa» de cámara en una esquina inferior de la cancha (el *bug* clásico de TV): tapaba la cancha cerca de los controles. También se descartaron mayúsculas y monoespaciada para el nombre: el título ya va en mayúsculas y una segunda línea igual competiría con él.

## 7. Criterios de aceptación y pruebas (TDD)

RED guardado antes de implementar, con fallas por aserción (stubs que compilan) y evidencia en `docs/validation/evidence/2026-12-21-psa-replay-angles/`.

**EditMode** (`T/EditMode/Rally/ReplayDirectorTests.cs`):

1. Un búfer corto (menos de 2 × `MinDwell`) da un solo plano `BackGlass` en `[0, Duration]`.
2. Un peloteo sintético con contactos de frontis, ancla humana y `PointEnd` da exactamente los cortes y ángulos de §4 (calculados a mano en la prueba), con el final en `t(ancla) − 0,5` = `ReplaySlowWindow.Find(...).from`.
3. Todo corte del peloteo cae en el tiempo de un contacto de frontis; ningún plano dura menos de `MinDwell` salvo el final (≥ `FinaleMin`); los planos son contiguos y cubren `[0, Duration]`.
4. Sin ancla no hay final; con solo `RivalSwing` el ancla es el último swing; un final con `F < MinDwell` no se crea.
5. El plan es determinista y no depende del aspecto: dos planes del mismo búfer, y los de aspecto 0,46 y 0,5625, son iguales.
6. Legibilidad (§5.1) en cada cuadro grabado, para los tres ángulos, en aspectos 0,46 y 0,5625: proyección con una `Camera` temporal puesta en `Pose(FrameTime(i))`.
7. Posiciones: las tres con z > `L`; `GlassCorner` con |x − `m`| ≥ 0,5 `m`; `CourtLevel` al menos 1,5 m más baja que `BackGlass`; campo de visión finito y < 120° en el peloteo sintético.
8. `BackGlass` sobre el búfer entero da la misma pose que `ReplayLens.Compose`, y ambas coinciden con el algoritmo de `ReplayLens.Compose` de `main` `88a404d7`, copiado en la prueba como oráculo, con una cámara de escala 1 (como `Replay camera`; Unity no aplica la escala del transform a la proyección).
9. Suavidad de `CourtLevel`: entre `t` y `t + 1/60` dentro de un plano, giro ≤ 2° y desplazamiento ≤ 5 cm, también con una grabación de cuadros cada 0,25 s y un centro que se mueve a 2 m/s; en los extremos la ventana se recorta a `[0; Duration]`. El campo de visión es constante dentro de cada plano. `Pose(t)` es la misma consultada en cualquier orden.
10. `ReplayBuffer.FrameTime` devuelve el tiempo desde el cuadro más antiguo, también después de que el anillo descarta cuadros.

**PlayMode** (`T/PlayMode/ZReplayAnglesTests.cs`):

11. Con un búfer sintético de 12 s, `ReplayPlayer.Play` abre en `BackGlass` y `Replay camera` está en `Director.Pose(0)`. Avanzando con `Tick(1/60)` pasa a `GlassCorner` en el primer corte y la cámara sigue `Pose(Head)`. La cámara de juego conserva transform, proyección y `Camera.main` durante la repetición y recupera su máscara al cortar **a mitad de la repetición** (`Cut()` con `Playing`).
12. HUD: al abrir la repetición desde la tarjeta, `match-replay-camera-name` muestra el nombre del ángulo de `ReplayPlayer.Angle` (en español y en inglés), la etiqueta cabe (`AssertFits("match-replay")`) en todos los teléfonos de `ZDeviceFixture` y no se cruza con «Cámara lenta» ni «Saltar». Al abrir, la fila `match-replay-camera` entera (barra y nombre) arranca con opacidad 0 y llega a 1 tras 0,18 s de `TickReplay`.

Las pruebas existentes de la repetición (`ZReplayLensTests`, `ZReplayButtonTests`, `ZReplayPlayerTests`, `ZReplayAutoSlowTests`, `ArenaReactionTests.ReplaySeat…`) siguen sin cambios y en verde.

**Puertas sobre el head final exacto**, con el lock de Unity: `scripts/test.sh editmode`, `scripts/test.sh playmode`, `scripts/check-release.sh` y `scripts/autoqa.sh mvp` (PASS / 0 / nivel 1). Capturas de SE y Pro de los tres ángulos con `scripts/capture.sh replay-angles <dir> SquashClash.Capture.ZDeviceCapture.ReplayAngleLooks`, que no es una prueba de regresión.

## 8. Observaciones abiertas

- La parte superior del HUD (encabezado y etiqueta) llega a ~23 % de la altura en el 16 Pro, y el encuadre solo reserva el 15 %. Un globo muy alto podría pasar un instante bajo la etiqueta. Es igual en `main` con el título solo. Reservar más arriba cambiaría el plano `BackGlass` de hoy, así que queda para decidir aparte.
