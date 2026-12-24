# Game Center: logros y tablas — IDs para App Store Connect

22 dic 2026 · Rama `claude/project-thread-2gjkwy` sobre `main` `1332184a`. Reemplaza a [#193](https://github.com/rafaallendes-boop/squash-clash/pull/193) ([doc del 11 dic](https://github.com/rafaallendes-boop/squash-clash/blob/feat/game-center/docs/release/2026-12-11-game-center.md)).

**Estado.** Pedido de Rafael en el canal de producto, 22 dic: «Por ejemplo también ya podríamos agregar game center». Lo implementó Claude (Opus), así que la revisión de Claude no es independiente; falta la revisión cruzada de Codex. Al escribirla, nada se había compilado en Unity ni en Xcode; **desde el 23 dic sí, ver el resultado en §8**. El núcleo (reglas, racha diaria, cola de pendientes) pasó 53/53 en un arnés .NET fuera de Unity (RED 32/53 por aserción antes de implementar). Runtime, Editor y los tests de Editor se revisaron a ojo con un subagente, sin errores encontrados. Las decisiones que no venían en el pedido son **DELEGADAS a Claude**.

**No toca** física, solver, `RallyParams` ni sus hashes, `DefaultPreset.json`, SimulationKey, timing, contrato de contacto, reloj ni cansancio. No cambia hashes de §5 ni pide AutoQA (no toca timing, gesto ni contrato).

## 1. Por qué una rama nueva y no #193

#193 partió el 11 dic de una base anterior al Camino de 16 etapas, los formatos de partido y el desafío diario, y sus logros apuntaban al Camino de 8. Se tomó su núcleo, ya revisado por Codex (cola de pendientes, define ligado a la capacidad, limpieza de `gamekit`, guarda `#if`), y se rehicieron las reglas para lo que hay hoy en `main`. #193 queda superada y se puede cerrar sin fusionar.

## 2. Cómo funciona en el juego

- Solo la Social API integrada de Unity (`UnityEngine.SocialPlatforms`), que en iOS es Game Center. Sin plugin, sin paquete nuevo y sin servidor propio.
- **Permiso del jugador (24 dic):** desde el [aviso de Game Center](../superpowers/specs/2026-12-24-aviso-game-center.md) nada inicia sesión ni se envía sin un sí del jugador. Lo que sigue vale solo para quien lo dio.
- **Inicio de sesión:** una vez por apertura, cuando se abre el menú por primera vez (no encima del tutorial ni del primer partido). Si el iPhone ya tiene Game Center iniciado, es silencioso; si no, iOS puede mostrar su hoja una vez. Si falla o el jugador cancela, el juego sigue igual y no vuelve a preguntar hasta la próxima apertura. Ninguna llamada espera a Game Center (**DELEGADA a Claude**).
- **Solo en el archivo de distribución** (`scripts/release-ios.sh`, que exporta `SC_RELEASE_ARCHIVE=1`), sea TestFlight o App Store. Esa única condición agrega la capacidad, el derecho `com.apple.developer.game-center` en `SquashTitans.entitlements`, `GameKit.framework` débil en UnityFramework y el define `SQUASH_GAMECENTER`. `build-ios.sh`, `install-ios.sh` y `check-release.sh` no lo llevan. Todo uso de `Social` está dentro de `#if UNITY_IOS && !UNITY_EDITOR && SQUASH_GAMECENTER`; un test lo vigila.
- **Cuándo reporta:** en la tarjeta final de un partido que cuenta para récords (desde el menú, sin piloto automático), después de guardar récords y Camino; y al cerrar una tanda completa de «Entrena tu golpe».
- **Sin sesión:** los logros ganados quedan pendientes en el teléfono (`sc.gamecenter.pending`) y salen al iniciar sesión o con el siguiente reporte. Las tablas no necesitan cola: se reportan los mejores guardados tras cada partido.
- **Racha del desafío diario:** nueva, solo en el teléfono (`sc.daily.streak`): días seguidos con al menos un desafío diario ganado. Perder no corta la racha; un día sin victoria sí. Se guarda con o sin Game Center.
- **Botón «Logros»:** en «Tus récords», al lado de «Volver», solo con la sesión iniciada. Abre la pantalla del sistema, que también muestra las tablas. No se agrega nada al menú inicial, así que su diseño en el SE no cambia (**DELEGADA a Claude**).

## 3. Logros (14) — crear en App Store Connect

En App Store Connect › la app › Game Center › Logros: *Logro* nuevo, **ID exacto**, puntos, **Oculto: no**, **Se puede lograr más de una vez: no**. Cada idioma (español e inglés) lleva título, descripción antes, descripción después e imagen (Apple pide 512×512 o 1024×1024 px; confirmar en el formulario). Total **625 puntos** (máx. 100 por logro y 1000 por juego).

Prefijo de todos los IDs: `cl.rafaallendes.squashclash.ach.`

| # | ID | Pts | Título ES | Title EN | Antes (ES) | Después (ES) | Before (EN) | After (EN) |
|---|---|---|---|---|---|---|---|---|
| 1 | `cl.rafaallendes.squashclash.ach.chapter_1` | 40 | Capítulo I: Chile | Chapter I: Chile | Vence al jefe de Chile en Camino a Los Ángeles. | Venciste al jefe de Chile. | Beat the Chile boss in Road to Los Angeles. | You beat the Chile boss. |
| 2 | `cl.rafaallendes.squashclash.ach.chapter_2` | 60 | Capítulo II: Sudamérica | Chapter II: South America | Vence al jefe de Sudamérica en Camino a Los Ángeles. | Venciste al jefe de Sudamérica. | Beat the South America boss in Road to Los Angeles. | You beat the South America boss. |
| 3 | `cl.rafaallendes.squashclash.ach.chapter_3` | 80 | Capítulo III: California | Chapter III: California | Vence al jefe de California en Camino a Los Ángeles. | Venciste al jefe de California. | Beat the California boss in Road to Los Angeles. | You beat the California boss. |
| 4 | `cl.rafaallendes.squashclash.ach.career_champion` | 100 | Campeón en Los Ángeles | Champion in Los Angeles | Gana la Gran final de Camino a Los Ángeles. | ¡Campeón en Los Ángeles! | Win the Grand Final of Road to Los Angeles. | Champion in Los Angeles! |
| 5 | `cl.rafaallendes.squashclash.ach.first_win` | 10 | Primera victoria | First Win | Gana tu primer partido. | Ganaste tu primer partido. | Win your first match. | You won your first match. |
| 6 | `cl.rafaallendes.squashclash.ach.win_hard` | 50 | Victoria en Difícil | Hard Win | Gana un partido en dificultad Difícil. | Ganaste en dificultad Difícil. | Win a match on Hard. | You won on Hard. |
| 7 | `cl.rafaallendes.squashclash.ach.win_best_of_three` | 30 | Al mejor de tres | Best of Three | Gana un partido al mejor de tres games. | Ganaste al mejor de tres. | Win a best-of-three match. | You won a best-of-three match. |
| 8 | `cl.rafaallendes.squashclash.ach.shutout` | 50 | Partido en blanco | Shutout | Gana un partido sin ceder un punto. | Ganaste sin ceder un punto. | Win a match without losing a point. | You won without losing a point. |
| 9 | `cl.rafaallendes.squashclash.ach.long_rally_point` | 20 | Rally de aplausos | Applause Rally | Gana un punto de 12 golpes o más. | Ganaste un punto de 12 golpes o más. | Win a point of 12 shots or more. | You won a point of 12 shots or more. |
| 10 | `cl.rafaallendes.squashclash.ach.win_streak_5` | 40 | Racha de cinco | Five in a Row | Gana 5 partidos seguidos. | Ganaste 5 partidos seguidos. | Win 5 matches in a row. | You won 5 matches in a row. |
| 11 | `cl.rafaallendes.squashclash.ach.daily_win` | 20 | Desafío del día | Daily Win | Gana un desafío diario. | Ganaste un desafío diario. | Win a daily challenge. | You won a daily challenge. |
| 12 | `cl.rafaallendes.squashclash.ach.daily_streak_3` | 25 | Tres días seguidos | Three Days Straight | Gana el desafío diario 3 días seguidos. | Ganaste el desafío 3 días seguidos. | Win the daily challenge 3 days in a row. | You won it 3 days in a row. |
| 13 | `cl.rafaallendes.squashclash.ach.daily_streak_7` | 70 | Semana perfecta | Perfect Week | Gana el desafío diario 7 días seguidos. | Ganaste el desafío 7 días seguidos. | Win the daily challenge 7 days in a row. | You won it 7 days in a row. |
| 14 | `cl.rafaallendes.squashclash.ach.drill_perfect_10` | 30 | Diez perfectos | Ten Perfects | Logra 10 «Perfecto» en una tanda de «Entrena tu golpe». | Lograste 10 «Perfecto» en una tanda. | Get 10 Perfects in one Train your shot run. | You got 10 Perfects in one run. |

Insignias: [`docs/release/game-center/`](game-center/), 14 PNG de 1024×1024, uno por logro (el nombre es el final del ID). No llevan palabras y el mismo archivo se cargó en español (`es-MX`) y en inglés (`en-US`): 28 imágenes en App Store Connect.

Los textos no nombran a los jefes (Cote Errázuriz y Lucho Paredes son provisionales y #273 los está cambiando), así que no hay que editarlos en App Store Connect si cambian.

Reglas exactas (`AchievementRules`, **DELEGADAS a Claude**):

- 1–4: etapas ganadas del Camino guardadas (`sc.career.camino`): 4, 8, 12 y 16. Como las etapas se abren en orden, vencer al jefe de un capítulo (etapas 4, 8, 12 y 16) es lo mismo que terminarlo; por eso hay un logro por capítulo y no dos.
- 5–8 y 11: solo en un partido ganado. 6 es solo Difícil (Medio no tiene logro). 7 vale en cualquier partido al mejor de tres, también la Gran final. 8 cuenta los puntos del rival en todo el partido, todos los games.
- 9: el punto más largo que ganó el jugador en el partido, con el conteo del aplauso (`LongRally.ApplauseShots` = 12, sin el saque). Vale aunque pierda.
- 10: la mejor racha de victorias guardada (`sc.records.bestStreak`), 5 o más.
- 12–13: la mejor racha guardada del desafío diario, 3 y 7 días.
- 14: «Perfecto» de una sola tanda terminada; las cortadas no cuentan. Hoy solo «Drive» tiene 10 bolas o más.

## 4. Tablas de clasificación (3)

En App Store Connect › Game Center › Tablas: **Tabla clásica**, formato **Entero**, orden **de mayor a menor**, envío **mejor puntaje**. El rango protege contra valores imposibles.

| ID | Nombre ES | Name EN | Valor | Rango | Sufijo ES (1 / varios) | Suffix EN (1 / many) |
|---|---|---|---|---|---|---|
| `cl.rafaallendes.squashclash.lb.career_stages` | Camino a Los Ángeles | Road to Los Angeles | Etapas ganadas | 0 a 16 | etapa / etapas | stage / stages |
| `cl.rafaallendes.squashclash.lb.best_win_streak` | Mejor racha | Best Win Streak | Mejor racha de victorias guardada | 0 a 1000 | victoria / victorias | win / wins |
| `cl.rafaallendes.squashclash.lb.daily_best_streak` | Racha del desafío diario | Daily Challenge Streak | Mejor racha de días con el desafío ganado | 0 a 3650 | día / días | day / days |

Se reportan tras cada partido que cuenta, solo con valor mayor que 0.

**Espacio duro en los sufijos.** Los 12 sufijos se cargaron con un espacio duro (U+00A0) delante, para que se lea «5 etapas» y no «5etapas». La API de App Store Connect borra el espacio normal del inicio. Si se editan, hay que conservarlo: en el Mac se escribe con Opción + Espacio. Falta ver en el iPhone cómo queda.

**Sin «mejor puntaje del desafío».** El desafío diario es un game a 7 sin puntaje propio, así que una tabla de puntaje no tiene qué medir. Una tabla diaria (que se reinicia cada día, por diferencia de puntos contra el rival del día) es una buena idea para la 1.2, pero las tablas recurrentes de Apple se envían con la API nativa de GameKit y no con la Social API de Unity; queda propuesta.

## 5. Xcode, App ID y firma

- **Proyecto de Xcode: no hay que tocar nada a mano.** El postproceso (`IosReleaseSettings.AddGameCenterCapability`) agrega la capacidad *Game Center* al target principal con `ProjectCapabilityManager.AddGameCenter()`, escribe `SquashTitans.entitlements`, enlaza `GameKit.framework` de forma débil y quita `gamekit` de `UIRequiredDeviceCapabilities` (lo agrega Unity y haría a Game Center obligatorio para instalar).
- **App ID `cl.rafaallendes.squashclash`:** Game Center viene habilitado por defecto en los App ID explícitos, y `release-ios.sh` firma con `-allowProvisioningUpdates`, que regenera el perfil con el derecho nuevo. Conviene mirarlo una vez en developer.apple.com › Certificates, IDs & Profiles › Identifiers › el App ID › Capabilities: *Game Center* marcado.
- **Verificado el 23 dic (§8):** la rama iOS de `GameCenterService` compila en Unity y en Xcode, y el archivo firma con la capacidad. Contexto: Ninguna puerta compila esa rama (EditMode, PlayMode, AutoQA y `check-release.sh` no usan `SC_RELEASE_ARCHIVE=1`). Unity 6000.3 marca `Social` como obsoleta con aviso (CS0618, silenciado en ese archivo); si alguna versión la marcara como error (CS0619), fallaría solo el archivo de distribución. Por eso hace falta una `release-ios.sh --export` de prueba, sin subir, antes de usar esta rama en una build.

## 6. Lo que hace Rafael (exclusivo, §7)

1. App Store Connect › Squash Titans (`6847397884`) › Game Center: crear los 14 logros (§3) y las 3 tablas (§4) con los IDs exactos, en español e inglés, con una imagen por logro.
2. En la versión que se envía a revisión (1.0.1 o la que lleve esta rama): sección Game Center activada, con los logros y las tablas agregados.
3. Revisar App Privacy y la política: el juego sigue sin enviar datos a un servidor propio. Los logros y puntajes los recibe Apple a través de Game Center. Confirmar en la guía de App Privacy de Apple si eso cambia la respuesta «Data Not Collected»; la política publicada en `gh-pages` dice que los récords quedan en el teléfono y conviene agregar una línea sobre Game Center opcional.
4. No renombrar un ID una vez publicado: Game Center guarda el progreso por ID.

## 7. Riesgos

- **Toda build de TestFlight que salga de esta rama lleva Game Center.** Si se fusiona antes de crear los logros en App Store Connect, los reportes fallan (quedan pendientes en el teléfono, sin romper nada) y los probadores ven la hoja de Game Center al abrir el menú. Orden sugerido: crear logros y tablas, compilar en el Mac, probar en TestFlight con el sandbox de Game Center, y recién entonces enviar a revisión.
- En el iPhone no se probó: el inicio de sesión, la pantalla de logros, los reportes ni el regreso desde la hoja de Game Center.
- Con la sesión iniciada, «Tus récords» muestra «Volver» y «Logros» a medias, como el pie del Camino. Sin sesión se ve igual que hoy.

## 8. Corridas en el Mac (lista corta)

Estado al 23 dic: la rama tiene `main` `869e0d54` integrado (merge `8d2fcaaa`, sin conflictos). El CI de GitHub (#280) corrió la suite completa de EditMode sobre `4c9b2af1` y dio verde, así que Core, Runtime, Editor y los tests de EditMode **compilan** fuera del iPhone. Lo que nadie ha compilado es la rama iOS de `GameCenterService`.

Con un carril de Unity (§3 de AGENTS):

1. **Filtradas** (pocos minutos):
   ```bash
   scripts/test.sh editmode "SquashClash.Core.Tests.Rally.AchievementRulesTests|SquashClash.Core.Tests.Rally.GameCenterLocalTests|SquashClash.Core.Tests.Rally.DailyStreakTests|SquashClash.Core.Tests.IosReleaseLaneTests|SquashClash.Core.Tests.Localization.LocTests"
   ```
2. **Suite completa una vez por PR**, sobre el head final: `scripts/test.sh editmode`, `scripts/test.sh playmode` y `scripts/check-release.sh`. EditMode ya la cubre el CI; PlayMode solo corre en el Mac.
3. **Exportación de prueba sin subir**, el único modo de compilar la parte de iPhone: `scripts/release-ios.sh --export` (paso 1 de AGENTS §8; con `--export` el archivo queda en `Builds/Release/export` y no se sube). No ejecutar el paso 2 (`xcodebuild -exportArchive … ExportOptions-upload.plist`). Correrla en el worktree de esta rama, que tiene su propio `Builds/`, para no pisar el archivo de la 1.1.0. Comprobar:
   - que el archivo sale sin errores de compilación (en particular, ningún CS0619 por `Social`);
   - que el proyecto exportado tiene `SquashTitans.entitlements` con `com.apple.developer.game-center`;
   - que `Info.plist` no lista `gamekit` en `UIRequiredDeviceCapabilities`;
   - que `GameKit.framework` aparece enlazado como opcional en UnityFramework.

### Resultado en el Mac, 23 dic 2026

| Paso | Head | Resultado |
|---|---|---|
| 1. Filtradas | `be3f4902` | 92 de 92 |
| 2. PlayMode completo | `be3f4902` | 2692 de 2692 |
| 2. `check-release` | `be3f4902` | OK |
| 1. Filtradas, tras el arreglo | `8dd7cd74` | 94 de 94 |
| 2. EditMode completo, tras el arreglo | `898d8d95` | 2410 de 2410 |
| 2. PlayMode completo, tras el arreglo | `898d8d95` | 2692 de 2692 |
| 2. `check-release`, tras el arreglo | `898d8d95` | OK |
| 3. Exportación de prueba, Mac bloqueado | `8dd7cd74` | **Falló al firmar**; el proyecto compila sin firma |
| 3. Exportación de prueba, Mac desbloqueado | `847e561f` | OK: archivo y `.ipa` firmados, 1.0.1 (2439), sin subir |

`898d8d95` y `847e561f` tienen el mismo código que `8dd7cd74`; solo cambian este documento.

**Las cuatro comprobaciones del archivo**, sobre `847e561f`, en el proyecto exportado y en el archivo firmado (antes, sobre `8dd7cd74`, en la app compilada sin firma, con el mismo resultado):

1. Compila sin errores en Unity y en Xcode, sin ningún CS0619.
2. `SquashTitans.entitlements` lleva `com.apple.developer.game-center`, y también la firma del archivo y la del `.ipa` de distribución.
3. `Info.plist` no lista `gamekit` (`arm64` y `metal`).
4. `GameKit.framework` queda opcional en UnityFramework. **La primera vez falló, sobre `be3f4902`:** quedaba obligatorio, porque Unity ya lo enlaza así cuando el juego usa `Social`, y agregarlo de nuevo como opcional no tiene efecto. El arreglo (`8dd7cd74`) lo quita antes de agregarlo. El test `GameCenterExport_LinksGameKitAsOptional` falló antes del arreglo (`0e0b0451`, 21 de 22) y ahora pasa.

**La firma.** El primer intento falló con «No Accounts» y un perfil sin Game Center, con la pantalla del Mac bloqueada (AGENTS §8). A las 14:59, con el Mac desbloqueado, Xcode renovó el perfil y firmó. El `.ipa` quedó con certificado de distribución y pasa `codesign --verify`. No se subió nada a TestFlight ni se tocó App Store Connect.

Probar en el iPhone viene después, con una build de TestFlight para «Equipo» (sandbox de Game Center): inicio de sesión al abrir el menú, «Logros» en «Tus récords», ganar un partido en Fácil (primera victoria) y ver que la hoja de Game Center no tapa nada.

## 9. Cotejo con App Store Connect

Según el canal, los 14 logros, las 3 tablas y las insignias ya están creados en App Store Connect. Desde aquí no se puede leer App Store Connect, así que se cotejó lo que sí está en el repo: los 14 IDs y puntos del §3 son idénticos a `GameCenterIds` y `GameCenterIds.Points` (625 en total), las 3 tablas del §4 son las de `GameCenterIds.Leaderboards`, y las 14 insignias de `docs/release/game-center/` (1024×1024) llevan el nombre de cada ID.

Rafael confirma en App Store Connect, una vez:

- cada ID exacto, letra por letra (un error deja ese logro sin desbloquear para siempre);
- cada logro con «Oculto: no» y «Se puede lograr más de una vez: no»;
- cada tabla como clásica, entero, de mayor a menor y «mejor puntaje»;
- que la sección Game Center de la versión que se envíe tenga los 14 logros y las 3 tablas agregados.

## 10. Unión con la build 1.1.0

`claude/build-1.1.0` (`5e40d99a`, con #286, #287, #288 y #289) ya contiene `main` `869e0d54`. Unirle esta rama da **un solo conflicto**, en `Assets/SquashClash/Tests/PlayMode/ZPrefsBackup.cs`: My Titan agregó sus dos claves a `TextKeys` y Game Center agregó la de la racha diaria en la misma línea. El arreglo es juntar las tres:

```csharp
private static readonly string[] TextKeys={CareerProgress.Key,CourtChoice.Key,ReviewProgressKey,TitanProfile.Key,TitanProfile.BrokenKey,DailyStreakStore.Key};
```

La línea `Keys` se une sola, y el resto (`LocStrings.cs`, `FirstRunFlow.cs`, `RallyHud.cs`) también, sin claves de texto repetidas. En la tarjeta de resultado, `ReportGameCenter` queda después de `ShowTitanReward`, como corresponde. La unión se probó en un árbol aparte y se descartó; no se mezcló nada en esta PR.

## 11. Privacidad

El borrador de la línea para la política y la revisión de App Privacy, con la fuente de Apple, está en [game-center/privacy-draft.md](game-center/privacy-draft.md). Sin publicar.

## 12. Comandos de referencia

Con el candado de Unity (§3 de AGENTS):

```bash
until mkdir /Users/rafaallendes/sc-unity.lock 2>/dev/null; do sleep 20; done
scripts/test.sh editmode "SquashClash.Core.Tests.Rally.AchievementRulesTests|SquashClash.Core.Tests.Rally.GameCenterLocalTests|SquashClash.Core.Tests.Rally.DailyStreakTests|SquashClash.Core.Tests.IosReleaseLaneTests|SquashClash.Core.Tests.Localization.LocTests"
rmdir /Users/rafaallendes/sc-unity.lock
```

Después, las puertas de siempre sobre el head exacto: `scripts/test.sh editmode`, `scripts/test.sh playmode` y `scripts/check-release.sh`. Para la rama iOS: `scripts/release-ios.sh --export` sin subir, y revisar en `Builds/` que el proyecto exportado tenga `SquashTitans.entitlements` con `com.apple.developer.game-center`.
