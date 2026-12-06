# GREEN — ReplayRecorder (Repetición PR 3), 6 dic 2026

Comando: `./scripts/test.sh playmode ZReplayRecorderTests`, bajo el lock de Unity, sobre el commit de la implementación `ReplayRecorder.cs` (RED en `7a130c3`).

## Corridas (todas se informan; ninguna se borra)

1. **GREEN 1: 12/13.** Falló solo `BestPoint_IsTheOneAnIndependentObserverPicks_WhenTheHumanWinsPoints` («human strokes: esperado 11, fue 10»); los otros 12 pasaron, incluido (a). El XML no se conservó (la corrida siguiente lo sobrescribió); el resultado es el que imprimió `test.sh`.
2. **Diagnóstico de (c)** (solo ese test, mensaje ampliado): el punto elegido (nº 5 de 10, 22 golpes) dura **46,18 s**, más que el tope de 40 s. El búfer conserva los últimos 39,97 s (PointEnd en 38,97 s más 1 s de cola) y pierde el primer golpe humano. Es lo que la spec §6 acepta («Puntos de más de 40 s pierden el principio»). La selección fue correcta (número de punto, tipo y golpes coincidieron con el observador). **El defecto estaba en la expectativa del test, no en el grabador.**
   Se corrigió el test (c): cuenta los golpes dentro de la ventana de 40 s (con 2 cuadros de holgura en el borde) y exige duración ≥ min(punto, 39 s) y ≤ 40 s. No se cambió la spec ni el tope.
   También se reforzó `EveryPoint_StartsFromACleanBuffer` (el contador de intercambios contaba la primera asignación de `Best`).
3. **GREEN 2** (test final): **12/13**. Pasan (b), (b)+L3, (c) ×2, (d) ×5, N2 y (e). **Falla (a)**, `Simulation_Starts_Ends_AndMetrics_AreIdentical_WithTheRecorderOnAndOff`, en «same metrics kind+payload»: 653 líneas de métricas, difiere el índice 339, campo `DeltaMs`: Expected (apagado) 28.37042684636515, But was (encendido) 28.37042684637936, diferencia 1,4e-11 ms. (Corrección del 6 dic tras la revisión de Codex: la primera versión de este README tenía encendido y apagado al revés; en `Assert.That(on.Metrics,Is.EqualTo(off.Metrics))`, Expected es `off`.) Las comprobaciones de `Trace`, `Ends`, `Starts` y de los bins de tiempo real pasaron antes de esa aserción. XML: `playmode-ZReplayRecorderTests-green2.xml`.

## Lectura de la falla de (a) (hipótesis, no comprobada)

- En la corrida 1 el mismo test (a) pasó con el mismo código de producción; en la 2 falló: **intermitente**. No se reintentó para obtener un Pass.
- 1,4e-11 ms = 1,4e-14 s es una unidad de redondeo (ulp) de un double entre 64 y 128 s: es ruido de redondeo del origen de tiempo real de cada lanzamiento (`LaunchRealTime`, `ClockMap`), lo que el arnés de `ZPointReactionPoseTests` (líneas 402-444) intenta aislar con los bins de potencia de 2 del exponente, pero no controla la mantisa.
- El grabador no lee ni escribe el reloj, el host, el director ni el controlador; solo lee transforms y se suscribe a eventos. No hay un camino por el que cambie un double de la simulación. No se descarta del todo, y se deja al revisor independiente.
- **No se declara (a) verde.** El gate oficial de PlayMode lo corre una vez; su resultado se informa tal cual.
