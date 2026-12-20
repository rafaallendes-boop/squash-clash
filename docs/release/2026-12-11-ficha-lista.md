# Borrador de ficha de App Store

**Textos de §1 y TestFlight (§9) puestos al día el 14 dic (Y1, subagente Claude Sonnet; revisión de Opus no independiente, sin Codex).** Redacción original: 11 dic 2026 · Rama `docs/ficha-app-store`, base `main` `1444760`. Redactó Claude (subagente, Opus) bajo la delegación del 10 dic (AGENTS §2). Solo documentación: sin cambios de código, presets, física ni hashes de §5. Nada se ha creado ni enviado en App Store Connect.

**Actualización del 15 dic.** «Squash Titans» es el nombre oficial ([registro](../reviews/2026-11-18-po-approvals.md)). La política y el soporte corregidos están publicados en GitHub Pages, y la descripción de la beta y el «Qué probar» de la 1954 se cargaron en App Store Connect (§9.1).

**Actualización del 12 dic.** «Squash Titans» es el nombre provisional elegido por Rafael. Queda pendiente la consulta legal antes de la tienda. [Registro del PO](../reviews/2026-11-18-po-approvals.md#12-dic-2026--nombre-provisional-squash-titans).

**Alcance.** La ficha de App Store es exclusiva del PO (AGENTS §7) y la delegación del 10 dic no la cubre expresamente. Por eso este documento deja todo listo para copiar, pero **los textos, la categoría, Kids, la clasificación por edades y las respuestas de App Privacy son propuestas de Claude hasta que Rafael las apruebe**. Las elecciones de Claude van marcadas **Propuesta de Claude, pendiente de aprobación del PO**. El precio de la 1.0 se registra con el texto literal del PO en §5. Esta ficha reemplazará los §1–§4 del [borrador del 21 nov](2026-11-21-app-store-ficha.md) solo cuando el PO la apruebe. Hasta entonces el borrador sigue como está, y su §5 (texto de la política), §7 (pasos) y §8 (decisiones del PO) siguen vigentes.

**Qué entra en la 1.0.** Lo que está en `main` (al 14 dic, `52e64df3`). Ya están dentro #190 («Camino a Los Ángeles»), #192 y #201 (inglés), #208 y #211 (reto y hoja de compartir), #209 (Ajustes), #215 (canchas, «Prepara el partido») y #217 (tipos de jugador, dificultad). Siguen abiertas y fuera de las builds #188 y #189 (cambios del rival, no cambian la ficha) y #193 (Game Center: bloque en 1.5, §2 y §3).

## 1. Textos de la tienda

**Puesto al día el 14 dic** sobre `main` `52e64df3`, con lo que el juego hace hoy según [docs/roadmap.md](../roadmap.md) y el código: «Camino a Los Ángeles», las tres canchas, los cuatro jugadores con atributos, la dificultad dentro de «Prepara el partido», las tandas de práctica, el reto con la hoja de compartir de iOS (#211), Ajustes y el inglés (#192). Ya no hay variantes A y B: #190, #192, #208 y #215 están en `main`. Game Center (#193) sigue abierta y fuera de las builds; su bloque queda en 1.5 por si entra. Todo sigue siendo **propuesta de Claude, pendiente de aprobación del PO**; la ficha es de Rafael (AGENTS §7).

Localizaciones: **Español (México)**, que App Store Connect usa para las tiendas de Latinoamérica (verificar el nombre exacto de la localización al crearla), e **Inglés (EE. UU.)**. Idioma principal: Español (México): es el idioma base del juego y el que declara la app (`CFBundleDevelopmentRegion = es`). El juego sale en inglés si el idioma preferido del iPhone es inglés.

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
Squash 3D con un dedo: apunta, carga y suelta. Elige jugador, cancha y dificultad, sube el Camino a Los Ángeles y revive tu mejor punto en cámara lenta.
```

<!-- campo:es.palabras-clave max:100 -->
```text
raqueta,deporte,pelota,rally,volea,partido,entrenar,arcade,pared,rival,saque,cancha,zurdo,torneo
```

Las palabras clave no repiten «squash», «titans», «3D», «solo» ni «dedo», que ya están en el nombre y el subtítulo.

<!-- campo:es.descripcion max:4000 -->
```text
Squash Titans es squash en 3D para iPhone que se juega con un solo dedo. Apunta, tira hacia atrás para cargar el golpe y suelta. Si sueltas justo a tiempo, el golpe sale «Perfecto».

PREPARA TU PARTIDO
• Elige tu jugador entre cuatro, cada uno con sus puntos fuertes y débiles en velocidad, resistencia, potencia, control, volea y colocación.
• Elige la dificultad (Fácil, Media o Difícil) y la cancha: Club del barrio, Cobre o Noche en Los Ángeles.

PARTIDOS
• Partidos a 7 puntos, con 2 de diferencia, contra un rival que controla el juego.
• Tres estilos de rival: Fondista, Definidor y Completo.
• Golpea de derecha y de revés, de volea o tras el bote, y usa la pared lateral para jugar a dos paredes.
• Elige tu saque: rápido o globo.
• Un árbitro marca el saque, el «¡Tin!» y el «Match ball».
• Tu energía y la del rival bajan en los puntos largos: administra el ritmo.
• Al final, la tarjeta del partido muestra el golpe del partido y el desglose de tus puntos. «Revancha» te deja jugar de nuevo contra el mismo rival.

CAMINO A LOS ÁNGELES
• Ocho etapas contra rivales ficticios de nivel creciente, desde una liga de barrio hasta la final en Los Ángeles. Ganar una etapa abre la siguiente y perder no te hace retroceder.

REPETICIÓN
• Revive el mejor punto del partido, con cámara lenta en el golpe final.

ENTRENA TU GOLPE
• Tres tandas: Drive, Volea y Recepción del saque. Cada una cuenta tus golpes «Perfecto» y guarda tu mejor marca.
• Después de un partido, el juego puede proponerte practicar la recepción o la volea según cómo te fue.

TUS RÉCORDS
• Rally más largo, racha de victorias, racha de puntos, mayor diferencia, victoria más rápida y victorias por nivel.

RETA A UN AMIGO
• Al terminar un partido, «Retar a un amigo» abre la hoja de compartir de tu iPhone con un mensaje con tu resultado y un código de 8 letras y números. Tu amigo lo pega en «Aceptar reto», enfrenta al mismo rival en el mismo nivel y el juego compara los dos resultados. La app no envía nada por su cuenta.

A TU MANERA
• Juega en español o en inglés, según el idioma de tu iPhone.
• Juega como diestro o zurdo.
• Activa o apaga el sonido y la música por separado.
• Vibración distinta para un golpe «Perfecto» y para uno válido.
• Tutorial corto y consejos durante tu primer partido.
• Música y efectos originales, creados para el juego.

SIN ANUNCIOS NI COMPRAS
• Funciona sin conexión y sin crear una cuenta. Tus ajustes, récords y registros de juego se guardan en tu iPhone. El juego no los envía a ningún servidor.
```

«Novedades» no se muestra en la primera versión (1.4): este texto no se carga en la 1.0.

<!-- campo:es.novedades max:4000 -->
```text
Primera versión: partidos con jugadores de distintos tipos, tres canchas y tres niveles, Camino a Los Ángeles con ocho etapas, «Entrena tu golpe», récords, repetición del mejor punto en cámara lenta y retos entre amigos.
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
One-finger 3D squash: aim, pull back, release. Pick your player, court and difficulty, climb the Road to Los Angeles and relive your best point in slow motion.
```

<!-- campo:en.keywords max:100 -->
```text
racquet,sport,ball,rally,volley,match,training,arcade,wall,rival,serve,court,lefty,offline
```

Las palabras clave no repiten «squash», «titans», «one», «finger» ni «3D». «offline» sigue siendo cierto: el juego no necesita conexión.

<!-- campo:en.description max:4000 -->
```text
Squash Titans is 3D squash for iPhone, played with one finger. Aim, pull back to load the shot and release. Let go right on time and the shot is “Perfect”.

SET UP YOUR MATCH
• Pick your player from four, each with their own strengths and weaknesses in speed, stamina, power, control, volley and positioning.
• Pick the difficulty (Easy, Medium or Hard) and the court: Neighborhood club, Copper or Night in Los Angeles.

MATCHES
• Games to 7 points, win by 2, against a rival controlled by the game.
• Three rival styles: Retriever, Attacker and All-round.
• Hit forehands and backhands, volleys or after the bounce, and use the side wall for two-wall shots.
• Choose your serve: fast or lob.
• A referee calls the serve, the “Tin!” and “Match ball”.
• Your energy and your rival's drop in long rallies, so pacing matters.
• At the end, the match card shows the shot of the match and a breakdown of your points. Rematch plays the same rival again.

ROAD TO LOS ANGELES
• Eight stages against fictional rivals of rising level, from a neighborhood league to the final in Los Angeles. Winning a stage opens the next one, and losing never sets you back.

REPLAY
• Relive the best point of the match, with slow motion on the final shot.

TRAIN YOUR SHOT
• Three drills: Drive, Volley and Return of serve. Each one counts your “Perfect” shots and keeps your best score.
• After a match, the game may suggest practising your return or your volley, based on how it went.

YOUR RECORDS
• Longest rally, win streak, point streak, biggest winning margin, fastest win and wins by level.

CHALLENGE A FRIEND
• After a match, Challenge a friend opens your iPhone's share sheet with a message with your score and an 8-character code. Your friend pastes it into Accept challenge, faces the same rival at the same level, and the game compares both scores. The app sends nothing on its own.

YOUR WAY
• Play in Spanish or English, following your iPhone's language.
• Play right-handed or left-handed.
• Turn sound and music on or off separately.
• A different vibration for a “Perfect” shot and for a valid one.
• A short tutorial and tips during your first match.
• Original music and sound effects, made for the game.

NO ADS, NO PURCHASES
• Works offline, with no account to create. Your settings, records and game logs are saved on your iPhone. The game doesn't send them to any server.
```

«Novedades» no se muestra en la primera versión (1.4): este texto no se carga en la 1.0.

<!-- campo:en.whats-new max:4000 -->
```text
First release: matches with different player types, three courts and three levels, Road to Los Angeles with eight stages, “Train your shot”, records, a slow-motion replay of your best point and challenges between friends.
```

### 1.3 Recuento de caracteres y bytes

Contado con el script del apéndice sobre este mismo archivo (`len()` de Python sobre el texto en NFC: una letra con tilde cuenta 1). Las palabras clave se miden además en **bytes UTF-8**, porque su límite es de bytes: «You can provide up to 100 bytes of content» ([información de la versión](https://developer.apple.com/help/app-store-connect/reference/app-information/platform-version-information/), consultada el 11 dic). Los demás límites son de caracteres.

| Campo | ES | EN | Límite |
|---|---|---|---|
| Nombre | 13 | 13 | 30 |
| Subtítulo | 26 | 20 | 30 |
| Texto promocional | 152 | 159 | 170 |
| Palabras clave, bytes UTF-8 | 96 | 90 | 100 bytes |
| Descripción | 2513 | 2372 | 4.000 |
| Novedades (no va en la 1.0) | 220 | 221 | 4.000 |

### 1.4 Por qué estos textos (propuesta de Claude, pendiente de aprobación del PO)

- **Nombre oficial «Squash Titans»**, elegido por Rafael el 12 dic y oficial desde el 15 dic (`productName` en `ProjectSettings.asset`). La consulta legal de marca no consta como hecha (pregunta abierta 1).
- **Solo lo que el código respalda.** Cada punto de la descripción sale de `main`: marcador a 7 con 2 de diferencia (`RallyParams.MatchTarget`/`MatchMargin`), estilos y niveles (`LocStrings`: `style.*`, `level.*`), cuatro jugadores y seis atributos (`PlayerCatalog`, `trait.*`), tres canchas (`court.theme.*`), ocho etapas (`career.*`), tandas (`ShotDrills`: Drive, Volea, Recepción), récords (`PersonalRecords`), reto con la hoja de compartir de iOS (`ChallengeShare`, `SquashChallengeShare.mm`), vibración solo en «Perfecto» y válido, español e inglés (`Loc`), audio original y fuente OFL. Sin «el mejor», sin marcas ni jugadores reales, sin cifras de rendimiento, y sin «olímpico», «LA28» ni años.
- **El rival no se llama «IA».** El texto dice «un rival que controla el juego».
- **«Camino a Los Ángeles»** en lugar de «Camino a Lima»: así se llama en el juego desde #215. La ficha no nombra la ciudad de las primeras etapas.
- **El reto no nombra WhatsApp** para no poner una marca ajena en la ficha. La hoja de compartir de iOS (#211) deja elegir la app; si falla, el juego copia el texto al portapapeles.
- **«Novedades» no se muestra en la primera versión.** Apple, [información de la versión](https://developer.apple.com/help/app-store-connect/reference/app-information/platform-version-information/): «This property isn't available for the first version of the app but required for all subsequent versions.» El texto queda como base de las «Novedades» de la versión siguiente.

### 1.5 Si entra Game Center (#193)

Solo si la rama se fusiona y se prueba. Insertar antes de «A TU MANERA» / «YOUR WAY» y cambiar la última frase de la descripción, porque con sesión iniciada los logros y dos puntajes sí van a Game Center. La rama tiene 10 logros y 2 tablas (etapas del camino y mejor racha de victorias; los IDs están en su `docs/release/2026-12-11-game-center.md`).

<!-- campo:es.descripcion-bloque-gc max:4000 -->
```text
GAME CENTER, SI QUIERES
• Con sesión en Game Center, el juego suma 10 logros y 2 tablas de clasificación: Camino a Los Ángeles y mejor racha de victorias. Sin sesión, todo funciona igual.
```

<!-- campo:es.descripcion-cierre-gc max:4000 -->
```text
El juego no los envía a ningún servidor, salvo los logros y puntajes que van a Game Center si tienes sesión iniciada.
```

<!-- campo:en.description-block-gc max:4000 -->
```text
GAME CENTER, IF YOU WANT
• Signed in to Game Center? Earn 10 achievements and climb 2 leaderboards: Road to Los Angeles and best win streak. Without it, everything works the same.
```

<!-- campo:en.description-cierre-gc max:4000 -->
```text
The game doesn't send them to any server, except the achievements and scores that go to Game Center while you're signed in.
```

## 2. Clasificación por edades

Resultado esperado: **4+** (**Propuesta de Claude, pendiente de aprobación del PO**). El cuestionario de Apple cambió en 2025 (nuevos tramos y preguntas sobre funciones de la app). Las filas siguen los temas del cuestionario vigente según lo que se conoce a la fecha; **verificar los nombres exactos en App Store Connect** y confirmar el resultado que muestre. Fuente: [valores y definiciones](https://developer.apple.com/help/app-store-connect/reference/app-information/age-ratings-values-and-definitions).

| Pregunta | Respuesta | Por qué, desde el código |
|---|---|---|
| Controles parentales / verificación de edad propios | No | No hay cuentas propias ni ajustes por edad; los ajustes del menú son sonido, música y mano (`FirstRunFlow`). Game Center (#193) es de Apple y no agrega controles del juego. |
| Acceso web sin restricción | No | Apple evalúa si se puede navegar libremente desde la app. Desde #249, la única llamada a `Application.OpenURL` está en `Assets/SquashClash/Runtime/Menu/StoreLinks.cs`. Abre el navegador externo de iOS (Safari si es el predeterminado) solo cuando la URL coincide exactamente con una de las tres URL propias de privacidad y soporte. La PR #258 agrega el borrador fijo en la app externa de correo. El juego carece de navegador integrado. |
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

Si más adelante se agregan anuncios, compras o se amplía el acceso web, este cuestionario se vuelve a responder. Definiciones citadas: [valores y definiciones](https://developer.apple.com/help/app-store-connect/reference/app-information/age-ratings-values-and-definitions) (consultada el 11 dic). Ni esa página ni [cómo responder el cuestionario](https://developer.apple.com/help/app-store-connect/manage-app-information/set-an-app-age-rating) mencionan Game Center, tablas de clasificación ni partidas entre jugadores.

## 3. Privacidad de la app (App Privacy)

**La respuesta depende de la build que el PO apruebe para la 1.0** (pregunta abierta 3). Se responde en App Store Connect sobre esa build, no antes, y la responde el PO.

**Propuesta para una build de `main` sin #193: «Datos no recopilados» (Data Not Collected), sin seguimiento (tracking)** (**Propuesta de Claude, pendiente de aprobación del PO**). Apple considera «recopilar» transmitir datos fuera del dispositivo ([definiciones](https://developer.apple.com/app-store/app-privacy-details/)), y el código de `main` no lo hace. Con #195 y sin #193 la propuesta es la misma (abajo). Con #193 esta ficha no propone respuesta (abajo).

Base verificada en `main` `1444760` el 11 dic:

- **Manifiesto** `Assets/Plugins/iOS/PrivacyInfo.xcprivacy`: `NSPrivacyTracking` falso, sin dominios de seguimiento, `NSPrivacyCollectedDataTypes` vacío y una sola API de motivo requerido, `UserDefaults` CA92.1 (PlayerPrefs). Unity agrega su propio manifiesto al exportar y `scripts/verify-ios-export.py` lo comprueba ([informe del 21 nov](../reviews/2026-11-21-store-prep.md)). La respuesta de la ficha coincide con el manifiesto.
- **Red.** La app sin #193 no usa API de red. `StorePrepTests.ShippedCode_HasNoNetworkOrAnalyticsApis` vigila `UnityWebRequest`, `HttpClient`, `WebClient`, `System.Net.`, `UnityEngine.Analytics`, `Unity.Services` y `CrashReport` en los `.cs` de `Assets/SquashClash` fuera de `Tests/` y `Editor/`. La revisión de los archivos nativos `SquashThermal.mm`, `SquashHaptics.mm` y `SquashChallengeShare.mm` tampoco encontró `NSURL` ni `URLSession`. Desde #249, la única llamada a `Application.OpenURL` está en `Assets/SquashClash/Runtime/Menu/StoreLinks.cs`. Solo abre el navegador externo de iOS (Safari si es el predeterminado) cuando la URL coincide exactamente con una de las tres de privacidad y soporte (`#privacidad`, `#soporte` y `#english`). La solicitud la hace el navegador y la app le pasa únicamente la URL fija. En la PR #258, la misma lista cerrada admite además el `mailto:` fijo de soporte autorizado el 20 dic. Abre un borrador editable en el correo del sistema con destinatario, asunto y texto prellenados, sin adjuntos ni datos del juego o dispositivo. La persona decide si lo envía. La prueba limita esa excepción a `StoreLinks.cs`. El reto abre la hoja de compartir de iOS o copia el texto al portapapeles (`ChallengeShare.cs`). Con #193 aparece la Social API de Unity (Game Center, abajo).
- **Servicios de Unity.** `UnityConnectSettings`: Analytics, Ads, Purchasing, Cloud Diagnostics y Performance Reporting apagados. `ProjectSettings.asset`: `submitAnalytics 0` y `enableCrashReportAPI 0`; la prueba `UnityDataSubmission_IsDisabled` los fija.
- **Lo que se guarda en el iPhone.** PlayerPrefs (ajustes, nivel, mano, récords, avisos vistos, contador de estilos y jugador elegido). En Documents (`Application.persistentDataPath`): `metrics/` en todas las builds, y `presets/` solo si un panel DEV guarda uno (la build pública no lo escribe; auditoría del 15 dic) (`MetricsLog`: JSONL con fecha UTC, build, hashes y eventos del juego, más `install-id.txt` con un GUID aleatorio). `spike/` solo existe en DEV. La app no envía ninguno de estos archivos a ningún servidor.
- **Cómo pueden salir del iPhone los archivos de Documents.** La app no los envía, pero el sistema y las personas sí pueden sacarlos, siempre fuera de la app:
  - **Respaldos de iOS.** Apple, [Using the file system effectively](https://developer.apple.com/documentation/foundation/using-the-file-system-effectively) (consultada el 11 dic): «The system backs up files in the `Documents` folder when connecting an iOS device to a macOS computer with a USB cable, or when performing an iCloud backup.» La app no excluye estos archivos del respaldo (no usa `isExcludedFromBackup`).
  - **La copia del PO.** Antes de cada instalación, el Mac del PO copia `Documents/presets` y `Documents/metrics` con `xcrun devicectl device copy from --domain-type appDataContainer` (AGENTS §8), por cable o por wifi: la instalación del 11 dic se hizo por wifi. `scripts/install-ios.sh` solo instala y lanza la app. Ver [métricas del iPhone](../reviews/2026-11-22-metricas-iphone.md).
  - **La app Archivos.** Las builds habituales de TestFlight y las builds de instalación llevan `UIFileSharingEnabled` y `LSSupportsOpeningDocumentsInPlace` en `true` para permitir acceso a Documents. En la build de App Store 1.0, que se prueba primero en TestFlight, ambas claves quedan en `false`. Ver §9.3.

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
| 6 | Lista de «Camino a Los Ángeles» | Las ocho etapas con la próxima marcada | Camino a Los Ángeles, ocho etapas hasta la final | Road to Los Angeles, eight stages to the final |

Las capturas de la ficha en inglés pueden salir de un iPhone con el idioma en inglés, para que muestren la interfaz en inglés (**Propuesta de Claude, pendiente de aprobación del PO**; si no se hacen, se usan las mismas capturas en español en las dos fichas). Los textos de la tabla son pies de foto para quien arme las imágenes. App Store Connect no tiene un campo de pie de foto; si se quieren sobre la imagen, hay que componerlos aparte (no incluido aquí). Las capturas sin texto encima también son válidas.

Evitar el menú de inicio con la build dev, que muestra «Práctica (dev)» y la versión `v1.0+…`. En las demás pantallas la build dev deja el botón «DEV» pequeño (40×28, 50 % de opacidad) en una esquina ([informe del 21 nov](../reviews/2026-11-21-store-prep.md), §Cambios). Si se nota en alguna captura, repetirla con la build prod en la siguiente ventana de instalación (§8 de AGENTS; `scripts/install-ios.sh prod`).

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

Con #192, #208 y #211 en `main`, agregar al final de la base estas dos frases (y cambiar en la base `"Jugar" (Play)` por `"Play" ("Jugar" in Spanish)` en las dos apariciones, `"Siguiente" (Next)` por `"Next"` y `"Saltar" (Skip)` por `"Skip"`; `LocStrings`: `tutorial.next`, `tutorial.skip`):

- `The interface follows the device language: English when the iPhone's preferred language is English, Spanish otherwise. Settings has a language picker (Automatic, Spanish, English).`
- `After a match, "Challenge a friend" opens the iOS share sheet with a text that has an 8-character code. The app sends nothing to any server. To try "Accept challenge", paste that text.`
- Solo con #193: `Game Center is optional. The game signs in silently at launch; if there is no Game Center account or the sign-in is cancelled, everything works the same. "Achievements" appears in the menu only while signed in.`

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
- [ ] **[PO]** Para el archivo de App Store 1.0 (§9.3), comprobar que siguen disponibles el equipo y el bundle en el `scripts/release.env` local ignorado y la sesión de Xcode con la cuenta de Apple de Rafael. Son los que se usaron para TestFlight el 15 dic (AGENTS §8).
- [ ] **[PO]** Agregar a los probadores internos de TestFlight (decidido el 5 dic: solo internos en la primera ronda) y escribir el «Qué probar».
- [ ] **[PO]** Decidir las preguntas abiertas de §7 y las que siguen abiertas en el §8 del borrador del 21 nov (versión visible antes de la tienda, módulos de Unity sin uso e ID de equipo).
- [ ] **[PO]** Enviar a revisión y publicar.

## 7. Preguntas abiertas para el PO

El precio quedó decidido por el PO (§5). El idioma principal y la ficha en inglés quedaron resueltos con #192 (1.2 y 1.4) y lo que declara la app pasó a §8 como comprobación. Las demás siguen abiertas.

1. **Nombre disponible.** Si «Squash Titans» está tomado en la tienda, la alternativa de borrador es «Squash Titans: Rally 3D» (23 caracteres). **Propuesta de Claude, pendiente de aprobación del PO.**
2. **Número de versión.** `bundleVersion` está en `1.0` desde #247. El procedimiento para generar el archivo de la tienda está en §9.3.
3. **Qué PR entran en la 1.0.** Resuelta en lo que ya está en `main` (#190, #192, #208, #215, #217). Sigue abierta la pregunta de Game Center (#193, punto 4).
4. **Game Center en la 1.0** (#193). ¿Sale la 1.0 con Game Center? Si sale, el PO tiene que crear en App Store Connect los 10 logros y las 2 tablas con los IDs exactos del [documento de la rama](https://github.com/rafaallendes-boop/squash-clash/blob/feat/game-center/docs/release/2026-12-11-game-center.md), con título y descripciones en los dos idiomas y una imagen por logro, y activar Game Center en la versión. Además: responder App Privacy con Game Center sobre la build aprobada (§3, sin respuesta propuesta) y confirmar la respuesta de Concursos (§2). Si no sale, la build no debería llevar la rama o debería exportarse sin `SQUASH_GAMECENTER=1`, que hoy fija `scripts/release-ios.sh` en esa rama.
5. **Comprobación de red.** ¿Hacer la prueba del Informe de privacidad de apps (§3) antes de responder App Privacy?
6. **Métricas de probadores.** Si se les pide a los probadores de TestFlight que envíen su carpeta de métricas por correo, el envío lo hace la persona, no la app. Aun así, conviene decidir si se les pide y si la política lo menciona.
7. **Política publicada.** Hoy dice «Estos datos nunca salen del dispositivo, salvo que tú los copies», pero los respaldos de iOS en iCloud o en un computador incluyen Documents (§3). ¿Se corrige antes de enviar a revisión, por ejemplo con «La app no envía estos datos a ningún servidor; pueden ir en los respaldos de tu iPhone en iCloud o en tu computador»? Además, si entra #193 o #195, deja de calzar en parte: habría que decir que Game Center es opcional y de Apple, que con sesión iniciada los logros y dos puntajes van a Game Center, y que el reto copia un texto para pegarlo en cualquier app sin que la app envíe nada.
8. **Titular del copyright.** ¿«Rafael Allendes» o otro nombre?
9. **Documents y versión visible en la tienda.** El 16 dic Rafael aprobó cerrar el acceso a Documents en App Store 1.0 y mantenerlo en las builds habituales de TestFlight (§9.3). Por decisión DELEGADA a Claude el 14 dic (Y1, `feat/testflight-polish`), la versión técnica se muestra solo en Ajustes en prod (§9.4). La política y la página de soporte se corrigieron y publicaron el 15 dic, con el sí de Rafael: ya no hablan de la app Archivos ni de la versión en el menú, y mencionan el avance de «Camino a Los Ángeles», la hoja de compartir y TestFlight.

## 8. Lo que no se pudo verificar

- Las reglas actuales de Apple. El 11 dic se consultaron [App Privacy Details](https://developer.apple.com/app-store/app-privacy-details/), [valores y definiciones de edades](https://developer.apple.com/help/app-store-connect/reference/app-information/age-ratings-values-and-definitions) y [cómo responder el cuestionario](https://developer.apple.com/help/app-store-connect/manage-app-information/set-an-app-age-rating). Ninguna nombra Game Center, GameKit ni tablas de clasificación: «Concursos: poco frecuente» es una lectura de esas páginas que el PO confirma al responder, y App Privacy con Game Center queda sin respuesta propuesta. También se consultó [Game Center y privacidad](https://www.apple.com/legal/privacy/data/en/game-center/). También se consultaron las [especificaciones de capturas](https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications). No se volvieron a consultar: nombre de la localización de Latinoamérica y subcategorías.
- #192, #193 y #195 no se han compilado en Unity ni probado en un iPhone, según sus propios documentos: el inglés en un iPhone en inglés, el inicio de sesión de Game Center y que el texto copiado llegue al portapapeles.
- Que las URL de GitHub Pages carguen por HTTP (la red de esta sesión no permite ese host).
- Que el nombre esté libre en la tienda.
- El Info.plist exportado y el aspecto real de las capturas: requieren el Mac o el iPhone. Si entra #192, `IosReleaseSettings.UpdatePlist` fija `CFBundleDevelopmentRegion = es` y `CFBundleLocalizations = [es, en]` (prueba `IosReleaseLaneTests.PlistPostprocess_DeclaresSpanishAndEnglish`, no corrida). La spec de #192 (§7) deja sin verificar si App Store Connect lista el inglés solo con esa clave o si hacen falta carpetas `.lproj`; comprobarlo en la primera build subida, en los idiomas que muestra la ficha. Sin #192, Unity usa su Info.plist base y la clave no se fija en el repositorio.
- Si App Store Connect acepta solo el tamaño mediano (1206×2622) o pide también uno grande: la página de Apple es ambigua (4.1). Se ve al cargar.

## 9. TestFlight (textos de la primera build)

Textos para «Información de la app beta» en TestFlight, listos para copiar. **Todo es propuesta de Claude, pendiente de aprobación del PO** (Y1, 14 dic): configurar TestFlight y subir la build es de Rafael (AGENTS §7). Los datos personales quedan como marcador: **no se rellenan aquí**.

### 9.1 Descripción de la beta y «Qué probar»

**Cargado el 15 dic.** En App Store Connect solo existe la localización Spanish (Mexico): la descripción de abajo está cargada así, sin «nombre provisional». El «Qué probar» de la 1954, pensado para el grupo externo, es más corto que el de abajo: el primer minuto, «Prepara el partido», «Camino a Los Ángeles» con una tanda de práctica, y un reto; cierra pidiendo qué confundió, qué frustró y qué dio ganas de volver, y cómo enviar comentarios desde TestFlight. Grupo externo «Probadores externos» con link público (tope 20); el link no se versiona.

La beta lleva una descripción por idioma y un «Qué probar» por build (límite de Apple: 4.000 caracteres cada uno; verificar en App Store Connect). Con probadores internos, «Qué probar» es opcional pero ayuda.

<!-- campo:testflight.es.descripcion max:4000 -->
```text
Squash Titans es squash en 3D para iPhone que se juega con un solo dedo: apunta, tira hacia atrás para cargar el golpe y suelta. Esta beta es una de las primeras pruebas con personas de fuera del equipo.

Qué hay: partidos contra rivales de tres estilos y tres niveles, cuatro jugadores con atributos distintos (incluidos drive y revés), tres canchas, «Camino a Los Ángeles» con ocho etapas, tandas de práctica (Drive, Volea y Recepción), récords, repetición del mejor punto en cámara lenta y retos entre amigos. El juego está en español e inglés, según el idioma de tu iPhone, y funciona sin conexión.

Es una beta: puede haber errores y cosas que cambien. Tu opinión nos sirve más cuando es concreta: qué hiciste, qué esperabas y qué pasó. Puedes enviarla desde TestFlight, con una captura de pantalla.
```

<!-- campo:testflight.en.descripcion max:4000 -->
```text
Squash Titans is 3D squash for iPhone, played with one finger: aim, pull back to load the shot and release. This beta is one of the first tests with people outside the team.

What's in it: matches against rivals with three styles at three levels, four players with different strengths, three courts, Road to Los Angeles with eight stages, practice drills (Drive, Volley and Return), records, a slow-motion replay of your best point and challenges between friends. The game is in Spanish and English, following your iPhone's language, and works offline.

This is a beta: there may be bugs and things may change. Feedback helps most when it is specific: what you did, what you expected and what happened. You can send it through TestFlight, with a screenshot.
```

<!-- campo:testflight.es.que-probar max:4000 -->
```text
Primera build. Juega al menos dos partidos y cuéntanos:

1. Los controles: ¿se entiende cómo apuntar, cargar y soltar? ¿El tutorial te sirvió o te lo saltaste?
2. «Prepara el partido»: elige jugador, dificultad y cancha. ¿Se nota la diferencia entre los cuatro jugadores? ¿La dificultad Media fue justa?
3. El golpe a dos paredes (usando la pared lateral): ¿te salió, te gustó, te pareció raro?
4. «Camino a Los Ángeles»: ¿entendiste cómo se avanza de etapa?
5. Después de un partido: la repetición en cámara lenta, «Revancha» y, si te lo ofrece, «Practicar recepción» o «Practicar volea».
6. «Retar a un amigo» (si tienes con quién): comparte el código y pídele que lo pegue en «Aceptar reto».
7. Ajustes: cambia el idioma, la mano, el sonido y la vibración.
8. Cualquier cosa que se vea cortada, se trabe, se oiga mal o te haga calentar el iPhone.

Cuando termines, dinos cuánto duró tu sesión y si volverías a jugar.
```

<!-- campo:testflight.en.what-to-test max:4000 -->
```text
First build. Play at least two matches and tell us:

1. The controls: is it clear how to aim, pull back and release? Did the tutorial help, or did you skip it?
2. Match setup: pick a player, a difficulty and a court. Can you feel the difference between the four players? Was Medium fair?
3. The two-wall shot (using the side wall): did it work, did you like it, did it feel odd?
4. Road to Los Angeles: was it clear how to move up a stage?
5. After a match: the slow-motion replay, Rematch and, if offered, “Practice return” or “Practice volley”.
6. Challenge a friend (if you have someone to play with): share the code and ask them to paste it into Accept challenge.
7. Settings: change the language, the hand, sound and vibration.
8. Anything that looks cut off, freezes, sounds wrong or makes your iPhone hot.

When you are done, tell us how long your session was and whether you would play again.
```

Campos de contacto (los llena Rafael):

| Campo de TestFlight | Valor |
|---|---|
| Correo para comentarios | `[CORREO DE CONTACTO DE RAFAEL]` |
| URL de marketing | vacía (opcional) |
| URL de la política de privacidad | https://rafaallendes-boop.github.io/squash-clash/#privacidad |
| Contacto de la revisión de la beta (nombre, correo, teléfono) | `[DATOS DE CONTACTO DE RAFAEL]` |
| Cuenta de inicio de sesión para la revisión | No hace falta: la app no tiene cuentas. |

Notas para la revisión de la beta (se pueden usar las de §5.1):

<!-- campo:testflight.revision max:4000 -->
```text
Beta de Squash Titans. No hace falta cuenta ni inicio de sesión, y el juego funciona sin conexión. En una instalación nueva, «Jugar» abre primero un tutorial corto (con «Saltar» se cierra) y el partido empieza al terminar; «Prepara el partido» deja elegir jugador, dificultad y cancha. Más notas de revisión en §5.1.
```

### 9.2 Respuestas propuestas de privacidad (App Privacy)

Se responden en App Store Connect sobre la build que se suba, y las responde Rafael. La propuesta, **revisada contra el código de `main` `52e64df3` el 14 dic** (no supuesta):

| Pregunta | Respuesta propuesta | Qué dice el código |
|---|---|---|
| ¿Recopilan datos de esta app? | **No** («Datos no recopilados»), sin seguimiento | `PrivacyInfo.xcprivacy`: `NSPrivacyTracking` falso, `NSPrivacyTrackingDomains` y `NSPrivacyCollectedDataTypes` vacíos; solo declara `UserDefaults` CA92.1 (PlayerPrefs). `StorePrepTests.ShippedCode_HasNoNetworkOrAnalyticsApis` fija que no hay `UnityWebRequest`, `HttpClient`, analítica ni SDK de terceros. |
| ¿Usan los datos para seguimiento? | No | Sin SDK de anuncios ni de analítica; Ads, Analytics y Purchasing apagados en `UnityConnectSettings`. |
| ¿Anuncios o compras dentro de la app? | No | Sin StoreKit de compras. `StoreKit.framework` se enlaza solo para pedir la reseña (`SKStoreReviewController`, #202). |
| ¿Hay inicio de sesión o cuenta? | No | El juego no tiene cuentas. Game Center (#193) no está en `main`. |
| ¿Qué guarda la app en el iPhone? | Ajustes, nivel, mano, récords, avances y avisos vistos (PlayerPrefs); en Documents, `presets/` y `metrics/` (registro de juego con build, hashes y eventos, más `install-id.txt` con un GUID aleatorio) | Se quedan en el iPhone: la app no los transmite. iOS puede incluirlos en los respaldos del iPhone. |
| ¿El reto envía algo? | No por su cuenta | `ChallengeShare` y `SquashChallengeShare.mm` abren la hoja de compartir de iOS con un texto; lo envía la persona, en la app que elija. Sin la hoja, el texto se copia al portapapeles. |
| Cifrado | Solo el del sistema | `ITSAppUsesNonExemptEncryption = false`. |

Lo que TestFlight y Apple recogen por su cuenta (correo del probador, comentarios y capturas enviados desde TestFlight, informes de fallos) no lo recoge la app: es del servicio de Apple y no cambia la respuesta de la app. Recomendado antes de responder: la comprobación con el «Informe de privacidad de apps» de §3. La respuesta deja de valer si se agrega analítica, anuncios, compras, cuentas, un servidor o un SDK de terceros.

### 9.3 Documents y archivo de App Store 1.0

`IosReleaseSettings.UpdatePlist` fija `UIFileSharingEnabled` y `LSSupportsOpeningDocumentsInPlace` en `false` solo si coinciden `SC_RELEASE_ARCHIVE=1`, que exporta `scripts/release-ios.sh`, y `SC_APP_STORE_RELEASE=1`, que indica el archivo de App Store. Las builds habituales de TestFlight y las exportaciones de instalación dev/prod llevan ambas claves en `true`. [Registro del PO del 16 dic](../reviews/2026-11-18-po-approvals.md#16-dic-2026--cierre-de-app-store-10-sp-82).

Unity fija `CFBundleVersion` con `git rev-list --count HEAD`. Si ya se subió a TestFlight una build 1.0 del mismo `HEAD`, App Store Connect rechazará otro archivo `1.0 (N)` con ese número. Para App Store, usar un `HEAD` que nunca se haya subido y comprobar que su número esté libre en la versión 1.0. La build subida llega automáticamente al grupo interno «Equipo» de TestFlight, donde sirve para la prueba final con Documents cerrado. Después se selecciona esa misma build para enviarla a revisión. [Subida de builds](https://developer.apple.com/help/app-store-connect/manage-builds/upload-builds/), [distribución interna](https://developer.apple.com/help/app-store-connect/test-a-beta-version/add-internal-testers/) y [selección para revisión](https://developer.apple.com/help/app-store-connect/manage-builds/choose-a-build-to-submit/).

Desde la raíz del repositorio, seguir el flujo de AGENTS §8 con la cuenta de Apple de Rafael iniciada en Xcode y la pantalla del Mac desbloqueada. Este flujo usa la sesión de Xcode sin clave de API.

1. **Generar el archivo firmado con el lock de Unity.** Pasar `SC_APP_STORE_RELEASE=1` solo en línea, delante del comando. Si queda en `scripts/release.env`, el script la carga en las siguientes ejecuciones y cierra Documents también en los archivos habituales de TestFlight, sin aviso.

   ```sh
   SC_APP_STORE_RELEASE=1 scripts/release-ios.sh --export
   ```

   Confirmar que el archivado terminó sin error en esta ejecución. Su log, `Logs/release-ios-archive.log`, debe mostrar `** ARCHIVE SUCCEEDED **`. Si `xcodebuild archive` falla, el script sale con código 1 y puede quedar un `.xcarchive` anterior. Si el script falla solo al exportar, se puede seguir con las comprobaciones del archivo recién generado.

   Comparar el `CFBundleVersion` del `Info.plist` de la app archivada con `git rev-list --count HEAD`. Ambos comandos deben dar el mismo número para continuar.

   ```sh
   plutil -extract CFBundleVersion raw Builds/Release/SquashClash.xcarchive/Products/Applications/*.app/Info.plist
   git rev-list --count HEAD
   ```

   Verificar siempre las dos claves de Documents en ese mismo `Info.plist`, aunque la exportación del script haya terminado correctamente. Ambas consultas deben dar `false` antes de pasar al paso 2. `scripts/verify-ios-export.py` solo comprueba las exportaciones de Unity dev/prod.

   ```sh
   plutil -extract UIFileSharingEnabled raw Builds/Release/SquashClash.xcarchive/Products/Applications/*.app/Info.plist
   plutil -extract LSSupportsOpeningDocumentsInPlace raw Builds/Release/SquashClash.xcarchive/Products/Applications/*.app/Info.plist
   ```

2. **Exportar y subir el archivo con Xcode.** El script escribe `Builds/Release/ExportOptions.plist` con `destination=export` después de archivar y antes de intentar su propia exportación. Si falta `Builds/Release/ExportOptions-upload.plist`, crearlo a partir del generado en el paso 1.

   ```sh
   cp Builds/Release/ExportOptions.plist Builds/Release/ExportOptions-upload.plist && plutil -replace destination -string upload Builds/Release/ExportOptions-upload.plist
   ```

   Tanto si se acaba de crear como si ya existía, comprobar sus opciones antes de subir.

   ```sh
   plutil -p Builds/Release/ExportOptions-upload.plist
   ```

   Debe mostrar `method=app-store-connect`, `teamID` igual al equipo de firma (`RELEASE_TEAM_ID` de `scripts/release.env`), `destination=upload` y `manageAppVersionAndBuildNumber=false`. Con los cuatro valores comprobados, ejecutar la subida. Este paso trabaja sobre el archivo firmado sin pasar por Unity, por lo que la marca de App Store solo se usa en el paso 1.

   ```sh
   xcodebuild -exportArchive -archivePath Builds/Release/SquashClash.xcarchive -exportOptionsPlist Builds/Release/ExportOptions-upload.plist -exportPath Builds/Release/upload -allowProvisioningUpdates
   ```

Nuestras instalaciones dev/prod con firma de desarrollo se respaldan con `xcrun devicectl device copy from --domain-type appDataContainer`. El archivo de TestFlight se instala desde TestFlight y queda fuera de ese flujo de respaldo. La búsqueda en la documentación de Apple del 11 y 14 dic dejó sin verificar si `devicectl` exige `UIFileSharingEnabled` o `get-task-allow`. Solo una guía de terceros (Kobiton) dice que con firma de desarrollo no hace falta.

### 9.4 Versión técnica del menú

En prod (sin `SQUASH_DEV`) el menú de inicio ya no muestra `v<etiqueta de build>`. En DEV sigue donde estaba. La versión se muestra discreta, abajo, en Ajustes (`settings-version`), en prod y en DEV, para poder pedírsela a un probador. Es lo único que se encontró: la cabecera `build-label` está oculta en la vista del jugador.

### 9.5 «Qué probar» de la build 2018 (cargado el 15 dic)

Es el mismo texto de la 1954 con un punto 5 nuevo: «Nuevo en esta build: en Fácil y Medio el rival defiende con globos más profundos y se recupera más atrás cuando le pegas al fondo. ¿Se siente predecible, justo o demasiado difícil?». Solo en español (es-MX).

## Apéndice: método de recuento

Cada texto de §1 y de §9 va en un bloque de código `text` precedido de `<!-- campo:<id> max:<límite> -->`. Para contarlos de nuevo tras editar:

```sh
python3 -I - docs/release/2026-12-11-ficha-lista.md <<'EOF'
import re, sys, unicodedata
doc = open(sys.argv[1], encoding="utf-8").read()
for key, limit, text in re.findall(r"<!-- campo:(\S+) max:(\d+) -->\n```text\n(.*?)```", doc, re.S):
    text = unicodedata.normalize("NFC", text.rstrip("\n"))
    unit = len(text.encode("utf-8")) if "palabras-clave" in key or "keywords" in key else len(text)
    print(f"{key:34} {unit:5} / {limit}  {'OK' if unit <= int(limit) else 'EXCEDE'}")
EOF
```

Las palabras clave se cuentan en bytes UTF-8; el resto, en caracteres.
