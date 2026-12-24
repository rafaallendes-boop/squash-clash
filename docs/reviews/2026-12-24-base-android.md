# Base de Android (24 dic 2026)

Rama `claude/android-base-nba3n2`, sobre `3e9b39a` (#294). **No se ha visto en un teléfono Android.** No cambia lo que hace el iPhone y no toca RallyParams, física, reloj ni umbrales.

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
| Emulador de Android 14 (`95086bc`, corrida 51673162290) | El juego abre, dibuja el menú y no lanza excepciones. **Las letras salen como bloques** (abajo) |

El flujo es `.github/workflows/android-build.yml`: corre con cada push a `claude/android-*` que toque el juego, y no guarda ni publica el APK.

### Defecto abierto: letras como bloques en el emulador

En el menú se ve todo menos el texto: cada letra es un rectángulo semitransparente. Es igual al abrir y a los 90 s. Una sonda temporal, ya retirada, midió que los cuatro atlas de letras están bien en la GPU (alfa de 0 a 255), así que la interfaz lee otra textura. El emulador dibuja por software con OpenGL ES 3.0 (SwiftShader 4.0.0.1) y no dejó forzar Vulkan, que es lo que usan los teléfonos nuevos. **No se sabe si pasa en un teléfono real: es lo primero que hay que mirar.** No se corrigió ni se dio por causa del emulador.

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
5. Instalarlo en un Android con `adb install -r Builds/Android-prod/SquashTitans.apk` y mirar primero las letras del menú y después los puntos 1 a 6 de arriba.
