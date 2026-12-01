# Desvío entre corridas en `ZPointReactionPoseSimulationTests`: diagnóstico

1 dic 2026. Rama `diag/reaccion-desvio`, head `1e856c2`; base `origin/main` `1f321da`. Lo hizo Claude Opus en solo lectura: no se editó runtime, tests ni spec, y **no se corrió Unity** (el porqué está en §2). Las citas son `archivo:línea` sobre `1e856c2`. En el runtime citado, la rama solo difiere de `1f321da` en una línea de `PlaceholderPlayers.cs` y en el archivo nuevo `PointReactionPose.cs`.

## 1. Fuente

**En una frase:** el reloj con que el rally mide la pausa, el regreso de los cuerpos y el disparo del piloto automático parte, en cada lanzamiento, del reloj de pared `Time.realtimeSinceStartupAsDouble`. El redondeo de las restas en coma flotante depende entonces de en qué potencia de dos cae esa hora. Así, dos corridas iguales pueden quedar desfasadas en un paso en los puntos que están justo en un borde.

**El camino:**
1. `BallSimulationHost.BeginShotLaunch` fija `LaunchRealTime=ObservedRealTime=Time.realtimeSinceStartupAsDouble` en cada lanzamiento (`Runtime/Ball/BallSimulationHost.Shot.cs:52`) y ancla allí el `ClockMap` (`:53`). Después, `Host.Advance(StepReal)` solo suma: `ObservedRealTime+delta` (`:61`; `BallSimulationHost.cs:84-91`). El test no tiene forma de reemplazar ese ancla.
2. `RallyDirector.Tick` calcula `elapsed=ObservedRealTime-lastObserved` (`Runtime/Rally/RallyDirector.cs:388`). Dentro de una misma potencia de dos, o *binada*, `fl(O+d)-O` vale exactamente `d` redondeado a la grilla de esa binada. El valor es el mismo para toda la binada, pero **cambia de una binada a otra**. Con `StepReal=1/120/0,65=1/78` s (`DefaultPreset.json`: `physics.stepHz` 120 y `pace.tempo` 0,65), y tal como lo calcula el runtime:

   | `realtimeSinceStartup` | `elapsed·0,65·120` | Cuerpos en la pausa | Saque tras una pausa de 2,5 s |
   |---|---|---|---|
   | [8, 16) s | 1 − 3,5e-15 | 1 paso atrás | paso 196 |
   | [16, 32) s | 1 + 1,4e-13 | al día | paso 195 |
   | [32, 128) s | 1 − 1,4e-13 | 1 paso atrás | paso 196 |
   | [128, 256) s | 1 + 9,7e-13 | al día | paso 195 |
   | [256, 512) s | 1 − 1,3e-12 | 1 paso atrás | paso 196 |
   | [512, 2048) s | 1 + 3,2e-12 | al día | paso 195 |

   La última columna vale si toda la pausa queda dentro de la binada. Como `ObservedRealTime` avanza con la pausa, una pausa que cruza el borde mezcla las dos filas: con un ancla en 9,3 s el saque sale en el paso 196, y con un ancla en 13,7 s, que cruza 16 s, en el 195.

3. Hay tres comparaciones de filo, sin tolerancia:
   - **Cuerpos en la pausa.** Con la pelota muerta: `bodyCarry+=elapsed*Tempo*StepHz; steps=(int)bodyCarry` (`RallyDirector.cs:419-420`). Si el producto es 1−ε, el primer paso da 0 y los cuerpos van **un paso atrás** durante todo el regreso. Esto calza con el síntoma del Partido: el rival en `PointOver` está en 2,4484 frente a 2,4492, una diferencia de un paso de caminata.
   - **Fin de la pausa.** `waited+=elapsed; if(waited>=WaitBetweenPoints)` (`:618-619`). 2,5 s y 3 s son exactamente 195 y 234 pasos, así que el saque sale en el paso 195 o en el 196 según la binada. 1,6 s (Rally) son 124,8 pasos, que no caen en el filo.
   - **Disparo del piloto automático.** `release=target+DeltaMs/1000+LatencyCompMs/1000` y `if(ObservedRealTime>=release)` (`:455-456`), donde `target` sale de `ClockMap.TrySimToReal` (`Core/Shot/ClockMap.cs:88-103`). Con `AutopilotTimingSigmaMs=0`, `DeltaMs` es exactamente 0 (`Core/Rally/RallySim.cs:71`, `Core/Rally/RallyRng.cs:19-24`) y `timing.latencyCompMs` es 0. El disparo cae entonces justo en el borde de un paso y la comparación se decide por redondeo. La fusión de segmentos del `ClockMap` (`ClockMap.cs:55`) y el ajuste de `NormalizePosition` (`:121-131`, con umbral proporcional a la hora absoluta) también dependen de la hora de pared. Este es el **mecanismo probable** del síntoma del Rally (en el mismo paso, el lanzamiento 77 y el paso 204 del host, con posiciones iguales, una corrida está en `HumanReception` y la otra en `RivalReception`): el golpe del humano se resuelve un `Tick` más tarde en una de las dos. Es una inferencia por código; no lo aislé.
4. **Por qué es intermitente.** Que dos corridas den igual depende de que sus lanzamientos caigan en la misma binada. En la corrida filtrada que falló (`Logs/playmode.log` y `Logs/playmode-results.xml`), Unity arrancó a las ~15:05:13Z y el test de Rally corrió de 15:05:21 a 15:05:29Z. `realtimeSinceStartup` iba entonces por ~8–16 s, una zona de binadas angostas donde la de 16 s cambia el signo (tabla). En la suite completa, estos tests corren varios minutos después de arrancar (en la oficial sobre `8f762a2`, a las 13:50:28Z de una corrida que empezó a las 13:46:15Z), dentro de binadas anchas. Por eso el 971/971 de `d003109` no se contradice con los rojos sueltos.

**Lo que no es la causa:**
- `PointReactionPose.cs`: no escribe nada de la simulación; solo mueve las piezas hijas de su `Figure` (`:108-130`). Ningún código de simulación lee esas piezas (`git grep` de `Racket`/`RacketLocalPosition` fuera de las vistas: solo `SwingView`, que es otra raqueta). Con `Enabled=false`, `ComputeWeight` devuelve 0 y `Apply` no escribe nada (`:73-74`, `:85`).
- `LateUpdate`, `Update` y corrutinas: el arnés avanza dentro de un bucle síncrono, sin `yield` (`ZPointReactionPoseTests.cs:391-396`, `:432-438`), con el host, la app, el controlador, el rally y las vistas deshabilitados (`:334`, `:339`). Ningún `Time.unscaledDeltaTime` de las vistas entra al bucle.
- `Random` sin semilla: `rally.Seed` está fijo, `RandomStyles=false` y el estilo está forzado (`:385`, `:426`). Los `Guid` (matchId, ids de gesto) no van en la traza, y `matchId` está enmascarado (`:344`).
- Física: P2 analítica (AGENTS §3); no hay `Physics.Simulate`. `fixedDeltaTime` solo se registra en la traza.
- `UserMetrics.durationSeconds`: sí es reloj de pared, pero ya está enmascarado desde `d003109` (`:345-350`) y no afecta la simulación.

## 2. ¿Es preexistente?

**Sí.** El mecanismo está entero en código de `main` que la rama no toca: `BallSimulationHost.Shot.cs:52/:61`, `RallyDirector.cs:388`, `:419-420`, `:455-456` y `:618-619`, y `ClockMap.cs`. No depende de la reacción: con la reacción apagada en las dos corridas, dos arranques en binadas distintas divergen igual, porque la tabla de §1 no lee nada de la vista. Esto coincide con lo que vio Sonnet sobre `d003109`: el Partido divergió en el paso 1141 sin el cambio de cobertura.

Los tests de `main` que comparan dos corridas tienen la misma exposición y casi nunca la muestran: sus dos corridas son cortas y consecutivas, y así casi siempre caen en la misma binada (§3).

**Por qué no corrí Unity:** la comprobación que discrimina («reacción OFF en las dos corridas») exige editar el test, y eso está fuera de este encargo. Volver a correr el filtro tal como está no separa las hipótesis: una corrida verde o roja solo dice dónde cayó el reloj. La aritmética de la tabla reproduce las expresiones del runtime con dobles IEEE, los mismos que usa Mono en arm64. No tomé el lock.

## 3. Técnicas de los tests de `main` que comparan dos corridas

| Test | Avance | Reloj de vistas | Piloto | Duración de cada corrida | Reinicia entre corridas |
|---|---|---|---|---|---|
| `ZPointEndFreezeSimulationTests` (`ZPointEndFreezeTests.cs:116-155`) | `Host.Advance` a mano, componentes deshabilitados (`:127`) | — | σ=0, `MaxShots=4`, pausa 0,5 s (`:134`) | 1 punto | sí (`:148-149`) |
| `ZRivalServeRitualTests.Simulation_IsIdentical…` (`ZRivalServeRitualTests.cs:186-198`) | igual (`:93`) | `PointEndFreeze.Now` falso (`:94`) | σ=0 (`:103`) | hasta el primer saque del rival + 40 pasos | sí |
| `ZFirstMatchHintsTests.NoAddedTime_*` (`ZFirstMatchHintsTests.cs:369-412`) | igual | `FirstMatchHints.Now` falso | **σ=25** (`:358`, `:387`) | ≤ 6 puntos | **no**: las dos corridas van en el mismo arranque (`:372`, `:404`) |

- **Lo que ya usan:** avance manual del host, componentes deshabilitados (sin `Update`), relojes de vista falsos (`PointEndFreeze.Now`, `FirstMatchHints.Now`), semilla fija, estilo forzado y máscara de campos de pared en las métricas (`ZRivalServeRitualTests.cs:160`). El arnés nuevo ya los usa todos (`ZPointReactionPoseTests.cs:334-344`, `:385`).
- **Lo que ninguno usa:** ninguno fija `fixedDeltaTime`, llama `Physics.Simulate` ni reemplaza el ancla `Time.realtimeSinceStartupAsDouble` del host. Esto último no se puede: es código fijo, sin punto de inyección (`BallSimulationHost.Shot.cs:52`). Su estabilidad viene de corridas cortas y seguidas, que casi siempre caen en la misma binada; no es un diseño determinista.
- **Por qué el arnés nuevo lo muestra más:** reúne todos los factores de riesgo:
  - recorre un **partido entero** y un Rally de ≥ 3 puntos;
  - **reinicia entre corridas** (~13 s el par del Partido y ~4–9 s el del Rally, según la evidencia RED y la corrida que falló);
  - usa **σ=0** (`:385`, `:426`), cuando la referencia que cita la spec (d), `NoAddedTime_EachPoint…`, usa σ=25;
  - sigue los cuerpos paso a paso durante toda la pausa.
- **¿Puede usar una técnica sin tocar el juego?** En parte (ver A).

## 4. Caminos

**(A) Volver determinista solo el arnés.** No toca el juego y no cambia (d):
- **A1.** `AutopilotTimingSigmaMs=25` en las dos clases de simulación, como `NoAddedTime_EachPoint…` (`ZFirstMatchHintsTests.cs:387`). El disparo deja de caer en el borde de un paso. Hay que volver a comprobar que (d) siga sin ser vacía: las dos figuras con `Weight ≥ 0,99` en un punto ganado por cada lado.
- **A2.** Hacer correr las dos corridas en la misma binada:
  - antes del par, si a la binada actual de `Time.realtimeSinceStartupAsDouble` le queda menos que el presupuesto del par (por ejemplo, 60 s), se hace `yield` hasta la potencia de dos siguiente;
  - se registra `Math.ILogB(app.Host.ObservedRealTime)` en cada paso del arnés, que es lo que realmente se redondea, y no solo la hora del lanzamiento;
  - se exige como precondición que esa secuencia sea idéntica en las dos corridas, con un mensaje explícito de entorno si no lo es. Un rojo así es rojo, no `Inconclusive` ni aprobado.
  - Costo: una espera máxima del orden del presupuesto; en la corrida filtrada, hasta 32 o 64 s.
- **Riesgo residual:** A2 elimina de forma demostrable los filos de los cuerpos y de la pausa (tabla de §1). El ajuste de `ClockMap` (`ClockMap.cs:121-131`) escala con la hora absoluta y no solo con la binada; con A1 los disparos ya no caen en ese borde, pero no lo puedo dar por probado sin correrlo.
- **Validación:** varias corridas del filtro, declaradas como experimento de determinismo y separadas del gate (AGENTS §3), más la suite oficial.

**(B) Corregir la fuente en el runtime.** Es lo correcto a largo plazo, y es un defecto preexistente:
- **Archivos:** `RallyDirector.cs:388`, `:419-420`, `:455-456` y `:618-619`. Opciones:
  - contar la pausa y el regreso de los cuerpos en pasos del host, o con la misma tolerancia de `NormalizePosition`;
  - o anclar `ObservedRealTime` a un origen relativo (`BallSimulationHost.Shot.cs:52`).
- **Dueño:** Codex. Es la zona «Timing, contrato de contacto y reloj (ClockMap/SimClock)» (AGENTS §4), y el anclaje del host y del `ClockMap` es justo eso.
- **Requisitos:** AutoQA obligatorio (toca timing, AGENTS §3). Puede mover en un paso (12,8 ms) el saque tras una pausa de 2,5 o 3 s en la mitad de las binadas. Está fuera del alcance de #133, cuya spec prohíbe tocar `RallyDirector.cs` (spec §2 y §8).
- **Efecto en el juego:** imperceptible (1 paso), pero hace latentemente inestable toda comparación entre dos corridas en PlayMode, también la de los tests de `main`.

**(C) Comparar invariantes por corrida en vez de la igualdad de traza:**
- **(d) se debilita.** La spec exige que «Son iguales, paso por paso, la traza…» y que «el saque siguiente sale en el mismo paso que en `main`» (spec §4 d). Pasar a invariantes, o a una tolerancia de ±1 paso, deja de probar que la reacción no agrega tiempo. Cambiar ese criterio no se puede sin SC-Lead o el PO (AGENTS §3 y §7).
- **(g) no se debilita**, porque ya es un invariante por corrida (`NotNeutral`, `ZPointReactionPoseTests.cs:368`, `:411`, `:448`). En las corridas que fallaron, las aserciones de (g), de roles y de que la prueba no sea vacía pasaron: el primer fallo es el bucle de traza (`:414`, `:450`), que va después.

## 5. Recomendación

**A (A1 + A2) en #133, y B registrado aparte para Codex. C no**, porque debilita (d).

- **Por qué A:** la reacción no causa el desvío (§1 y §2). A mantiene (d) literal, con traza, pasos y métricas iguales entre ON y OFF, y solo controla la variable de entorno de la que depende el defecto preexistente. No toca el juego ni zonas protegidas.
- **Por qué B aparte:** es la corrección de fondo, pero es de Codex, exige AutoQA y está fuera del alcance de la spec. Hasta que se haga, toda prueba nueva que compare dos arranques debería usar A2.
- **Si SC-Lead no acepta la espera de A2:** la única vía que conserva (d) es B antes de #133.

La elección del camino es de SC-Lead, y la implementación de A es otro encargo, con sus gates.
