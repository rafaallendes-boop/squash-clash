# Base de Android (24 dic 2026)

Rama `claude/android-base-nba3n2`, sobre `3e9b39a` (#294). **No se ha visto en un teléfono Android**; en emulador se juega un partido completo (26 dic). No cambia lo que hace el iPhone y no toca RallyParams, física, reloj ni umbrales.

Implementó Claude (Opus; AGENTS §2 pide Sonnet para el código y esta sesión no lo ofrece). La revisión propia **no es independiente**: falta la cruzada.

## Qué dependía del iPhone

| Parte | Antes, en Android | Ahora |
|---|---|---|
| Catálogo de jugadores (`MatchPlayerMobility`) | Se leía con `File` desde StreamingAssets, que en Android va dentro del APK: excepción al abrir el menú | Lo lee `SquashDevice.readAsset` |
| Video del mejor punto (`ClipPlatform`) | Importaba símbolos `__Internal` que solo existen en iOS: el enlace de IL2CPP falla | Fuera del build de Android; el botón no aparece |
| Vibración (`Haptics`) | Nada | `EFFECT_HEAVY_CLICK` / `EFFECT_TICK` (Android 10+), pulso corto en los anteriores |
| Compartir reto y resultado (`ChallengeShare`) | Reto: copiaba el texto. Resultado: aviso de «no disponible» | Hoja de Android, con la misma tarjeta de 1080×720 |
| Temperatura (`ThermalMonitor`) | `unknown` | Estado de Android 10+, leído una vez por segundo |
| Textos | Decían «iPhone» y «Safari» | «teléfono» y «el navegador» (`DeviceWords`) |
| Reseña (`ReviewPrompt`) | Nada | Igual: apagada |
| Game Center (`GameCenterService`) | Nada | Igual: apagado; ni tarjeta ni interruptor |
| Bordes del sistema (`TouchInputAdapter`) | Nada | Igual: por ver en teléfono |
| Código de editor con `UnityEditor.iOS.Xcode` | No compila sin el módulo de iOS | Fuera (`#if !UNITY_ANDROID`) cuando el editor está en Android |

La pieza nativa es una sola clase Java, en `Assets/Plugins/Android/SquashDevice.androidlib`. Pide un permiso, `VIBRATE`, que Android concede sin preguntar.

## Ajustes

- Identificador `cl.rafaallendes.squashclash` (en Google Play no se puede cambiar después de publicar), IL2CPP, ARM64, API objetivo 36 fija, mínima 25 (Android 7.1).
- Icono adaptable generado desde el actual con `scripts/art/make_android_icon.py`.
- `AndroidBuild.BuildProd` / `BuildDev` arman un APK con la llave de depuración de Unity; con `ANDROID_APP_BUNDLE=1`, el `.aab` que pide Google Play. La llave de la tienda no existe todavía y nunca va en el repo.

## Pruebas

Todas en GitHub; en el Mac no se corrió nada.

| Qué | Resultado |
|---|---|
| RED de `AndroidBaseTests` antes de implementar (`94949fa`, corrida 51662689342) | 6: 5 fallan por aserción, 1 pasa (cuida lo que ya estaba bien en iPhone) |
| EditMode completo (`b131007`, corrida 51663856148) | 2.595: falla 1, `Texts_NameTheDeviceInOnePlace`. Era de la prueba, que confundía la clave `store.openingInSafari` con un texto. Se corrigió la prueba |
| EditMode completo (`b295e87`, corrida 51666918162) | 2.595: 2.592 pasan, 0 fallan, 1 falla de entorno conocida, 2 omitidas |
| APK prod para Android (`65bbfa1`, corrida 51662999733) | Compila. 36 MB, ARM64, API 36, alineado a 16 KB, con icono y licencias |
| Emulador de Android 14 (`95086bc`, corrida 51673162290) | El juego abre, dibuja el menú y no lanza excepciones. Las letras salen como bloques (causa abajo) |
| El mismo APK en 4 emuladores (`032eff8`, corrida 51853802655) | Letras perfectas en Android 11 con Vulkan y en Android 14 con OpenGL ES 3.1. Bloques en Android 14 y 15 con OpenGL ES 3.0 por software |
| Menú y partido completo a 7 con toques (`0f04f28`, corrida 51885807122) | Pasa en Android 11 con Vulkan y en Android 14 con OpenGL ES 3.1: abre, tutorial, preparación, jugador, partido y tarjeta final, sin cierres ni excepciones |
| Head sin las piezas temporales (`8514d78`, corrida 51892870481) | **Falla** antes de compilar: Gradle no pudo bajar `com.android.application` 9.1.1 de los repositorios de Google y Maven. Juego, ajustes, scripts y flujo son idénticos a `0f04f28`, que pasó. No se repitió (AGENTS §2: hace falta autorización) |

El flujo es `.github/workflows/android-build.yml`: corre con cada push a `claude/android-*` que toque el juego, y no guarda ni publica el APK.

### Letras como bloques: es el OpenGL ES 3.0 por software del emulador

El 25 dic se abrió el mismo APK, con una sonda temporal ya retirada, en varios emuladores:

| Emulador | Con qué dibuja Unity | Letras |
|---|---|---|
| Android 14 y 15, `swiftshader_indirect` | OpenGL ES 3.0 (SwiftShader 4.0.0.1) | Bloques |
| Android 14, `swangle_indirect` | OpenGL ES 3.1 (ANGLE) | Bien |
| Android 11, `swiftshader_indirect` | Vulkan 1.1 (SwiftShader) | Bien |
| Android 14, APK solo Vulkan | No abre: ese emulador no ofrece Vulkan | Sin dato |

- En los dos que fallan, UI Toolkit no muestra **ninguna** textura: ni la fuente por defecto de Unity, ni una fuente creada al momento, ni un tablero de cuadros de prueba. En la misma pantalla, el otro sistema de dibujo de Unity (IMGUI) muestra bien ese tablero y el atlas de Rubik.
- Por eso no son las fuentes, el atlas ni las hojas de estilo del juego. Falla la combinación de UI Toolkit (6000.3.27f1) con ese OpenGL ES 3.0. No se separó cuál de los dos tiene el error, y no se cambió nada en el juego.
- **Sin probar:** un teléfono que llegue solo a OpenGL ES 3.0. Si alguno muestra bloques, la salida simple es pedir OpenGL ES 3.1 en la tienda (`openGLRequireES31`), que deja fuera a esos equipos. Es una decisión de producto.

### Partido completo, y el rival que no devuelve

`scripts/ci/android-match.py` juega con toques de Android desde el menú hasta la tarjeta final; lee la pantalla para saber qué botón tocar y en la cancha pega sin mirar la pelota. Prueba el recorrido, **no el juego**: los puntos duran 0 o 1 golpe.

En esos partidos el rival casi nunca devolvió el saque del jugador: el juego anotó `SystemFault` en 3 de 4 y en 2 de 3 recepciones (corrida 51888523678). La causa, leída en el código:

1. El emulador va a unos 4 cuadros por segundo. Un cuadro de más de ~0,1 s supera los 8 pasos que `SimClock` permite y bota el resto.
2. `ClockMap` deja ese tramo sin hora (a propósito: `ClockMapTests.DroppedSteps_MarkInvalid_DoNotFabricateTime`), y `RecordHistorical` guarda esos pasos con hora 0.
3. `TryHistorical` los da por vencidos (más de 250 ms). Si el golpe del rival no cae justo en el último paso del cuadro, `RallyDirector.TickRival` no encuentra la pelota y registra la falla.

No es de Android: es código común. En un teléfono pasaría solo si el juego se pega más de ~0,1 s justo en el golpe del rival, que perdería el punto. No está demostrado con una prueba propia ni visto en un iPhone. **No se corrigió:** es zona protegida (reloj, AGENTS §4) y este encargo no la toca. Conviene mirar cuántos cuadros así hay en teléfonos Android de gama media.

Una corrida con 60 actualizaciones por segundo y un dibujo cada 120 (51889611803) no sirvió para descartarlo: las actualizaciones llegaron en ráfagas y también se botaron pasos.

### Código de procesador

Antes, con el APK solo ARM64, el emulador traducía el código: dos veces arrancó y una se cayó con SIGILL al cargar (`8dbdbac`). Con código de su propio procesador no volvió a pasar. Por eso el flujo usa `AndroidBuild.BuildEmulator`, que suma x86_64; el APK de teléfono sigue solo en ARM64.

## Apagado o pendiente en Android

1. **Botón y gesto «atrás»:** no hacen nada. Falta decidir qué hace en cada pantalla y programarlo.
2. **Gesto «atrás» desde los bordes** contra el arrastre de apuntar: ver en teléfono y, si choca, reservar los bordes.
3. **Hora de los toques y retraso del sonido:** el juego vive del momento justo y cada teléfono es distinto. Es el riesgo principal y solo se mide en teléfonos reales.
4. Al volver de la hoja de compartir sale «Toca para continuar», porque en Android compartir es otra pantalla.
5. Video del mejor punto, reseña dentro del juego y logros (Google Play Games): sin programar.
6. Rendimiento en teléfonos de gama media: sin medir.
7. Unity agrega el permiso de internet y el juego no usa la red: quitarlo antes de la tienda, para que la ficha de datos sea simple.
8. Firma de la tienda y formulario de datos de Google Play: sin hacer.

## Lo que falta en el Mac

Nada de esto se encargó.

1. Instalar «Android Build Support» (con SDK, NDK y OpenJDK) para 6000.3.27f1 en Unity Hub. **Lo decide Rafael**: ocupa varios GB.
2. PlayMode completo sobre el head final: aquí solo corrió EditMode.
3. `scripts/check-release.sh`, para confirmar que la exportación de iOS sigue igual tras mover la escritura de `BuildInfo.json` a `BuildScript.WriteBuildInfo`.
4. APK local, sin `scripts/test.sh`: `"$UNITY" -batchmode -quit -buildTarget Android -projectPath "$ROOT" -executeMethod SquashClash.EditorTools.AndroidBuild.BuildProd -logFile Logs/android.log`. Conviene en un worktree propio: cambiar de plataforma reimporta `Library/`.
5. Instalarlo en un Android con `adb install -r Builds/Android-prod/SquashTitans.apk` y mirar los puntos 1 a 6 de arriba; las letras del menú, sobre todo si es un teléfono antiguo.
