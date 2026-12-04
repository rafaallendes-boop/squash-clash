# «Entrena tu golpe», PR 2: entrada en el menú y pantalla de tanda (adenda)

2 dic 2026. Base `main` `8673d65` (#135, PR 1 del modo). Adenda de `docs/superpowers/specs/2026-12-01-entrena-tu-golpe.md` (aprobada por SC-Lead el 1 dic 10:14, §11): detalla el PR 2 de su §10 y **no la cambia**. Plan de Rafael, 1 dic 22:37: «Entrena tu golpe PR2 con Codex: UI y entrada desde el menú, para jugar tandas de drive y volea». Solo spec: sin código, sin Unity, sin PR.

**Estado: propuesta.** Hay una pregunta que **bloquea** la implementación: **Q1** (§8). El PR 1 dejó un test que exige que la entrada no exista.

Citas `archivo:línea` sobre `8673d65`. Rutas cortas bajo `Assets/SquashClash/Runtime/`: `FirstRunFlow.cs` (`Menu/`), `ShotDrillMode.cs`, `PracticeMode.cs`, `ShotController.cs` y `GesturePreview.cs` (`Shot/`), `AppBootstrap.cs`, `ResumeOverlay.cs`, `SafeAreaLayout.cs` y `PlaceholderPlayers.cs` (`App/`), `RallyHud.cs` y `RallyDirector.cs` (`Rally/`), `MusicPlayer.cs` (`Audio/`), `Hud.uss` (`Resources/Visual/`). `ShotDrills.cs` está en `Assets/SquashClash/Core/Shot/`. Los tests citados están en `Assets/SquashClash/Tests/PlayMode/`.

## 1. Contexto

### 1.1 Qué dejó el PR 1 en `main`

- **Catálogo** (`ShotDrills.cs:30-34`): `drive` «Drive», 12 pelotas; `volley` «Volea», 8 pelotas. Es P1 (A). `ShotDrill` expone `Id`, `Name` y `Launches`.
- **`ShotDrillMode`**, creado en `AppBootstrap.cs:294` (antes que `FirstRunFlow`, `:303`) y accesible en `app.ShotDrill` (`:60`). API pública:

| Miembro | Qué hace | Cita |
|---|---|---|
| `bool Begin(ShotDrill)` | `false` sin efectos si ya hay tanda activa o rally, si `practice.enabled` está apagado o si el backend no es P2. Si acepta, cierra la tanda anterior con `Stop()`, pone `practice.launch` y lanza. **No toca `Clock.Paused`.** | `:43-68` |
| `void Stop()` | Con tanda activa la corta (`stopped`) y restaura `practice.launch`. Con una terminada, deja `Current` en `null` y reenciende `PracticeMode`. Sin tanda no hace nada. | `:70-80` |
| `ShotDrillRun Current` | Tanda en curso o recién **terminada**; `null` si se cortó o se cerró. | `:24` |
| `bool Active` | `Current` no es `null` y no terminó. | `:25` |
| `string EndReason` | `""`, `finished`, `stopped`, `rally`, `foreign-launch`. No se limpia con `Stop()`; solo con `Begin`. | `:26`, `:56`, `:113`, `:125-131` |

- Al terminar, el modo **apaga `PracticeMode`** y restaura `practice.launch` (`:113-116`). Solo `Stop()` o el siguiente `Begin` lo reencienden. Por eso la pantalla **debe** llamar a `Stop()` al salir de una tanda terminada.

### 1.2 Cómo está armado el menú hoy

- `FirstRunFlow` construye las capas en código y las muestra por `Screen` (`FirstRunScreen {None,Menu,Tutorial,Credits,Records}`, `:10`). Todo pasa por `Refresh()` (`:510-526`), que solo toca la UI si cambia una clave entera (`:515`).
- Orden de los controles (`:103-122`): «Nivel del rival», tres niveles, «Jugar», fila de enlaces («¿Cómo se juega?», «Récords», «Créditos»), fila de interruptores, «Práctica (dev)» (solo dev, `:121` y `:524`).
- Modelo a copiar para una pantalla secundaria: «Récords» (`BuildRecords :146-159`, `OpenRecords/CloseRecords :177-186`).
- Cada botón creado con `Add` escribe una línea `menu` en las métricas (`:198-201`), con la pantalla que da `MetricsScreen` (`:396`).
- «Práctica (dev)» es `ClosePractice()` (`:504-508`). «Jugar» despausa **antes** de arrancar y, si falla, vuelve al menú (`StartMatch :495-502`).

### 1.3 Hechos del código que condicionan el diseño

1. **`Screen` debe quedar en `None` durante la tanda.** Con otra pantalla, `HoldSystemPause()` devuelve `true` (`FirstRunFlow.cs:469`) y una llamada o el botón de inicio **no pausarían** la pelota (`AppBootstrap.cs:343-347`); además sonaría la música del menú (`MusicPlayer.cs:55`). Con `None` y sin rally, el sistema pone «Toca para continuar» (`ResumeOverlay.cs:28-34`), que es la suspensión de P5.
2. **En prod, hoy, la cancha de práctica no tiene salida:** «Pausa» solo se ve en rally (`RallyHud.cs:550-551`) y «Rally»/«Partido» son dev (`:554`, `:556`). La tanda necesita su propio botón.
3. **La franja inferior es del gesto** (apuntar en el frontis y tirar hacia abajo). `GesturePreview.OverUi` (`:64-72`) ya filtra los toques que empiezan sobre un `Button`.
4. **`Finished` llega al resolverse el último golpe** (`ShotDrillMode.cs:105-116`), con la pelota todavía en vuelo si hubo contacto. Mostrar algo en ese instante taparía el último golpe. `PracticeMode` ya está apagado, así que su observación (`PracticeMode.cs:61-67`) no corre.
5. **La clave de `Refresh` reserva 3 bits a `Screen`** (dev es el bit 8, `FirstRunFlow.cs:515`): caben valores hasta 7. Dos pantallas nuevas (5 y 6) entran; otras no sin ampliar la clave.
6. **`SafeAreaLayout` admite 8 capas** (`:15`) e ignora las demás sin avisar (`:40`). Hoy usa 6 (`FirstRunFlow.cs:82`, cinco; `RallyHud.cs:127`, una). Dos capas nuevas lo llenan.
7. **El botón del menú tiene techo de tamaño:** `ZUiLookTests.cs:163-171` exige que «Jugar» (76 de alto) tenga al menos 1,4 veces el área de cualquier otro botón. A igual ancho, la entrada puede medir hasta 54.
8. **La volea de práctica es v1** (P7 (i)): se elige por el momento de la suelta. Ningún texto de la tanda puede decir que se toca durante el anillo ámbar.
9. **Conflicto con un test existente:** `ZShotDrillModeTests.cs:299-308` (`Guard_ProdMenuKeepsPracticeHiddenAndHasNoDrillEntry`) exige que ningún botón de `menu-layer` diga «Entrena tu golpe» (`:307`). Era el criterio (g) del PR 1; el PR 2 hace lo contrario por alcance. Ver **Q1**.

## 2. Alcance y fuera de alcance

**En el PR 2:** entrada «Entrena tu golpe» en el menú, en dev y prod; pantalla para elegir tanda, empezar y volver; barra de tanda con el nombre y «Salir»; tarjeta mínima al terminar; estado de tanda cortada; tests nuevos de PlayMode.

**Fuera:** contador de pelota, resumen con totales y métrica de tanda (**PR 3**); récords (**PR 4**); recepción del saque (**PR 5**); reemplazar «Práctica (dev)»; recordar la última tanda entre sesiones; pausa propia o reinicio a mitad de tanda; cualquier cambio en la palabra por golpe (P6 (i)).

**Prohibido** (regla del modo y del encargo): timing, gesto, contrato de contacto, reloj, N2, `RallyParams`, presets, `DefaultPreset.json`, `ParamCatalog`, SimulationKey, hashes de AGENTS §5, recetas, `ShotDrills.cs`, `ShotDrillMode.cs`, `PracticeMode.cs`, `ShotController.cs`, `ShotNoteView.cs`, `RallyDirector.cs`, `SafeAreaLayout.cs`, `scripts/*.sh`, `scripts/device.env` y tests existentes (salvo lo que se decida en Q1). Si hiciera falta tocar alguno, se para y se pregunta.

**Archivos que toca la implementación:** `FirstRunFlow.cs`, `Hud.uss`, y nuevos `ZShotDrillMenuTests.cs` y `ZShotDrillMenuLayoutTests.cs` (+ `.meta`), más la evidencia RED (§6). `ZShotDrillModeTests.cs:299-308` solo si se aprueba Q1.

## 3. Diseño

### 3.1 Entrada en el menú

Botón `menu-drill`, «Entrena tu golpe», en **fila propia a todo el ancho, justo debajo de «Jugar»** y encima de los enlaces. Estilo de enlace (placa tenue, no rojo): alto 48, margen inferior 10, tipografía 15. Visible igual en dev y prod; habilitado con la misma condición que «Jugar» (`rally.CanStart`, `FirstRunFlow.cs:525`). No pasa por el tutorial ni marca `TutorialSeen` (Q3).

Suma 58 unidades de alto. **Estimado con `Hud.uss`, sin medir:** en el SE (765 de alto de panel) el menú dev ocupa unas 604 de 720 útiles, o sea quedarían unas 58 libres; en prod con márgenes simulados (`ZDeviceLayoutTests.cs:79-87`), unas 25. Es justo: lo deciden los tests de ajuste existentes. Si no cabe, se permite recortar **solo márgenes y rellenos** del menú; nunca altos por debajo de 44, tamaños de letra ni tests. Si aun así no cabe, se para y se avisa.

### 3.2 Pantallas y estados

| Estado | `Screen` | Reloj | Qué ve el jugador |
|---|---|---|---|
| **Elegir** | `Drills` (nuevo, 5) | pausado | capa `drills-layer` |
| **En tanda** | `None` | corre | cancha + barra `drill-bar` en el encabezado |
| **Cerrando** | `None` | corre | lo mismo: el último golpe termina de verse |
| **Terminada** | `DrillEnd` (nuevo, 6) | pausado | capa `drill-end-layer` |
| **Cortada** (`foreign-launch`) | `None` | corre | barra con «Tanda cortada» y «Salir» |
| **Cortada** (`rally`) | `None` | corre | desaparece la barra; manda el HUD del rally |

Los valores del enum se agregan al final; los existentes no cambian.

**Elegir** (`drills-layer`, misma pared que «Récords»):
- Título `drills-title`: «Entrena tu golpe». Texto: «Elige una tanda.»
- Un botón por tanda de `ShotDrills.All`, en ese orden: `drills-item-drive` «Drive», `drills-item-volley` «Volea», en un control segmentado como el nivel (`sc-level`, seleccionado en tinta con borde amarillo). Al abrir queda marcada la primera.
- Detalle `drills-detail` de la marcada. El número sale de `Launches.Count`, no de un literal:
  - Drive: «12 pelotas: desde la T, desde el fondo y adelante.»
  - Volea: «8 pelotas altas. Pégales antes del bote.»
- `drills-start` «Empezar» (único botón rojo) y `drills-back` «Volver».
- `drills-error`, oculto salvo fallo: «No se pudo empezar la tanda. Vuelve al menú e inténtalo otra vez.»
- **Empezar:** como `StartMatch`: `Screen=None`, reloj en marcha, `Begin(tanda)`. Si devuelve `false`: reloj en pausa, `Screen=Drills` y se ve `drills-error`.

**En tanda.** `drill-bar` es una fila dentro de `boot-header`, después de `rally-hud`: etiqueta `drill-bar-name` con el nombre («Drive») y botón `drill-exit` «Salir», de al menos 44 unidades de panel de alto y ancho. Arriba, fuera de la zona del gesto y por encima del frontis proyectado. Fuera de una sesión de tanda está en `display: none` y no ocupa lugar. La palabra por golpe sigue siendo la de `ShotNoteView`. **Sin contador** (PR 3).
- **Salir** (sin confirmación, Q5): `Stop()` y luego `OpenMenu()`. `OpenMenu()` llama siempre a `Stop()`, que sin tanda no hace nada, para que ningún camino al menú deje una tanda viva o `PracticeMode` apagado.

**Cerrando → Terminada.** Con `Current.Finished` y sin rally, se espera a que el último golpe acabe con la **misma regla de práctica**: pelota detenida, o golpe aplicado y observado `practice.observeMaxSeconds` (`PracticeMode.cs:65`). Después, `practice.repeatSeconds` más, el mismo ritmo que entre pelotas, para que se lea la última palabra. Ese tiempo no corre en pausa ni sin foco (como `PracticeMode.cs:69`). No hay parámetros nuevos.

**Terminada** (`drill-end-layer`, con `drill-end-card`): es lo que ve el jugador mientras no exista el resumen del PR 3.
- `drill-end-kicker` «TANDA TERMINADA», `drill-end-title` «Drive», `drill-end-text` «12 pelotas jugadas.» **Ningún total por veredicto.**
- `drill-end-repeat` «Repetir» (rojo; la misma tanda, igual que Empezar, con el mismo manejo de fallo), `drill-end-choose` «Elegir otra tanda» (`Stop()` y `Drills`), `drill-end-menu` «Volver al menú» (`Stop()` y `OpenMenu()`).
- El PR 3 agrega los totales dentro de esta tarjeta; no crea otra capa (§1.3.6).

**Cortada.** Por partido o rally (solo dev): termina la sesión de tanda; al salir del rally, la práctica sigue como hoy (`RallyDirector.cs:163-168`). Por lanzamiento ajeno (solo dev, desde el panel): no se interrumpe al DEV con una tarjeta; la barra dice «Tanda cortada» y «Salir» sigue ahí. Salir a medias no muestra nada: vuelve al menú.

**Interrupción del sistema.** En tanda o cerrando: «Toca para continuar»; al tocar, sigue la misma pelota y la misma cuenta. En Elegir o Terminada: ninguna capa extra.

### 3.3 Código

Todo en `FirstRunFlow` (sin clase nueva): `OpenDrills()`, `CloseDrills()`, `SelectDrill(int)`, `StartDrill()`, `LeaveDrill()` y `TickDrillEnd(double realSeconds)`, que `Update()` llama con `Time.unscaledDeltaTime` y los tests a mano. Guarda en caché `app.ShotDrill` en `Initialize` y tolera que sea `null`. Los bits nuevos de la clave de `Refresh` empiezan en 64. `MetricsScreen` devuelve `drills`, `drill` (en tanda) y `drill-end`. Sin sesión de tanda, nada del código nuevo escribe tuning, lanza, pausa ni cambia UI.

## 4. Criterios de aceptación

Salvo indicación, PlayMode en `ZShotDrillMenuTests` (sobre `ZFirstRunFixture`); «layout» es `ZShotDrillMenuLayoutTests` (sobre `ZDeviceFixture`, cuatro teléfonos). Los textos se comparan literales.

- **(a) Entrada.** Con `DevTools` en `true` y en `false`: `menu-drill` se ve una sola vez, dice «Entrena tu golpe» y al tocarlo `Screen=Drills`, con reloj pausado, sin rally, sin tanda activa y con `LaunchId` y `practice.launch` iguales. Con `rally.CanStart` en `false` está deshabilitado. Con tutorial no visto, abre igual y `TutorialSeen` sigue en `false`. *Test:* `Entry_OpensTheChooser_InDevAndProd`, `Entry_FollowsCanStart`.
- **(b) Elegir.** Los botones son exactamente los de `ShotDrills.All`, en orden y con su `Name`; la primera queda marcada; al marcar otra cambian la marca y el detalle; el número del detalle es `Launches.Count`. «Volver» vuelve al menú. Nada de esto lanza ni escribe tuning. *Test:* `Chooser_ListsTheCatalog_AndVolverComesBack`.
- **(c) Empezar.** Para cada tanda: `ShotDrill.Active`, `Current.Drill` es esa tanda, `Screen=None`, reloj en marcha, un solo lanzamiento nuevo, con la primera receta; se ven `drill-bar`, el nombre y «Salir»; ninguna capa del menú está visible. *Test:* `Empezar_RunsTheChosenDrill` (dos casos).
- **(d) No se pudo empezar.** Con `practice.enabled` apagado después de abrir la pantalla, «Empezar» no lanza, deja `Screen=Drills`, reloj pausado y `drills-error` visible; al volver a encenderlo, «Empezar» funciona y el error se oculta. *Test:* `Empezar_RejectedStaysOnTheChooser`.
- **(e) Salir.** A mitad de cada tanda, tras al menos una pelota contada: `EndReason="stopped"`, `Current` es `null`, `practice.launch` vuelve al valor previo, `PracticeMode.enabled` es `true`, `Screen=Menu`, reloj pausado; avanzando más de `observeMaxSeconds + repeatSeconds`, `LaunchId` no cambia. Después, «Jugar» inicia un partido; y en otro caso, «Práctica (dev)» relanza con la receta previa. `OpenMenu()` directo a mitad de tanda deja el mismo estado. *Test:* `Salir_StopsAndReturnsToTheMenu`, `OpenMenu_NeverLeavesADrillAlive`, `AfterSalir_JugarAndDevPracticeWork`.
- **(f) Terminada.** Jugando la tanda completa: con el último golpe aplicado y la pelota en vuelo, la tarjeta **no** está; aparece solo tras la regla de §3.2 (se afirma antes y después del umbral, y que no avanza en pausa); lo mismo si la última pelota cierra sin golpe. Entonces `Screen=DrillEnd`, reloj pausado, textos de §3.2, sin totales, y `LaunchId` no cambia. «Repetir» empieza la misma tanda desde cero; «Elegir otra tanda» y «Volver al menú» dejan `Current` en `null` y `PracticeMode.enabled` en `true`. *Test:* `End_WaitsForTheLastStroke`, `End_WithoutASwing`, `End_Buttons`.
- **(g) Cortada.** `rally.StartMatch()` a mitad de tanda, y también en Cerrando: barra oculta, nunca aparece `drill-end-layer`, y al salir del partido la práctica relanza como hoy. Lanzamiento ajeno: «Tanda cortada» y «Salir» visibles, reloj en marcha, sin tarjeta; «Salir» vuelve al menú. *Test:* `Rally_TakesOver`, `ForeignLaunch_ShowsTheCut`.
- **(h) Interrupción.** En tanda y en Cerrando (pausa, pérdida de foco y ambas): `ResumeOverlay` visible, reloj pausado, y al continuar `LaunchId`, paso y `Played` son los de antes. En Elegir y en Terminada: sin overlay y la pantalla sigue. *Test:* `Interruption_SuspendsTheDrill`, `Interruption_OnDrillScreensAddsNoLayer`.
- **(i) El toque en «Salir» no es un gesto.** `input.UiBlocker` es `true` en el centro de `drill-exit` y `false` en un punto de apuntado del frontis, en tanda. *Test:* `Salir_IsNotAStroke` (patrón de `ZSeguirThumbTests.cs:78-79`).
- **(j) Inerte y sin basura.** 2000 `Refresh()` sin asignar memoria en Elegir, En tanda y Terminada. Sin abrir la pantalla, el arranque por lotes y «Práctica (dev)» siguen igual. *Test:* `Refresh_AllocatesNothing_OnDrillScreens`; guardas existentes `ZFirstRunMenuTests.cs:73-82`, `:136-143` y `:145-157`, y `ZShotDrillModeTests.cs:285`.
- **(k) Layout y lectura.** En los cuatro teléfonos, dev y prod: `AssertFits` de `menu-layer` con la entrada, `drills-layer` (cada tanda marcada, con y sin error), `drill-end-layer` y `boot-header` en tanda y cortada; botones nuevos de al menos 44 **unidades de panel** en los dos sentidos, la regla del resto del menú y de «Pausa» (`ZFirstRunMenuTests.cs:206-216`; en el SE, 44 pt físicos serían unas 50 unidades, regla que hoy solo cumple «Seguir»); el encabezado en tanda queda sobre el frontis proyectado (como `ZRallyHudTests.cs:183`). Contraste con la regla de `ZUiLookTests.cs:213-225`. *Test:* layout `Menu_…`, `Chooser_…`, `DrillBar_…`, `End_…`; guardas existentes `ZDeviceLayoutTests.cs:79-96`, `ZUiLookTests.cs:148-171` y `ZFirstRunMenuTests.cs:158-205`.
- **(l) Textos.** Los textos nuevos son exactamente los de §3, en español neutro con «tú»; el de «Volea» no nombra el anillo ni un toque (§1.3.8). *Test:* los literales de (a)–(g).
- **(m) Nada más cambia.** El diff solo toca los archivos de §2; hashes de AGENTS §5 sin cambio; tests existentes en verde sin editar, salvo Q1; puertas de §6. *Cobertura:* EditMode existente (hashes, `ShotDrillTests`), revisión del diff y las cuatro puertas.

### Cómo se demuestra el RED

1. **Primer commit:** los dos archivos de test y un esqueleto que compila en `FirstRunFlow`: los valores `Drills` y `DrillEnd` y los métodos de §3.3 vacíos. Nada construye UI.
2. `./scripts/test.sh playmode ShotDrillMenu` tiene que fallar **por aserción** (por ejemplo, «missing element menu-drill», que `Find` convierte en aserción), con 0 errores CS y más de cero tests. Una `NullReferenceException` no es un RED válido.
3. **(a)–(h), (k) y (l)** dan RED por elementos ausentes. **(i):** además, la aserción falla antes porque `drill-exit` no existe. **(j)**, la parte de guardas, y **(m)** pasan desde el inicio y se declaran **guarda**; la parte nueva de (j) afirma primero que la pantalla está abierta, y eso es lo que falla.
4. **EditMode no tiene RED:** el PR 2 no agrega lógica en Core ni tests de EditMode. Se declara así.
5. Si se aprueba Q1 (i), la aserción cambiada entra en el mismo commit RED y también tiene que fallar; se corre aparte con `./scripts/test.sh playmode Guard_ProdMenu`.
6. Solo entonces se implementa.

**Trampa para el que implementa:** `Drive` del fixture no avanza `PracticeMode`, y apagar ese componente cambia lo que se prueba (`ShotDrillMode.cs:114` lee `practice.enabled`). Hay que llamar a `practice.Tick` a mano, como `ZShotDrillModeTests.cs:380-405`, y no ceder cuadros (`yield`) a mitad de una cuenta de lanzamientos.

## 5. Qué se prueba sin iPhone y qué lo necesita

**Sin iPhone:** (a)–(m), con las puertas de §6 en el Mac del PO.

**Con iPhone**, en ventana coordinada (AGENTS §8; el perfil vence el **3 dic 15:57** de Chile). Es observación de producto, no puerta. Checklist para Rafael (unos 5 minutos):

1. En el menú, «Entrena tu golpe» se ve bajo «Jugar», se lee bien y no aprieta al resto.
2. Juega una «Drive» completa: ¿se siente bien el ritmo entre pelotas? ¿se ve entero el último golpe antes de «TANDA TERMINADA»?
3. Juega una «Volea»: ¿se entiende que es antes del bote? ¿se siente distinta a la del partido? (P7)
4. Toca «Salir» a mitad: vuelve al menú. Luego «Jugar» empieza un partido normal.
5. Al apuntar y tirar hacia abajo, ¿tocaste «Salir» sin querer alguna vez?
6. Sal a la pantalla de inicio a mitad de tanda y vuelve: «Toca para continuar» y sigue la misma tanda.
7. El rival se dibuja quieto en la cancha, como en práctica (`PlaceholderPlayers.cs:30`): ¿molesta?

## 6. Puertas

| Puerta | Qué tiene que dar |
|---|---|
| `./scripts/test.sh editmode` | todo en verde (guarda: hashes y `ShotDrillTests`) |
| `./scripts/test.sh playmode` | todo en verde en el Mac del PO, existentes incluidos |
| `./scripts/check-release.sh` | OK, dev y prod |
| `./scripts/autoqa.sh mvp` | PASS 18/0/0/0 + canario, nivel 1 (regla fija del modo; el PR 2 no toca timing, gesto ni contrato) |

Cada puerta oficial corre una vez sobre el head final. Si falla un test existente, se registra y se para (AGENTS §2). Antecedente: `ZBoastPreviewTests.TheView_OnlyReads` es intermitente (`docs/reviews/2026-12-01-entrena-playmode-956-957.md`); no autoriza a reintentar.

**Evidencia RED versionada**, en `docs/validation/evidence/2026-12-02-entrena-tu-golpe-pr2/red/`: solo `README.md` (comando, HEAD, SHA del árbol, total, pasados, fallidos, omitidos, errores CS y qué son guardas) y `playmode-results.xml`. **Nunca `.log`, en ningún commit de la rama**: en #135 quedaron en la historia y obligaron a un squash de excepción. Se comprueba antes de abrir la PR: `git log --name-only origin/main..HEAD -- '*.log'` no devuelve nada.

## 7. Reglas de AGENTS.md que aplican

- **§2:** una rama y una PR, commits pequeños; si implementa Codex, revisa Claude Opus y la revisión es independiente (si implementa Claude, Sonnet, y se declara que no lo es); ante un defecto, registrar y parar; fusión con head exacto, merge commit y `--match-head-commit` (el squash de #135 fue excepción).
- **§3:** no tocar spec, escenarios, umbrales ni criterios para pasar; una sola autoridad de la pelota; TDD con RED por aserción; no declarar éxito con cero tests, XML viejo o errores CS; PlayMode oficial en el Mac; AutoQA; un solo Unity; perfiles dev y prod con `extraScriptingDefines`; código y commits en inglés, documentación en español; sin abstracciones de más; no versionar `scripts/device.env`, logs ni builds; P0-calib-1 no se promueve.
- **§4:** no se toca timing, contrato, reloj, física P2, solver, `DefaultPreset.json` ni SimulationKey.
- **§5:** defaults `207da8f2c636`, SimulationKey `166a96e319c7`, `RallyParams` `249979628e7c` y anclas de AutoQA sin cambios, declarados en el informe.
- **§7:** nada exclusivo del PO. **§8:** sin ventana coordinada no hay build ni instalación.

## 8. Preguntas para SC-Lead

**Q1 (bloquea). El test `Guard_ProdMenuKeepsPracticeHiddenAndHasNoDrillEntry` prohíbe la entrada** (`ZShotDrillModeTests.cs:299-308`). La spec aprobada (§2) prohíbe editar tests existentes y a la vez pide la entrada en prod (§4, PR 2).
- (i) Excepción acotada: cambiar solo la aserción `:307` para exigir que «Entrena tu golpe» aparezca **una vez**, y renombrar el test; la de «Práctica (dev)» oculta (`:306`) queda igual.
- (ii) Borrar el test y cubrirlo con (a).
- (iii) Poner la entrada fuera de `menu-layer` o sin ese texto para que el test pase.
- *Recomendación:* **(i)**; conserva la guarda de prod y cambia solo lo que el alcance invierte. (iii) sería esquivar el oráculo.

**Q2. ¿Quién implementa la UI?** AGENTS §2 dice que el front lo hace Claude con `/frontend-design`, y la spec §10 lo repite; el plan de Rafael del 1 dic 22:37 dice «con Codex».
- (i) Codex, como excepción del plan. (ii) Claude Sonnet, con revisión cruzada de Codex.
- *Recomendación:* **(i)**; es lo último que dijo Rafael, y la revisión de Opus queda independiente. Conviene dejarlo registrado.

**Q3. Jugador que no vio el tutorial.**
- (i) La tanda abre directo. (ii) Pasa antes por el tutorial, como «Jugar».
- *Recomendación:* **(i)**; «¿Cómo se juega?» está al lado y el primer «Jugar» lo muestra igual.

**Q4. ¿Marcar y «Empezar», o empezar con un toque en la tanda?**
- (i) Marcar y «Empezar». (ii) Un toque.
- *Recomendación:* **(i)**; deja leer de qué es la tanda, evita arranques por error y sigue el patrón de un botón rojo por pantalla.

**Q5. «Salir» a mitad.**
- (i) Sale al menú de inmediato. (ii) Pide confirmar. (iii) Abre una tarjeta de pausa con «Continuar» y «Salir».
- *Recomendación:* **(i)**; en el PR 2 no se guarda nada y el botón está lejos del gesto. Si el punto 5 de la checklist da toques sin querer, se revisa.

**Q6. Al terminar, sin resumen todavía.**
- (i) Tarjeta mínima con «Repetir», «Elegir otra tanda» y «Volver al menú». (ii) Volver directo a Elegir. (iii) Volver al menú.
- *Recomendación:* **(i)**; marca el final y es la tarjeta que el PR 3 completa.

**Q7. Nombres y textos** (P1 los dejó para el PR 2).
- (i) «Drive» y «Volea», con los textos de §3.2. (ii) Otros.
- *Recomendación:* **(i)**; son los términos que el juego ya usa.

**Q8. Líneas `menu` de las métricas.** Cada botón nuevo escribe una línea del tipo `menu` que ya existe, con valores nuevos de `screen` (`drills`, `drill`, `drill-end`). No hay tipo ni campo nuevos, y la métrica de tanda sigue en el PR 3.
- (i) Aceptarlas. (ii) Crear los botones sin métrica.
- *Recomendación:* **(i)**; es el mecanismo de todos los botones (`FirstRunFlow.cs:200`).

**Q9. Lanzamiento ajeno (solo dev).**
- (i) Barra con «Tanda cortada» y «Salir», sin frenar al DEV. (ii) Pausar y mostrar una tarjeta.
- *Recomendación:* **(i)**; nadie queda sin salida y no estorba al panel.

**Q10. Lugar de la entrada.**
- (i) Fila propia bajo «Jugar» (+58 de alto, justo en el SE). (ii) Una pantalla «Más» que agrupe entrada, récords y créditos.
- *Recomendación:* **(i)**; en la fila de enlaces no cabe un cuarto botón, y (ii) movería botones que tienen tests.

## 9. Aprobación

Pendiente de SC-Lead. Esta adenda no acepta la etapa ni autoriza implementación, fusión o instalación.
