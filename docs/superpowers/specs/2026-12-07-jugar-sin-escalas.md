# Jugar sin escalas

7 dic 2026. SP-53, plan del 7 dic, ítem 3. Base `main` `bece39c` (`bece39c78a6b03cf63cbabf3bb534a74b5d5cdef`). Solo front/UI del menú de inicio.

**Estado: BORRADOR. Nada de esta spec está aprobado.** Rafael autorizó partir el plan (7 dic 8:35, vía SC-Lead: «Sí, parte con ese plan en ese orden»). Eso no aprueba esta spec, sus criterios ni sus preguntas. Hoy no hay delegación. RED e implementación empiezan solo con el **sí literal de Rafael** a esta spec y a las preguntas de §8, registrado en `docs/reviews/2026-11-18-po-approvals.md`.

Unidades: **u** son unidades del panel de UI Toolkit (lo que el USS llama `px`). Los perfiles de teléfono son los de `ZDeviceFixture.Phones` (`ZDeviceFixture.cs:30-36`: SE, Mini, Pro y ProMax).

## 1. Contexto: el flujo en `bece39c`

**Menú.** `FirstRunFlow.BuildMenu` (`FirstRunFlow.cs:107-142`) arma `menu-controls` en este orden:

1. la etiqueta «Nivel del rival» (`:121`, clase `sc-menu-label`);
2. la fila `menu-levels` (`:122-127`), un control segmentado con `menu-level-easy|medium|hard` («Fácil», «Media», «Difícil»), cada uno con `SelectLevel`;
3. `menu-play` «Jugar» (`:128`), el botón primario;
4. `menu-drill` «Entrena tu golpe» (`:129-130`); la fila `menu-links` con `menu-howto`, `menu-records` y `menu-credits` (`:131-134`); los interruptores `menu-sound`, `menu-music` y `menu-hand` (`:136-139`); `menu-practice` (solo DEV, `:140`) y `menu-build` (`:141`).

**Nivel y persistencia.**
- `Initialize` lee `PlayerPrefs` `LevelKey` = `"sc.firstRun.level"`. Si no hay valor o está fuera de `Easy..Hard`, usa `AiLevel.Medium` (`:87-88`). Luego llama a `SelectLevel(Level)` (`:91`).
- `SelectLevel` (`:600-605`) asigna `Level`, guarda la clave al toque (`SetInt` + `Save`) y marca `sc-level--selected` en el botón elegido.
- `Play` (`:607-612`) no pide elegir nivel: si el tutorial no se ha visto, abre el tutorial con `OpenTutorial(true)`; si ya se vio, llama a `StartMatch`.
- `StartMatch` (`:613-620`) asigna `rally.Level=Level` y arranca el partido. `FinishTutorial` (`:541-545`) también llama a `StartMatch` cuando el tutorial lo abrió el primer Jugar.
- El tutorial tiene 5 pasos, o 6 cuando «Saque nuevo» está encendido (`:525`), que es el default desde el 22 nov (AGENTS §7). El brief dice «cinco pasos»; los criterios de abajo no dependen de cuántos pasos tenga.

**Hallazgo.** Jugar ya entra directo con la última dificultad guardada (Media si no hay una válida). Lo que cambia este ítem es lo que se ve: hoy la elección de nivel está justo encima de Jugar y se lee como un paso previo. El cambio es de presentación y de dónde se elige el nivel. No cambia cómo se juega.

**Pantallas.**
- `FirstRunScreen` tiene `None, Menu, Tutorial, Credits, Records, Drills, DrillEnd` (valores 0 a 6, `:13`).
- Cada capa se muestra solo con su `Screen` (`Refresh`, `:765-770`) y existe solo con el juego en pausa.
- `Refresh` empaqueta `(int)Screen` en los 3 bits bajos de su clave (`:762`): cabe un valor más (7), no dos.

**Métricas.** Todo botón creado con `Add` registra `UserEvents.Menu(MetricsScreen,name)` antes de su acción (`:305-308`). `MetricsScreen` (`:503-512`) traduce la pantalla a texto. Una pantalla nueva necesita un texto propio en ese `switch`.

**Pausa.** La tarjeta de pausa (`:546-557`) tiene Continuar, Salir al menú, Sonido y Música. No tiene selector de nivel.

**Tests que hoy dependen de `menu-level-*` en el menú principal:**
- `ZFirstRunMenuTests.cs`: `:34`, `:40`, `:55`, `:69-71`, `:86-89`, `:96`, `:102-107` y `:171`;
- `ZUserMetricsFlowTests.cs:30`, `ZPointEndMetricTests.cs:24`, `ZPointSummaryTests.cs:95`, `ZAudioScapeTests.cs:241` y `ZUiLookTests.cs:35`;
- la herramienta de captura `ZFirstRunCapture.cs:81`, que está en el ensamblado aparte `SquashClash.Capture`.

**Corrección al brief:** `ZFirstRunMatchFlowTests` **no** usa `menu-level-*`. Solo hace clic en `menu-play` (`:19`, `:51`) y no debería cambiar.

## 2. Alcance

- Jugar entra directo al partido con el nivel guardado en `sc.firstRun.level`, o con Media si no hay uno válido. Esto ya lo hace el código (§1); el ítem lo fija con criterios.
- Se quitan del menú principal la etiqueta «Nivel del rival» y la fila `menu-levels`.
- La dificultad se cambia en una pantalla aparte, a la que se entra desde el menú principal (§3). Esa pantalla reusa `SelectLevel` y la misma clave `sc.firstRun.level`. No se crea otra persistencia.
- Textos en español neutro, con tuteo. Nombres de controles estables y buscables.
- Se ajustan los tests listados en §6.2, solo en la forma de elegir el nivel y en los nombres. Hace falta la autorización de la pregunta P6.

## 3. Fuera de alcance

- Física, `RallyParams`, presets, `DefaultPreset.json`, umbrales, tolerancias, oráculos y los hashes de AGENTS §5.
- El reloj de producción: `BallSimulationHost` no se toca.
- El default (Media), los tres niveles y cómo el rival usa `AiLevel`.
- «Entrena tu golpe», récords, créditos, práctica DEV, sonido, música, mano, la repetición y la tarjeta de resultado.
- El tutorial: su contenido y su compuerta no cambian (P2).
- Clases nuevas de línea de métricas (ver P7).
- La pausa: no tendrá selector de nivel. Un partido en curso no cambia de nivel.
- En este PR no se implementa código, no se fusiona y no se instala nada en el iPhone.

## 4. Diseño propuesto (pendiente de P1–P7)

Las decisiones de arquitectura las toma Claude (AGENTS §2). Lo que es de producto queda en §8.

- **Entrada en el menú.** Un botón `menu-difficulty` con el texto «Dificultad: Media» (o «Dificultad: Fácil» o «Dificultad: Difícil»), según P3. Si P3 es no, el texto es solo «Dificultad». Cada `SelectLevel` actualiza el texto; `Refresh` no lo toca, así que no hay asignaciones por cuadro.
  - **Ubicación (P4).** La recomendación es una placa propia de ancho completo, con el mismo estilo que «Entrena tu golpe» (`sc-menu-drill`: 48 u de alto, 15 px de letra), debajo de `menu-drill` y encima de `menu-links`.
  - **Por qué no la fila de links** (estimación leyendo el código, sin Unity; se mide en RED):
    - el panel mide ≈ 390 u de ancho en Mini, Pro y ProMax, menos 2 × 24 u de padding (`Hud.uss:318`), así que el contenido tiene ≈ 342 u;
    - con una cuarta placa, la fila reparte ≈ 318 u en 5 partes (`¿Cómo se juega?` tiene `flex-grow: 2`, `Hud.uss:364`), y cada placa simple queda en ≈ 64 u;
    - «Dificultad: Difícil» a 15 px necesita ≈ 140–150 u. No cabe sin achicar la letra o partir la línea, y las dos cosas cambian tamaños que hoy existen.
- **Pantalla aparte.** Nuevo `FirstRunScreen.Difficulty`, con el valor 7: el último que cabe en la clave de `Refresh`. Tiene una capa `difficulty-layer` con el mismo patrón que Créditos y Récords: `sc-menu-layer sc-credits sc-wall`, `safeArea.Fit(…,MenuTop,MenuBottom)` y visible solo con su `Screen`. Contiene:
  - el título `difficulty-title` «Dificultad»;
  - la línea `difficulty-lead` «Elige el nivel del rival.»;
  - el control segmentado `difficulty-levels`, con la clase `sc-level-row` actual, y los botones `difficulty-level-easy|medium|hard` («Fácil», «Media», «Difícil») que llaman a `SelectLevel`;
  - el botón `difficulty-back` «Volver», con `sc-button--primary`, que vuelve al menú.
- **Al tocar un nivel** (P5): se marca, se guarda y la pantalla sigue abierta hasta «Volver».
- **Apertura.** `OpenDifficulty()` hace algo solo desde `Screen==Menu`, igual que `OpenCredits` y `OpenRecords` (`:284-304`). `CloseDifficulty()` hace algo solo desde `Screen==Difficulty`. Las dos registran `Menu("difficulty","open")` y `Menu("menu","open")`, como las otras pantallas.
- **Nombres nuevos.** Los botones de nivel cambian de nombre a `difficulty-level-*`. Así, un test que siga buscando `menu-level-*` falla con «missing element», en vez de hacer clic en un botón oculto sin que nadie lo note. `menu-level-*` y `menu-levels` dejan de existir.
- **Métricas** (P7): `MetricsScreen` agrega `Difficulty=>"difficulty"`. No hay clase nueva de línea, y `match-start.difficulty` sigue igual.
- **No cambia:** `Play`, `StartMatch`, `FinishTutorial`, `Initialize` (salvo crear la capa), la clave y el default.

## 5. Criterios de aceptación (propuesta; no aprobados)

Se verifican en PlayMode. Los de layout se verifican en los cuatro perfiles y en DEV y prod.

- **C1. Jugar directo.** Con `sc.firstRun.tutorialSeen`=1 y `sc.firstRun.level`=k guardado antes del boot (k = 0, 1 y 2), **un solo** `Click("menu-play")`, sin ningún clic previo en un control de nivel, deja:
  - `flow.Screen==None`, `rally.Match` no nulo y `rally.Level==(AiLevel)k`;
  - el reloj sin pausa y `menu-layer` oculto.
- **C2. Default.** Sin la clave, o con −1, 3, `int.MinValue` o `int.MaxValue` guardados: Jugar arranca en `Medium`. Si P3 es sí, `menu-difficulty` dice «Dificultad: Media».
- **C3. Cambiar, volver y jugar.** Con un clic en `menu-difficulty`:
  - `Screen==Difficulty`, `difficulty-layer` visible, `menu-layer` oculto, el reloj en pausa y `rally.Active` falso.
  - Un clic en `difficulty-level-hard` deja `flow.Level==Hard`, la clave en 2 y la clase `sc-level--selected` solo en ese botón.
  - Un clic en `difficulty-back` vuelve a `Screen==Menu`. La entrada dice «Dificultad: Difícil» (con P3 sí) y Jugar arranca con `rally.Level==Hard`.
  - Se repite con Fácil y Media.
- **C4. Sobrevive un reinicio.** Se elige un nivel en la pantalla aparte y se hace `Shutdown` y `Boot` con el valor guardado. Queda `flow.Level` igual y el texto de la entrada igual. Al abrir la pantalla, el nivel aparece marcado. Jugar usa ese nivel.
- **C5. El menú ya no pide elegir.**
  - No existen elementos `menu-levels` ni `menu-level-easy|medium|hard`.
  - Bajo `menu-layer` no se ve ninguna `Label` con el texto «Nivel del rival».
  - Bajo `menu-layer` no se ve ningún `Button` cuyo texto sea exactamente «Fácil», «Media» o «Difícil».
  - `menu-difficulty.worldBound.yMin ≥ menu-play.worldBound.yMax`: la entrada no queda entre el título y Jugar.
- **C6. Jugar sigue mandando.** `ZUiLookTests.Menu_PlayAndTheWordmarkLeadTheHierarchy` pasa sin cambios: Jugar tiene al menos 1,4 veces el área de cualquier otro botón del menú, incluida la entrada nueva.
- **C7. Compuerta del tutorial intacta.** Con `tutorialSeen`=0, Jugar abre `Screen==Tutorial`, y el último paso dice «¡A jugar!». Al terminar el tutorial arranca el partido con `rally.Level` igual al nivel guardado. `ZFirstRunTutorialTests` pasa sin cambios.
- **C8. Solo desde el menú.**
  - `OpenDifficulty()` no hace nada durante un partido (`Screen==None`), en la pausa ni en Tutorial, Credits, Records, Drills o DrillEnd.
  - `pause-layer` no tiene descendientes `difficulty-*` ni botones con «Fácil», «Media» o «Difícil».
  - El nivel de un partido en curso no cambia.
- **C9. Cabe y se toca.** En los cuatro perfiles, en DEV y en prod:
  - `AssertFits("menu-layer")` y `AssertFits("difficulty-layer")` pasan;
  - cada `Button` de `difficulty-layer` mide ≥ 44 u de alto y de ancho;
  - la entrada pasa `AssertReadable` (sin cortes ni saltos) con su texto más largo, «Dificultad: Difícil»;
  - `ZShotDrillMenuLayoutTests.Menu_EntryFitsUnderJugar` y `ZDeviceLayoutTests.Menu_FitsInsideTheSafeArea` pasan sin cambios.
- **C10. Métricas (si P7 es sí).**
  - Abrir la pantalla escribe una línea `menu` con `screen=="difficulty"` y `action=="open"`.
  - Un nivel escribe `screen=="difficulty"` y `action=="difficulty-level-<id>"`.
  - «Volver» escribe `menu`/`open`.
  - No aparece ninguna clase de línea nueva.
  - `match-start.difficulty` refleja el nivel elegido (`ZUserMetricsFlowTests` ya lo comprueba con "Hard").
- **C11. Sin basura.** `Refresh_AllocatesNothing…` se amplía con la pantalla de dificultad abierta: 2000 llamadas a `Refresh` asignan 0 bytes.
- **C12. Nada fuera del front.**
  - El diff no toca `Core/`, `BallSimulationHost`, `RallyParams`, presets, `DefaultPreset.json` ni `scripts/`.
  - `BatchLaunch_KeepsTheOldBoot…` sigue dando `ec3ff68ebdfa`.
  - `RivalAiTests` y los hashes de §5 no cambian.

## 6. Pruebas

### 6.1 Sin iPhone (Mac del PO, gate oficial)

- Un archivo nuevo de PlayMode, `ZPlayDirectTests.cs`, sobre `ZFirstRunFixture` y `ZDeviceFixture`, cubre C1–C5 y C7–C11.
- **RED por aserción, corrido y guardado antes de implementar** (nota de #131), con README y XML como evidencia. Un `.log` nunca cuenta como prueba.
- Puertas sobre el head final: `scripts/test.sh editmode`, `scripts/test.sh playmode` y `scripts/check-release.sh`.
- **AutoQA no es obligatorio**, porque el cambio no toca timing, gesto ni contrato: las capas del menú no existen durante el juego. Si la implementación tocara `GesturePreview.OverUi`, AutoQA pasa a ser obligatorio (AGENTS §3).
- Una falla de entorno no es verde. `NotEvaluated`, un test cancelado o uno incompleto nunca cuentan como aprobados.

### 6.2 Tests existentes que cambian (requiere P6)

Cambia solo la forma de elegir el nivel (abrir la pantalla, elegir y volver) y el nombre `menu-level-*` → `difficulty-level-*`. No cambian umbrales, tolerancias ni lo que cada test afirma sobre el resultado.

| Archivo:línea | Hoy | Después |
|---|---|---|
| `ZFirstRunMenuTests.cs:34`, `:40` | clic y clase en `menu-level-<n>` en el menú | abre `menu-difficulty`, clic en `difficulty-level-<n>`, volver; la clase se mira en `difficulty-level-<n>` |
| `ZFirstRunMenuTests.cs:55` | `menu-level-medium` marcado | `difficulty-level-medium` marcado |
| `ZFirstRunMenuTests.cs:69-71` | marcas en `menu-level-*` al arrancar | marcas en `difficulty-level-*`; con P3 sí, también el texto de `menu-difficulty` |
| `ZFirstRunMenuTests.cs:86-89` | elige Difícil en el menú | elige Difícil en la pantalla aparte |
| `ZFirstRunMenuTests.cs:96` | `menu-level-easy` oculto durante el partido | `menu-difficulty` y `difficulty-level-easy` ocultos |
| `ZFirstRunMenuTests.cs:102-107` | `EachLevelButton_SelectsItsLevel` en el menú | lo mismo, con la pantalla aparte abierta |
| `ZFirstRunMenuTests.cs:171` | alto ≥ 44 de `menu-level-*` en el menú | `menu-level-*` se cambia por `menu-difficulty`; los botones de nivel los cubre C9 |
| `ZUserMetricsFlowTests.cs:30` | `Click("menu-level-hard")` | pantalla aparte → `difficulty-level-hard` → volver |
| `ZPointEndMetricTests.cs:24` | `Click("menu-level-hard")` | igual que arriba |
| `ZPointSummaryTests.cs:95` | `Click("menu-level-medium")` | igual, con Media |
| `ZAudioScapeTests.cs:241` | +1 clic de UI al tocar `menu-level-easy` | sigue midiendo +1 clic por toque, contando desde la pantalla aparte abierta |
| `ZUiLookTests.cs:35` | `menu-level-easy` en Rubik-Bold | `difficulty-level-easy` en Rubik-Bold, medido con la pantalla abierta |
| `ZFirstRunCapture.cs:81` (captura, `SquashClash.Capture`) | captura `menu-level-hard` | captura la pantalla de dificultad |

Siguen sin cambios: `ZFirstRunMatchFlowTests`, `ZFirstRunFixture` y los tests que solo usan la clave `sc.firstRun.level` (`ZFirstMatchHintsTests.cs:424-429`, `ZReplayRecorderTests.cs:32`, `ZReplayPlayerTests.cs:32`, `ZPointReactionPoseTests.cs:325`). Si otro test existente falla en la implementación, se registra y se para, sin editarlo ni reintentar.

### 6.3 Con iPhone (después del sí, la implementación y la fusión; no ahora)

Instalación según AGENTS §8: SC-PM coordina con Rafael una ventana antes de la build, y la build se hace con el perfil vigente.

1. Build: `0.1.0+<sha> dev` desde `main` con el cambio. Se anota el `CFBundleVersion`.
2. Primera apertura con el tutorial ya visto: Jugar entra **de inmediato** al partido, con la placa «vs». Se anota el nivel con que arrancó.
3. Desde el menú: se encuentra la entrada «Dificultad», se abre y se ve qué nivel está marcado. Se elige otro y se vuelve. Se anota si se entiende sin explicación.
4. Jugar arranca en el nivel recién elegido.
5. Se cierra la app (se quita de la multitarea), se vuelve a abrir y se comprueba que el nivel sigue.
6. En la pausa de un partido no hay selector de nivel.
7. En el iPhone 16 Pro, ni la entrada ni la pantalla aparte tapan otros controles.
8. Se anota: nivel inicial, cada cambio, si sobrevivió al reinicio, si algo se ve cortado y comentarios de Rafael.

## 7. Reglas de AGENTS.md que aplican

- AGENTS es ley. No se modifican specs, escenarios, umbrales, tolerancias, oráculos ni criterios para que algo pase (§3). Cambiar criterios es exclusivo del PO (§7).
- Solo esta spec, en la rama `docs/jugar-sin-escalas`, con un PR docs-only. No se fusiona sin el sí literal de Rafael (hoy no hay delegación).
- Implementación, cuando haya sí:
  - Claude implementa con Sonnet y `/frontend-design`, y su revisión no es independiente. Codex hace la revisión cruzada en solo lectura (§2).
  - Un incremento = una rama y una PR, con commits pequeños.
  - Ante un defecto o una sorpresa, se registra y se para.
- TDD con `scripts/test.sh editmode|playmode [filtro]`: RED válido por aserción y luego GREEN. Cero tests, un XML viejo o errores CS no cuentan. El gate oficial de PlayMode es el Mac del PO. Un solo Unity a la vez (§3).
- Zonas protegidas (§4): no se tocan timing, contrato de contacto, reloj (`ClockMap`/`SimClock`, `BallSimulationHost`), física P2, solver, M2-4, `DefaultPreset.json` ni `SimulationKey`. Los hashes de §5 no cambian, y si cambiaran se declara y se para.
- No se lee, imprime, edita ni versiona `scripts/device.env`. No se editan `scripts/*.sh`.
- Código, identificadores y commits en inglés; documentación en español; textos de la app en español neutro, con tuteo.
- Fusión, cuando corresponda (§2): head local y remoto exactos, árboles limpios, merge commit con el head aprobado como segundo padre y `--match-head-commit`.

## 8. Preguntas sí/no para Rafael (ninguna aprobada)

| # | Pregunta | Recomendación |
|---|---|---|
| P1 | ¿La dificultad se cambia desde una entrada «Dificultad» del menú principal que abre una pantalla propia, y **no** desde la pausa ni desde un menú de ajustes nuevo? | **Sí** (SC-PM). |
| P2 | ¿El primer Jugar sigue pasando por el tutorial (cinco pasos, o seis con «Saque nuevo», que es el default) si aún no se ha visto? | **Sí**: no cambiar el onboarding en este ítem. |
| P3 | ¿La entrada muestra el nivel actual («Dificultad: Media»)? | **Sí** (SC-PM). |
| P4 | ¿La entrada va como **placa propia de ancho completo**, del mismo estilo que «Entrena tu golpe» y debajo de ella, en vez de como cuarta placa en la fila de ¿Cómo se juega? / Récords / Créditos? | **Sí** (Claude). La estimación de §4 indica que «Dificultad: Difícil» no cabe como cuarta placa sin cambiar tamaños de letra o márgenes que hoy existen. Esto difiere de la propuesta del brief, que la ponía en la fila de links. |
| P5 | En la pantalla de dificultad, ¿tocar un nivel lo marca y lo guarda, **y la pantalla queda abierta hasta «Volver»** (en vez de volver sola al menú)? | **Sí** (Claude): se ve qué quedó elegido, como en el selector de tandas. |
| P6 | ¿Autorizas cambiar los tests existentes de §6.2, solo en la forma de elegir el nivel y en los nombres `menu-level-*` → `difficulty-level-*`, sin tocar lo que afirman? | **Sí** (Claude). Sin este sí no empieza RED. |
| P7 | ¿Los toques de la pantalla nueva quedan en la línea `menu` que ya existe, con `screen` = `"difficulty"`, sin una clase de línea nueva? | **Sí** (Claude). Todo botón del menú ya registra su toque (`FirstRunFlow.cs:305-308`), así que la pantalla necesita un nombre. Dejarla como `"menu"` confundiría las métricas. |

Además, el sí a la spec cubre los textos nuevos de §4: «Dificultad», «Dificultad: Fácil/Media/Difícil», «Elige el nivel del rival.» y «Volver».

## 9. Riesgos y notas

- `FirstRunScreen.Difficulty` = 7 ocupa el último valor que cabe en los 3 bits de la clave de `Refresh` (`FirstRunFlow.cs:762`). Una pantalla más obligaría a correr los bits. No es parte de este ítem.
- `ZUiLookTests.cs:35` lee la fuente resuelta. Se mide con la pantalla abierta para no depender de cómo resuelve el estilo un elemento con `display: none`.
- La captura `ZFirstRunCapture` está en un ensamblado aparte. En la implementación se comprueba si `scripts/test.sh playmode` la incluye, y se declara.
- Las medidas de §4 son estimaciones leyendo el código. La prueba de C9 las mide de verdad.

## 10. Registro de aprobación

Pendiente. Falta el sí literal de Rafael a la spec y a P1–P7. Cuando llegue, se anota aquí con la fecha, la hora y la cita, y en `docs/reviews/2026-11-18-po-approvals.md`.
