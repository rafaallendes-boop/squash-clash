# Borrador de ficha de App Store

11 dic 2026 · Rama `docs/ficha-app-store`, base `main` `1444760`. Redactó Claude (subagente, Opus) bajo la delegación del 10 dic (AGENTS §2). Solo documentación: sin cambios de código, presets, física ni hashes de §5. Nada se ha creado ni enviado en App Store Connect.

**Actualización del 12 dic.** «Squash Titans» es el nombre provisional elegido por Rafael. Queda pendiente la consulta legal antes de la tienda. [Registro del PO](../reviews/2026-11-18-po-approvals.md#12-dic-2026--nombre-provisional-squash-titans).

**Alcance.** La ficha de App Store es exclusiva del PO (AGENTS §7) y la delegación del 10 dic no la cubre expresamente. Por eso este documento deja todo listo para copiar, pero **los textos, la categoría, Kids, la clasificación por edades y las respuestas de App Privacy son propuestas de Claude hasta que Rafael las apruebe**. Las elecciones de Claude van marcadas **Propuesta de Claude, pendiente de aprobación del PO**. El precio de la 1.0 se registra con el texto literal del PO en §5. Esta ficha reemplazará los §1–§4 del [borrador del 21 nov](2026-11-21-app-store-ficha.md) solo cuando el PO la apruebe. Hasta entonces el borrador sigue como está, y su §5 (texto de la política), §7 (pasos) y §8 (decisiones del PO) siguen vigentes.

**Qué entra en la 1.0.** Lo que está en `main`. Desde `1444760`, `main` avanzó a `34e64e6` solo con #194 (AGENTS condensado, documentación), que no cambia la ficha. Estas PR siguen abiertas al 11 dic y cambiarían la ficha si entran:

- #188 (`feat/globo-defensivo`) y #189 (`feat/rival-alcanza`, sobre #188): cambios del rival. No cambian lo que dice la ficha.
- #190 (`feat/camino-a-lima`): «Camino a Lima». Usa la **variante B** de los textos, solo si se fusiona y se prueba en el iPhone antes de subir la build (**Propuesta de Claude, pendiente de aprobación del PO**).
- #191: esta misma ficha.
- #192 (`feat/ingles`, sobre #190): el juego en inglés si el iPhone está en inglés (1.2 y 1.4).
- #193 (`feat/game-center`, sobre #192): Game Center opcional, con 10 logros y 2 tablas (bloque de 1.1 y 1.2, §2, §3).
- #195 (`feat/reto`, sobre #193): «Retar a un amigo» (bloque de 1.1 y 1.2, §2, §3).

#192, #193 y #195 están apiladas: cada una se abrió sobre la anterior, así que hoy entrar con una arrastra las de abajo, «Camino a Lima» incluida. Por eso el bloque de Game Center nombra la tabla de «Camino a Lima» sin variante propia. Si alguna se rehace sobre `main`, revisar los bloques.

## 1. Textos de la tienda

Localizaciones: **Español (México)**, que App Store Connect usa para las tiendas de Latinoamérica (verificar el nombre exacto de la localización al crearla), e **Inglés (EE. UU.)**. Idioma principal: Español (México) (**Propuesta de Claude, pendiente de aprobación del PO**). Es el idioma base del juego y, si entra #192, también el que declara la app (`CFBundleDevelopmentRegion = es`). La ficha en inglés se publica en los dos casos: si entra #192, el juego sale en inglés en un iPhone en inglés; si no entra, la descripción en inglés lleva una línea final que avisa que el juego está en español (1.2).

### 1.1 Español (México)

<!-- campo:es.nombre max:30 -->
```text
Squash Titans
```

<!-- campo:es.subtitulo max:30 -->
```text
Squash 3D con un solo dedo
```

<!-- campo:es.promocional max:170 -->
```text
Squash 3D con un dedo: apunta, carga y suelta. Enfrenta rivales de tres estilos, entrena drive, volea y recepción, y revive tu mejor punto en cámara lenta.
```

<!-- campo:es.promocional-B max:170 -->
```text
Nuevo: Camino a Lima, ocho etapas hasta la final. Squash 3D con un dedo: apunta, carga y suelta, y revive tu mejor punto en cámara lenta.
```

<!-- campo:es.palabras-clave max:100 -->
```text
raqueta,deporte,pelota,rally,volea,partido,entrenar,arcade,pared,rival,saque,cancha,golpe,zurdo
```

<!-- campo:es.palabras-clave-B max:100 -->
```text
raqueta,deporte,pelota,rally,volea,partido,torneo,entrenar,arcade,pared,rival,saque,cancha,zurdo
```

Las palabras clave no repiten «squash», «titans», «3D», «solo» ni «dedo», que ya están en el nombre y el subtítulo. La variante B cambia «golpe» por «torneo». Si entra #193, cambiar «cancha» por «logros» en la variante que se use (mismo largo; **Propuesta de Claude, pendiente de aprobación del PO**).

<!-- campo:es.descripcion max:4000 -->
```text
Squash Titans es squash en 3D para iPhone que se juega con un solo dedo. Apunta, tira hacia atrás para cargar el golpe y suelta. Si sueltas justo a tiempo, el golpe sale «Perfecto».

PARTIDOS
• Partidos a 7 puntos, con 2 de diferencia, contra un rival que controla el juego.
• Tres estilos de rival: Fondista, Definidor y Completo. Tres niveles: Fácil, Media y Difícil.
• Golpea de derecha y de revés, de volea o tras el bote, y usa la pared lateral para jugar a dos paredes.
• Elige tu saque: rápido o globo.
• Un árbitro marca el saque, el «¡Tin!» y el «Match ball».
• Tu energía y la del rival bajan en los puntos largos: administra el ritmo.
• Al final, la tarjeta del partido muestra el golpe del partido y el desglose de tus puntos. «Revancha» te deja jugar de nuevo contra el mismo rival.

REPETICIÓN
• Revive el mejor punto del partido, con cámara lenta en el golpe final.

ENTRENA TU GOLPE
• Tres tandas: Drive, Volea y Recepción del saque. Cada una cuenta tus golpes «Perfecto» y guarda tu mejor marca.
• Después de un partido, el juego puede proponerte practicar la recepción o la volea según cómo te fue.

TUS RÉCORDS
• Rally más largo, racha de victorias, racha de puntos, mayor diferencia, victoria más rápida y victorias por nivel.

A TU MANERA
• Juega como diestro o zurdo.
• Activa o apaga el sonido y la música por separado.
• Vibración distinta para un golpe «Perfecto» y para uno válido.
• Tutorial corto y consejos durante tu primer partido.
• Música y efectos originales, creados para el juego.

SIN ANUNCIOS NI COMPRAS
• Funciona sin conexión y sin crear una cuenta. Tus ajustes, récords y registros de juego se guardan en tu iPhone. El juego no los envía a ningún servidor.
```

Variante B: insertar este bloque entre «ENTRENA TU GOLPE» y «TUS RÉCORDS» (el recuento de la tabla 1.3 ya lo incluye):

<!-- campo:es.descripcion-bloque-B max:4000 -->
```text
CAMINO A LIMA
• Ocho etapas contra rivales ficticios de nivel creciente, desde una liga de barrio en Ñuñoa hasta la final en Lima. Ganar una etapa abre la siguiente y perder no te hace retroceder.
```

Si entra #195 (reto): insertar este bloque antes de «A TU MANERA», después del de Game Center si también va.

<!-- campo:es.descripcion-bloque-reto max:4000 -->
```text
RETA A UN AMIGO
• Al terminar un partido, «Retar a un amigo» copia un mensaje con tu resultado y un código de 8 letras y números, listo para mandarlo. Tu amigo lo pega en «Aceptar reto», enfrenta al mismo rival en el mismo nivel y el juego compara los dos resultados. La app no envía nada por su cuenta.
```

Si entra #193 (Game Center): insertar este bloque antes de «A TU MANERA».

<!-- campo:es.descripcion-bloque-gc max:4000 -->
```text
GAME CENTER, SI QUIERES
• Con sesión en Game Center, el juego suma 10 logros y 2 tablas de clasificación: Camino a Lima y mejor racha de victorias. Sin sesión, todo funciona igual.
```

Con #193, cambiar también la última frase de la descripción («El juego no los envía a ningún servidor.») por esta, porque con sesión iniciada los logros y dos puntajes sí van a Game Center:

<!-- campo:es.descripcion-cierre-gc max:4000 -->
```text
El juego no los envía a ningún servidor, salvo los logros y puntajes que van a Game Center si tienes sesión iniciada.
```

«Novedades» no se muestra en la primera versión (1.4): estos textos no se cargan en la 1.0.

<!-- campo:es.novedades max:4000 -->
```text
Primera versión: partidos contra rivales de tres estilos en tres niveles, saque rápido o globo, «Entrena tu golpe» con drive, volea y recepción, récords personales y repetición del mejor punto en cámara lenta.
```

<!-- campo:es.novedades-B max:4000 -->
```text
Primera versión: partidos contra rivales de tres estilos en tres niveles, Camino a Lima con ocho etapas hasta la final, «Entrena tu golpe» con drive, volea y recepción, récords personales y repetición del mejor punto en cámara lenta.
```

### 1.2 English (U.S.)

<!-- campo:en.name max:30 -->
```text
Squash Titans
```

<!-- campo:en.subtitle max:30 -->
```text
One-finger 3D squash
```

<!-- campo:en.promotional max:170 -->
```text
Aim, pull back and release. Face rivals with three playing styles, train your drive, volley and return, and relive your best point in slow motion.
```

<!-- campo:en.promotional-B max:170 -->
```text
New: Road to Lima, eight stages to the final. Aim, pull back and release, and relive your best point in slow motion.
```

<!-- campo:en.keywords max:100 -->
```text
racquet,sport,ball,rally,volley,match,training,arcade,wall,rival,serve,court,shot,lefty,offline
```

<!-- campo:en.keywords-B max:100 -->
```text
racquet,sport,ball,rally,volley,match,tournament,training,arcade,wall,rival,serve,court,lefty
```

Las palabras clave no repiten «squash», «titans», «one», «finger» ni «3D», que ya están en el nombre y el subtítulo. La variante B cambia «shot» y «offline» por «tournament». Si entra #193, cambiar «court» por «ranking» en la variante que se use (**Propuesta de Claude, pendiente de aprobación del PO**; recuento en 1.3). «offline» sigue siendo cierto con Game Center, porque el juego no lo necesita.

<!-- campo:en.description max:4000 -->
```text
Squash Titans is 3D squash for iPhone, played with one finger. Aim, pull back to load the shot and release. Let go right on time and the shot is “Perfect”.

MATCHES
• Games to 7 points, win by 2, against a rival controlled by the game.
• Three rival styles: Retriever, Attacker and All-rounder. Three levels: Easy, Medium and Hard.
• Hit forehands and backhands, volleys or after the bounce, and use the side wall for two-wall shots.
• Choose your serve: fast or lob.
• A referee calls the serve, the “Tin!” and “Match ball”.
• Your energy and your rival's drop in long rallies, so pacing matters.
• At the end, the match card shows the shot of the match and a breakdown of your points. Rematch plays the same rival again.

REPLAY
• Relive the best point of the match, with slow motion on the final shot.

TRAIN YOUR SHOT
• Three drills: Drive, Volley and Return of serve. Each one counts your “Perfect” shots and keeps your best score.
• After a match, the game may suggest practising your return or your volley, based on how it went.

YOUR RECORDS
• Longest rally, win streak, point streak, biggest winning margin, fastest win and wins by level.

YOUR WAY
• Play right-handed or left-handed.
• Turn sound and music on or off separately.
• A different vibration for a “Perfect” shot and for a valid one.
• A short tutorial and tips during your first match.
• Original music and sound effects, made for the game.

NO ADS, NO PURCHASES
• Works offline, with no account to create. Your settings, records and game logs are saved on your iPhone. The game doesn't send them to any server.
```

Si **no** entra #192, agregar esta línea al final de la descripción, tras una línea en blanco. Con #192 no va: el juego ya sale en inglés y los nombres de la descripción son los que ve el jugador (`LocStrings` de #192: Retriever, Attacker, All-rounder, Easy, Medium, Hard).

<!-- campo:en.description-nota-sin-192 max:4000 -->
```text
Good to know: the in-game text is in Spanish. The rival styles are called Fondista, Definidor and Completo, and the levels Fácil, Media and Difícil.
```

Variante B: insertar este bloque entre «TRAIN YOUR SHOT» y «YOUR RECORDS»:

<!-- campo:en.description-block-B max:4000 -->
```text
ROAD TO LIMA
• Eight stages against fictional rivals of rising level, from a neighbourhood league in Ñuñoa to the final in Lima. Winning a stage opens the next one, and losing never sets you back.
```

Si entra #195: insertar este bloque antes de «YOUR WAY», después del de Game Center si también va.

<!-- campo:en.description-block-reto max:4000 -->
```text
CHALLENGE A FRIEND
• After a match, Challenge a friend copies a message with your score and an 8-character code, ready to send. Your friend pastes it into Accept challenge, faces the same rival at the same level, and the game compares both scores. The app sends nothing on its own.
```

Si entra #193: insertar este bloque antes de «YOUR WAY».

<!-- campo:en.description-block-gc max:4000 -->
```text
GAME CENTER, IF YOU WANT
• Signed in to Game Center? Earn 10 achievements and climb 2 leaderboards: Road to Lima and best win streak. Without it, everything works the same.
```

Con #193, cambiar también la última frase de la descripción («The game doesn't send them to any server.») por esta:

<!-- campo:en.description-cierre-gc max:4000 -->
```text
The game doesn't send them to any server, except the achievements and scores that go to Game Center while you're signed in.
```

«Novedades» no se muestra en la primera versión (1.4): estos textos no se cargan en la 1.0.

<!-- campo:en.whats-new max:4000 -->
```text
First release: matches against rivals with three styles at three levels, fast or lob serve, “Train your shot” with drive, volley and return drills, personal records and a slow-motion replay of your best point.
```

<!-- campo:en.whats-new-B max:4000 -->
```text
First release: matches against rivals with three styles at three levels, Road to Lima with eight stages to the final, “Train your shot” with drive, volley and return drills, personal records and a slow-motion replay of your best point.
```

### 1.3 Recuento de caracteres y bytes

Contado con el script del apéndice sobre este mismo archivo (`len()` de Python sobre el texto en NFC: una letra con tilde cuenta 1). Las palabras clave se miden además en **bytes UTF-8**, porque su límite es de bytes: «You can provide up to 100 bytes of content» ([información de la versión](https://developer.apple.com/help/app-store-connect/reference/app-information/platform-version-information/), consultada el 11 dic). Todas las variantes son ASCII, así que bytes y caracteres coinciden; una letra con tilde ocuparía 2 bytes. Los demás límites de la tabla son de caracteres. «Descripción B» es la descripción con el bloque B insertado y una línea en blanco. «Descripción, peor caso» suma los bloques B, Game Center y reto, el cierre de Game Center y, en inglés, la nota de «sin #192».

| Campo | ES | EN | Límite |
|---|---|---|---|
| Nombre | 13 | 13 | 30 |
| Subtítulo | 26 | 20 | 30 |
| Texto promocional | 155 | 146 | 170 |
| Texto promocional B | 137 | 116 | 170 |
| Palabras clave, bytes UTF-8 | 95 | 95 | 100 bytes |
| Palabras clave B, bytes UTF-8 | 96 | 93 | 100 bytes |
| Palabras clave con #193 (A / B), bytes UTF-8 | 95 / 96 | 97 / 95 | 100 bytes |
| Descripción | 1.697 | 1.583 | 4.000 |
| Descripción B | 1.895 | 1.781 | 4.000 |
| Descripción, peor caso | 2.459 | 2.470 | 4.000 |
| Novedades (no va en la 1.0) | 209 | 209 | 4.000 |
| Novedades B (no va en la 1.0) | 233 | 235 | 4.000 |

El script también comprueba que las palabras clave, con y sin el cambio de #193, no tienen espacios después de las comas ni repiten palabras del nombre o del subtítulo: sin hallazgos.

### 1.4 Por qué estos textos (propuesta de Claude, pendiente de aprobación del PO)

- **Nombre provisional «Squash Titans»**, el del proyecto (`productName` en `ProjectSettings.asset`). Quedan pendientes la consulta legal y la disponibilidad en la tienda (pregunta abierta 1).
- **Subtítulo.** El del 21 nov («Squash de un dedo, bola a bola») ya no describe el juego, que hoy tiene partidos, entrenamiento y repetición. «3D» y «un solo dedo» son lo que distingue al juego y se pueden comprobar en la primera captura.
- **Solo lo que el código respalda.** Cada punto de la descripción sale de `main`: marcador a 7 con 2 de diferencia (`RallyParams.MatchTarget`/`MatchMargin`), estilos (`RivalAi.Name`), niveles (`FirstRunFlow.LevelTexts`), tandas (`ShotDrills`: Drive, Volea, Recepción), récords (`PersonalRecords`), vibración solo en «Perfecto» y válido (`FeedbackMap.TryHaptic`), audio original y fuente OFL (`FirstRunFlow.BuildCredits`, `Resources/Audio/PROVENANCE.md`). Sin «el mejor», sin marcas ni jugadores reales, sin cifras de rendimiento.
- **El rival no se llama «IA».** El texto dice «un rival que controla el juego», que es exacto y no promete nada más.
- **Inglés honesto.** En `main` la interfaz está solo en español. La rama `feat/ingles` (#192, abierta) traduce lo que ve el jugador (198 textos, [spec](https://github.com/rafaallendes-boop/squash-clash/blob/feat/ingles/docs/superpowers/specs/2026-12-11-ingles.md)) y sigue el idioma del iPhone: inglés si el idioma preferido es inglés, español en cualquier otro caso. No hay selector dentro del juego. Por eso la descripción en inglés usa los nombres que trae #192 (Retriever, Attacker, All-rounder) y la nota «Good to know» se agrega solo si #192 no entra; en ese caso explica los nombres en español. Los paneles DEV y los nombres propios de «Camino a Lima» siguen en español, pero no salen en la ficha.
- **Game Center (#193, abierta).** La rama `feat/game-center` inicia sesión en silencio al abrir la app (`GameCenterService.AuthenticateOnce`, por la Social API de Unity) y, si falla o el jugador cancela, el juego sigue igual. Tiene 10 logros y 2 tablas, con los IDs en [`docs/release/2026-12-11-game-center.md`](https://github.com/rafaallendes-boop/squash-clash/blob/feat/game-center/docs/release/2026-12-11-game-center.md) de esa rama. Por eso la ficha ya no dice «sin cuentas»: el juego no tiene cuenta propia y funciona sin conexión, pero Game Center es una cuenta de Apple que el jugador puede tener. «Sin crear una cuenta» y «se guardan en tu iPhone» valen con y sin #193. «El juego no los envía a ningún servidor» vale solo sin #193; con #193 se usa el cierre de Game Center de 1.1 y 1.2. La ficha no dice que los datos nunca salen del iPhone, porque iOS respalda Documents en iCloud o en un computador (§3). El bloque de Game Center nombra solo lo que el documento de la rama respalda y no promete un botón de tablas: el menú muestra «Logros» con sesión iniciada y las tablas se ven en la app Juegos de Apple.
- **Reto (#195, abierta).** La rama `feat/reto` agrega «Retar a un amigo» en la tarjeta final: copia al portapapeles un texto con el resultado y un código de 8 caracteres, y avisa «Copiado. Pégalo en WhatsApp». No abre ningún enlace. «Aceptar reto» lee el código y arranca el partido con el mismo nivel, el mismo estilo y la misma semilla del rival ([revisión de la rama](https://github.com/rafaallendes-boop/squash-clash/blob/feat/reto/docs/reviews/2026-12-11-reto.md)). La app no envía nada a ningún servidor: lo manda la persona desde la app que elija. El bloque de la descripción no nombra WhatsApp, para no poner una marca ajena en la ficha y porque el texto copiado sirve en cualquier app (**Propuesta de Claude, pendiente de aprobación del PO**); las notas para la revisión sí lo nombran (§5).
- **«Novedades» no se muestra en la primera versión.** Apple, [información de la versión](https://developer.apple.com/help/app-store-connect/reference/app-information/platform-version-information/): «This property isn't available for the first version of the app but required for all subsequent versions.» En la 1.0 no se carga. El texto queda como base para el «Qué probar» de TestFlight y para las «Novedades» de la 1.0.1, que tendrá que describir lo que cambie respecto de la 1.0.

## 2. Clasificación por edades

Resultado esperado: **4+** (**Propuesta de Claude, pendiente de aprobación del PO**). El cuestionario de Apple cambió en 2025 (nuevos tramos y preguntas sobre funciones de la app). Las filas siguen los temas del cuestionario vigente según lo que se conoce a la fecha; **verificar los nombres exactos en App Store Connect** y confirmar el resultado que muestre. Fuente: [valores y definiciones](https://developer.apple.com/help/app-store-connect/reference/app-information/age-ratings-values-and-definitions).

| Pregunta | Respuesta | Por qué, desde el código |
|---|---|---|
| Controles parentales / verificación de edad propios | No | No hay cuentas propias ni ajustes por edad; los ajustes del menú son sonido, música y mano (`FirstRunFlow`). Game Center (#193) es de Apple y no agrega controles del juego. |
| Acceso web sin restricción | No | Apple la define como navegar a cualquier página «within the app» o navegar libremente. En `main` no hay `WebView`, `SFSafariViewController` ni `Application.OpenURL`. #195 tampoco abre enlaces: solo copia el texto al portapapeles, así que `StorePrepTests.ShippedCode_HasNoNetworkOrAnalyticsApis` sigue valiendo. |
| Contenido generado por usuarios | No | En `main` no hay campos de texto en prod: el único `TextField` está en el panel DEV (`PresetsSection`). Si entra #195, «Aceptar reto» agrega un campo para pegar un código de 8 caracteres que se lee en el teléfono y no se publica. El mensaje del reto lo arma el juego y lo envía la persona fuera de la app. Nada se distribuye dentro del juego. |
| Mensajería o chat | No | Apple la define como comunicación directa entre usuarios «through features within the app». El juego no tiene ninguna. Si entra #193, Game Center solo muestra logros y tablas; la parte social es de Apple, fuera del juego. |
| Publicidad | No | `UnityConnectSettings`: Ads apagado; sin SDK de anuncios en `Packages/manifest.json` ni en `Assets/Plugins`. |
| Violencia (caricatura, realista, prolongada) y armas | Ninguna | Es un partido de squash; los jugadores solo se saludan y reaccionan al punto. |
| Contenido sexual o desnudez | Ninguno | — |
| Lenguaje soez o humor crudo | Ninguno | Textos de la interfaz revisados (`Runtime/Menu`, `Runtime/Rally`, `Core/Rally/RallyText.cs`). |
| Terror o miedo | Ninguno | — |
| Alcohol, tabaco o drogas | Ninguno | — |
| Temas maduros o sugerentes | Ninguno | — |
| Información médica o de bienestar | Ninguna | El cansancio es una mecánica del juego (energía), no un consejo de salud. |
| Juego de azar simulado o real, cajas de botín | No | Sin apuestas, premios ni compras (`UnityConnectSettings`: Purchasing apagado). «Camino a Lima» es una escalera de partidos sin premios. |
| Concursos (*Contests*) | `main`: Ninguno. Si entra #193 o #195: **Poco frecuente** (*Infrequent*), **Propuesta de Claude, pendiente de aprobación del PO** | Apple los define como «Events that allow users to compete with one another for rankings, rewards, or the achievement of personal goals». En `main` se juega solo contra la máquina. Las tablas de Game Center (#193) y el reto (#195) sí comparan jugadores, pero son opcionales y no son el centro del juego. Según la tabla de Apple, «Infrequent contests» cabe en 4+ y «Frequent contests» lleva a 13+. Apple no dice cómo clasificar una tabla de Game Center: **comprobación del PO** al responder. |
| Diseñada para niños (Kids) | No | **Propuesta de Claude, pendiente de aprobación del PO**: la categoría Kids impone requisitos propios y el juego no está pensado solo para niños. |

Si más adelante se agregan anuncios, compras o enlaces web, este cuestionario se vuelve a responder. Definiciones citadas: [valores y definiciones](https://developer.apple.com/help/app-store-connect/reference/app-information/age-ratings-values-and-definitions) (consultada el 11 dic). Ni esa página ni [cómo responder el cuestionario](https://developer.apple.com/help/app-store-connect/manage-app-information/set-an-app-age-rating) mencionan Game Center, tablas de clasificación ni partidas entre jugadores.

## 3. Privacidad de la app (App Privacy)

**La respuesta depende de la build que el PO apruebe para la 1.0** (pregunta abierta 3). Se responde en App Store Connect sobre esa build, no antes, y la responde el PO.

**Propuesta para una build de `main` sin #193: «Datos no recopilados» (Data Not Collected), sin seguimiento (tracking)** (**Propuesta de Claude, pendiente de aprobación del PO**). Apple considera «recopilar» transmitir datos fuera del dispositivo ([definiciones](https://developer.apple.com/app-store/app-privacy-details/)), y el código de `main` no lo hace. Con #195 y sin #193 la propuesta es la misma (abajo). Con #193 esta ficha no propone respuesta (abajo).

Base verificada en `main` `1444760` el 11 dic:

- **Manifiesto** `Assets/Plugins/iOS/PrivacyInfo.xcprivacy`: `NSPrivacyTracking` falso, sin dominios de seguimiento, `NSPrivacyCollectedDataTypes` vacío y una sola API de motivo requerido, `UserDefaults` CA92.1 (PlayerPrefs). Unity agrega su propio manifiesto al exportar y `scripts/verify-ios-export.py` lo comprueba ([informe del 21 nov](../reviews/2026-11-21-store-prep.md)). La respuesta de la ficha coincide con el manifiesto.
- **Red.** En `main`, ninguna aparición de `UnityWebRequest`, `HttpClient`, `WebClient`, `System.Net`, `UnityEngine.Analytics`, `Unity.Services`, `CrashReport`, `Application.OpenURL`, `NSURL`, `URLSession` ni `StoreKit` en `Assets` (fuera de pruebas). Los tres archivos nativos (`SquashThermal.mm`, `SquashHaptics.mm` y `ThermalState.mm` de DEV) solo leen el estado térmico o hacen vibrar. Con #193 aparece la Social API de Unity (Game Center, abajo). Con #195 aparece `GUIUtility.systemCopyBuffer` en `ChallengeShare.cs` (sin `Application.OpenURL`, revisado en `feat/reto` `e076343`); ninguna de las tres ramas agrega API de red, SDK, paquetes ni cambios en el manifiesto.
- **Servicios de Unity.** `UnityConnectSettings`: Analytics, Ads, Purchasing, Cloud Diagnostics y Performance Reporting apagados. `ProjectSettings.asset`: `submitAnalytics 0` y `enableCrashReportAPI 0`; la prueba `UnityDataSubmission_IsDisabled` los fija.
- **Lo que se guarda en el iPhone.** PlayerPrefs (ajustes, nivel, mano, récords, avisos vistos, contador de estilos y jugador elegido). En Documents (`Application.persistentDataPath`): `presets/` y `metrics/` (`MetricsLog`: JSONL con fecha UTC, build, hashes y eventos del juego, más `install-id.txt` con un GUID aleatorio). `spike/` solo existe en DEV. La app no envía ninguno de estos archivos a ningún servidor.
- **Cómo pueden salir del iPhone los archivos de Documents.** La app no los envía, pero el sistema y las personas sí pueden sacarlos, siempre fuera de la app:
  - **Respaldos de iOS.** Apple, [Using the file system effectively](https://developer.apple.com/documentation/foundation/using-the-file-system-effectively) (consultada el 11 dic): «The system backs up files in the `Documents` folder when connecting an iOS device to a macOS computer with a USB cable, or when performing an iCloud backup.» La app no excluye estos archivos del respaldo (no usa `isExcludedFromBackup`).
  - **La copia del PO.** Antes de cada instalación, el Mac del PO copia `Documents/presets` y `Documents/metrics` con `xcrun devicectl device copy from --domain-type appDataContainer` (AGENTS §8), por cable o por wifi: la instalación del 11 dic se hizo por wifi. `scripts/install-ios.sh` solo instala y lanza la app. Ver [métricas del iPhone](../reviews/2026-11-22-metricas-iphone.md).
  - **La app Archivos.** El usuario puede copiar la carpeta, porque `UIFileSharingEnabled` y `LSSupportsOpeningDocumentsInPlace` están en `true` (`IosReleaseSettings.UpdatePlist`).

  Nada de esto cambia la respuesta de App Privacy en la lectura de esta propuesta: Apple llama «recopilar» a lo que la app transmite de forma que el desarrollador o sus socios puedan acceder a los datos, y aquí la app no transmite nada. Por eso la ficha dice que el juego no envía los datos a ningún servidor, y no que nunca salen del iPhone.
- **Política publicada** en la rama `gh-pages` (`663d913`, 5 dic, autor Rafael): coincide con esta respuesta para `main` en que la app no recopila ni transmite datos, pero dice «Estos datos nunca salen del dispositivo, salvo que tú los copies», y los respaldos de iOS en iCloud o en un computador también los sacan. Necesita la misma corrección que la ficha; hacerla es decisión del PO (pregunta abierta 7). Si entra #193 o #195 deja de calzar en parte, porque dice «no recopila, transmite ni comparte datos personales», «funciona sin conexión» y «no incluye cuentas, anuncios, analítica ni servicios de terceros». Ajustarla es del PO (pregunta abierta 7).

Comprobación recomendada en el iPhone, sin herramientas nuevas: activar **Ajustes › Privacidad y seguridad › Informe de privacidad de apps**, jugar un partido y una tanda, y revisar que Squash Titans no aparezca con actividad de red. Esto cubre lo que el código no puede probar: si el motor de Unity envía algo por su cuenta (el informe del 21 nov no pudo confirmar en fuentes oficiales qué controla `submitAnalytics`). Si la build lleva Game Center (#193), anotar los dominios que aparezcan y revisar que sean de Apple antes de responder; cualquier otro dominio invalida la respuesta. Pregunta abierta 5.

**Si entra #193 (Game Center): sin respuesta propuesta; la decide el PO sobre la build aprobada.** Con sesión iniciada, el juego envía a Game Center los logros y dos puntajes (etapas de «Camino a Lima» y mejor racha de victorias) con la Social API de Unity, que en iOS es Game Center (`GameCenterService.cs` de la rama). Según la rama, no envía nada a un servidor propio ni a terceros y no lee el nombre ni el identificador del jugador. Antes de responder, el PO revisa:

- La página de Apple [Game Center y privacidad](https://www.apple.com/legal/privacy/data/en/game-center/): Apple recoge «the games you play and your game activity», y los desarrolladores de los juegos pueden pedir información del jugador, incluida «a list of related players, including your friends and the players you recently played with».
- La guía [App Privacy Details](https://developer.apple.com/app-store/app-privacy-details/), apartado «You use Apple frameworks or services»: «If you collect data about your app from Apple frameworks or services, you should indicate what data you collect and how you use it. You are not responsible for disclosing data collected by Apple.» La página no nombra Game Center ni GameKit.
- Qué datos del jugador lee de verdad la build aprobada, quién puede acceder a los logros y puntajes y por cuánto tiempo. Según la revisión de Codex del 11 dic, la búsqueda de cadenas de `StorePrepTests` no cubre `Social` y el manifiesto `PrivacyInfo.xcprivacy` de `main` no acredita ese flujo (la rama no cambia el manifiesto).

Con #193 también cambian la política publicada (pregunta abierta 7) y el cierre de la descripción (1.1 y 1.2).

**Si entra #195 (reto).** El juego copia un texto al portapapeles (resultado, nivel, estilo del rival y el código) y avisa que se pegue en WhatsApp. No lo transmite a ningún servidor propio ni de terceros: el envío lo hace la persona en la app que elija. WhatsApp no es código dentro de la app (no hay SDK), así que no es un *third-party partner* en el sentido de la guía, y el texto no trae datos personales (el juego no guarda el nombre del jugador). Apple define «recopilar» como transmitir datos fuera del dispositivo de forma que el desarrollador o sus socios puedan acceder a ellos ([App Privacy Details](https://developer.apple.com/app-store/app-privacy-details/)), y aquí la app no transmite nada. Sin #193, la propuesta sigue siendo «Datos no recopilados» (**Propuesta de Claude, pendiente de aprobación del PO**); con #193 vale lo de arriba.

La respuesta deja de valer si se agrega analítica, anuncios, compras, un inicio de sesión propio, un servidor o un SDK de terceros.

## 4. Capturas de pantalla

### 4.1 Tamaños

Fuente: [especificaciones de capturas de Apple](https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications), consultada el 11 dic. Reemplaza lo que decía el borrador del 21 nov.

- **Obligatorio:** «At least one screenshot for iPhone with Dynamic Island (medium display)». Ese tamaño acepta **1206×2622** (vertical), que es justo lo que sale del **iPhone 16 Pro** del PO (`docs/validation/environment.md`), y 1179×2556.
- **Cantidad:** «You must include at least one screenshot and can upload up to 10 screenshots per device size», en `.png`, `.jpg` o `.jpeg`, sin canal alfa ni transparencias.
- **Tamaños más grandes, opcionales:** iPhone con Dynamic Island grande (1320×2868, 1290×2796 o 1260×2736). Apple dice que, si la interfaz es la misma en todos los tamaños, basta con las capturas del mayor tamaño obligatorio y App Store Connect las escala hacia abajo.
- **Ambigüedad de la página:** la fila «iPhone with Face ID (large display)» (1242×2688 o 1284×2778) dice «Required if app runs on iPhone and screenshots for iPhone with Dynamic Island (large display) aren't provided», y la página no explica cómo se combina con el requisito anterior. Si App Store Connect la pide al cargar, usar el paso opcional de 4.3.

Por eso las capturas se suben **tal como salen del iPhone, en 1206×2622, sin escalar**. iPad no aplica: el proyecto es solo iPhone y vertical (`targetDevice: 0` y `defaultScreenOrientation: 0` en `ProjectSettings.asset`). `ZDeviceCapture` no sirve para la tienda: renderiza a 1290×2796 pero dibuja encima la isla y la barra de inicio.

### 4.2 Qué capturar

Seis capturas, en este orden (**Propuesta de Claude, pendiente de aprobación del PO**). La primera es la que más se ve en los resultados de búsqueda.

| # | Pantalla | Qué debe verse | Texto ES | Texto EN |
|---|---|---|---|---|
| 1 | Partido, durante un rally | El gesto de carga con el rombo del objetivo, la pelota en el aire, el marcador y las barras de energía | Apunta, carga y suelta | Aim, pull back, release |
| 2 | Pantalla «vs» sobre el primer saque | «TÚ vs RIVAL» con el estilo del rival | Tres estilos de rival, tres niveles | Three rival styles, three levels |
| 3 | Repetición | «REPETICIÓN · Punto N» con la cámara lenta del golpe final | Revive tu mejor punto en cámara lenta | Relive your best point in slow motion |
| 4 | «Entrena tu golpe», tanda Volea o Recepción | «Pelota N de M» y el contador de «Perfecto» | Entrena drive, volea y recepción | Train your drive, volley and return |
| 5 | Tarjeta final de una victoria | «¡Ganaste el partido!», golpe del partido, «Tus puntos» y, si se da, «¡Nuevo récord!» | Golpe del partido y tus récords | Shot of the match and your records |
| 6 | Variante B: lista de «Camino a Lima». Sin B: «Tus récords» con valores | Las ocho etapas con la próxima marcada / las filas de récords | B: Camino a Lima, ocho etapas hasta la final. Sin B: Rachas, rally más largo y más | B: Road to Lima, eight stages to the final. Without B: Streaks, longest rally and more |

Si entra #192, las capturas de la ficha en inglés pueden salir de un iPhone con el idioma en inglés, para que muestren la interfaz en inglés (**Propuesta de Claude, pendiente de aprobación del PO**; si no se hacen, se usan las mismas capturas en español en las dos fichas). Los textos de la tabla son pies de foto para quien arme las imágenes. App Store Connect no tiene un campo de pie de foto; si se quieren sobre la imagen, hay que componerlos aparte (no incluido aquí). Las capturas sin texto encima también son válidas.

Evitar el menú de inicio con la build dev: muestra «Práctica (dev)» y la versión `v0.1.0+…`. En las demás pantallas la build dev deja el botón «DEV» pequeño (40×28, 50 % de opacidad) en una esquina ([informe del 21 nov](../reviews/2026-11-21-store-prep.md), §Cambios). Si se nota en alguna captura, repetirla con la build prod en la siguiente ventana de instalación (§8 de AGENTS; `scripts/install-ios.sh prod`).

### 4.3 Cómo capturarlas (Mac e iPhone del PO, build instalada)

1. En el iPhone, con la build instalada (la 1676), jugar hasta cada pantalla de 4.2. Para la 2, empezar un partido desde «Jugar» (en una instalación nueva, «Jugar» abre primero el tutorial; «Saltar» lo cierra y arranca el partido); para la 3, terminar el partido y tocar «Ver repetición»; para la 5, ganar un partido (Fácil sirve).
2. Capturar con **botón lateral + subir volumen** a la vez. Para la 1 y la 3, que son en movimiento, sacar varias seguidas y quedarse con la más nítida.
3. Pasar las imágenes al Mac con AirDrop desde Fotos. Llegan como PNG de 1206×2622. Comprobarlo en el Terminal, en la carpeta de las imágenes, con `sips`, que viene con macOS:
   ```sh
   sips -g pixelWidth -g pixelHeight *.PNG
   ```
   Todas deben dar 1206 × 2622.
4. Revisar cada imagen a tamaño completo: que no se vea información personal ni el botón «DEV». La barra de estado (hora, batería) debería estar oculta (`uIStatusBarHidden: 1`).
5. Subirlas en App Store Connect a la versión, en el tamaño «iPhone con Dynamic Island (pantalla mediana)» (verificar el nombre exacto al cargar), en el orden de la tabla. Entre 1 y 10 por tamaño y por idioma; aquí van 6.
6. **Solo si App Store Connect pide además un tamaño grande** (ambigüedad de 4.1): generar 1290×2796 desde las mismas imágenes. La proporción casi coincide: escalar a 1290 de ancho da 2805 de alto y se recortan 9 píxeles.
   ```sh
   mkdir -p grande
   for f in *.PNG; do
     sips --resampleWidth 1290 "$f" --out "grande/$f" >/dev/null
     sips --cropToHeightWidth 2796 1290 "grande/$f" >/dev/null
   done
   sips -g pixelWidth -g pixelHeight grande/*.PNG
   ```
   La última línea debe dar 1290 × 2796 en todas. Subirlas en «iPhone con Dynamic Island (pantalla grande)».

## 5. Categoría, URLs y datos generales

| Campo | Valor | Origen |
|---|---|---|
| Categoría principal | Juegos, subcategorías Deportes y Arcade | **Propuesta de Claude, pendiente de aprobación del PO**: Juegos / Deportes vienen del borrador del 21 nov, que también era una propuesta, y Arcade se agrega aquí. Verificar que App Store Connect ofrece las subcategorías así. |
| Categoría secundaria | Deportes | **Propuesta de Claude, pendiente de aprobación del PO** (viene del borrador del 21 nov) |
| URL de soporte | https://rafaallendes-boop.github.io/squash-clash/#soporte | GitHub Pages, decidido por el PO el 5 dic ([registro](../reviews/2026-11-18-po-approvals.md)); la sección `#soporte` existe en `gh-pages` |
| URL de la política de privacidad | https://rafaallendes-boop.github.io/squash-clash/#privacidad | Ídem; sección `#privacidad` |
| URL de marketing | Vacía (opcional) | — |
| Precio | Gratis, sin compras dentro de la app | **Decisión del PO** para la 1.0, 11 dic 19:32, literal: «Por ahora gratis. Después podemos ver.» No hay StoreKit en el código. Si más adelante se agregan compras, se vuelven a responder edad y privacidad (§2 y §3). |
| Copyright | 2026 Rafael Allendes | `companyName` en `ProjectSettings.asset`; confirmar el titular (pregunta abierta 8) |
| Derechos de contenido | No contiene contenido de terceros que requiera derechos | Fuente Rubik con OFL 1.1 y audio original (créditos de la app) |
| Cifrado | Solo el del sistema: `ITSAppUsesNonExemptEncryption = false` | `IosReleaseSettings.UpdatePlist` |
| Bundle ID | `cl.rafaallendes.squashclash` | `ProjectSettings.asset` |
| Notas para la revisión | Texto en 5.1 | **Propuesta de Claude, pendiente de aprobación del PO** |

### 5.1 Notas para la revisión (propuesta de Claude, pendiente de aprobación del PO)

En inglés, porque es el idioma que App Review lee en todos los países (**Propuesta de Claude, pendiente de aprobación del PO**; el borrador anterior las tenía en español). Base, válida con `main`:

<!-- campo:revision.base max:4000 -->
```text
No account or sign-in is needed, and the game works offline. On a fresh install, "Jugar" (Play) in the main menu first opens a short tutorial: "Siguiente" (Next) goes through its steps and "Saltar" (Skip) ends it, and the match starts as soon as the tutorial ends. After that, "Jugar" starts a match right away.
```

Agregar al final la frase de cada PR que entre:

- Sin #192: `The interface is in Spanish.`
- Con #192: `The interface follows the device language: English when the iPhone's preferred language is English, Spanish otherwise. There is no in-game language switch.` Con #192, cambiar también en la base `"Jugar" (Play)` por `"Play" ("Jugar" in Spanish)` en las dos apariciones, `"Siguiente" (Next)` por `"Next"` y `"Saltar" (Skip)` por `"Skip"` (`LocStrings` de #192: `tutorial.next`, `tutorial.skip`).
- Con #193: `Game Center is optional. The game signs in silently at launch; if there is no Game Center account or the sign-in is cancelled, everything works the same. "Achievements" appears in the menu only while signed in.`
- Con #195: `After a match, "Challenge a friend" copies a text with an 8-character code to paste into WhatsApp or any app. The app sends nothing to any server. To try "Accept challenge", paste that copied text.`

**GitHub Pages ya está publicado** según AGENTS («Página de privacidad y soporte publicada en GitHub Pages desde la rama `gh-pages`»), y los anclajes `#soporte` y `#privacidad` existen en `gh-pages`. Lo que falta es comprobar que las dos URL cargan por HTTP: desde esta sesión no se pudo, porque su red no permite ese host. Queda en la lista de §6.

## 6. Lo que solo puede hacer el PO en App Store Connect

Todo esto es **de Rafael**; nadie más lo hace ni lo da por hecho. El orden detallado de los pasos técnicos sigue en el [§7 del borrador del 21 nov](2026-11-21-app-store-ficha.md#7-pasos-que-solo-puede-hacer-el-po-en-orden).

- [ ] **[PO]** Pagar el Apple Developer Program (US$99 al año).
- [ ] **[PO]** Aceptar los acuerdos en «Business» (el de apps gratuitas viene con el programa). Los datos bancarios y fiscales solo hacen falta si algún día se cobra algo.
- [ ] **[PO]** Declarar el estado de comerciante (*trader*) si la app se distribuye en la Unión Europea (Ley de Servicios Digitales). Verificar si App Store Connect lo pide al elegir países.
- [ ] **[PO]** Crear el App ID y el registro de la app con el bundle ID de §5, el nombre (si está tomado, ver pregunta abierta 1), el idioma principal y un SKU.
- [ ] **[PO]** Comprobar que las dos URL de §5 cargan, sin iniciar sesión: en el Terminal del Mac, `curl -sSIL https://rafaallendes-boop.github.io/squash-clash/` debe terminar en `HTTP/2 200`. Después abrir las dos URL en el iPhone y ver que llegan a las secciones de soporte y privacidad.
- [ ] **[PO]** Cargar los textos de §1 en las dos localizaciones (sin «Novedades», que la 1.0 no lleva), la categoría, las URLs, el copyright y las notas de revisión.
- [ ] **[PO]** Con la build de la 1.0 ya aprobada, responder la clasificación por edades (§2), App Privacy (§3) y el cumplimiento de exportación.
- [ ] **[PO]** Capturar y subir las capturas (§4).
- [ ] **[PO]** Si entra #193: crear los logros y las tablas de Game Center y activarlo en la versión (pregunta abierta 4).
- [ ] **[PO]** Corregir en la política publicada en `gh-pages` la frase «Estos datos nunca salen del dispositivo, salvo que tú los copies» (respaldos de iOS) y, si entra #193 o #195, ajustarla a esas funciones (pregunta abierta 7).
- [ ] **[PO]** Crear la clave de API y llenar `scripts/release.env` fuera del repositorio; autorizar `release-ios.sh --export` y `--upload`.
- [ ] **[PO]** Agregar a los probadores internos de TestFlight (decidido el 5 dic: solo internos en la primera ronda) y escribir el «Qué probar».
- [ ] **[PO]** Decidir las preguntas abiertas de §7 y las que siguen abiertas en el §8 del borrador del 21 nov (Documents y versión visible antes de la tienda; módulos de Unity sin uso; ID de equipo).
- [ ] **[PO]** Enviar a revisión y publicar.

## 7. Preguntas abiertas para el PO

El precio quedó decidido por el PO (§5). El idioma principal y la ficha en inglés quedaron resueltos con #192 (1.2 y 1.4) y lo que declara la app pasó a §8 como comprobación. Las demás siguen abiertas.

1. **Nombre disponible.** Si «Squash Titans» está tomado en la tienda, la alternativa de borrador es «Squash Titans: Rally 3D» (23 caracteres). **Propuesta de Claude, pendiente de aprobación del PO.**
2. **Número de versión.** `bundleVersion` es `0.1.0`. ¿La primera versión de la tienda sale como 1.0? Cambiarlo es un encargo aparte (toca la etiqueta del menú y `BuildInfo`).
3. **Qué PR entran en la 1.0.** ¿Entran «Camino a Lima» (#190), el inglés (#192) y el reto (#195) antes de subir la build? Hoy están apiladas: #192 va sobre #190, #193 sobre #192 y #195 sobre #193. Define la variante A o B, los bloques opcionales de 1.1 y 1.2, la captura 6 y las notas de 5.1.
4. **Game Center en la 1.0** (#193). ¿Sale la 1.0 con Game Center? Si sale, el PO tiene que crear en App Store Connect los 10 logros y las 2 tablas con los IDs exactos del [documento de la rama](https://github.com/rafaallendes-boop/squash-clash/blob/feat/game-center/docs/release/2026-12-11-game-center.md), con título y descripciones en los dos idiomas y una imagen por logro, y activar Game Center en la versión. Además: responder App Privacy con Game Center sobre la build aprobada (§3, sin respuesta propuesta) y confirmar la respuesta de Concursos (§2). Si no sale, la build no debería llevar la rama o debería exportarse sin `SQUASH_GAMECENTER=1`, que hoy fija `scripts/release-ios.sh` en esa rama.
5. **Comprobación de red.** ¿Hacer la prueba del Informe de privacidad de apps (§3) antes de responder App Privacy?
6. **Métricas de probadores.** Si se les pide a los probadores de TestFlight que envíen su carpeta de métricas por correo, el envío lo hace la persona, no la app. Aun así, conviene decidir si se les pide y si la política lo menciona.
7. **Política publicada.** Hoy dice «Estos datos nunca salen del dispositivo, salvo que tú los copies», pero los respaldos de iOS en iCloud o en un computador incluyen Documents (§3). ¿Se corrige antes de enviar a revisión, por ejemplo con «La app no envía estos datos a ningún servidor; pueden ir en los respaldos de tu iPhone en iCloud o en tu computador»? Además, si entra #193 o #195, deja de calzar en parte: habría que decir que Game Center es opcional y de Apple, que con sesión iniciada los logros y dos puntajes van a Game Center, y que el reto copia un texto para pegarlo en cualquier app sin que la app envíe nada.
8. **Titular del copyright.** ¿«Rafael Allendes» o otro nombre?
9. **Documents y versión visible en la tienda** (decisiones 1 y versión del §8 del borrador). Si se cierra Documents o se oculta la versión, hay que ajustar la política y la página de soporte, que hoy dicen «puedes verlos en la app Archivos» y «la versión que aparece en el menú». La política tampoco menciona el avance de «Camino a Lima», que se guarda igual que los récords.

## 8. Lo que no se pudo verificar

- Las reglas actuales de Apple. El 11 dic se consultaron [App Privacy Details](https://developer.apple.com/app-store/app-privacy-details/), [valores y definiciones de edades](https://developer.apple.com/help/app-store-connect/reference/app-information/age-ratings-values-and-definitions) y [cómo responder el cuestionario](https://developer.apple.com/help/app-store-connect/manage-app-information/set-an-app-age-rating). Ninguna nombra Game Center, GameKit ni tablas de clasificación: «Concursos: poco frecuente» es una lectura de esas páginas que el PO confirma al responder, y App Privacy con Game Center queda sin respuesta propuesta. También se consultó [Game Center y privacidad](https://www.apple.com/legal/privacy/data/en/game-center/). También se consultaron las [especificaciones de capturas](https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications). No se volvieron a consultar: nombre de la localización de Latinoamérica y subcategorías.
- #192, #193 y #195 no se han compilado en Unity ni probado en un iPhone, según sus propios documentos: el inglés en un iPhone en inglés, el inicio de sesión de Game Center y que el texto copiado llegue al portapapeles.
- Que las URL de GitHub Pages carguen por HTTP (la red de esta sesión no permite ese host).
- Que el nombre esté libre en la tienda.
- El Info.plist exportado y el aspecto real de las capturas: requieren el Mac o el iPhone. Si entra #192, `IosReleaseSettings.UpdatePlist` fija `CFBundleDevelopmentRegion = es` y `CFBundleLocalizations = [es, en]` (prueba `IosReleaseLaneTests.PlistPostprocess_DeclaresSpanishAndEnglish`, no corrida). La spec de #192 (§7) deja sin verificar si App Store Connect lista el inglés solo con esa clave o si hacen falta carpetas `.lproj`; comprobarlo en la primera build subida, en los idiomas que muestra la ficha. Sin #192, Unity usa su Info.plist base y la clave no se fija en el repositorio.
- Si App Store Connect acepta solo el tamaño mediano (1206×2622) o pide también uno grande: la página de Apple es ambigua (4.1). Se ve al cargar.

## Apéndice: método de recuento

Cada texto de §1 va en un bloque de código `text` precedido de `<!-- campo:<id> max:<límite> -->`. Para contarlos de nuevo tras editar:

```sh
python3 -I - docs/release/2026-12-11-ficha-lista.md <<'EOF'
import re, sys, unicodedata
doc = open(sys.argv[1], encoding="utf-8").read()
fields = {k: (int(m), unicodedata.normalize("NFC", t.rstrip("\n")))
          for k, m, t in re.findall(r"<!-- campo:(\S+) max:(\d+) -->\n```text\n(.*?)```", doc, re.S)}
def insert(text, block, before):
    cut = "\n\n" + before
    assert cut in text
    return text.replace(cut, "\n\n" + block + cut, 1)
for lang, desc, rec, way, b, gc, reto, close, close_gc in (
        ("es", "es.descripcion", "TUS RÉCORDS", "A TU MANERA", "es.descripcion-bloque-B", "es.descripcion-bloque-gc", "es.descripcion-bloque-reto",
         "El juego no los envía a ningún servidor.", "es.descripcion-cierre-gc"),
        ("en", "en.description", "YOUR RECORDS", "YOUR WAY", "en.description-block-B", "en.description-block-gc", "en.description-block-reto",
         "The game doesn't send them to any server.", "en.description-cierre-gc")):
    base = fields[desc][1]
    fields[desc + "-B"] = (4000, insert(base, fields[b][1], rec))
    full = insert(insert(fields[desc + "-B"][1], fields[gc][1], way), fields[reto][1], way)
    assert full.endswith(close)
    full = full[:-len(close)] + fields[close_gc][1]
    if lang == "en":
        full += "\n\n" + fields["en.description-nota-sin-192"][1]
    fields[desc + "-max"] = (4000, full)
for key, (limit, text) in fields.items():
    print(f"{key:28} {len(text):5} / {limit}  {'OK' if len(text) <= limit else 'EXCEDE'}")
# keyword checks, including the Game Center swaps of 1.1 and 1.2
def words(s): return set(w.lower() for w in re.findall(r"[\wÀ-ÿ]+", s))
swaps = {"es": ("cancha", "logros"), "en": ("court", "ranking")}
for lang, name, sub, kws in (("es","es.nombre","es.subtitulo",["es.palabras-clave","es.palabras-clave-B"]),("en","en.name","en.subtitle",["en.keywords","en.keywords-B"])):
    taken = words(fields[name][1]) | words(fields[sub][1])
    for k in kws:
        old, new = swaps[lang]
        for label, t in ((k, fields[k][1]), (k + "-gc", ",".join(new if i == old else i for i in fields[k][1].split(",")))):
            items = t.split(",")
            print(label, len(t), "chars", len(t.encode("utf-8")), "bytes", "spaces-after-comma:", ", " in t, "repeats:", [i for i in items if words(i) & taken], "dupes:", len(items)!=len(set(items)), "n=", len(items))
EOF
```

«-max» es el peor caso: la descripción con los bloques B, Game Center y reto y, en inglés, la nota de «sin #192» (en la práctica no van juntas, pero así se acota el largo). Las últimas líneas de la salida revisan las palabras clave, también con el cambio de Game Center («-gc»): largo en caracteres y en bytes UTF-8, espacios después de una coma, palabras del nombre o del subtítulo repetidas y duplicados.
