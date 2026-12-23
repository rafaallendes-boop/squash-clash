# Reglas de trabajo — Squash Clash

Condensado el 16 dic 2026. Solo lo vigente. El original byte a byte está en [docs/history/AGENTS-archive-2026-12-16.md](docs/history/AGENTS-archive-2026-12-16.md). La versión anterior está en [docs/history/AGENTS-archive-2026-12-11.md](docs/history/AGENTS-archive-2026-12-11.md). Los archivos del 18 y 15 nov y sus SHA-256 figuran en [docs/history/README.md](docs/history/README.md). La correspondencia del 11 dic está en [condense-report-2026-12-11.md](docs/history/condense-report-2026-12-11.md).

## 1. Fuentes de verdad

- Spec v0.3, plan First Ball r2 (`docs/superpowers/plans/2026-10-20-squash-clash-first-ball.md`), propuesta/plan First Shot r2 con adendas D1–D6, decisiones D30–D36, spec de cansancio v2.3 (`docs/superpowers/specs/2026-11-16-fatigue-design.md`). Las specs de cada función están en `docs/superpowers/specs/`.
- Decisiones del PO, vigentes desde el 18 nov: [docs/reviews/2026-11-18-po-approvals.md](docs/reviews/2026-11-18-po-approvals.md). Historial hasta el 18 nov: `docs/reviews/2026-10-25-first-shot-po-approvals.md` (grande: buscar por fecha) y `docs/reviews/2026-10-21-first-ball-po-approvals.md`. Si difieren, manda el registro y se avisa al PO.
- Estado del producto, lo hecho y lo pendiente: [docs/roadmap.md](docs/roadmap.md).
- Informes por entrega en `docs/reviews/`; evidencia en `docs/validation/`.
- Fusiones, padres y horas: `git log --first-parent` y `gh pr view`. AGENTS no repite lo que ya dicen las PR.

## 2. Roles y modo de trabajo

- **PO (Rafa)**: dueño del producto; lo que sigue siendo exclusivo suyo está en §7. (15 y 22 nov)
- **SC-Lead** (bot de Grok): product lead; elige y prioriza el trabajo. **SC-PM** (bot de Grok): orquesta los encargos en Orca. (22 nov)
- **Codex**: implementa, y revisa en solo lectura lo que implementan Claude o sus subagentes (revisión cruzada). (22 nov)
- **Codex para todo el trabajo necesario, mientras la ventana semanal esté bajo el 60 %.** Rafael dijo el 16 dic 2026 a las 10:19 hora de Chile «Códex por el otro lado hasta el 60% démosle el uso para todo lo que sea necesario» y precisó a las 11:54 hora de Chile «El 60% me refiero a la ventana semanal». Esta precisión reemplaza la lectura anterior, que detenía Codex al llegar al 60 % en cualquiera de las dos ventanas (5 h o semanal).
  - Codex puede implementar, redactar specs y revisar con `gpt-6.2-sol` y esfuerzo `high`. Nunca se usa Astra.
  - Antes de cada lanzamiento se consulta `rate_limits` / `used_percent` de las ventanas de 5 h y semanal en el archivo más reciente de `~/.codex/sessions`. El uso de Codex se detiene al llegar al 60 % semanal. La ventana de 5 h solo frena el uso si se agota por completo. Para lanzarlo se requiere además una medición fresca de la ventana de 5 h vigente. Si Codex queda bloqueado por esta regla, las revisiones pendientes pasan a Claude Opus, sujeto a la reserva temporal de Claude. Opus declara la independencia de la revisión según la autoría y la regla de §2.
  - Cuando el mismo modelo implementa y revisa, la revisión se declara **no independiente**.
- **TEMPORAL — Claude solo para emergencias hasta el viernes 18 dic 2026.** Rafael dijo el 16 dic 2026 a las 10:18 hora de Chile: «dejemos esos tokens por si hay una emergencia y los gastamos el viernes». La restricción vence el viernes 18 dic 2026 y se aplica también a las revisiones pendientes por el tope de Codex.
- **Claude**: define la arquitectura y revisa de forma independiente; el front lo hace Claude con `/frontend-design`. Cuando Claude o sus subagentes implementan, la revisión de Claude no es independiente y se declara. (22 nov)
- **Delegación del 10 dic, por la tarde.** Texto literal de Rafael a Claude: «Tu serás un product lead donde puedes derivar tareas y crear Sub agentes de desarrollo para realizarlos. Ve la opción si puedes usar orca en el pc y también desplegar a Sub agentes de códex. Puedes tomar decisiones por mí y podemos seguir avanzando.» Claude (Opus) coordina como product lead, decide por Rafael dentro de ese encargo y lanza agentes de Codex en Orca según la regla de Codex de esta sección. Cada decisión corresponde a Claude y se registra como **DELEGADA a Claude**. Siguen vigentes §3, §4 y la lista de lo exclusivo del PO de §7, salvo lo que Rafael delegó expresamente.
- **Modelos y límite de créditos (22 nov).** Texto literal del PO: «Otras reglas, cuando Claude le toca implementar código lo hace con modelo sonnet. Por otro lado, si se acaban los créditos de 5 horas. Nos detenemos hasta que vuelvan.» Efecto: (1) cuando Claude implementa código, usa un modelo Sonnet; la arquitectura y la revisión siguen con Opus (precisión de SC-PM en el encargo). (2) Si se agota el límite de créditos de 5 horas de cualquier agente, se detiene todo hasta que se renueve: no se cambia de modelo ni se fuerza nada, y el trabajo queda registrado tal como esté.
- **Autonomía (22 nov).** Texto literal del PO: «Agregar que el PM cuando vaya a orca, hagan los merge y demás. No sea necesario solicitar mi permiso para aprobar en el terminal. Puede ir trabajando con autonomía. Cuando vaya viendo avance podríamos ir haciendo las build mi celular.» Con revisión aprobada y puertas en verde (EditMode, PlayMode, AutoQA si aplica según §3 y check-release) sobre el head exacto integrado con `main`, se fusiona a `main` sin pedir un «sí» cada vez, respetando las reglas de fusión de abajo.
- La autoría y la revisión se declaran siempre. Registro de decisiones: un sí literal de Rafael se cita como tal. Una decisión de SC-Lead o de Claude bajo una delegación se registra como **DELEGADA a** quien la tomó, y nunca se presenta como un sí de Rafael.
- Informes de una página; citas literales del PO solo si cambian una regla o autorización. (15 nov)
- Un incremento = una rama/worktree y una PR; commits pequeños. (I2)
- Al fusionar: head local/remoto exacto, árboles limpios, merge commit con segundo padre = head aprobado, `--match-head-commit`; retirar worktrees sin `--force` preservando ignorados. La fusión no acepta la etapa. (#17, #46/#47)
- Al retirar un worktree, los ignorados se copian a `Logs/archive-<nombre>-<fecha>` del clon principal y se coteja que el inventario sea idéntico. `Library/` y `Builds/` son caché regenerable y no se archivan.
- Ante un defecto o sorpresa: registrar y detenerse, sin corregir ni reintentar para obtener Pass. (12–13 nov) Una repetición única solo se hace con autorización expresa (de Rafael, o de quien tenga la delegación del día) y se registra como tal.
- **Regla permanente de Rafael (PO), 16 dic 2026, 11:19 hora de Chile.** Cita literal «desde ahora, cuando falle solo ZBoastPreviewTests, se permite una repetición única registrada sin preguntarme». Como excepción a la regla anterior, si en una puerta falla solo `ZBoastPreviewTests`, se permite una repetición única, registrada como tal, sin preguntar a Rafael. Si falla cualquier otro test, solo o junto con `ZBoastPreviewTests`, o si `ZBoastPreviewTests` falla en la corrida original y en la repetición, se para y se pregunta a Rafael. Si la repetición pasa, se registran ambos resultados y la corrida original sigue constando como fallida.

## 3. Reglas inamovibles

- No modificar spec, escenarios, umbrales ni criterios para hacer pasar resultados.
- Una sola autoridad del estado de la pelota; juego y predicción aislados; configuración efectiva por lanzamiento; `DefaultPreset.json` única fuente de defaults.
- P2-Analytic backend por defecto; P1 respaldo configurable. (23 oct)
- AX-1: coordenadas y cámara conservadas; LeftWall x=6,40 normal −X, RightWall x=0 normal +X.
- TDD con `scripts/test.sh editmode|playmode [filtro]`: RED válido por aserción, guardado antes de implementar (1 dic), luego GREEN. No declarar éxito con cero tests, XML viejo ni errores CS. `NotEvaluated`/cancelado/incompleto nunca es aprobado. Experimentos separados de la regresión.
- Gate oficial de PlayMode: el Mac del PO. En Linux, fallas de `GesturePreviewTests`, `ReticleVisibilityTests` o `ShotRollbackTests` son de entorno si el Mac da el recuento completo. (10 nov)
- CI en GitHub Actions (`.github/workflows/unity-tests.yml`, #280): solo EditMode; PlayMode no cabe sin GPU y sigue en el Mac. Ahí `PresetStoreTests.ReadOnlyDirectory_ReturnsErrorsAndKeepsSavedFiles` falla por entorno, porque el contenedor de GameCI corre como root; no se toca la prueba y en el Mac debe pasar. **DELEGADA a Claude** (22 dic), pendiente de revisión de Rafa.
- AutoQA (`scripts/autoqa.sh mvp`, PASS/0/nivel 1) obligatorio si el cambio toca timing, gesto o contrato. (10 nov)
- En el Mac del PO se pueden correr `scripts/test.sh`, `scripts/check-release.sh` y AutoQA sin pedir permiso; copiar `scripts/device.env` sin cambios a un worktree nuevo no exige otro «sí». (10 y 22 nov)
- **Dos carriles de Unity como máximo** (Rafael, 22 dic 2026, 13:53 hora de Chile, literal: «Perfecto, armalo y fusionalo. Para que empiece ya con las siguientes mejroas», en respuesta a la propuesta de estos cinco puntos). Reemplaza la regla anterior de un solo Unity a la vez.
  - El carril 1 es el lock compartido con los agentes de Orca, el directorio `/Users/rafaallendes/sc-unity.lock`: se toma con `until mkdir … 2>/dev/null; do sleep 20; done` y se suelta con `rmdir`. El carril 2 es un segundo lock propio de una iniciativa, con el mismo mecanismo. Una sesión nunca toma los dos. En esperas con `pgrep` usar `[U]nity.app/...`. Tomar un lock antes de abrir Unity en cualquiera de los worktrees `~/orca/workspaces/squash-clash/*`.
  - Mientras se trabaja, solo se corren las pruebas filtradas de lo tocado.
  - Las suites completas de EditMode y PlayMode se corren una vez por PR, sobre el head final, antes de pedir la fusión.
  - Varias PR pueden validarse juntas con una sola suite completa en una rama de integración.
  - Al crear un worktree, se copia la carpeta `Library/` de uno ya importado.
- Perfiles: dev con `SQUASH_DEV`, prod sin define, ambos Release no Development; defines con `extraScriptingDefines` sin mutar los persistentes.
- Código, identificadores y commits en inglés; documentación en español; fuentes oficiales para decisiones técnicas externas; sin frameworks ni abstracciones fuera de la necesidad inmediata.
- No versionar `scripts/device.env`, credenciales, identificadores del iPhone, logs, cachés ni builds; no exportar claves privadas.
- Remoto **público**, intencional (PO, 11 nov); no cambiarlo.
- P0-calib-1 no se promueve a defaults; tras cada sesión física se restaura P0 en proceso nuevo y se cotejan byte a byte P0-calib-1, Po-1 y last-active con el respaldo.
- **Prueba (a) de `ZReplayRecorderTests`** (aislamiento del grabador): tiene una diferencia observada de ≈1,4e-11 ms en `DeltaMs` en corridas filtradas, sin causa demostrada. Decisión del PO del 6 dic: no se toca producción ni el arnés. Si falla en un PlayMode completo, cuenta como fallo: no se declara verde ni se repite para obtener Pass.

## 4. Zonas protegidas

| Zona | Dueño |
|---|---|
| Timing, contrato de contacto y reloj (ClockMap/SimClock) | Codex (15 nov) |
| Física P2, solver, M2-4, `DefaultPreset.json`, SimulationKey | Sin dueño; solo con autorización del PO (11–14 nov); todo cambio de hashes se declara en el informe |

## 5. Hashes vigentes en `main`

- Defaults T3 `207da8f2c636`, 132 claves; P0 efectivo `7a5972dacf1e`; SL5 T3 `d09119d6321b`; V `28e63d17dfbf`; SL5 V `8ec4deffc6c1`; ancla VL1 `24531a50618a`. Vigentes desde #84.
- SimulationKey `166a96e319c7` (41 valores heredados, proyección `0d39e6016bd8`; P0 heredado, proyección `8de3f2ecb217`).
- RallyParams, vigente desde #231 (#188 + #189, rival: globo defensivo profundo y recuperación más atrás, 15 dic): `188e3c238238` con «Saque nuevo» y «Dos paredes» encendidos y `HumanServeEarlyMs` 25; con «Saque nuevo» apagado, `39bfc6642a1d`. Solo con #188 eran `813cdcf6d0f2` / `772af20f5ef7`. Las proyecciones históricas excluyen `Defense*` y `RivalFollow*` y conservan los valores de abajo. Los fija `RivalAiTests.cs`.
- Antes de #231, vigente desde #173 (SP-58 P1b, saque globo, 8 dic): `eca759185bb6` con «Saque nuevo» y «Dos paredes» encendidos y `HumanServeEarlyMs` 25. Con «Saque nuevo» apagado da `43694933a26e`. La proyección sin `HumanServeEarlyMs` da `c52abd67f633`, y la proyección histórica con «Saque nuevo» apagado, `2651908ca0f1`. La proyección sin `HumanServeEarlyMs` ni ningún campo `ServeKind*` sigue en `b2311f168c30`. Los fijan `Assets/SquashClash/Tests/EditMode/Rally/RivalAiTests.cs:61-63`, `ServeReceptionMarginTests.cs:14` y `ServeTests.cs:94-95`.
- Archivo P0-calib-1 SHA-256 `2f1295f201e238d9494bee285dd3f46e5bbb0f98b09ccde90fbd268f0874e4fd`.
- Los hashes reemplazados están en los archivos del [16 dic](docs/history/AGENTS-archive-2026-12-16.md) y del [11 dic](docs/history/AGENTS-archive-2026-12-11.md).

<a id="6-estado-actual-15-dic-2026-tarde"></a>

## 6. Pendientes, aceptaciones acotadas y observaciones abiertas

La correspondencia anterior entre builds y commits está en el [archivo del 16 dic, §6](docs/history/AGENTS-archive-2026-12-16.md#6-estado-actual-15-dic-2026-tarde).

### Pendiente con Rafael

- Falta que Rafael comparta el enlace de «Probadores externos» (§8).
- Ver en el iPhone el rombo de 8 ejes y el Control nuevo (#226).
- Ver en el iPhone el par Derecha/Revés y los perfiles nuevos (#223), y la versión en Ajustes (#221).
- Ver en el iPhone «Practicar volea» (criterios 26–27 de su spec) y «Practicar recepción». Tampoco se han verificado en el teléfono: el récord por tanda de «Entrena tu golpe» (#152), el hueco de ~4 px bajo el título de #145 y el dibujo del paso «Dos paredes» del tutorial (#86).
- Búfer de la repetición a 60 s: Rafael aprobó la propuesta y el tope (#174). Medir en el iPhone necesita el sí a la pregunta 2 y una ventana coordinada con Rafael para esa medición. La implementación requiere otra aprobación, y la medición es condición previa para fusionarla.
- Prueba presencial con 3–5 personas ([RAL-132](https://linear.app/rallyiq/issue/RAL-132/ola0-prueba-presencial-con-3-a-5-personas)).
- Consultas abiertas: con «Saque nuevo» apagado, falta decidir qué hacer con la placa «vs» (#126).
- Decisiones de App Store pendientes del informe de #85: la visibilidad de la versión, los módulos sin uso y el ID de equipo en ProjectSettings y docs. La decisión sobre compartir Documents se registra en §8.
- Globo defensivo del humano (experimento del 27 nov): Claude recomendó no integrarlo y archivarlo. Nada se integra sin el sí del PO.

### Aceptaciones acotadas vigentes

- M1 en Medio con el margen de 25 ms (#106) da 93,80 %, fuera de la banda 80–90. Rafael lo aceptó **solo para la build de prueba** (24 nov). Para builds que no sean de prueba sigue pendiente.
- #166 (cámara lenta de la repetición): Rafael aceptó el 7 dic que b13b se pruebe sobre el tramo retenido y la reflexión en b10–b12. Eso acepta la evidencia y el método de los tests nuevos en `4bd0891`, sin cambiar la spec ni sus criterios. Sigue sin acreditarse la igualdad exacta de golpes sobre el punto entero, y el desfase ancla–giro de +0,033 s y +0,150 s sigue sin causa.
- D4 se acepta sin confirmar para el estilo Completo en #231. Rafael respondió «Si, apruebo ambas» a esa aceptación y al cambio de semilla de los tests de PlayMode que esperan un saque del rival. [Registro del 15 dic](docs/reviews/2026-11-18-po-approvals.md#15-dic-2026--el-rival-nuevo-188--189-entra-en-las-builds-de-las-pruebas-externas).
- **DELEGADA a Claude** en #226: el Estratega queda 1,8 pp bajo la propuesta de §12.7, dentro del ruido (±2 pp).

### Observaciones abiertas

- La prueba de #222 `ZBoastPreviewTests.ABegan_OneUlpBeforeTheLaunch…` falló una vez en `9e99a957`: tras un `Began` con marca `early`, `preview.M24` no era null. La causa de la ULP que demostró #222 no explica toda la intermitencia. Abierta, sin corregir.
- Del juego: G1 A2 C3 43/48 y p95 de cuadro en el iPhone; R3; el rival ante golpes cortos; `pullFullMm` 35; NotEvaluated de S3; H1.
- De las PR, con la lista completa en sus comentarios: [#136](https://github.com/rafaallendes-boop/squash-clash/pull/136#issuecomment-7438039053) (entre otras, 4 clases de runtime sin uso entran al binario iOS, nombres de perfil que chocan con estilos del rival, nombres repetidos que no se rechazan y `PlayerPrefs.Save()`) y [#137](https://github.com/rafaallendes-boop/squash-clash/pull/137#issuecomment-7438045160) (entre otras, efecto casi imperceptible, `ZDevMobilityLiveTests` sigue en la regresión, `measure-player-mobility.sh` sobrescribe `Builds/iOS-dev` y faltan enlaces de evidencia).
- #149: falta ver en el iPhone el contador y el resumen de tanda. Las dos observaciones menores que quedaron (doble clasificación de la volea y descarte silencioso de `BeginDrill`) constan en [su informe](docs/reviews/2026-12-05-entrena-tu-golpe-pr3.md).
- #144 (d): no se fija el cuadro del saludo con raqueta al medir.
- [#207](https://github.com/rafaallendes-boop/squash-clash/pull/207), [#208](https://github.com/rafaallendes-boop/squash-clash/pull/208) y [#209](https://github.com/rafaallendes-boop/squash-clash/pull/209): la altura `48.3px` de `menu-more` es un ajuste frágil y la «Revancha» del panel DEV cambia de texto al cambiar de idioma.
- #184: la clasificación de `NoOrder` con `Opportunity==Volley` sin commit es inconsistente, y `RallyHud` queda acoplado a `FirstRunFlow`.
- #126: los RED originales no se vieron fallar antes de implementar (F2). Además, sigue sin acreditarse que el toque se entregue solo al puntero original, y dos intermitencias históricas siguen sin causa.
- Muchas PR del 24 nov al 1 dic no tienen registro de la revisión cruzada de Codex. La lista está en el archivo del 11 dic.

### Trabajo reservado

- Rafael dejó Game Center ([#193](https://github.com/rafaallendes-boop/squash-clash/pull/193)) fuera por ahora.
- **Rama sin fusionar que se conserva:** `codex/sl56-return-rule`, con su worktree de Codex. No se toca sin pedido.

## 7. Autorizaciones vigentes

- Cansancio: spec v2.3; el ajuste B ya se agotó en `recoverBetween` 0,35→0,25. Cambios en `fatigue.*` o hashes se declaran. (17 nov)
- G1: A2 diferida. Diagnóstico del PO: óptimo local de búsqueda, no el tope lateral. (17–18 nov)
- T3 pure como candidato a pruebas de usuarios; `timing.validLimit` 0 (U1). (16 nov) La prioridad del PO es la primera prueba con usuarios reales.
- **Saque nuevo (22 nov):** el PO aprueba encenderlo por defecto sin recalibrar. Desviación aceptada del Definidor de −5,1 pp en Medio y −5,5 pp en Difícil, y P+V de la devolución del novato de 97,5 % a 89,7 %. Revisar con los primeros usuarios reales de TestFlight. [Registro](docs/reviews/2026-11-18-po-approvals.md#22-nov-2026--saque-nuevo-encendido-por-defecto-ral-177).
- **Precisión de pared en ShotSolver (22 nov, 23:03 Chile, chat de SC-PM):** el PO autoriza igualar la precisión de los límites de pared de `ShotSolver` a la de P2 para RAL-177, dentro de la reserva de §4. [Cita literal y alcance](docs/reviews/2026-11-18-po-approvals.md#22-nov-2026--precisión-del-borde-en-shotsolver-ral-177).
- **Exclusivo del PO (no se hace sin su pedido expreso):** aceptar etapas (First Rally y First Match); cambiar `pullFullMm`; promover P0-calib-1; activar #32; cambiar umbrales o criterios; el pago de Apple y TestFlight; la ficha de App Store; la sesión 2 de 4.5; y la reserva de §4 (física P2, solver, M2-4, `DefaultPreset.json` y SimulationKey solo con autorización del PO). Las fusiones siguen §2 y la distribución por TestFlight sigue §8. (22 nov)
- **Delegación del 22 nov:** las propuestas de preset P1–P6 de la PR #92 (rival ante el golpe corto) las decide SC-Lead; es una excepción acotada a la reserva de §4. `pullFullMm`, P0-calib-1 y la aceptación de etapas siguen siendo de Rafael. (Delegación del PO transmitida por SC-PM, que la da por verificada; ver el registro.)
- La sesión 2 de la tarea 4.5 no se agenda.
- Tipos de jugador: autorización del PO del 13 dic para tocar la potencia y la precisión del golpe del humano ([registro](docs/reviews/2026-11-18-po-approvals.md)).
- **Nombre oficial (15 dic).** Rafael dijo, literal: «Además los textos y demás pásalo a squash titans que es el nombre oficial ahora». «Squash Titans» deja de ser provisional en los textos públicos. El repositorio, los identificadores de código y el bundle ID siguen con `squash-clash`/`squashclash`. [Registro](docs/reviews/2026-11-18-po-approvals.md).
- En español se dice «Drive» para el eje del lado derecho del selector de jugador, su leyenda y los textos de los jugadores. [Registro del 15 dic](docs/reviews/2026-11-18-po-approvals.md#15-dic-2026--control-también-sobre-el-error-de-timing-y-derecharevés-en-el-rombo-encargo-a1).
- La build pública oculta la versión técnica del menú de inicio y la muestra en Ajustes (#221).
- Rafael decidió: «La app gratis, adentro haría cobros después . Y ver si agregamos publicidad».

## 8. Firma e instalación

- **Instalación por TestFlight, grupo interno «Equipo»**, con distribución automática. Rafael dijo el 16 dic 2026 a las 06:53 hora de Chile: «cuando ya haya una build lista subanla a testflight». TestFlight se configura con Rafael.
- Rafael decide si una build pasa a testers externos y comparte el enlace del grupo «Probadores externos», con tope de 20. El enlace no se versiona.
- App «Squash Titans» en App Store Connect, id `6847397884`, bundle `cl.rafaallendes.squashclash`, equipo `PYXNMVF47Z`. Rafael autorizó el archivo firmado con el equipo pagado: «Si. Con mi cuenta pagada cuando esté la última build.»
- La política de privacidad y la página de soporte se publican desde la rama `gh-pages` (decisión del PO del 5 dic, #151). [Privacidad y soporte](https://rafaallendes-boop.github.io/squash-clash/).
- **Subir una build a TestFlight** (15 dic). Dos pasos, el primero con el lock de Unity (§3):
  1. `scripts/release-ios.sh --export`. El archivo sale bien; la exportación propia del script puede fallar.
  2. `xcodebuild -exportArchive -archivePath Builds/Release/SquashClash.xcarchive -exportOptionsPlist Builds/Release/ExportOptions-upload.plist -exportPath Builds/Release/upload -allowProvisioningUpdates`
  - Requisitos: la cuenta de Apple de Rafael iniciada en Xcode y **la pantalla del Mac desbloqueada** (bloqueada, sale «No Accounts»). `scripts/release.env` está ignorado por git (equipo y bundle); no hay clave de API.
- Si pide que el PO inicie sesión con su Apple ID, acepte algo en Xcode o confíe en el dispositivo, se detiene y se le pide ese paso. La licencia de Unity del Hub la renueva el PO. (22 nov) No cambiar Xcode ni herramientas sin autorización.
- Con un perfil nuevo, el iPhone pide confiar en el desarrollador (Ajustes › General › VPN y gestión de dispositivos) antes del primer lanzamiento.
- **Condición de cada instalación (22 nov):** SC-PM coordina con Rafael una ventana antes de cada build, Rafael conecta el iPhone y esa ventana es la autorización de esa instalación; no hace falta otro «sí» aparte (pedido posterior del PO, 22 nov, vía SC-Lead, transmitido por SC-PM). Sin ventana coordinada no se instala. El 11 dic la ventana la abrió Rafael directamente con Claude (literal en el archivo del 11 dic).
- **Respaldo y cotejo dentro de la ventana de instalación coordinada con Rafael**, con los valores de `scripts/device.env` y sin imprimir los identificadores:
  1. Antes de instalar, respaldo nuevo de `Documents/presets` y `Documents/metrics` con `xcrun devicectl device copy from --domain-type appDataContainer`.
  2. Copia posterior de presets y métricas y cotejo byte a byte: presets idénticos y P0-calib-1 igual a §5. En métricas, la rotación de 32 archivos borra en el teléfono la más antigua, que queda en el respaldo, y la nueva debe traer la versión instalada.
  3. Evidencia en `Logs/evidence/install-<sha>-<fecha>/`, con `NOTE.md`.
- **Carpeta de métricas en el archivo de TestFlight — en `main` desde #242 (`0e3c00eb`).** Rafael dijo el 16 dic 2026 a las 10:15 hora de Chile «Sí, apruebo que el archivo que sube scripts/release-ios.sh a TestFlight vuelva a dejar UIFileSharingEnabled y LSSupportsOpeningDocumentsInPlace en true, invirtiendo los dos casos de IosReleaseLaneTests; antes del App Store se vuelve a decidir». A las 19:09 aprobó mantener ambas claves en `true` para TestFlight y fijarlas en `false` para el archivo de App Store 1.0, que se genera con `SC_APP_STORE_RELEASE=1`. [Registro del PO](docs/reviews/2026-11-18-po-approvals.md#16-dic-2026--cierre-de-app-store-10-sp-82).
