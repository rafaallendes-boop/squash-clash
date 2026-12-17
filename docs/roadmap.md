# Roadmap de trabajo — Squash Titans

Corte del 15 dic 2026 (tarde), con `main` en `84fb868e` (merge de #229, solo documentación; el último cambio de juego es #226, `28b8f80f`). El iPhone tiene la build 1954 (`28b8f80f`) por TestFlight; antes tenía la 1924 por cable. El nombre oficial del juego es «Squash Titans» desde el 15 dic. Fusiones comprobadas con `git log --first-parent` y `gh`. Los hitos de etapa están en la [spec v0.3, §15](superpowers/specs/2026-10-20-squash-clash-design-v0.3.md#15-roadmap-incremental-aprobadod13).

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

## En curso

- #193 (Game Center) sigue abierta, fuera de las builds. Rafael la dejó fuera por ahora.
- **Game Center**, rama `feat/game-center` ([#193](https://github.com/rafaallendes-boop/squash-clash/pull/193)): 10 logros y 2 tablas, botón «Logros» solo con sesión; se activa solo en el archivo de distribución (`SC_RELEASE_ARCHIVE=1`). Faltan la revisión cruzada, las puertas en el Mac y que el PO cree los IDs en App Store Connect. [IDs y pasos](release/2026-12-11-game-center.md)

PRs abiertas al 15 dic: [#193](https://github.com/rafaallendes-boop/squash-clash/pull/193) (Game Center).

## Después de TestFlight

En cola para después de la ronda de TestFlight; sin desarrollo por ahora (SC-Lead, 15 dic).

- Devolver el reto.
- Puntos por lado en porcentaje.
- Línea con el informe del rival en la placa de la etapa.

## Pendiente

- **Ver en el iPhone lo que falta.** El 13 dic Rafael probó la 1875, la 1884 y la 1886 y dijo, literal: «Si, lo veo bien hasta el minuto.» Siguen sin comprobar en el teléfono el Reto (copiar, pegar y jugar un código), el idioma en caliente, el aviso de reseña (solo en prod) y «Too early!», «Too late!» y «Your record: 0 Perfects» en el SE en inglés. [#201](https://github.com/rafaallendes-boop/squash-clash/pull/201)
- **Versión para la tienda.** `bundleVersion` ya está en `1.0` desde #247. Sigue pendiente generar y verificar el archivo para App Store. [#247](https://github.com/rafaallendes-boop/squash-clash/pull/247), [ficha §9.3](release/2026-12-11-ficha-lista.md#93-documents-y-archivo-de-app-store-10)
- **Ver en el iPhone lo nuevo.** El rombo de 8 ejes y el Control nuevo (#226); el par Derecha/Revés (#223) y la versión en Ajustes (#221). Faltan también «Practicar volea» y «Practicar recepción». El perfil gratuito `133c6cfb` vence el 16 dic a las 12:34 Chile; desde entonces se instala por TestFlight.
- **Medir el búfer de 60 s en iPhone.** Medir eventos, CPU y pico de memoria con una ventana §8 y la aprobación de la pregunta 2. Rafael aprobó el tope para la propuesta. La implementación requiere su propia aprobación. [#174](https://github.com/rafaallendes-boop/squash-clash/pull/174), [registro del 9 dic](reviews/2026-11-18-po-approvals.md).
- **Prueba presencial con 3–5 personas.** Estado «Esperando a Rafael». La sesión y sus resultados siguen pendientes. [RAL-132](https://linear.app/rallyiq/issue/RAL-132/ola0-prueba-presencial-con-3-a-5-personas), [guion de la prueba](release/2026-12-15-guion-prueba-presencial.md), [prueba de producto de #178](https://github.com/rafaallendes-boop/squash-clash/pull/178).
- **«Dos paredes».** Rafael probó la 1924 y dijo, literal: «Ahora si, se siente mucho mejor el dos paredes.» [#219](https://github.com/rafaallendes-boop/squash-clash/pull/219)
- **TestFlight (15 dic, datos de App Store Connect de la tarde).** App «Squash Titans», versión 0.1.0. La ronda recién empieza: todavía no hay probadores externos, fallos ni comentarios.
  - **Build 1954** (`28b8f80f`, merge de #226): aprobada en la revisión beta de Apple («Approved»). Está en los grupos «Equipo» (interno) y «Probadores externos». 1 invitación, sin instalaciones de probadores. Es la build instalada en el iPhone de Rafael, por TestFlight (Rafael, 15:36: «ya mandé a review la build 1954. También es la que está instalada en mi telefono»).
  - **Build 2018** (`5f0d2474`, merge de #231, rival nuevo): subida el 15 dic a las 17:01 Chile, con su «Qué probar» propio que pregunta por el rival. Tras aprobarse la 1954, Claude la agregó al grupo «Probadores externos» a pedido de Rafael («Puedes agregar tu la 2018 al grupo externo?») y Apple la aprobó al instante. Está en «Equipo» y «Probadores externos»: quien entre por el link instala la 2018.
  - **Build 1946** (`e310e0ec`, merge de #224): «Ready to Submit», solo en el grupo «Equipo» (interno). 1 invitación, sin instalaciones.
  - **Pruebas externas:** listas para empezar; las builds 1954 y 2018 están aprobadas. Rafael buscará probadores con un video en Instagram (15:36: «cuando se apruebe, crearé un video en instagram para bsucar gente que quiera probarla»). El grupo externo con link público y los textos de la beta ya están en App Store Connect.
  - **Política de privacidad y página de soporte:** listas y publicadas con las correcciones y el nombre «Squash Titans» (Rafael, 15 dic, 15:37: «si, ya está lista la pagina de privacidad y soporte»). Ya no están pendientes antes de la tienda.
  - Correspondencia de builds y commits según [AGENTS §6](../AGENTS.md#6-estado-actual-15-dic-2026-tarde). Qué probar: [ficha §9](release/2026-12-11-ficha-lista.md#9-testflight-textos-de-la-primera-build). [AGENTS §7](../AGENTS.md#7-autorizaciones-vigentes)
