# Causa del fallo de la prueba protegida — 22 dic 2026, 07:17 (Chile)

**Resultado: la causa no está en el código del lote. No hay corrección posible dentro del lote. Pase Pro queda fuera de la build grande y no se fusiona.**

Decisión literal de Rafael, 22 dic 2026, 07:12 (Chile): «Pase Pro: buscar la causa en el código del lote sin cambiar el test protegido ni su tolerancia y sin otra repetición. Si no aparece la causa, queda fuera de la build grande.»

Prueba: `ZPointReactionPoseSimulationTests.Simulation_Metrics_Roles_AndNeutralOutsideTheWindow_AreCorrect_WithTheReactionOnAndOff`. Head investigado: `a3be3719`. Investigación y sonda: Claude (Opus). Sin revisión independiente.

## Mecanismo

1. Cada saque ancla el reloj en el reloj real: `LaunchRealTime = Time.realtimeSinceStartupAsDouble` (`BallSimulationHost.Shot.cs:52`). El test juega el partido dos veces, así que los instantes de saque nunca son los mismos.
2. `DeltaMs = (corrected - target) * 1000` (`ContactContract.cs`) resta dos instantes absolutos. Entre 64 y 128 s, un ULP vale 2^-46 s = 1,42e-11 ms: exactamente la diferencia observada.
3. En algunos golpes, el instante ideal cae justo a medio camino entre dos doubles. El redondeo al par depende entonces del último bit del instante de saque, y `DeltaMs` cambia un ULP.
4. El arnés solo iguala el exponente del reloj de las dos corridas (`AssertSameBins`), no el último bit. Por eso pasa o falla al azar.

## Evidencia

- **Sin el lote ya fallaba.** El 6 dic, `ZReplayRecorderTests` (a), que usa el mismo partido, dio los mismos dos valores: −37.175340912668278 y −37.175340912682489 (`2026-12-06-repeticion-pr3/red2` y `green5`), con encendido y apagado intercambiados entre corridas.
- **Sonda fuera de Unity** ([código](Probe.cs.txt), [salida](probe-output.txt)): compila los `ClockMap.cs` y `SimClock.cs` reales y copia la aritmética del autopiloto y del contrato. No incluye código del lote.
  - Los cuatro valores observados son múltiplos enteros y consecutivos de ese ULP.
  - Cambian con el instante de saque 25 de 25 golpes en los que se predijo el empate, y 4 de 1080 de los demás. En los 29 decide solo el último bit del instante, y el cambio nunca pasa de 1 ULP.
  - Con el mismo instante de saque, el resultado es siempre el mismo.
- **El lote no llega a ese cálculo.** Frente a `main`, la rama no cambia nada en `Core`, `Runtime/Ball`, `Runtime/Rally` ni `Runtime/Shot`, y su código no usa azar, relojes ni métricas. Tampoco modifica ningún test existente.

## Límites

- La sonda demuestra el mecanismo, pero no reconstruye el golpe exacto de la línea 149: su paso ideal no quedó en la evidencia y leerlo exigía otra corrida.
- El empate del punto 3 no explica 4 de los 29 golpes sensibles. También los decide el último bit, pero no se analizó en qué suma se produce.
- El tiempo de cómputo del lote puede desplazar los instantes de saque, como cualquier otro cambio. Esos instantes ya varían en cada corrida sin el lote.

## Estado

- No se abrió Unity ni se repitió la corrida. run1 y run3 siguen registradas como **fallidas** (87/88); la repetición autorizada, como aprobada (88/88).
- No se cambió producto, tests, tolerancias, umbrales ni scripts.
- Corregirlo exige tocar el arnés protegido o el reloj y el contrato (AGENTS §4). Ambas cosas están fuera de este encargo y necesitan una decisión de Rafael.
