# Repetición PR 6 (SP-54): cámara lenta automática en el golpe final — spec (aprobada por Rafael el 7 dic, ronda 2)

7 dic 2026. Base `main` `bece243` (`bece243c6f231ec6bac5434f17d6f278237f5ea2`). Estado: **aprobada por Rafael el 7 dic, 14:57 Chile**, literal «Sí, apruebo la spec #166 con P1–P13» (vía SC-Lead; [registro](../../reviews/2026-11-18-po-approvals.md)). Eso autoriza empezar el RED con las recomendaciones de §9; **la fusión de #166 queda pendiente de un sí aparte**. Hoy no hay delegación: cambiar un número, un criterio o la spec exige parar y consultar. Los números nuevos y las decisiones de producto se plantearon como preguntas sí/no con recomendación (§9). Diseño de Claude (Opus); la revisión de Claude no es independiente (AGENTS §2). La PR #166 lleva la spec y la implementación (código solo de vista y tests nuevos; sin scripts).

Ronda 2: incorpora la revisión cruzada de Codex (`gpt-6.2-sol`, solo lectura, «CAMBIOS SOLICITADOS» sobre `a723a54`). Los seis hallazgos se verificaron contra el código y se aceptan; el detalle está en §12.

Rutas: `R/` = `Assets/SquashClash/Runtime/`, `C/` = `Assets/SquashClash/Core/`, `T/` = `Assets/SquashClash/Tests/`. Las líneas citadas son de `bece243`.

## 1. Origen

- Spec de la repetición (`docs/superpowers/specs/2026-12-04-repeticion-mejor-punto.md`), §5, ítem 6, opcional: «efectos desde eventos y cámara lenta automática en el último golpe».
- §8, respuesta 4 del PO (5 dic): «La cámara lenta automática en el golpe final queda para la PR 6, que es opcional». La respuesta 4 aprueba el botón manual a 0,5×; **no aprueba** ningún número de la automática (factor, inicio, tope). El registro local no acredita un sí posterior para el PR 6.
- Ya está en `main`: el grabador (PR 3, #158), `ReplayStage` y `ReplayPlayer` (PR 4, #159), y el botón «Ver repetición» con la capa y el botón manual «Cámara lenta» a 0,5× (PR 5, #161).
- Esta PR cubre solo la cámara lenta automática. Los efectos desde eventos (la otra mitad del ítem 6) quedan fuera; ver P11.

## 2. Qué ve el jugador (propuesta)

Abres «Ver repetición» de un «Mejor punto». El punto corre a velocidad normal. Poco antes de tu último golpe del punto, la repetición pasa sola a cámara lenta. Vuelve a velocidad normal **al cerrarse el punto o al llegar al tope (P4b), lo que ocurra primero**, y sigue a 1× la congelada y la reacción; termina como hoy.

En un «Rally más largo» la propuesta es no ralentizar nada (P1b): el búfer no permite saber cuál fue el golpe del rival que decidió el punto (§3).

Propuesta concreta, con cada número y cada decisión sujetos a §9:

| Elemento | Propuesta | Pregunta |
|---|---|---|
| Ancla en «Mejor punto» | Tu último golpe aplicado (Perfecto o válido) del punto: contacto confirmado | P1a |
| Ancla en «Rally más largo» | Ninguna: la repetición va entera a 1× | P1b |
| Factor | 0,5×, el mismo del botón manual (no se agrega una velocidad nueva) | P2 |
| Inicio | 0,5 s de tiempo grabado antes del ancla (nunca antes del primer cuadro) | P3 |
| Fin | El primero entre el marcador de fin del punto y el tope de 2,0 s grabados después del ancla | P4a, P4b |
| Después del fin | 1× para la cola (congelada y reacción, ≤1 s) | P4a |
| Transición | Cambio de velocidad instantáneo, sin rampa | P5 |
| Sin ancla, sin marcador de fin o ventana vacía | La repetición va entera a 1×, como hoy | P12a, P12b |

Efecto en la duración: si `w` es el largo de la ventana lenta en tiempo grabado, el cabezal tarda `Duration + w` segundos reales en llegar al final, **en el caso teórico**: sin pausas, sin recortes de `dt` por `MaxFrameSeconds` y sin tocar el botón. Con las propuestas P3 y P4b, `w ≤ 0,5 + 2,0 = 2,5 s`; ese máximo es una derivación de dos números todavía no aprobados, no un número aparte. El largo típico entre el golpe final y el fin del punto **no está medido**; el PR 6 lo informa en b13b como observación, sin usarlo como criterio.

## 3. Cómo se encuentra el golpe final (lo que ya graba `main`)

El grabador no cambia (qué se graba está fuera de alcance). La ventana se calcula una vez, al empezar la repetición, con los eventos que ya hay en el búfer.

**Qué hay en el búfer** (`C/Rally/ReplayBuffer.cs:8`): `Contact`, `HumanStroke`, `RivalSwing`, `PointEnd`. `EventTime(i)` (`:122`) está en el mismo eje que `Sample` y que `ReplayPlayer.Head`. Los eventos se guardan en el orden en que llegan y llevan la hora del último cuadro grabado (`:106-118`), así que **dos eventos pueden compartir la misma marca de tiempo**. El orden que manda es el índice del evento, no su hora.

**Qué es confirmado y qué no:**

- `HumanStroke`: **contacto confirmado**. Se anota solo para golpes aplicados (Perfecto o válido) del humano en `HumanReception` (`R/Visual/ReplayRecorder.cs:101-108`). El saque automático del humano no pasa por ahí (`R/Rally/RallyDirector.cs:277`, `LaunchToRival`), así que no deja `HumanStroke`.
- `RivalSwing`: **swing inferido, sin contacto confirmado**. El grabador descarta el indicador de contacto (`ReplayRecorder.cs:92` ignora el `bool`). El director emite `RivalSwing` con `false` cuando el rival falla o no llega (`RallyDirector.cs:550`), con `false` en el intento visual (`:559`) y con `true` en el contacto (`:581`). El saque del rival tampoco lo emite (`:277`, `LaunchToHuman`). Con los datos del búfer no se distingue un contacto de un swing fallido.
- `PointEnd`: se anota en `PointEnded` (`ReplayRecorder.cs:85-91`); después vienen hasta 1 s de cola (`TailSeconds`, `:42`). El grabador lo anota antes de que el punto pueda pasar a ser el elegido (`:89-90`), así que en `recorder.Best` siempre debería estar; el caso sin `PointEnd` solo aparece en búferes sintéticos o anómalos (P12b).

**Quién ganó el punto elegido** (`C/Rally/BestPoint.cs:35-45`, `ReplayRecorder.cs:89`):

- `HumanWon`: solo puntos con `Winner == Human`. Ganador confirmado.
- `LongestRally`: el grabador pasa `Winner == Human` como booleano, así que `false` cubre tanto `Winner == Rival` como `Winner == null` (rally cortado por `MaxShots` sin ganador, `RallyDirector.cs:390`). **No está garantizado que el rival haya ganado ese punto.**

**Regla propuesta:**

- **«Mejor punto»** (P1a): el ancla es el último `HumanStroke` cuyo índice es menor que el índice del `PointEnd`. No sirve el último evento de golpe cualquiera: tras tu golpe ganador suele venir el `RivalSwing` del rival que falla. Si el punto lo cerró un error del rival después de tu golpe (por ejemplo, su contacto al tin), el ancla sigue siendo tu último golpe, y la ventana puede incluir ese contacto si cae dentro del tope.
- **«Rally más largo»** (P1b): sin ancla, por lo dicho arriba. La alternativa (usar el último `RivalSwing` como aproximación) puede anclar un swing fallido, un intento o un punto sin ganador; solo se haría con el sí explícito de Rafael a esa aproximación.
- **Sin ancla** (P12a): no hay `HumanStroke` antes del `PointEnd`. Pasa, por ejemplo, en un punto que ganas con el saque, o si el golpe quedó fuera de los 40 s que guarda el búfer (`MaxSeconds`, `:42`). No se verificó en qué puntos reales ocurre.

**Precisión:** el evento lleva la hora del último cuadro grabado (la captura es en `LateUpdate`), así que puede quedar hasta un cuadro antes del momento en que llegó. Cuándo se resuelve el golpe respecto del cuadro en que la pelota dibujada cambia de dirección (con el salto del rollback, riesgo ya conocido de la spec original, §6) **no está medido**: b13b lo informa como observación. Los 0,5 s previos (P3) cubren de sobra el desfase de un cuadro en el eje grabado; si alcanzan para ver el swing se observa en el iPhone (§7).

**Ventana**, en segundos del eje de `Head`:

```
iEnd   = índice del PointEnd (si hay más de uno, el primero)
iAncla = mayor índice i < iEnd con EventKind(i) == HumanStroke
from   = max(0, EventTime(iAncla) − 0,5)
to     = min(EventTime(iEnd), EventTime(iAncla) + 2,0, Duration)
w      = to − from
Sin PointEnd, sin ancla, o w ≤ 0: no hay ventana (P12a, P12b).
```

Como las horas de los eventos no decrecen con el índice, `from ≤ EventTime(iAncla) ≤ to`; `w ≤ 0` solo puede darse en el borde (ancla y fin en el instante 0) y se trata como ventana vacía.

## 4. Convivencia con lo que ya existe

### 4.1 Botón manual «Cámara lenta» (propuesta: manda el botón)

Hoy `OpenReplay` abre a 1× con el botón apagado (`R/Rally/RallyHud.Replay.cs:104-105`) y `ToggleReplaySlow` (`:115-121`) alterna con `ReplayPlayer.SetSpeed`. Regla propuesta (P6), como secuencia de toques en una misma repetición:

1. **Al abrir:** automática activa, botón apagado, velocidad elegida 1×. Fuera de la ventana corre a 1×; dentro, a 0,5×.
2. **Primer toque** (en cualquier momento): botón encendido, 0,5× desde ese instante hasta el final, y la automática queda apagada. Si el toque cae dentro de la ventana, en ese instante no cambia nada (ya iba a 0,5×), pero al pasar el fin de la ventana sigue a 0,5×.
3. **Segundo toque:** botón apagado, 1× hasta el final, también dentro de la ventana. La automática sigue apagada.
4. **Toques siguientes:** alternan 0,5× y 1×; la automática no vuelve en esa repetición.
5. **Repetición nueva** (después de «Saltar» o de verla entera): botón apagado y automática activa otra vez si hay ventana (como hoy el botón, `ZReplayButtonTests.cs:373`).

El botón no se enciende solo durante la ventana (P7): muestra únicamente tu elección. Así tocarlo nunca hace lo contrario de lo que se ve.

### 4.2 «Saltar»

Sin cambios: `SkipReplay` (`RallyHud.Replay.cs:122`) llama a `Cut()` en cualquier punto, dentro o fuera de la ventana. `Ended(false)` devuelve la tarjeta y escribe la línea con `skipped=true` (`:124-131`).

### 4.3 Métrica `replay`

Hoy `slow` queda en `true` cuando el botón manual se enciende con éxito al menos una vez en esa repetición (`RallyHud.Replay.cs:119-120` → `UserMetrics.ReplaySlowUsed`, `C/Diagnostics/UserMetrics.cs:92`). Coincide con «si se usó cámara lenta» de la respuesta 8 del PO porque hoy solo existe el modo manual.

Con la automática eso deja de coincidir. Propuesta (P8): **la línea no cambia de forma** y `slow` pasa a significar solo «se encendió el botón». Consecuencia: **una repetición que efectivamente pasó por la cámara lenta automática queda con `slow=false`** si no tocaste el botón, y la línea no permite saber si la automática actuó en esa repetición. El campo `build` solo dice qué versión trae la función, no si se aplicó en esa repetición concreta. Agregar un campo (por ejemplo `autoSlow`) cambiaría la forma de la línea y sería otro sí de Rafael; no se propone.

### 4.4 Audio

- **Contactos:** el reproductor entrega cada evento `Contact` una vez, en el primer cuadro en que el cabezal lo cruza, a cualquier velocidad (`R/Visual/ReplayPlayer.cs:99-106`). `AudioScape.BallContact` deja en silencio los contactos suaves (velocidad normal menor que `QuietSpeed` = 1,2 m/s, `R/Audio/AudioScape.cs:25`, `:174-177`) y aplica a los demás su volumen y su variación de tono habituales (`:167-171`), que no dependen de la velocidad de reproducción. Propuesta (P9): igual que hoy; dentro de la ventana los contactos audibles suenan en su momento ralentizado, una vez cada uno.
- **Jingle de fin:** depende del evento en vivo `PointEnded` (`AudioScape.cs:187-192`) y la repetición no lo dispara.
- **Música:** mientras `Playing`, el factor apunta a `ReplayDuck` = 30 % con fundido de entrada y salida (`MoveTowards` con `FadeSeconds` = 0,6 s, `R/Audio/MusicPlayer.cs:21-23`, `:89`). Propuesta (P9): la ventana no agrega otra bajada.

### 4.5 Botones DEV

`Repetición 1×` y `Repetición 0,5×` (`DevPanel/ReplayDevSection.cs:17-18`) llaman a `PlayBest(speed)` y siguen como hoy, sin automática (P10). Así la PR 4 y sus tests (`ZReplayDevTriggerTests.cs:54-55`, `ZReplayPlayerTests.cs:388-413`) no cambian.

## 5. Dónde vive en el código (cambio mínimo, solo vista)

Solo reproduce lo ya grabado: no re-simula, no llama al director, al host ni al controlador, y no toca `BallSimulationHost`, `ClockMap` ni `SimClock`. El cabezal sigue en tiempo real (`Time.unscaledDeltaTime`) y se detiene con `app.Clock.Paused`, como hoy (`ReplayPlayer.cs:50`, `:86`). Diseño para las recomendaciones de §9; si Rafael responde distinto, se ajusta antes del RED.

1. **`C/Rally/ReplaySlowWindow.cs` (nuevo, puro):** `static bool Find(ReplayBuffer buffer, float before, float maxAfter, out float from, out float to)`. Recorre los eventos una vez (≤512, `ReplayRecorder.EventCapacity`), sin asignar memoria, y aplica la regla de §3 por índice. Devuelve `false` sin `PointEnd`, sin ancla o con `w ≤ 0`. Las constantes `AutoSlowBefore` (0,5) y `AutoSlowMaxAfter` (2,0) viven en `ReplayPlayer`, junto a `NormalSpeed` y `SlowSpeed` (`ReplayPlayer.cs:18`).
2. **`R/Visual/ReplayPlayer.cs`:**
   - Parámetro opcional `autoSlow=false` en `Play(buffer, speed)` (hoy `:54-67`) y en `PlayBest(speed)` (hoy `:69`). Con el valor por defecto se comportan exactamente como hoy, así que las llamadas existentes no cambian. `PlayBest` activa la ventana solo si `recorder.Tally.Kind == HumanWon` (P1b); `Play(buffer, speed, true)` la busca en el búfer dado, para los tests con búferes sintéticos.
   - Lectura nueva `EffectiveSpeed`: `SlowSpeed` dentro de `[from, to)` mientras la automática siga activa; `Speed` en cualquier otro caso. **`Speed` conserva su significado actual** (la velocidad elegida): las aserciones existentes sobre `Speed` no cambian (`ZReplayButtonTests.cs:365-373`, `ZReplayDevTriggerTests.cs:54-55`).
   - `SetSpeed` (`:70-74`), cuando acepta la velocidad, apaga además la automática hasta el final de la repetición (§4.1).
   - `Tick` (`:80-93`): el avance de `:90` usa la velocidad efectiva y **parte el cuadro en el borde de la ventana**: si un cuadro cruza `from` o `to`, cada tramo avanza con su velocidad. Así el tiempo real hasta `Head == Duration` es `Duration + w` sin depender del cuadro. El `dt` se sigue limitando con `MaxFrameSeconds` antes de aplicar la velocidad. El cuadro final y `Ended(true)` en el `Tick` siguiente no cambian (`:88`, `:91`).
   - Lecturas para los tests: `AutoSlowActive`, `SlowFrom` y `SlowTo` (NaN sin ventana).
3. **`R/Rally/RallyHud.Replay.cs:104`:** `PlayBest(ReplayPlayer.NormalSpeed, autoSlow:true)`. Nada más en la capa: ni textos ni layout (P7).

No cambian: `ReplayRecorder`, `ReplayBuffer`, `ReplayStage`, `BestPoint`, `UserMetrics`, `MusicPlayer`, `AudioScape`, la tarjeta ni ningún texto del juego.

## 6. Criterios de aceptación (sin iPhone)

**Método.** Ningún test existente se edita; si alguno resultara afectado, el PR se detiene y se consulta, sin cambiar la aserción. Cada criterio está marcado:

- **N (comportamiento nuevo):** RED por aserción, visto fallar y guardado (XML y salida) antes de implementar (AGENTS §3 y la nota de #131), y luego GREEN. Para que el RED sea por aserción y no por error de compilación, el commit del RED trae los miembros nuevos con un cuerpo neutro (`Find` devuelve `false`; `EffectiveSpeed` devuelve `Speed`; `autoSlow` se ignora). Un error CS no es RED.
- **G (guarda de regresión):** comprueba algo que ya vale hoy. Se escribe en el mismo commit, puede pasar en el RED y se informa como guarda, no como RED. Si una guarda lleva una precondición de no vacuidad que depende de lo nuevo (por ejemplo, «la ventana está activa»), esa precondición falla en el RED por construcción; eso no convierte a la guarda en RED.

**Tolerancias:** solo las heredadas del arnés de la PR 4: `1e-4` para el avance de un cuadro (`ZReplayPlayerTests.cs:409-410`) y `Frame·1,5` para una duración a 1× (`:395`), con `Frame = 1/60` (`:27`). No se propone ninguna tolerancia nueva; si la implementación necesitara una, se detiene y queda pendiente del sí de Rafael junto con el criterio que la usa.

**EditMode** (`T/EditMode/Rally/ReplaySlowWindowTests.cs`, junto a `ReplayBufferTests.cs`, con búferes sintéticos):

- a1 (N). El ancla es el último `HumanStroke` anterior al `PointEnd` por índice, aunque después venga un `RivalSwing`; `from` y `to` según §3.
- a2 (N). Orden por índice con horas iguales: un `HumanStroke` con la misma marca de tiempo que el `PointEnd` pero de índice mayor no es ancla; con índice menor sí lo es.
- a3 (N). Recortes: `from` no baja de 0; `to` es el menor entre `PointEnd`, `ancla + 2,0` y `Duration`, con un caso para cada uno.
- a4 (G con el cuerpo neutro). Sin ventana, `Find` devuelve `false`: (i) solo `RivalSwing` antes del `PointEnd`; (ii) ningún golpe; (iii) `HumanStroke` sin `PointEnd`; (iv) `HumanStroke` solo después del `PointEnd`; (v) ancla y fin en el instante 0 (`w = 0`).
- a5 (G). `Find` no asigna memoria (`GC.GetTotalMemory(false)` con control positivo, como en #154: `GC.GetAllocatedBytesForCurrentThread` da 0 en el EditMode de Unity). Tiene sentido solo después del GREEN.

**PlayMode, solo el reproductor** (archivo nuevo, por ejemplo `T/PlayMode/ZReplayAutoSlowTests.cs`, con el arnés de `ZReplayPlayerTests`: búfer sintético con un `HumanStroke` y un `PointEnd`, reproducido con `Play(buffer, NormalSpeed, autoSlow:true)`):

- b1 (N). Velocidad efectiva por tramo, con `Tick(Frame)`: el cabezal avanza `Frame` antes de `from`, `Frame·0,5` dentro y `Frame` después de `to` (tolerancia `1e-4`).
- b2 (N). Duración: el tiempo real acumulado hasta el primer `Tick` que deja `Head == Duration` es `Duration + w` (tolerancia `Frame·1,5`). **Aparte**, en ese cuadro `Playing` sigue en `true` y se muestra el último cuadro, y el `Tick` siguiente emite `Ended(true)` (como `ZReplayPlayerTests.cs:273-285`). Sin ventana, `Duration`.
- b3 (N). Borde, con un cuadro de `Frame` segundos reales que empieza en `h`: si cruza `from`, avanza `(from − h) + 0,5·(Frame − (from − h))`; si cruza `to`, pasa `2·(to − h)` segundos reales en la ventana y el resto a 1×, así que avanza `(to − h) + (Frame − 2·(to − h))` (tolerancia `1e-4`).
- b4 (N). El botón por la API, siguiendo §4.1: (i) `SetSpeed(SlowSpeed)` antes de la ventana deja 0,5× hasta el final, también después de `to`; (ii) `SetSpeed(SlowSpeed)` dentro de la ventana no cambia el avance en ese cuadro y deja 0,5× después de `to`; (iii) un segundo `SetSpeed(NormalSpeed)` deja 1× también dentro de la ventana; (iv) una repetición nueva empieza con `AutoSlowActive`.
- b5 (G). `Play(buffer, speed)` y `PlayBest(speed)` sin `autoSlow` (los caminos DEV) avanzan a la velocidad fija todo el tiempo, medido con `Head`, sobre un búfer que **sí** tiene ventana.
- b6 (G, precondición N). Aislamiento con la ventana activa, igual que `ZReplayPlayerTests.cs:362-386`, accionando solo el reproductor: precondición, `AutoSlowActive` y el cabezal atraviesa `[from, to)`; no cambian `Phase`, `Match`, `LaunchId`, `host.Current` (paso, posición y velocidad), `RenderPosition`, los puntos, la cámara principal ni `rec.Best`, y no se escribe ninguna línea de métricas.
- b7 (G, precondición N). Contactos (P9): en un búfer con contactos audibles (velocidad ≥ `QuietSpeed`), al menos uno dentro de la ventana, y uno suave (< `QuietSpeed`): precondición, el contacto de la ventana está en `[from, to)`; cada contacto audible produce exactamente una solicitud en `AudioScape` (`Requests`, como `ZReplayPlayerTests.cs:455-461`) y el suave ninguna.
- b8 (G, precondición N). Pausa dentro de la ventana: el cabezal no avanza (como `ZReplayPlayerTests.cs:464-469`).
- b9 (G). 0 B de GC por `Tick` dentro y fuera de la ventana (mismo método que a5, con control positivo).

**PlayMode, con el HUD** (arnés de `ZReplayButtonTests`):

- b10 (N). La secuencia de §4.1 **con clics en `match-replay-slow`**: abrir, tocar (0,5× y automática apagada), tocar otra vez (1× hasta el final, también dentro de la ventana), «Saltar», reabrir con el botón apagado y comprobar que la automática vuelve a actuar. Necesita un punto elegido «Mejor punto» con ventana (ver b13b).
- b11 (G, precondición N). Métrica (P8), en la misma repetición con ventana: precondición, el cabezal atravesó la ventana a 0,5× (medido con `Head`); sin tocar el botón no hay ninguna línea `replay` antes del cierre, el cierre agrega exactamente una, con `slow=false` y los mismos campos de hoy (`UserMetrics.cs:17`); tocándolo, `slow=true`.
- b12 (G, precondición N). Música (P9): con la ventana atravesada, el factor de la música estabilizado (después de `FadeSeconds`) es `ReplayDuck`, atravesar la ventana no lo baja más, y vuelve a 1 al terminar.
- b13a (N). Partido real, semilla 9 tal como está el arnés (selección «Rally más largo», `ZReplayButtonTests.cs:163`): `AutoSlowActive` es `false`, sin ventana, y el tiempo real hasta `Head == Duration` es `Duration` (tolerancia `Frame·1,5`). Un observador del test suscrito a `PointEnded` y `RivalSwing` (con su indicador de contacto) informa, como observación, el `Winner` del punto elegido y si su último `RivalSwing` fue un contacto.
- b13b (N). Partido real con un punto elegido «Mejor punto» que tenga un golpe tuyo aplicado: hay ventana, y el ancla se contrasta con un observador independiente del test, suscrito a `PointEnded` (que conserva `Winner`) y a `ShotResolved`: el punto elegido tiene `Winner == Human`, y el número de `HumanStroke` del búfer antes del `PointEnd` coincide con los golpes aplicados que vio el observador en ese punto. Se informan `w`, la distancia entre el ancla y el `PointEnd`, y el desfase entre el ancla y el cuadro en que la pelota dibujada cambia de dirección (observación, no criterio). **El arnés actual no produce ese punto**: en `ZReplayButtonTests` el humano no golpea y la selección es «Rally más largo», y con el piloto la capa no ofrece el botón (`RallyHud.Replay.cs:75`, spec original 8.6). Ver P13.

**Puertas** (Mac del PO): EditMode, PlayMode y check-release. AutoQA no es obligatoria: no toca timing, gesto ni contrato, y la capa no cambia (`GesturePreview.OverUi` igual).

## 7. Qué necesita el iPhone (no se resuelve con tests)

- Si se siente bien: si el cambio a lento se nota natural o brusco (para decidir la rampa, P5).
- Si se entiende que es el golpe que ganó el punto, y si 0,5 s antes alcanza para ver el swing (P3).
- Si marea o cansa: el largo de la ventana (P4b) y el factor (P2).
- Si los contactos con su tono habitual suenan raros en lento (P9).
- Si sin indicador se entiende que es automática, o si el botón apagado durante la cámara lenta confunde (P7).
- Si se echa de menos la cámara lenta en «Rally más largo» (P1b).

Se observa en una sesión con Rafael después de fusionar e instalar según AGENTS §2 y §8; esta spec no autoriza ninguna instalación.

## 8. Fuera de alcance

Física, `RallyParams`, presets, umbrales, hashes de §5, `BallSimulationHost`, `ClockMap`, `SimClock`, la grabación (qué se graba, incluido guardar el indicador de contacto del rival), el mejor punto (cómo se elige), exportar o compartir video (fuera de alcance, confirmado el 6 dic), los efectos desde eventos (P11), el layout de la tarjeta, textos nuevos, la forma de la línea `replay`, la instalación y cualquier código en esta PR.

## 9. Preguntas para Rafael (sí/no, con recomendación)

**Aprobadas por Rafael el 7 dic, 14:57 Chile, con la cita «Sí, apruebo la spec #166 con P1–P13» (vía SC-Lead), todas con la recomendación de la tabla.** La fusión de #166 sigue pendiente de un sí aparte. El texto de la tabla queda como estaba cuando se preguntó; no se cambió ningún criterio.

| # | Pregunta | Recomendación |
|---|---|---|
| P1a | En «Mejor punto», ¿el golpe final es **tu último golpe aplicado (Perfecto o válido) antes del fin del punto**? Es un contacto confirmado en lo que ya graba el juego. Si el punto lo cerró un error del rival después de tu golpe, el ancla sigue siendo tu golpe. | **Sí.** Es el único golpe que el búfer confirma y es tuyo. |
| P1b | En «Rally más largo», ¿**sin cámara lenta automática** (todo a 1×)? El búfer guarda los swings del rival sin decir si hubo contacto, y ese punto puede no tener ganador (rally cortado). Decir «no» significa aceptar el último swing del rival como aproximación, que puede ser un swing fallido. | **Sí.** Mejor nada que ralentizar un swing equivocado; guardar el contacto del rival sería tocar la grabación, otra PR. |
| P2 | ¿La cámara lenta automática va a 0,5×, el mismo factor del botón? | **Sí.** No agrega una velocidad nueva y ya la aprobaste para el botón. |
| P3 | ¿Empieza 0,5 s (de tiempo grabado) antes del golpe final? | **Sí.** Cubre el desfase de un cuadro del evento (§3). Si alcanza para ver el swing no está observado: se revisa en el iPhone. |
| P4a | ¿Vuelve a 1× en lo primero que ocurra entre el fin del punto y el tope de P4b, y la congelada y la reacción van a 1× (en vez de terminar en lento)? | **Sí.** La cola ya es una pausa, y en lento alargaría la repetición sin mostrar juego. |
| P4b | ¿Tope de 2,0 s grabados después del golpe final, aunque el punto tarde más en cerrarse? | **Sí.** Con P3, lo que se agrega queda en 2,5 s como máximo teórico. |
| P5 | ¿Cambio de velocidad instantáneo, sin rampa? | **Sí.** Es lo más simple y verificable; la rampa se decide después de verlo en el iPhone. |
| P6 | ¿Manda el botón, con la secuencia de §4.1: el primer toque deja 0,5× hasta el final y apaga la automática; el segundo deja 1× hasta el final, también en la ventana; una repetición nueva vuelve a empezar con la automática? | **Sí.** Tu elección nunca se pisa. |
| P7 | ¿Sin indicador nuevo en pantalla, y el botón no se enciende solo durante la cámara lenta automática? | **Sí.** No cambia la capa ni sus medidas, y el botón muestra solo lo que elegiste. |
| P8 | ¿La línea `replay` no cambia de forma y `slow` pasa a decir solo «encendiste el botón»? Eso significa que **una repetición que sí pasó por la cámara lenta automática queda con `slow=false`**, y la línea no dice si la automática actuó (la versión de la build solo dice que la función existe). | **Sí.** Mantiene la línea tal como la aprobaste; si quieres medir la automática, sería un campo nuevo con otro sí. |
| P9 | ¿Audio como hoy: cada contacto audible suena una vez, con su volumen y su tono variable de siempre (los suaves siguen en silencio); el jingle de fin no se repite; y la música queda al 30 % con su fundido, sin bajar más en la cámara lenta? | **Sí.** Es lo que ya hace la repetición. |
| P10 | ¿La automática va solo con «Ver repetición», y los botones DEV «Repetición 1×» y «Repetición 0,5×» siguen como hoy? | **Sí.** Así los tests de la PR 4 no se tocan. |
| P11 | ¿Los efectos desde eventos (la otra mitad del ítem 6) quedan fuera de la PR 6? | **Sí.** Si se quieren, se especifican aparte. |
| P12a | ¿Si no hay golpe final que anclar (ningún golpe tuyo aplicado antes del fin del punto, por ejemplo un punto ganado con el saque) o la ventana queda vacía, la repetición va entera a 1×? | **Sí.** Mejor no ralentizar nada que ralentizar un momento equivocado. |
| P12b | ¿Si el búfer no tiene el marcador de fin del punto, la repetición va entera a 1× (en vez de ralentizar hasta el tope)? En `recorder.Best` no debería pasar (§3); es un caso anómalo. | **Sí.** Sin fin del punto no se sabe dónde termina el juego, y el caso no debería darse con lo que se graba. |
| P13 | ¿Si el arnés de tests actual no consigue un partido real con un «Mejor punto» que tenga golpe tuyo (b10 y b13b), el PR se detiene y te consulta, en vez de agregar una costura de prueba nueva al código? | **Sí.** Una costura nueva es código que no está en esta spec; se propondría aparte con su propio sí. |

## 10. Reglas de AGENTS que aplican

- §2: un incremento = una rama y una PR; la PR #166 lleva la spec y la implementación (spec aprobada por Rafael el 7 dic, 14:57; el código se revisa aparte) y **no se fusiona** sin la decisión que corresponda. Implementa Claude con Sonnet; revisión cruzada de Codex en solo lectura; la revisión de Claude no es independiente y se declara. Ante un defecto o sorpresa: registrar y detenerse.
- §3: no se cambian spec, escenarios, umbrales ni criterios para hacer pasar resultados. TDD con `scripts/test.sh` (RED por aserción guardado, luego GREEN; las guardas se declaran como tales); cero tests, XML viejo o errores CS no son éxito. Un solo Unity a la vez. Código e identificadores en inglés y documentación en español. Sin abstracciones fuera de la necesidad inmediata.
- §4: no toca zonas protegidas (timing, contrato, reloj; física P2, solver, `DefaultPreset.json`, SimulationKey).
- §5: los hashes no cambian; el informe lo declara.
- §7 y §8: esta spec no acepta etapas ni autoriza fusiones ni instalaciones. Hoy no hay delegación: los números y las decisiones de §9 son de Rafael.
- No se lee ni se versiona `scripts/device.env`, ni se tocan `scripts/*.sh`.

## 11. Cierre del PR 6 (cuando se implemente)

- Una rama (`docs/repeticion-pr6-spec`, la de la PR #166; **corrección editorial del 7 dic**: este punto decía `feat/repeticion-pr6`, y la rama local y remota de la PR nunca fue esa) y una PR con los commits chicos: RED guardado (XML y salida, con la lista de qué es N y qué es G), GREEN y documentación.
- Informe de una página en `docs/reviews/2026-12-XX-repeticion-pr6.md`: qué cambió; puertas con recuentos; las observaciones de b13a y b13b; hashes de §5 sin cambio; revisión de Codex y su veredicto; lo que queda para el iPhone (§7).
- Evidencia en `docs/validation/evidence/<fecha>-repeticion-pr6/`.
- Brief de cierre para SC-PM: link de la PR, SHA completo del head probado, puertas, veredicto de la revisión y observaciones abiertas. La fusión sigue §2.

## 12. Revisión cruzada de Codex, ronda 1 (sobre `a723a54`)

Veredicto: «CAMBIOS SOLICITADOS». Los seis hallazgos se verificaron contra el código de `bece243`; ninguno se rechaza.

1. **Ancla: contacto confirmado frente a swing inferido.** Verificado: los saques no dejan `HumanStroke` ni `RivalSwing` (`RallyDirector.cs:277`); el grabador descarta el indicador de contacto del rival (`ReplayRecorder.cs:92`); `LongestRally` incluye puntos sin ganador (`ReplayRecorder.cs:89`, `RallyDirector.cs:390`). Cambios: §2, §3, P1 partida en P1a y P1b (con la recomendación de Codex: 1× cuando el ancla no se puede determinar), P12a, b13 partido en b13a y b13b con un observador independiente. Además, b13 con la semilla 9 no podía acreditar un ancla del humano: esa selección es «Rally más largo» (`ZReplayButtonTests.cs:163`); de ahí P13.
2. **Ventana, duración y orden.** Verificado: `Ended(true)` llega un `Tick` después de `Head == Duration` (`ReplayPlayer.cs:88`, `:91`), y los eventos de un mismo cuadro comparten hora (`ReplayBuffer.cs:106-118`). Cambios: b2 mide hasta `Head == Duration` y comprueba aparte el cuadro final y `Ended(true)`; §2 dice «lo que ocurra primero»; §3 define el orden por índice y la ventana vacía; P12b nueva; P3 ya no afirma que 0,5 s alcancen para ver el swing.
3. **Secuencia real del botón.** Verificado en `RallyHud.Replay.cs:104-121`. Cambios: §4.1 escrita como secuencia; b4 por la API y b10 con clics del HUD, incluida la reapertura.
4. **Qué mide `slow`.** Verificado en `UserMetrics.cs:92-97` y `RallyHud.Replay.cs:119-120`. Cambios: §4.3 y P8 dicen explícitamente que una repetición ralentizada por la automática queda con `slow=false`; b11 exige atravesar la ventana antes de comprobarlo y que el cierre agregue exactamente una línea.
5. **Audio.** Verificado: filtro de contactos suaves y tono variable (`AudioScape.cs:25`, `:167-177`), jingle desde `PointEnded` en vivo (`:187-192`), fundido de la música (`MusicPlayer.cs:21-23`, `:89`). Cambios: §4.4, P9, b7 (solicitudes de contactos audibles, con uno en la ventana y uno suave) y b12 (factor estabilizado, sin bajada extra).
6. **RED solo para lo nuevo y tolerancias heredadas.** Cambios: §6 marca cada criterio N o G, exige cuerpos neutros para que el RED sea por aserción, b6 acciona solo el reproductor con la ventana activa, y las tolerancias `1e-4` y `Frame·1,5` se identifican como heredadas; no se propone ninguna nueva.

## 13. Revisión cruzada de Codex de la implementación (sobre `73a3c35`), ronda de arreglo

Veredicto de Codex: «CAMBIOS SOLICITADOS». Se aplicó en tests nuevos y documentación, sin cambiar ningún criterio, pregunta ni número de esta spec. Detalle y resultados en `docs/validation/evidence/2026-12-07-repeticion-pr6/red3/` y `green3/`.

- **Hallazgo 1 (b13b, bloqueante): no resuelto, se eleva a Rafael.** En el escenario del arnés (piloto, Easy, Fondista) ninguna de las 18 semillas probadas (3 a 20) da un «Mejor punto» que el búfer retenga entero (42–163 s frente a 40 s). La igualdad exacta de §6 sobre un punto íntegramente retenido exigiría otro escenario, no aprobado (P13, AGENTS §3). El test pasó a comprobar, con un observador de reloj propio, que el búfer contiene exactamente los golpes que cayeron dentro de lo retenido y que la distancia del último golpe al fin del punto coincide. El criterio de b13b **no cambia** y queda sin acreditar sobre un punto entero.
- Hallazgo 2: caso discriminante de P1b añadido (el resultado histórico de b13a con la semilla 9 está en `green3/README.md`).
- Hallazgo 3: con el piloto apagado y `autopilotSeen` aún en `true` el botón sigue oculto; b10 mide con `Head` la reapertura con el botón apagado. La reflexión es una decisión de SC-PM; **la consulta a Rafael que pide P13 no consta en el registro.**
- Hallazgo 4: b7, b11 y b12 más discriminantes. Hallazgo 5: b9, a5 y a3 precisados; `ReplaySlowWindow.Find` recorre los eventos una vez (§5.1), mismo comportamiento.
- Hallazgo 6, **corrección editorial**: §11 decía `feat/repeticion-pr6`; la rama de la PR #166 es `docs/repeticion-pr6-spec`. `8da7263` es el commit de código del segundo GREEN. El desfase ancla–giro de b13b (+0,033 s y +0,150 s) queda como observación sin causa establecida.
