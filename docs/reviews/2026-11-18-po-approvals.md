# Registro de aprobaciones del PO — vigente desde el 18 nov 2026

Historial anterior: [2026-10-25-first-shot-po-approvals.md](2026-10-25-first-shot-po-approvals.md) (440 KB; buscar por fecha) y [2026-10-21-first-ball-po-approvals.md](2026-10-21-first-ball-po-approvals.md). Si hay diferencia, manda el registro; se avisa al PO.

## Resumen de autorizaciones vigentes (al 22 nov)

- Autonomía (22 nov): con revisión aprobada y puertas en verde se fusiona a `main` sin «sí» por cada vez (reglas de fusión de AGENTS §2). Instalaciones: SC-PM coordina con Rafael una ventana antes de cada build, Rafael conecta el iPhone y esa ventana es la autorización de esa instalación; no hace falta otro «sí» aparte. Roles: SC-Lead prioriza, SC-PM orquesta en Orca, Claude arquitectura, revisión independiente y front, Codex implementación y revisión cruzada en solo lectura.
- Modelos (22 nov): Claude implementa código con Sonnet; arquitectura y revisión con Opus. Si se agota el límite de créditos de 5 horas de cualquier agente, se detiene todo hasta que se renueve, sin cambiar de modelo ni forzar nada.
- Modo product lead (18 nov): terminado el 22 nov.
- Fusión de PR: con tests en verde y revisión aprobada (22 nov); la fusión no acepta la etapa.
- Corridas de `scripts/test.sh`, `scripts/check-release.sh` y AutoQA en el Mac del PO sin permiso por corrida (10 nov).
- Cada instalación en el iPhone: ventana coordinada por SC-PM con Rafael, que conecta el iPhone (esa ventana es la autorización), más respaldo y cotejo (22 nov; última instalada: `0.1.0+518f9c3 dev`, CFBundleVersion 1078, 22 nov).
- Cansancio v1 (spec v2.3): F1/F2 fusionadas; sin más ajustes B (17 nov).
- U1–U3 ejecutadas: `timing.validLimit` 0, AutoQA con T3 y K independiente (16–17 nov).
- G1: A1 #74 fusionada; A2 diferida el 17 nov, y reabierta dentro del encargo del 18 nov.
- T3 pure es candidata para pruebas de usuarios, no regla adoptada (16 nov).
- First Shot cerrado (16 nov); la sesión 2 de 4.5 no se agenda.
- Exclusivo del PO: aceptar First Rally/First Match, cambiar `pullFullMm`, promover P0-calib-1, activar #32, cambiar umbrales o criterios, pago de Apple y TestFlight, ficha de App Store, y la reserva de AGENTS §4 (física, solver, M2-4, defaults, SimulationKey), salvo la delegación de P1–P6 de #92 a SC-Lead (22 nov).
- Spec del rival ante el golpe corto, #92 (23 nov): Claude decide con SC-Lead, sin esperar al PO. Los umbrales y criterios siguen siendo del PO.
- Remoto público, intencional (11 nov).

## 18 nov 2026 — Modo product lead

Texto literal del PO:

«Perfecto. Acabo de resetear los tokens. Por lo que quiero hacer un gran avance. Necesito que te conviertas en un product lead. Que orquestes distintos agentes (con modelos sonnet - haiku - opus) según tu lo estimes.» … «Entonces esta vez solo trabajaremos los 2. Te doy el consentimiento para que tomes decisiones.» … «Como entregable quiero al menos: G1 A2: Empieza a terminar a de mejorar los golpes al fondo / Limpieza de documentos: para que no pesen tanto las pedidas / Mejorar esteticamente con /frontend-design:frontend-design el inicio y la estetica de golpes. / Revisar lo del cansancio / Volea» … «Podemos ir iterando. Pero tu tomarás las decisiones técnicas. Luego podré probar una build con los ajustes»

Contexto: «los 2» = el sonido propio («toc») del vidrio de fondo y verificar el triángulo de impacto en golpes al vidrio. El resoplido del rival queda para después.

Efecto: Claude actúa como product lead, orquesta subagentes Opus/Sonnet/Haiku y toma las decisiones técnicas de esta tanda (G1 A2, cansancio, revés, inicio, volea, vidrio de fondo), incluidas zonas protegidas (física, M2-4, `DefaultPreset.json`, timing) cuando el entregable lo requiera. La revisión de Claude **no es independiente** y se declara. Se mantienen: tests en verde, un solo Unity a la vez, no modificar criterios ni umbrales para pasar; la fusión a `main` y la instalación siguen requiriendo el «sí» explícito del PO.

## 22 nov 2026 — Autonomía y roles nuevos

Texto literal del PO (transmitido por SC-PM en el encargo del 22 nov):

«Agregar que el PM cuando vaya a orca, hagan los merge y demás. No sea necesario solicitar mi permiso para aprobar en el terminal. Puede ir trabajando con autonomía. Cuando vaya viendo avance podríamos ir haciendo las build mi celular.»

Efecto: con revisión aprobada y puertas en verde (EditMode, PlayMode, AutoQA si aplica y check-release) se fusiona a `main` sin pedir un «sí» cada vez, respetando las reglas de fusión (head exacto, merge commit con segundo padre igual al head aprobado). Roles: SC-Lead (bot de Grok) es el product lead y elige y prioriza; SC-PM (bot de Grok) orquesta en Orca; Claude define la arquitectura, revisa de forma independiente y hace el front con `/frontend-design`; Codex implementa y revisa en solo lectura lo que implementan Claude o sus subagentes. Termina el modo product lead del 18 nov. Sigue siendo exclusivo del PO: aceptar etapas (First Rally y First Match), cambiar `pullFullMm`, promover P0-calib-1, activar #32, cambiar umbrales o criterios, el pago de Apple y TestFlight, y la ficha de App Store.

Condición de las instalaciones, (pedido posterior del PO, 22 nov, vía SC-Lead, transmitido por SC-PM): SC-PM coordina con Rafael una ventana antes de cada build, Rafael conecta el iPhone y esa ventana es la autorización de esa instalación; no hace falta otro «sí» aparte. La cita sola no se lee como autorización general de instalaciones (revisión de Codex en #90).

## 22 nov 2026 — Modelos y límite de créditos

Texto literal del PO (transmitido por SC-PM):

«Otras reglas, cuando Claude le toca implementar código lo hace con modelo sonnet. Por otro lado, si se acaban los créditos de 5 horas. Nos detenemos hasta que vuelvan.»

Efecto: (1) cuando Claude implementa código, usa un modelo Sonnet; la arquitectura y la revisión siguen con Opus (precisión de SC-PM en el encargo). (2) Si se agota el límite de créditos de 5 horas de cualquier agente, se detiene todo hasta que se renueve: no se cambia de modelo ni se fuerza nada, y el trabajo queda registrado tal como esté.

## 22 nov 2026 — Delegación de los presets P1–P6 de #92

Texto literal del PO (22 nov, chat de SC-Lead; SC-PM verificó el texto en esa transcripción):

«Te doy el consentimiento para que puedas tomar la decisión. Iré adelantando lo de testflight quizás. Voy a ir viendo. Entonces vamos bien»

Efecto: las propuestas de preset P1 a P6 de la PR #92 (rival ante el golpe corto: espera, percepción, `ReactionS`, llegada en frenada, globo desde adelante y cobertura) las decide SC-Lead. Es una excepción acotada a la reserva de AGENTS §4. `pullFullMm`, P0-calib-1 y la aceptación de etapas siguen siendo de Rafael.

## 22 nov 2026 — Saque nuevo encendido por defecto (RAL-177)

El PO dijo tras probar los saques en `518f9c3`:

> «Los saques están buenos. Podríamos hacer esa mejora y dejarlo encendido»

Sobre encenderlo con la desviación medida, el PO dijo en el chat de SC-Lead:

> «Está bien la decisión. Igual hay que probar después con los usuarios reales. A si que todo bien.»

Se aprueba encender «Saque nuevo» por defecto sin recalibrar. Se acepta la desviación del Definidor de −5,1 pp en Medio y −5,5 pp en Difícil, y la caída de P+V del novato al devolver el saque del rival, de 97,5 % a 89,7 %. **Observación abierta:** revisar ambas cifras y la devolución del saque con los primeros usuarios reales de TestFlight. [Medición del 20 nov](2026-11-20-serve.md).

## 22 nov 2026 — Precisión del borde en ShotSolver (RAL-177)

El PO autorizó el cambio el 22 de noviembre de 2026 a las 23:03 (Chile, UTC−03), en el chat de SC-PM.

> «Sí, autorizo corregir la precisión del borde en ShotSolver para el saque nuevo»

La autorización de AGENTS §4 cubre igualar la precisión de los límites de pared de `ShotSolver` a la que usa P2. [PR #100](https://github.com/rafaallendes-boop/squash-clash/pull/100).

## 23 nov 2026 — Spec del rival ante el golpe corto (#92)

El PO autorizó el 23 de noviembre de 2026 a las 08:43 (Chile, UTC−03), en el chat de SC-PM. Lo transmitió SC-PM en el encargo a Claude.

> «para la spec del rival. Toma la mejor decisión con el project lead y no se traben por mi, así pueden seguir»

Efecto:

- Las decisiones de la spec de la PR #92 las toma Claude con SC-Lead, sin esperar al PO. Esto incluye incorporar el criterio de producto de SC-Lead de RAL-174 (camino B) y atender la revisión de Codex.
- La fusión sigue la autonomía del 22 nov (AGENTS §2/§7), sin «sí» por cada vez.
- No cambia lo exclusivo del PO: si M3 no vuelve con I2–I3, la decisión de umbrales es de Rafael. No se cambian umbrales, oráculos ni tolerancias existentes. `pullFullMm`, P0-calib-1 y la aceptación de etapas siguen siendo suyos.

## 23 nov 2026 — Margen temprano acotado en la recepción del saque (#106)

Texto literal del PO (Rafael, 16:33, chat de SC-PM), transmitido en `/Users/rafaallendes/sc-specs/impl-recepcion-b-acotada.txt`:

> «Sí, confirmo hasta 50 ms solo en mi recepción del saque y los anillos con «Espera el bote»».

Se autoriza medir 25 y 50 ms frente a la base, solo para el golpe temprano del humano al recibir el saque. La regla de SC-Lead (16:32), incorporada al encargo, elige el menor valor que mejore claramente la devolución del novato que toca sin romper N2; si ninguno pasa dentro de 50 ms, se detiene el trabajo. Se mantienen los umbrales, criterios y oráculos vigentes, y se informan M1 oficial, la señal secundaria, puntos, partidos y volea por nivel con n y fuente.

La continuación explícita de SC-PM en `/Users/rafaallendes/sc-specs/continua-106.txt` autoriza corregir el defecto del prototipo sin cambiar `ServeEarlyAllowance_LatencyCompensationIsAppliedOnce` ni su aserción; fija el borde inclusivo, con compensación de latencia una sola vez. Confirma que el margen incluye el golpe temprano de la recepción y conserva la volea opcional del saque en Fácil, Medio y Difícil. Los anillos y «Espera el bote» van en otra PR con Claude. La PR #106 lleva la medición, el margen elegido y las puertas completas; **no se fusiona** en este encargo. [Informe](2026-11-23-recepcion-b-acotada.md).

## 24 nov 2026 — Margen de 25 ms en la recepción del saque (#106)

Textos literales del PO (Rafael, chat de SC-PM), transmitidos por SC-PM:

> 23 nov 22:14, sobre corregir solo la jugada del fixture inválido sin tocar la aserción: «Si, pero has todo con Claude.»
>
> 24 nov 07:20: «Sí, acepto que M1 quede fuera de banda solo en la build de prueba con 50 ms.»
>
> 24 nov 09:38: «Vamos con 25 ms como me propones».
>
> 24 nov 12:07, directa en el chat de SC-PM, en respuesta a «¿Aceptas que M1 quede fuera de banda (93,80 %) solo en la build de prueba con 25 ms, igual que lo aceptaste con 50 ms?»: «Acepto la prueba que me mandó el lead»

La propuesta del 09:38 consistía en aplicar el protocolo fijado antes de medir (`docs/validation/2026-11-23-recepcion-b-protocolo.md`, `b4cccbd`), cuya regla de elección da 25 ms: N2 frente a la base actual medida, con un máximo de 1,40 pp, y una mejora clara del novato que toca. El valor por defecto pasa a 25 ms con la medición existente, sin volver a medir y sin cambiar umbrales ni criterios. La aceptación de M1 de las 07:20 se refería a 50 ms. **Con la respuesta de las 12:07, M1 con 25 ms en Medio, 93,80 % (3615/3854), fuera de 80–90, queda aceptado SOLO para la build de prueba.** El criterio no cambia y no se acepta ninguna etapa. AGENTS §7 no se edita: la decisión para builds que no sean de prueba (TestFlight o pública) sigue pendiente del PO. [Informe](2026-11-23-recepcion-b-acotada.md).

## 25 nov 2026 — Tope de largo de 8,5 m en la guardia «Drive adelante»

Texto literal del PO (Rafael, 10:43, chat de SC-PM), transmitido en `/Users/rafaallendes/sc-specs/set9-tope-largo.txt`:

> «Sí, tope de largo a 8,5 m»

Responde a la opción 1 del diagnóstico del 25 nov ([informe](2026-11-25-golpe-adelante-largo.md)). Autoriza cambiar la definición de éxito de la guardia del 20 nov (`docs/superpowers/specs/2026-11-20-front-deep-drive-design.md`) y agregar ese umbral: el primer bote cae en z ≤ 8,5 m y la pelota no toca antes el vidrio de atrás. **No autoriza ningún otro cambio de umbral o criterio**: S1, S3a, `pullFullMm`, los defaults y los hashes de AGENTS §5 no cambian. El choque S1–guardia (opción 2) y la potencia (opción 3) siguen pendientes del PO.

## 4 dic 2026 — Guarda de métricas de «Tus puntos» (#144, RAL-191 PR 3)

Texto literal del PO (Rafael, chat con Claude, 5 dic), en respuesta a «¿Autorizaste el 4 dic las máscaras y la tolerancia de 1e-6 ms de la guarda de #144?»:

> «Sí, lo autoricé»

Confirma la autorización del 4 dic que solo constaba en el cuerpo de la PR #144. El texto del criterio (e) de la spec (`docs/superpowers/specs/2026-12-02-tarjeta-compacta-saludo.md` §5) no cambia; cambia cómo lo compara el test nuevo `ZPointSummaryTests`, porque dos corridas nunca comparten el reloj real: ignora solo `ts`, `matchId`, `durationSeconds` de `match-end`, los campos de reloj de pared (`*Real`, `*AtReal`) y los costos (`*CostMs`), y compara `DeltaMs`, `OrderAgeMs` y `QuantizationErrorMsSigned` con tolerancia de 1e-6 ms. Nombres, orden, cantidad de líneas y el resto de los valores se comparan exactos. Alcance, según la revisión: la guarda compara `ExtendedCardOn` apagado frente a encendido en la misma build, así que vigila lo que se muestra y no el conteo interno. No autoriza ningún otro cambio de umbral, criterio ni test existente.

## 5 dic 2026 — «Entrena tu golpe» PR 3: adenda y excepción de test

El PO (Rafael, chat con Claude, 5 dic) respondió las preguntas de §8 de la adenda `docs/superpowers/specs/2026-12-05-entrena-tu-golpe-pr3.md` eligiendo la opción recomendada en cada una:

> Q1: «Autorizo :562-564»; Q2: «Pelota 3 de 12»; Q3: «Las cinco, incluso en 0»; Q4: «Todas, también cortadas»

**Q1** autoriza una sola excepción a «tests existentes sin editar»: `Assets/SquashClash/Tests/PlayMode/ZShotDrillMenuTests.cs:562-564` (`AssertEnd`) pasa a comparar solo las tres primeras etiquetas de `drill-end-card`, en orden. Las aserciones por nombre (`:565-570`) no cambian. No autoriza ningún otro cambio de umbral, criterio ni test existente.

## 5 dic 2026 — Decisiones para la primera build de TestFlight

El PO (Rafael, chat con Claude, 5 dic) eligió la opción recomendada en las cuatro preguntas:

> «Abierta en TestFlight»; «Visible en TestFlight»; «Solo internos»; «GitHub Pages del repo»

**Alcance.** Rige para TestFlight. Antes del App Store se vuelve a decidir si se cierra Documents y si se oculta la versión.
- **Documents:** `UIFileSharingEnabled` y `LSSupportsOpeningDocumentsInPlace` siguen en `true`. La política de privacidad lo dice.
- **Versión:** la versión del menú (`menu-build`) sigue visible.
- **Probadores:** la primera ronda es solo interna, sin Beta App Review.
- **Política y soporte:** se publican en GitHub Pages, desde la rama `gh-pages`. Activar Pages queda a cargo del PO.

Nada de esto cambia el código, los umbrales ni los criterios.

## 5 dic 2026 — «Entrena tu golpe» PR 4: récord por tanda

El PO (Rafael, chat con Claude, 5 dic) respondió las preguntas de la adenda `docs/superpowers/specs/2026-12-05-entrena-tu-golpe-pr4.md` con la opción recomendada en cada una:

> «Más «Perfecto»»; «Siempre»; «Solo las terminadas»; «Una fila para las dos»

No autoriza ningún cambio en tests existentes, umbrales ni criterios.

## 5 y 6 dic 2026 — Repetición del mejor punto: respuestas a la spec (#143)

El PO (Rafael, chat con Claude) respondió las preguntas de `docs/superpowers/specs/2026-12-04-repeticion-mejor-punto.md` §7.
- **Q1–Q8 (5 dic):** eligió la opción recomendada en cada una. El detalle está en el §8 de la spec.
- **Q9 (6 dic):** el 5 dic no la había marcado. El 6 dic la respondió así:

> «Si fuera de alcance»

Exportar o compartir la repetición como video queda fuera de alcance. Nada de esto cambia umbrales ni criterios, ni autoriza fusiones o instalaciones fuera de AGENTS §2 y §8.

## 6 dic 2026 — Arnés de la prueba (a) de la repetición y fusión de #158

El PO (Rafael, 6 dic, vía SC-Lead) respondió así sobre la prueba (a) de `ZReplayRecorderTests` y la fusión de #158 (repetición del mejor punto PR 3, `ReplayRecorder` sin interfaz):

1. **10:07** — «Sí, autorizo tocar el arnés de la prueba (a) en un PR aparte, sin cambiar el criterio».
   - Alcance: solo el arnés heredado de la prueba (a) (`Assets/SquashClash/Tests/PlayMode/ZPointReactionPoseTests.cs`), con el mismo origen de reloj en ambos brazos, en un PR aparte, sin cambiar criterio ni umbrales.
   - **Quedó sin efecto en la práctica:** se detuvo porque el origen de reloj de cada lanzamiento se lee en producción (`BallSimulationHost.BeginShotLaunch`, `Runtime/Ball/BallSimulationHost.Shot.cs:52-53`), de modo que fijarlo en el arnés no bastaba sin tocar producción, y no se tocó el arnés (ver la cita 4).
2. **12:00** — «Sí, corre check-release una vez más sobre a563c51; si falla, se detiene».
   - Alcance: una sola corrida de `scripts/check-release.sh` sobre el código `a563c51` de #158, después de un fallo de la herramienta (segmentation fault del compilador Burst en la exportación prod, build 1454).
   - Resultado: EXIT 0, dev y prod build 1455.
3. **12:00** — «Sí, si check-release sale verde fusionen #158».
   - Alcance: fusionar #158 solo con ese check-release verde, con las reglas de fusión de AGENTS §2 (`--match-head-commit`, segundo padre = head aprobado).
   - Resultado: fusionada, merge commit `efdb36e55f8b52a1491b4425e710e7cfa588d7b2`, padres `2ea473c23d999198eabf9d79272429ada7f0c47a` y `987b2ddaaeca7c76aaef23680901db9cb89bf433`. El head aprobado tiene el código de `a563c51`; el head cambió respecto del que revisó Codex, `c65133b`, solo por evidencia.
4. **12:00** — «No toquen producción; dejen documentado el ruido de la prueba (a)».
   - Alcance: **deja sin efecto la costura de producción** que se había propuesto (`public Func<double> ReadRealTime{get;set;}` en `BallSimulationHost`, usada en `BeginShotLaunch` y `Update`). No se toca producción, ni el arnés de (a) ni su criterio.
   - El ruido queda documentado en AGENTS.md §6 y en [el informe de la repetición](2026-12-06-repeticion-pr3.md#ruido-conocido-de-la-prueba-a): como diferencia observada (≈1,4e-11 ms en `DeltaMs`) y con el redondeo del reloj real del arnés heredado como **hipótesis**, no como causa demostrada.

Nada de esto cambia umbrales, criterios ni hashes, ni autoriza otras fusiones o instalaciones fuera de AGENTS §2 y §8.

## 6 dic 2026 — Fusión de #105, cierre de #104, #101 y #81, y arreglo de #126

El PO (Rafael, 6 dic 12:44 Chile, vía SC-Lead) dijo, textual:

1. **12:44** — «Arreglen #126 y fusíonenla».
   - Alcance: arreglar y fusionar [#126](https://github.com/rafaallendes-boop/squash-clash/pull/126). Esta cita no cambia criterios, umbrales ni tests de su spec. La fusión sigue AGENTS §2 (revisión aprobada, puertas verdes, `--match-head-commit`).
2. **12:44** — «Sí, fusionen #105 y cierren #104, #101 y #81 dejando las ramas».
   - Alcance: fusionar [#105](https://github.com/rafaallendes-boop/squash-clash/pull/105) (solo documentación: diagnóstico de la recepción del saque) con las reglas de fusión de AGENTS §2 (`--match-head-commit`, segundo padre = head aprobado). Cerrar [#104](https://github.com/rafaallendes-boop/squash-clash/pull/104), [#101](https://github.com/rafaallendes-boop/squash-clash/pull/101) y [#81](https://github.com/rafaallendes-boop/squash-clash/pull/81) **sin borrar las ramas**.
   - Resultado: #105 fusionada el 6 dic 12:47 Chile, merge commit `6ef35308ba926e2e89bcce9a6fc877778f0b2826`, padres `65aea8141ea270ac7334b3a6616d6ec2fd2f9d49` y `968126f13260510b4d2c482d9db5ebb1b4d35975`. #104, #101 y #81 cerradas el 6 dic 12:48 Chile, con un comentario que cita esta decisión. Las ramas se conservan: `feat/vs-plate` (`2f9ec7422c94c2ebdce8dae44aee36385f511aaa`), `feat/rival-short-i2i3` (`38a087a9f71ffb12c5ac7c3ae5deff5abae0656e`) y `claude/g1-a2-d1` (`315be3b5e45d541419c177b4ebbcb5c3bf50670a`). También se conserva `docs/recepcion-saque` (`968126f13260510b4d2c482d9db5ebb1b4d35975`).

Nada de esto cambia umbrales, criterios ni hashes, ni autoriza instalaciones fuera de AGENTS §8.

## 6 dic 2026 — Interpretación del criterio de métricas de la repetición PR 4 (§5.4) — decisión de SC-Lead, no del PO

**Esto NO es una aprobación literal del PO.** Es una decisión de SC-Lead (13:19, 6 dic), tomada bajo una delegación que SC-Lead reportó. SC-PM no verificó esa cita.

- **Qué se decidió:** SC-Lead eligió la opción (a) de la pregunta abierta del hallazgo 4 de la revisión de #159. El criterio «reproducir no cambia las líneas de métricas» se aplica a la reproducción misma; los botones DEV de repetición siguen pasando por `DevControlLog` y escriben sus dos líneas `dev-control`.
- **Delegación citada por SC-Lead:** Rafael, 12:56, textual según SC-Lead: «anda avanzado y tomando decisiones por mí hoy. Te doy mi consentimiento». SC-PM no la verificó.
- **Alcance:** el texto del criterio en §5.4 de `docs/superpowers/specs/2026-12-04-repeticion-mejor-punto.md` no cambia; una nota bajo el punto 4 de §5 aclara lo anterior. Evidencia: el test existente `FromTheDevButtons_TheOnlyMetricsAreTheTwoDevControlLinesOfEachClick` (cada clic agrega exactamente dos líneas `dev-control`; reproducir o cortar no agrega ninguna) y los de aislamiento sobre la API.
- **Límites:** no autoriza cambios de código, umbrales ni criterios, ni fusiones ni instalaciones fuera de AGENTS §2 y §8.

## 6 dic 2026 — Layout del botón de la repetición (PR 5) — decisión de SC-Lead, no del PO

**Esto NO es una aprobación literal del PO.** Es una decisión de SC-Lead (6 dic, 16:15), tomada bajo una delegación que SC-Lead reportó. SC-PM no verificó esa cita.

- **Qué se decidió:** se respeta la spec de la tarjeta compacta (`docs/superpowers/specs/2026-12-02-tarjeta-compacta-saludo.md:134–135`): el botón «Ver repetición» no debe tapar cuerpos. Si no cabe en la tarjeta, va como píldora compacta fuera de ella, en una franja libre. SC-Lead dejó abierta la omisión del botón solo para el caso de que no cupiera ninguna píldora; **esa omisión NO se implementó ni se decidió**. SC-PM pidió la variante que cumple las dos specs: la píldora fuera de la tarjeta (línea propia, §8.3 de la spec de la repetición) y la tarjeta sin esa fila, con los mismos tamaños que en `main`.
- **Delegación citada por SC-Lead:** Rafael, 12:56, textual según SC-Lead: «anda avanzado y tomando decisiones por mí hoy. Te doy mi consentimiento». SC-PM no la verificó.
- **Alcance:** no cambia tamaños, umbrales ni criterios de la tarjeta compacta. Omitir el botón en algún caso es una opción que SC-Lead dejó abierta, no una decisión: no se implementó ni se decidió (lo decide Rafael) y solo aplicaría si no cupiera ninguna píldora; el paso 0 midió que cabe en todos los casos (franja libre de 203–265 u frente a los 44 u necesarios). No autoriza fusiones ni instalaciones fuera de AGENTS §2 y §8.
- **Evidencia:** `docs/validation/evidence/2026-12-06-repeticion-pr5/measure2/`, `red3/`, `green3/` y el informe `docs/reviews/2026-12-06-repeticion-pr5.md`.

## 6 dic 2026 — #161 (repetición PR 5): reintento de EditMode — sí literal de Rafael, retransmitido por SC-Lead

- **Pregunta:** «¿Corro EditMode una vez más sobre #161 (92544dc)?». La corrida de EditMode sobre `92544dc` dio 1260/1261: falló `SquashClash.Core.Tests.Spike.SpikeRunTests.Benchmark_DiscardsWarmup` («Expected: less than 1 But was: 2.5148»), un benchmark de reloj real sin relación visible con la PR; la causa no está demostrada. AGENTS:23 prohíbe reintentar para obtener Pass sin autorización.
- **Respuesta literal de Rafael** (6 dic, 18:15 Chile, retransmitida literalmente por SC-Lead): «Dale nomás y extiende el caffeinate», y luego «La idea es dejar todo crrrado».
- **Alcance:** **una sola** corrida de EditMode sobre el head `92544dce5f3d952894b5ac75eb52e6cc1348f56d` (o el que lo siga con solo documentación), con el Mac sin otra carga. Si falla, se detiene y no se fusiona. No autoriza cambios de código, umbrales ni criterios. La fusión de #161 sigue los gates de AGENTS §2.
- **Resultado:** EditMode 1261/1261 (0 fallas, 0 omitidas), una sola corrida sobre `9c5d3c5` (head final de #161), terminada 18:20 Chile (6 dic); `Benchmark_DiscardsWarmup` pasó. #161 se fusionó con el merge `930686646b0e01f196b9993eb570168a483c6782` (6 dic 18:22:48 Chile). Evidencia en `docs/validation/evidence/2026-12-06-repeticion-pr5/gates3/`. La causa de la falla anterior sigue sin demostrarse.

## 6 dic 2026 — Fusión de #162 (registro de #161 en AGENTS §6) — decisión de SC-Lead, no del PO

**Esto NO es una aprobación literal del PO sobre #162.** Es una decisión de SC-Lead (6 dic, noche), tomada bajo una delegación que SC-Lead reportó. SC-PM no verificó la cita de las 12:56.

- **Qué se decidió:** fusionar [#162](https://github.com/rafaallendes-boop/squash-clash/pull/162), que solo documenta lo ocurrido con #161 (el reintento de EditMode autorizado por Rafael, su resultado y el sha del merge) en AGENTS §6, en la evidencia `gates3/` y en este registro.
- **Delegación citada por SC-Lead:** Rafael, 6 dic 12:56, textual según SC-Lead: «anda avanzado y tomando decisiones por mí hoy. Te doy mi consentimiento». SC-Lead también citó, como contexto del día, la frase de Rafael del 6 dic 18:15: «La idea es dejar todo crrrado» (esa cita ya está registrada arriba como sí literal para el reintento de EditMode, no como un sí sobre #162).
- **Alcance:** no cambia reglas, umbrales, tolerancias ni criterios de AGENTS. No autoriza reintentos de puertas en general ni instalaciones fuera de AGENTS §2 y §8.

## 7 dic 2026 — «Jugar sin escalas» (spec #164, P1–P7) y fusión de #163 — sí literal de Rafael, retransmitido por SC-Lead

- **Pregunta** (en el chat de SC-Lead, `t358s1410`; el contenido exacto de la pregunta es el que SC-Lead retransmitió a SC-PM, que no vio el chat): dos cosas en una. (1) Aprobar la spec [#164](https://github.com/rafaallendes-boop/squash-clash/pull/164) «Jugar sin escalas» con sus siete preguntas P1–P7 (spec §8, cada una con su recomendación). (2) Fusionar [#163](https://github.com/rafaallendes-boop/squash-clash/pull/163), que solo registra en AGENTS §6 la instalación de la build 1523.
- **Respuesta literal de Rafael** (7 dic, 12:54 Chile, retransmitida por SC-Lead): «si».
- **Alcance:** según SC-Lead, ese «si» responde a las dos cosas: la aprobación de la spec #164 con P1–P7 y la fusión de #163. **No** autoriza fusionar la implementación de #164 (eso exige un sí explícito aparte, AGENTS §2), ni cambios a la spec, umbrales o criterios (hoy no hay delegación; cualquier cambio va a Rafael), ni nuevas instalaciones en el iPhone. Es la única cita de Rafael registrada aquí para este paso; SC-PM no vio el chat original.
- **Resultado:** ver el merge de #163 en el registro de AGENTS §6 y el seguimiento de #164.

## 7 dic 2026 — Fusión de #164 («Jugar sin escalas», SP-53) e instalación — sí literal de Rafael, retransmitido por SC-Lead

- **Pregunta** (tal como SC-Lead la retransmitió a SC-PM): «¿Fusiono #164 (head ba9a1a4) e instalo la build en tu iPhone cuando lo conectes?».
- **Respuesta literal de Rafael** (7 dic, 14:25 Chile, retransmitida por SC-Lead): «Sí, fusiona #164 e instala cuando conecte el iPhone».
- **Alcance:** fusionar [#164](https://github.com/rafaallendes-boop/squash-clash/pull/164) con el head probado `ba9a1a48531d619f16b261427d4f0dce2088c2ce`, y abrir la ventana §8 de instalación cuando Rafael conecte y desbloquee el iPhone. No cambia la spec, umbrales ni criterios (hoy no hay delegación) y no autoriza instalar con el iPhone sin conectar.
- **Resultado:** #164 fusionada el 7 dic (14:27 Chile) con el merge `bece243c6f231ec6bac5434f17d6f278237f5ea2`; primer padre `b7ffd4f2ae891e3e63a567a4c877da204727df1e`, segundo padre `ba9a1a48531d619f16b261427d4f0dce2088c2ce` (el head aprobado y probado). Puertas sobre ese head: EditMode 1261/1261, PlayMode 1380/1380, check-release OK (build 1538); AutoQA mvp no aplica. Evidencia en `docs/validation/evidence/2026-12-07-jugar-sin-escalas/gates/`. Instalación: ver el registro de AGENTS §6 cuando ocurra (al cierre de este registro, esperando el iPhone conectado y desbloqueado).

## 7 dic 2026 — Spec de la repetición PR 6 (#166, P1–P13) y fusión de #165 — sí literales de Rafael, retransmitidos por SC-Lead

- **Preguntas** (widget `t361s1424`; el texto exacto es el que SC-Lead retransmitió a SC-PM, que no vio el widget): (1) aprobar la spec [#166](https://github.com/rafaallendes-boop/squash-clash/pull/166) «Repetición PR 6 (SP-54): cámara lenta automática en el golpe final» con sus preguntas P1–P13 (spec §9, cada una con su recomendación); (2) fusionar [#165](https://github.com/rafaallendes-boop/squash-clash/pull/165), que solo registra en docs el sí de la fusión de #164, el merge `bece243` y la evidencia de sus puertas.
- **Respuestas literales de Rafael** (7 dic, 14:57 Chile, retransmitidas por SC-Lead): (1) «Sí, apruebo la spec #166 con P1–P13». (2) «Sí, fusiona #165».
- **Alcance de (1):** la spec de #166 en su head `e9ca0e810f84b465156e0b64fa72b57e32e87d0c`, con las recomendaciones de P1a a P13 tal como están escritas (entre ellas: 0,5×, inicio 0,5 s antes del último golpe tuyo aplicado, tope de 2,0 s, sin cambios en la línea `replay`, el botón manual manda). Autoriza empezar RED. **No** autoriza fusionar la implementación de #166 (eso exige un sí explícito aparte, AGENTS §2), ni cambiar la spec, umbrales o criterios (hoy no hay delegación), ni instalar fuera de AGENTS §8.
- **Alcance de (2):** solo la fusión de #165 (documentación).

## 7 dic 2026 — Repetición PR 6 (#166): b13b sobre el tramo retenido, reflexión en b10–b12 y corrida de las puertas — sí literales de Rafael, retransmitidos por SC-Lead

- **Preguntas** (widget `t362s1432`; el texto es el que SC-Lead retransmitió a SC-PM, que no vio el widget): (1) aceptar que b13b se pruebe sobre el tramo retenido del punto; (2) aceptar que b10–b12 usen reflexión sobre `autopilotSeen`, sin costura en producción; (3) correr las puertas una vez sobre `4bd0891`.
- **Respuestas literales de Rafael** (7 dic, 21:35 Chile, retransmitidas por SC-Lead): (1) «Sí, acepto que b13b se pruebe sobre el tramo retenido». (2) «Sí, acepto reflexión en b10–b12». (3) «Sí, corre las puertas una vez sobre 4bd0891».
- **Alcance:** (1) y (2) aceptan la evidencia y el método de los tests nuevos de #166 en el head `4bd089133d8f66d71d42759b04a7175d36b3b9c0`; no cambian la spec aprobada ni sus criterios. (3) autoriza **una sola** corrida de las puertas (EditMode, PlayMode, check-release) sobre ese head. Nada de esto autoriza fusionar #166, ni esta PR de documentación, ni instalar (hoy no hay delegación).
- **Resultado:** ver el comentario de resultados en #166 y el checkpoint de la PR 6.

## 7 dic 2026, 22:09 — Fusión de #166 y #167 e instalación de la cámara lenta — sí literal de Rafael, retransmitido por SC-Lead

- **Respuesta literal de Rafael** (7 dic, 22:09 Chile, widget `t363s1441`, retransmitida por SC-Lead): «Sí, fusiona #166 y #167 e instala la cámara lenta».
- **Alcance:** fusionar [#166](https://github.com/rafaallendes-boop/squash-clash/pull/166) (Repetición PR 6, cámara lenta automática; head aprobado y probado `4bd089133d8f66d71d42759b04a7175d36b3b9c0`) y [#167](https://github.com/rafaallendes-boop/squash-clash/pull/167) (registro de documentación; head `ff87ab8d689d5f0e89abc52dcc7406aace772853`), e instalar en el iPhone una build del main resultante (AGENTS §8). No cambia la spec, umbrales ni criterios.
- **Resultado de las fusiones:** #166 → merge `ca09e393a6d25aa207d236f9730222514c77cac3` (1.er padre `da55571`, 2.º padre `4bd0891`). #167 → merge `923a48e33e10240a390f22cb3a7f287de61ce5c1` (1.er padre `ca09e39`, 2.º padre `ff87ab8`). main = `923a48e`.
- **Instalación:** ver `sc-briefs/2026-12-07-install-da55571-resultado.md` y el resultado de la instalación de `923a48e`.

## 8 dic 2026, 11:01 — Fusión de #168 — sí literal de Rafael, retransmitido por SC-Lead

- **Respuesta literal de Rafael** (8 dic, 11:01 Chile, widget `t367s1459`, retransmitida por SC-Lead): «Sí, fusiona #168».
- **Alcance:** solo la fusión de [#168](https://github.com/rafaallendes-boop/squash-clash/pull/168) (registro de documentación del sí del 7 dic, 22:09). No autoriza instalar ni cambia ninguna spec, umbral o criterio.

## 8 dic 2026 — Criterio de SP-56 (el rombo del objetivo durante la repetición) — decisión DELEGADA a SC-Lead, NO es un sí literal de Rafael

- **Reporte de Rafael** (7 dic, 22:14 Chile, build `da55571`): «La repetición final del punto quedó con el rombo amarillo al final pegado».
- **Delegación** (8 dic, 11:02 Chile, literal de Rafael, retransmitido por SC-Lead): «Hoy puedes tomar decisiones por mi». Bajo ella, SC-Lead aprobó el criterio el 8 dic. **Rafael no dijo este criterio con sus palabras: es una decisión de SC-Lead bajo una delegación que SC-Lead reportó y que SC-PM no verificó.**
- **Criterio aprobado por SC-Lead:** «durante la repetición no se ve el marcador del objetivo del juego en vivo, y al salir vuelve a como estaba».
- **Alcance:** solo vista (`AimReticleView` y `ReplayPlayer`); spec `docs/superpowers/specs/2026-12-08-rombo-repeticion.md`. No toca física, timing, `RallyParams`, presets ni los hashes de AGENTS §5. No autoriza fusionar el PR ni instalar.


## 8 dic 2026 — Fusión e instalación de #169 (SP-56, rombo del objetivo en la repetición) — decisión DELEGADA a SC-Lead, NO es un sí literal de Rafael

- **Delegación** (8 dic, 11:02 Chile, literal de Rafael a SC-Lead): «Hoy puedes tomar decisiones por mi». SC-Lead la verificó en el chat de Rafael.
- **Decisión de SC-Lead (delegada):** «Fusiona #169 solo si el head sigue siendo bb63dc5 y las puertas siguen en verde, e instálalo con el §8 y el chequeo byte a byte cuando el iPhone esté desbloqueado. Las observaciones de Codex sobre el origen de cada corrida en los README van en el PR de docs del registro, sin mover el head de código.» **No es un sí literal de Rafael.**
- **Condiciones comprobadas:** head de [#169](https://github.com/rafaallendes-boop/squash-clash/pull/169) `bb63dc5f65a7a557c861df6b8e4ba4aeb83e5721` (sin cambios); puertas corridas una vez sobre ese head: EditMode 1270/1270, PlayMode 1402/1402, check-release OK. Revisión de Codex: APROBADO CON OBSERVACIONES.
- **Resultado de la fusión:** #169 → merge `796b780fe50e78e235dff0a0691624eccbfa1ff3` (1.er padre `5dfdbef`, 2.º padre `bb63dc5`). main = `796b780`.


## 8 dic 2026, 11:40 — Delegación ampliada — sí literal de Rafael a SC-Lead

- **Respuesta literal de Rafael** (8 dic, 11:40 Chile, en su chat con SC-Lead): «hoy día tú puedes tomar todas las decisiones, eh, por mí, y y así podemos avanzar de manera más expedita».
- **Alcance (según SC-Lead):** hoy SC-Lead también decide presets, `RallyParams`, hashes, criterios, umbrales y repeticiones de puertas. Toda decisión bajo esta delegación se registra como **DELEGADA a SC-Lead**, no como sí literal de Rafael.
- **Sigue siendo de Rafael:** la aceptación de First Rally y First Match.

## 8 dic 2026, 11:39 — Cambio de plan: una sola build al final del día — decisión de SC-Lead (delegada)

- **Cambio de plan (SC-Lead, 11:39 Chile):** #169 no se instala por sí solo. Hoy hay una sola build grande al final, con todo lo fusionado junto. No es un sí literal de Rafael.
- **Efecto:** la instalación de #169 queda cubierta por esa build final.

## 8 dic 2026 — SP-58: fusión de #171 y saque globo P1b (D1 y D2) — decisiones DELEGADAS a SC-Lead, NO son un sí literal de Rafael

- **Delegación** (8 dic, 11:40 Chile, literal de Rafael a SC-Lead): «hoy día tú puedes tomar todas las decisiones, eh, por mí, y y así podemos avanzar de manera más expedita». Bajo ella SC-Lead decidió el 8 dic, 12:08. **Rafael no dijo estas decisiones con sus palabras: son decisiones de SC-Lead bajo una delegación que SC-Lead reportó y que Claude no verificó.**
- **D1 (fusión de #171):** SC-Lead decide fusionar #171. Ya la fusionó SC-PM: merge `ff40473d8693aa09b1aed85ac13dbbc653259fbb`, 2.º padre `10ea7d827643aa39508978d0d8d4bd68718b43fb`. #172 (diagnóstico) también está fusionado: `4c4a3cc6c86f985c64c34ade6383ec87b3898554`, 2.º padre `b6c963b7770ef0268e4bbc56c8f58d18af29ad2d`.
- **D2 (P1b, con criterios):** implementar el saque globo P1b: mismas miras que P1 a 13,0 m/s, derecho (3,60; 4,40; 13,0) e izquierdo (2,80; 4,40; 13,0). Orden de respaldo fijado antes de medir: **P1b → P1 (13,5 m/s) → P2**; solo se pasa a la siguiente si la opción falla los criterios nuevos en Unity (EditMode), con la evidencia guardada.
- **Criterios nuevos** (reemplazan `ServeTests.cs:40` y `:50`; redacción exacta de SC-Lead): «el segundo bote queda a ≤ 0,5 m de la pared de fondo en los dos cuadros de saque, y la pelota no toca el vidrio antes del segundo bote». Más una guarda de legalidad (el saque queda sobre la línea de saque y cae dentro del cuadro de servicio) y el mínimo M3 (bote z ≥ 7,5).
- **Alcance:** solo campos `ServeKindLob*` de `RallyParams`, sus hashes y las pruebas que los fijan. Prohibido: defaults `207da8f2c636`, SimulationKey `166a96e319c7`, el margen de 25 ms, la física general, `DefaultPreset.json` y `BallSimulationHost`. No autoriza fusionar ni instalar. Spec: `docs/superpowers/specs/2026-12-08-saque-globo-p1b.md`.

## 8 dic 2026, 11:20 — «Recepción del saque» (SP-57, #170): P1–P9 — decisión de SC-Lead, DELEGADA

**Esto NO es una aprobación literal del PO.** Son decisiones de SC-Lead (8 dic, 11:20), **DELEGADAS a SC-Lead** por Rafael, 8 dic 11:02, literal según el brief de SC-PM: «Hoy puedes tomar decisiones por mi». SC-PM transmitió las decisiones en la adenda de la ronda 2 de la spec.

- **Qué se decidió** sobre la spec `docs/superpowers/specs/2026-12-08-recepcion-del-saque.md` (§9 y §10):
  - **P1 (i):** el saque real, lanzado como una pelota de práctica, con el jugador quieto donde golpeará;
  - **P2 (i):** solo el bote; la volea sobre el saque queda para una v2;
  - **P3 (i):** el margen de 25 ms del partido, por el setter que ya existe;
  - **P4, excepción (D):** 8 pelotas, 2 de cada tipo, en un orden fijo que alterna cuadro y tipo, sin dos saques iguales seguidos: derecha globo, izquierda rápido, derecha rápido, izquierda globo, y esa secuencia se repite una vez. Determinista. Se aparta de «dos seguidas» de P3 de la spec del modo (`2026-12-01-entrena-tu-golpe.md`) y conserva el orden fijo;
  - **P5 (i):** «Recepción»; (ii) «Saque» solo si no cabe en el SE;
  - **P6 (i):** solo las líneas exactas `ShotDrillTests.cs:18`, `ZShotDrillMenuTests.cs:96` y `:100`, `ZDrillRecordsTests.cs:239`, `:241`, `:243` y `:253`, y `ZDrillRecordsLayoutTests.cs:64`, sin cambiar lo que afirma ningún otro test;
  - **P7 (i):** el récord es el mayor número de «Perfecto»;
  - **P8 (i):** el rival quieto en el cuadro de saque;
  - **P9 (i):** con «Saque nuevo» apagado en DEV, la tanda siempre usa el saque nuevo (los cuatro saques tipados).
- **Alcance:** la spec en la rama `sc/recepcion-saque` (PR [#170](https://github.com/rafaallendes-boop/squash-clash/pull/170)), ronda 2. No cambia umbrales ni criterios aprobados de otras specs, ni el margen de 25 ms, `RallyParams`, presets ni los hashes de AGENTS §5. No acepta etapas ni autoriza fusiones o instalaciones fuera de AGENTS §2 y §8. La implementación espera la revisión de Codex de la ronda 2.
- **No se duplica aquí** el sí de Rafael de las 11:01 («Sí, fusiona #168»): lo registra la rama `sc/rombo-repeticion` (SP-56).

## 8 dic 2026, ~11:57 — SP-57 (#170): fallo de la primera pelota, opción (a) — decisión de SC-Lead, DELEGADA

**Esto NO es una aprobación literal del PO.** Es una decisión de SC-Lead, **DELEGADA a SC-Lead** por Rafael, 8 dic 11:02 («Hoy puedes tomar decisiones por mi»). SC-PM la recibió hacia las 11:57 (hora de Chile); SC-Lead la retransmitió con la referencia «Rafael 8 dic 11:40». Atiende el hallazgo 9 de la revisión de Codex sobre `9c584f4` (si falla la primera pelota, el jugador queda en la cancha sin salida en prod).

- **Decisión:** opción (a), recomendada por SC-PM, arreglada en el `StartDrill` compartido. Si falla la primera pelota, al «Empezar» o al «Repetir» de cualquier tanda, el jugador vuelve al selector con el aviso existente (`drills-error`) y «Volver» disponible. No se agrega texto de juego. Queda en la spec `docs/superpowers/specs/2026-12-08-recepcion-del-saque.md` como P10 (§3.3, §4 (f) y (k), §6, §9 y §10).
- **Condiciones:**
  1. un RED para ese caso de fallo en Drive, Volea y Recepción (tests nuevos);
  2. el camino normal de Drive y Volea no cambia: se comprueba con sus tests actuales en verde y sin editarlos (fuera de las líneas de P6);
  3. nadie puede quedar atascado en prod (criterio explícito y verificable).
- **Alcance:** cambia levemente Drive y Volea, solo en ese caso de fallo. No cambia P1–P9, umbrales, criterios aprobados de otras specs, el margen de 25 ms, `RallyParams`, presets ni los hashes de AGENTS §5. No acepta etapas ni autoriza fusiones o instalaciones fuera de AGENTS §2 y §8. La implementación espera la revisión de Codex de la ronda 5.
- **No se duplica aquí** el sí de Rafael de las 11:01 («Sí, fusiona #168»).

## 8 dic 2026, 21:19 — SP-57 (#170): margen de la fila de «Tus récords» y fusión — decisiones de SC-Lead, DELEGADAS

**Esto NO es una aprobación literal del PO.** Son decisiones de SC-Lead, **DELEGADAS a SC-Lead** por Rafael, 8 dic 11:40 («hoy día tú puedes tomar todas las decisiones, eh, por mí»). SC-Lead las dio el 8 dic a las 21:19 (hora de Chile), para usarlas antes de medianoche. SC-PM las transmitió en su brief de las 21:20.

- **Q1:** sí. `.sc-records-value` pasa de `margin-bottom` 8 px a 4 px en `Hud.uss`, en todas las filas de «Tus récords». El nombre «Recepción» se queda (no se aplica P5 (ii)).
- **Q2:** sí, fusionar #170 en el head `3a5ff8d94bd06790439e11ea8c72466853bf9ff8`, siempre que ese head solo agregue evidencia sobre el head probado `1e214b1b8fa6827cb386339d0846bb5d6ebaa0ef` y valgan las puertas corridas sobre `1e214b1`: EditMode 1289/1289, PlayMode 1451/1451, check-release OK, AutoQA mvp PASS 102/102 y AutoQA mvp `--suite volley` PASS 102/102.
- **Revisión de código de Codex, ronda 3:** APROBADO, salvo el hallazgo 1 (`Hud.uss`), que resuelve Q1.
- **Alcance:** no acepta etapas ni autoriza builds ni instalaciones: esas esperan mañana el sí propio de Rafael (§8 de AGENTS).

## 9 dic 2026, 10:08 — Renovar el perfil y reinstalar la 1606, fusión de #175 y fusión de #174 con tope de 60 s — SÍ LITERALES de Rafael

**Estos SÍ son sí literales de Rafael**, no decisiones delegadas: hoy no hay delegación vigente. Rafael los respondió él mismo en un formulario (widget) el 9 dic a las 10:08 (hora de Chile). SC-PM los registra tal como los recibió.

- **Texto literal de Rafael:**
  1. «Sí, renueva el perfil ahora (opción B) y reinstala la 1606»
  2. «Sí, fusiona #175»
  3. «Sí, fusiona #174 y acepto el tope de 60 s»
- **Resultado del sí 2 (#175, «docs: AGENTS registra build 1606, P1b en main y firma 9 dic»):** fusionada el 9 dic a las 10:10:56 (hora de Chile) en `3aeb9fe45d2d0322d11edc73a6e665209a6b0cea`, con `--match-head-commit`. 1.er padre `08f17eb9004296276e28fadfed7bc104ee80d6b9`; 2.º padre `356aa061b93ff3b9479a716004f05597ff3433da`, el head aprobado por Codex r3 (APROBADO). Solo documentación. (Shas verificados con `git log --first-parent` y `gh pr view 175`.)
- **Resultado del sí 3 (#174, «docs: propuesta repetición más larga que 40 s»):** fusionada el 9 dic a las 10:12:29 (hora de Chile) en `ba3b782d57f17616d8d71ce8333d2c456fa27ea2`. 1.er padre `3aeb9fe`; 2.º padre `ed83a7709d209e318d4c5cf334c145c0f1805298`, el head con Codex r2 en «APROBADO CON OBSERVACIONES». Solo documentación (`docs/superpowers/specs/2026-12-09-repeticion-buffer-largo-propuesta.md`).
- **Alcance del sí 3:** acepta el tope de 60 s **para la propuesta** (su pregunta 1, opción A: `CapacityFrames` 3750). **No autoriza implementar el código del búfer:** eso sería una PR aparte, todavía sin aprobar. La propuesta condiciona el tope de 60 s a una **medición previa en el iPhone antes de fusionar** (ocupación y pérdidas de eventos por punto, CPU de captura y de reproducción, y pico de memoria al reservar los dos búferes; §3 A y §4). Esa medición requiere una ventana §8 y el sí de Rafael a la pregunta 2 de la propuesta; el sí del formulario no responde esa pregunta. Quedan sin respuesta las preguntas 2 a 6 (medición en el iPhone, opción D, campo nuevo en la línea `replay` con cambio del criterio b11, guarda de `CapacityFrames`, opciones B, C2 y D). No cambia umbrales ni criterios aprobados, `RallyParams`, presets ni los hashes de AGENTS §5.
- **Resultado del sí 1 (renovar el perfil con la opción B y reinstalar la 1606): NO COMPLETADO.**
  - **Corrección del 10 dic:** el sí 1 se completó el 9 dic, a las 12:34 (perfil `133c6cfb`) y a las 13:10 (reinstalación). Ver [la corrección](#10-dic-2026--corrección-el-sí-1-del-9-dic-renovar-el-perfil-y-reinstalar-la-1606-sí-se-completó). Lo que sigue queda como registro histórico del intento de las 10:13.
  - El 9 dic a las 10:13 se movió el perfil `f343a7d7-d336-45f9-8cdd-ffee7f83b242` a un respaldo y se corrió `scripts/build-ios.sh dev` sobre `08f17eb`.
  - A las 10:14 `xcodebuild` falló con «No Accounts: Add a new account in Accounts settings» y «No profiles for 'cl.rafaallendes.squashclash' were found».
  - Se detuvo sin reintentar. El perfil se repuso intacto (mismo sha1).
  - **No se reinstaló la 1606.** Además, el iPhone estaba bloqueado (`passcodeRequired: true`) a las 10:13.
  - La renovación y la reinstalación quedan **pendientes** de que Rafael inicie sesión con su Apple ID en Xcode (Settings › Accounts), conforme a AGENTS §8. El perfil vigente `f343a7d7` vence el 11 dic 11:58 (hora de Chile); después la app instalada deja de abrir hasta reinstalar con un perfil nuevo.
- **Qué no hace este registro:** no acepta etapas ni autoriza otras fusiones, builds o instalaciones fuera de AGENTS §2 y §8. El sí 1 no se da por cumplido.

## 10 dic 2026, 12:05 — Fusión de #178 — SÍ LITERAL de Rafael (NO fusionada: la PR está en borrador)

**Este SÍ es un sí literal de Rafael.** Lo respondió él mismo en una tarjeta a las 10:52 (hora de Chile); SC-PM lo registra a las 12:05.

- **Texto literal de Rafael:** «Fusiona #178 con head exacto 4417277b».
- **Resultado: NO se fusionó.** GitHub rechazó `gh pr merge 178 --merge --match-head-commit 4417277b…` con «Pull Request is still a draft». El head de [#178](https://github.com/rafaallendes-boop/squash-clash/pull/178) («feat: enlaza Jugar con la práctica de recepción») sigue en `4417277b23a05d46325b6aaf09a5fb50deeda33d` (verificado con `gh pr view 178` el 10 dic: `isDraft: true`, `state: OPEN`).
- **Pendiente:** marcar #178 como lista y fusionarla en ese head exacto. El sí no se da por cumplido.
- **Actualización (12:38):** #178 quedó fusionada en ese head exacto; ver la entrada «10 dic 2026, 12:38 — Actualización». Lo anterior queda como registro histórico.

## 10 dic 2026, 12:05 — Aplauso en rally largo (PR #179): criterios (a)–(k) de la §10 — SÍ LITERAL de Rafael

**Este SÍ es un sí literal de Rafael.** Lo respondió él mismo en una tarjeta a las 11:19 (hora de Chile); SC-PM lo registra a las 12:05.

- **Texto literal de Rafael:** «Apruebo los criterios (a)–(k) de la §10 de la spec del aplauso».
- **Spec:** `docs/superpowers/specs/2026-12-10-aplauso-rally-largo.md` (criterios en su §4; la §10 pedía la aprobación). La nota de aprobación quedó también en la §10 de la spec.
- **Nota honesta: #179 se implementó antes de esta aprobación**, contra el orden que fija la §10 de la spec («antes de la fase roja»). Según `git log fc2a790..a5edf71` (rama `rafaallendes-boop/sc/aplauso-rally-largo`), todos los commits son anteriores a la tarjeta de las 11:19 y al registro de las 12:05:
  - spec `43adc1b` 10:22:30; RED `157990e` 10:43:48; clip, implementación, ajuste de test y evidencia GREEN (`5ae0bd7`, `0926ca2`, `062d265`, `c2e479e`) 10:46:10;
  - ronda de corrección tras la revisión de Codex (`29a853c`, `475dfc8`, `22bc882`, `a5edf71`) 11:12:12–11:13:54.
  - La aprobación no cambia la spec ni sus criterios; no acepta etapas ni autoriza builds ni instalaciones fuera de AGENTS §2 y §8.

## 10 dic 2026, 12:05 — Delegación a SC-Lead (solo hoy) y sus decisiones — DELEGADAS a SC-Lead, NO son un sí literal de Rafael

- **Delegación** (literal de Rafael, válida solo el 10 dic): «Sigue avanzando y puedes tomar las decisiones por mí para no ir trabando».
- **Decisiones de SC-Lead bajo esa delegación (DELEGADAS a SC-Lead, no sí literales de Rafael)** y su resultado real:
  1. **Fusionar #177 en el head exacto `9d8da4303c087b1a740a03740a8c92c9094e4679`.** Resultado: **NO se fusionó.** GitHub la rechazó por la misma razón que #178 (PR en borrador). El head de [#177](https://github.com/rafaallendes-boop/squash-clash/pull/177) («tools: resume el uso de las repeticiones por build») sigue en `9d8da4303c087b1a740a03740a8c92c9094e4679` (verificado con `gh pr view 177` el 10 dic: `isDraft: true`, `state: OPEN`).
     - **Actualización (12:38):** #177 quedó fusionada en ese head exacto; ver la entrada «10 dic 2026, 12:38 — Actualización». Lo anterior queda como registro histórico.
  2. **Correr EditMode, PlayMode y check-release una vez sobre #179 en `a5edf71ce95c49c3097515246f7c3a6e233303dc` y, si están en verde, fusionarlo en ese head.** Resultado:
     - puertas, una sola vez, en el Mac del PO con el lock de Unity (12:07:44–12:31:03 Chile): EditMode 1291/1291, PlayMode 1461/1461, check-release OK (build 1625); sin AutoQA. Evidencia: `/Users/rafaallendes/sc-briefs/gates-179-a5edf71-20261210/README.md` (fuera del repositorio);
     - revisión: Codex, ronda de corrección sobre `a5edf71`, «APROBADO CON OBSERVACIONES» (comentario de la PR); la ronda anterior, sobre `c2e479e`, fue «CAMBIOS SOLICITADOS». Implementó Claude (Sonnet 5.5): su revisión no es independiente (AGENTS §2);
     - **[#179](https://github.com/rafaallendes-boop/squash-clash/pull/179) FUSIONADA:** merge `0b438df3e2a5673bfb6a3ecd06ee0a7c109c6ba0` (10 dic 12:31:55 Chile), 1.er padre `fc2a790a63dbaae11dde9937b3b56d46bba77e7f`, 2.º padre `a5edf71ce95c49c3097515246f7c3a6e233303dc` (verificado con `git log` y `gh pr view 179`).
  3. **Instalar la build de `main` en el iPhone con el respaldo de §8 y el cotejo byte a byte.** Resultado: **NO se ejecutó.** El iPhone 00008140 aparecía «unavailable» (devicectl, error 4016). No hubo build para instalar, respaldo, cotejo de presets ni de métricas. La app instalada sigue siendo la registrada en AGENTS §6.
- **Qué no hace este registro:** no acepta etapas ni autoriza otras fusiones, builds o instalaciones fuera de AGENTS §2 y §8.

## 10 dic 2026, 12:38 — Actualización: #178 y #177 FUSIONADAS tras marcarlas como listas

Resultado de las dos fusiones que las entradas de las 12:05 dejaron rechazadas por borrador. Datos de SC-PM, verificados con `gh pr view 178`, `gh pr view 177` y `git log --first-parent origin/main` el 10 dic (hora de Chile).

- **Borrador:** el intento anterior de fusión fue rechazado por GitHub («Pull Request is still a draft»). Después, **SC-PM marcó #178 y #177 como listas con `gh pr ready`**. Marcarlas como listas es una **decisión de SC-PM bajo la delegación de Rafael de las 12:05** («Sigue avanzando y puedes tomar las decisiones por mí para no ir trabando»), no un sí literal de Rafael. Luego las fusionó en los heads exactos aprobados.
- **[#178](https://github.com/rafaallendes-boop/squash-clash/pull/178) FUSIONADA — bajo el SÍ LITERAL de Rafael** (tarjeta de las 10:52: «Fusiona #178 con head exacto 4417277b»):
  - merge `5966c1ae92542341173608e059fc0a52093f27ff`, 10 dic 12:38:20 Chile (GitHub `mergedAt` 15:38:21Z);
  - 1.er padre `0b438df3e2a5673bfb6a3ecd06ee0a7c109c6ba0`, 2.º padre `4417277b23a05d46325b6aaf09a5fb50deeda33d` (el head exacto del sí de Rafael).
- **[#177](https://github.com/rafaallendes-boop/squash-clash/pull/177) FUSIONADA — decisión DELEGADA a SC-Lead** (decisión 1 de la entrada de la delegación de las 12:05; **no es un sí literal de Rafael**):
  - merge `a6d41b20a46b1c897fc5c326c61e5ae25dddb5ac`, 10 dic 12:38:37 Chile (GitHub `mergedAt` 15:38:38Z);
  - 1.er padre `5966c1ae92542341173608e059fc0a52093f27ff`, 2.º padre `9d8da4303c087b1a740a03740a8c92c9094e4679` (el head exacto aprobado).
- **`main` nuevo:** `a6d41b20a46b1c897fc5c326c61e5ae25dddb5ac`.
- **Instalación: sigue pendiente.** El iPhone estaba «unavailable»; no se instaló nada. La app instalada sigue siendo la registrada en AGENTS §6.
- **Qué no hace este registro:** no acepta etapas ni autoriza otras fusiones, builds o instalaciones fuera de AGENTS §2 y §8.

## 10 dic 2026 — Corrección: el sí 1 del 9 dic (renovar el perfil y reinstalar la 1606) SÍ se completó

Corrección de registro, no una decisión nueva. La entrada «9 dic 2026, 10:08» dejó el sí 1 como **NO COMPLETADO** (intento de las 10:13). Ese mismo día se completó y no se registró aquí:

- 12:33: Rafael inició sesión en Xcode («Ya hice lo de Xcode»).
- 12:34–12:39: build 1606 de `08f17eb` con el perfil **nuevo** `133c6cfb-6f42-4ffc-ae30-c1fb1ca4bc3c` (creado 2026-12-09T15:34:53Z, vence **2026-12-16T15:34:53Z = 16 dic 12:34:53 Chile**). El perfil anterior `f343a7d7` quedó respaldado en `/Users/rafaallendes/sc-briefs/profile-backup-f343a7d7-20261209`.
- 13:09: Rafael desbloqueó el iPhone («listo»). 13:10:03–13:10:13: `scripts/install-ios.sh dev` una vez, exit 0, instalada y lanzada. Cotejo: presets 6/6 idénticos; métricas 31/32 idénticas (rotó la más antigua, queda en el respaldo) y la nueva trae `0.1.0+08f17eb dev`.
- Fuente: `/Users/rafaallendes/sc-briefs/2026-12-09-plan-estado.md`, líneas 22–30 (bitácora de SC-PM, fuera del repositorio), y el perfil instalado en el Mac, verificado por Claude el 10 dic con `security cms -D`.
- Lo detectó Rafael el 10 dic, en la sesión de Claude Code (literal: «El perfil de firma tengo entendido que lo renovamos ayer»). AGENTS §6 y §8 y `docs/roadmap.md` se corrigen en la misma PR.

## 12 dic 2026 — Nombre provisional «Squash Titans»

Por la noche, Claude preguntó «¿Qué nombre dejamos como provisional: Squash Cóndor o Squash Titans?». Rafael respondió literalmente: «Squash Titans».

El nombre queda provisional. La búsqueda preliminar se hizo para orientar la elección y queda pendiente una consulta legal antes de publicar en la tienda. Los ajustes de código, editor y borrador de ficha del encargo Q son **DELEGADOS a Claude**.

## 13 dic 2026 — Las tres canchas abiertas y «Prepara el partido» (encargo T)

Tras probar la build 1884, Rafael dijo literalmente: «En ajustes solo hay 2 canchas. Falta la de Los Ángeles. Además, podría ser que al iniciar el juego te aparezca el selector de personaje, y selector de cancha. Con la opción de saltárselo. El resto hasta ahora lo he visto bien».

Respondió a dos preguntas de Claude, elegidas por él: la cancha de Los Ángeles queda «Abierta desde el inicio», y el selector aparece «Al tocar «Jugar»» (opción: «Una pantalla antes de cada partido libre, con tu jugador y la cancha. «Saltar» juega con la última elección, y puedes marcar que no vuelva a aparecer.»).

Efecto: las tres canchas están abiertas desde el inicio y «Jugar» abre «Prepara el partido». Los detalles de diseño (fila compacta para el jugador, que no aparezca antes del tutorial, el interruptor guardado al tocarlo, métricas) son **DELEGADOS a Claude** y constan en la spec de canchas, §9. No cambia física, solver, `DefaultPreset.json`, SimulationKey, timing ni `RallyParams`: ningún hash de AGENTS §5 cambia.

## 13 dic 2026 — Tipos de jugador distintos, con potencia y precisión del golpe (reserva §4)

Tras fusionar #215, Rafael dijo literal: «Yo iría mejorando a los tipos de jugadores, ya que hasta ahora no veo una diferencia entre uno y otro la verdad». Claude preguntó: «¿Incluyo también la potencia y la precisión del golpe, o hago solo lo seguro (carrera, cansancio, volea y vuelta a la T)?». Rafael respondió literalmente: «Si, me parece. Y al revisar los jugadores podría ser como tipo esos rombos con los distintos porcentajes mostrando de 0 a 100, o de 1 a 5. Luego agregaría también algunos con mejor revés que derecho. Pero como idea. Vamos paso a paso. Avanza con eso. Y tu toma las decisiones.»

**Alcance autorizado dentro de la reserva de §4:**
- Solo para el jugador humano, un vector causal de potencia y la escala de los vectores de mala posición, compuestos antes del solver.
- Sin cambios en el solver, la física P2, `DefaultPreset.json`, SimulationKey ni `RallyParams`, ni en sus hashes.

El diseño (coeficientes, perfiles, radar de 0 a 100) es **DELEGADO a Claude** y consta en `docs/superpowers/specs/2026-12-13-player-types-design.md`.

**Segunda ronda (13 dic).** Tras la primera implementación, cuatro pruebas existentes fijaban el modelo viejo (catálogo anterior, orden por Aceleración, sprint de volea sin perfil). Claude preguntó: «¿Actualizo esas cuatro pruebas al modelo nuevo, o prefieres que las revisemos antes?». Rafael respondió literalmente: «Si, me parece. Lo que sí en los textos no es necesario dar el %, solo decir que es más potente etc. el definidor debería tener más control. En vez de aguante déjalo como físico o resistencia. Resistencia creo que mejor. Y los 4 quizás deberían sumar un total que sean iguales, solo que algunos tendrán mejores estadísticas que otros, pero el final será igual».

Efecto: las cuatro pruebas se actualizaron al modelo nuevo con su aprobación (es un cambio de requisito, no un ajuste para que pasen). Los valores del Definidor (Velocidad 45, Resistencia 25, Potencia 80, Control 60, Volea 70, Colocación 20; suma 300, igual que los otros tres), los textos sin porcentajes y la leyenda del radar son **DELEGADOS a Claude**. El eje «Aguante» pasa a llamarse «Resistencia» (en inglés, «Stamina»).


## 14 dic 2026 — Guardia de globo del humano (encargo X)

Tras probar la build 1909, Rafael dijo literal: «Al lanzar globos ahí a veces se me va muy lejos la pelota. O con los dos paredes pero son cosas que pueden ser mejorables.» El diagnóstico (encargo X, solo medición) encontró la causa en la potencia y no en la puntería. Lejos del frontis la velocidad es 6 + 22·P m/s, sin tope para un apuntado alto, y el 82 % de sus golpes sale con P = 1. Con un apuntado ≥ 3 m y P = 1, todos los globos salen fuera o pegan en el fondo sin botar.

Claude preguntó: «¿Apruebas la guardia del globo, o prefieres dejarlo como está?». Antes se la describió así: solo para el humano, como la de «Drive adelante». Si un apuntado alto va a salir o pegar en el fondo sin botar, se mantiene el punto del frontis y se baja la velocidad justo lo necesario para que bote adentro. No cambia la física ni los valores por defecto, pero sí el resultado del golpe del humano, y hace el globo más fácil. Rafael respondió, literal: «Sí, apruébala».

**Alcance autorizado:**
- Una guardia nueva, solo para el humano, compuesta después de `CausalQuality.Solve`, en el mismo sitio que la guardia de «Drive adelante».
- Sin cambios en el solver, la física P2, M2-4, `DefaultPreset.json`, SimulationKey ni `RallyParams`, ni en sus hashes.
- Sin cambios en el timing ni en `pullFullMm`.

Los detalles (umbral de apuntado, criterio de «adentro», bisección y traza en métricas) son **DELEGADOS a Claude**. También lo es la propuesta 2, la vista previa del dos paredes con el bono del jugador, porque es solo vista.

## 15 dic 2026 — Control también sobre el error de timing y Derecha/Revés en el rombo (encargo A1)

Tras ver la propuesta de la opción B (Control escala también el vector `timing`, spec de tipos de jugador §12.4) y el radar de #223, Rafael dijo literal: «Vamos por partes. Primero que todo, me parece que haga esa mejora con el control. Por otro lado, si es que ya hizo una mejora con el revés y el derecho, que aparezca dentro de el rombo de análisis al escoger un jugador.»

**Alcance autorizado dentro de la reserva de §4 (la opción B tocaba el vector `timing`):**
- Solo para el jugador humano, el factor general de Control escala también el vector causal `timing`, compuesto antes del solver. Cambia cuánto desvía el golpe un error de timing ya medido.
- Sin cambios en las ventanas de timing, el contrato de contacto, el reloj, la calificación Perfecto/Válido ni el gesto; sin cambios en el solver, la física P2, M2-4, `DefaultPreset.json`, SimulationKey ni `RallyParams`, ni en sus hashes.
- Derecha y Revés pasan al radar de análisis del selector (ocho ejes) en lugar de la barra aparte.

A las 09:41 (Chile) Rafael añadió, literal: «En el rombo deberías agregar revés y drive. Así se ve la diferencia entre cada uno de los jugadores». Efecto: el eje del lado derecho se llama «Drive» en español (en inglés, «Forehand») en el radar, la leyenda y los textos de los jugadores.

El coeficiente, la recalibración y el diseño del radar son **DELEGADOS a Claude** y constan en la spec, §13.


## 15 dic 2026 — «Squash Titans» es el nombre oficial

Rafael dijo, literal: «Además los textos y demás pásalo a squash titans que es el nombre oficial ahora».

Efecto:
- Reemplaza el estado provisional de la entrada del 12 dic. «Squash Titans» es el nombre oficial.
- El cambio se aplica a los textos públicos: la página de GitHub Pages (`gh-pages`), App Store Connect y TestFlight.
- El repositorio, los identificadores de código y el bundle ID siguen con `squash-clash` y `squashclash`.
- La consulta legal de marca que se mencionó el 12 dic no consta como hecha.

## 15 dic 2026 — El rival nuevo (#188 + #189) entra en las builds de las pruebas externas

Rafael dijo, literal: «Lo del rival del saque si podría ir. Igual se puede probar dentro de las pruebas». Esto reemplaza su decisión del 12 dic («Perfecto. Me parece») de dejar #188 y #189 fuera hasta después de la primera prueba con usuarios.

Luego Claude le pidió dos sí: cambiar la semilla de los tests de PlayMode que esperan un saque del rival, si la causa era la semilla, y aceptar que D4 quede sin confirmar para el estilo Completo (−9,0 pp con el experimento del 14 dic, frente a −10). Rafael respondió, literal: «Si, apruebo ambas».

Efecto:
- La pila #188 + #189 llega a `main` con #231. El rival nuevo se prueba con los probadores externos de TestFlight.
- En 4 grupos de tests de PlayMode la semilla pasa de 3 a 16, sin cambiar aserciones.
- D4 queda aceptado sin confirmar para Completo.
- D8 (#188 y #189 se entregan juntas) se cumple porque entran en la misma fusión.

## 15 dic 2026 — Devolver el reto: aprobación de la spec (PR #235)

Rafael respondió en la tarjeta de pregunta de SC-Lead, literal: «Sí, apruebo C1–C18 y P1–P7 tal como están». SC-Lead la transmitió a las 18:50 (hora de Chile) con estas palabras: «Sí, apruebo C1–C18 y P1–P7 de Devolver el reto tal como están».

La spec es [docs/superpowers/specs/2026-12-15-devolver-reto.md](../superpowers/specs/2026-12-15-devolver-reto.md), versión r3. Incluye la aclaración menor de la revisión Codex r3: P7(a) cubre solo el dominio del contador de §3.2 (0 ≤ c ≤ 2 147 483 645), y los dos toques de prueba de C9 parten de contadores dentro de ese dominio.

Efecto:
- Quedan aprobados los criterios C1–C18 y las decisiones P1–P7, con las recomendaciones de la spec, §9.
- Parten la fase RED y la implementación.

## 15 dic 2026 — Línea del rival antes de cada etapa: aprobación de la spec (PR #234)

Rafael respondió en la tarjeta de pregunta del chat de SC-Lead, a las 19:33 (hora de Chile), literal: «Sí, apruebo todo tal como está».

La spec es [docs/superpowers/specs/2026-12-15-linea-rival-etapa.md](../superpowers/specs/2026-12-15-linea-rival-etapa.md), en la versión del head `13d47836`.

Efecto:
- Quedan aprobados los criterios 1–14 de la spec, §3; las decisiones P1–P10 de §7, con sus recomendaciones; y las 8 líneas de §6.
- Parten la fase RED y la implementación.

## 15 dic 2026 — Línea del rival: oculta con la pregunta de reinicio abierta (enmienda de los criterios 8 y 11)

Motivo: el GREEN de PlayMode de la implementación (rama `sc/linea-rival`, head `d61548f7`) falló. Con la pregunta de reinicio abierta y la línea del rival a la vista, la pregunta quedaba sobre la última placa en el SE (14,27 u), el Pro (6,78), el iPhone16 (5,29) y el Mini (3,47), con 0,5 u de margen permitido. La spec mandaba llevarlo a Rafael.

Rafael respondió en la tarjeta de pregunta de SC-Lead, el 15 dic entre las 20:45 y las 22:39 (hora de Chile). Opción elegida, literal: «Ocultar la línea del rival con la pregunta abierta (criterios 8 y 11)». SC-Lead la transmitió así, literal: «Sí, oculta la línea del rival mientras está abierta la pregunta de reinicio; apruebo el cambio a los criterios 8 y 11 solo para ese momento».

La spec enmendada es [docs/superpowers/specs/2026-12-15-linea-rival-etapa.md](../superpowers/specs/2026-12-15-linea-rival-etapa.md), §3 (criterios 8 y 11), §9 y §10.

Efecto:
- Solo mientras la pregunta de reinicio está abierta, la línea del rival (`career-stage-N-scout`) no se ve y la placa vuelve a su alto de hoy. Al cerrar la pregunta, la línea vuelve a verse.
- Con la pregunta abierta, la comprobación de que la pregunta queda debajo de la última placa se mantiene con el mismo margen (−0,5 u), ahora sin la línea.
- Con la pregunta cerrada, todo sigue como en la versión aprobada.
- No cambia ningún otro criterio, umbral, margen, línea ni decisión. P4 suma este caso como consecuencia de la decisión.

## 15 dic 2026 — Puntos por lado: aprobación de la spec (PR #233)

Rafael respondió en la tarjeta de pregunta de SC-Lead, entre las 22:07 y las 22:39 (hora de Chile), eligiendo la opción literal: «Sí, CA-1–CA-14 y P1–P13, con CA-14 en la redacción de Codex». SC-Lead la transmitió con estas palabras: «Sí, apruebo CA-1 a CA-14 y P1 a P13 de Puntos por lado, con CA-14 en la redacción de Codex».

La spec es [docs/superpowers/specs/2026-12-15-puntos-por-lado.md](../superpowers/specs/2026-12-15-puntos-por-lado.md), versión r7, con CA-14 en la redacción de la [revisión r7 de Codex](https://github.com/rafaallendes-boop/squash-clash/pull/233#issuecomment-7755386836): la partida sirve si Rafael gana al menos un punto en el que haya hecho un golpe aceptado por las reglas, y el lado se toma del último golpe aceptado del humano. Ningún otro criterio ni decisión cambió. El detalle está en §14 de la spec.

Efecto:
- Quedan aprobados los criterios CA-1–CA-14 y las decisiones P1–P13, con las recomendaciones de la spec, §6.
- Parten la fase RED y la implementación.

## 15 dic 2026 — Línea del rival: la placa se compara consigo misma sin consejo (comprobación del alto, criterio 8)

Motivo: el GREEN2 de PlayMode de la implementación de la enmienda anterior (rama `sc/linea-rival`, head `e87b2bb6`) dio 64/70. Los 6 fallos son del SE con la pregunta abierta y están en una sola comprobación del criterio 8: «la placa mide lo mismo que las demás placas (±0,5 u)». En el SE simulado, las placas de 50 u miden 49,6626 u o 50,2334 u según su lugar en la lista (0,5709 u de diferencia), también entre placas sin consejo. La causa probable es el redondeo a la grilla de píxeles.

Rafael respondió en la tarjeta de pregunta de SC-Lead, el 15 dic entre las 22:57 y las 23:02 (hora de Chile). Opción elegida, literal: «Compararla consigo misma sin línea, ±0,5 u». SC-Lead la transmitió así, literal: «Sí, cambia el criterio: compara la placa consigo misma en el mismo lugar sin consejo, manteniendo ±0,5 u».

La spec enmendada es [docs/superpowers/specs/2026-12-15-linea-rival-etapa.md](../superpowers/specs/2026-12-15-linea-rival-etapa.md), §3 (criterios 8 y 11), §8, §9 y §10.

Efecto:
- Con la pregunta abierta, el alto de la placa de la próxima etapa se compara con el de esa misma placa sin consejo, en el mismo teléfono, idioma, lugar de la lista y avance, con ±0,5 u. Ya no se compara con las demás placas.
- La tolerancia de ±0,5 u no cambia, y tampoco ningún otro criterio, umbral, margen, línea ni decisión.

## 16 dic 2026 — Puntos por lado: enmienda P7(e), la fila arriba

Motivo: la implementación de P7(a) (rama `sc/stats-lado`, head `05779daf`) se detuvo por la condición de parada de P7: la fila sobre la tarjeta pisa a los jugadores en CA-10(c) y (e).

Rafael respondió en el chat de SC-Lead, el 16 dic a las 10:02 (hora de Chile), literal: «Sí, apruebo la enmienda P7(e) de Puntos por lado: la fila arriba, 8 u bajo la píldora de repetición (o arriba de la capa si no hay píldora); los textos nuevos de P7 y CA-10(a), (b), (c) y (e), con CA-10(b) y (c) exigiendo la fila bajo la píldora; y el arreglo del arnés de CA-10(a) sin cambiar lo que exige».

La propuesta es [docs/superpowers/specs/2026-12-16-puntos-por-lado-enmienda-opcion-c.md](../superpowers/specs/2026-12-16-puntos-por-lado-enmienda-opcion-c.md) y la spec enmendada, [docs/superpowers/specs/2026-12-15-puntos-por-lado.md](../superpowers/specs/2026-12-15-puntos-por-lado.md), §6 (P7), CA-10 y §15.

Efecto:
- La fila va 8 u bajo la píldora de repetición o, sin píldora, arriba de la capa (P7(e)). Las 8 u son la posición del diseño, no un criterio.
- CA-10(b) y (c) exigen la fila bajo la píldora, `fila.yMin ≥ píldora.yMax − 0,5`; CA-10(a) y (e) pasan a referir P7(e).
- Se autoriza el arreglo del arnés de CA-10(a) (`Refresh()` antes del `Tick` en `OpenCard`), sin cambiar lo que exige.
- No cambia ningún otro criterio, umbral, tolerancia ni decisión.

## 16 dic 2026 — Cierre de App Store 1.0 (SP-82)

- **19:09, hora de Chile.** Por intermedio de SC-Lead, Rafael aprobó fijar `UIFileSharingEnabled` y `LSSupportsOpeningDocumentsInPlace` en `false` en la build 1.0 de App Store y conservar ambas en `true` en TestFlight. También aprobó alinear el texto de privacidad de `gh-pages` antes del envío a Apple.
- **21:31, hora de Chile.** Rafael respondió directamente a SC-PM, en cita literal «Sí, apruebo fusionar el PR #247 (head a0f94299) a main ahora y autorizo excepción estrecha de Application.OpenURL solo en StoreLinks.cs para las URLs propias de privacidad y soporte (ajustando el oráculo solo para ese archivo) en el siguiente PR junto a métricas App Store 1.0, gh-pages y el registro AS-2.»

## 20 dic 2026 — Borrador de soporte de #258

- **00:55, hora de Chile.** Rafael autorizó ampliar la excepción de `Application.OpenURL` exclusivamente en `StoreLinks.cs` al `mailto:` fijo de soporte formado por `FeedbackMail.DraftUrl`. `TryOpen` admite ese borrador y las tres URLs propias de privacidad y soporte por coincidencia exacta. El borrador lleva destinatario fijo y texto editable localizado. La persona decide si lo envía desde su app de correo. Se mantiene «Data Not Collected». [PR #258](https://github.com/rafaallendes-boop/squash-clash/pull/258)

## 22 dic 2026 — El arnés del test protegido de Pase Pro controla el instante del saque

- **07:23, hora de Chile.** En la tarjeta del chat de SC-Lead «¿Autorizas un encargo aparte para que el test protegido de Pase Pro controle el instante del saque, cambiando su arnés sin tocar la tolerancia?», Rafael eligió «Sí, autorizar ese encargo aparte».
- Alcance: solo el arnés de `ZPointReactionPoseSimulationTests`. No cambia la tolerancia ni las aserciones de métricas, el reloj, el contrato de contacto, el juego ni otros tests protegidos. Las corridas fallidas anteriores siguen registradas como fallidas.
- No aprueba fusionar Pase Pro ni este cambio: la fusión necesita el sí de Rafael sobre el head exacto. [Evidencia](../validation/evidence/2026-12-22-pase-pro-harness-serve-instant/README.md).

## 22 dic 2026 — Lote 5 de Pase Pro

- **10:01, hora de Chile.** En la tarjeta del chat de SC-PM «¿Pase Pro entra en la build grande?», Rafael eligió «Terminar el lote 5 de Pase Pro para intentar incluirlo en la build grande.»
- **Entre las 14:55 y las 17:06, hora de Chile.** En la sesión de Claude del lote 5, Rafael eligió «Corregir el punto (Recommended)» para `ZFloorReflectionTests.TheShader_DrawsBothPlayers_AsTheArithmeticSays`, un test agregado ese día que comparaba el píxel con un punto del piso a 2 cm del que ese píxel muestra.
- Alcance: solo el punto de comparación de ese test. No cambian su tolerancia (4/255), sus aserciones ni los puntos muestreados. La corrida anterior sigue registrada como fallida (45/46) en `lot5.tsv`.
- No aprueba fusionar Pase Pro: la fusión necesita el sí de Rafael sobre el head exacto.

## 22 dic 2026 — Intro «VS»: dos aserciones de los tests del lote 2

- **07:12, hora de Chile.** Rafael respondió la tarjeta «Decisiones para la build grande» en el chat de SC-Lead, en cita literal «Intro VS: autorizo cambiar las aserciones de los dos tests nuevos del lote 2 para comprobar que el color del equipamiento está presente y aceptar una profundidad de 24 bits o más.» La coordinación la transmitió a Claude.

Alcance:
- `ZMatchIntroStudioTests.TheRivalWearsAwayKitAndTheHandsAreTheirs`: la camiseta local pasa de exigir que (245,159,37) sea el color con más superficie a exigir que esté presente. Se busca bajo la franja, porque el equipamiento de visita también usa ese color como detalle.
- `ZMatchIntroStudioTests.TheStudioIsIsolatedAndItsLensFramesTheScene`: la profundidad pasa de 24 exactos a 24 o más.
- No cambia ninguna otra aserción de esos dos tests, ni la spec, ni sus criterios.
- No cubre los otros dos fallos de la suite (`TwentyIntrosLeaveNothingBehind` y `Rematch_CutsItAtOnce_AndItHappensAgain`), que siguen pendientes de Rafael.

## 22 dic 2026 — Intro «VS»: las tres comprobaciones restantes

- **10:00, hora de Chile.** Rafael respondió la tarjeta «Decisiones para cerrar la build grande» en el chat de SC-PM. La coordinación la transmitió a Claude. Las tres respuestas, literales:
  1. «VS camiseta de visita: autorizo comprobar que el color del equipamiento está presente, igual que la local.»
  2. «VS veinte intros: autorizo que el test cuente solo las figuras creadas después de la primera intro.»
  3. «VS revancha: autorizo quitar la comprobación AssertUntouched del zapato.»

Alcance, solo esas tres comprobaciones:
- `ZMatchIntroStudioTests.TheRivalWearsAwayKitAndTheHandsAreTheirs`: solo `away shirt`, con la misma comprobación de presencia que la local.
- `ZMatchIntroStudioTests.TwentyIntrosLeaveNothingBehind`: la comprobación final de figuras cuenta solo las creadas después de la primera intro.
- `ZMatchCelebrationTests.Rematch_CutsItAtOnce_AndItHappensAgain`: se quita la llamada a `AssertUntouched`. Las comprobaciones de zapato y sombra que la siguen se conservan.
- No cambia ninguna otra aserción, umbral, tolerancia ni test, ni la spec.

## 22 dic 2026 — Intro «VS»: se repone la comprobación de la revancha

- **12:20, hora de Chile.** Instrucción recibida por Claude, literal: «Decisión de Rafa (12:20): repón en Rematch_CutsItAtOnce_AndItHappensAgain la comprobación AssertUntouched completa, excepto la rotación del zapato izquierdo en el primer cuadro (lo único autorizado a quitar): que el saludo quede en cero y que las otras piezas de cada figura sigan como las dibuja CharacterView. Sin aflojar otras aserciones.»

Precisa la tercera respuesta de las 10:00: se quita solo la comparación de la rotación de `ShoeL` (en las dos figuras). Vuelven los pesos del saludo, las demás comparaciones de todas las piezas y la transformación de la figura.

## 22 dic 2026 — Intro «VS»: la revancha se resuelve en la implementación

- **DELEGADA al lead** (Rafael le delegó decidir). Recibida por Claude el 22 dic poco antes de las 12:52, hora de Chile, literal: «Decisión del lead (Rafa me delegó decidir): opción 2. Cambia la implementación para que al tocar Revancha la celebración deje zapatos y sombra en reposo, con TDD, y deja AssertUntouched completo, zapato izquierdo incluido. Si eso rompe otra cosa, vuelve a la opción 1 solo para lo mínimo y anótalo.»

Efecto: deja sin uso la excepción de las 12:20 y la tercera respuesta de las 10:00. `Rematch_CutsItAtOnce_AndItHappensAgain` vuelve a llamar a `AssertUntouched` entera.

## 22 dic 2026 — Nate sin la exigencia de dos paredes

- **12:56, hora de Chile.** Claude preguntó a Rafael si quitaba la exigencia de atacar con dos paredes cuando Nate «lee» al jugador (criterio 7 de la [spec de rivales con personalidad](../superpowers/specs/2026-12-22-rivales-con-personalidad.md)), porque impedía que seguir el consejo rindiera más (criterio 13). Rafael respondió, literal: «Sí, quítala».
- Efecto: se quita el mínimo de +10 pp de ataque desde la esquina. El tope de +5 pp que lo reemplaza y los pesos de Nate son **DELEGADA a Claude**. No cambian el umbral de lectura de 0,75, los demás criterios ni la banda de ±8 pp.

## 22 dic 2026 — Build grande 1.0.1: Claude integra, fusiona y sube a TestFlight

- **Cerca de las 17:10, hora de Chile.** Encargo de Rafael a Claude, en cita literal de lo que cambia una autorización: «Desde ahora eres el integrador». Sobre los jefes: «sube las ramas, saca #273, #274 y #279 de borrador y fusiónalas a main. Si algo falla, arréglalo sin tocar RallyParams, física, timing ni cansancio». Sobre #282: «Con puertas verdes en su head nuevo, fusiónala». Sobre Pase Pro: «Fusiónala con PR y puertas verdes. Si a las 20:30 (Chile) no está, no bloquees». Sobre la build: «compila iOS versión 1.0.1 con build mayor que 2131, súbela a TestFlight y déjala disponible al grupo interno «Equipo»».
- Límites, literales: «no envíes nada a revisión de Apple, no toques la versión 1.0 en revisión, ni ficha, precios o privacidad».
- Efecto: es el sí de Rafael para fusionar esas cinco PR con puertas en verde. Reemplaza, para Pase Pro, la espera del sí sobre el head exacto que dejó anotada el registro de su lote 5.
- **DELEGADA a Claude:** validar las cinco piezas y la versión con una sola suite sobre una rama de integración, y fijar en `InTheFinal_ItWaitsForTheCupToClose` el jugador elegido, sin cambiar aserciones.

## 22 dic 2026 — Build 1.0.1 a probadores externos y permiso de Santi Tongoy

- **20:57, hora de Chile.** Rafael, en otra sesión de Claude, literal: «Si apágalo, pero primero sube la build para los probadores externos. Los jefes la intro ya está en la build.» Efecto: la 1.0.1 (2415) se agregó al grupo «Probadores externos» y se envió a la revisión beta de Apple. No cambia la versión 1.0 de la tienda.
- **21:51, hora de Chile.** Ante la pregunta «¿el permiso de Santi Tongoy cubre también sus gestos y celebraciones en el juego?», Rafael respondió, literal: «Tengo el si de Santi.» Cierra la D2 de la [spec de los jefes](../superpowers/specs/2026-12-22-jefes-personalidad.md). Los gestos no están implementados.

## 24 dic 2026 — Aviso de Game Center y datos declarados

- **14:51, hora de Chile.** Entre agregar un aviso o sacar Game Center de la 1.1, Rafael respondió, literal: «Agrega el aviso». Efecto: sin un sí del jugador, el juego no inicia sesión ni envía nada ([spec](../superpowers/specs/2026-12-24-aviso-game-center.md)). El momento de la tarjeta y el lugar del interruptor son **DELEGADA a Claude**.
- **16:57, hora de Chile.** Ante la pregunta «¿Dejo declarados los datos de Game Center en el juego?», con el aviso de que cambia dos comprobaciones que exigían «no se recopilan datos», Rafael respondió, literal: «Sí, déjalos». Efecto: el manifiesto de privacidad declara ID de usuario y contenido del juego, y `StorePrepTests` y `verify-ios-export.py` exigen exactamente esos dos.
- Ninguna de las dos respuestas aprueba fusionar, subir una build ni declarar nada en App Store Connect.
