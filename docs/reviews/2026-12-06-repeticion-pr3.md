# Repetición del mejor punto, PR 3: `ReplayRecorder` sin interfaz (6 dic 2026)

**Rama:** `feat/repeticion-pr3`, desde `8ed0631` (`main` con #156).
**Spec:** `docs/superpowers/specs/2026-12-04-repeticion-mejor-punto.md`, §2, §3, §5 punto 3, §6 y §8. Brief: `~/sc-briefs/2026-12-06-repeticion-pr3.md`.

## Qué hace

`Runtime/Visual/ReplayRecorder.cs`, solo vista, sin interfaz. `LateUpdate` con `[DefaultExecutionOrder(1000)]`; lee transforms y eventos y nunca escribe en el juego (precedente `PointEndFreeze`).

- Graba por cuadro en el `ReplayBuffer` de #154: pelota (posición y si está oculta); por figura, la raíz, el TRS local de las 15 piezas y la estela (encendida, alfa, 8 puntos). Eventos: contacto (superficie y velocidad), golpe humano (Perfecto, volea, dos paredes), swing del rival y fin del punto.
- Graba solo con `rally.Active && Match != null`, desde `RallyStarted` hasta como máximo 1 s después de `PointEnded` (entran la congelada y la reacción).
- Dos búferes (`Current` y `Best`) que se intercambian en O(1) cuando `BestPoint` (PR 2) elige el punto recién cerrado; el intercambio ocurre al terminar la cola de 1 s o al empezar el siguiente punto. Las reglas de §3 y §8.1–8.2 son las del `BestPoint`; el grabador lo alimenta con la misma puerta que «Golpe del partido».
- Según §8.6, el piloto automático (Demo) no graba; tampoco la práctica ni un rally sin partido. Interruptor DEV `ReplayRecorder.Enabled` (por defecto encendido).
- Se leen `Enabled` y el piloto al empezar cada punto y valen para ese punto entero.
- Los dos búferes (7,1 MB en total, 1475 B por cuadro) se reservan al empezar el primer punto grabado, no al arrancar la app; después solo se limpian.
- Cableado: una línea en `AppBootstrap` (`AddComponent<ReplayRecorder>().Initialize(...)`).

## Hallazgos de #154 atendidos

- **L3:** el grabador escribe todos los campos en cada cuadro (raíz, 15 piezas con TRS, estela y alfa, 8 puntos, pelota y su ocultamiento). El test `RecordedFrame_AfterTheRingWrapped_IsTheLivePose_WithNoStaleData` graba `Capacity+300` cuadros cuya pose viva cambia por completo en cada uno y compara el último cuadro grabado (en una ranura que ya había usado otro cuadro) con la pose viva; `RecordedFrame_IsTheLivePose_DuringAMatch` lo hace en partido con 300+ cuadros.
- **N2:** `Current.Clear()` en cada `RallyStarted`. `EveryPoint_StartsFromACleanBuffer` comprueba, en ≥6 puntos y con intercambios reales de búfer, que el primer cuadro de cada punto está solo en su búfer y con reloj 0.

## Tests (PlayMode, `ZReplayRecorderTests`, 13)

(a) `Simulation_Starts_Ends_AndMetrics_AreIdentical_WithTheRecorderOnAndOff` (modelo: arnés de `ZPointReactionPoseTests.cs:402-444`); (b) `RecordedFrame_IsTheLivePose_DuringAMatch` y el de L3; (c) `BestPoint_IsTheOneAnIndependentObserverPicks_…` y `BestPoint_IsTheLongestRally_…_WithoutTheAutopilot` (un observador que cuenta con sus propios eventos y su propio orden, sin `BestPoint`); (d) revancha, partido nuevo, `StopMode`, práctica y rally sin partido, piloto/Demo y el interruptor; N2; (e) `Capture_AllocatesNothing_PerFrame` (0 B en 1200 cuadros, con control positivo de 4 MB; contador `GC.GetTotalMemory`, como pidió la revisión de #154).

## RED y GREEN

- **RED** sobre `7a130c3` (esqueleto que compila y no graba): 13/13 fallan por aserción, 0 errores CS. Evidencia en `docs/validation/evidence/2026-12-06-repeticion-pr3/red/`. Una primera corrida no cuenta: falló por compilación del test.
- **GREEN** sobre `ef48bd3`: ver abajo y `.../green/README.md`. Dos correcciones del propio test, ambas declaradas ahí.

## Resultados del GREEN, sin maquillar

| Corrida | Resultado |
|---|---|
| GREEN 1 | 12/13: falló (c) |
| GREEN 2 (test corregido) | 12/13: falló (a) |
| Gate PlayMode completo | 1227/1227 (a) pasa |

1. **Falló (c) en GREEN 1:** el punto elegido dura 46,18 s, más que el tope de 40 s; el búfer pierde el primer golpe humano, que es lo que acepta §6. Defecto de la expectativa del test. Se corrigió para contar solo los golpes de la ventana de 40 s. Ni la spec ni el tope cambiaron.
2. **Falló (a) en GREEN 2, intermitente:** difiere `DeltaMs` en 1,4e-11 ms en 1 de 653 líneas de métricas (grabador encendido 28.37042684636515, apagado 28.37042684637936); `Trace`, `Ends`, `Starts` y los bins de tiempo real coincidían. En GREEN 1 y en el gate pasó. Hipótesis (no comprobada): 1 ulp de un double de entre 64 y 128 s, del origen de tiempo real de cada lanzamiento, que el arnés no controla por completo. El grabador no toca reloj, host, director ni controlador. **No se reintentó para obtener un Pass y (a) no se declara «siempre verde»:** el XML del rojo está en `.../green/`. Queda para la revisión independiente.

## Puertas (ver `.../gates/README.md`)

EditMode 1249/1249; PlayMode 1227/1227 (`config=207da8f2c636`; `767d11f3bc2c` solo en `DevPanelViewTests`, como en `main`); check-release OK (build 1445). AutoQA no corrido. Las puertas corrieron sobre la base `8ed0631`; `main` avanzó luego con #140–#142 (documentación, una herramienta de métricas y comentarios), sin tocar estos archivos.

## Hashes de AGENTS §5

Sin cambios: ningún archivo de Core, preset, `DefaultPreset.json`, `RallyParams` ni física cambia (el diff desde la base son 9 archivos: el grabador, su test, una línea de `AppBootstrap` y evidencia). Defaults `207da8f2c636`, SimulationKey `166a96e319c7`, RallyParams `249979628e7c`.

## Desvíos y decisiones a revisar

1. **Interruptor de prueba `IncludeAutopilot` (público, estático, apagado en el juego).** (a) pide un partido con piloto automático con el grabador encendido, y §8.6 dice que el piloto no graba; sin una costura de prueba, (a) sería vacío (no grabaría nada). Con la costura apagada, §8.6 se cumple, y un test lo demuestra. No es una pregunta de producto: es un mecanismo de prueba. Se deja a la revisión decidir si prefiere otro.
2. **Memoria.** Los 7,1 MB se aceptaron en #154 y aquí se reservan de forma perezosa. No se adelgazó el búfer: la medición en el iPhone (sin build en esta PR) sigue pendiente, como dice la spec.
3. **Tope de 40 s.** En el partido de piloto automático con la semilla 3, el mejor punto dura 46 s y pierde su principio. Con humanos reales se verá; no es un defecto del grabador (§6 lo acepta).
4. **Puntos sin ganador** (falta del sistema): se cuentan como en «Golpe del partido» (`humanWon=false`), y el número de punto puede desfasarse si el piloto se apaga a mitad de partido (esos puntos no entran al conteo). Sin tests; borde DEV.
5. **Colores y grosor de la estela** (Perfecto, fallo) no se graban: el `ReplayBuffer` solo tiene encendido y alfa. Si el PR 4 los quiere, habrá que ampliar el búfer.
6. **`dt` en el juego:** `Time.unscaledDeltaTime` acotado a 0,25 s para que un tirón (la app en segundo plano) no desplace el anillo; se salta el cuadro con el reloj en pausa. Sin test de la ruta `LateUpdate` real (los tests llaman a `Capture`).
7. **Presupuesto de CPU (<0,1 ms/cuadro) y memoria en el iPhone:** no medidos (sin build, según el brief).

## Autoría y revisión

Implementó Claude (Sonnet). Revisión independiente: pendiente (Codex, en solo lectura, a cargo de SC-PM). Este informe no es una revisión.
