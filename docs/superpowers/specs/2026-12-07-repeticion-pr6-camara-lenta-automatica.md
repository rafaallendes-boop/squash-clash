# Repetición PR 6 (SP-54): cámara lenta automática en el golpe final — spec (borrador)

7 dic 2026. Base `main` `bece243` (`bece243c6f231ec6bac5434f17d6f278237f5ea2`). Estado: **borrador, pendiente del sí literal de Rafael** (§9). Hoy no hay delegación: ningún número ni criterio de esta spec está aprobado. Los números nuevos están planteados como preguntas sí/no con recomendación. Diseño de Claude (Opus); la revisión de Claude no es independiente (AGENTS §2). Solo documentación: sin código, tests ni scripts.

Rutas: `R/` = `Assets/SquashClash/Runtime/`, `C/` = `Assets/SquashClash/Core/`, `T/` = `Assets/SquashClash/Tests/`. Las líneas citadas son de `bece243`.

## 1. Origen

- Spec de la repetición (`docs/superpowers/specs/2026-12-04-repeticion-mejor-punto.md`), §5, ítem 6, opcional: «efectos desde eventos y cámara lenta automática en el último golpe».
- §8, respuesta 4 del PO (5 dic): «La cámara lenta automática en el golpe final queda para la PR 6, que es opcional».
- Ya está en `main`: el grabador (PR 3, #158), `ReplayStage` y `ReplayPlayer` (PR 4, #159), y el botón «Ver repetición» con la capa y el botón manual «Cámara lenta» a 0,5× (PR 5, #161).
- Esta PR cubre solo la cámara lenta automática. Los efectos desde eventos (la otra mitad del ítem 6) quedan fuera; ver P11.

## 2. Qué ve el jugador (propuesta)

Abres «Ver repetición». El punto corre a velocidad normal. Poco antes del último golpe del punto, la repetición pasa sola a cámara lenta. Ves el golpe y el recorrido de la pelota hasta que se cierra el punto. Después vuelve a velocidad normal para la congelada y la reacción, y termina como hoy.

Propuesta concreta, con cada número sujeto a §9:

| Elemento | Propuesta | Pregunta |
|---|---|---|
| Ancla («golpe final») | Último golpe del que ganó el punto: el golpe del humano si es «Mejor punto», el del rival si es «Rally más largo» | P1 |
| Factor | 0,5×, el mismo del botón manual (no se agrega una velocidad nueva) | P2 |
| Inicio | 0,5 s de tiempo grabado antes del ancla (nunca antes del primer cuadro) | P3 |
| Fin | El evento de fin del punto, con un tope de 2,0 s grabados después del ancla | P4b |
| Después del fin | Vuelve a 1× para la cola (congelada y reacción, ≤1 s) | P4a |
| Transición | Cambio de velocidad instantáneo, sin rampa | P5 |
| Sin ancla | La repetición va entera a 1×, como hoy | P12 |

Efecto en la duración: si `w` es el largo de la ventana lenta en tiempo grabado, la repetición dura `Duration + w` segundos reales en vez de `Duration`. Con la propuesta, `w ≤ 0,5 + 2,0 = 2,5 s`, así que agrega como máximo 2,5 s. El largo típico entre el golpe final y el fin del punto **no está medido**; el PR 6 lo mide en el partido de prueba de `ZReplayButtonTests` (semilla 9) y lo informa, sin usarlo como criterio.

## 3. Cómo se encuentra el golpe final (lo que ya graba `main`)

El grabador no cambia (qué se graba está fuera de alcance). La ventana se calcula una vez, al empezar la repetición, a partir de los eventos que ya hay en el búfer:

- `C/Rally/ReplayBuffer.cs:8`: `Contact`, `HumanStroke`, `RivalSwing`, `PointEnd`. `EventTime(i)` (`:122`) está en el mismo eje que `Sample` y que `ReplayPlayer.Head`.
- `HumanStroke` solo se anota para golpes aplicados (Perfecto o válido) del humano en `HumanReception` (`R/Visual/ReplayRecorder.cs:101-108`).
- `RivalSwing` se anota en cada swing del rival **sin el indicador de contacto** (`ReplayRecorder.cs:92` ignora el `bool`). El director lo emite con `false` cuando el rival falla o no llega (`R/Rally/RallyDirector.cs:550`), en el intento (`:559`) y con `true` en el contacto (`:581`).
- `PointEnd` se anota en `PointEnded` (`ReplayRecorder.cs:85-91`); después vienen hasta 1 s de cola (`TailSeconds`, `:42`).

Por eso el ancla depende de quién ganó el punto, que sale de `recorder.Tally.Kind` (`C/Rally/BestPoint.cs:3`, `:42-45`):

- **«Mejor punto»** (`HumanWon`): el último `HumanStroke` anterior a `PointEnd`. No sirve tomar el último evento de golpe cualquiera, porque tras el golpe ganador suele venir el `RivalSwing` del rival que falla, y la ventana podría quedar después del golpe que importa.
- **«Rally más largo»** (`LongestRally`: el humano no ganó ningún punto, así que ese punto lo ganó el rival): el último `RivalSwing` anterior a `PointEnd`. Tras el golpe ganador del rival, el humano falla y no deja `HumanStroke`.
- **Sin ancla**: en el búfer no hay ningún evento del ganador antes de `PointEnd` (por ejemplo, un punto que el humano gana sin ningún golpe aplicado anotado; el grabador anota `HumanStroke` solo en `HumanReception`, `ReplayRecorder.cs:103`). No se verificó en qué puntos reales puede pasar. En ese caso no hay cámara lenta automática (P12).

Precisión: los eventos llegan en `Update` y llevan la hora del último cuadro grabado (`ReplayBuffer.cs:106-118`; la captura es en `LateUpdate`), así que pueden quedar hasta un cuadro antes. El golpe del humano se anota cuando se resuelve el tiro, que es cuando la pelota dibujada cambia de dirección (con el salto del rollback, riesgo ya conocido de la spec original, §6). Los 0,5 s previos (P3) cubren de sobra ese desfase.

Ventana, en segundos del eje de `Head`:

```
from = max(0, ancla − 0,5)
to   = min(t(PointEnd), ancla + 2,0, Duration)      // sin PointEnd en el búfer: min(ancla + 2,0, Duration)
```

## 4. Convivencia con lo que ya existe

### 4.1 Botón manual «Cámara lenta» (propuesta: manda el botón)

Hoy `ToggleReplaySlow` (`R/Rally/RallyHud.Replay.cs:115-121`) llama a `ReplayPlayer.SetSpeed`. Regla propuesta (P6):

- Mientras no toques el botón, la velocidad la pone la ventana automática.
- **En cuanto tocas el botón, la automática se apaga hasta que termine esa repetición** y manda lo que elijas: encendido, 0,5× en todo lo que queda; apagado, 1× en todo lo que queda, incluso dentro de la ventana.
- Una repetición nueva vuelve a empezar con la automática activa y el botón apagado (como hoy, `ZReplayButtonTests.cs:373`).

El botón no se enciende solo durante la ventana (P7): muestra únicamente tu elección. Así tocarlo nunca hace lo contrario de lo que se ve.

### 4.2 «Saltar»

Sin cambios: `SkipReplay` (`RallyHud.Replay.cs:122`) corta en cualquier punto, dentro o fuera de la ventana. `Ended(false)` devuelve la tarjeta intacta y escribe la línea con `skipped=true`.

### 4.3 Métrica `replay`

Hoy `slow` dice si se tocó el botón (`RallyHud.Replay.cs:120` → `UserMetrics.ReplaySlowUsed`, `C/Diagnostics/UserMetrics.cs:92`). Propuesta (P8): **la línea no cambia de forma ni de significado**: `slow` sigue diciendo solo si se usó el botón, y la cámara lenta automática no lo marca. La versión de la build ya distingue las repeticiones con y sin automática. Agregar un campo (por ejemplo `autoSlow`) cambiaría la forma de la línea y necesitaría el sí de Rafael; no se propone.

### 4.4 Audio

- Contactos: ya suenan una vez cada uno, en el primer cuadro en que el cabezal los alcanza, a cualquier velocidad (`R/Visual/ReplayPlayer.cs:99-106`). Propuesta (P9): igual, con su tono normal; dentro de la ventana suenan en su momento ralentizado.
- Música: sigue al 30 % (`MusicPlayer.ReplayDuck`, `R/Audio/MusicPlayer.cs:22-23`, `:88-89`) toda la repetición, sin bajar más en la ventana. El jingle de fin sigue sin repetirse.

### 4.5 Botones DEV

`Repetición 1×` y `Repetición 0,5×` (`DevPanel/ReplayDevSection.cs:17-18`) llaman a `PlayBest(speed)` y siguen como hoy, sin automática (P10). Así la PR 4 y sus tests (`ZReplayDevTriggerTests.cs:54-55`, `ZReplayPlayerTests.cs:388-413`) no cambian.

## 5. Dónde vive en el código (cambio mínimo, solo vista)

Solo reproduce lo ya grabado: no re-simula, no llama al director, al host ni al controlador, y no toca `BallSimulationHost`, `ClockMap` ni `SimClock`. El cabezal sigue en tiempo real (`Time.unscaledDeltaTime`) y se detiene con `app.Clock.Paused`, como hoy (`ReplayPlayer.cs:50`, `:86`).

1. **`C/Rally/ReplaySlowWindow.cs` (nuevo, puro):** `static bool Find(ReplayBuffer buffer, bool humanWon, float before, float maxAfter, out float from, out float to)`. Recorre los eventos una vez (≤512, `ReplayRecorder.EventCapacity`), sin asignar memoria, y aplica §3. Devuelve `false` si no hay ancla. Las constantes `AutoSlowBefore` (0,5) y `AutoSlowMaxAfter` (2,0) viven en `ReplayPlayer`, junto a `NormalSpeed` y `SlowSpeed` (`ReplayPlayer.cs:18`).
2. **`R/Visual/ReplayPlayer.cs`:**
   - `PlayBest(float speed=NormalSpeed, bool autoSlow=false)` (hoy `:69`): con `autoSlow`, calcula la ventana con `recorder.Tally.Kind` y la guarda. `Play(buffer, speed)` (`:54-67`) no cambia su firma ni su comportamiento.
   - Lectura nueva `EffectiveSpeed`: `SlowSpeed` dentro de `[from, to)` mientras la automática siga activa; `Speed` en cualquier otro caso. **`Speed` conserva su significado actual** (la velocidad elegida, 1× o 0,5×): las aserciones existentes sobre `Speed` no cambian (`ZReplayButtonTests.cs:365-373`, `ZReplayDevTriggerTests.cs:54-55`).
   - `SetSpeed` (`:70-74`) apaga además la automática hasta el final de la repetición (§4.1).
   - `Tick` (`:80-93`): el avance de `:90` usa la velocidad efectiva y **parte el cuadro en el borde de la ventana**. Si un cuadro cruza `from` o `to`, cada tramo avanza con su velocidad. Así la duración total es exacta (`Duration + w`) y no depende del cuadro. Sigue limitado por `MaxFrameSeconds` antes de aplicar la velocidad.
   - Lecturas para los tests: `AutoSlowActive`, `SlowFrom` y `SlowTo` (NaN sin ventana).
3. **`R/Rally/RallyHud.Replay.cs:104`:** `PlayBest(ReplayPlayer.NormalSpeed, autoSlow:true)`. Nada más en la capa: ni textos ni layout (P7).

No cambian: `ReplayRecorder`, `ReplayBuffer`, `ReplayStage`, `BestPoint`, `UserMetrics`, `MusicPlayer`, `AudioScape`, la tarjeta ni ningún texto del juego.

## 6. Criterios de aceptación (sin iPhone)

Todos con RED por aserción, guardado antes de implementar (AGENTS §3 y la nota de #131), y luego GREEN. Ningún test existente se edita. Si alguno resultara afectado, el PR se detiene y se consulta, sin cambiar la aserción.

**EditMode** (`T/EditMode/Rally/ReplaySlowWindowTests.cs`, junto a `ReplayBufferTests.cs`, con búferes sintéticos):

- a1. `humanWon`: el ancla es el último `HumanStroke` anterior a `PointEnd`, aunque después haya un `RivalSwing`.
- a2. Rival ganador: el ancla es el último `RivalSwing` anterior a `PointEnd`.
- a3. Sin evento del ganador: `false`, sin ventana.
- a4. Recortes: `from` no baja de 0; `to` es el menor entre `PointEnd`, `ancla + 2,0` y `Duration`; sin `PointEnd`, `min(ancla + 2,0, Duration)`.
- a5. `Find` no asigna memoria (`GC.GetTotalMemory(false)` con control positivo, como en #154: `GC.GetAllocatedBytesForCurrentThread` da 0 en el EditMode de Unity).

**PlayMode** (archivo nuevo, por ejemplo `T/PlayMode/ZReplayAutoSlowTests.cs`, con el arnés de `ZReplayPlayerTests` y `ZReplayButtonTests`):

- b1. Velocidad efectiva por tramo, con `Tick(Frame)`: el cabezal avanza `Frame` antes de `from`, `Frame·0,5` dentro y `Frame` después de `to` (tolerancia 1e-4).
- b2. Duración total en tiempo real: `Duration + w`, con una tolerancia de `Frame·1,5`. Sin ancla, `Duration` (como `ZReplayPlayerTests.cs:394`).
- b3. Borde: un cuadro que cruza `from` o `to` avanza exactamente la suma de sus dos tramos.
- b4. Manda el botón: (i) `SetSpeed(SlowSpeed)` antes de la ventana deja 0,5× hasta el final; (ii) `SetSpeed(NormalSpeed)` dentro de la ventana deja 1× hasta el final; (iii) una repetición nueva empieza con la automática activa.
- b5. `Play(buffer, speed)` y `PlayBest(speed)` sin `autoSlow` (DEV) se comportan como hoy: `EffectiveSpeed == Speed` todo el tiempo.
- b6. Aislamiento con la automática activa, cuadro por cuadro, igual que `ZReplayPlayerTests.cs:362-386`: no cambian `Phase`, `Match`, `LaunchId`, `host.Current` (paso, posición y velocidad), `RenderPosition`, los puntos, la cámara principal ni `rec.Best`, y no se escribe ninguna línea de métricas durante la reproducción.
- b7. Métrica: una repetición vista entera sin tocar el botón escribe una sola línea `replay`, con `slow=false`; tocándolo, `slow=true`. Los campos de la línea son los mismos que hoy (`UserMetrics.cs:17`).
- b8. Contactos: cada uno suena una vez con la automática activa, también los que caen dentro de la ventana.
- b9. Música: queda en `ReplayDuck` toda la repetición, ventana incluida, y vuelve al terminar.
- b10. «Saltar» dentro de la ventana: `Ended(false)`, tarjeta intacta, línea con `skipped=true`.
- b11. Pausa dentro de la ventana: el cabezal no avanza (como `ZReplayPlayerTests.cs:464`).
- b12. 0 B de GC por `Tick` dentro y fuera de la ventana (mismo método que a5, con control positivo).
- b13. Partido real con el HUD (arnés de `ZReplayButtonTests`, semilla 9): hay ventana, contiene el golpe final del ganador y la repetición dura `Duration + w`. Se informan `w` y la distancia entre el ancla y `PointEnd` (observación, no criterio).

**Puertas** (Mac del PO): EditMode, PlayMode y check-release. AutoQA no es obligatoria: no toca timing, gesto ni contrato, y la capa no cambia (`GesturePreview.OverUi` igual).

## 7. Qué necesita el iPhone (no se resuelve con tests)

- Si se siente bien: si el cambio a lento se nota natural o brusco (para decidir la rampa, P5).
- Si se entiende que es el golpe que ganó el punto, y si 0,5 s antes alcanza para ver el swing.
- Si marea o cansa: el largo de la ventana (P4b) y el factor (P2).
- Si los contactos a tono normal en lento suenan raros (P9).
- Si sin indicador se entiende que es automática, o si el botón apagado durante la cámara lenta confunde (P7).

Se observa en una sesión con Rafael después de fusionar e instalar según AGENTS §2 y §8; esta spec no autoriza ninguna instalación.

## 8. Fuera de alcance

Física, `RallyParams`, presets, umbrales, hashes de §5, `BallSimulationHost`, `ClockMap`, `SimClock`, la grabación (qué se graba), el mejor punto (cómo se elige), exportar o compartir video (fuera de alcance, confirmado el 6 dic), los efectos desde eventos (P11), el layout de la tarjeta, textos nuevos, la instalación y cualquier código en esta PR.

## 9. Preguntas para Rafael (sí/no, con recomendación)

Ninguna está aprobada. El RED del PR 6 empieza solo con el sí literal de Rafael a la spec y a estas respuestas.

| # | Pregunta | Recomendación |
|---|---|---|
| P1 | ¿El «golpe final» es el último golpe del que ganó el punto: el tuyo en «Mejor punto» y el del rival en «Rally más largo»? | **Sí.** Es el golpe que decide, y el grabador ya lo distingue sin cambios. |
| P2 | ¿La cámara lenta automática va a 0,5×, el mismo factor del botón? | **Sí.** No agrega una velocidad nueva y ya la aprobaste para el botón. |
| P3 | ¿Empieza 0,5 s (de tiempo grabado) antes del golpe final? | **Sí.** Alcanza para ver el swing y cubre el desfase del evento (§3). Se revisa en el iPhone. |
| P4a | ¿Al cerrarse el punto vuelve a 1× para la congelada y la reacción (en vez de terminar en lento)? | **Sí.** La cola ya es una pausa, y en lento alargaría la repetición sin mostrar juego. |
| P4b | ¿Tope de 2,0 s grabados después del golpe final, aunque el punto tarde más en cerrarse? | **Sí.** Limita lo que se agrega a 2,5 s como máximo. |
| P5 | ¿Cambio de velocidad instantáneo, sin rampa? | **Sí.** Es lo más simple y verificable; la rampa se decide después de verlo en el iPhone. |
| P6 | ¿Manda el botón: si tocas «Cámara lenta», la automática se apaga hasta que termine esa repetición? | **Sí.** Tu elección nunca se pisa. |
| P7 | ¿Sin indicador nuevo en pantalla, y el botón no se enciende solo durante la cámara lenta automática? | **Sí.** No cambia la capa ni sus medidas, y el botón muestra solo lo que elegiste. |
| P8 | ¿La línea `replay` no cambia: `slow` sigue diciendo solo si tocaste el botón? | **Sí.** Sin cambiar la forma de la línea; la versión de la build distingue el resto. |
| P9 | ¿Los contactos suenan igual (una vez, tono normal) y la música sigue al 30 % sin bajar más en la cámara lenta? | **Sí.** Es lo que ya hace la repetición. |
| P10 | ¿La automática va solo con «Ver repetición», y los botones DEV «Repetición 1×» y «Repetición 0,5×» siguen como hoy? | **Sí.** Así los tests de la PR 4 no se tocan. |
| P11 | ¿Los efectos desde eventos (la otra mitad del ítem 6) quedan fuera de la PR 6? | **Sí.** Si se quieren, se especifican aparte. |
| P12 | ¿Si no hay golpe final que anclar (en el búfer no hay ningún golpe del ganador), la repetición va entera a 1×? | **Sí.** Mejor no ralentizar nada que ralentizar un momento equivocado. |

## 10. Reglas de AGENTS que aplican

- §2: un incremento = una rama y una PR; esta PR es solo documentación y **no se fusiona** sin la decisión que corresponda. Implementa Claude con Sonnet; revisión cruzada de Codex en solo lectura; la revisión de Claude no es independiente y se declara. Ante un defecto o sorpresa: registrar y detenerse.
- §3: no se cambian spec, escenarios, umbrales ni criterios para hacer pasar resultados. TDD con `scripts/test.sh` (RED por aserción guardado, luego GREEN); cero tests, XML viejo o errores CS no son éxito. Un solo Unity a la vez. Código e identificadores en inglés y documentación en español. Sin abstracciones fuera de la necesidad inmediata.
- §4: no toca zonas protegidas (timing, contrato, reloj; física P2, solver, `DefaultPreset.json`, SimulationKey).
- §5: los hashes no cambian; el informe lo declara.
- §7 y §8: esta spec no acepta etapas ni autoriza fusiones ni instalaciones. Hoy no hay delegación: los números de §9 son de Rafael.
- No se lee ni se versiona `scripts/device.env`, ni se tocan `scripts/*.sh`.

## 11. Cierre del PR 6 (cuando se implemente)

- Una rama `feat/repeticion-pr6` y una PR con los commits chicos: RED guardado (XML y salida), GREEN y documentación.
- Informe de una página en `docs/reviews/2026-12-XX-repeticion-pr6.md`: qué cambió; puertas con recuentos; `w` medido y la distancia entre el ancla y `PointEnd` en b13; hashes de §5 sin cambio; revisión de Codex y su veredicto; lo que queda para el iPhone (§7).
- Evidencia en `docs/validation/evidence/<fecha>-repeticion-pr6/`.
- Brief de cierre para SC-PM: link de la PR, SHA completo del head probado, puertas, veredicto de la revisión y observaciones abiertas. La fusión sigue §2.
