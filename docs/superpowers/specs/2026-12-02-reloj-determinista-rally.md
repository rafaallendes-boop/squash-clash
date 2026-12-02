# Reloj determinista del rally (camino B) y motivo visible de un `Began` rechazado (D3)

2 dic 2026. Base `main` `8673d65` (#135). Plan del 2 dic, aprobado por Rafael el 1 dic a las 22:37: «Reloj determinista del rally (B, diagnóstico 4a0c940), con Codex, AutoQA mvp y en una PR aparte. D3 va incluido; D4 solo si D3 lo justifica». Autor: Claude Opus. Implementa **Codex**, dueño de la zona (AGENTS §4); la revisión cruzada es de Claude.

Fuentes:
- **[Desvío]** `docs/reviews/2026-12-01-reaccion-punto-desvio-diagnostico.md` (`4a0c940`, rama `origin/diag/reaccion-desvio`).
- **[Began]** `docs/reviews/2026-12-01-entrena-zboastpreview-diagnostico.md` (`b95a3df`; está en `main`).

Todas las citas son `archivo:línea` sobre `8673d65`. Rutas cortas: `Shot.cs` = `Runtime/Ball/BallSimulationHost.Shot.cs`; `Host.cs` = `Runtime/Ball/BallSimulationHost.cs`; `RallyDirector.cs` = `Runtime/Rally/RallyDirector.cs`; `ShotController.cs`, `GesturePreview.cs` y `GesturePreview.M24.cs` en `Runtime/Shot/`; `TouchInputAdapter.cs` en `Runtime/Input/`; `ClockMap.cs` en `Core/Shot/`; `SimClock.cs` en `Core/Simulation/`; tests en `Tests/PlayMode/`. Todas cuelgan de `Assets/SquashClash/`. Las líneas del diagnóstico [Desvío] siguen valiendo: entre `1e856c2` y `8673d65` no cambió ninguno de los archivos del reloj.

**Cómo se verificaron los números.** No se corrió Unity. Las cifras marcadas **[réplica]** salen de reproducir en Python (dobles IEEE) las expresiones citadas de `RallyDirector`, `SimClock` y `ClockMap`. La réplica da los mismos valores que la tabla de [Desvío] §1. Son un cálculo, no una prueba: la prueba la dan los criterios de §5.

## 1. Contexto y causa raíz

### 1.1 Dónde se ancla el reloj

- Cada lanzamiento fija `LaunchRealTime=ObservedRealTime=Time.realtimeSinceStartupAsDouble` (`Shot.cs:52`) y abre allí el `ClockMap` (`Shot.cs:53`).
- Después, `Host.Advance(delta)` (`Host.cs:84-85`) solo suma, `ObservedRealTime+delta`, y `Update` toma `Max(ObservedRealTime, realtimeSinceStartup)` (`Host.cs:83`, `Shot.cs:61`).
- `RallyDirector.Tick` obtiene el tiempo transcurrido restando dos horas absolutas: `elapsed=ObservedRealTime-lastObserved` (`RallyDirector.cs:388`).

**Por qué depende de la binada.** En coma flotante, `fl(O+d)−O` es `d` redondeado a la grilla de la potencia de dos (*binada*) donde está `O`. Con `StepReal = 1/120/0,65 = 1/78` s (`DefaultPreset.json:95-96`, `:107-108`), ese valor queda un pelo arriba o abajo de un paso exacto, **siempre hacia el mismo lado dentro de la binada**. Cambia de lado al pasar a otra.

### 1.2 Las comparaciones sin tolerancia

| # | Dónde | Comparación | Efecto |
|---|---|---|---|
| F1 | `RallyDirector.cs:419-420` | `bodyCarry+=elapsed·Tempo·StepHz; steps=(int)bodyCarry` | Con 1−ε, el primer paso da 0 y los cuerpos van **un paso atrás** en todo el regreso |
| F2 | `RallyDirector.cs:618-619` | `waited+=elapsed; waited>=WaitBetweenPoints` | 2,5 s y 3 s (`RallyParams.cs:32`, `:46`) son 195 y 234 pasos exactos: el saque sale ahí o un paso después. 1,6 s (`RallyParams.cs:28`) son 124,8 pasos y no caen en el filo |
| F3 | `RallyDirector.cs:455-456` | `ObservedRealTime>=release`, con `release=target+Δ+latencia` y `target` de `ClockMap.TrySimToReal` (`ClockMap.cs:88-105`) | Con Δ=0 y latencia 0, el disparo del piloto automático cae en el borde de un paso |

**F1 y F2 [réplica]** (vuelo previo de 100 pasos): pasos de pausa y atraso de los cuerpos según el ancla.

| Ancla (s) | Pausa 0,5 s | Pausa 2,5 s | Pausa 3 s | Cuerpos |
|---|---|---|---|---|
| 9,3 · 45 · 100 · 300 · 3 000 · 5 000 · 10 000 · 50 000 | 40 | 196 | 235 | 1 paso atrás |
| 20 · 200 · 600 · 1 500 · 100 000 | 39 | 195 | 234 | al día |
| 13,7 (cruza 16 s: mezcla las dos filas) | 40 | 195 | 234 | al día después de cruzar |

**F3 queda aislado, con una precisión sobre [Desvío].** [Desvío] §1 lo dio como mecanismo probable, sin aislarlo. [réplica]: el disparo sale **un paso tarde solo con anclas menores que ~5 s** y con algunos T* (por ejemplo, ancla 0,5033 s y T*=71, o 0,8205 s y T*=222; el T* adverso más corto fue 71). Con anclas de 8 s o más no apareció en 12 000 casos (anclas de 8 s a 262 144 s). La causa es que la interpolación de `ClockMap.cs:99` puede quedar un ulp por encima de la última observación. Encaja con el síntoma del Rally de [Desvío] si ese lanzamiento ocurrió a menos de ~5 s de `realtimeSinceStartup`; la hora de ~8–16 s de ese diagnóstico se infirió del arranque del proceso, no se midió. **No está demostrado que sea esa la causa de aquel rojo.** Si el criterio (b) muestra otra divergencia, se registra y se detiene (§5).

### 1.3 Alcance del daño

- En el juego real no se nota: los cuadros no duran pasos exactos, así que casi nunca se cae en un filo. El piloto automático solo se usa en la demo DEV y en tests.
- Lo que sí rompe es la comparación entre dos corridas en PlayMode, también la de `main`. `ZPointReactionPoseTests` lo rodea esperando la misma binada (`ZPointReactionPoseTests.cs:402-413`).

## 2. Diseño de B

### 2.1 Opciones y elección

| Opción | Qué es | Veredicto |
|---|---|---|
| O1 | Tolerancia de `NormalizePosition` sobre el `elapsed` de hoy | **No alcanza** para F1/F2. Su margen es 4·ε·escala (`ClockMap.cs:121-131`), pensado para una resta; aquí se acumulan ~200 errores del mismo signo. [réplica]: la pausa de 2,5 s sigue dando 196 con anclas 45, 100, 300, 3 000, 5 000, 10 000 y 20 000. Un margen fijo de 1e-9 paso sobre el `elapsed` de hoy también falla desde ~3 000 s |
| O2 | Anclar `ObservedRealTime`/`LaunchRealTime` a un origen relativo | **No.** El toque llega en hora absoluta (`e.time`, `TouchInputAdapter.cs:66`) y se compara con esas propiedades (`ShotController.cs:250`). Cambia el contrato de contacto y 145 líneas de 29 archivos de tests que las leen, incluido el driver de AutoQA (`Tests/AutoQA/DeterministicDriver.cs:37`), y los tests no se pueden tocar. Además, sin tolerancia no quita el filo |
| O3 | Contar la pausa en pasos enteros | **No.** Con la pelota muerta el host no avanza pasos (`Host.cs:90`): habría que crear otro acumulador, y 1,6 s dejaría de ser 1,6 s (125 pasos = 1,603 s) |
| **O4** | **Segundo valor relativo al lado del absoluto, más la tolerancia que `SimClock` ya usa** | **Elegida** |

**Por qué O4.** Quita la causa (la resta de horas absolutas) sin tocar ni una hora del contrato de contacto. [réplica]: con 1 200 largos de vuelo distintos, las pausas dan **siempre** 39, 125, 195 y 234 pasos y los cuerpos **siempre** van al día. Las dos partes hacen falta: con solo el valor relativo el resultado ya no depende de la hora, pero sí del largo del vuelo (2,5 s da 196 en 1 058 de los 1 200 y 195 en 142).

### 2.2 Cambios

**B1. `BallSimulationHost`: tiempo observado desde el lanzamiento.** Propiedad de solo lectura `ObservedElapsed` (segundos reales):
- 0 en cada `BeginShotLaunch` (`Shot.cs:52`), antes del evento `Launched`;
- en `ObserveClock` (`Shot.cs:61`): por avance manual, `ObservedElapsed+delta`; por `Update`, `Max(ObservedElapsed, ObservedRealTime-LaunchRealTime)`.

`ObservedRealTime`, `LaunchRealTime`, `ClockMap` y su anclaje quedan como están. `ObservedElapsed` corre igual que `ObservedRealTime` también en pausa; quien la ignora sigue siendo el director (`RallyDirector.cs:388`). Es un dato derivado, no otro reloj de simulación.

**B2. `RallyDirector`: F1 y F2.**
- `elapsed` (`:388`) y `lastObserved` (`:47`, `:333`, `:353`) pasan a `host.ObservedElapsed`. Se conservan la regla de pausa y el `Max(0,…)`.
- F1 (`:419-420`): `steps=(int)Math.Floor(bodyCarry+ε); bodyCarry=Math.Max(0,bodyCarry-steps)`, con el mismo tope de `StepHz`.
- F2 (`:619`): `waited + ε/(Tempo·StepHz) >= WaitBetweenPoints`.
- `ε` = **1e-9 de paso**, el mismo valor y la misma forma de `SimClock.Advance` (`SimClock.cs:49-50`). Se le pone nombre allí (`SimClock.StepEpsilon`), sin cambiar el valor ni el resultado de `Advance`, para que haya un solo número. Equivale a 12,8 picosegundos: no es una ventana de juego ni un umbral de timing.
- El resto de los usos de `waited` (`:96`, `:101`, `:161`, `:597`, `:615`) no cambia.

**B3. `ClockMap`: F3.** Método nuevo `Reached(double nowReal, double atReal)`:
- verdadero si `nowReal>=atReal` (la comparación de hoy);
- si no, verdadero solo si el tramo de `nowReal` no está en pausa, ambas horas se mapean con `TryRealToSim` y la posición normalizada de `nowReal` es mayor o igual que la de `atReal`.

Solo puede adelantar el disparo cuando la diferencia es de redondeo; nunca lo atrasa, y en pausa, huecos o fuera del mapa queda la regla de hoy. No agrega tolerancia: usa la que `TryRealToSim` ya aplica (`ClockMap.cs:85`). `RallyDirector.cs:456` pasa a `host.ClockMap.Reached(host.ObservedRealTime,release)`. La orden encolada (`:458-460`) no cambia.

**B4. Punto de inyección de la hora del lanzamiento.** `BallSimulationHost.ReadRealTime` (`Func<double>`, por defecto `()=>Time.realtimeSinceStartupAsDouble`, mismo nombre y forma que `TouchInputAdapter.cs:28`). La usan `Shot.cs:52` y la hora de presentación del plan, `ShotController.cs:158`. Las dos deben salir de la misma fuente: con un ancla menor que la hora real, el plan quedaría presentado después de la suelta (`ContactContract.cs:54`, `:73`). Nunca se asigna en producción. `Update` (`Host.cs:83`) no se toca.

### 2.3 ¿Cambia algo perceptible?

**No.** En el juego, con cuadros de duración variable, el cambio está en el último bit de una suma y en 12,8 ps. Avanzando a pasos exactos (tests y captura), el saque tras 2,5 o 3 s sale siempre en el paso 195 o 234, y el regreso deja de ir un paso (12,8 ms) atrás: son valores que hoy ya aparecen en la mitad de las binadas. No cambian `RallyParams`, presets, hashes, SimulationKey ni N2.

### 2.4 Lo que B no promete

Los números reales de un golpe siguen llevando la hora absoluta y pueden diferir en el último bit entre corridas: `DeltaMs` ~1e-10 en vez de 0 y, con Δ=0, la marca `Scheduled` de `ShotRecord` (`ContactContract.cs:100`), que se decide entre dos cálculos de la misma hora. El **paso de contacto es el mismo** por las dos ramas (`:105` y `:114-115`). Por eso (b) compara el estado de la simulación y no esas métricas.

## 3. D3: motivo visible de un `Began` rechazado

**Qué falta hoy.** `AuditM24Input` encola `m24-input-filtered` con el motivo (`GesturePreview.M24.cs:140-149`), pero `ClearApp` borra el archivo de métricas tras cada test. Además, al leerlo para esta spec aparecieron dos huecos que [Began] §d no recogía: **R3 no se audita en absoluto** (`GesturePreview.cs:78` cancela y sale sin línea), y en R2 el adaptador reúne `canceledBefore`, el bloqueo de UI y el contacto suprimido en un mismo texto, `suppressed-ui-or-contact` (`TouchInputAdapter.cs:78`). Dejar visible solo esa línea no distinguiría R1–R3.

**Qué se agrega.** Una línea de consola, **solo en el editor** (`#if UNITY_EDITOR`) y solo para `Began`, con `Debug.Log` (no es advertencia ni error). La consola de cada test queda en el `<output>` de `Logs/playmode-results.xml`, que es evidencia que sí se conserva.

| Dónde | Motivo que escribe |
|---|---|
| `GesturePreview.cs:78`, antes de `CancelSystem`, si el `sample` es `Began` | `context-changed` |
| `GesturePreview.cs:82-83` | el `reason` de `CanBegin` (`outside-reception`, `attempt-consumed`, `unsupported-backend`) |
| Segundo suscriptor de `SampleFiltered` (`GesturePreview.cs:60`), si el `sample` es `Began` | el motivo del adaptador, tal cual |

Formato, una sola línea (los números con `"R"` e `InvariantCulture`):

`[SquashClash] Began rechazado motivo=… evento=… lanzamiento=… ulps=… observado=… canceladoAntes=… foco=… pausaApp=… relojEnPausa=… reanudar=… touchId=…`

`ulps` = (`evento`−`lanzamiento`) medido en ulps de `lanzamiento`, con signo. Para `canceladoAntes`, `foco` y `pausaApp` se agregan a `TouchInputAdapter` tres propiedades de solo lectura. No cambian decisiones, textos de motivo existentes, líneas de métricas ni su cantidad (`M24PreviewTests.cs:134-140` y `ZBoastPreviewTests.cs:122` las afirman). No se tocan `M24Model`, `GesturePreview.M24.cs` ni `PlayModeTestWorld`.

**Cómo se lee.** En el XML, dentro del test que falló:

| Línea | Lectura |
|---|---|
| `motivo=outside-reception` y `ulps<0` | **R1**. Desvío menor que 1 µs: redondeo del ida y vuelta del offset de Input System. Mayor: el offset se refrescó entre encolar y despachar. Son dos casos de R1 (guía de lectura, no un umbral del juego) |
| `motivo=outside-reception` y `ulps>=0` | Recepción ya cerrada (`closedAt`, `ShotController.cs:250`): causa nueva, no es R1 |
| `focus`, `pause`, o `suppressed-ui-or-contact` con `evento<canceladoAntes` | **R2** |
| `context-changed` | **R3**; `relojEnPausa` y `reanudar` dicen cuál |
| Ninguna línea y `M24` null | El evento no llegó al adaptador: **R0**, que [Began] no listaba |

**D4 queda condicionado.** No se implementa en esta PR. Solo se propone, con encargo y revisión propios, si una corrida guarda una línea **R1** en un test que falló por este síntoma. R0, R2, R3 o «sin más fallos» no lo justifican.

## 4. Alcance

**Entra, en una sola PR:** B1–B4, D3 y sus tests nuevos. Archivos de runtime: `Shot.cs`, `RallyDirector.cs`, `ClockMap.cs`, `SimClock.cs` (solo el nombre de la constante), `ShotController.cs` (solo `:158`), `GesturePreview.cs` y `TouchInputAdapter.cs` (solo propiedades de lectura).

**No entra:**
- D4; `CanBegin` (`ShotController.cs:250`) y `ContactContract`.
- Las otras restas de `ObservedRealTime`: el cierre de recepción (`RallyDirector.cs:489-490`) y el historial de rollback (`Shot.cs:78`). Con `rollback.historyMs` 250 (`DefaultPreset.json:467-468`) son 19,5 pasos y no caen en el filo. Ver P3.
- `TickVolleySwitch` (`ShotController.cs:192`) y los relojes de vistas: no deciden simulación.
- Quitar la espera A2 de `ZPointReactionPoseTests` o subir su σ.
- Tests existentes, oráculos, tolerancias de tests, `scripts/*.sh`, `scripts/device.env`, N2, `RallyParams`, presets y hashes.

## 5. Criterios de aceptación

Los tests son nuevos: PlayMode `ZRallyClockDeterminismTests` y `ZBeganRejectionLogTests`; EditMode, casos nuevos en un archivo nuevo para `ClockMap.Reached`. Las listas de anclas y semillas de abajo quedan **predeclaradas**; no se cambian después de ver resultados. Si una ancla no muestra divergencia en el RED, se reporta así.

**(a) RED antes de implementar.** Primer commit: tests y un esqueleto que compila y conserva la conducta de hoy (`ReadRealTime` conectado; `ObservedElapsed` = `ObservedRealTime-LaunchRealTime`; `Reached` = `nowReal>=atReal`; D3 sin línea). Fallan por aserción al menos (b) en Partido, (c), (d), (e) y (i). Se corre y se guarda antes de implementar. Los demás criterios son guardas y pueden pasar en el RED; el README dice cuáles.

**(b) Misma simulación con cualquier ancla.** Con avance manual de `StepReal` y el arnés ya usado (componentes deshabilitados, semilla fija, `RandomStyles=false`, estilo Fondista, nivel Fácil), la traza por paso es **idéntica** para estas anclas constantes en todos los lanzamientos: 0,5033; 3,034; 9,3; 13,7; 45; 100; 200; 300; 600; 3 000; 65 530 y 100 000 s; y para un ancla continua, donde cada lanzamiento parte del `ObservedRealTime` del anterior, desde 9,3 s. Casos: Partido entero (semilla 3) y Rally de ≥ 3 puntos (semilla 5), cada uno con σ=0 y σ=25.
- La traza lleva paso, `LaunchId`, fase, posiciones de ambos con `"R"` y marcador, más el paso, el ganador y la causa de cada `PointEnded` y el paso de cada `RallyStarted`.
- No es vacía: Partido terminado; en el Rally, un punto ganado por cada lado.
- Todas las anclas corren en un mismo test y proceso; no se espera ninguna binada.

**(c) Pausa exacta.** Para todas las anclas de (b), la cantidad de `Tick` desde el siguiente al que cierra el punto hasta el que lanza el próximo, inclusive, es 195 (2,5 s), 234 (saque humano, 3 s) y 125 (1,6 s). También 39 con `RestartSeconds=.5`.

**(d) Cuerpos al día.** En Rally (en Partido los cuerpos se teletransportan al cuadro), con la pelota muerta, cada `Advance(StepReal)`+`Tick` avanza exactamente un paso de cuerpo. Se compara con un `PlayerBody` clonado al quedar muerta la pelota, para todas las anclas.

**(e) Disparo del piloto.** EditMode, sobre `ClockMap` real marcado paso a paso: para todo T* entero de 20 a 260 y las 4 096 anclas `0,5+i·0,0011` (i=0…4095), `Reached(observado, TrySimToReal(T*))` es falso en T*−1 y verdadero en T*. [réplica]: la regla de hoy falla, por ejemplo, con T*=71, 100, 121 y 225. Las anclas no son diádicas a propósito: las diádicas no muestran el defecto.

**(f) `Reached` no cambia lo demás.** EditMode: falso si falta medio paso o más; igual a `nowReal>=atReal` en pausa, con un hueco por pasos descartados, antes del primer tramo y con una hora no finita; con cámara lenta 0,5 respeta la tasa.

**(g) El contrato no se mueve.** Con `ReadRealTime` por defecto, `LaunchRealTime` y `ObservedRealTime` toman los mismos valores que hoy y `ObservedElapsed` vale 0 en el evento `Launched`. Por `Update`, `ObservedElapsed==ObservedRealTime-LaunchRealTime` y es monótono. En pausa, `waited` y los cuerpos no avanzan. La revisión comprueba en el diff que `ClockMap.Begin`, `Mark`, `TryRealToSim`, `TrySimToReal` y `NormalizePosition`, `SimClock.Advance`, `ContactContract` y `CanBegin` no cambian (salvo el nombre de la constante en `SimClock`).

**(h) Nada existente cambia.** El diff de `Tests/` solo agrega archivos. EditMode y PlayMode completos en verde, con los hashes de AGENTS §5 iguales.

**(i) D3 distingue los casos.** PlayMode, capturando `Application.logMessageReceived` y afirmando sobre la lista: un `Began` un ulp antes de `LaunchRealTime` escribe **una** línea con `outside-reception` y `ulps=-1`; uno 5 ms antes, con `ulps` negativo y grande; uno tras cerrar la recepción, con `ulps>=0`; uno anterior a `canceladoAntes` y otro con reloj en pausa escriben R2 y R3. El ulp exacto se entrega llamando a `GesturePreview.OnSample` por reflexión (precedente: `ZServeTests.cs:117`) y no por la cola de Input System, cuyo redondeo es lo que se investiga.

**(j) D3 no molesta.** Un `Began` aceptado, `Moved` y `Ended` no escriben la línea. La cantidad y el contenido de las métricas no cambian con D3. El texto no existe fuera de `UNITY_EDITOR` (revisión del diff).

**(k) Experimento de determinismo, separado del gate.** Sobre el head final: 5 procesos de Unity de `scripts/test.sh playmode ZRallyClockDeterminism` y 3 de `scripts/test.sh playmode ZPointReactionPose`. Se declara como experimento **antes** de correrlo y se reporta cada corrida con su resultado, sin descartar ninguna. Un rojo detiene la entrega y se registra; no se repite hasta que pase. Un verde aquí no reemplaza el gate.

**(l) Si queda otra divergencia.** Si (b) sigue en rojo tras B1–B3, se registra el primer paso divergente y su campo y **se detiene** (AGENTS §2). No se quitan anclas, campos ni semillas, no se agrega tolerancia y no se amplía el alcance.

## 6. Puertas y evidencia

Sobre el head final, un solo Unity a la vez, en el Mac del PO:
1. `scripts/test.sh editmode` completo.
2. `scripts/test.sh playmode` completo (gate oficial).
3. `scripts/check-release.sh`.
4. `scripts/autoqa.sh mvp`, **obligatorio** porque toca timing: PASS/0/nivel 1. AutoQA no usa `RallyDirector`; sí el host, `ClockMap` y el contrato, así que aquí comprueba que no cambiaron. Si SC-Lead lo pide, también `--suite volley` (P4).

Evidencia del RED versionada en `docs/validation/evidence/2026-12-02-reloj-determinista/red/`: **solo `README.md` y los XML** (`editmode-results.xml`, `playmode-results.xml`), **nunca `.log`**. El README lleva head, comandos, recuentos, errores CS (0) y qué aserciones fallaron. Lo demás queda en `Logs/evidence/` (ignorado). Informe de una página en `docs/reviews/`.

No hay instalación propia: no se ve en el iPhone. Entra en la próxima build con ventana coordinada (AGENTS §8).

## 7. Reglas de AGENTS.md que aplican

- **§2:** Codex implementa y Claude revisa; una rama y una PR; merge commit con segundo padre = head aprobado; ante un defecto o sorpresa, registrar y detenerse; informe de una página; límite de créditos.
- **§3:** no modificar criterios ni umbrales para pasar; una sola autoridad de la pelota (`ObservedElapsed` solo observa); TDD con RED por aserción; experimentos separados de la regresión; AutoQA obligatorio; gate de PlayMode en el Mac; un solo Unity; código y commits en inglés, documentación en español; sin abstracciones de más; no versionar logs ni `device.env`.
- **§4:** timing, contrato de contacto y reloj son de Codex. Física P2, solver, M2-4, `DefaultPreset.json` y SimulationKey no se tocan (ver P2 para M2-4).
- **§5:** los hashes no cambian; si alguno cambia, es defecto y se detiene.
- **§7:** la fusión sigue la autonomía del 22 nov; nada de esto acepta etapas, cambia `pullFullMm` ni promueve P0-calib-1.
- **§8:** instalaciones, solo con ventana.

## 8. Preguntas para SC-Lead

**P1. ¿Se acepta el punto de inyección `ReadRealTime` (B4)?** (i) Sí: anclas predeclaradas en un solo proceso. (ii) No: esperar binadas reales, que es lento, no alcanza las de miles de segundos y no da un RED confiable.
- *Recomendación:* **(i)**; hay precedente en `TouchInputAdapter.cs:28` y producción no lo asigna.

**P2. ¿D3 en `GesturePreview.cs` está cubierto por la aprobación del 1 dic, siendo M2-4 zona reservada (AGENTS §4)?** (i) Sí: es solo observación y no toca `M24Model` ni `GesturePreview.M24.cs`. (ii) Pedir el sí de Rafael aparte.
- *Recomendación:* **(i)**, con SC-Lead dejándolo escrito en la PR: «D3 va incluido» lo aprobó Rafael.

**P3. ¿Se corrigen también el cierre de recepción y el historial de rollback (`RallyDirector.cs:490`, `Shot.cs:78`)?** (i) No, se registran. (ii) Sí, en esta PR.
- *Recomendación:* **(i)**; con 250 ms no caen en el filo, y tocan la ventana humana y el rollback sin un RED que lo pida.

**P4. ¿AutoQA solo `mvp` o también `--suite volley`?** (i) Solo `mvp`, como pide el plan. (ii) Ambas.
- *Recomendación:* **(ii)**; cuesta una corrida y cubre host y `ClockMap` también en la volea.

**P5. ¿Se busca activamente el NRE para decidir D4?** (i) No: D3 queda puesto y se espera. (ii) Un experimento declarado de N corridas de `playmode ZBoastPreview`, fuera del gate y sin bloquear la fusión.
- *Recomendación:* **(i)**; el fallo es raro y las corridas oficiales ya lo ejercitan.

**P6. ¿Se retira después la espera A2 de `ZPointReactionPoseTests`?** (i) No por ahora. (ii) En otra PR, si (k) sale limpio.
- *Recomendación:* **(ii)**, en un encargo aparte: aquí no se tocan tests existentes.
