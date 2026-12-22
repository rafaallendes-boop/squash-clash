# Intro «VS» y cierre de partido con estilo de transmisión

21 dic 2026 · base `f269273a` · rama `rafaallendes-boop/feat-intro-vs-psa`. Post-1.0, feature visual 2. Autoría de la spec: Claude (`claude-opus-5-6`). **Solo spec: todavía no hay código.** La implementa Claude con `/frontend-design` desde las 00:10 (Chile) del 22 dic, según el encargo, que cita la regla de Rafael del 20 dic: «todo lo que sea front hay que hacerlo con Claude y con /frontend-design». AGENTS §2 pide además un modelo Sonnet cuando Claude escribe código; el modelo de cada lote lo confirma la coordinación al lanzarlo. La revisión de Claude no es independiente. La revisión cruzada en solo lectura le toca a Codex si la cuota lo permite (AGENTS §2).

**Lo que definió Rafael:** pantalla «VS» de juego de pelea antes de entrar a la cancha, de 2 a 2,5 s y saltable con un toque. Los dos jugadores 3D frente a frente, en poses deportivas y sin bailes. Tres barras cortas. Celebración al final. Aparece en Partido clásico y, en *Camino a Los Ángeles*, solo con subjefes y jefes.

**Lo que reemplaza:** la spec `2026-11-22-front-4` había descartado el «VS» de juego de pelea por cliché. El pedido expreso de Rafael manda sobre eso.

**Lo que falta decidir** está en §13. P1, P2, P3, P4 y P6 condicionan algún lote. Lo que esta spec propone sobre esos puntos es una recomendación, no un sí de Rafael.

## 1. Resumen

- **Idea visual: la T.** La pantalla se compone con las líneas de la cancha. Los jugadores se paran sobre la línea de saque, el «vs» cae en la T y las tres barras crecen a los lados de la línea media.
- **Una sola puerta de entrada.** La intro se inserta en `FirstRunFlow.PresentMatch`, donde hoy vive el cartel de Camino. El partido se lanza una sola vez, al terminar o al saltar.
- **Celebración sin costo de tiempo.** Empieza después del saludo con raqueta que ya existe, solo en `MatchOver`. No demora la tarjeta ni sus botones.
- **Módulos nuevos** `MatchIntro*` y `MatchCelebration*`, con hoja de estilos propia. Se tocan 5 archivos de runtime existentes, con pocas líneas en cada uno (§4.3).

## 2. Estado actual verificado en `f269273a`

Rutas relativas a `Assets/SquashClash/`.

| Tema | Lo que hay hoy | Dónde |
|---|---|---|
| Entrada al partido | Todos los inicios desde el menú pasan por `StartMatch` → `PresentMatch` → `LaunchMatch`. La revancha va directo a `RallyDirector.Rematch` | `Runtime/Menu/FirstRunFlow.cs:1239`, `:1256`; `Runtime/Rally/RallyDirector.cs:286` |
| Cartel de Camino | `CareerPresentation`: retrato vectorial, frase y barra de tiempo. Dura 2 s con subjefe y 4 s con jefe, y salta con un toque. También muestra la copa de la final (4 s) | `Runtime/Menu/CareerPresentation.cs:47`; `FirstRunFlow.cs:1249`, `:647` |
| Placa «vs» | Placa de 1,48 s sobre el vuelo del primer saque, en todo partido desde el menú que no sea de jefe o subjefe. No sale en la revancha | `Runtime/Rally/RallyHud.VsPlate.cs:35`; `FirstRunFlow.cs:1294` |
| Estilo del rival | En un partido clásico se sortea **dentro** de `StartMatch`, desde el contador guardado. Antes de lanzar, nadie lo sabe | `RallyDirector.cs:186` |
| Estudio 3D | El selector dibuja un `CharacterView` de retrato con cámara propia y `RenderTexture`, lejos de la cancha, y destruye todo al cerrar | `Runtime/Menu/PlayerPicker.cs:118`, `:221`; `Runtime/Visual/CharacterView.cs:128`, `:622` |
| Ropa y ratings | El rival se viste con el perfil de su estilo, en colores de visita. El catálogo tiene ratings de 0 a 100 | `Runtime/App/PlaceholderPlayers.cs:17`; `Runtime/Visual/AthleteModel.cs:21`; `Editor/PlayerSelection/Players.v1.json` |
| Efecto de los ratings | Solo actúan sobre el **humano**. El rival juega según su estilo y nivel, nunca según esos ratings | `Core/Players/PlayerTraits.cs`; spec `2026-12-13-player-types-design.md` |
| Reacción de punto | `PointReactionPose`, solo en `PointOver` | `Runtime/App/PointReactionPose.cs:62` |
| Fin de partido | Saludo con raqueta de 1,2 s, ovación, barrido de luz y acercamiento de cámara. La tarjeta entra en 0,28 s, desde el primer `Refresh` de `MatchOver` | `Runtime/App/RacketGreetingPose.cs:18`; `Runtime/Court/ArenaReaction.cs:57`; `Runtime/Rally/RallyHud.cs:834` |
| Final ganada | La copa cubre la pantalla apenas termina el partido, con el reloj andando. El saludo queda tapado | `FirstRunFlow.cs:647` |
| Segundo plano | Con `Screen != None`, `HoldSystemPause` mantiene la pausa sin sumar «Toca para continuar» | `FirstRunFlow.cs:1153` |

**Cuatro trampas para la implementación:**

1. **`FirstRunScreen` está lleno.** Tiene 16 valores y `Refresh` los empaqueta en cuatro bits (`FirstRunFlow.cs:1574`). Un valor 17 se confunde con el bit de `dev`, y las pantallas no se refrescarían. Hay que correr los demás bits en el mismo cambio.
2. **La figura viva no admite piezas ni componentes nuevos.** `ReplayStage` clona la figura, exige `ReplayBuffer.Parts` hijos y quita componentes por tipo (`Runtime/Visual/ReplayStage.cs:51-56`). La celebración vive fuera de la figura.
3. **Muchos tests tocan «Jugar» y esperan el partido en el mismo cuadro.** Además, la suite del saludo revisa a los jugadores después de saludar. La intro y la celebración se apagan para toda la suite con un `SetUpFixture`, como `AssistedShotSuitePin.cs`. Los tests existentes no se editan.
4. **Todos los jefes son «Completo».** En 3D, los de las etapas 4, 8, 12 y 16 serían la misma figura. Lo que hoy los distingue es el retrato vectorial (ver P1).

## 3. Diseño visual (`/frontend-design`)

### 3.1 Concepto: dominar la T

En squash, la T es el cruce de la línea de saque con la línea media, y el que la domina gana el punto. Las frases del Camino ya hablan de ella: «Déjame la T, chico». La pantalla pone a los dos jugadores a disputarla.

Toda la audacia va en ese gesto: la T se dibuja, los jugadores entran y el «vs» cae en el cruce. El resto queda quieto. Se descartan la diagonal con rayos, el «VS» metálico gigante, el destello blanco, las chispas y la barra de tiempo.

**«PSA» es una referencia de estilo.** La marca no aparece en pantalla, textos ni arte.

### 3.2 Composición

```
┌──────────────────┬──────────────────┐  borde físico (las mitades llegan hasta aquí)
│ Cobre                           A 7 │  banda: cancha a la izquierda, formato a la derecha
│                                     │
│      jugador            rival       │
│      (3D, mira          (3D, mira   │  escena: ocupa el alto libre
│       a la der.)         a la izq.) │
│                                     │
│━━━━━━━━━━━━━━━━[ vs ]━━━━━━━━━━━━━━━│  línea de saque; el «vs» cae en la T
│ TÚ               ┃            RIVAL │  nombres apoyados en la línea
│ Completo         ┃ Definidor, Media │
│                  ┃                  │
│          Resistencia                │
│        ▇▇▇▇▇▇▇▇▇▇┃▇▇▇▇▇             │  barras desde la línea media
│            Potencia                 │
│        ▇▇▇▇▇▇▇▇▇▇┃▇▇▇▇▇▇▇▇▇▇▇▇▇▇▇▇  │
│             Control                 │
│        ▇▇▇▇▇▇▇▇▇▇┃▇▇▇▇▇▇▇▇▇▇▇▇      │
│           Toca para saltar          │
└─────────────────────────────────────┘
```

- La columna del jugador va alineada a la izquierda y la del rival a la derecha. El jugador siempre está a la izquierda, como en el marcador.
- En Camino, la banda muestra el torneo (`CareerStage.Event`) y el formato. El rival lleva su nombre real en dos líneas: el nombre a 20 u y el apellido a 44 u. «TÚ» queda en la misma línea base que el apellido.
- Un subjefe muestra además su frase (`career.quote.N`) entre los nombres y las barras, a 18 u.

### 3.3 Medidas

`AppPanelSettings` escala sobre 390×844, así que el alto útil es casi el mismo en todos los teléfonos.

| Teléfono | Panel (u) | Área segura (u) | Alto útil (u) |
|---|---|---|---|
| iPhone SE, 375×667 | 430 × 765 | 0 – 765 | 765 |
| iPhone 16 Pro, 402×874 | 389 × 846 | 60 – 813 | 753 |

| Zona | Alto (u) |
|---|---|
| Margen superior, sobre el área segura | 10 |
| Banda | 36 |
| Escena 3D | el resto; mínimo 360 en clásico y 300 con frase |
| Nombres | 78, o 100 con nombre propio |
| Frase (solo subjefe) | hasta 48 |
| Barras | 3 × 36 |
| «Toca para saltar» | 34 |
| Margen inferior, sobre el área segura | 23 |

Los márgenes laterales miden 16 u y la canaleta 10 u a cada lado de la línea media, lo que deja 168 u por columna en el 16 Pro. Medido con los anchos de las fuentes del repo, «Sanhueza» a 44 u ocupa 151 u, «All-round, Medium» a 15 u ocupa 138 u y «Semifinal internacional» a 15 u ocupa 176 u de los 357 u de la banda. Todo entra sin achicar letra.

### 3.4 Color y tipografía

Se usan los tokens de `Hud.uss`. Solo se agrega un color.

| Token | Valor | Uso | Contraste del texto crema |
|---|---|---|---|
| `--intro-home` (nuevo) | `#16302F` | Mitad del jugador, jade nocturno | 12,8 : 1 |
| Mitad del rival (ya usada en la placa «vs») | `#41242F` | Mitad del rival | 12,6 : 1 |
| `--human` / `--rival` | `#53E2BD` / `#FF8067` | Barras y nombres | 8,7 : 1 y 5,6 : 1 sobre su mitad |
| `--copper` | `#FF7B56` | Líneas de la T en clásico | – |
| `CareerArt.Accent(capítulo)` | jade, coral, magenta, cítrico | Líneas de la T en Camino | – |
| `--dot` con tinta | `#EAFA52` / `#211C26` | Ficha «vs» | 14,5 : 1 |
| `--glass-text` | `#FFF3DC` | Textos | – |

- **Barlow Condensed ExtraBold Italic:** nombres a 44 u, nombre de pila a 20 u y «vs» a 34 u.
- **Rubik Bold:** banda a 15 u, estilo y nivel a 15 u, y nombres de barra a 14 u.
- **Rubik Bold Italic:** frase del subjefe a 18 u.

La información no depende solo del color: el lado de la pantalla y el nombre dicen de quién es cada barra.

### 3.5 Coreografía

Tiempos desde que aparece la pantalla. Es una sola secuencia.

| Tiempo (s) | Qué pasa |
|---|---|
| 0,00 – 0,14 | La línea de saque se dibuja desde el centro hacia los bordes |
| 0,06 – 0,36 | Los jugadores entran desde los lados y frenan sobre la línea |
| 0,30 – 0,46 | La ficha «vs» cae en la T (escala 1,6 → 1) y la línea media baja |
| 0,36 – 0,56 | Aparecen los nombres |
| 0,42 – 0,78 | Las barras crecen desde la línea media, con 0,06 s entre una y otra |
| 0,78 – 2,00 | Los jugadores siguen en su pose. La cámara avanza 0,06 m |
| **2,00** | **Se lanza el partido** |
| 2,00 – 2,24 | Las dos mitades se abren por la línea media, como puertas, y muestran la cancha con el primer saque en vuelo |

- **Duración total: 2,24 s.** Hasta el saque pasan 2,00 s.
- **Con un toque:** el partido se lanza en ese cuadro y las mitades se abren en 0,16 s.
- No hay destellos ni temblor de cámara. La app no lee hoy «Reducir movimiento» de iOS, y esta spec no agrega ese puente nativo.

### 3.6 Textos ES/EN

Se reutilizan claves que ya existen, para no tocar `LocStrings.cs`:

- **Jugadores:** `vs.you`, `vs.rival`, `vs.versus`, `style.*`, `level.*`, `picker.<id>.name`.
- **Barras:** `trait.endurance`, `trait.power`, `trait.control`.
- **Banda y salto:** `court.theme.*`, `matchSetup.seven|eleven|bestOfThree`, `career.event.*`, `career.quote.*`, `career.skip`.

El texto se lee al mostrar la pantalla, así que un cambio de idioma en Ajustes se ve en el partido siguiente.

## 4. Arquitectura

### 4.1 Core puro (sin escena, probado en EditMode)

| Archivo nuevo | Contenido |
|---|---|
| `Core/Rally/MatchIntroPlan.cs` | `MatchIntroSource` (`Classic`, `Career`, `Challenge`, `Daily`) y la regla que dice si hay intro y de qué tipo. Es la tabla de §6 en código |
| `Core/Rally/MatchIntroTimeline.cs` | La máquina de estados de §5 y las curvas de §3.5. Avanza con `Advance(dt)` y avisa el lanzamiento una sola vez |
| `Core/Rally/MatchIntroCard.cs` | Datos de la pantalla: nombres, perfiles, estilo, nivel, formato, tres barras y pose de cada uno |
| `Core/Rally/MatchCelebration.cs` | Roles, curva de la celebración y condiciones de inicio, pausa y corte (§9) |

### 4.2 Runtime de Unity

| Archivo nuevo | Contenido |
|---|---|
| `Runtime/Menu/MatchIntroView.cs` | Capa `match-intro` de UI Toolkit: dos mitades, banda, T, nombres y barras. Recibe el toque |
| `Runtime/Menu/FirstRunFlow.MatchIntro.cs` | Parcial que arma los datos, muestra la capa, lanza y cancela |
| `Runtime/Visual/MatchIntroStudio.cs` | Estudio aislado: dos figuras de retrato, una cámara y una `RenderTexture`, con el patrón de `PlayerPicker.OpenStudio` |
| `Runtime/Visual/MatchIntroPose.cs` | Las tres poses, como función del tiempo de la intro |
| `Runtime/Visual/AthletePoser.cs` | Coloca las piezas de una figura a partir de cadera, tronco, manos, raqueta y pies, con `VisualKit.Joint` y `VisualKit.Bone`. Lo comparten la intro y la celebración |
| `Runtime/Visual/MatchCelebrationPose.cs` | Componente único que posa a los dos jugadores vivos después del saludo |
| `Runtime/Resources/Visual/MatchIntro.uss` | Estilos propios, como `PlayerPicker.uss`. No se toca `Hud.uss` |

`MatchIntroView.On` y `MatchCelebrationPose.On` son interruptores estáticos, encendidos por defecto y sin guardar, igual que `RallyHud.VsPlateOn`. Con los dos apagados, la app se comporta exactamente como hoy: mismos carteles, misma placa y mismos tiempos.

### 4.3 Archivos existentes que se tocan

| Archivo | Cambio |
|---|---|
| `Runtime/Menu/FirstRunFlow.cs` | Valor `MatchIntro` en `FirstRunScreen` y corrimiento de los bits de `Refresh`. Una rama en `PresentMatch`. Llamadas de una línea en `Initialize`, `Update`, `OpenMenu` y `OnDestroy`. Condición de la placa «vs» en `LaunchMatch`, según P6 |
| `Runtime/Rally/RallyDirector.cs` | Se extrae la fórmula de la semilla a `SeedFor(seed, counter)` para leer el estilo antes de lanzar, y `NewMatch` toma el perfil de la ayuda de la fila siguiente. Mismos valores, bit a bit |
| `Runtime/Players/MatchPlayerMobility.cs` | `NextMatchProfile(bool devTools)`: la regla que hoy está dentro de `NewMatch`, para que la intro muestre el mismo perfil que jugará |
| `Runtime/Visual/CharacterView.cs` | `InitializePortrait(id, away = false)`, para vestir al rival de visita. Es una línea y el valor por defecto conserva lo de hoy |
| `Runtime/Menu/CareerPresentation.cs` | Solo en el lote 5 y según P1: duración opcional al mostrar el cartel |

No se tocan física, `ShotSolver`, `DefaultPreset.json`, `RallyParams`, hashes, timing, contrato de contacto, IA, reglas ni `scripts/*.sh`.

### 4.4 Estudio, cámara y paso a la cancha

- El estudio queda en `(0; 190; 0)`, fuera del plano lejano de la cámara de la cancha (100 m) y lejos del estudio del selector.
- La cámara es propia, sin etiqueta `MainCamera`, en perspectiva cerrada, a la altura del pecho y a 5,2 m. Encuadra siempre 2,3 m de ancho, así que el ángulo vertical sale de la proporción de la escena (unos 30° en el 16 Pro). Los jugadores parten en `x = ±0,52`, girados unos 48° hacia el rival: se miran y muestran la cara. Son valores de partida: manda el criterio 11.
- La textura tiene la proporción de la escena, con tope de 1440 px de alto y profundidad de 24 bits (unos 14 MB en el 16 Pro). No usa MSAA ni HDR.
- **La cámara de la cancha no se mueve** (AX-1). Al mostrarse la intro se llama a `SetCourtTheme` con la sede del partido, para construir la cancha bajo la capa opaca. La llamada de `LaunchMatch` ya no tiene nada que hacer.
- Al lanzar, la cámara del estudio se apaga y queda su última imagen. Durante el partido nunca se dibujan dos escenas. Al cerrarse las mitades se destruyen las figuras y se libera la textura.

### 4.5 Estilo del rival antes de lanzar

En un partido clásico, la intro calcula `StyleOverride ?? RivalStyle.FromSeed(SeedFor(Seed, contador guardado))` sin modificar nada. `LaunchMatch` sigue el camino de hoy y llega al mismo valor. Una prueba compara los dos resultados. Si difirieran, la pantalla estaría presentando a un rival que no es.

## 5. Máquina de estados

```
            Show                 t ≥ 2,00 o toque             fin de apertura
  Idle ───────────► Presenting ───────────────────► Opening ─────────────────► Idle
                        │                              │
                        └── Cancel ──► Idle            └── pausa o salida ──► Idle
                          (no lanza)                     (el partido ya empezó)
```

| Estado | `Screen` | Reloj del juego | Toque |
|---|---|---|---|
| `Presenting` | `MatchIntro` | En pausa | Lo recibe toda la capa y salta |
| `Opening` | `None` | Corre | La capa lo ignora y llega a la cancha |
| `Idle` | – | – | Capa oculta, sin estudio |

1. **Un solo lanzamiento.** Al pasar a `Opening`, la acción de lanzar se quita antes de ejecutarla. Otro toque, un salto de tiempo o los dos en el mismo cuadro no lanzan de nuevo.
2. **El toque que salta no llega al juego.** Se usa `ClickEvent`, que ocurre al soltar, como en el cartel actual.
3. **Antes de lanzar no hay partido.** No hay saque, `MatchScore`, consumo del contador de rivales ni línea de inicio en las métricas.
4. **Se revalida al lanzar.** Si `rally.CanStart` es falso, o la etapa ya no está abierta, se vuelve al menú.
5. **Segundo plano.** El tiempo avanza solo con `app.DevHasInputFocus` y cada cuadro suma 0,05 s como máximo. Al volver, la intro sigue donde quedó, sin «Toca para continuar» y sin lanzar sola.
6. **Pausa durante la apertura.** Si la app pierde el foco, las mitades desaparecen en ese cuadro y queda la tarjeta de pausa normal.
7. **Si el estudio 3D no se puede crear,** la pantalla sigue con sus textos y barras, y el partido se lanza igual.

**Música.** Durante la intro suena la del menú, como en toda pantalla de `FirstRunFlow`. Hoy el tema del partido suena mientras se ve la placa «vs»; si P6 la quita, en esos partidos se pasa directo al ambiente de la cancha. No se toca `MusicPlayer`.

**Métricas locales.** Se usa `UserEvents.Menu("intro", …)`: una línea `shown` y exactamente una de `tapped`, `timeout` o `cancelled`. No hay datos nuevos fuera del teléfono.

## 6. Dónde aparece

| Entrada | Intro «VS» | Presentación de hoy | Con esta feature |
|---|---|---|---|
| Jugar, directo o desde «Prepara el partido» (Jugar o Saltar) | **Sí** | Placa «vs» | «VS»; la placa, según P6 |
| Jugar tras el primer rally guiado o tras elegir jugador por primera vez | **Sí** | Placa «vs» | Igual que la fila anterior |
| «Volver a jugar» desde la tanda enlazada al resultado | **Sí**, es un partido clásico | Placa «vs» | Igual que la primera fila |
| Camino, etapas 3, 7, 11 y 15 (subjefes) | **Sí** | Cartel de 2 s | Según P1 |
| Camino, etapas 4, 8, 12 y 16 (jefes) | **Sí** | Cartel de 4 s | Según P1 |
| Camino, las otras 8 etapas | No | Placa «vs» | Sin cambio |
| «Siguiente etapa» | Según la etapa de destino | Igual | Igual |
| Revancha, en cualquier modo | No | Directo | Sin cambio |
| «Continuar» tras una pausa o volver de segundo plano | No | Tarjeta de pausa | Sin cambio |
| Reto por código | No (P5) | Placa «vs» | Sin cambio |
| Desafío diario | No (P5) | Placa «vs» | Sin cambio |
| Tutorial, primer rally guiado y «Entrena tu golpe» | No | – | Sin cambio |
| «Partido» y Demo de DEV | No | Directo | Sin cambio |

La app no guarda partidos a medias: si iOS la cierra, se vuelve al menú. Por eso «reanudar» solo puede ser «Continuar».

## 7. Poses de la intro

Son las tres que pidió Rafael. Los pies quedan plantados, salvo en los saltitos, y no hay movimientos de cadera ni gestos de baile.

| Pose | Descripción | Quién la usa |
|---|---|---|
| `CrossedArms` | Brazos cruzados, con la raqueta en la mano y la cabeza de la raqueta asomada junto al hombro. Respira y sostiene la mirada | Completo y Estratega. También los jefes, como en su retrato |
| `RacketSpin` | Raqueta delante de la cintura. La gira dos vueltas sobre su mango y la frena | Definidor |
| `WarmUpHops` | Saltitos cortos sobre las puntas, uno cada 0,40 s, con la raqueta en guardia | Fondista |

- **Si coinciden,** el rival conserva la suya y el jugador pasa a la siguiente de la tabla. Es determinista: no hay sorteo.
- La raqueta va en la mano elegida en Ajustes (`Handedness`). El rival es diestro.
- La pose depende solo del tiempo de la intro, así que se congela en segundo plano y las capturas son repetibles.
- `MatchIntroPose` corre después de `CharacterView` y escribe todas las piezas. El material y las mallas siguen siendo de `CharacterView` y `AthleteModel`, por lo que las mejoras del Pase Pro 3D llegan solas.

**Límites medibles** (en el espacio de la figura):

- Distancia entre la mano y el puño de la raqueta: 0,02 m como máximo.
- Ninguna pieza baja del piso. La suela tolera −0,05 m, como en SP-97.
- Los saltitos suben la cadera entre 0,03 y 0,06 m, y los dos pies despegan a la vez.
- La cadera se mueve 0,04 m como máximo hacia los lados y el tronco gira 6° como máximo.
- En `CrossedArms`, cada muñeca cruza la línea media del cuerpo y la raqueta queda a 0,20 m o más del centro de la cabeza.

## 8. Las tres barras

**Recomendación (P2):** Resistencia, Potencia y Control, con los ratings del catálogo, comparando a los dos jugadores.

| Perfil | Resistencia | Potencia | Control | Se lee como |
|---|---|---|---|---|
| Completo | 50 | 50 | 50 | Parejo |
| Fondista | **80** | 30 | 50 | Aguanta |
| Definidor | 25 | **80** | 60 | Pega |
| Estratega | 45 | 35 | **75** | Coloca |

- **Por qué estas tres:** cada estilo especializado tiene su máximo en una distinta. Con otras tres, dos perfiles se verían casi iguales.
- **Jugador:** los ratings del perfil con el que jugará, que sí actúan en el partido.
- **Rival:** los ratings del perfil con el que se viste su estilo. **No actúan en su juego**: describen cómo juega, no cuánto. Por eso van sin números, y el nivel («Difícil») se escribe aparte.
- **Dibujo:** cada barra mide 8 u de alto y crece desde la línea media. Un rating de 100 ocuparía toda la columna (168 u en el 16 Pro). El nombre va centrado encima, sobre un fondo de tinta que corta la línea.
- Con Completo contra Completo, las barras quedan iguales. Es correcto: son parejos.
- No se muestran la ventaja ni la dificultad de los jefes. Subir sus estadísticas está fuera de alcance.

## 9. Celebración de fin de partido

**Idea: el saludo a la galería.** En una final de squash, los jugadores se dan la mano y después el ganador levanta la raqueta hacia el público. La cámara está detrás del vidrio trasero, así que el ganador mira al jugador que sostiene el teléfono.

| Tiempo desde el fin del saludo (s) | Ganador | Perdedor |
|---|---|---|
| 0,00 – 0,35 | Gira del rival hacia la galería | Sigue mirando al ganador |
| 0,35 – 0,60 | Levanta la raqueta y el puño libre | Palmea las cuerdas con la mano libre, tres veces |
| 0,60 – 1,60 | Sostiene la raqueta en alto | Baja la raqueta |
| 1,60 – 2,00 | Baja la raqueta y queda de frente, respirando | Queda quieto |

1. **Cuándo empieza.** Cuando `RacketGreetingPose.Finished` es verdadero en las dos figuras, con `MatchOver`, `Match.Finished`, `Screen == None`, el reloj en marcha y sin repetición en curso. Ocurre una vez por `MatchScore`, en todos los modos que terminan un partido: clásico, Camino, reto, diario y revancha.
2. **No agrega tiempo ni toques.** La tarjeta, sus botones, la ovación, la luz y el acercamiento de cámara siguen exactamente como hoy.
3. **Se corta en el acto** con Revancha, «Volver al inicio» o «Siguiente etapa».
4. **Se detiene con el reloj:** en pausa, en segundo plano y mientras se ve la repetición. Después sigue donde quedó.
5. **Victoria y derrota (P3).** Se recomienda que celebre quien gana, sea el jugador o el rival. El gesto es el mismo en ambos casos y nunca se burla del perdedor.
6. **Final con copa (P4).** Se recomienda que la copa siga igual y que la celebración empiece cuando se cierra. Hoy el saludo queda tapado por la copa. Como la celebración espera a `Screen == None`, el campeón sí se ve en la cancha.
7. **Sin sonido, textos ni confeti nuevos.** La tarjeta ya dice quién ganó.

**Dónde vive:** `MatchCelebrationPose` se agrega al objeto de `FirstRunFlow`, no a la figura. Corre con orden 70, después de `CharacterView` (0), `PointReactionPose` (50) y `RacketGreetingPose` (60). Solo escribe piezas que ya existen.

## 10. Convivencia con el trabajo paralelo

### 10.1 Riesgos de conflicto con Pase Pro 3D + Show Court

**Límite entre celebraciones.** Las separa la fase del partido:

| | Celebración de punto (Pase Pro 3D) | Celebración de partido (esta spec) |
|---|---|---|
| Fase | `PointOver` | `MatchOver` con `Match.Finished` |
| Archivo | `PointReactionPose.cs` y lo que agregue esa feature | `MatchCelebration.cs`, `MatchCelebrationPose.cs` |
| Último punto del partido | No actúa. Ya es así hoy: la fase cambia antes del evento | Actúa después del saludo |

| Archivo | Dueño | Regla para esta feature |
|---|---|---|
| `AthleteModel.cs`, `VisualKit.cs`, `Toon.shader`, `MobilityPose.cs`, `PointReactionPose.cs`, `CourtView.cs`, `CourtPalette.cs`, `CobreClub.cs`, `CobreCourt.shader`, texturas | Pase Pro 3D | No se tocan |
| `CharacterView.cs` | Pase Pro 3D | Solo la línea de `InitializePortrait` (§4.3). Si esa feature ya la cambió, se integra sobre lo suyo |
| `RacketGreetingPose.cs`, `PlaceholderPlayers.cs`, `ArenaReaction.cs` | Nadie en esta tanda | Solo se leen |
| `CareerLadder.cs`, `CourtTheme.cs` | Pase Pro 3D (presencia de Show Court) | Solo se leen. La banda muestra la sede de `CareerStage.Venue`, así que un cambio de sede llega solo |
| `MatchIntro*`, `MatchCelebration*`, `AthletePoser.cs`, `FirstRunFlow*.cs`, `CareerPresentation.cs` | Esta feature | Se pide a Pase Pro 3D no tocarlos |

Otros riesgos:

- **Luz nueva en `Toon.shader`.** Si depende de valores que fija la cancha, el estudio de la intro puede verse distinto. Quien se fusione segundo repite las capturas de la intro y del selector.
- **Más piezas por figura.** Si Pase Pro 3D cambia `ReplayBuffer.Parts`, `AthletePoser` debe ignorar las piezas que no conoce en vez de fallar.
- **Costo de dibujo.** La intro muestra dos figuras a gran tamaño. Conviene medir el rendimiento con las dos features juntas.

### 10.2 Riesgos con RAL-212 (clip 9:16)

En `0cc424b3`, la rama de RAL-212 toca `ReplayLens`, `ReplayPlayer`, `RallyHud.cs`, `RallyHud.Replay.cs`, `Hud.uss`, `LocStrings.cs`, `UserMetrics.cs` y una línea de `AppBootstrap.cs`. **Esta feature no toca ninguno.** Quedan dos solapes de comportamiento:

- **Grabación.** El búfer guarda hasta 1 s después del último punto, y la celebración empieza después del saludo de 1,2 s. No entra en la repetición ni en el clip. Una prueba lo fija.
- **Exportación.** Si el clip se genera durante la celebración, coinciden dos trabajos de dibujo en la tarjeta de resultado. Se revisa en el teléfono cuando las dos estén en `main`.

### 10.3 Orden sugerido

Los lotes 1 a 4 pueden avanzar en paralelo con las otras ramas. Antes de la puerta final se integra `main` y se repiten las capturas. Unity se usa por turnos, con el lock de AGENTS §3.

## 11. Criterios de aceptación

**Flujo y reglas**

1. La tabla de §6 se cumple fila por fila. En las filas con «No», el partido empieza en el mismo cuadro que hoy.
2. Sin tocar nada, el partido se lanza entre 2,00 y 2,05 s, y la capa desaparece entre 2,20 y 2,50 s.
3. Un toque en cualquier punto de la capa lanza en ese cuadro, y la capa desaparece en 0,20 s o menos.
4. Hay exactamente un lanzamiento ante cada uno de estos casos: dos toques seguidos, toque y fin de tiempo en el mismo cuadro, y un salto de 10 s.
5. Durante `Presenting` no hay `Match`, `LaunchId` nuevo, cambio del contador de rivales ni línea `BeginMatch`.
6. El estilo, el nivel, el formato y el perfil que muestra la intro son los del partido que empieza. Se comprueba con 200 contadores seguidos.
7. Con las mismas entradas, el partido es idéntico con la intro encendida y apagada: mismos `MatchSeed`, estilo y secuencia de `PointResult`.
8. En segundo plano la intro se congela, y al volver sigue. No aparece `resume-overlay` ni se lanza sola.
9. Hay una línea `shown` y una sola de cierre, con el motivo correcto.

**Pantalla**

10. En los seis teléfonos de `ZDeviceFixture`, en ES y EN, todos los textos caben en el área segura, sin recortes ni superposiciones. `SafeAreaLayout.Dropped` sigue en 0.
11. Con los 4 perfiles del jugador y los 3 estilos del rival, las dos figuras entran completas en la escena, con margen de 3 %, durante `Presenting` desde 0,36 s. Sus cajas no se cruzan.
12. Las barras miden lo que dice el catálogo (±1 u) y crecen hacia afuera desde la línea media.
13. Las poses cumplen los límites de §7, muestreadas a 60 cuadros por segundo.
14. Al terminar no quedan cámara, figuras ni textura del estudio. Repetir la intro 20 veces no aumenta la cantidad de objetos.

**Celebración**

15. Empieza solo después del saludo, una vez por partido y según las condiciones de §9. Nunca ocurre en `PointOver`, en práctica ni en una tanda.
16. En el primer cuadro de `MatchOver`, Revancha y «Volver al inicio» funcionan como hoy. La tarjeta llega a opacidad 1 en 0,28 s.
17. Con la raqueta en alto, el ganador no queda tapado por la tarjeta ni por el encabezado en SE y 16 Pro.
18. Tras Revancha, la figura es la de `CharacterView` en el primer cuadro, y la celebración puede volver a ocurrir al final de ese partido.
19. El búfer de repetición no contiene ningún cuadro de la celebración, y la figura viva conserva `ReplayBuffer.Parts` hijos.

**Invariantes**

20. Los hashes de AGENTS §5 no cambian. Ningún test existente se edita ni se debilita.

## 12. Plan TDD por lotes

Reglas comunes:

- **RED por aserción:** el commit RED incluye los tipos nuevos con valores neutros, para que compile y falle por la aserción y no por `error CS`. Se guarda antes de implementar, en `docs/validation/evidence/2026-12-21-match-intro-vs-psa/red-N.tsv`. El GREEN va en `green-N.tsv`.
- **Suite existente:** `MatchIntroSuitePin.cs` apaga los dos interruptores de §4.2. Hace falta uno en `Tests/PlayMode` y otro en `Tests/Capture`, porque son ensamblados distintos. Los tests nuevos encienden lo que prueban y lo restauran. Uno comprueba que ambos vienen encendidos por defecto.
- Lo visual se hace con `/frontend-design`. Cada lote se cierra con capturas miradas a ojo.

| Lote | Contenido | RED esperado | Criterio de salida |
|---|---|---|---|
| **1. Reglas y tiempo (Core)** | `MatchIntroPlan`, `MatchIntroTimeline`, `MatchIntroCard`, `MatchCelebration`, `SeedFor`, `NextMatchProfile` | EditMode: `MatchIntroPlanTests` (tabla de §6), `MatchIntroTimelineTests` (un solo lanzamiento, salto, tope de 0,05 s), `MatchIntroCardTests` (barras, poses que coinciden, 16 etapas en ES y EN), `RivalPeekTests` (200 contadores), `MatchCelebrationTests` | EditMode completo en verde. Hashes de §5 iguales |
| **2. Estudio y poses 3D** | `MatchIntroStudio`, `AthletePoser`, `MatchIntroPose`, línea de `InitializePortrait` | PlayMode: `ZMatchIntroPoseTests` (límites de §7, zurdo y diestro) y `ZMatchIntroStudioTests` (encuadre de 12 combinaciones, limpieza, 20 repeticiones) | Criterios 11, 13 y 14. Capturas de las tres poses |
| **3. Pantalla y Partido clásico** | `MatchIntroView`, `MatchIntro.uss`, `FirstRunFlow.MatchIntro.cs`, bits de `Refresh`, pin de las suites | PlayMode: `ZMatchIntroFlowTests` (criterios 1 a 9, sin subjefes ni jefes), `ZMatchIntroLayoutTests` (10 y 12) | Clásico completo. Los tests existentes pasan sin editarse. **Necesita P2 y P6** |
| **4. Celebración** | `MatchCelebrationPose` | PlayMode: `ZMatchCelebrationTests` (15 a 19), con victoria, derrota, pausa, repetición y final con copa | Los tests del saludo siguen verdes. **Necesita P3 y P4** |
| **5. Camino** | «VS» con subjefes y jefes, acento de capítulo, nombre y frase | PlayMode: `ZMatchIntroCareerTests` (8 etapas con «VS», 8 sin él, «Siguiente etapa», revancha) | Criterio 1 completo. **Bloqueado por P1.** Mientras tanto, Camino queda como hoy |
| **6. Cierre** | Integrar `main`, capturas finales, informe y revisión cruzada | – | Las cuatro puertas en verde sobre el head integrado |

### 12.1 Qué se prueba sin iPhone

- **EditMode y PlayMode:** los 20 criterios.
- **Capturas** con un `ZDeviceCapture.MatchIntro.cs` nuevo, en 375×667 y 402×874, ES y EN:
  - intro clásica a 0,40 s, 1,20 s y 2,10 s;
  - los tres estilos del rival;
  - un subjefe y un jefe;
  - celebración en victoria y en derrota.
- **Cuatro puertas:** `scripts/test.sh editmode`, `scripts/test.sh playmode`, `scripts/check-release.sh` y `scripts/autoqa.sh mvp`. La feature no toca timing, gesto ni contrato, pero AutoQA se corre igual porque cambia la entrada al partido.

### 12.2 Qué necesita iPhone físico

- [ ] Los 2,24 s se sienten como presentación y no como espera, también al quinto partido seguido.
- [ ] Un toque real salta la intro y no se come el primer golpe.
- [ ] No hay tirón al abrirse las mitades ni al empezar el saque, en SE y en 16 Pro.
- [ ] Nombres y barras se leen de un vistazo, con la isla y con brillo bajo.
- [ ] Bloquear el teléfono o recibir una llamada durante la intro y volver.
- [ ] La celebración se ve completa por encima de la tarjeta.

La instalación sigue AGENTS §8.

## 13. Preguntas abiertas para Rafael

**P1. ¿Cómo conviven el «VS» y el cartel de jefe y subjefe del Camino?** Cambia lo aprobado (2 s y 4 s). Bloquea el lote 5.

- **A. Repartir el tiempo de hoy (recomendada).** Jefe: retrato con su frase 1,8 s y luego «VS» 2,2 s, 4 s en total, como hoy. Subjefe: solo «VS», con su frase incluida, 2,2 s. Un toque salta todo. Conserva los retratos, que son lo único que distingue a los jefes: en 3D son la misma figura.
- B. El «VS» reemplaza los dos carteles. Es más corto y uniforme, pero se pierden los retratos antes del partido.
- C. Primero el cartel completo y después el «VS». No cambia lo aprobado, pero son 4,2 s con subjefe y 6,2 s con jefe.

**P2. ¿Qué muestran las barras?** Necesaria para el lote 3.

- **A. Resistencia, Potencia y Control de ambos, sin números (recomendada).** Los del rival describen su estilo, pero no actúan en su juego.
- B. Estadísticas reales del jugador, como racha o rally más largo. El rival no tiene ninguna, así que no habría comparación.
- C. Otros tres atributos del rombo, a elección de Rafael.

**P3. ¿Quién celebra al final?** Necesaria para el lote 4.

- **A. Siempre el ganador, sea el jugador o el rival (recomendada).** Se parece a una transmisión y el perdedor aplaude.
- B. Solo cuando gana el jugador. En la derrota queda el saludo de hoy.

**P4. En la final ganada, ¿qué va primero?** Necesaria para el lote 4.

- **A. La copa como hoy y luego la celebración en la cancha (recomendada).**
- B. Primero la celebración y después la copa. Atrasa la copa unos 3 s o más.
- C. El campeón 3D levanta la copa. Necesita un modelo nuevo y queda para otra tanda.

**P5. ¿El «VS» también va en los retos por código y en el Desafío diario?** No bloquea.

- **A. No por ahora (recomendada).** Es el alcance que se pidió, y esos modos siguen con la placa «vs».
- B. Sí, en los dos. El reto entre amigos calza bien con un «VS», y el cambio sería chico.

**P6. ¿Se quita la placa «vs» de 1,48 s cuando ya se vio la intro?** Necesaria para cerrar el lote 3.

- **A. Sí, solo en esos partidos (recomendada).** Dos presentaciones seguidas dicen lo mismo. La placa sigue en las etapas normales, los retos y el diario.
- B. No, se dejan las dos.

## 14. Fuera de alcance

- Subir las estadísticas o la dificultad de los jefes.
- Cosméticos 3D, modelos nuevos y una copa 3D.
- Música, sonidos y narración nuevos.
- Iluminación, reflejos, equipación, remates del golpe y celebración de punto, que son del Pase Pro 3D.
- Un ajuste para apagar la intro.
- Física, timing, IA, reglas, umbrales, presets y hashes.
