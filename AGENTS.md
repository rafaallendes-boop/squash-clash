# Reglas de trabajo — Squash Clash

Condensado el 11 dic 2026. Solo lo vigente. El original byte a byte está en [docs/history/AGENTS-archive-2026-12-11.md](docs/history/AGENTS-archive-2026-12-11.md). Ahí sigue el registro completo de fusiones, puertas e instalaciones hasta el 11 dic. Los archivos anteriores son `AGENTS-archive-2026-11-18.md` y `-11-15.md`, con su SHA-256 en [docs/history/README.md](docs/history/README.md). La correspondencia está en [condense-report-2026-12-11.md](docs/history/condense-report-2026-12-11.md).

## 1. Fuentes de verdad

- Spec v0.3, plan First Ball r2 (`docs/superpowers/plans/2026-10-20-squash-clash-first-ball.md`), propuesta/plan First Shot r2 con adendas D1–D6, decisiones D30–D36, spec de cansancio v2.3 (`docs/superpowers/specs/2026-11-16-fatigue-design.md`). Las specs de cada función están en `docs/superpowers/specs/`.
- Decisiones del PO, vigentes desde el 18 nov: [docs/reviews/2026-11-18-po-approvals.md](docs/reviews/2026-11-18-po-approvals.md). Historial hasta el 18 nov: `docs/reviews/2026-10-25-first-shot-po-approvals.md` (grande: buscar por fecha) y `docs/reviews/2026-10-21-first-ball-po-approvals.md`. Si difieren, manda el registro y se avisa al PO.
- Estado del producto, lo hecho y lo pendiente: [docs/roadmap.md](docs/roadmap.md).
- Informes por entrega en `docs/reviews/`; evidencia en `docs/validation/`.
- Fusiones, padres y horas: `git log --first-parent` y `gh pr view`. AGENTS no repite lo que ya dicen las PR.

## 2. Roles y modo de trabajo

- **PO (Rafa)**: dueño del producto; lo que sigue siendo exclusivo suyo está en §7. (15 y 22 nov)
- **SC-Lead** (bot de Grok): product lead; elige y prioriza el trabajo. **SC-PM** (bot de Grok): orquesta los encargos en Orca. (22 nov)
- **Claude**: define la arquitectura y revisa de forma independiente; el front lo hace Claude con `/frontend-design`. Cuando Claude o sus subagentes implementan, la revisión de Claude no es independiente y se declara. (22 nov)
- **Codex**: implementa, y revisa en solo lectura lo que implementan Claude o sus subagentes (revisión cruzada). (22 nov)
- **Modelos y límite de créditos (22 nov).** Texto literal del PO: «Otras reglas, cuando Claude le toca implementar código lo hace con modelo sonnet. Por otro lado, si se acaban los créditos de 5 horas. Nos detenemos hasta que vuelvan.» Efecto: (1) cuando Claude implementa código, usa un modelo Sonnet; la arquitectura y la revisión siguen con Opus (precisión de SC-PM en el encargo). (2) Si se agota el límite de créditos de 5 horas de cualquier agente, se detiene todo hasta que se renueve: no se cambia de modelo ni se fuerza nada, y el trabajo queda registrado tal como esté.
- El modo «Claude como product lead» (18–21 nov) terminó el 22 nov. Fable sin créditos desde el 16 nov.
- **Delegación del 10 dic, por la tarde.** Texto literal de Rafael a Claude: «Tu serás un product lead donde puedes derivar tareas y crear Sub agentes de desarrollo para realizarlos. Ve la opción si puedes usar orca en el pc y también desplegar a Sub agentes de códex. Puedes tomar decisiones por mí y podemos seguir avanzando.» Claude (Opus) coordina como product lead, decide por Rafael dentro de ese encargo y lanza agentes de Codex en Orca. Cada decisión corresponde a Claude y se registra como **DELEGADA a Claude**. Siguen vigentes §3, §4 y la lista de lo exclusivo del PO de §7, salvo lo que Rafael delegó expresamente.
- **Autonomía (22 nov).** Texto literal del PO: «Agregar que el PM cuando vaya a orca, hagan los merge y demás. No sea necesario solicitar mi permiso para aprobar en el terminal. Puede ir trabajando con autonomía. Cuando vaya viendo avance podríamos ir haciendo las build mi celular.» Efecto: con revisión aprobada y puertas en verde (EditMode, PlayMode, AutoQA si aplica según §3 y check-release) se fusiona a `main` sin pedir un «sí» cada vez, respetando las reglas de fusión de abajo. Las builds para el celular siguen la condición de §8: SC-PM coordina con Rafael una ventana antes de cada build, Rafael conecta el iPhone y esa ventana es la autorización de esa instalación; no hace falta otro «sí» aparte (pedido posterior del PO, 22 nov, vía SC-Lead, transmitido por SC-PM).
- Registro de decisiones: un sí literal de Rafael se cita como tal. Una decisión de SC-Lead o de Claude bajo una delegación se registra como **DELEGADA a** quien la tomó, y nunca se presenta como un sí de Rafael.
- Informes de una página; citas literales del PO solo si cambian una regla o autorización. (15 nov)
- Un incremento = una rama/worktree y una PR; commits pequeños. (I2)
- Al fusionar: head local/remoto exacto, árboles limpios, merge commit con segundo padre = head aprobado, `--match-head-commit`; retirar worktrees sin `--force` preservando ignorados. La fusión no acepta la etapa. (#17, #46/#47)
- Al retirar un worktree, los ignorados se copian a `Logs/archive-<nombre>-<fecha>` del clon principal y se coteja que el inventario sea idéntico. `Library/` y `Builds/` son caché regenerable y no se archivan.
- Ante un defecto o sorpresa: registrar y detenerse, sin corregir ni reintentar para obtener Pass. (12–13 nov) Una repetición única solo se hace con autorización expresa (de Rafael, o de quien tenga la delegación del día) y se registra como tal.

## 3. Reglas inamovibles

- No modificar spec, escenarios, umbrales ni criterios para hacer pasar resultados.
- Una sola autoridad del estado de la pelota; juego y predicción aislados; configuración efectiva por lanzamiento; `DefaultPreset.json` única fuente de defaults.
- P2-Analytic backend por defecto; P1 respaldo configurable. (23 oct)
- AX-1: coordenadas y cámara conservadas; LeftWall x=6,40 normal −X, RightWall x=0 normal +X.
- TDD con `scripts/test.sh editmode|playmode [filtro]`: RED válido por aserción, guardado antes de implementar (1 dic), luego GREEN. No declarar éxito con cero tests, XML viejo ni errores CS. `NotEvaluated`/cancelado/incompleto nunca es aprobado. Experimentos separados de la regresión.
- Gate oficial de PlayMode: el Mac del PO. En Linux, fallas de `GesturePreviewTests`, `ReticleVisibilityTests` o `ShotRollbackTests` son de entorno si el Mac da el recuento completo. (10 nov)
- AutoQA (`scripts/autoqa.sh mvp`, PASS/0/nivel 1) obligatorio si el cambio toca timing, gesto o contrato. (10 nov)
- En el Mac del PO se pueden correr `scripts/test.sh`, `scripts/check-release.sh` y AutoQA sin pedir permiso; copiar `scripts/device.env` sin cambios a un worktree nuevo no exige otro «sí». Las builds nativas y las instalaciones siguen la condición de ventana de §8. (10 y 22 nov)
- Un solo Unity a la vez. El lock compartido con los agentes de Orca es el directorio `/Users/rafaallendes/sc-unity.lock`: se toma con `until mkdir … 2>/dev/null; do sleep 20; done` y se suelta con `rmdir`. En esperas con `pgrep` usar `[U]nity.app/...`.
- Perfiles: dev con `SQUASH_DEV`, prod sin define, ambos Release no Development; defines con `extraScriptingDefines` sin mutar los persistentes.
- Código, identificadores y commits en inglés; documentación en español; fuentes oficiales para decisiones técnicas externas; sin frameworks ni abstracciones fuera de la necesidad inmediata.
- No versionar `scripts/device.env`, credenciales, identificadores del iPhone, logs, cachés ni builds; no exportar claves privadas.
- Remoto **público**, intencional (PO, 11 nov); no cambiarlo.
- P0-calib-1 no se promueve a defaults; tras cada sesión física se restaura P0 en proceso nuevo y se cotejan byte a byte P0-calib-1, Po-1 y last-active con el respaldo.
- **Prueba (a) de `ZReplayRecorderTests`** (aislamiento del grabador): tiene una diferencia observada de ≈1,4e-11 ms en `DeltaMs` en corridas filtradas, sin causa demostrada. Decisión del PO del 6 dic: no se toca producción ni el arnés. Si falla en un PlayMode completo, cuenta como fallo: no se declara verde ni se repite para obtener Pass.

## 4. Zonas protegidas

| Zona | Dueño |
|---|---|
| Timing, contrato de contacto y reloj (ClockMap/SimClock) | Codex (15 nov; la excepción del modo product lead terminó el 22 nov) |
| Física P2, solver, M2-4, `DefaultPreset.json`, SimulationKey | Sin dueño; solo con autorización del PO (11–14 nov; la excepción del modo product lead terminó el 22 nov); todo cambio de hashes se declara en el informe |

## 5. Hashes vigentes en `main`

- Defaults T3 `207da8f2c636`, 132 claves; P0 efectivo `7a5972dacf1e`; SL5 T3 `d09119d6321b`; V `28e63d17dfbf`; SL5 V `8ec4deffc6c1`; ancla VL1 `24531a50618a`. Vigentes desde #84.
- SimulationKey `166a96e319c7` (41 valores heredados, proyección `0d39e6016bd8`; P0 heredado, proyección `8de3f2ecb217`).
- RallyParams, vigente desde #173 (SP-58 P1b, saque globo, 8 dic): `eca759185bb6` con «Saque nuevo» y «Dos paredes» encendidos y `HumanServeEarlyMs` 25. Con «Saque nuevo» apagado da `43694933a26e`. La proyección sin `HumanServeEarlyMs` da `c52abd67f633`, y la proyección histórica con «Saque nuevo» apagado, `2651908ca0f1`. La proyección sin `HumanServeEarlyMs` ni ningún campo `ServeKind*` sigue en `b2311f168c30`. Los fijan `Assets/SquashClash/Tests/EditMode/Rally/RivalAiTests.cs:61-63`, `ServeReceptionMarginTests.cs:14` y `ServeTests.cs:94-95`.
- Archivo P0-calib-1 SHA-256 `2f1295f201e238d9494bee285dd3f46e5bbb0f98b09ccde90fbd268f0874e4fd`.
- Los hashes anteriores (hasta #173) y sus correcciones de registro están en el archivo del 11 dic.

## 6. Estado actual (14 dic 2026)

- **`main`** en `14a18ef3` (merge de #217, 14 dic), más este cambio de documentación. Lo que hace el juego está en [docs/roadmap.md](docs/roadmap.md).
- **Últimas puertas completas** sobre `70041189`, el head exacto de #217, que contenía `main` (`8faa2314`): EditMode 1515/1515, PlayMode 1910/1910, check-release OK (build 1909) y AutoQA PASS, nivel 1 (`20261214T112526Z-70041189`).
- **Tanda del 14 dic** (Claude como product lead, delegación del 10 dic). [#217](https://github.com/rafaallendes-boop/squash-clash/pull/217) llevó a `main` los tipos de jugador distintos, calibrados el 14 dic por un subagente experto (spec §11), y la dificultad dentro de «Prepara el partido», con un acceso en Ajustes. Implementaron subagentes de Claude Sonnet; la revisión de Opus **no es independiente** y no hubo revisión de Codex. Rafael probó la 1909 y dijo, literal: «Si, se nota un poco más. Y se pudo jugar bien hasta el minuto.» Los tests cambiados y los límites del escenario de calibración constan en la PR.
  - **Apple Developer Program activo** desde el 14 dic: Rafael recibió la bienvenida a Apple Developer y App Store Connect. La configuración de TestFlight se hace con él; la ficha y la subida siguen siendo suyas (§7).
- **Tanda del 13 dic** (Claude como product lead, delegación del 10 dic). [#211](https://github.com/rafaallendes-boop/squash-clash/pull/211) (hoja de compartir de iOS) se fusionó el 12 dic por la noche. [#215](https://github.com/rafaallendes-boop/squash-clash/pull/215) llevó a `main`, con puertas sobre su head exacto, #212, #213 y #214 (silencio y aplausos, público vivo, «Squash Titans»), Camino a Los Ángeles, las tres canchas y «Prepara el partido». Rafael lo probó en el iPhone y dijo, literal: «Si, lo veo bien hasta el minuto.» Implementaron subagentes de Claude Sonnet; la revisión de Opus **no es independiente** y no hubo revisión de Codex.
  - **Sin Codex desde el 13 dic.** Texto literal de Rafael: «Ahora los desarrollos y funcionalidades usa al mismo claude. Ya que ese % de códex lo necesito para mi día a día en mi trabajo en esencial. (No puedo usar Claude ahí)». Efecto: implementan subagentes de Claude (Sonnet) y revisa Opus, declarando que no es independiente. No se lanzan agentes de Codex ni revisiones `codex exec`.
  - **Apple Developer Program** pagado por Rafael el 13 dic a las 11:42 Chile.
  - Tipos de jugador: autorización del PO del 13 dic para tocar la potencia y la precisión del golpe del humano ([registro](docs/reviews/2026-11-18-po-approvals.md)).
- **Tanda del 11–12 dic** (Claude como product lead, delegación del 10 dic). En cada PR constan la autoría, la revisión y las desviaciones. #190, #192, #198, #201 y #202 se fusionaron con puertas completas sobre su head exacto, ya integrado con `main`. #197 es solo documentación, sin puertas de Unity. #199 y #200 tenían puertas completas sobre su rama, pero su combinación con `main` (documentación y tests de la otra) no se probó en el momento de fusionar. La cubrieron después las puertas de #198 sobre `3df1481b` y las siguientes. Desde #198, la regla aplicada es fusionar solo con puertas sobre el head exacto.
  - Fusionadas: [#190](https://github.com/rafaallendes-boop/squash-clash/pull/190) (Camino a Lima), [#192](https://github.com/rafaallendes-boop/squash-clash/pull/192) (inglés), [#197](https://github.com/rafaallendes-boop/squash-clash/pull/197) (auditoría pre-TestFlight, documentación), [#198](https://github.com/rafaallendes-boop/squash-clash/pull/198) (movilidad DEV), [#199](https://github.com/rafaallendes-boop/squash-clash/pull/199) (recorrido del revisor), [#200](https://github.com/rafaallendes-boop/squash-clash/pull/200) (iPhone actuales), [#201](https://github.com/rafaallendes-boop/squash-clash/pull/201) (inglés completo) y [#202](https://github.com/rafaallendes-boop/squash-clash/pull/202) (petición de reseña). Antes, el 11 dic, se fusionó [#194](https://github.com/rafaallendes-boop/squash-clash/pull/194) (condensación de AGENTS, documentación).
  - **Tarde del 12 dic**, con puertas completas sobre el head exacto de cada fusión: [#206](https://github.com/rafaallendes-boop/squash-clash/pull/206) («All-round»), [#204](https://github.com/rafaallendes-boop/squash-clash/pull/204) (toque real en el recorrido del revisor), [#207](https://github.com/rafaallendes-boop/squash-clash/pull/207) (identidad visual «Cobre» y selector de jugador con movilidad; reemplaza a #205) y [#208](https://github.com/rafaallendes-boop/squash-clash/pull/208), que llevó a `main` Reto y Ajustes ([#209](https://github.com/rafaallendes-boop/squash-clash/pull/209)) sin Game Center y reemplaza a #195 y #196. [#191](https://github.com/rafaallendes-boop/squash-clash/pull/191) (ficha de App Store, documentación) se fusionó por la mañana.
  - **Desviaciones de esa tarde, DELEGADAS a Claude.** #206, #204, #207 y #209 se fusionaron con la última revisión de Codex en CAMBIOS SOLICITADOS y la de Opus en APROBADO CON OBSERVACIONES; los motivos constan en cada PR. En #204 hubo una repetición única de PlayMode por la intermitencia de `ZBoastPreviewTests` (1710/1714 y luego 1714/1714).
  - **Cuota de Codex.** Se agotó el 12 dic y Rafael dijo, literal: «Al acabarse sigue con otros Sub agentes de Claude». Esa misma tarde la reinició, literal: «lo puedes volver a usar pero en Sol 6.2 High, ya queda fuera astra y ya hizo su pasada». Si implementó Codex, la revisión de Opus es independiente; si implementó Sonnet, no lo es, y se declara.
  - **Repetición única** de PlayMode en #202, DELEGADA a Claude: 4 fallos de `ZBoastPreviewTests` sin vía causal, que no se reprodujeron. Hay un precedente de la misma intermitencia en `docs/reviews/2026-12-01-entrena-zboastpreview-diagnostico.md`.
- **App instalada en el iPhone de Rafael** (iPhone 16 Pro): `0.1.0+70041189 prod`, CFBundleVersion 1909, instalada el 14 dic a las 08:35 Chile con el perfil `133c6cfb` (§8), con el mismo código que `main` en `14a18ef3`. Presets 6/6 idénticos, P0-calib-1 igual a §5 y métricas 31/31 comunes idénticas antes y después. El 14 dic se instaló antes la 1899 (`4ad6b54d`); el 12 y 13 dic, la 1862, la 1875, la 1884 y la 1886. Evidencia en `Logs/evidence/install-<sha>-<fecha>/` del clon principal (ignorada, `NOTE.md`).
- **PR abiertas**: [#188](https://github.com/rafaallendes-boop/squash-clash/pull/188) (globo defensivo del rival) y [#189](https://github.com/rafaallendes-boop/squash-clash/pull/189) (recuperación más atrás, va sobre #188), fuera de esta build con el acuerdo de Rafael, y [#193](https://github.com/rafaallendes-boop/squash-clash/pull/193) (Game Center), que Rafael dejó fuera por ahora.
- **Pendiente con Rafael**
  - TestFlight. El 12 dic Rafael dijo, literal: «si queda bien mañana lo lanzamos a TestFlight, pago los 99 usd». Pagó el 13 dic y la cuenta quedó activa el 14 dic. Falta configurarlo con él: acuerdos, registro de la app, bundle ID y firma con el equipo pagado. La ficha y la subida siguen siendo suyas (§7).
  - Renovar el perfil antes del 16 dic a las 12:34 Chile (§8), o pasar antes a la firma del equipo pagado.
  - Feedback de Rafael del 14 dic sobre la 1909: a veces el globo se le va muy lejos, y «Dos paredes» se puede mejorar. Él lo dejó como mejorable; está sin diagnosticar.
  - Ver en el iPhone «Practicar volea» (criterios 26–27 de su spec) y «Practicar recepción». Tampoco se han verificado en el teléfono: el récord por tanda de «Entrena tu golpe» (#152), el hueco de ~4 px bajo el título de #145 y el dibujo del paso «Dos paredes» del tutorial (#86).
  - Búfer de la repetición a 60 s: Rafael aprobó la propuesta y el tope (#174). Medir en el iPhone necesita el sí a la pregunta 2 y una ventana §8. La implementación requiere otra aprobación, y la medición es condición previa para fusionarla.
  - Prueba presencial con 3–5 personas ([RAL-132](https://linear.app/rallyiq/issue/RAL-132/ola0-prueba-presencial-con-3-a-5-personas)) y TestFlight (pago de Apple, exclusivo del PO, §7).
  - Consultas abiertas: la versión `menu-build` sigue visible en el menú de inicio (#145). Con «Saque nuevo» apagado, falta decidir qué hacer con la placa «vs» (#126).
  - Decisiones de App Store pendientes del informe de #85: compartir Documents en la build pública, la visibilidad de la versión, los módulos sin uso y el ID de equipo en ProjectSettings y docs. La política ya está alojada en GitHub Pages.
  - Globo defensivo del humano (experimento del 27 nov): Claude recomendó no integrarlo y archivarlo. Nada se integra sin el sí del PO.
- **Aceptaciones acotadas que siguen vigentes**
  - M1 en Medio con el margen de 25 ms (#106) da 93,80 %, fuera de la banda 80–90. Rafael lo aceptó **solo para la build de prueba** (24 nov). Para builds que no sean de prueba sigue pendiente.
  - «Saque nuevo» encendido sin recalibrar: la desviación se revisa con los primeros usuarios de TestFlight (§7).
  - #166 (cámara lenta de la repetición): Rafael aceptó el 7 dic que b13b se pruebe sobre el tramo retenido y la reflexión en b10–b12. Eso acepta la evidencia y el método de los tests nuevos en `4bd0891`, sin cambiar la spec ni sus criterios. Sigue sin acreditarse la igualdad exacta de golpes sobre el punto entero, y el desfase ancla–giro de +0,033 s y +0,150 s sigue sin causa.
- **Observaciones abiertas**
  - Del juego: G1 A2 C3 43/48 y p95 de cuadro en el iPhone; R3; el rival ante golpes cortos; `pullFullMm` 35; NotEvaluated de S3; H1.
  - De las PR, con la lista completa en sus comentarios: [#136](https://github.com/rafaallendes-boop/squash-clash/pull/136#issuecomment-7438039053) (entre otras, 4 clases de runtime sin uso entran al binario iOS, nombres de perfil que chocan con estilos del rival, nombres repetidos que no se rechazan y `PlayerPrefs.Save()`) y [#137](https://github.com/rafaallendes-boop/squash-clash/pull/137#issuecomment-7438045160) (entre otras, efecto casi imperceptible, `ZDevMobilityLiveTests` sigue en la regresión, `measure-player-mobility.sh` sobrescribe `Builds/iOS-dev` y faltan enlaces de evidencia).
  - #149: falta ver en el iPhone el contador y el resumen de tanda. Las dos observaciones menores que quedaron (doble clasificación de la volea y descarte silencioso de `BeginDrill`) constan en [su informe](docs/reviews/2026-12-05-entrena-tu-golpe-pr3.md).
  - #144 (d): no se fija el cuadro del saludo con raqueta al medir.
  - [#207](https://github.com/rafaallendes-boop/squash-clash/pull/207), [#208](https://github.com/rafaallendes-boop/squash-clash/pull/208) y [#209](https://github.com/rafaallendes-boop/squash-clash/pull/209): `ZDeviceFixture` deja en caché la mano y fuerza el sonido, `ZVisualPerf` no restaura la proporción de la cámara, los tests pueden dejar `sc.review.progress` escrito con `SQUASH_DEV`, la altura `48.3px` de `menu-more` es un ajuste frágil y la «Revancha» del panel DEV cambia de texto al cambiar de idioma. Los de tests van juntos en una PR posterior a la build.
  - #184: la clasificación de `NoOrder` con `Opportunity==Volley` sin commit es inconsistente, y `RallyHud` queda acoplado a `FirstRunFlow`.
  - #126: los RED originales no se vieron fallar antes de implementar (F2). Además, sigue sin acreditarse que el toque se entregue solo al puntero original, y dos intermitencias históricas siguen sin causa.
  - Muchas PR del 24 nov al 1 dic no tienen registro de la revisión cruzada de Codex. La lista está en el archivo del 11 dic.
- **Rama sin fusionar que se conserva:** `codex/sl56-return-rule`, con su worktree de Codex. No se toca sin pedido.
- **Otros:** la página de privacidad y soporte está publicada en GitHub Pages desde la rama `gh-pages`: https://rafaallendes-boop.github.io/squash-clash/ (decisión del PO del 5 dic, #151). Dirección del PO: primera prueba con usuarios reales; T3 pure es candidata, no regla. First Shot cerrado el 16 nov; First Ball cerrado con la desviación H17. La sesión 2 de la tarea 4.5 no se agenda.

## 7. Autorizaciones vigentes

- **22 nov (autonomía, §2):** fusión a `main` sin «sí» por cada vez, con revisión aprobada, puertas en verde y reglas de fusión de §2. Instalaciones en el iPhone: SC-PM coordina con Rafael una ventana antes de cada build, Rafael conecta el iPhone y esa ventana es la autorización de esa instalación; no hace falta otro «sí» aparte (§8). Se mantienen un solo Unity y no tocar criterios ni umbrales para pasar.
- Cansancio: spec v2.3; F1/F2 fusionadas; el ajuste B ya se agotó en `recoverBetween` 0,35→0,25. Cambios en `fatigue.*` o hashes se declaran. (17 nov)
- G1: A2 diferida. Diagnóstico del PO: óptimo local de búsqueda, no el tope lateral. (17–18 nov)
- T3 pure como candidato a pruebas de usuarios; `timing.validLimit` 0 (U1). (16 nov)
- **Saque nuevo (22 nov):** el PO aprueba encenderlo por defecto sin recalibrar. Desviación aceptada del Definidor de −5,1 pp en Medio y −5,5 pp en Difícil, y P+V de la devolución del novato de 97,5 % a 89,7 %. Revisar con los primeros usuarios reales de TestFlight. [Registro](docs/reviews/2026-11-18-po-approvals.md#22-nov-2026--saque-nuevo-encendido-por-defecto-ral-177).
- **Precisión de pared en ShotSolver (22 nov, 23:03 Chile, chat de SC-PM):** el PO autoriza igualar la precisión de los límites de pared de `ShotSolver` a la de P2 para RAL-177, dentro de la reserva de §4. [Cita literal y alcance](docs/reviews/2026-11-18-po-approvals.md#22-nov-2026--precisión-del-borde-en-shotsolver-ral-177).
- **Exclusivo del PO (no se hace sin su pedido expreso):** aceptar etapas (First Rally y First Match); cambiar `pullFullMm`; promover P0-calib-1; activar #32; cambiar umbrales o criterios; el pago de Apple y TestFlight; la ficha de App Store; la sesión 2 de 4.5; y la reserva de §4 (física P2, solver, M2-4, `DefaultPreset.json` y SimulationKey solo con autorización del PO). Fusiones e instalaciones no están en esta lista: siguen §2 y §8. (22 nov)
- **Delegación del 22 nov:** las propuestas de preset P1–P6 de la PR #92 (rival ante el golpe corto) las decide SC-Lead; es una excepción acotada a la reserva de §4. `pullFullMm`, P0-calib-1 y la aceptación de etapas siguen siendo de Rafael. (Delegación del PO transmitida por SC-PM, que la da por verificada; ver el registro.)

## 8. Firma e instalación

- **Perfil vigente hasta 2026-12-16T15:34:53Z** (16 dic 12:34:53 hora de Chile). UUID `133c6cfb-6f42-4ffc-ae30-c1fb1ca4bc3c`, creado el 2026-12-09T15:34:53Z, equipo `PYXNMVF47Z`. Lo creó la renovación del 9 dic, después de que Rafael iniciara sesión en Xcode. Va embebido en las builds 1606 y 1676.
- Equipo personal gratuito: el perfil vence cada 7 días y no sirve para TestFlight. Mientras no se pague el programa de Apple, se renueva cada semana con Rafael.
- Renovación: se intenta con la firma automática de `scripts/build-ios.sh` (`-allowProvisioningUpdates`). Xcode puede reusar el perfil vigente en vez de crear uno nuevo (9 dic). Si pide que el PO inicie sesión con su Apple ID, acepte algo en Xcode o confíe en el dispositivo, se detiene y se le pide ese paso. La licencia de Unity del Hub también la renueva el PO. (22 nov)
- Antes de instalar: comprobar vigencia del perfil incorporado y que toda la sesión, restauración incluida, termine antes del vencimiento. No cambiar Xcode ni herramientas sin autorización.
- **Condición de cada instalación (22 nov):** SC-PM coordina con Rafael una ventana antes de cada build, Rafael conecta el iPhone y esa ventana es la autorización de esa instalación; no hace falta otro «sí» aparte (pedido posterior del PO, 22 nov, vía SC-Lead, transmitido por SC-PM). Sin ventana coordinada no se instala. El 11 dic la ventana la abrió Rafael directamente con Claude (literal en el archivo del 11 dic).
- **Pasos dentro de la ventana**, con los valores de `scripts/device.env` y sin imprimir los identificadores:
  1. Respaldo nuevo de `Documents/presets` y `Documents/metrics` con `xcrun devicectl device copy from --domain-type appDataContainer`.
  2. `scripts/build-ios.sh dev|prod`, una vez y con el lock de Unity. La build necesita ver el iPhone: sin él, xcodebuild falla con «Unable to find a destination».
  3. `scripts/install-ios.sh dev|prod`, una vez.
  4. Copia posterior de presets y métricas y cotejo byte a byte: presets idénticos y P0-calib-1 igual a §5. En métricas, la rotación de 32 archivos borra en el teléfono la más antigua, que queda en el respaldo, y la nueva debe traer la versión instalada.
  5. Evidencia en `Logs/evidence/install-<sha>-<fecha>/`, con `NOTE.md`.
- Problemas conocidos:
  - Con el iPhone bloqueado, el lanzamiento falla con CoreDevice 10002 aunque la instalación entre.
  - Por wifi, el respaldo puede fallar. El 11 dic los presets fallaron con `ControlChannelConnectionError` («Connection reset by peer») y luego «The connection to the remote device is no longer valid». Las métricas fallaron con CoreDevice 4016 («The device is not able to fulfill the requested usage assertion requirements»). El tercer intento salió bien después de que Rafael desactivara el bloqueo automático del iPhone.
  - Con un perfil nuevo, el iPhone pide confiar en el desarrollador (Ajustes › General › VPN y gestión de dispositivos) antes del primer lanzamiento.
