# Chirrido de zapatillas en la recepción estirada

1 dic 2026. RAL-190, ítem 2 del plan del 1 dic. Base `main` `54ffd7e` (merge de #129). Solo audio. Roles, fusión e instalación según AGENTS §2, §7 y §8. Esta spec no cambia reglas, umbrales ni criterios, y no implementa nada.

**Decisiones de SC-Lead, ya tomadas (se citan, no se reabren):**
- El disparador es la **estirada** (holgura 0), no cada frenada, para no inventar un umbral nuevo.
- Suena para **los dos cuerpos**.
- Lleva un interruptor DEV, **encendido por defecto**, modelado en el del vidrio.
- Es un `ScapeSound` nuevo, **generado por código** y documentado en `PROVENANCE.md`, igual que el resto del audio.
- Suena como máximo **una vez por cuerpo y por recepción**.
- El clip dura **150 ms o menos**.

## 1. Contexto y problema

En squash, el chirrido de la zapatilla al estirarse hacia la pelota se reconoce al tiro. En el juego no hay un sonido propio para eso.

**La capa de sonido, `AudioScape`.**
- `ScapeSound` tiene 12 valores (`AudioScape.cs:12`). `Sounds=12`, y los arreglos `ClipNames` y `BaseVolume` van en el mismo orden (`:22`, `:27`, `:31`). Ninguno es un chirrido propio.
- Los clips se cargan de `Resources/Audio/` y se precargan en `Initialize` (`:126`). `ClipsLoaded` exige que estén todos (`:50-58`).
- Pedir un sonido pasa por `Request` (`:142-148`):
  - suma el contador por sonido y `TotalRequests`;
  - guarda `LastSound`, `LastVolume` y `LastPitch`;
  - en batch mode no reproduce nada, así que las pruebas comprueban lo que se pide, no lo que sale por el parlante (`ZAudioScapeTests.cs:15-16`);
  - usa una de 6 voces fijas, por turno (`:22`, `:146`), y no crea fuentes nuevas.
- `Tick` corre en cada `LateUpdate` (`:225`). Con el juego en pausa sale antes de pedir pasos, resoplidos o jingles (`:207`).
- **Ya existe un chirrido corto dentro del paso del rival.** `scape-rival-step.wav` es una «pisada sorda con un chirrido corto de zapatilla»: 50 ms de un barrido de 1,9 a 2,5 kHz a nivel 0,10 (`scripts/audio/make_audioscape.py:89-92`; tabla de `PROVENANCE.md`). Suena una vez por cada 0,9 m que corre el rival (`AudioScape.cs:215-223`), no en la estirada. El humano no tiene pasos. Ver P3 en §8.

**Los interruptores DEV del audio (modelo: el del vidrio).**
- `public static bool GlassSoundOn=true;` (`AudioScape.cs:33-34`): un `static` en `AudioScape`, encendido por defecto y que **no se recuerda** entre lanzamientos. Lo mismo `PerfectOwnOn` (`:35`) y `RivalBreathOn` (`:36-37`).
- El botón vive en `AudioDevSection` (`DevPanel/AudioDevSection.cs:15-17`):
  - nombre `audio-glass-toggle`, texto «Vidrio de fondo propio: sí/no»;
  - `minHeight` 44 y la acción pasa por `DevControlLog.Run`.
- El ensamblado del panel DEV solo compila con `SQUASH_DEV || UNITY_EDITOR` (`SquashClash.DevPanel.asmdef:9-10`). En prod no hay botón y el `static` queda en su valor por defecto.
- No es una clave de `DefaultPreset` (`AudioDevSection.cs:7`).

**El ajuste «Sonido».**
- `AudioScape.SoundOn` se guarda en `PlayerPrefs` con la clave `sc.firstRun.sound` (`AudioScape.cs:23`, `:40-44`). Lo usan «Sonido» del menú y de la pausa (`FirstRunFlow.cs:439`, `:445`).
- Apagado pone `AudioListener.volume=0` y silencia todo el juego (`:43`, `:134`; `ZAudioScapeTests.cs:244`). `Request` **no** lo consulta: un sonido pedido se cuenta igual aunque no se oiga.
- El precedente para «no se pide con Sonido apagado» es el resoplido: `PlayBreath` sale con `!SoundOn` antes de pedir (`AudioScape.cs:95`), y `ZRivalBreathTests.cs:76-77` lo comprueba.

**Dónde se decide la recepción estirada.**
- `ReceptionPlanner.Plan` (`Core/Rally/ReceptionPlanner.cs:43-122`) devuelve un `ReceptionPlan` con `Reachable`, `SlackS` (holgura, en s) y `Reason` (`:9-27`). Hay tres salidas posibles:
  - **`"planned"`** (`:100-107`): el cuerpo llega a tiempo. `SlackS=(TStarStep−arrivalStep)/StepHz` es **≥ 0**, porque el plan se descarta si `arrivalStep>TStarStep` (`:104`). Puede valer 0 justo si el cuerpo llega en el mismo paso que T*.
  - **`"stretched"`** (`:108-121`): no llega a tiempo, corre igual al candidato «menos tarde» y conserva la oportunidad si la pelota pasa a su alcance. Se devuelve con `Reachable=chance=true`, **`SlackS=0`** y `Quality=0`, siempre (`:121`).
  - **`"unreachable"`** (`:121`) o un `None(...)` (`:47-48`): `Reachable=false` y `SlackS=0`.
- **La señal existe y no hace falta un umbral nuevo:** `Reason=="stretched"` es la recepción estirada que el planificador ya produce, y siempre trae holgura 0. Otros documentos ya la usan con ese sentido («Cuando llega estirado (`stretched`, holgura 0)», `2026-11-22-rival-short-ball-design.md:297`). Hoy ningún código de juego la lee por nombre (solo `ReceptionPlanner.cs:121` la escribe); la defensa del rival lee la holgura con su propio umbral (`RivalAi.cs:118`), que no se usa aquí.
- **El único borde:** «holgura 0» no es lo mismo que `"stretched"`. Un plan `"planned"` puede tener `SlackS` igual a 0, y un `"unreachable"` también. Ver P1 en §8.
- **Frecuencia esperable** (observación, no criterio): en la tabla G1 del 17 nov, de 103 recepciones legales del humano, 21 fueron `stretched` (`docs/validation/evidence/2026-11-17-g1-a1-release-margin/tables.tsv`, fila 2).

**Cuándo se calcula el plan de cada cuerpo.** Una vez por recepción:
- humano: `HumanPlan=ReceptionPlanner.Plan(…,++planVersion)` en `LaunchToHuman` (`RallyDirector.cs:306`), que pone `Phase=HumanReception` en la misma llamada (`:335`). Se llama al empezar el rally (`:264`), en el saque del rival (`:277`) y en cada golpe del rival (`:587`);
- rival: `RivalPlan=ReceptionPlanner.Plan(…,++planVersion,…)` en `PlanRival` (`:512`), llamado en el saque del humano (`LaunchToRival`, `:356`) y **en el mismo paso del golpe del humano** (`:470-476`). La volea del rival solo agrega `Volley` con `WithVolley` y conserva `Reason`, `SlackS` y `Contact` (`:519`; `ReceptionPlanner.cs:26`);
- `planVersion` es privado, crece en cada plan de los dos cuerpos y no se reinicia (`RallyDirector.cs:46`). Cada plan lleva su número en `Contact.Version` (`ContactPlanner.cs:24`; `ReceptionPlanner.cs:48`, `:102`, `:119`). `HumanPlan` y `RivalPlan` son públicos y de solo lectura (`RallyDirector.cs:83-84`).

**`PROVENANCE.md`** (`Assets/SquashClash/Runtime/Resources/Audio/PROVENANCE.md`). Cada tanda de clips tiene su sección con:
- quién la generó y cuándo, «sin samples, grabaciones ni medios externos», y que no se atribuye una licencia CC0 de terceros;
- el formato (PCM mono de 16 bits a 22050 Hz, limitado a [−1,1], `int(v·32767)`, little endian);
- una tabla con archivo, duración, qué es y fórmula, más el SHA-256 en las tandas recientes (vidrio, resoplidos);
- la mezcla: el volumen de la fuente y el pico en juego contra `impact-valid`.
- Los `scape-*.wav` los escribe `scripts/audio/make_audioscape.py`, solo con la biblioteca estándar, de forma determinista; imprime duración, pico y SHA-256 de cada clip (`:1-12`, `:155-175`). Cada tanda nueva dejó los anteriores idénticos byte a byte (sección del resoplido en `PROVENANCE.md`).

**Pruebas existentes que fijan el diseño** (no se editan; tienen que seguir en verde):
- `ZAudioScapeTests.Mix_EveryCourtSoundPeaksUnderHalfThePlayersQuietestContact` (`:154-167`) recorre **todos** los valores de `ScapeSound`:
  - `TopVolume ≤ MaxVolume` (0,35);
  - pico del clip × `TopVolume` ≤ la mitad del pico del contacto más bajo (≈ 0,143).
  - El chirrido nuevo entra solo en esa prueba.
- `Clips_AreLoaded_AndThePoolNeverGrows` (`:29-38`): `ClipsLoaded` exige el clip nuevo, y `TotalRequests` tiene que dar exactamente 600 sin partido.
- `BatchMode_AsksButPlaysNothing` (`:254-261`): `TotalRequests==2` sin partido.
- `Pause_SilencesTheCourt_AndAmbienceComesBackOnResume` (`:223-236`): ningún pedido con el juego en pausa.
- `Tick_AndRequests_AllocateNothing` (`:262-270`): 0 bytes asignados en 2000 `Tick` dentro de un partido.
- `ZRivalBreathTests.SoundSwitchAndDevSwitch_Off_…` (`:71-79`): `TotalRequests` no cambia durante `TickFor` con el rally activo.

## 2. Alcance y fuera de alcance

**Alcance:**
- Un `ScapeSound` nuevo (`Squeak`) con su clip `scape-squeak.wav` de **150 ms o menos**, generado por `scripts/audio/make_audioscape.py` y descrito en `PROVENANCE.md`.
- Se pide cuando un cuerpo, humano o rival, entra en una recepción estirada: **como máximo una vez por cuerpo y por recepción**.
- No se pide con «Sonido» apagado ni con el interruptor DEV apagado.
- Un interruptor DEV `SqueakOn`, encendido por defecto, igual al del vidrio.
- Un archivo nuevo de PlayMode con los criterios a–f.

**Fuera de alcance / prohibido:**
- Pasos continuos (del humano o del rival), la mezcla general y el volumen de otros sonidos, incluido `scape-rival-step` y su chirrido interno.
- Música, voz del árbitro y cualquier lectura que cambie el juego.
- `ReceptionPlanner`, `RallyDirector`, `RivalAi`, `ShotController`, `ShotFeedback`, `GesturePreview`, `ClockMap`/`SimClock`.
- N2, `RallyParams`, umbrales, hashes, presets, `DefaultPreset.json` y la SimulationKey.
- Tests existentes: no se editan. Si uno falla en la implementación, se registra y se para, sin reintentar y sin editarlo.
- `scripts/*.sh`, `scripts/device.env`, #126 y RallyIQ/entrenador-app.

## 3. Diseño (para la fase de implementación)

**Disparador reutilizado, sin umbral nuevo.**
- Una recepción es estirada si `plan.Reachable && plan.Reason=="stretched"`. El literal es el de `ReceptionPlanner.cs:121`, y el código lo cita en un comentario. Esa salida siempre trae `SlackS=0`.
- No se compara `SlackS` con ningún número, no se agrega un `const` en Core y no se lee `RivalStyle.DefenseSlackS`.
- Si SC-Lead decide otra cosa en P1, este punto cambia antes de la fase roja.

**Lectura sin tocar el juego (sondeo).**
- `AudioScape.Tick`, **después** del corte por pausa (`AudioScape.cs:207`) y solo con `rally!=null&&rally.Active`, lee `rally.HumanPlan` y `rally.RivalPlan`.
- Por cada cuerpo guarda la última `Contact.Version` vista: dos `int`, sin asignar memoria. Si la versión es nueva, se la pasa a `ReceptionPlanned(PlayerId who,ReceptionPlan plan)`, que es pública como `BallContact` y `BreathAfterPoint` para que las pruebas la llamen directo.
- `ReceptionPlanned` anota la versión. Pide `Squeak` solo si:
  - la versión no se había visto para ese cuerpo, y
  - la recepción es estirada, y
  - `SqueakOn` está encendido, y
  - `SoundOn` está encendido (el mismo orden que `PlayBreath`, `:95`).
- **Una vez por cuerpo y por recepción:** cada recepción tiene un plan propio con una versión única que no se repite (`RallyDirector.cs:46`, `:306`, `:512`). La misma versión nunca pide dos veces.
- **Sin partido ni rally activo no se pide nada.** Así `Clips_AreLoaded…` (600) y `BatchMode…` (2) quedan iguales.
- **Planes viejos.** Al empezar un modo o un partido, `HumanPlan` y `RivalPlan` traen la versión anterior, que ya se vio, y no suenan. Al iniciar `AudioScape`, el plan por defecto trae `Reason` nulo y no suena.
- **Pausa.** Un plan nuevo mientras el juego está en pausa se ve al reanudar, como el resoplido (`ZRivalBreathTests.cs:80-85`). Hoy no se crean planes en pausa, porque el rally no avanza.
- **Límite conocido:** el sondeo ve un plan por cuerpo en cada `Tick`. Dos recepciones del mismo cuerpo entre dos `Tick` no son posibles: entre ellas tiene que volar la pelota de ida y vuelta. `Drive` de las pruebas llama a `scape.Tick` en cada paso (`ZFirstRunFixture.cs:90`).
- **Por qué no un evento en `RallyDirector`:** sería exacto, pero tocaría el director del rally. Con el sondeo, el cambio queda en la capa de vista, y eso sostiene que AutoQA no hace falta (§5).

**Momento (propuesta; ver P2).**
- El chirrido se pide en el `Tick` siguiente al plan, es decir, cuando el cuerpo **entra** en la recepción estirada y arranca a correr.
- Para el rival, ese momento coincide con el golpe del humano (`RallyDirector.cs:470-476`). El tope de la mezcla (la mitad del pico del contacto) es lo que protege el golpe propio.
- No se usa la regla del resoplido de descartar durante el swing del humano (`AudioScape.cs:96`). En el golpe propio el swing todavía está activo, así que el rival no chirriaría nunca, y eso contradice «los dos cuerpos».

**Volumen y tono.**
- Con `RequestScaled` y una fuerza fija no hay una lectura nueva del juego. Lo simple: `Request(Squeak,BaseVolume[Squeak]*(.8f+.2f*Next()),1+(Next()*2-1)*PitchSpread)`, con la misma variación que el resoplido (`:101`) y sin depender de la velocidad del cuerpo.
- `BaseVolume[Squeak]` se elige para que el pico del clip × volumen quede **≤ 0,143** con margen, como el vidrio (pico 0,689 × 0,19 = 0,131), y ≤ `MaxVolume`.

**Clip `scape-squeak.wav` (método; los números finales los fija la implementación y quedan en `PROVENANCE.md`).**
- Una función `squeak()` nueva en `make_audioscape.py`, agregada al final de `CLIPS`. Mismo formato, mismo LCG y solo biblioteca estándar.
- Timbre orientativo, el «chirrido» de la goma al frenar (stick-slip):
  - un seno agudo que barre hacia arriba, del orden de 2 a 3,5 kHz;
  - modulado en amplitud a decenas de Hz, para la vibración de la goma;
  - con un poco de ruido filtrado;
  - con ataque y cierre cortos, para que no haga clic.
- Duración **≤ 150 ms**. Distinto del chirrido de 50 ms del paso del rival: más largo y más marcado (P3).
- Al regenerar, los 14 clips anteriores quedan **idénticos byte a byte** (el script imprime su SHA-256; se cotejan con los de `PROVENANCE.md` y con `git diff`, que no tiene que mostrar otros `.wav`).
- Su `.meta` sigue al de `scape-bounce-glass.wav.meta` (mismos ajustes del importador y `guid` nuevo).

**Interruptor DEV.**
- `public static bool SqueakOn=true;` en `AudioScape`, junto a los otros, con su comentario: «DEV switch (default on) … Not remembered».
- Botón `audio-squeak-toggle` en `AudioDevSection`, texto «Chirrido de zapatillas: sí/no», `minHeight` 44, `whiteSpace` normal y `DevControlLog.Run`, igual que los tres que ya existen (`AudioDevSection.cs:15-25`).
- Apagado, el resultado es exactamente el de hoy: ningún pedido. En prod no hay botón y el chirrido suena (encendido por defecto, como el vidrio).

## 4. Criterios de aceptación (a–f)

En un archivo nuevo de PlayMode, `ZSneakerSqueakTests.cs`, sobre `ZFirstRunFixture`. Se cuentan los pedidos con `scape.Requests(ScapeSound.Squeak)` y un contador por cuerpo (`SqueakRequests(PlayerId)`); en batch mode no sale sonido (`ZAudioScapeTests.cs:15-16`). Cada prueba restaura `SqueakOn` y `SoundOn` en `finally`.

- **(a) Una recepción estirada pide exactamente un chirrido por cuerpo.**
  - *Directo:* con el rally activo, `ReceptionPlanned(Human, p)` con `p` estirado (`Reachable` verdadero, `Reason` `"stretched"`, `SlackS` 0, versión v) deja `SqueakRequests(Human)==1`. Repetir la misma llamada lo deja en 1. `ReceptionPlanned(Rival, p')` con otra versión deja `SqueakRequests(Rival)==1`. `LastSound==Squeak` y `0 < LastVolume ≤ TopVolume(Squeak)`.
  - *En partido:* partido con piloto automático y semilla fija. En cada paso de `Drive`, la prueba anota cada `Contact.Version` nueva de `HumanPlan` y `RivalPlan`, y cuántas son estiradas por cuerpo. Sigue hasta ver al menos una estirada de cada cuerpo dentro de un presupuesto fijo. Al final, `SqueakRequests(Human)` es igual a las estiradas del humano y `SqueakRequests(Rival)` a las del rival. Si el presupuesto no alcanza, se registra y se para; no se baja.
- **(b) Con holgura mayor que 0 no suena.**
  - *Directo:* `Reason` `"planned"` con `SlackS` 0,1 deja 0 pedidos, y también `"unreachable"` (`Reachable` falso, `SlackS` 0).
  - *En partido:* con la igualdad de (a), ningún plan con `SlackS>0` pidió chirrido. La prueba lo afirma recepción por recepción: la versión de cada plan con `SlackS>0` no sumó pedidos.
- **(c) Con Sonido apagado no suena.** Con `AudioScape.SoundOn=false`, un plan estirado nuevo deja 0 pedidos de `Squeak` y `TotalRequests` sin cambio. Con `SoundOn` de nuevo encendido, otro plan estirado nuevo pide 1.
- **(d) El interruptor DEV lo apaga.**
  - `SqueakOn` es verdadero al arrancar.
  - Con `SqueakOn=false`, un plan estirado nuevo deja 0 pedidos y `TotalRequests` sin cambio.
  - El botón `audio-squeak-toggle` existe en el panel DEV, dice «sí», y al tocarlo cambia `SqueakOn` y su texto a «no»; vuelve con otro toque. Es el mismo patrón que `ZAudioScapeTests.cs:72-84`.
- **(e) No cambian `RallyParams`, hashes ni presets.**
  - El diff de la PR no toca `RallyParams.cs`, `DefaultPreset.json`, presets, nada de `Assets/SquashClash/Core/` ni ningún test existente.
  - Siguen en verde, sin editarse, las pruebas que fijan los valores en la base `54ffd7e`:
    - defaults `207da8f2c636` (`DefaultPresetHashTests.cs:62`);
    - P0 `7a5972dacf1e` (`S2DefaultPromotionTests.cs:50`);
    - SimulationKey `166a96e319c7` (`EffectiveConfigTests.cs:12`);
    - `RallyParams` `249979628e7c`, y `45faf866376c` con «Saque nuevo» apagado (`RivalAiTests.cs:62-63`).
- **(f) El clip queda descrito en `PROVENANCE.md` y dura 150 ms o menos.**
  - *Prueba:* `ClipOf(ScapeSound.Squeak)` existe y está cargado, y `length ≤ 0.150f`. Además, `Mix_EveryCourtSoundPeaksUnderHalf…`, sin editarse, pasa con el valor nuevo de `ScapeSound`.
  - *Revisión:* `PROVENANCE.md` tiene una sección nueva con:
    - autor y fecha, sin samples ni medios externos, y sin licencia CC0 de terceros;
    - archivo, duración en ms, qué es y fórmula con semilla;
    - SHA-256, el mismo que imprime el script;
    - volumen de la fuente y pico en juego ≤ 0,143;
    - la constancia de que los 14 clips anteriores quedaron idénticos byte a byte.

**Observación para el registro (no es un criterio):** AGENTS §5 todavía da `RallyParams` `ebf8f717f8c5` (#106). El código de la base fija `249979628e7c` desde #124 (`RivalAiTests.cs:63`; `docs/reviews/2026-11-26-posiciones-saque.md:34`). El criterio (e) usa lo que fija el código. La diferencia se informa al PO para que AGENTS se ponga al día, sin tocarlo en esta PR.

## 5. Qué se prueba sin iPhone y qué con iPhone

**Sin iPhone.** Gates oficiales en el Mac del PO, una corrida de cada uno, un solo Unity a la vez (AGENTS §3):

| Gate | Qué cubre |
|---|---|
| `./scripts/test.sh editmode` | Nada de a–d (es audio en PlayMode). Cubre (e): defaults, P0, SimulationKey y `RallyParams` sin cambios, y que no haya errores CS. |
| `./scripts/test.sh playmode` | **a–d y la parte de prueba de (f)** en `ZSneakerSqueakTests`. También que sigan en verde `ZAudioScapeTests` (mezcla con el sonido nuevo, 600 y 2 pedidos sin partido, silencio en pausa, cero asignaciones) y `ZRivalBreathTests`. |
| `./scripts/check-release.sh` | Los perfiles dev y prod se construyen. En prod, sin panel DEV, el chirrido queda encendido. |

**AutoQA (`scripts/autoqa.sh mvp`): no hace falta con este diseño.** AGENTS §3 lo exige si el cambio toca timing, gesto o contrato. Este cambio no toca ninguno de los tres:
- solo lee `HumanPlan` y `RivalPlan` desde `AudioScape.Tick`, que es la capa de vista;
- no cambia `RallyDirector`, `ReceptionPlanner`, `ShotController`, `ShotFeedback`, `GesturePreview` ni `ClockMap`/`SimClock`, ni el orden o el momento del audio del contacto propio (que vive en `ShotFeedback`, `AudioScape.cs:15-16`);
- `Request` no reproduce nada en batch mode, y AutoQA corre así.

Si en la implementación hiciera falta tocar `RallyDirector` (por ejemplo, un evento en lugar del sondeo) o cualquiera de esos archivos, AutoQA pasa a ser obligatorio (PASS/0/nivel 1) y se declara en el informe.

Si un test existente falla, se registra y se para, sin reintentar y sin editarlo (AGENTS §2, §3).

**Con iPhone** (después de fusionar en `main`, en una ventana coordinada según AGENTS §8; esta fase no instala). Lo que necesita el iPhone es **escucharlo**:
- que se reconozca como chirrido de zapatilla y no como clic, pito o golpe;
- que no tape el golpe propio, sobre todo cuando el rival se estira justo después de tu golpe (P2);
- que no se confunda con el chirrido corto del paso del rival (P3) ni se vuelva molesto con la frecuencia real de estiradas;
- que con «Sonido» apagado no se oiga nada.

## 6. Reglas de AGENTS que aplican

- **§2:**
  - un incremento = una rama/worktree y una PR, con commits pequeños;
  - ante un defecto o sorpresa, registrar y detenerse;
  - fusión con head exacto, merge commit con segundo padre = head aprobado, `--match-head-commit` y worktrees retirados sin `--force`;
  - autonomía de fusión con revisión aprobada y puertas en verde;
  - si Claude implementa, lo hace con Sonnet y su revisión no es independiente: se declara, y la revisión cruzada la hace Codex;
  - si se agota el límite de créditos de 5 horas, se detiene todo.
- **§3:**
  - no modificar spec, escenarios, umbrales ni criterios para pasar;
  - `DefaultPreset.json` es la única fuente de defaults;
  - TDD con `scripts/test.sh`, con RED válido por aserción y luego GREEN;
  - no declarar éxito con cero tests ni con XML viejo;
  - el gate oficial de PlayMode es el Mac del PO;
  - AutoQA solo si se toca timing, gesto o contrato (§5);
  - un solo Unity a la vez (`pgrep` con `[U]nity.app/...`);
  - dev con `SQUASH_DEV` y prod sin él;
  - código en inglés y documentación en español;
  - sin abstracciones fuera de la necesidad;
  - no versionar `scripts/device.env`, logs, cachés ni builds.
- **§4:** no se tocan las zonas protegidas (timing, contrato de contacto, reloj, física P2, solver, M2-4, `DefaultPreset.json`, SimulationKey). `ReceptionPlanner` solo se lee.
- **§5:** los hashes no cambian. Ver la observación de §4 sobre `RallyParams`.
- **§7:** cambiar umbrales o criterios es exclusivo del PO. Esta spec no lo hace.
- **§8:** sin ventana coordinada con Rafael no hay build ni instalación.
- **Encargo:** no tocar N2, `RallyParams`, umbrales, hashes, presets, tests existentes, `scripts/*.sh`, `scripts/device.env`, #126 ni RallyIQ/entrenador-app.

## 7. Archivos que se tocarían (fase de implementación; estimación)

- `Assets/SquashClash/Runtime/Audio/AudioScape.cs`:
  - `Squeak` al final de `ScapeSound`, y `Sounds` pasa a 13;
  - una entrada nueva en `ClipNames` y en `BaseVolume`;
  - `SqueakOn`, `ReceptionPlanned`, `SqueakRequests` y el sondeo en `Tick`.
- `Assets/SquashClash/DevPanel/AudioDevSection.cs`: el botón `audio-squeak-toggle`.
- `scripts/audio/make_audioscape.py`: `squeak()` y su entrada en `CLIPS`. Es Python, no un `scripts/*.sh`.
- Nuevos:
  - `Assets/SquashClash/Runtime/Resources/Audio/scape-squeak.wav` y su `.meta`;
  - `Assets/SquashClash/Tests/PlayMode/ZSneakerSqueakTests.cs` y su `.meta`.
- `Assets/SquashClash/Runtime/Resources/Audio/PROVENANCE.md`: la sección nueva.

No se tocan `ReceptionPlanner.cs`, `RallyDirector.cs`, `RivalAi.cs`, `RallyParams.cs`, `ShotFeedback.cs`, `DefaultPreset.json`, los demás `.wav` ni ningún test existente.

## 8. Preguntas para SC-Lead (resueltas el 1 dic 2026, 8:10 Chile)

Las tres preguntas se resolvieron así:

- **P1: decidida, opción (i).** Solo planes `stretched` (`Reachable && Reason=="stretched"`). No suena un `planned` con `SlackS==0` ni un `unreachable`.
- **P2: decidida.** Suena al entrar en la recepción: el sondeo en `AudioScape.Tick`, como está en §3.
- **P3: decidida.** El paso del rival no se toca; el clip nuevo es más largo y marcado que los 50 ms de `scape-rival-step`.
- La idea de que suene al apoyar el pie en la estocada es una **opinión para después, no un criterio**, y no se implementa en esta PR.

Texto original de las preguntas, para el registro:

**La señal existe y es clara:** `ReceptionPlan.Reason=="stretched"` (`ReceptionPlanner.cs:121`), que siempre trae holgura 0. No hay que inventar un disparador. Quedan tres puntos de borde, cada uno con una recomendación:

1. **P1. ¿«Holgura 0» es exactamente `"stretched"`?**
   - *Evidencia:* además de `"stretched"`, hay dos salidas con `SlackS` en 0:
     - `"planned"` cuando el cuerpo llega justo en el paso de T* (`ReceptionPlanner.cs:104-106`): llega a tiempo, sin margen, pero no se estira;
     - `"unreachable"`/`None`, con `Reachable=false` (`:47-48`, `:121`): no hay recepción.
   - *Opciones:* (i) solo `"stretched"`; (ii) `"stretched"` más `"planned"` con `SlackS==0`; (iii) toda `SlackS==0`, incluidas las inalcanzables.
   - *Recomendación:* **(i)**. Es la estirada que nombra el planificador, no compara números y deja fuera las recepciones inalcanzables, donde no hay estirada. El caso (ii) es un empate exacto de pasos y casi no ocurre.
2. **P2. ¿En qué momento suena?**
   - *Evidencia:* el plan se calcula al empezar la recepción. Para el rival, eso es en el mismo paso del golpe del humano (`RallyDirector.cs:470-476`), así que su chirrido coincide con tu golpe. La mezcla lo deja por debajo de la mitad del pico del contacto (`ZAudioScapeTests.cs:154-167`).
   - *Alternativa:* retrasarlo hasta T* del plan (`Contact.TStarStep`). Pero una recepción que termina antes (volea, golpe temprano, fin del punto) se quedaría sin chirrido, y (a) dejaría de ser «exactamente uno». Un retraso fijo sería un número nuevo.
   - *Recomendación:* **al entrar en la recepción** (§3), como dice el encargo («cuando un cuerpo entra en recepción estirada»). Se juzga en el iPhone; si tapa tu golpe, se trata como otro cambio, sin ampliar este.
3. **P3. Ya hay un chirrido corto dentro del paso del rival.**
   - *Evidencia:* `scape-rival-step.wav` lleva 50 ms de chirrido a nivel 0,10 (`make_audioscape.py:89-92`). Suena por distancia corrida, no por estirada, y solo para el rival. Esto matiza la premisa de que «`AudioScape` no tiene squeak»: no hay un `ScapeSound` de chirrido, pero el paso ya trae uno.
   - *Recomendación:* **no tocar el paso** (está fuera de alcance: no se cambian otros sonidos) y hacer el chirrido nuevo claramente más largo y marcado. En una estirada del rival pueden sonar los dos; se juzga en el iPhone, y si se confunden, ajustar el paso es otro PR.

## 9. Aprobación

**Aprobado** el 1 dic 2026, 8:10 (hora de Chile), por SC-Lead, con la delegación de Rafael: criterios (a)–(f) tal como están en la spec `aa18e09`, sin cambios. P1–P3 como en §8. La idea del pie en la estocada queda como opinión posterior, no como criterio. La fase roja (TDD) puede empezar. Esta aprobación no acepta etapas ni autoriza fusión o instalación (AGENTS §2, §7 y §8).
