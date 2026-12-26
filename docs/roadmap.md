# Roadmap de trabajo — Squash Titans

Corte del 22 dic 2026, 07:31 hora de Chile, con `main` en `bea9ff95` (merge de #271, RAL-212, a las 07:14). El nombre oficial del juego es «Squash Titans» desde el 15 dic. Fusiones comprobadas con `git log --first-parent` y `gh`. Lo que depende de registros locales del Mac, que no están versionados, se indica como tal. Después de ese corte solo se agregó la confirmación de la cuenta `@squashtitans`, de las 07:36 ([Build grande](#build-grande)). El estado en App Store Connect no se consultó para este corte ([detalle](#testflight-y-app-store)). Los hitos de etapa están en la [spec v0.3, §15](superpowers/specs/2026-10-20-squash-clash-design-v0.3.md#15-roadmap-incremental-aprobadod13).

## Hecho desde el 25 nov

**Repetición del mejor punto**

- PR 2. Selección del mejor punto y búfer de cuadros y eventos. [#154](https://github.com/rafaallendes-boop/squash-clash/pull/154)
- PR 3. Grabador de la repetición sin interfaz. [#158](https://github.com/rafaallendes-boop/squash-clash/pull/158)
- PR 4. Escena y reproductor de la repetición con disparo DEV. [#159](https://github.com/rafaallendes-boop/squash-clash/pull/159)
- PR 5. Botón «Ver repetición», música atenuada y métrica `replay`. [#161](https://github.com/rafaallendes-boop/squash-clash/pull/161)
- PR 6. Cámara lenta automática en el golpe final. [#166](https://github.com/rafaallendes-boop/squash-clash/pull/166)
- Rombo del objetivo oculto durante la repetición. [#169](https://github.com/rafaallendes-boop/squash-clash/pull/169)
- Propuesta para ampliar el búfer a 60 s. [#174](https://github.com/rafaallendes-boop/squash-clash/pull/174)
- Informe del uso de las repeticiones por build. [#177](https://github.com/rafaallendes-boop/squash-clash/pull/177)

**Entrenamiento**

- «Entrena tu golpe» PR 1. Núcleo de tandas y conteo de golpes. [#135](https://github.com/rafaallendes-boop/squash-clash/pull/135)
- «Entrena tu golpe» PR 2. Menú, pantalla de tanda y tarjeta de cierre. [#146](https://github.com/rafaallendes-boop/squash-clash/pull/146)
- «Entrena tu golpe» PR 3. Contador, resumen y métrica de tanda. [#149](https://github.com/rafaallendes-boop/squash-clash/pull/149)
- «Entrena tu golpe» PR 4. Récord de «Perfecto» por tanda. [#152](https://github.com/rafaallendes-boop/squash-clash/pull/152)
- «Recepción del saque». Tanda con el saque real del rival. [#170](https://github.com/rafaallendes-boop/squash-clash/pull/170)
- «Practicar recepción» tras el primer partido elegible con dos saques rivales perdidos sin devolución. [#178](https://github.com/rafaallendes-boop/squash-clash/pull/178)
- «Practicar volea» tras un partido en que la volea falló claramente (al menos 3 puntos perdidos por volea, y una tasa de pérdida mayor que la del golpe tras bote o ningún intento tras bote). [#184](https://github.com/rafaallendes-boop/squash-clash/pull/184)

**Partido e interfaz**

- Tope de largo de 8,5 m en la guardia del golpe desde adelante. [#120](https://github.com/rafaallendes-boop/squash-clash/pull/120)
- Árbitro simple con marcador del sacador, «¡Tin!» y «Match ball». [#121](https://github.com/rafaallendes-boop/squash-clash/pull/121)
- Nuevas posiciones de sacador y restador. [#124](https://github.com/rafaallendes-boop/squash-clash/pull/124)
- Pausa entre puntos con el reloj del juego. [#125](https://github.com/rafaallendes-boop/squash-clash/pull/125)
- Pantalla «vs» sobre el primer saque. [#126](https://github.com/rafaallendes-boop/squash-clash/pull/126)
- Rombo en el marcador en los empates desde el 6–6. [#127](https://github.com/rafaallendes-boop/squash-clash/pull/127)
- «Seguir» en la zona del pulgar. [#129](https://github.com/rafaallendes-boop/squash-clash/pull/129)
- Chirrido de zapatillas en la recepción estirada. [#130](https://github.com/rafaallendes-boop/squash-clash/pull/130)
- Reacción de los jugadores al cerrar el punto. [#133](https://github.com/rafaallendes-boop/squash-clash/pull/133)
- Mejor racha en «Tus récords». [#134](https://github.com/rafaallendes-boop/squash-clash/pull/134)
- Tarjeta final compacta. [#138](https://github.com/rafaallendes-boop/squash-clash/pull/138)
- Saludo mudo con raquetas al terminar el partido. [#139](https://github.com/rafaallendes-boop/squash-clash/pull/139)
- Desglose «Tus puntos» en la tarjeta de resultado. [#144](https://github.com/rafaallendes-boop/squash-clash/pull/144)
- Vista de partido sin indicadores técnicos para el jugador. [#145](https://github.com/rafaallendes-boop/squash-clash/pull/145)
- «Jugar sin escalas». Entrada directa con el último nivel y pantalla de dificultad aparte. [#164](https://github.com/rafaallendes-boop/squash-clash/pull/164)
- Saque globo P1b a 13,0 m/s, con segundo bote junto al fondo y sin tocar el vidrio. [#173](https://github.com/rafaallendes-boop/squash-clash/pull/173)
- Aplauso al cerrar un punto con ganador y al menos 12 golpes legales. [#179](https://github.com/rafaallendes-boop/squash-clash/pull/179)

- «Camino a Los Ángeles»: escalera de 8 etapas contra rivales inventados, del club a la final en Los Ángeles, con progreso guardado en el teléfono. [#190](https://github.com/rafaallendes-boop/squash-clash/pull/190) · [spec](superpowers/specs/2026-12-11-camino-a-lima.md)
- Inglés según el idioma del iPhone, con tabla de textos propia en el núcleo. [#192](https://github.com/rafaallendes-boop/squash-clash/pull/192) · [spec](superpowers/specs/2026-12-11-ingles.md)
- Auditoría pre-TestFlight (solo documentación, propuestas para Rafael). [#197](https://github.com/rafaallendes-boop/squash-clash/pull/197) · [informe](reviews/2026-12-12-auditoria-pre-testflight.md)
- Movilidad humana en partido: tramo DEV con cuatro perfiles, apagado por defecto. [#198](https://github.com/rafaallendes-boop/squash-clash/pull/198) · [informe](reviews/2026-12-12-movilidad-en-partido.md)
- Recorrido del revisor de App Store: PlayMode del perfil de jugador en español e inglés, en SE y Pro, que falla ante cualquier error. [#199](https://github.com/rafaallendes-boop/squash-clash/pull/199)
- Matriz de layout con iPhone 17 Pro Max (1320×2868) e iPhone 16 (1179×2556). [#200](https://github.com/rafaallendes-boop/squash-clash/pull/200)
- Inglés completo con guarda: recorrido bilingüe que falla si aparece texto del otro idioma; el aviso de la fuente pasa por `Loc`. [#201](https://github.com/rafaallendes-boop/squash-clash/pull/201)
- Petición nativa de reseña de la App Store tras victorias elegibles (3 partidos en 2 días, una vez por versión, 120 días). [#202](https://github.com/rafaallendes-boop/squash-clash/pull/202)
- Recorrido del revisor: comprueba que el centro de cada botón pulsado recibe el toque y señala el elemento que lo tapa. [#204](https://github.com/rafaallendes-boop/squash-clash/pull/204)
- El estilo Completo se muestra como «All-round» en inglés y cabe en la placa «vs» y en el marcador. [#206](https://github.com/rafaallendes-boop/squash-clash/pull/206)
- Identidad visual «Cobre»: paleta, menú, personajes y poses nuevas, y selector de jugador con movilidad. [#207](https://github.com/rafaallendes-boop/squash-clash/pull/207)
- Reto entre compañeros: «Retar a un amigo» copia un mensaje con un código y «Aceptar reto» permite jugar contra el mismo rival (nivel, estilo y semilla) y comparar los resultados. [#208](https://github.com/rafaallendes-boop/squash-clash/pull/208) · [informe](reviews/2026-12-11-reto.md)
- Ajustes: sonido, música, mano, vibración e idioma. [#209](https://github.com/rafaallendes-boop/squash-clash/pull/209), dentro de #208 · [informe](reviews/2026-12-11-ajustes.md)
- Rival: en Fácil y Medio, cuando está apurado, defiende con un globo profundo, y se recupera más atrás ante quien insiste en pegar al fondo (en Medio sus drives ganadores bajan unos 15 pp en la medición del 12 dic). Para probar en la beta si el rival se siente predecible. [#231](https://github.com/rafaallendes-boop/squash-clash/pull/231), que lleva [#188](https://github.com/rafaallendes-boop/squash-clash/pull/188) y [#189](https://github.com/rafaallendes-boop/squash-clash/pull/189)
- «Retar a un amigo» abre la hoja de compartir de iOS. [#211](https://github.com/rafaallendes-boop/squash-clash/pull/211)
- Puntos en silencio y aplausos según el largo del rally, público vivo en las gradas y nombre provisional «Squash Titans». [#212](https://github.com/rafaallendes-boop/squash-clash/pull/212), [#213](https://github.com/rafaallendes-boop/squash-clash/pull/213) y [#214](https://github.com/rafaallendes-boop/squash-clash/pull/214), dentro de #215
- «Camino a Los Ángeles»: el camino se renombra sin año ni marcas, las etapas 7 y 8 pasan a Los Ángeles, la tarjeta de resultado ofrece «Siguiente desafío» tras ganar y la lista tiene «Volver a empezar» con confirmación. [#215](https://github.com/rafaallendes-boop/squash-clash/pull/215) · [spec §8](superpowers/specs/2026-12-11-camino-a-lima.md)
- Tres canchas: Club del barrio (etapas 1–3), Cobre (4–6) y Noche en Los Ángeles (7–8), todas elegibles desde el inicio en Ajustes; Cobre queda idéntico. [#215](https://github.com/rafaallendes-boop/squash-clash/pull/215) · [spec](superpowers/specs/2026-12-13-canchas-design.md)
- «Prepara el partido» al tocar «Jugar»: jugador, cancha, «Saltar» y «Mostrar antes de jugar». [#215](https://github.com/rafaallendes-boop/squash-clash/pull/215)
- `build-ios.sh` e `install-ios.sh` buscan la app por su nombre de producto (`SquashTitans.app`). [#215](https://github.com/rafaallendes-boop/squash-clash/pull/215)
- Tipos de jugador distintos: seis atributos con efecto real en el partido del humano (velocidad, resistencia, potencia, control, volea y colocación), radar de seis ejes en el selector y en «Prepara el partido», y calibración del 14 dic (el Definidor se cansa y recupera menos; el Fondista casi no se cansa). [#217](https://github.com/rafaallendes-boop/squash-clash/pull/217) · [spec](superpowers/specs/2026-12-13-player-types-design.md)
- Guardia de globo del humano: con un apuntado de 3 m o más, un globo que iba a salir o a pegar en el fondo sin botar mantiene su punto del frontis y baja la velocidad hasta botar adentro; y la vista previa del dos paredes aplica el bono del jugador. [#219](https://github.com/rafaallendes-boop/squash-clash/pull/219) · [spec](superpowers/specs/2026-12-14-guardia-globo.md)
- La dificultad se elige en «Prepara el partido», entre el jugador y la cancha; sale del menú y queda un acceso en Ajustes. [#217](https://github.com/rafaallendes-boop/squash-clash/pull/217)
- Preparación para TestFlight: la build pública ya no muestra la versión técnica en el menú de inicio (queda en Ajustes) y el archivo que va a TestFlight y a la tienda no comparte la carpeta Documents; ficha, textos de TestFlight y respuestas de privacidad al día. [#221](https://github.com/rafaallendes-boop/squash-clash/pull/221) · [ficha](release/2026-12-11-ficha-lista.md)
- Higiene de tests: causa demostrada de la intermitencia de `ZBoastPreviewTests` (el `Began` caía un ULP antes del lanzamiento) y fugas de estado de los fixtures corregidas. [#222](https://github.com/rafaallendes-boop/squash-clash/pull/222)
- Derecha y revés: cada jugador tiene un par Derecha/Revés que suma 100 y actúa sobre la potencia y el control de ese lado; el Definidor pega mejor de derecha y el Estratega de revés; Fondista y Estratega rebalanceados (puntos ganados 53,5 % y 47,6 %, Completo 48,2 %). Completo queda idéntico. [#223](https://github.com/rafaallendes-boop/squash-clash/pull/223) · [spec §12](superpowers/specs/2026-12-13-player-types-design.md)
- Control escala también el vector de timing del humano (`1 − 0,60·oControl`), y el rombo del selector pasa a 8 ejes con Drive y Revés (en español «Drive»); `SideBar` se elimina. Estratega 1,8 pp bajo la propuesta, dentro del ruido. [#226](https://github.com/rafaallendes-boop/squash-clash/pull/226) · [spec §13](superpowers/specs/2026-12-13-player-types-design.md)
- Documentación de estado del 15 dic. [#224](https://github.com/rafaallendes-boop/squash-clash/pull/224)
- TestFlight funciona: app «Squash Titans» en App Store Connect, builds 1946 y 1954 subidas, grupo interno «Equipo» con distribución automática. Procedimiento en [AGENTS §8](../AGENTS.md#8-firma-e-instalación).

## Hecho desde el corte del 15 dic

**Reto, rival y resumen del partido (15 y 16 dic)**

- «Devolver el reto»: respuesta a un reto con semilla nueva. [#237](https://github.com/rafaallendes-boop/squash-clash/pull/237) · [spec](superpowers/specs/2026-12-15-devolver-reto.md) ([#235](https://github.com/rafaallendes-boop/squash-clash/pull/235))
- Línea con el informe del rival en la placa de la próxima etapa del Camino. [#239](https://github.com/rafaallendes-boop/squash-clash/pull/239) · [spec](superpowers/specs/2026-12-15-linea-rival-etapa.md) ([#234](https://github.com/rafaallendes-boop/squash-clash/pull/234), [#238](https://github.com/rafaallendes-boop/squash-clash/pull/238))
- Puntos por lado, en porcentaje, al final del partido. [#245](https://github.com/rafaallendes-boop/squash-clash/pull/245) · [spec](superpowers/specs/2026-12-15-puntos-por-lado.md) ([#233](https://github.com/rafaallendes-boop/squash-clash/pull/233))
- El apuntado del humano se acota al borde legal del solver en la franja junto a las paredes laterales, por el «Fallo del sistema» del primer punto. [#244](https://github.com/rafaallendes-boop/squash-clash/pull/244)

**Versión 1.0 y tienda (16 y 17 dic)**

- La build de TestFlight vuelve a compartir la carpeta Documents, para poder exportar las métricas. [#242](https://github.com/rafaallendes-boop/squash-clash/pull/242)
- Privacidad y Soporte dentro de la app, licencia OFL verificada y `bundleVersion` 1.0. [#247](https://github.com/rafaallendes-boop/squash-clash/pull/247)
- Privacidad y Soporte abren Safari, y el archivo de App Store no comparte Documents. [#249](https://github.com/rafaallendes-boop/squash-clash/pull/249)
- Ficha de la 1.0 corregida. [#250](https://github.com/rafaallendes-boop/squash-clash/pull/250)
- El archivo de App Store no crea archivos de métricas, y la tarjeta de resultado no acepta toques mientras entra. [#255](https://github.com/rafaallendes-boop/squash-clash/pull/255)
- Números de build 2130 y 2131, en commits directos a `main` sin cambios de archivos (`982116aa` y `65102706`). La 2130 se subió antes, desde `d459bbc3`, con el mismo contenido que `982116aa`.

**Tutorial y práctica (16 a 20 dic)**

- Tutorial del primer rally guiado, con timing asistido dentro del tutorial y aviso de estamina. [#251](https://github.com/rafaallendes-boop/squash-clash/pull/251) · [spec](superpowers/specs/2026-12-16-tutorial-primer-rally-y-estamina.md) ([#246](https://github.com/rafaallendes-boop/squash-clash/pull/246))
- Primer golpe guiado corregido y Ajustes simplificado. [#253](https://github.com/rafaallendes-boop/squash-clash/pull/253)
- Vuelven las ofertas de «Practicar recepción» y «Practicar volea», que #255 había suspendido. [#256](https://github.com/rafaallendes-boop/squash-clash/pull/256)

**Carrera, partido y ambiente (20 dic)**

- Camino a Los Ángeles en tres capítulos y once etapas, con jefes y final al mejor de tres. [#257](https://github.com/rafaallendes-boop/squash-clash/pull/257)
- Partido a 7 (valor inicial), a 11 o al mejor de tres games a 7; desafío diario, tarjeta para compartir y «Enviar comentarios». [#258](https://github.com/rafaallendes-boop/squash-clash/pull/258)
- Público e inmersión: gradas, luces y cámara fuera del rally. [#259](https://github.com/rafaallendes-boop/squash-clash/pull/259)
- Las pruebas PlayMode abren la Game View sin robar el foco en macOS (solo arnés). [#261](https://github.com/rafaallendes-boop/squash-clash/pull/261)

**Golpe asistido (20 y 21 dic)**

- Golpe asistido opcional y diagnóstico de revés y drive. [#260](https://github.com/rafaallendes-boop/squash-clash/pull/260)
- Guía de ritmo en tres pasos: apunta, carga y suelta. [#262](https://github.com/rafaallendes-boop/squash-clash/pull/262)
- El golpe asistido queda activado por defecto, con interruptor en Pausa y puntos en el tutorial. [#267](https://github.com/rafaallendes-boop/squash-clash/pull/267)

**Imagen, movimiento, repetición y Camino (21 y 22 dic)**

- Menú inicial reordenado, con los modos en una rejilla sobre la chapa. [#263](https://github.com/rafaallendes-boop/squash-clash/pull/263)
- Show Court, cuarta cancha: es la de la Gran final y también se elige en Ajustes y en «Prepara el partido». Además, estela blanca de la pelota, rastro de raqueta y sombra bajo los jugadores. [#264](https://github.com/rafaallendes-boop/squash-clash/pull/264)
- Animaciones de movilidad: split-step, preparación temprana, estocada y recuperación. [#265](https://github.com/rafaallendes-boop/squash-clash/pull/265)
- Jugador y rival 3D estilizados. [#266](https://github.com/rafaallendes-boop/squash-clash/pull/266)
- Ángulos de transmisión en la repetición del «Mejor punto» (RAL-210). [#268](https://github.com/rafaallendes-boop/squash-clash/pull/268) · [spec](superpowers/specs/2026-12-21-psa-replay-angles.md)
- Camino a Los Ángeles en 16 etapas y cuatro capítulos (RAL-209). [#269](https://github.com/rafaallendes-boop/squash-clash/pull/269) · [spec](superpowers/specs/2026-12-21-camino-los-angeles-expansion.md)
- Compartir el «Mejor punto» como video vertical 9:16 (RAL-212). [#271](https://github.com/rafaallendes-boop/squash-clash/pull/271) · [spec](superpowers/specs/2026-12-21-best-point-vertical-share.md) · [informe](reviews/2026-12-21-best-point-vertical-share.md). La revisión de Claude no es independiente y no hubo revisión cruzada de Codex.

**Reglas de trabajo y estado (15 y 16 dic)**

- AGENTS.md y CLAUDE.md quedan solo con lo vigente y con el tope de Codex sobre la ventana semanal. [#240](https://github.com/rafaallendes-boop/squash-clash/pull/240), [#241](https://github.com/rafaallendes-boop/squash-clash/pull/241) y [#243](https://github.com/rafaallendes-boop/squash-clash/pull/243)
- Actualizaciones de este roadmap y de TestFlight del 15 dic. [#225](https://github.com/rafaallendes-boop/squash-clash/pull/225), [#230](https://github.com/rafaallendes-boop/squash-clash/pull/230), [#232](https://github.com/rafaallendes-boop/squash-clash/pull/232) y [#236](https://github.com/rafaallendes-boop/squash-clash/pull/236)

## Build grande

**Actualización del 22 dic, 20:20.** La build grande sale como **1.0.1** e incluye la intro «VS» y la celebración, RAL-211, los jefes con personalidad y Pase Pro (lotes 1, 2, 4 y 5). Detalle, pruebas y límites en el [informe](reviews/2026-12-22-build-1.0.1.md). Lo que sigue en esta sección y en «En curso» es el corte de las 07:31.

Rafael, 22 dic a las 07:28, literal: «Finalmente todas estas mejoras que vayan en una build grande. Y esa si hoy aprueba Apple sería la build principal».

La build grande lleva lo que quede **fusionado y con las puertas en verde** de:

| Incluye | Estado a las 07:31 |
|---|---|
| Pase Pro 3D + Show Court, con el encargo del arnés | Sin permiso de fusión. El encargo del arnés está en curso |
| Intro «VS» y celebración | Sin fusionar |
| Pulido de RAL-212: franjas planas de los clips 9:16 y fallo de «Demo» | Sin fusionar |
| RAL-211: zonas táctiles de 44 pt en el iPhone SE | Sin fusionar |
| Esta actualización del roadmap ([#272](https://github.com/rafaallendes-boop/squash-clash/pull/272)) | Sin fusionar |

Cada fusión necesita el sí de Rafael sobre el head exacto. Lo que ya está en `main`, hasta #271, forma parte de la base.

**D2 de RAL-212, confirmada.** `main` ya trae el video 9:16, que muestra la cuenta `@squashtitans`, y la spec pedía que Rafael confirmara que existe y es suya antes de publicar una build con el clip. El 22 dic a las 07:36 hora de Chile, en el chat de SC-PM, Rafael dijo, literal: «La cuenta de squashtitans es mía» ([spec §10](superpowers/specs/2026-12-21-best-point-vertical-share.md)).

## En curso

Estado a las 07:31 del 22 dic. Las ramas de la primera tabla viven solo en el Mac: no están publicadas ni tienen PR.

| Trabajo | Estado | Falta |
|---|---|---|
| Intro «VS» y celebración | Rama `rafaallendes-boop/feat-intro-vs-psa`, head `f21987f9`, con `main` `bea9ff95` integrado. Sobre `5db5bc7f` las suites completas dieron EditMode 2203/2203 y PlayMode 2453/2457, con los 4 fallos en tests nuevos. El head nuevo incluye el cambio de aserciones que Rafael autorizó a las 07:12 para 2 de esos tests. | Los otros 2 tests. No hay registro de puertas sobre el head nuevo, ni de revisión cruzada. |
| Pase Pro 3D y Show Court | Rama `rafaallendes-boop/feat-pase-pro-3d-show-court`, head `90b82c6a`. Sin permiso de fusión. | El encargo del arnés y su revisión (ver abajo). |
| Arnés del instante del saque | Rama `rafaallendes-boop/pase-pro-harness-serve-instant`, desde `90b82c6a`, con un cambio sin commit en `ZPointReactionPoseTests.cs`. | Commit, corrida y revisión. |
| Pulido de RAL-212: franjas planas y «Demo» | Rama `rafaallendes-boop/polish-ral212-clips`, sin commits sobre `bea9ff95` y con cambios sin commit en dos archivos de test. | Implementación, puertas y revisión. |
| [RAL-211](https://linear.app/rallyiq/issue/RAL-211): zonas táctiles de 44 pt en el iPhone SE | Rama `rafaallendes-boop/ral211-touch-targets-44pt`, con la spec en `3465cab7` (07:23) y tests sin commit. | Implementación, puertas y revisión. |

**PR abiertas**, además de la que trae este corte ([#272](https://github.com/rafaallendes-boop/squash-clash/pull/272)):

| PR | Qué es | Estado |
|---|---|---|
| [#270](https://github.com/rafaallendes-boop/squash-clash/pull/270) | Completa los comandos de Orca en CLAUDE.md | Abierta |
| [#248](https://github.com/rafaallendes-boop/squash-clash/pull/248) | Privacidad y soporte para App Store 1.0, sobre `gh-pages` | Abierta. `origin/gh-pages` sigue en `ee128d66`, del 16 dic |
| [#193](https://github.com/rafaallendes-boop/squash-clash/pull/193) | Game Center: logros y rankings | Borrador. Superada el 22 dic por la rama `claude/project-thread-2gjkwy` ([IDs para App Store Connect](release/2026-12-22-game-center.md)); se puede cerrar sin fusionar |
| Titan Motion 2.0 (25–26 dic) | Movimiento, golpes, manos y siluetas de los dos jugadores, sin cambiar el partido. Cuatro PR encadenadas sobre la #294, ramas `claude/titan-motion-1-slice` a `claude/titan-motion-4-points` ([informe](reviews/2026-12-25-titan-motion.md)) | Borrador. Falta verlo y medirlo en el iPhone, la revisión de Codex y las decisiones de Rafael |
| Game Center sobre `main` (22 dic) | 14 logros y 3 tablas para el Camino de 16 etapas, el desafío diario y «Entrena tu golpe». Rama `claude/project-thread-2gjkwy` | Borrador sin compilar en Unity. Faltan los logros en App Store Connect, las puertas en el Mac y una `release-ios.sh --export` de prueba |

**Sobre Pase Pro.** A las 07:12 Rafael dijo, literal: «Pase Pro: buscar la causa en el código del lote sin cambiar el test protegido ni su tolerancia y sin otra repetición. Si no aparece la causa, queda fuera de la build grande.» A las 07:17 la investigación concluyó que `ZPointReactionPoseSimulationTests` difiere en un ULP (1,42e-11 ms en `DeltaMs`) según el instante real del saque, y que el lote no llega a ese cálculo. Los mismos dos valores ya habían salido el 6 dic en la prueba (a) de `ZReplayRecorderTests` ([AGENTS §3](../AGENTS.md#3-reglas-inamovibles)). Es un análisis de Claude sin revisión independiente; el informe está en la rama local, en `docs/validation/evidence/2026-12-21-pase-pro-3d-show-court/root-cause/`.

A las 07:23 Rafael autorizó un encargo aparte. A la pregunta «¿Autorizas un encargo aparte para que el test protegido de Pase Pro controle el instante del saque, cambiando su arnés sin tocar la tolerancia?» respondió, literal: «Sí, autorizar ese encargo aparte». No aprueba fusionar Pase Pro ni el cambio del test, y las corridas fallidas anteriores siguen registradas como fallidas.

## TestFlight y App Store

Lo que consta en el repo o en registros locales del Mac. Una subida correcta no acredita que Apple haya procesado o aprobado la build, ni a qué grupo llegó.

| Fecha | Build | Lo que consta | Registro |
|---|---|---|---|
| 16 dic | `50f3c2e0` | Subida correcta a las 18:45 | Local: `sc-briefs/testflight-50f3c2e0-20261216/upload.log` |
| 17 dic | 1.0 (2125) | Rafael reportó con ella un fallo del golpe guiado en el iPhone | [Informe](reviews/2026-12-17-guided-release-and-settings.md) |
| 17 dic | 1.0 (2128) | Con ella apareció la cancha de práctica sin HUD, corregida en #255 | [Informe](reviews/2026-12-17-result-card-and-store-metrics.md) |
| 17 dic | 1.0 (2130) | Subida correcta a las 19:30, desde `d459bbc3` (head de la rama de #255) | Local: worktree `fix-result-card-store-metrics`, `Logs/result-fix-evidence/` (`upload-confirmed.txt`, `head.txt` y `archive-verified.txt`) |
| 17 dic | 1.0 (2131), perfil de App Store | Subida correcta a las 20:24, sobre `65102706`, sin Documents compartida y sin métricas locales | Local: worktree `app-store-2131`, `Logs/store-2131/` |
| 21 dic | 1.0 (2245) | La descripción de [#269](https://github.com/rafaallendes-boop/squash-clash/pull/269) la cita como corte de Rafael de las 09:03; 2245 es el conteo de commits de `88a404d7` (#267) | No encontré registro de su subida |

- **Posteriores al 21 dic.** No encontré registro de ninguna build con `bea9ff95` ni con RAL-210, RAL-209 o RAL-212.
- **App Store 1.0.** La 1.0 con la build 2131 **sigue en revisión de Apple, con publicación manual**, según el encargo de este corte. No lo comprobé en App Store Connect, no hay registro versionado y no consta una aprobación. Esa build no incluye lo fusionado desde #256.
- **Probadores externos.** El último dato versionado es el del 15 dic, que sigue abajo.

**Registro del 15 dic**

- **TestFlight (15 dic, datos de App Store Connect de la tarde).** App «Squash Titans», versión 0.1.0. La ronda recién empieza: todavía no hay probadores externos, fallos ni comentarios.
  - **Build 1954** (`28b8f80f`, merge de #226): aprobada en la revisión beta de Apple («Approved»). Está en los grupos «Equipo» (interno) y «Probadores externos». 1 invitación, sin instalaciones de probadores. Es la build instalada en el iPhone de Rafael, por TestFlight (Rafael, 15:36: «ya mandé a review la build 1954. También es la que está instalada en mi telefono»).
  - **Build 2018** (`5f0d2474`, merge de #231, rival nuevo): subida el 15 dic a las 17:01 Chile, con su «Qué probar» propio que pregunta por el rival. Tras aprobarse la 1954, Claude la agregó al grupo «Probadores externos» a pedido de Rafael («Puedes agregar tu la 2018 al grupo externo?») y Apple la aprobó al instante. Está en «Equipo» y «Probadores externos»: quien entre por el link instala la 2018.
  - **Build 1946** (`e310e0ec`, merge de #224): «Ready to Submit», solo en el grupo «Equipo» (interno). 1 invitación, sin instalaciones.
  - **Pruebas externas:** listas para empezar; las builds 1954 y 2018 están aprobadas. Rafael buscará probadores con un video en Instagram (15:36: «cuando se apruebe, crearé un video en instagram para bsucar gente que quiera probarla»). El grupo externo con link público y los textos de la beta ya están en App Store Connect.
  - **Política de privacidad y página de soporte:** listas y publicadas con las correcciones y el nombre «Squash Titans» (Rafael, 15 dic, 15:37: «si, ya está lista la pagina de privacidad y soporte»). Ya no están pendientes antes de la tienda. **Superado el 16 dic:** el cierre de la 1.0 pide alinear el texto antes del envío a Apple ([registro](reviews/2026-11-18-po-approvals.md#16-dic-2026--cierre-de-app-store-10-sp-82)), y eso está en [#248](https://github.com/rafaallendes-boop/squash-clash/pull/248), sin fusionar.
  - Correspondencia de builds y commits según [AGENTS §6](../AGENTS.md#6-estado-actual-15-dic-2026-tarde). Qué probar: [ficha §9](release/2026-12-11-ficha-lista.md#9-testflight-textos-de-la-primera-build). [AGENTS §7](../AGENTS.md#7-autorizaciones-vigentes)

## Pendiente

**Decisiones y acciones de Rafael**

- **Intro «VS».** Los 2 tests nuevos sin autorización de cambio: `TwentyIntrosLeaveNothingBehind` y `Rematch_CutsItAtOnce_AndItHappensAgain`. Se pueden corregir en la implementación sin cambiar sus aserciones.
- **Pase Pro.** Con el resultado del encargo del arnés y su revisión, decidir si se aprueba el cambio del test y la fusión.
- **RAL-212.** Las observaciones de la revisión: franjas planas en «A ras de cancha» (en pulido), pantalla que puede quedar sin apagarse tras «Demo» en builds de desarrollo (en pulido) y el letrero de la Show Court cortado en dos ángulos, con la decisión D3 de la spec sin registrar. El informe de la entrega ubica las franjas en «esquina de vidrio»; la revisión midió que salen en «A ras de cancha» (registro local: `sc-work-reviews/2026-12-22-review-pr271-ral212.md`).
- **App Store 1.0.** La ficha y la publicación son de Rafael ([AGENTS §7](../AGENTS.md#7-autorizaciones-vigentes)). Con la 2131 en revisión, falta publicar la privacidad y el soporte de [#248](https://github.com/rafaallendes-boop/squash-clash/pull/248): el registro del 16 dic pedía hacerlo antes del envío y `origin/gh-pages` no ha cambiado.
- **Prueba presencial con 3–5 personas.** No hay resultados en el repo. [RAL-132](https://linear.app/rallyiq/issue/RAL-132/ola0-prueba-presencial-con-3-a-5-personas), [guion](release/2026-12-15-guion-prueba-presencial.md).

**Comprobar en el iPhone** (sin registro en el repo de que se haya hecho)

- De hasta el 15 dic: el Reto (copiar, pegar y jugar un código), el idioma en caliente, el aviso de reseña (solo en prod), «Too early!», «Too late!» y «Your record: 0 Perfects» en el SE en inglés, el rombo de 8 ejes y el Control nuevo (#226), el par Derecha/Revés (#223), la versión en Ajustes (#221), «Practicar volea» y «Practicar recepción».
- Del tutorial guiado: CA-14 a CA-17 ([#251](https://github.com/rafaallendes-boop/squash-clash/pull/251)) y el recorrido completo tras [#253](https://github.com/rafaallendes-boop/squash-clash/pull/253).
- De #258: ambos idiomas en pantallas compactas, la transición entre games, el cambio de fecha local, el borrador de correo y la hoja que recibe la tarjeta.
- De [#269](https://github.com/rafaallendes-boop/squash-clash/pull/269): que la lista de etapas se desplace con el dedo partiendo desde una placa, que un arrastre no abra la etapa y un toque sí, y la lectura en SE y 16 Pro con el retrato del capítulo III. Su revisión final recomienda confirmar el desplazamiento antes de abrir la build a probadores externos.
- De [#259](https://github.com/rafaallendes-boop/squash-clash/pull/259): el aspecto en SE y Pro, el rendimiento del shader, el botón «Seguir» en las tomas de pausa (casi ilegible en las capturas) y si se nota la reacción de la tribuna.
- De [#266](https://github.com/rafaallendes-boop/squash-clash/pull/266): que se distingan humano y rival sin mirar el marcador, la raqueta y la pelota entre las cuerdas, la rodilla y la zapatilla en una estocada larga, y los cuadros por segundo.
- De [#255](https://github.com/rafaallendes-boop/squash-clash/pull/255): que ya no aparezca la cancha de práctica sin HUD.
- De [#263](https://github.com/rafaallendes-boop/squash-clash/pull/263) (menú inicial en SE y Pro), [#264](https://github.com/rafaallendes-boop/squash-clash/pull/264) (Show Court, estelas y sombras), [#265](https://github.com/rafaallendes-boop/squash-clash/pull/265) (animaciones de movilidad) y [#268](https://github.com/rafaallendes-boop/squash-clash/pull/268) (ángulos de la repetición): falta verlos.
- De [#256](https://github.com/rafaallendes-boop/squash-clash/pull/256) (ofertas de práctica), [#257](https://github.com/rafaallendes-boop/squash-clash/pull/257) (Camino por capítulos) y [#260](https://github.com/rafaallendes-boop/squash-clash/pull/260) (golpe asistido): sus PR registran que no hubo prueba en el teléfono.
- Del video 9:16: la hoja real, Instagram y WhatsApp, el tiempo de exportación, la memoria, las interrupciones, el disco lleno y los colores tras la compresión ([spec §9](superpowers/specs/2026-12-21-best-point-vertical-share.md)).
- «Dos paredes» sí está comprobado: Rafael probó la 1924 y dijo, literal: «Ahora si, se siente mucho mejor el dos paredes.» [#219](https://github.com/rafaallendes-boop/squash-clash/pull/219)

**Trabajo técnico abierto**

- Intermitencias: [#252](https://github.com/rafaallendes-boop/squash-clash/issues/252) (`ZVsPlateTests.C2`), [#254](https://github.com/rafaallendes-boop/squash-clash/issues/254) (`PlayerWalkthrough` y CA-10(e)) y [#122](https://github.com/rafaallendes-boop/squash-clash/issues/122) (`Benchmark_DiscardsWarmup`).
- **Búfer de 60 s.** La medición en iPhone necesita una ventana §8 y la aprobación de la pregunta 2; la implementación, su propia aprobación. [#174](https://github.com/rafaallendes-boop/squash-clash/pull/174), [registro del 9 dic](reviews/2026-11-18-po-approvals.md).
- El resto de las observaciones abiertas está en [AGENTS §6](../AGENTS.md#6-estado-actual-15-dic-2026-tarde), que tiene corte del 16 dic.
