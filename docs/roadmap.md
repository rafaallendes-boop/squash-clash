# Roadmap de trabajo — Squash Clash

Corte del 12 dic 2026, con `main` en `fa62e195`. El iPhone sigue con la 1676 (`295aa980`, código de `5e834c4`); nada de lo fusionado el 11 y 12 dic está instalado. Fusiones comprobadas con `git log --first-parent` y `gh`. Los hitos de etapa están en la [spec v0.3, §15](superpowers/specs/2026-10-20-squash-clash-design-v0.3.md#15-roadmap-incremental-aprobadod13).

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

- «Camino a Lima»: escalera de 8 etapas contra rivales inventados, del club a la final en Lima, con progreso guardado en el teléfono. [#190](https://github.com/rafaallendes-boop/squash-clash/pull/190) · [spec](superpowers/specs/2026-12-11-camino-a-lima.md)
- Inglés según el idioma del iPhone, con tabla de textos propia en el núcleo. [#192](https://github.com/rafaallendes-boop/squash-clash/pull/192) · [spec](superpowers/specs/2026-12-11-ingles.md)
- Auditoría pre-TestFlight (solo documentación, propuestas para Rafael). [#197](https://github.com/rafaallendes-boop/squash-clash/pull/197) · [informe](reviews/2026-12-12-auditoria-pre-testflight.md)
- Movilidad humana en partido: tramo DEV con cuatro perfiles, apagado por defecto. [#198](https://github.com/rafaallendes-boop/squash-clash/pull/198) · [informe](reviews/2026-12-12-movilidad-en-partido.md)
- Recorrido del revisor de App Store: PlayMode del perfil de jugador en español e inglés, en SE y Pro, que falla ante cualquier error. [#199](https://github.com/rafaallendes-boop/squash-clash/pull/199)
- Matriz de layout con iPhone 17 Pro Max (1320×2868) e iPhone 16 (1179×2556). [#200](https://github.com/rafaallendes-boop/squash-clash/pull/200)
- Inglés completo con guarda: recorrido bilingüe que falla si aparece texto del otro idioma; el aviso de la fuente pasa por `Loc`. [#201](https://github.com/rafaallendes-boop/squash-clash/pull/201)
- Petición nativa de reseña de la App Store tras victorias elegibles (3 partidos en 2 días, una vez por versión, 120 días). [#202](https://github.com/rafaallendes-boop/squash-clash/pull/202)

## En curso

- Nada en curso en `main`. Las PR abiertas sin revisar están en [AGENTS §6](../AGENTS.md#6-estado-actual-12-dic-2026).
- **Game Center**, rama `feat/game-center` ([#193](https://github.com/rafaallendes-boop/squash-clash/pull/193)): 10 logros y 2 tablas, botón «Logros» solo con sesión. Faltan la revisión cruzada, las puertas en el Mac y que el PO cree los IDs en App Store Connect. [IDs y pasos](release/2026-12-11-game-center.md)
- **Reto entre compañeros**, rama `feat/reto` sobre `feat/game-center` ([#195](https://github.com/rafaallendes-boop/squash-clash/pull/195)): «Retar a un amigo» copia un código de 8 caracteres y «Aceptar reto» juega contra el mismo rival. Faltan la revisión cruzada, las puertas en el Mac y probarlo en un iPhone. [Informe](reviews/2026-12-11-reto.md)
- **Ajustes**, rama `feat/ajustes` sobre `feat/reto` ([#196](https://github.com/rafaallendes-boop/squash-clash/pull/196)): pantalla desde una píldora del menú con sonido, música, mano, vibración e idioma («Automático (iPhone)», «Español» o «English»). Faltan la revisión cruzada, las puertas en el Mac y probarlo en un iPhone. [Informe](reviews/2026-12-11-ajustes.md)

## Pendiente

- **Ver en el iPhone lo del 11 y 12 dic.** Instalar una build con #190, #192, #201 y #202 en una ventana §8 y comprobar: Camino a Lima, el arranque en inglés, español y un tercer idioma, el aviso de reseña (solo en prod) y los desbordes en inglés del SE: «All-rounder» a lo ancho en la placa «vs» y en el marcador, y los dudosos «Too early!», «Too late!» y «Your record: 0 Perfects». [#201](https://github.com/rafaallendes-boop/squash-clash/pull/201)
- **Movilidad en partido.** Decidir si se activa fuera de DEV y con qué perfiles (decisión de Rafael). [#198](https://github.com/rafaallendes-boop/squash-clash/pull/198)
- **Versión para la tienda.** `bundleVersion` sigue en `0.1.0`; la reseña «una vez por versión» y la carga a App Store Connect exigen subirla en cada publicación. [#202](https://github.com/rafaallendes-boop/squash-clash/pull/202), [#197](https://github.com/rafaallendes-boop/squash-clash/pull/197)
- **Renovar el perfil.** El perfil vigente `133c6cfb` vence el 16 dic a las 12:34 Chile ([AGENTS §8](../AGENTS.md#8-firma-e-instalación)); hay que renovarlo antes de esa hora. Desde el 11 dic el iPhone tiene la 1676 (`295aa98`), instalada por wifi con ese perfil. Falta ver en el teléfono «Practicar volea» y «Practicar recepción».
- **Medir el búfer de 60 s en iPhone.** Medir eventos, CPU y pico de memoria con una ventana §8 y la aprobación de la pregunta 2. Rafael aprobó el tope para la propuesta. La implementación requiere su propia aprobación. [#174](https://github.com/rafaallendes-boop/squash-clash/pull/174), [registro del 9 dic](reviews/2026-11-18-po-approvals.md).
- **Prueba presencial con 3–5 personas.** Estado «Esperando a Rafael». La sesión y sus resultados siguen pendientes. [RAL-132](https://linear.app/rallyiq/issue/RAL-132/ola0-prueba-presencial-con-3-a-5-personas), [prueba de producto de #178](https://github.com/rafaallendes-boop/squash-clash/pull/178).
- **TestFlight.** La primera ronda se definió para probadores internos. El pago de Apple y TestFlight son exclusivos del PO. La publicación de una build en TestFlight sigue sin verificar. [#151](https://github.com/rafaallendes-boop/squash-clash/pull/151), [AGENTS §7](../AGENTS.md#7-autorizaciones-vigentes).
