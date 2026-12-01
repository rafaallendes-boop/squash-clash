# Diagnóstico del fallo (b2) de «Racha de puntos»: solo lectura

- **Fecha:** 1 dic 2026, 12:10 (hora de Chile).
- **Rama y HEAD:** `feat/racha-puntos`, `e758907ad99c3acc21e8c3e30761b936d99bb6ce`.
- **Autor:** Claude Opus 5.5 (`claude-opus-5-5`), en una sesión de solo lectura: no se cambió código, tests, scripts ni la spec.
- **Para:** SC-Lead. Este documento no aprueba nada, no cambia el criterio y no decide el camino.

## Resumen

Con la semilla 9, el partido de (b2) termina **0–7**: el humano no gana ningún punto, ni en los tramos pasivos ni en los tres puntos que juega la Demo. `hud.PointStreak.Best` queda en 0 porque **no hubo puntos del humano que contar**, no porque el código deje de contar cuando se usa la Demo. El código hace lo que pide la spec. Lo que falla es la premisa del escenario: la precondición `Best ≥ 1` supone que la Demo gana algún punto durante «unos puntos», y con esta semilla y esta secuencia eso no ocurre.

## Evidencia usada

1. **Corrida de verificación del verde, 11:56.** `./scripts/test.sh playmode ZPointStreak` dio `RESULT: total=28 passed=27 failed=1 skipped=0` (`Logs/evidence/2026-12-01-racha-puntos/green/racha-green-playmode-summary.txt`). El XML de esa corrida, `green/playmode-results.xml:62-76`, contiene el caso `result="Failed"`, que empezó a las 14:56:17Z. El mensaje es `the match must include a human point / Expected: greater than or equal to 1 / But was: 0`, en `ZPointStreakRecordsTests.cs:168`. La salida del test no contiene datos punto por punto: solo hay tres líneas de arranque (`:77-80`).
2. **Las métricas de esa corrida ya no existen.** Cada test borra su archivo de métricas en el teardown: `PlayModeTestWorld.ClearApp` guarda `Metrics.CurrentFilePath` y lo borra (`Assets/SquashClash/Tests/PlayMode/PlayModeTestWorld.cs:10-13`). En `~/Library/Application Support/Rafael Allendes/Squash Clash/metrics/` no quedó ningún archivo de las 11:56.
3. **Una corrida nueva de ese test, con el lock.** Esperé el lock, ocupado por otra sesión, de 12:02:56 a 12:03:36. Comprobé que no hubiera ningún Unity vivo con `pgrep -f "[U]nity.app/Contents/MacOS/Unity"`. Después corrí:
   `./scripts/test.sh playmode DemoUsedMidMatchPreventsStoringAndAnnouncingThePointStreak`
   - Resultado: `RESULT: total=1 passed=0 failed=1 skipped=0`, con el mismo mensaje (`But was: 0`, `:168`). El caso empezó a las 15:03:43Z y duró 2,27 s.
   - Solté el lock a las 12:03:46; al final el lock queda libre.
   - Para no perder las métricas que el juego **ya escribe**, un proceso externo de la sesión creaba un enlace duro de cada `metrics-*.jsonl` nuevo en el scratchpad. No agregué `Debug.Log` ni cambié ningún archivo.
   - El archivo del test es `metrics-20261201T150344380-daa24dbcd7a04cfea2c99a743bf91f64.jsonl` (683 líneas, SHA-256 `0d9a743dadd988437dfa86a66e9184cad347054628b54b0ef17117ba7d34bc1a`). Es temporal y no se versiona; las citas van abajo.
   - Esta corrida sobrescribió `Logs/playmode-results.xml` y `Logs/playmode.log`. El XML y el resumen de las 11:56 siguen intactos en `Logs/evidence/2026-12-01-racha-puntos/green/`.

## 1. ¿Gana el humano algún punto? Quién juega cada tramo

**No.** Estas son las líneas `rally-point` (`RallyDirector.cs:639-646`) y `point-end` (`UserMetrics.cs:70`) del archivo capturado. El número de la izquierda es la línea del `.jsonl`.

| Punto | Línea `rally-point` / `point-end` | Tramo (`autopilot`) | Saca | Ganador | Golpes | Recepción | Marcador H–R |
|---|---|---|---|---|---|---|---|
| 1 | 21 / 22 | pasivo (`false`) | Human | Rival | 1 | NoSwing | 0–1 |
| 2 | 333 / 334 | Demo (`true`) | Rival | Rival | 60 | Air | 0–2 |
| 3 | 536 / 537 | Demo (`true`) | Rival | Rival | 38 | Air | 0–3 |
| 4 | 658 / 659 | Demo (`true`) | Rival | Rival | 22 | Late | 0–4 |
| 5 | 665 / 666 | pasivo (`false`) | Rival | Rival | 0 | NoSwing | 0–5 |
| 6 | 672 / 673 | pasivo (`false`) | Rival | Rival | 0 | NoSwing | 0–6 |
| 7 | 679 / 680 | pasivo (`false`) | Rival | Rival | 0 | NoSwing | 0–7, `matchOver=true` |

- Línea 681, `match-end`: `"result":"loss","humanPoints":0,"rivalPoints":7`.
- Línea 13, `match-start`: `"difficulty":"Medium"`. La semilla es 9 en todas las líneas `rally-point` (`"seed":9`).
- **Tramos tal como los arma el test:**
  - Pasivo: solo el punto 1. `Drive` hasta `PointsPlayed >= 1` (`ZPointStreakRecordsTests.cs:159`), y luego `ToggleDemo` (`:160`).
  - Demo: los puntos 2 a 4, hasta `PointsPlayed >= 4` (`:162`). Luego `ToggleDemo` otra vez (`:164`).
  - Pasivo: los puntos 5 a 7, hasta `MatchOver` (`:166`, `:123`).
- **Cifras:** el humano gana 0 puntos (0 en el tramo pasivo, 0 con la Demo y 0 de nuevo en el pasivo) y el rival gana 7. La Demo pierde tres rallies largos, de 60, 38 y 22 golpes.
- Las dos corridas, la de las 11:56 y la de las 12:03, dieron el mismo `Best = 0`. Solo de la segunda hay detalle punto por punto.

## 2. ¿Por qué queda `Best` en 0?

Porque **el humano no ganó puntos**. El código nuevo no deja de contar cuando hubo Demo:

- `TrackMatch` corre en cada `Refresh` (`RallyHud.cs:565`). Llama a `PointStreak.OnPoint(point.Winner)` en cada punto nuevo, sin mirar `Autopilot` (`RallyHud.cs:499-507`). `autopilotSeen` solo se marca (`:498`) y no corta el conteo. Solo lo reinician el fin del partido, salir o la revancha (`:485-491`).
- `PointStreak.OnPoint` suma solo cuando gana `Human`, y pone `Current` en 0 cuando gana `Rival` (`Assets/SquashClash/Core/Rally/PointStreak.cs:13-25`). Con siete puntos del rival, `Best` no puede pasar de 0.
- La Demo y el autopiloto solo cierran la escritura: `MenuMatch&&!autopilotSeen&&!rally.Autopilot?PersonalRecords.Apply(summary):null` (`RallyHud.cs:587`). `Apply` escribe la clave solo si `match.PointStreak>BestPointStreak` (`PersonalRecords.cs:73-75`).
- `Drive` llama a `Refresh` en cada paso (`ZFirstRunFixture.cs:86-91`). Además, ningún `Refresh` puede saltarse un punto, porque entre dos puntos siempre hay `PointOver` (spec `:222`). Por eso el conteo no pierde puntos.
- Es lo que pide la spec `2d1bafb`:
  - §3.3: «El ayudante **cuenta** igual en esos casos, pero lo que cuenta no se escribe; los tests de (b) se apoyan en eso para que su oráculo no sea vacío» (`docs/superpowers/specs/2026-12-01-racha-puntos.md:218`).
  - §3.6, fila «Autopiloto desde el inicio, o Demo encendida en algún momento»: cuenta «sí (en memoria)», escribe «no» y anuncia «no» (`:259`).

## 3. ¿El test es fiel a (b2)?

**El test es fiel al texto de (b2), pero la premisa de (b2) no se cumple en este escenario.**

- Esto dice (b2), en `:325-330`, sin cambios en `345fdad`:
  - «Partido de menú con el humano pasivo y la Demo encendida a mitad: `hud.ToggleDemo()` después del primer punto; otra vez `hud.ToggleDemo()` unos puntos después; `Drive` hasta `MatchOver` y mostrar la tarjeta. Precondición: `hud.PointStreak.Best ≥ 1`. Además, `match-result-record` no muestra «Racha de puntos».»
  - El propósito, en (b), `:323`: «La precondición sobre `hud.PointStreak.Best` hace que el oráculo no sea vacío: el conteo vio la racha, pero no se escribió.»
- El test hace eso al pie de la letra:
  - primer toggle tras el punto 1 (`:159-161`);
  - segundo toggle tras el punto 4, que son «unos puntos» (`:162-165`);
  - `MatchOver` y la tarjeta (`:166`, `:121-127`);
  - precondición `Best ≥ 1` (`:168`);
  - clave ausente (`:169`) y sin «Racha de puntos» en la tarjeta (`:170`).
- La aprobación `345fdad` (§10, `:523`) aprobó «(a)–(f) y la guarda G1 tal como están en `2d1bafb`». El diff de `345fdad` solo toca §10, así que (b2) es el mismo texto.
- **El hueco está en que la spec da por hecho un resultado de juego que no fija.** La precondición `Best ≥ 1` requiere que la Demo gane al menos un punto en el tramo encendido. (b2) no nombra la semilla: el test la toma de `StartMenuMatch` (`:114`). Tampoco dice cuántos puntos dura la Demo («unos puntos») ni garantiza que gane alguno. Con la semilla 9 y la Demo en los puntos 2 a 4, no gana ninguno.
- La precondición es necesaria para (b2). Con `Best = 0`, `Apply` tampoco escribiría la clave (`PersonalRecords.cs:73`; spec `:200`). Las aserciones `:169-170` pasarían aunque la puerta no existiera, y el oráculo quedaría vacío. Por eso el fallo de `:168` es una señal correcta: el escenario no prueba lo que (b2) quiere probar.
- **Sobre el RED (`ffb6c50`):** en el RED, (b2) falló por la misma aserción con `But was: 0` (`docs/validation/evidence/2026-12-01-racha-puntos/red/playmode-results.xml:78-82`). Ese rojo se atribuyó al esqueleto sin conteo, pero el escenario tampoco tenía puntos del humano. El RED de (b2) no distinguía entre «falta el código» y «falta la premisa». (b1) sí: pasó a verde con el código (informe `docs/reviews/2026-12-01-racha-puntos.md:14`).
- *Hipótesis, sin verificar:* en (b1), la Demo juega desde el punto 1, en el que saca el humano. En (b2), la Demo empieza recibiendo el saque del rival en los tres puntos. Puede explicar la diferencia, pero no lo medí.

## 4. Caminos sin cambiar el criterio

El criterio (b2) se conserva en todos los caminos: Demo a mitad, precondición `Best ≥ 1`, clave ausente y sin anuncio. **Se descarta «corregir el código»:** el conteo es correcto, y hacer que `Best` llegue a 1 sin puntos del humano sería contar mal.

**A. Ajustar la secuencia del test para que se dé la premisa (semilla 9).**
- Dejar la Demo encendida hasta que el humano gane un punto (por ejemplo, `Drive` hasta `rally.HumanPoints >= 1` o `hud.PointStreak.Best >= 1`). Después, apagarla y afirmar que el partido no terminó (`Phase != MatchOver`) antes de seguir pasivo hasta `MatchOver`.
- Cabe en «otra vez `hud.ToggleDemo()` unos puntos después».
- *Riesgos:*
  - No sé si con la semilla 9 la Demo gana algún punto antes del final. Quedan 3 puntos al rival tras el punto 4.
  - Si la Demo solo gana en el punto que cierra el partido, o si sigue encendida en `MatchOver`, la puerta se cerraría por `!rally.Autopilot` y no por `autopilotSeen` (`RallyHud.cs:587`). Eso debilita el test, y la aserción de «no terminado» al apagar es obligatoria.
  - Hay que volver a mostrar el RED del test ajustado sobre el esqueleto `fd926cd`, y mostrar que el rojo viene de la precondición.

**B. Cambiar la semilla solo del escenario de (b2).**
- Usar una semilla con la que la Demo gane al menos un punto antes de apagarse, sin tocar G1, (b1) ni el resto, que siguen con la 9.
- *Riesgos:*
  - Elegir una semilla «para que pase» se parece a cambiar el escenario para obtener un Pass (AGENTS §3). Necesita el visto bueno explícito de SC-Lead y una regla escrita antes de buscarla, por ejemplo «la primera semilla ≥ 10 donde la Demo gana en los puntos 2–4».
  - Encontrarla cuesta corridas de Unity.
  - La semilla nueva puede quedar desfasada si cambian el rival o `RallyParams`.

**C. Aclarar el texto de (b2) en la spec, sin cambiar lo que exige.**
- SC-Lead precisa «unos puntos después» como «después de que la Demo haya ganado al menos un punto, con el partido aún sin terminar». También precisa la semilla, la 9 u otra según A o B.
- Es lo que ya supone la precondición: hacerla explícita no la relaja.
- *Riesgos:*
  - Hay que tocar la spec aprobada, así que necesita su registro de aprobación.
  - No resuelve nada sin A o B: solo deja escrito cuál de los dos se aplica.

**Recomendación para SC-Lead: C + A.**
1. Aclarar en la spec que la Demo queda encendida hasta que gane un punto y se apaga antes de `MatchOver`.
2. Ajustar el test con la semilla 9 según eso.
3. Correr el RED sobre `fd926cd` y el verde sobre el head, cada uno una vez.

Si con la semilla 9 la Demo no gana ningún punto antes del final, se registra, se para y se pasa a B, con la regla de elección de semilla aprobada antes de buscarla. Mientras SC-Lead no decida, (b2) sigue en rojo y la rama no se fusiona.
