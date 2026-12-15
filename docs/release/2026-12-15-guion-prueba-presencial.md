# Guion de la prueba presencial con 3 a 5 personas

Escrito el 15 dic 2026 por un subagente Claude Sonnet, por encargo de Claude (Opus, product lead) a pedido de Rafael. La revisión de Opus **no es independiente** y no hubo Codex. Es una guía para Rafael: no cambia reglas, umbrales ni criterios del producto. Ticket: [RAL-132](https://linear.app/rallyiq/issue/RAL-132/ola0-prueba-presencial-con-3-a-5-personas). Origen: la «Ola 0» de la [propuesta del 16 nov](../reviews/2026-11-16-camino-a-usuarios.md) (en el historial de git, commit `120e8e34`) y la prueba de producto de [#178](https://github.com/rafaallendes-boop/squash-clash/pull/178).

## 1. Objetivo y preguntas

Ver, con 3 a 5 personas que no conocen el juego, dónde se traban y si quieren volver a jugar. No se mide rendimiento ni se afina nada fino: se busca lo grueso.

La prueba debe responder:

1. **¿Se entiende el gesto sin ayuda?** Apuntar, tirar hacia atrás para cargar y soltar. ¿Lo logran en el primer minuto? ¿Les sirve el tutorial o lo saltan?
2. **¿El rival se siente justo?** ¿Pierden por su error o por algo que no entienden? ¿La dificultad Media es la correcta?
3. **¿Quieren jugar otro partido?** Sin que se les pida. Es la señal más honesta que hay.
4. **¿El rival es predecible?** ¿Dicen cosas como «siempre hace lo mismo» o «ya sé dónde va a tirar»? La respuesta sirve para decidir más adelante si se retoman #188 y #189 (cambios del rival). **Esa decisión queda pendiente**: este guion solo junta evidencia.
5. **¿Se encuentra lo que existe?** «Prepara el partido» (jugador, dificultad, cancha), «Camino a Los Ángeles», «Entrena tu golpe», «Practicar volea» y «Practicar recepción» (aparecen como botón en la tarjeta de resultado de algunos partidos), Reto y Ajustes.
6. **¿Hay algo que moleste o confunda?** Textos cortados, sonido, calor del iPhone, tropiezos.

## 2. Preparación

**Con una semana de margen o el mismo día:**

- **Dónde jugarán.** Dos caminos, y conviene mezclarlos:
  - *En su propio iPhone*, instalando la beta desde el link público de TestFlight (Rafael lo manda por mensaje; no se escribe en ningún documento del repositorio). Sirve para ver la instalación y los modelos reales. Requiere que Apple haya aprobado la revisión beta de la build 1954.
  - *En el iPhone de Rafael*, con la build de TestFlight. Es lo más simple si el link aún no está listo. **No uses un iPhone con el panel DEV**: debe ser la build pública.
- Instala la beta en tu teléfono unas horas antes y juega un partido, para saber que abre.
- Teléfono cargado (mínimo 70 %), modo «No molestar» y sin notificaciones.
- **Sonido:** volumen medio-alto y el interruptor de silencio del iPhone desactivado. El juego tiene música y sonido de cancha, y parte de la información llega por el oído. Deja claro a quien juegue en su teléfono que debe subir el volumen.
- Un lugar tranquilo, con la persona sentada o de pie cómoda, sin público que opine.
- Si usan tu teléfono: borrar los datos de una persona antes de la siguiente no es posible sin reinstalar. Anota quién fue la persona anterior y asume que los **récords y el avance de «Camino a Los Ángeles»** pueden quedar guardados. Si te importa que la siguiente persona parta de cero, usa «Empezar de nuevo» en Camino a Los Ángeles y reinstala la app entre sesiones, o usa su propio teléfono.
- Imprime o abre una copia de la hoja de la §5 por persona, y el cuestionario de la §6. Un cronómetro (el del reloj del teléfono sirve, pero **no en el teléfono que juegan**).

**Consentimiento verbal** (léelo, no lo parafrasees mucho):

> «Estamos probando un juego de squash para iPhone. La que se evalúa es la app, no tú: no hay respuestas buenas o malas. Voy a mirar cómo juegas y a anotar lo que digas, con un alias, no con tu nombre. No grabo tu cara ni tu voz. Puedes parar cuando quieras, sin dar explicaciones. ¿Está bien así?»

Reglas de datos:

- **Solo un alias** (por ejemplo «Persona 1»). No se anota nombre, teléfono ni correo en la hoja. Si hace falta recontactarlos, eso se maneja aparte, con su permiso.
- **No se graba ni la cara ni la voz.** Las frases textuales se anotan a mano.
- **Qué guarda la app**, según la [política publicada](https://rafaallendes-boop.github.io/squash-clash/): en el iPhone quedan sus ajustes, el jugador elegido, los récords, el avance de Camino a Los Ángeles y registros de juego (partidos, puntos, golpes, duración, rendimiento y un identificador aleatorio de la instalación). La app **nunca los envía** y desinstalarla los borra. Lo único que sale es lo que la persona decida mandar por TestFlight (informes de fallo, comentarios y capturas, que ve Apple) o compartir en un reto.
- Si la persona pregunta, dilo así; no prometas nada más.

## 3. Guion minuto a minuto (20 a 30 minutos por persona)

| Minuto | Qué pasa | Qué haces tú |
|---|---|---|
| 0–3 | Bienvenida y consentimiento | Lee la §2. Explica el formato: «Voy a pedirte que juegues y que **pienses en voz alta**: lo que ves, lo que esperas, lo que te confunde. Si algo no se entiende, es culpa del juego, no tuya. No te voy a ayudar mientras juegas, aunque te parezca raro. Al final hablamos.» |
| 3–4 | Entrega del teléfono | Abre la app tú, en el menú de inicio. No expliques nada del juego. Si pregunta «¿cómo se juega?», responde: «Haz lo que harías si lo hubieras bajado tú.» |
| 4–6 | Primer contacto | Tarea 1: **«Juega tu primer partido, sin que yo te explique nada.»** Observa el menú, el tutorial y las pistas. |
| 6–16 | Primer partido | Calla y anota. Mide cuánto dura. No hace falta que lo termine: si pasan 12 minutos o abandona, ya tienes el dato. |
| 16–18 | Pausa corta | «Cuéntame lo último que viste.» Anota textual. |
| 18–20 | Prepara el partido | Tarea 2: **«Cambia la dificultad y el jugador, y juega un rato más.»** Mira si encuentra «Prepara el partido» y si entiende los jugadores y la dificultad. |
| 20–24 | Entrenar | Tarea 3: **«Prueba “Entrena tu golpe” (o la práctica que te ofrezca la app).»** Si la app le ofrece «Practicar recepción» o «Practicar volea» tras un partido, deja que decida solo. |
| 24–27 | Exploración libre | Tarea 4: **«Mira Camino a Los Ángeles, Reto o Ajustes: lo que te llame la atención.»** Observa a dónde va primero. |
| 27–30 | Cuestionario | Quita el teléfono (o déjalo a un lado) y haz el cuestionario de la §6, oral o escrito. Pregunta por último: «¿Qué le dirías a un amigo?» |

Si el tiempo apremia, el mínimo imprescindible es: tareas 1 y 2 y el cuestionario (unos 20 minutos).

### Cómo pensar en voz alta

- Si se queda callado más de 10 segundos con cara de duda: «¿Qué estás pensando?» o «¿Qué esperabas que pasara?». Nada más.
- Evita preguntas que sugieran la respuesta («¿viste el botón de abajo?»).

### Cuándo intervenir y cuándo no

**No intervengas** cuando:

- No entiende el gesto, falla muchos golpes o pierde. Eso es justamente lo que buscamos ver.
- Se equivoca de botón o no encuentra algo. Anota cuánto tarda en encontrarlo.
- Dice «esto no sirve». Anótalo textual y pregunta después por qué.

**Intervén** solo cuando:

- La app se cuelga, se cierra o queda en negro (anota qué hacía y reiníciala).
- Lleva más de 2 minutos totalmente atascada sin avanzar y se nota que se frustra de verdad. Da una pista mínima («¿probaste tocar la pantalla?») y **anótalo como «pidió ayuda» o «necesitó ayuda»**.
- Hay un riesgo físico (el teléfono a punto de caer, mareo, etc.).
- Quiere parar. Para sin comentarios.

## 4. Qué mirar (para no perder detalle)

- **Gesto:** ¿apunta, carga y suelta como se espera o toca y suelta de inmediato? ¿Se confunde entre «tirar hacia atrás» y «deslizar»? ¿Cuántos golpes salen mal en el primer minuto?
- **Momentos de confusión:** pausas largas, caras de duda, repetir el mismo error.
- **Pistas y tutorial:** ¿las lee, las ignora, las salta?
- **Rival:** frases como «es injusto», «siempre lo mismo», «fácil», «imposible».
- **Menús:** ¿dónde busca algo que no encuentra?
- **Ganas de seguir:** ¿pide otro partido sin que se lo ofrezcas?

## 5. Hoja de observación (una por persona)

Copia esta tabla por persona. Usa solo el alias.

| Campo | Anotación |
|---|---|
| Alias (Persona 1, 2…) | |
| Fecha y hora de inicio | |
| Teléfono (modelo general) y si fue su teléfono o el de Rafael | |
| ¿Juega squash, tenis o raqueta? ¿Rango de edad? (opcional) | |
| ¿Instaló la beta sola o con ayuda? | |
| **Duración del primer partido** (min) | |
| **Resultado del primer partido** (marcador o «abandonó») | |
| **Dificultad y jugador** con los que jugó el primer partido | |
| ¿Terminó el tutorial? ¿Lo saltó? | |
| **Momentos de confusión** (minuto y qué pasó) | |
| **Errores de gesto** (cuántos, de qué tipo) | |
| **Abandonos** (minuto y motivo dicho) | |
| **Pidió ayuda** (cuántas veces, en qué) | |
| **Frases textuales** (entre comillas, con el minuto) | |
| ¿Cambió la dificultad o el jugador solo? ¿Cuánto tardó? | |
| ¿Probó «Entrena tu golpe» u otra práctica? ¿Qué dijo? | |
| ¿Pidió otro partido por su cuenta? | |
| Problemas técnicos (cuelgue, texto cortado, sonido, calor) | |
| Observación libre | |

## 6. Cuestionario final (11 preguntas)

Léelo en voz alta o dáselo escrito. Escala de 1 («nada») a 5 («totalmente»).

1. Sin que nadie te explicara, ¿qué tan claro te quedó cómo golpear la pelota? (1–5)
2. ¿Qué fue lo más difícil de entender o de hacer? (abierta)
3. El rival, ¿te pareció justo? (1–5)
4. ¿Sentiste que el rival juega siempre igual, o que te sorprende? (1–5, donde 1 es «siempre igual» y 5 es «me sorprende») y por qué (abierta)
5. ¿La dificultad fue la adecuada? (1 = demasiado fácil, 3 = justa, 5 = demasiado difícil)
6. ¿Qué tan ganas tienes de jugar otro partido ahora mismo? (1–5)
7. ¿Qué fue lo mejor y lo más frustrante? (abierta)
8. ¿Encontraste lo que quisiste buscar en los menús (jugador, dificultad, entrenar, Camino a Los Ángeles)? (1–5) y qué no encontraste (abierta)
9. ¿Lo recomendarías a un amigo? (1–5) y qué le dirías (abierta)
10. Si el juego siguiera siendo gratis y tuviera cosas pagadas adentro, o algo de publicidad, ¿te seguiría interesando? ¿Pagarías por algo? ¿Por qué cosas sí y por cuáles no? (abierta; **sin precios**: no menciones cifras, solo la disposición)
11. Si pudieras cambiar una sola cosa, ¿cuál sería? (abierta)

Datos de contexto, opcionales, que van en la hoja y no en el cuestionario: rango de edad, si juega squash o tenis, modelo de teléfono.

## 7. Cómo consolidar y qué hacer después

**El mismo día:** completa la hoja de cada persona con lo que recuerdes y pasa tus notas a limpio. Mañana ya habrás olvidado la mitad.

**Dentro de 2 días:**

1. Una tabla de personas por filas y de problemas por columnas. Marca cada celda con ✔ (le pasó) o vacío.
2. Cuenta cuántas personas tuvieron cada problema.
3. Agrupa por tema: gesto, menús, rival, dificultad, sonido, técnica.
4. Escribe, en una página, los **3 problemas más frecuentes** con 1 frase textual de cada persona.
5. Promedia solo las preguntas 1, 3, 5, 6 y 9 (y mira la dispersión: con 3 a 5 personas, un promedio dice poco y un solo 1 importa).

**Criterios orientativos** (son una guía de Rafael y Claude, **no criterios del producto**; con 3 a 5 personas no hay estadística):

| Qué pasa | Cómo lo leería |
|---|---|
| 3 de 5 (o 2 de 3) no entienden el mismo punto, o se traban en el mismo lugar | **Prioridad.** Es el primer ajuste. |
| 2 de 5 coinciden | **Candidato.** Mira si cabe una corrección pequeña. |
| Solo 1 persona | **Nota.** Se guarda; se confirma con más gente antes de actuar. |
| 3 o más abandonan el primer partido | Problema del primer minuto: pesa más que cualquier mejora. |
| 3 o más dicen que el rival es predecible | Evidencia a favor de retomar #188 y #189. **La decisión sigue pendiente** y es de Rafael. |
| 3 o más piden otro partido sin que se les ofrezca | Buena señal de retención. |
| Casi nadie pagaría ni aceptaría publicidad | Conviene saberlo antes de diseñar lo de cobrar adentro. |

Después, por iteración, no más de 2 o 3 cambios (como propone la propuesta del 16 nov, §7). Cada cambio sigue las reglas de AGENTS (una PR, TDD, puertas y la zona protegida que corresponda).

## 8. Qué datos salen de esta prueba (con honestidad)

- **De las personas que juegan en su propio teléfono:** la observación, el cuestionario y lo que envíen por TestFlight (comentarios, capturas, informes de fallos). **No hay métricas de juego**: la app las guarda en el teléfono pero la build de TestFlight no comparte la carpeta Documents (#221) y la app no las envía.
- **Del iPhone de Rafael:** las métricas (`metrics/*.jsonl`) solo se pueden copiar con una build instalada por cable, y eso exige una ventana coordinada según AGENTS §8. La build de TestFlight no sirve para eso. No hay que planear la prueba suponiendo que habrá métricas.
- Por eso la **observación directa es la fuente principal**: anota bien.

## 9. Qué no hacer

- **No prometas funciones** («eso lo vamos a agregar», «ya viene»). Di: «Lo anoto.»
- **No corrijas a la persona mientras juega** ni le muestres cómo se hace. Si necesita ayuda, anótalo.
- **No defiendas el juego** si critica algo. Agradece y pregunta «¿por qué?».
- **No prestes un teléfono con el panel DEV** ni con una build de desarrollo. Solo la build pública de TestFlight.
- **No guardes nombres, correos ni teléfonos** en la hoja. Solo el alias.
- **No grabes cara ni voz.**
- **No pongas el link de TestFlight en el repositorio, en este documento ni en ningún mensaje público.** Se manda en privado.
- **No hables de precios.** La pregunta sobre pagar es de disposición, sin cifras.
- **No saques conclusiones con una sola persona** ni cambies reglas del juego por lo que diga una.
- **No llenes de tareas**: si la persona se cansa, corta. Es mejor una sesión corta y honesta.
