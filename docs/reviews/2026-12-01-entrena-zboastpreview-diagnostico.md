# Diagnóstico: NullReferenceException en ZBoastPreviewTests (Entrena tu golpe, PR 1)

1 dic 2026. Claude Opus (`claude-opus-5-5`), en solo lectura. Rama `feat/entrena-tu-golpe`, head `1e1c7f7603ae105af01f77ba9361ca135069f65b`; base `main` `1f321da620096cc6683bcc43c6d0f66240aa7628`. No se editaron código, tests, scripts, presets ni la spec. No se fusionó ni se instaló nada.

## Fallo observado (gate oficial, sin reintento)

- PlayMode: 957 en total, 956 pasaron y 1 falló. XML con SHA-256 `b234e170…9eb4b`, preservado byte a byte en `Logs/evidence/gates-entrena-golpe-1e1c7f7/playmode-results.xml` (ignorado).
- `ZBoastPreviewTests.TheView_OnlyReads_TheGestureAndTheController_AndWritesNoMetrics`: `System.NullReferenceException`, `MoveNext () [0x000ac] … ZBoastPreviewTests.cs:117` (XML, línea 4775). Sus tres tests hermanos pasaron en la misma corrida (15:36:57–15:36:58Z).
- Corrección al encargo: en el archivo actual `:116` es `string path=app.Metrics?.CurrentFilePath…` y `:117` es la tupla `before=(preview.M24.Phase, …)`.

## a. Qué queda null y por qué

**El objeto null es `preview.M24`.**

1. **Mapeo IL → línea.** Se desensambló `MoveNext` de `<TheView_OnlyReads_…>d__17` en `Library/ScriptAssemblies/SquashClash.Runtime.Tests.dll` (compilado a las 12:32, antes del gate) usando su PDB portable. Se hizo con un lector de `System.Reflection.Metadata` en el scratchpad, sin tocar el repo. El punto de secuencia `IL_00ac` abre la línea `117:13-117:204`, así que la línea de la excepción es la 117. Las únicas desreferencias de tipos por referencia en esa línea son:
   - `ldfld preview` → `callvirt GesturePreview::get_M24` → `callvirt M24Model::get_Phase` (`IL_00af–IL_00b9`), y lo mismo para `P`, `Side` y `Aim`;
   - `ldfld controller` → `get_AttemptConsumed`, `get_LastRecord`, `get_LastSolution`, `get_LastBoast`.

   `LastSolution` y `LastBoast` son structs (`ShotSolver.cs:15`, `BoastSolver.cs:9`): leer `.Reason` y `.Evaluations` no puede lanzar NRE.
2. **`controller` no es null.** Ya se desreferenció en `Boot` (`ZBoastPreviewTests.cs:40-41`) y en `SideTouch` (`:49`).
3. **`preview` no es null.** `AppBootstrap` siempre agrega `GesturePreview` (`AppBootstrap.cs:288`), y los tres tests hermanos, con el mismo `Boot`, lo usan sin falla.
4. **Por lo tanto, falla la desreferencia de `M24` en `get_Phase`.** `M24` tiene `private set` (`GesturePreview.M24.cs:10`) y se asigna en un único lugar, al procesar un `Began` (`GesturePreview.cs:96`). Con `gesture.control=2`, que el test fija en `:33`, ahí nunca queda null. Cada `Boot` recarga la escena (`PlayModeTestWorld.ClearApp`, `ZBoastPreviewTests.cs:30`), de modo que `GesturePreview` es nueva y `M24` parte en null.

**Conclusión de (a):** el `Began` que manda el test en `Send(at,Phase.Began,0)` (`:115`) no llegó a `GesturePreview.cs:96`. El `Moved` siguiente se descarta porque no hay gesto activo (`GesturePreview.cs:109`), y `M24` sigue null cuando la línea 117 lo lee. Un `Began` que llegara a `:96` no deja ese estado.

**Puntos donde el `Began` puede caerse antes de `:96`.** Se leyeron todos; la evidencia guardada no permite decidir entre ellos:

| # | Dónde | Condición | Cómo se activa en el test |
|---|---|---|---|
| R1 | `ShotController.cs:250` (`CanBegin`, motivo `outside-reception`), llamado desde `GesturePreview.cs:82-83` | `eventTime < app.Host.LaunchRealTime` | El test manda el `Began` en `start+0`, con `start=app.Host.LaunchRealTime` (`ZBoastPreviewTests.cs:37,45`). Es el borde exacto. Input System 1.20.1 guarda `t + offset` al encolar (`InputSystem.cs:2605-2608`) y devuelve `(t+offset) − offset` al despachar (`InputEvent.cs:172-176`). El offset se refresca al empezar cada update (`InputManager.cs:3289`). Si el offset cambia entre el encolado y el despacho, o si el redondeo de la suma en doble precisión deja el valor un ULP por debajo, queda `e.time < LaunchRealTime` y el `Began` se rechaza. |
| R2 | `TouchInputAdapter.cs:71,75` | `!focused`, `paused` o `e.time < canceledBefore` | `OnApplicationFocus(false)` u `OnApplicationPause(true)` del editor en ese instante (`TouchInputAdapter.cs:85-86`). |
| R3 | `GesturePreview.cs:78` (`ContextChanged`) | `app.Clock.Paused` o `resume.IsVisible` | Una pérdida de foco o una pausa del editor llama a `SuspendForSystem` → `ResumeOverlay.Suspend` → `Clock.Paused=true` (`AppBootstrap.cs:334-354`, `ResumeOverlay.cs:28-33`). |

R1 depende de valores de tiempo que cambian en cada corrida. R2 y R3 dependen de eventos del sistema operativo. Los tres son intermitentes y ninguno pasa por el código nuevo de la rama. Las otras salidas de `CanBegin` no aplican: `Available` se afirma verdadero en `:41`, `AttemptConsumed` se pone en falso al lanzar (`ShotController.cs:140`) y `closedAt` en null (`:141`). `M24ViewportChanged` exige `M24` activo (`GesturePreview.M24.cs:38`). `InputAreaOverride` y `UiBlocker` los anula el test (`:36`).

**Lo que no se pudo ver.** `AuditM24Input` encola una línea `m24-input-filtered` con el motivo (`GesturePreview.M24.cs:140-148`), pero `PlayModeTestWorld.ClearApp` borra el archivo de métricas después de cada test (`PlayModeTestWorld.cs:10-13`). La consola del test fallido muestra las mismas tres líneas de arranque que sus hermanos que pasaron (XML, líneas 4778-4781). Por eso no hay evidencia guardada de cuál de R1–R3 ocurrió.

## b. ¿Lo causa la rama?

**No.** Hay tres pruebas.

1. **Mismo fallo sin la rama.** El 30 nov a las 11:54:23Z, en `sc-vs-oficial` (head `4de35fe`, que parte de `1adb5ad` #125 y no tiene ningún archivo `ShotDrill*`), falló el test hermano `FrontWallTouch_NeverShowsTheZone`. Fue la misma `System.NullReferenceException`, en `ZBoastPreviewTests.cs:91` (`preview.M24.HasAim`, el mismo patrón: `Began` en `t=0` y luego lectura de `M24`). La corrida dio 924 en total y 923 pasaron; está en `sc-vs-oficial/Logs/playmode-results.xml`, línea 4741, y se leyó sin modificarlo. Entre `4de35fe` y `1e1c7f7`, el archivo de test es idéntico. En el camino del toque solo cambia `OverUi` (`GesturePreview.cs:70`), que este test reemplaza con `input.UiBlocker=_=>false` (`:36`).
2. **Frecuencia.** Se revisaron 26 XML de PlayMode guardados en `Logs/` de los worktrees y en los archivos del clon principal (24–30 nov y 1 dic). Este test pasó 24 veces y falló 2: el gate de `1e1c7f7` y su copia en evidencia, que son la misma corrida. `FrontWallTouch` pasó 25 y falló 1 (`4de35fe`). `HeldSideTouch` y `HeldStill` pasaron 26 de 26. El fallo cambia de test dentro del mismo fixture, lo que encaja con un problema intermitente del `Began` en `t=0` y no con un efecto del código nuevo.
3. **El código de la rama no toca ese camino.**
   - `AppBootstrap.cs:60` solo agrega una propiedad (`GetComponent`). `AppBootstrap.cs:294` agrega `ShotDrillMode` después de `GesturePreview` (`:288`) y de `RallyDirector` (`:293`), y antes de `RivalServeRitualView`; no cambia el orden en que se inicializan los componentes que ya existían.
   - `ShotDrillMode.Initialize` solo se suscribe a `host.Launched`, `controller.ShotResolved` y `rally.ModeChanged` (`ShotDrillMode.cs:38-40`). Con `Current==null`, cada handler sale enseguida (`:84-85`, `:99-100`, `:121`). En este test nunca se llama `Begin`, así que no hay `tuning.Set` ni `LaunchCurrent` adicionales.
   - `ShotDrills` solo tiene estado estático inmutable: `All` es `ReadOnly` y `VerdictCount` es `readonly` (`ShotDrills.cs:30,58`).
   - `ZShotDrillModeTests` corre después de `ZBoastPreviewTests` (orden del XML), así que no puede dejar estado que afecte a este test.
   - La única diferencia de orden es que `ShotDrillMode` se suscribe a `rally.ModeChanged` antes que el `OnUserModeChanged` de `AppBootstrap` (`:296`) y a `host.Launched` después de `GesturePreview` (`GesturePreview.cs:61`). Sus handlers no hacen nada mientras no haya una tanda activa.

   Ninguna de las condiciones R1–R3 lee algo que la rama cambie.

## c. Corridas dirigidas (una por checkout, bajo `/Users/rafaallendes/sc-unity.lock`)

El lock se tomó con `until mkdir …` y se soltó con `trap … rmdir` a la salida: tomado a las 16:13:17Z y liberado a las 16:13:47Z. Antes de tomarlo hubo que esperar a que otra sesión liberara el lock. Comando: `./scripts/test.sh playmode ZBoastPreview`. No se corrió nada más (ni la suite completa, ni EditMode, ni AutoQA, ni check-release).

| Checkout | Head | RESULT | XML (inicio–fin) | SHA-256 del XML |
|---|---|---|---|---|
| Rama (este worktree) | `1e1c7f7` | `total=4 passed=4 failed=0 skipped=0`, exit 0 | 16:13:25Z–16:13:26Z | `73cb3e00607d4bf9…` |
| `main` (worktree temporal desacoplado en el scratchpad) | `1f321da` | `total=4 passed=4 failed=0 skipped=0`, exit 0 | 16:13:44Z–16:13:46Z | `806dcc585352be33…` |

- Evidencia en `Logs/evidence/diag-zboastpreview-20261201/{head-1e1c7f7,main-1f321da}/` (ignorada): `summary.log`, `playmode-results.xml` y `playmode.log`. Las dos corridas pasaron sin errores CS en el log.
- El checkout de `main` partió con una copia de `Library` de este worktree para no reimportar todo. Unity recompiló los scripts (`playmode.log`: «Requested script compilation…», `CompileScripts: 4231.378ms`). La `SquashClash.Runtime.dll` resultante no contiene el símbolo `ShotDrillMode` (0 apariciones, frente a 3 en la rama), así que se probó el código de `main`.
- `scripts/device.env` se copió sin cambios al checkout temporal (`cmp` idéntico). El worktree temporal se retiró con `git worktree remove`, sin `--force`, después de copiar su evidencia.
- **Lectura:** el test pasa en la rama y en `main`. No se reproduce el fallo en un fixture aislado. Que la corrida pasara no se toma como aprobación: confirma que el fallo no es determinista en la rama. Junto con el fallo del 30 nov en `4de35fe`, apunta a un problema intermitente que ya existía. No distingue entre R1, R2 y R3.

## d. Caminos, sin tocar `ZBoastPreviewTests.cs` (ninguno implementado)

| # | Camino | Qué resuelve | Riesgo |
|---|---|---|---|
| D1 | No cambiar el código del PR 1. Registrar el fallo como intermitente y anterior a la rama, con este diagnóstico, y que SC-Lead decida si autoriza **una** corrida oficial nueva de PlayMode sobre el mismo head. Hay un precedente: en #121, SC-PM autorizó una corrida nueva tras un benchmark intermitente (AGENTS §6). | Destraba el gate sin tocar el código. | Bajo para el producto. Si se hace sin una decisión explícita, contraviene §2 («no reintentar para obtener Pass»). El problema intermitente sigue en `main` (ver la nota de frecuencia). |
| D2 | Cambiar el orden de inicialización o quitar `ShotDrillMode` de `AppBootstrap`. | Nada: no hay relación causal (b.3). | Alto: cambia el diseño aprobado sin motivo y no evita el fallo, que también ocurre sin la rama. **No recomendado.** |
| D3 | Un incremento aparte, fuera de este PR, de solo diagnóstico: dejar visible el motivo de un `Began` rechazado. Por ejemplo, que `PlayModeTestWorld.ClearApp` conserve el archivo de métricas o la línea `m24-input-filtered` cuando el test falla, o un `Debug.Log` en el editor con el motivo en `AuditM24Input`. | Decide entre R1 (borde de tiempo) y R2/R3 (foco o pausa del sistema) la próxima vez que ocurra. | Bajo. Toca la infraestructura de tests o el código de gesto (zona sensible del gesto). Requiere su propio encargo y su propia revisión. |
| D4 | Si D3 confirma R1: hacer robusto el borde `eventTime < LaunchRealTime` (`ShotController.cs:250`) frente al ida y vuelta del offset de Input System, o normalizar el tiempo en el adaptador (`TouchInputAdapter.cs:66`). | Elimina R1. | Alto: toca el reloj y el contrato de contacto, zona de Codex (AGENTS §4), y obliga a correr AutoQA (§3). Solo con un encargo propio. No toca R2 ni R3. |

Nota de frecuencia: en los 26 XML revisados, el fixture `ZBoastPreviewTests` falló en dos corridas distintas: el gate de `1e1c7f7` y `4de35fe` del 30 nov. Algunos XML son copias en evidencia de otro XML (por ejemplo, el del gate), así que hay menos de 26 corridas distintas. Es una muestra chica y no da una tasa confiable; solo indica que el fallo es raro y que no es nuevo.

## Recomendación para SC-Lead

1. **No cambiar el código del PR 1 por este fallo** (D2 descartado). Según la evidencia, no lo causa la rama.
2. **Decidir de forma explícita** si se autoriza una corrida oficial nueva y completa de PlayMode sobre `1e1c7f7` (D1), dejando en la PR este diagnóstico y el registro del fallo. Sin esa decisión, el gate sigue detenido. Siguen pendientes, como dice la `NOTE.md` del gate, check-release, AutoQA mvp y AutoQA mvp `--suite volley`. Esto no es una fusión ni la acepta.
3. **Abrir un ticket aparte para el fallo intermitente**, con D3 primero y D4 solo si D3 confirma R1. Dueño sugerido: Codex, porque D4 toca reloj y contacto. Afecta a `main` y a cualquier rama que corra este fixture.
