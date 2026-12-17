# Game Center: logros y tablas — IDs para App Store Connect

11 dic 2026 · Rama `feat/game-center` sobre `feat/ingles`, [#193](https://github.com/rafaallendes-boop/squash-clash/pull/193).

**Estado:** encargo del product lead. Las decisiones que no venían en el encargo quedan marcadas **DELEGADA a Claude** (§2 de AGENTS). Implementó Claude (subagente), así que su revisión no es independiente; falta la revisión cruzada de Codex y las puertas en el Mac del PO (EditMode, PlayMode, check-release). El Runtime y el Editor no se compilaron fuera de Unity. No toca física, solver, timing, contrato de contacto, reloj, `RallyParams`, `DefaultPreset.json` ni SimulationKey, así que no corre AutoQA ni cambia hashes de §5.

**Lo que hace el PO (exclusivo, §7):** crear en App Store Connect los 10 logros y las 2 tablas de abajo con estos IDs exactos, activar Game Center en la app y, con el programa pagado, exportar con `scripts/release-ios.sh`. Nada de esto se ha creado ni enviado.

## 1. Cómo funciona en el juego

- Solo la Social API integrada de Unity (`UnityEngine.SocialPlatforms`), que en iOS es Game Center. Sin plugin ni paquete nuevo.
- `GameCenterService` (Runtime/App) inicia sesión una sola vez, en silencio, al abrir la app. Si falla o el jugador cancela, el juego sigue igual y no vuelve a preguntar en esa sesión.
- No hace nada en el Editor, en modo batch (tests y AutoQA) ni en una build que no sea el archivo de distribución (`scripts/release-ios.sh`, que exporta `SC_RELEASE_ARCHIVE=1`), sea dev o prod. Esa única condición (`IosReleaseSettings.IsDistributionExport`) agrega a la vez la capacidad y el define `SQUASH_GAMECENTER`, y todo uso de `Social` está dentro del `#if` de ese define (§7, 15 dic).
- Las reglas son C# puro en el núcleo: `AchievementRules` y `GameCenterIds` (Core/Rally/AchievementRules.cs), con 17 casos de test EditMode, 19 tras la revisión (más uno en `LocTests` para el texto del botón). Los IDs están solo ahí.
- Se reporta en dos lugares: la tarjeta final de un partido que cuenta para récords (desde el menú, sin piloto automático), justo después de guardar récords y «Camino a Los Ángeles»; y el cierre de una tanda completa de «Entrena tu golpe».
- Las reglas que leen récords guardados (racha de victorias, etapas de «Camino a Los Ángeles») se reportan otra vez tras cada partido. Así, un partido jugado sin sesión de Game Center se recupera en el siguiente; Game Center ignora un logro ya completo y guarda el mejor puntaje (**DELEGADA a Claude**). En una misma sesión, un logro aceptado no se reenvía.
- Menú principal: «Logros» / «Achievements», una placa del ancho de «Jugar» bajo «Dificultad». Solo aparece con la sesión de Game Center iniciada; abre la pantalla de logros del sistema (**DELEGADA a Claude**). No hay botón para las tablas: se ven desde la app Juegos o Game Center de Apple.

## 2. Logros (10)

En App Store Connect: *Logro* nuevo, ID exacto, puntos, **Oculto: no**, **Se puede lograr más de una vez: no**. Cada idioma lleva título, descripción antes de lograrlo, descripción después de lograrlo e imagen (verificar en App Store Connect el tamaño que pide al subirla). Total: **395 puntos** (Apple permite hasta 100 por logro y 1000 por app).

Prefijo común de los IDs: `cl.rafaallendes.squashclash.ach.`

| # | ID | Puntos | Título ES | Title EN | Antes (ES) | Después (ES) | Before (EN) | After (EN) |
|---|---|---|---|---|---|---|---|---|
| 1 | `cl.rafaallendes.squashclash.ach.first_win` | 10 | Primera victoria | First Win | Gana tu primer partido. | Ganaste tu primer partido. | Win your first match. | You won your first match. |
| 2 | `cl.rafaallendes.squashclash.ach.win_medium` | 25 | Victoria en Media | Medium Win | Gana un partido en dificultad Media. | Ganaste en dificultad Media. | Win a match on Medium. | You won on Medium. |
| 3 | `cl.rafaallendes.squashclash.ach.win_hard` | 50 | Victoria en Difícil | Hard Win | Gana un partido en dificultad Difícil. | Ganaste en dificultad Difícil. | Win a match on Hard. | You won on Hard. |
| 4 | `cl.rafaallendes.squashclash.ach.long_rally_point` | 20 | Rally de aplausos | Applause Rally | Gana un punto de 12 golpes o más. | Ganaste un punto de 12 golpes o más. | Win a point of 12 shots or more. | You won a point of 12 shots or more. |
| 5 | `cl.rafaallendes.squashclash.ach.shutout` | 50 | Partido en blanco | Shutout | Gana un partido sin ceder un punto. | Ganaste sin ceder un punto. | Win a match without losing a point. | You won without losing a point. |
| 6 | `cl.rafaallendes.squashclash.ach.win_streak_5` | 40 | Racha de cinco | Five in a Row | Gana 5 partidos seguidos. | Ganaste 5 partidos seguidos. | Win 5 matches in a row. | You won 5 matches in a row. |
| 7 | `cl.rafaallendes.squashclash.ach.point_streak_5` | 20 | Cinco puntos seguidos | Five-Point Run | Gana 5 puntos seguidos en un partido. | Ganaste 5 puntos seguidos. | Win 5 points in a row in a match. | You won 5 points in a row. |
| 8 | `cl.rafaallendes.squashclash.ach.drill_perfect_10` | 30 | Diez perfectos | Ten Perfects | Logra 10 «Perfecto» en una tanda de «Entrena tu golpe». | Lograste 10 «Perfecto» en una tanda. | Get 10 Perfects in one Train your shot run. | You got 10 Perfects in one run. |
| 9 | `cl.rafaallendes.squashclash.ach.career_stage_4` | 50 | Regional Metropolitano | Metropolitan Regional | Gana la etapa 4 de «Camino a Los Ángeles». | Ganaste el Regional Metropolitano. | Win stage 4 of Road to Los Angeles. | You won the Metropolitan Regional. |
| 10 | `cl.rafaallendes.squashclash.ach.career_champion` | 100 | Campeón en Los Ángeles | Champion in Los Angeles | Gana la final de «Camino a Los Ángeles». | ¡Campeón en Los Ángeles! | Win the final of Road to Los Angeles. | Champion in Los Angeles! |

Reglas exactas (`AchievementRules`, todas **DELEGADAS a Claude** salvo las que nombra el encargo):

- 1–3 y 5: solo en un partido ganado. El 3 no desbloquea el 2.
- 4: el punto más largo que ganó el jugador en el partido, con el mismo conteo que el aplauso (`LongRally.ApplauseShots` = 12 golpes legales, sin el saque). Vale aunque pierda el partido.
- 5: el encargo decía «11–0», pero hoy los partidos son a 7 (`RallyParams.MatchTarget`). La regla es «ganar con el rival en 0», que hoy es 7–0 y sigue valiendo si el objetivo cambia. Por eso los textos no nombran el marcador.
- 6: la mejor racha de victorias guardada (`sc.records.bestStreak`), 5 o más.
- 7: la mejor racha de puntos del partido (`PointStreak.Best`), 5 o más. Se eligió 5 y no 7 porque con partidos a 7 una racha de 7 casi siempre es también el partido en blanco.
- 8: «Perfecto» de una sola tanda terminada; las tandas cortadas no cuentan. Hoy solo «Drive» tiene 10 bolas o más (12); «Volea» y «Recepción» tienen 8.
- 9 y 10: etapas ganadas de «Camino a Los Ángeles» guardadas (`sc.career.camino`): 4 o más, y las 8.

## 3. Tablas de clasificación (2)

En App Store Connect: *Tabla clásica*, formato **Entero**, orden **de mayor a menor**, envío **mejor puntaje**. Rango sugerido como protección contra valores imposibles.

| ID | Nombre ES | Name EN | Valor | Rango | Sufijo ES (1 / varios) | Suffix EN (1 / many) |
|---|---|---|---|---|---|---|
| `cl.rafaallendes.squashclash.lb.career_stages` | Camino a Los Ángeles | Road to Los Angeles | Etapas ganadas (0–8) | 0 a 8 | etapa / etapas | stage / stages |
| `cl.rafaallendes.squashclash.lb.best_win_streak` | Mejor racha | Best Win Streak | Mejor racha de victorias guardada | 0 a 1000 | victoria / victorias | win / wins |

Se reporta tras cada partido que cuenta, solo si el valor es mayor que 0.

## 4. Xcode y firma

- Game Center necesita la capacidad *Game Center* (derecho `com.apple.developer.game-center`) en el proyecto exportado. Ya había un hook de postproceso (`IosReleaseSettings.AfterBuild`), así que se agregó ahí con `ProjectCapabilityManager.AddGameCenter()`, que escribe `SquashClash.entitlements` en la exportación.
- Solo se agrega en el archivo de distribución: `IosReleaseSettings.GameCenterExport` es `IsDistributionExport()`, es decir `SC_RELEASE_ARCHIVE=1`, que `scripts/release-ios.sh` ya exporta en `main`; `scripts/build-ios.sh` no (**DELEGADA a Claude**; desde el 15 dic, sin tocar scripts: antes era `SQUASH_GAMECENTER=1`). Motivo: las builds dev se firman con el equipo personal gratuito, y no está verificado que ese equipo pueda firmar Game Center. Si no pudiera, la capacidad rompería la firma de cada instalación semanal. Con el equipo pagado `PYXNMVF47Z` (bundle `cl.rafaallendes.squashclash`, app `6847397884`) el archivo de TestFlight sí la lleva. Sin la variable, una build de `build-ios.sh` no lleva la capacidad ni el código de Game Center: no inicia sesión y el juego sigue igual.
- No verificado: que la exportación con la capacidad firme y archive en el Mac, y la ruta del archivo de derechos. Se comprueba con la primera `release-ios.sh --export`, que es del PO (§7).

## 5. Pasos del PO en App Store Connect

1. Con el programa pagado, crear la app con el bundle `cl.rafaallendes.squashclash` si aún no existe.
2. En la sección Game Center de la app, crear los 10 logros (§2) y las 2 tablas (§3) con los IDs exactos, en español y en inglés, con una imagen por logro.
3. En la versión que se envía a revisión, activar Game Center y agregar los logros y las tablas.
4. Revisar la ficha ([2026-11-21-app-store-ficha.md](2026-11-21-app-store-ficha.md)): dice «Sin cuentas … sin conexión». Con Game Center opcional conviene precisar que el juego funciona sin cuenta ni conexión y que Game Center es opcional.
5. No renombrar un ID una vez publicado: Game Center guarda el progreso por ID.

## 6. Riesgos y lo no verificado

- Unity 6000.3 marca `Social` como obsoleta («será retirada en una versión futura»), aunque sigue incluida. El aviso CS0618 se silencia solo en `GameCenterService.cs`. Si una versión futura la quita, hará falta otro camino (por ejemplo, el plugin oficial de Apple), lo que hoy está fuera del encargo. Fuente: referencia de `Social` de Unity 6000.3.
- No se probó en un iPhone: el inicio de sesión, la pantalla de logros, los reportes ni el regreso desde la hoja de Game Center. La hoja de inicio de sesión puede quitarle el foco a la app al abrirla; el menú ya pausa el juego, pero hay que mirarlo.
- PlayMode: el botón «Logros» nunca se muestra en el Editor, así que los tests de diseño del menú no lo cubren. En el iPhone, con sesión iniciada, el menú crece una placa (48 px más el margen de 10). En el SE de 16:9 hay que confirmar que el menú sigue entrando en la zona segura.

## 7. Cambios tras la revisión cruzada (11 dic)

Sobre el [comentario de Codex en #193](https://github.com/rafaallendes-boop/squash-clash/pull/193#issuecomment-7632598758):

- **Punto 3.** `GameCenterService` se compila solo con el define `SQUASH_GAMECENTER`, y `BuildScript` lo agrega exactamente cuando `IosReleaseSettings` agrega la capacidad (el 11 dic con `SQUASH_GAMECENTER=1`; superado por §8), en dev y en prod. Antes, una build prod de `build-ios.sh` llamaba a `Authenticate` sin el derecho. La condición vive en `GameCenterBuild` (núcleo), con tests.
- **Punto 4.** `AddGameCenter()` también pone `gamekit` en `UIRequiredDeviceCapabilities`, y el método no tiene opción para evitarlo. Como Game Center es opcional, el postproceso lo quita después (`RemoveGameKitRequirement`) y conserva las demás claves. Test nuevo en `IosReleaseLaneTests`: necesita UnityEditor y no se corrió aquí.
- **Punto 5.** Un logro ganado sin sesión, o cuyo envío falla, queda pendiente en `PlayerPrefs` (`sc.gamecenter.pending`) y sale al iniciar sesión o con el siguiente reporte. La lógica del conjunto pendiente está en el núcleo (`PendingAchievements`), con tests; el cableado en Runtime no se compiló aquí. Las tablas no necesitan cola: se reportan los récords guardados tras cada partido.
- **Punto 7.** Tests nuevos: el partido en blanco exige ganar aunque el rival quede en 0, y los 12 IDs escritos literalmente. Pasan desde el principio (era cobertura, no un error).
- Arnés del núcleo fuera de Unity: 547 pases; fallan solo los 4 hashes conocidos del arnés.
- **Sigue pendiente (punto 6, del PO):** la política publicada en `gh-pages` dice que los récords quedan en el dispositivo, pero Game Center envía logros y puntajes a Apple. Antes de distribuir hay que revisar la política, la ficha, App Privacy y el manifiesto.

## 8. Actualización del 15 dic (al día con `main`)

Sobre el encargo de SC-PM del 15 dic (orden de Rafael, 15 dic 17:51 Chile). Implementó Claude Sonnet (`claude-sonnet-5-5`), así que su revisión no es independiente. Las puertas completas las corre SC-PM sobre el head final.

- **Fusión con `main`** (rival de #226 y #231, «Camino a Los Ángeles»). `release-ios.sh` queda idéntico a `origin/main`; ningún script cambió. El menú conserva las decisiones de `main` (dificultad en Prepara el partido y en Ajustes) y suma solo la placa «Logros».
- **Un solo interruptor.** `SQUASH_GAMECENTER=1` dejó de existir como variable: no se tocan scripts, y `release-ios.sh` ya exporta `SC_RELEASE_ARCHIVE=1`. Esa condición agrega la capacidad y el derecho, y define `SQUASH_GAMECENTER` para el código. `build-ios.sh dev|prod` y `check-release.sh` no la fijan, así que no llevan Game Center. Si alguien exporta `SC_RELEASE_ARCHIVE=1` en su terminal antes de `build-ios.sh`, esa build también la llevaría (igual que ya pasa con `UIFileSharingEnabled`).
- **Guarda `#if`.** Toda llamada a `UnityEngine.Social` está dentro de `#if UNITY_IOS && !UNITY_EDITOR && SQUASH_GAMECENTER` (`GameCenterService`); fuera hay solo reemplazos vacíos. Un test lee el código fuente y falla si aparece `Social.` fuera de esa guarda.
- **IDs renombrados** (todavía no registrados en App Store Connect): `ach.lima_stage_4` → `ach.career_stage_4`, `ach.lima_champion` → `ach.career_champion` y `lb.lima_stages` → `lb.career_stages`. Los textos de §2 y §3 siguen el nombre de `main` («Camino a Los Ángeles», «Campeón en Los Ángeles», «Regional Metropolitano»). Decisión **DELEGADA a Claude**, por el encargo de SC-PM.
- **Observaciones de Codex (11 y 12 dic) que siguen abiertas y no son de código:** la política de privacidad y la ficha (ítem 6), crear los logros y las tablas en App Store Connect, habilitar Game Center en la versión, y comprobar en el Mac que `AddGameCenter()` firma y archiva (con `Info.plist` en forma de diccionario fallaría antes de la limpieza de `gamekit`, según Codex) y que la placa «Logros» entra en el SE con sesión iniciada.
