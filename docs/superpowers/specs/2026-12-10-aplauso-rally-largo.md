# Aplauso al cerrar un rally largo

10 dic 2026. Base `main` `fc2a790` (merge de #176). Rama `rafaallendes-boop/sc/aplauso-rally-largo`. Solo audio. Esta spec no implementa nada y no cambia reglas, umbrales ni criterios. Roles, fusión e instalación según AGENTS §2, §7 y §8. La escribió Claude Opus (arquitectura); la implementación la hace Claude con Sonnet o Codex, y la revisión cruzada, quien no haya implementado (AGENTS §2).

**Decisión del PO (Rafael, 10 dic 10:12 Chile, literal, vía el brief de SC-PM):** «Abre «Aplauso al cerrar un rally largo» con corte literal «12 golpes». PR propia, en paralelo con #178 (no deben chocar). Aplauso corto y discreto de club, SOLO al cerrar un rally de 12 golpes o más, NUNCA durante el rally. No debe tapar el sonido de fin de punto (scape-point-won / scape-point-lost u otro que exista) ni «Revancha». Es un asset nuevo con su propio volumen.»

## 1. Qué hay hoy en el código

### 1.1 Qué es un «golpe»: una sola definición

El juego cuenta los golpes de un punto en un solo lugar, `PointRules.Shots` (`Core/Rally/PointRules.cs:93`):

- Vale 0 al empezar cada punto: `Begin` lo pone en 0 (`PointRules.cs:111`) y el saque pasa por `BeginServe`, que llama a `Begin` (`:118`).
- Suma 1 **solo** en `RacketContact(who)` y **solo si** `CanHit(who)` es verdadero, es decir, un contacto de raqueta legal del jugador al que le toca (`:143-146`). Un contacto rechazado suma `RejectedContacts`, no `Shots` (`:145`).
- `RacketContact` lo llaman el golpe del humano (`Runtime/Rally/RallyDirector.cs:470`) y el del rival (`:576`). **Cuenta los golpes de los dos jugadores.**
- **El saque no cuenta.** En el partido, el saque se lanza con `BeginServe` y un lanzamiento del host, sin `RacketContact` (`RallyDirector.cs:269`, `:277`). La devolución del saque sí cuenta: es el primer `RacketContact`. En el «Rally» DEV sin partido, la pelota neutra tampoco cuenta (`Begin(null,…)`, `:264`).
- Al cerrar el punto, `EndPoint` copia ese número en `PointResult.Shots` (`RallyDirector.cs:16`, `:604`) y lo anuncia con `PointEnded` (`:610`).

Ese mismo número es el que ya ve y lee todo el juego:

- el aviso de fin de punto, «… · 12 golpes» (`RallyHud.cs:649`);
- «Rally más largo» del partido y de «Tus récords» (`RallyHud.cs:546`, `:630`; `Menu/PersonalRecords.cs:54-56`);
- la línea `rally-point` de las métricas (`shots`, `RallyDirector.cs:641`);
- el mejor punto de la repetición (`Core/Rally/BestPoint.cs:18`, `:42-46`).

**Definición que usa esta spec:** un rally es largo si `PointResult.Shots ≥ 12`, o sea, 12 o más contactos de raqueta legales sumando los dos jugadores, sin contar el saque. No hay otra definición en el código ni hay que elegir entre varias; por eso esta spec no para aquí.

### 1.2 Cómo se cierra un punto y qué sigue

- `EndPoint` pone `Phase=PointOver` (o `MatchOver` si el partido terminó), crea el `PointResult` y dispara `PointEnded` (`RallyDirector.cs:595-611`). Cuando se dispara el evento, la fase ya es `PointOver` o `MatchOver`.
- Un punto **sin ganador** («Sin punto») sale de `EndPoint(null)` con `Winner` nulo: el tope de 200 golpes (`:391`; `RallyParams.cs:28`), la falta de la pelota neutra (`PointEndCause.LaunchFault`, `PointRules.cs:181-187`) o un rally que no cerró cuando el host se detuvo (`:482`).
- Pausa entre puntos, `WaitBetweenPoints` (`RallyDirector.cs:92-93`; `RallyParams.cs:28`, `:32`, `:46`): **2,5 s** en el partido, **3,0 s** antes del saque del humano con «Saque nuevo» encendido (lo normal hoy) y **1,6 s** en el «Rally» DEV sin partido.
- El punto siguiente empieza siempre en `BeginPoint`, que termina con `RallyStarted` (`:279`). Llegan ahí:
  - el fin de la pausa (`TickPointOver`);
  - «Seguir» (`SkipWait`);
  - el toque del humano que elige su saque (`ChooseHumanServe`);
  - «Revancha» (`Rematch`, `:239`), y empezar un modo o un partido (`StartMode`/`StartMatch`, `:142`, `:150`).
- Salir del partido (menú, «Practicar recepción» de #178, «Rally» DEV) pasa por `StopMode`, que dispara `ModeChanged(false)` (`:166`).

### 1.3 El sonido de fin de punto y «Revancha»

- **El jingle de fin de punto vive en `AudioScape`.** Con `PointEnded` y un ganador, agenda `scape-point-won` o `scape-point-lost` a los `JingleDelay` = 0,18 s (`AudioScape.cs:25`, `:187-192`). Sin ganador no hay jingle (`:190`). El temporizador avanza en `Tick` con el tiempo real sin escalar y se congela mientras el juego está en pausa (`:224`, `:228-232`, `:243`).
- Los dos clips duran **420 ms** (`PROVENANCE.md`, tabla de AudioScape), así que el jingle termina a los **0,60 s** del fin del punto.
- Picos medidos hoy en los WAV de origen (Python sobre los archivos, 10 dic):

  | Clip | Pico del archivo | Volumen de la fuente | Pico en juego |
  |---|---|---|---|
  | `scape-point-won` | 0,385 | 0,32 (`AudioScape.cs:31`) | 0,123 |
  | `scape-point-lost` | 0,343 | 0,30 | **0,103** |
  | `impact-valid` (contacto más bajo) | 0,286 | 1 | 0,286 |
  | `music-match` | 0,457 | 0,24 (`MusicPlayer.cs:21`) | 0,110 |

- **No hay otro sonido de fin de punto ni de fin de partido.** El árbitro («¡Tin!», «Match ball») es solo texto. El resoplido del rival cansado suena a los 0,55 s (`AudioScape.cs:65`, `:93`) y no es un sonido de fin de punto.
- **«Revancha» no tiene sonido propio.** Es un botón: `match-result-rematch` en la tarjeta de fin de partido y `rally-rematch` en la barra DEV (`RallyHud.cs:127`, `:148`, `:598`). Lo único que suena al tocarlo es el clic de interfaz de `AudioScape`, porque su nombre empieza con `match-result-` o `rally-` (`AudioScape.cs:32`, `:196-204`). Tocarlo llama a `Rematch`, que empieza el punto siguiente (§1.2). En esta spec, «no tapar Revancha» quiere decir dos cosas verificables: (1) el aplauso se corta en el mismo instante en que se toca «Revancha», y (2) mientras la tarjeta con «Revancha» está a la vista, el aplauso suena por debajo del clic y no sigue después de que empieza el partido nuevo.

### 1.4 Dónde suenan los demás sonidos (modos)

| Caso | ¿Hay `PointEnded`? | ¿Suena el jingle hoy? |
|---|---|---|
| Partido («Jugar»), revanchas incluidas | sí | sí, si hay ganador |
| «Demo» (piloto automático; botón solo DEV, `RallyHud.cs:427`, `:598`) | sí | sí |
| «Rally» DEV sin partido | sí | sí |
| Tandas de «Entrena tu golpe» (Drive, Volea, Recepción) | no: `ShotDrillMode.Begin` exige `!rally.Active` (`Runtime/Shot/ShotDrillMode.cs:56`) | no |
| Tutorial y menús | no | no |
| Repetición del mejor punto | no: `ReplayPlayer` solo pide a `AudioScape` los botes (`ReplayPlayer.cs:140`) | no |
| Punto sin ganador («Sin punto») | sí, con `Winner` nulo | no |
| Punto con fallo de sistema (`ReceptionResult.SystemFault`, `RallyDirector.cs:479`, `:590`) | sí, con ganador | sí |
| Abandono a mitad de rally (`StopMode`) | no | no |

### 1.5 Patrones de audio que se siguen

- **Interruptor «Sonido».** `AudioScape.SoundOn` pone `AudioListener.volume` en 0 o 1 y se recuerda (`AudioScape.cs:41-46`). El resoplido y el chirrido **no se piden** con «Sonido» apagado (`:97`, `:116`).
- **Interruptores DEV** en `AudioScape`: `static`, encendidos por defecto, no se recuerdan y no son claves de `DefaultPreset` (`:33-39`). Sus botones viven en `DevPanel/AudioDevSection.cs`, con `minHeight` 44 y `DevControlLog.Run` (`:15-29`). El panel DEV solo compila con `SQUASH_DEV || UNITY_EDITOR`.
- **Volumen propio.** Cada sonido tiene un volumen de fuente constante (`BaseVolume`, `AudioScape.cs:31`; `MatchVolume`, `MusicPlayer.cs:21`) y una prueba lo mide contra el contacto del jugador.
- **Generación.** Los `scape-*.wav` los escribe `scripts/audio/make_audioscape.py` con la biblioteca estándar de Python, sin samples, de forma determinista. El script imprime duración, pico y SHA-256, y cada tanda nueva dejó los archivos anteriores idénticos byte a byte (`PROVENANCE.md`).
- **Sin sonido en batch mode.** Las pruebas comprueban lo que se pide, no lo que sale por el parlante.

### 1.6 Pruebas existentes que limitan el diseño (no se editan)

- `ZAudioScapeTests.InAMatch_TheCourtIsHeard_…` exige **exactamente** `Voices+1` fuentes en el hijo `"Audio scape"` (`ZAudioScapeTests.cs:202`) y una sola fuente propia en el objeto de la app (`:200-201`).
- `ZAudioScapeTests.Mix_EveryCourtSoundPeaksUnderHalfThePlayersQuietestContact` recorre todos los valores de `ScapeSound` (`:154-167`).
- `ZAudioScapeTests.Clips_AreLoaded_AndThePoolNeverGrows` exige `TotalRequests==600` (`:29-38`); `BatchMode_AsksButPlaysNothing`, `TotalRequests==2` (`:256-263`); `Pause_SilencesTheCourt_…`, ningún pedido en pausa (`:223-236`); `Tick_AndRequests_AllocateNothing`, 0 bytes (`:264-272`).
- `ZMusicTests` cuenta las fuentes de la app antes y después de sonar (`ZMusicTests.cs:136-141`) y exige 2 en el hijo `"Music"` (`:107`, `:135`).

## 2. Alcance y fuera de alcance

**Alcance:**
- Un componente de vista nuevo, `RallyApplause`, con **su propia fuente** en un hijo propio `"Applause"` del objeto de la app, su clip y su volumen.
- Un clip nuevo, `scape-applause.wav` (1,0–1,5 s), generado por `scripts/audio/make_audioscape.py` y descrito en `PROVENANCE.md`.
- Una regla pura en Core, `LongRally` (umbral de 12 y ganador), con test de EditMode.
- Dos botones DEV en `AudioDevSection`: el interruptor y el nivel de volumen.
- Una línea en `AppBootstrap.cs` que agrega el componente.
- Archivos de prueba nuevos (§6).

**Por qué un componente aparte y no un `ScapeSound` más:**
- El aplauso hay que **cortarlo** (§3.3). Las voces de `AudioScape` son un turno compartido de 6 fuentes (`AudioScape.cs:159-165`): habría que rastrear qué voz lo toca y si otra petición se la quitó.
- Una fuente nueva en `"Audio scape"` rompería la cuenta exacta de `ZAudioScapeTests.cs:202`.
- Así `AudioScape.cs` no se toca, y su conteo de pedidos, la mezcla y la prueba de cero asignaciones quedan como están.
- La mezcla del aplauso se mide en una prueba propia con la misma regla que `Mix_…` (§3.4).

**Fuera de alcance / prohibido (brief y AGENTS):**
- `AudioScape.cs`, `MusicPlayer.cs`, `ShotFeedback.cs` y los demás `.wav`: no cambian el jingle, la música, el resoplido, el clic ni sus volúmenes. La música **no** se agacha con el aplauso.
- `RallyDirector.cs`, `PointRules.cs`, `RallyParams.cs`, `BallSimulationHost`, física, timing, el margen de 25 ms, presets, `DefaultPreset.json` (`207da8f2c636`), SimulationKey (`166a96e319c7`) y los hashes de AGENTS §5.
- `FirstRunFlow.cs`, `RallyHud.cs` y `Hud.uss` (los toca #178). **Esta spec no necesita tocarlos.**
- Tests existentes, umbrales, tolerancias y oráculos. `ZFirstRunFixture.cs` tampoco se edita: las pruebas nuevas tienen su propio bucle (§6).
- `scripts/*.sh` y `scripts/device.env`. `make_audioscape.py` es Python, no `.sh`.
- Una línea nueva de métricas, texto en pantalla, háptica o animación.

## 3. Diseño

### 3.1 Regla (Core, sin Unity)

`Assets/SquashClash/Core/Rally/LongRally.cs`:

```csharp
// Spec 2026-12-10-aplauso-rally-largo: a rally is long at 12 strokes (PO, literal). Strokes are PointRules.Shots:
// legal racket contacts of both players, the serve not included.
public static class LongRally
{
    public const int ApplauseShots=12;
    public static bool Applauds(PlayerId? winner,int shots)=>winner.HasValue&&shots>=ApplauseShots;
}
```

- **Con ganador y nada más:** el aplauso sigue al jingle, que no suena sin ganador (§1.3). Un «Sin punto» no es un rally cerrado con resultado.
- **Para los dos ganadores:** el literal no distingue quién gana. En un club se aplaude el rally, no al ganador.

### 3.2 Momento del disparo y garantía de que nunca suena durante el rally

`RallyApplause` se suscribe a `rally.PointEnded`, `rally.RallyStarted` y `rally.ModeChanged`. No escribe nada del juego.

1. **Al cerrar el punto** (`PointEnded` → `PointClosed(PointResult)`, pública como `AudioScape.BreathAfterPoint` para que las pruebas la llamen):
   - Si `LongRally.Applauds(point.Winner,point.Shots)`, `On` (interruptor DEV) y `AudioScape.SoundOn` están en sí, queda **pendiente** con `pendingIn=Delay` y anota `pendingPoint=rally.PointsPlayed`.
   - Si no, no pide nada. Es el mismo orden que el resoplido y el chirrido.
2. **En `Tick(dt)`** (desde `LateUpdate` con `Mathf.Min(Time.unscaledDeltaTime,.05f)`, igual que `AudioScape.cs:243`):
   - Con el juego en pausa o con la capa del sistema a la vista (`app.Clock.Paused`, `ResumeOverlay.IsVisible`): si está sonando, se **corta**; si está pendiente, el temporizador **se congela**, igual que el jingle.
   - Si no, descuenta `pendingIn`. Al llegar a 0, **arranca solo si se cumple todo esto en ese instante**:
     - `rally.Active`;
     - `rally.Phase` es `PointOver` o `MatchOver`;
     - `rally.PointsPlayed==pendingPoint` (sigue siendo el mismo punto);
     - la repetición no está sonando (`ReplayPlayer.Playing`, o `ReplayProbe` en pruebas);
     - `On` y `SoundOn` siguen en sí.

     Si algo falla, se descarta sin sonar.
   - Al arrancar: `Requests++`, `LastVolume=Volume`, `Sounding=true` y, fuera de batch mode, `source.volume=Volume; source.Play()`.
   - `Sounding` vuelve a falso solo cuando pasa la duración del clip (se cuenta con `dt`, así también en batch mode) o con un corte.
3. **Corte** (`Cut()`): `Sounding=false`, `pendingIn=-1`, `Cuts++` si estaba sonando, y `source.Stop()` fuera de batch mode. Se corta en el mismo evento, sin esperar al `Tick`, con:
   - `RallyStarted`: el punto siguiente, «Seguir», el toque del saque, «Revancha», un modo o partido nuevo;
   - `ModeChanged(false)`: salir del partido, incluido «Practicar recepción» de #178;
   - la repetición que empieza a sonar (se ve en el `Tick` siguiente; dura menos que un cuadro).

**Garantía «nunca durante el rally»:**
- Solo arranca en `PointOver`/`MatchOver` del mismo punto.
- Todo camino hacia un rally nuevo pasa por `BeginPoint`→`RallyStarted` (§1.2), y ese evento lo corta y cancela lo pendiente en la misma llamada, antes de que vuele la pelota del saque.
- El corte es seco (`Stop`), sin cola: el aplauso nunca se oye mientras se juega. Un posible clic del corte se escucha en el iPhone (§5).

### 3.3 Secuencia contra el jingle y contra «Revancha» (sin solapes)

| t desde el fin del punto | Qué suena |
|---|---|
| 0,18–0,60 s | jingle `point-won` o `point-lost` (sin cambios) |
| 0,55 s (si el rival está cansado) | resoplido, volumen 0,10 (sin cambios) |
| **0,65 s → 0,65 s + clip (≤ 2,15 s)** | **aplauso** |
| 2,5 s (partido) o 3,0 s (antes del saque del humano) | empieza el punto siguiente: el aplauso ya terminó |
| 1,6 s («Rally» DEV) | empieza el punto siguiente: el aplauso se corta a ~0,95 s |
| Cuando el jugador toca «Seguir», su saque o «Revancha» | corte inmediato |

- **Aclaración de «Seguir» (10 dic, tras la revisión de Codex de #179, hallazgo P3; no cambia ningún criterio):** el corte ocurre en el siguiente `RallyStarted`, como dice §3.2. «Seguir» llama a `SkipWait` (`RallyDirector.cs:161`), que solo da por cumplida la pausa; el punto siguiente empieza en la siguiente llamada a `RallyDirector.Tick` (su `Update`), que pasa por `BeginPoint` y dispara `RallyStarted`, y ese evento corta el aplauso en la misma llamada. «Inmediato» quiere decir eso, no el instante del toque. No se cambia `RallyDirector` ni el timing. La prueba (d) lo verifica con `SkipWait()` seguido de `rally.Tick()`, y la escucha en el iPhone queda en la checklist de §5 (punto 4).

- **`Delay` = 0,65 s:** el jingle termina a los 0,60 s y quedan 50 ms de aire. La prueba lo exige desde los clips reales: `Delay ≥ AudioScape.JingleDelay + máx(largo de point-won, largo de point-lost) + 0,04`. Así el aplauso **nunca se pisa con el sonido de fin de punto**.
- **Termina antes de la pausa más corta del partido:** `Delay + largo del clip ≤ new RallyParams().MatchPauseSeconds − 0,3` (2,5 − 0,3 = 2,2 s). La prueba lee los valores por defecto y no los cambia.
- **Fin de partido:** la tarjeta con «Revancha» aparece en `MatchOver`. El aplauso suena mientras la tarjeta entra, por debajo del clic (§3.4), y se corta al tocar «Revancha» o al salir.
- La música del partido sigue con su volumen. No se agacha: el aplauso es corto y va por debajo del jingle.

### 3.4 Volumen propio y mezcla

- **Fuente propia** en el hijo `"Applause"` del objeto de la app: `playOnAwake=false`, `spatialBlend=0`, `loop=false`. **No** ignora el volumen del oyente, así que «Sonido» apagado lo silencia como al resto de la cancha. Se crea una sola vez en `Initialize`: ninguna fuente por evento.
- **Volumen propio:** `RallyApplause.Levels = {0,07, 0,09, 0,11}` (bajo, medio, alto). Por defecto, **medio (0,09)**. `Volume => Levels[Level]`.
- **Pico en juego con el clip de diseño (pico 0,60):** 0,042 / **0,054** / 0,066. El medio queda unos 5,6 dB bajo el jingle más bajo (0,103) y unos 14,5 dB bajo el contacto (0,286).
- **Reglas de mezcla (en la prueba, para los tres niveles y con el pico del clip tal como lo importa Unity):**
  - (m1) pico × nivel ≤ 0,5 × pico del contacto más bajo: la misma regla de `Mix_…` (≈ 0,143);
  - (m2) pico × nivel ≤ 0,75 × el menor pico en juego del jingle (`Peak(point-won)·TopVolume(PointWon)` y lo mismo con `PointLost`), al menos 2,5 dB por debajo (≈ 0,077 hoy);
  - (m3) cada nivel ≤ `AudioScape.MaxVolume` (0,35).
- **El margen hasta (m2)** cubre la subida de pico que da la importación de Unity (el chirrido pasó de 0,70 a 0,774, `PROVENANCE.md`). Si aun así un nivel no cumple, **se registra y se para**: no se bajan las reglas ni se toca el jingle.
- **Botones DEV** en `AudioDevSection`, con el mismo patrón que los demás (`static`, no se recuerdan, `minHeight` 44, `DevControlLog.Run`):
  - `audio-applause-toggle`: «Aplauso de rally largo: sí/no» (`RallyApplause.On`, encendido por defecto);
  - `audio-applause-volume`: «Volumen del aplauso: bajo/medio/alto», cíclico (`RallyApplause.Level`).

  En prod no hay panel: queda encendido y en medio. Sirven para que Rafael elija el nivel en el iPhone sin otra build. Si elige otro, cambiar el valor por defecto es otra PR de una línea.

### 3.5 Asset: `scape-applause.wav`

- **Origen:** generado por código, original de este proyecto, sin samples, grabaciones ni medios externos, y sin licencia CC0 de terceros, como el resto del audio (`PROVENANCE.md`).
- **Herramienta:** una función nueva `applause()` en `scripts/audio/make_audioscape.py` y una entrada nueva al final de `CLIPS`, con el mismo LCG (a=1664525, c=1013904223), el mismo paso bajo de un polo y el mismo formato: PCM mono de 16 bits a 22050 Hz, limitado a [−1,1], `int(v·32767)`, little endian.
- **Síntesis (aplauso de club: unas 14 personas, sin público grande):**
  - duración 1,40 s;
  - 14 aplaudidores. Los parámetros salen de un LCG de semilla **71** (`u=(x+1)/2`):
    - ritmo 3,6 + 1,4·u palmas/s;
    - primera palma en u/ritmo;
    - ganancia 0,6 + 0,4·u;
    - desfase de cada palma ±12 ms (u·2−1);
    - palmas solo hasta 1,15 s;
  - cada palma: ruido blanco de semilla **80+k** (k = 0…13) en banda, como paso bajo a 3,2 kHz menos paso bajo a 0,7 kHz. Envolvente (1−e^(−t/0,0015))·e^(−t/0,013), largo 60 ms;
  - envolvente global: min(1, t/0,12)² hasta 0,45 s; después, e^(−(t−0,45)/0,32); en los últimos 40 ms, un cierre coseno a 0;
  - normalizado a pico **0,60**.
- **Prototipo del 10 dic** (Python, fuera del repo, solo para fijar números): 1,40 s, pico 0,600, valor eficaz 0,055, máximo valor eficaz en 300 ms 0,096. El SHA-256 vale el que imprima el script en la implementación: se copia de su salida y no se fija en esta spec.
- **Los 15 `scape-*.wav` actuales quedan idénticos byte a byte.** Se comprueba con los SHA-256 del script antes y después y con `git diff --stat`, que solo muestra el `.wav` nuevo.
- **`.meta`:** una copia del de `scape-squeak.wav.meta` con un `guid` nuevo (los mismos ajustes de importación).
- **`PROVENANCE.md`:** una sección nueva «Aplauso de rally largo» con:
  - autor, fecha y modelo;
  - que no usa medios externos ni licencia de terceros;
  - archivo, duración, qué es, fórmula y semillas;
  - SHA-256;
  - volumen por nivel y pico en juego contra `impact-valid` y contra el jingle;
  - la constancia de que los 15 clips anteriores quedaron idénticos;
  - «Nadie lo ha escuchado todavía en el iPhone».

### 3.6 Qué casos aplican

Se sigue el comportamiento del jingle (§1.4) más el umbral:

| Caso | ¿Aplauso? | Por qué |
|---|---|---|
| Partido, punto con ganador y ≥ 12 golpes | **sí** | el caso pedido |
| Revancha (partido nuevo con `Rematch`) | sí, en sus puntos | es un partido |
| Último punto del partido (`MatchOver`) con ≥ 12 golpes | sí, hasta que toque «Revancha» o salga | §3.3 |
| Punto con fallo de sistema y ganador | sí | el jingle suena y el literal es «al cerrar un rally de 12 golpes o más» |
| Demo (DEV) y «Rally» DEV | sí | como el jingle; además, Demo sirve para escucharlo en el iPhone (los rallies del bot tienen una mediana de 14 golpes, `docs/reviews/2026-11-18-g1-a2-complete.md:44`) |
| Menos de 12 golpes | no | literal |
| «Sin punto» (sin ganador, incluido el tope de 200) | no | no hay jingle ni resultado |
| Tandas de «Entrena tu golpe», tutorial, menús y repetición | no | no hay `PointEnded` (§1.4) |
| Abandono a mitad de rally | no | no hay `PointEnded`; si había uno pendiente, `ModeChanged(false)` lo cancela |
| «Sonido» apagado o interruptor DEV en no | no se pide | patrón del resoplido |

## 4. Criterios de aceptación

Todos se verifican en el Mac, sin iPhone, salvo (j).

- **(a) Umbral y definición.** `LongRally.Applauds` es falso con 11 golpes y verdadero con 12 y 13 (cualquier ganador), y falso con ganador nulo aunque tenga 12 o 200. `ApplauseShots==12`.
- **(b) Momento.** Con un punto cerrado de 12 golpes en `PointOver`: 0 pedidos antes de `Delay` y exactamente 1 después. `LastVolume==Volume`. Ningún pedido más hasta el punto siguiente.
- **(c) En un partido real, aplauso si y solo si.** En un partido Demo, en cada `PointEnded`, el número de pedidos crece en 1 cuando `Applauds` es verdadero y en 0 si no. En el presupuesto se ven al menos un punto de ≥ 12 golpes con ganador y uno de < 12.
- **(d) Nunca durante el rally.** En todo paso de (c) con `Phase` en `HumanReception` o `RivalReception`: `Sounding==false` y nada pendiente. Al empezar el punto siguiente (`SkipWait`), un aplauso que suena se corta en esa misma llamada (`Sounding` falso, `Cuts+1`) y uno pendiente se descarta (0 pedidos en los 2 s siguientes).
- **(e) Sin solape con el jingle y dentro de la pausa.** `Delay ≥ JingleDelay + máx(largo won, largo lost) + 0,04`. `1,0 ≤ largo del clip ≤ 1,5`. `Delay + largo ≤ new RallyParams().MatchPauseSeconds − 0,3`.
- **(f) «Revancha», salida y repetición.**
  - Sonando, `rally.Rematch()` (el botón «Revancha» DEV, `rally-rematch`) lo corta.
  - `rally.StopMode()` lo corta y no queda nada pendiente.
  - Con `ReplayProbe` en verdadero, un pendiente no arranca y uno que suena se corta en el `Tick` siguiente.
- **(g) Pausa.** Con `app.Clock.Paused`, un pendiente no arranca durante 3 s de `Tick`; al reanudar, todavía en `PointOver`, arranca una vez. Sonando, la pausa lo corta y al reanudar no vuelve.
- **(h) Volumen y mezcla.** Para cada nivel de `Levels`: (m1), (m2) y (m3) de §3.4, con el pico del clip cargado por Unity. El nivel por defecto es el medio (0,09).
- **(i) Interruptores, recursos y batch.**
  - Con `SoundOn=false` o `On=false`: 0 pedidos.
  - Los botones `audio-applause-toggle` y `audio-applause-volume` existen en el panel DEV y cambian `On` y `Level` y su texto, con el patrón de `ZSneakerSqueakTests.cs:118-121`.
  - El clip está en `Resources/Audio` y cargado.
  - Hay una sola fuente en el hijo `"Applause"`, y el total de fuentes de la app no crece al aplaudir.
  - En batch mode se pide sin reproducir: `isPlaying` falso.
  - `Tick` y `PointClosed` asignan 0 bytes.
- **(j) En el iPhone (Rafael, checklist de §5).** Se oye como un aplauso corto y discreto de club, no tapa el jingle ni el clic de «Revancha» y no suena nunca con la pelota en juego.
- **(k) Nada más cambia.**
  - El diff no toca `AudioScape.cs`, `MusicPlayer.cs`, `RallyDirector.cs`, `PointRules.cs`, `RallyParams.cs`, `FirstRunFlow.cs`, `RallyHud.cs`, `Hud.uss`, `DefaultPreset.json`, presets, otros `.wav` ni ningún test existente.
  - Siguen en verde, sin editarse: `ZAudioScapeTests`, `ZMusicTests`, `ZRivalBreathTests`, `ZSneakerSqueakTests`, y las que fijan defaults `207da8f2c636`, SimulationKey `166a96e319c7` y `RallyParams` `eca759185bb6`/`43694933a26e` (`RivalAiTests.cs:61-63`).

## 5. Qué se prueba sin iPhone y qué con iPhone

**Sin iPhone** (Mac del PO, un solo Unity a la vez, AGENTS §3):

| Gate | Qué cubre |
|---|---|
| `./scripts/test.sh editmode` | (a), y que no haya errores CS; defaults, SimulationKey y `RallyParams` sin cambios |
| `./scripts/test.sh playmode` | (b)–(i) en `ZRallyApplauseTests`, y (k): siguen en verde las pruebas de audio existentes |
| `./scripts/check-release.sh` | dev y prod se construyen; en prod, sin panel DEV, el aplauso queda encendido y en medio |
| `python3 scripts/audio/make_audioscape.py` | los 15 SHA-256 anteriores sin cambio y el del clip nuevo, copiado a `PROVENANCE.md` |

**AutoQA no es obligatorio** (AGENTS §3: solo si toca timing, gesto o contrato):
- es una vista que escucha eventos que ya existen (`PointEnded`, `RallyStarted`, `ModeChanged`) y lee la fase, el reloj en pausa y la repetición;
- no cambia `RallyDirector`, `ShotController`, `ShotFeedback`, `GesturePreview`, `ClockMap`/`SimClock`, el contacto ni la física;
- en batch mode no reproduce nada.

Si la implementación necesitara tocar alguno de esos archivos, AutoQA `mvp` pasa a ser obligatorio (PASS/0/nivel 1) y se declara en el informe.

**Con iPhone** (después de fusionar, en una ventana coordinada por SC-PM con Rafael según AGENTS §8; esta fase no instala). Checklist corta para Rafael, en un partido, y si hace falta con «Demo: sí» en el panel DEV para llegar rápido a rallies largos:
1. Tras un rally de 12 golpes o más, ¿se oye primero el sonido de fin de punto y **después** el aplauso, sin pisarse?
2. ¿Suena a aplauso corto de club (pocas personas), discreto, por debajo del sonido de fin de punto? Si no, probar «Volumen del aplauso» bajo/medio/alto y decir cuál queda.
3. Con un rally de menos de 12 golpes, ¿no hay aplauso?
4. Al tocar «Seguir», sacar o tocar «Revancha» mientras aplauden, ¿se corta al instante, sin quedar sonando en el punto nuevo? ¿El corte hace un clic molesto?
5. Con «Sonido» apagado, ¿no se oye nada?

## 6. Plan de pruebas (TDD)

**RED primero, guardado antes de implementar** (lección de #131):
1. Un esqueleto que compila y no hace nada: `LongRally.Applauds` devuelve siempre falso; `RallyApplause` tiene la API pública, sin suscripciones, sin clip y sin fuente; los botones DEV no existen.
2. Así cada test nuevo falla **por aserción**, no por error de compilación.
3. El XML del RED se guarda en `docs/validation/evidence/2026-12-10-aplauso-rally-largo/red/` antes del GREEN.

**EditMode, nuevo** `Assets/SquashClash/Tests/EditMode/Rally/LongRallyTests.cs`:
- `Applauds_FromTwelveShots_ForEitherWinner` (a)
- `NeverApplauds_UnderTwelve_OrWithoutAWinner` (a)

**PlayMode, nuevo** `Assets/SquashClash/Tests/PlayMode/ZRallyApplauseTests.cs` (hereda `ZFirstRunFixture` sin editarlo). Tiene su propio `DriveWithApplause`: la misma secuencia que `Drive` (`ZFirstRunFixture.cs:90`) más `applause.Tick`, y sin `yield` en los tramos manejados, como las demás pruebas de audio.
- `LongRally_AsksOneApplause_OnlyAfterTheJingleHasEnded` (b)
- `InADemoMatch_EveryPointApplaudsIfAndOnlyIfItWasLong_AndNeverDuringPlay` (c), (d)
  - presupuesto ≤ 600 s simulados, semilla fija desde el RED (`rally.Seed=9`, como `ZAudioScapeTests`), nivel Medio;
  - en `MatchOver`, tickea ≥ `Delay`+0,05 s y luego `rally.Rematch()`;
  - si el presupuesto no alcanza, se registra y se para: no se cambia la semilla para pasar.
- `NextPoint_CutsASoundingApplause_AndDropsAPendingOne` (d)
- `Timing_NoOverlapWithTheJingle_AndEndsInsideTheMatchPause` (e)
- `Rematch_LeavingAndReplay_CutIt` (f)
- `Pause_HoldsThePendingApplause_AndCutsASoundingOne` (g)
- `Mix_EveryLevelStaysUnderTheContactAndUnderTheJingle` (h)
- `SoundOrDevSwitchOff_AsksNothing_AndTheDevButtonsWork` (i)
- `Clip_IsLoaded_OneOwnSource_NothingPlaysInBatch_NoAllocation` (i)

**GREEN:** la implementación mínima de §3 hasta que pasen. Después, los gates completos de §5.

Si un test existente falla, se registra y se para, sin reintentar y sin editarlo (AGENTS §2, §3).

## 7. Archivos (fase de implementación)

**Nuevos:**
- `Assets/SquashClash/Core/Rally/LongRally.cs` y su `.meta`;
- `Assets/SquashClash/Runtime/Audio/RallyApplause.cs` y su `.meta`;
- `Assets/SquashClash/Runtime/Resources/Audio/scape-applause.wav` y su `.meta`;
- `Assets/SquashClash/Tests/EditMode/Rally/LongRallyTests.cs`, `Assets/SquashClash/Tests/PlayMode/ZRallyApplauseTests.cs` y sus `.meta`;
- la evidencia en `docs/validation/evidence/2026-12-10-aplauso-rally-largo/`.

**Modificados:**
- `Assets/SquashClash/Runtime/App/AppBootstrap.cs`: **una línea** después de `AudioScape` (`:304`), `gameObject.AddComponent<SquashClash.Runtime.Audio.RallyApplause>().Initialize(this);`;
- `Assets/SquashClash/DevPanel/AudioDevSection.cs`: los dos botones y el comentario de cabecera;
- `scripts/audio/make_audioscape.py`: `applause()` y su entrada en `CLIPS`;
- `Assets/SquashClash/Runtime/Resources/Audio/PROVENANCE.md`: la sección nueva.

**Sin choque con #178:** #178 toca `FirstRunFlow.cs`, `RallyHud.cs`, `Hud.uss` y `ZFirstMatchPracticeTests.cs`. Esta PR no toca ninguno.

## 8. Reglas de AGENTS que aplican

- **§2:**
  - una rama/worktree y una PR, con commits pequeños;
  - si implementa Claude, lo hace con Sonnet; su revisión no es independiente y se declara, y Codex hace la revisión cruzada;
  - ante un defecto o sorpresa, registrar y detenerse;
  - fusión con head exacto, merge commit con 2.º padre = head aprobado y `--match-head-commit`; autonomía de fusión con revisión aprobada y puertas en verde;
  - si se acaba el límite de créditos de 5 horas, se detiene todo.
- **§3:**
  - no modificar spec, umbrales ni criterios para pasar;
  - TDD con `scripts/test.sh`, RED por aserción y luego GREEN; ni cero tests, ni XML viejo, ni errores CS;
  - gate oficial de PlayMode en el Mac del PO;
  - AutoQA no obligatorio (§5);
  - un solo Unity (`pgrep` con `[U]nity.app/...`);
  - dev con `SQUASH_DEV`, prod sin él;
  - código en inglés y documentación en español;
  - sin abstracciones de más;
  - no versionar `device.env`, logs, cachés ni builds.
- **§4:** no se toca ninguna zona protegida (timing, contrato, reloj, P2, solver, M2-4, `DefaultPreset.json`, SimulationKey).
- **§5:** ningún hash cambia (`RallyParams` vigente `eca759185bb6`).
- **§7:** umbrales y criterios son del PO. El corte de 12 es su literal y esta spec no lo interpreta.
- **§8:** sin ventana coordinada con Rafael no hay build ni instalación.

## 9. Preguntas abiertas para Rafael

Ninguna bloquea la implementación. Lo que se decide de oído (nivel de volumen, si el corte hace clic) va en la checklist de §5 y se ajusta con los botones DEV sin otra build.

## 10. Aprobación

- ~~Pendiente: la aprobación de criterios (a)–(k) por Rafael, o por SC-Lead con una delegación vigente, antes de la fase roja.~~ (Histórico; superado por la viñeta siguiente.)
- **Aprobado por Rafael, sí literal** (tarjeta de las 11:19, registrado el 2026-12-10 a las 12:05, hora de Chile): «Apruebo los criterios (a)–(k) de la §10 de la spec del aplauso». **La aprobación llegó después de la implementación**, contra el orden de esta sección: el RED (`157990e`, 10:43:48) y el GREEN (`0926ca2`, 10:46:10) son anteriores. [Registro](../../reviews/2026-11-18-po-approvals.md).
