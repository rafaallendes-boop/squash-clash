# Roadmap de trabajo — Squash Clash

Corte del 15 dic 2026, con `main` en `e310e0ec` (merge de #224, solo documentación). El iPhone tiene la 1924 (`0.1.0+52e64df3 prod`), con la guardia de globo de #219 y sin #221–#223. Fusiones comprobadas con `git log --first-parent` y `gh`. Los hitos de etapa están en la [spec v0.3, §15](superpowers/specs/2026-10-20-squash-clash-design-v0.3.md#15-roadmap-incremental-aprobadod13).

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

## En curso

- #188 y #189 (globo defensivo y alcance del rival) quedaron al día con `main` el 15 dic, pero el PlayMode de la pila da 1901/1912: 11 tests de pantallas que esperan que el rival llegue a sacar en una partida con piloto automático ya no llegan. D4 sin confirmar para Completo. #188 sola ya da 14 fallos, así que la causa está en #188. Fuera de la build. [informe](https://github.com/rafaallendes-boop/squash-clash/pull/189)
- #193 (Game Center) sigue abierta, fuera de las builds. Rafael la dejó fuera por ahora.

PRs abiertas al 15 dic: [#188](https://github.com/rafaallendes-boop/squash-clash/pull/188) (globo defensivo del rival), [#189](https://github.com/rafaallendes-boop/squash-clash/pull/189) (alcance del rival, va sobre #188) y [#193](https://github.com/rafaallendes-boop/squash-clash/pull/193) (Game Center).

## Después de TestFlight

En cola para después de la ronda de TestFlight; sin desarrollo por ahora (SC-Lead, 15 dic).

- Devolver el reto.
- Puntos por lado en porcentaje.
- Línea con el informe del rival en la placa de la etapa.

## Pendiente

- **Ver en el iPhone lo que falta.** El 13 dic Rafael probó la 1875, la 1884 y la 1886 y dijo, literal: «Si, lo veo bien hasta el minuto.» Siguen sin comprobar en el teléfono el Reto (copiar, pegar y jugar un código), el idioma en caliente, el aviso de reseña (solo en prod) y «Too early!», «Too late!» y «Your record: 0 Perfects» en el SE en inglés. [#201](https://github.com/rafaallendes-boop/squash-clash/pull/201)
- **Versión para la tienda.** `bundleVersion` sigue en `0.1.0`; la reseña «una vez por versión» y la carga a App Store Connect exigen subirla en cada publicación. [#202](https://github.com/rafaallendes-boop/squash-clash/pull/202), [#197](https://github.com/rafaallendes-boop/squash-clash/pull/197)
- **Renovar el perfil.** El perfil vigente `133c6cfb` vence el 16 dic a las 12:34 Chile ([AGENTS §8](../AGENTS.md#8-firma-e-instalación)); hay que renovarlo antes de esa hora, o pasar a la firma del equipo pagado. Falta ver en el teléfono «Practicar volea» y «Practicar recepción».
- **Medir el búfer de 60 s en iPhone.** Medir eventos, CPU y pico de memoria con una ventana §8 y la aprobación de la pregunta 2. Rafael aprobó el tope para la propuesta. La implementación requiere su propia aprobación. [#174](https://github.com/rafaallendes-boop/squash-clash/pull/174), [registro del 9 dic](reviews/2026-11-18-po-approvals.md).
- **Prueba presencial con 3–5 personas.** Estado «Esperando a Rafael». La sesión y sus resultados siguen pendientes. [RAL-132](https://linear.app/rallyiq/issue/RAL-132/ola0-prueba-presencial-con-3-a-5-personas), [prueba de producto de #178](https://github.com/rafaallendes-boop/squash-clash/pull/178).
- **«Dos paredes».** Rafael probó la 1924 y dijo, literal: «Ahora si, se siente mucho mejor el dos paredes.» [#219](https://github.com/rafaallendes-boop/squash-clash/pull/219)
- **TestFlight.** Activo: Rafael subió la app «Squash Titans» a TestFlight (15 dic). Build y versión subidas: (por confirmar con Rafael); ningún documento de `main` `e310e0ec` las registra. La ronda de pruebas con los textos de «Qué probar» está en la [ficha §9](release/2026-12-11-ficha-lista.md#9-testflight-textos-de-la-primera-build). Antes de la tienda, Rafael tiene que actualizar la política de privacidad y la página de soporte publicadas, que todavía dicen que los archivos se ven en Archivos y que la versión está en el menú, y decidir las preguntas abiertas de la ficha. [AGENTS §7](../AGENTS.md#7-autorizaciones-vigentes)
