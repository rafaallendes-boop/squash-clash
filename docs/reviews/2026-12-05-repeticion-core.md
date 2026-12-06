# Repetición del mejor punto, PR 2: núcleo puro (5 dic 2026)

**Rama:** `feat/repeticion-core`, desde `da9be1e` (`main` con la spec #143).
**Spec:** `docs/superpowers/specs/2026-12-04-repeticion-mejor-punto.md`, §2, §3 y §5 punto 2, con las respuestas del PO del 5 dic (§8). Q9 (video fuera de alcance) sigue abierta, pero no afecta a esta PR.

## Qué hace

Solo agrega dos clases puras en `Core/Rally/` y sus tests de EditMode. Nada del juego las usa todavía: el grabador llega en el PR 3.

- **`BestPoint`:** lleva la cuenta del mejor punto del partido.
  - Cuenta por punto los Perfectos, las voleas, el dos paredes ganador y los golpes, con la misma puerta de «golpe aplicado» que `StrokeOfTheMatch`.
  - Orden lexicográfico de §3: Perfectos, dos paredes ganador, voleas, golpes; si hay empate, gana el más tardío.
  - Respuesta del PO a Q1 y Q2: solo cuentan los puntos que ganó el humano. Si no ganó ninguno, la selección es el rally más largo, con `Kind = LongestRally`.
  - `OnPointEnded` devuelve `true` cuando el punto recién cerrado pasa a ser el seleccionado; con eso, el PR 3 sabe cuándo intercambiar los búferes.
- **`ReplayBuffer`:** anillo de cuadros de tamaño fijo.
  - Estructura de arreglos reservada una sola vez. Cada cuadro guarda el dt, la pelota (y si está oculta) y, para las 2 figuras, la raíz, el TRS de 15 piezas y la estela (8 puntos y alfa). También guarda un anillo de eventos: contacto, golpe humano, swing del rival y fin del punto.
  - Tope de duración (40 s en la spec): al pasarse, descarta los cuadros y eventos más viejos.
  - `Sample(t, pose)` interpola la posición (lerp) y la rotación (slerp) entre los dos cuadros vecinos, y toma los indicadores del cuadro más cercano.
  - Sin asignaciones en estado estable.
  - El constructor y los `Set*` rechazan argumentos fuera de rango con `ArgumentOutOfRangeException`.
- **Qué no se toca:** timing, gesto, contrato, reloj, física, `RallyParams`, presets, `DefaultPreset.json`, SimulationKey ni ningún test existente.

## Decisión del líder técnico: memoria

El búfer guarda la escala de cada pieza, así que ocupa 1475 B por cuadro: 3,55 MB por búfer y 7,1 MB en total, frente a los ≈5,3 MB que estimaba la spec. Se acepta para esta PR y queda anotado en la spec, §2. Si hace falta adelgazarlo (por ejemplo, una escala por figura en vez de 30), se decide en el PR 3, con la medición en el iPhone.

## Desviación del método de §5 punto 2

La spec nombraba `GC.GetAllocatedBytesForCurrentThread` para la prueba sin asignaciones. En el EditMode de Unity (Mono) ese contador da 0 incluso después de reservar 1 MB, así que la prueba original no probaba nada; lo descubrió el control positivo que pidió la revisión. Ahora se mide con `GC.GetTotalMemory(false)`, que sube con una asignación deliberada de 4 MB (el control positivo, en verde) y da 0 en la ventana estable. Riesgo: si otro hilo asigna memoria durante la ventana, la prueba podría fallar de forma intermitente. Fue estable en todas las corridas hasta ahora. Para la prueba de 0 B por cuadro del PR 3 (en PlayMode) hay que usar este mismo contador o validarlo antes.

## RED (evidencia en `docs/validation/evidence/2026-12-05-repeticion-core/red/`)

- Sobre `40042d3` (esqueleto que compila): `BestPoint` 10 tests, 2 pasan y 8 fallan; `ReplayBuffer` 17 tests, 1 pasa y 16 fallan. Todas las fallas son por aserción, con 0 errores CS. Las que pasan son guardas declaradas, entre ellas la de cero asignaciones.
- Segunda ronda, después de la revisión, sobre `7f48810`: `ReplayBuffer` 23 tests, 19 pasan y 4 fallan (el control positivo, el constructor, los índices de `Set*` y `EventTime` vacío). Dos guardas pasan sin RED, y el README las declara.

## Puertas sobre `ce87984`

Corrieron sobre un árbol limpio, con el lock compartido de Unity.

- EditMode 1249/1249.
- PlayMode 1214/1214. Los XML dan `config=207da8f2c636` en 994 casos. La única aparición de `767d11f3bc2c` viene de `DevPanelViewTests.PresetsSaveVisibleRecoverOnBootExportImportAndRejectReservedName`, que ya estaba en `main`.
- `check-release.sh` OK en dev y prod (build 1437).
- AutoQA no corrido: no es obligatorio, porque el cambio no toca timing, gesto ni contrato, y nada del juego usa todavía las clases nuevas.

Antes, sobre `1bd5bc9` (sin las correcciones de la revisión), PlayMode dio 1214/1214 y check-release OK (build 1433).

## Hashes de AGENTS §5

No cambian: defaults `207da8f2c636`, SimulationKey `166a96e319c7` y `RallyParams` `249979628e7c`.

## Autoría y revisión

Implementó Claude con Sonnet, como subagente. Revisó un subagente Claude Opus en solo lectura. Por eso la revisión **no es independiente** (AGENTS §2).

El veredicto fue «Aprobar con observaciones», sin errores de lógica.

- **Atendidas** en `7f48810`, `121583a` y `c712aff`:
  - L1: el README exageraba la cobertura del RED y la prueba de asignaciones no tenía control positivo;
  - L2: los `Set*` no comprobaban sus índices;
  - L4: el constructor aceptaba capacidad 0;
  - N1: la búsqueda de `Sample` podía leer un cuadro más allá de los guardados (inofensivo; ahora `hi=Count-2`);
  - N4: `EventTime` con el búfer vacío leía un tiempo viejo.
- **Quedan para el PR 3** (el grabador), sin cambio aquí:
  - L3: con el búfer vacío, `Set*` no hace nada, y los cuadros reutilizados conservan datos viejos si no se escriben todos los campos en cada cuadro. El test (b) del PR 3 debe comparar un cuadro grabado después de que el anillo dio la vuelta;
  - N2: el reloj es una suma de floats que nunca se rebasa; no importa si el PR 3 limpia el búfer en cada punto, como prevé la spec.
- **Aceptadas tal como están:**
  - N3: `Kind` vale `HumanWon` mientras `HasSelection` es falso, y quien llama debe mirar `HasSelection` primero;
  - N5: los XML de RED traen rutas absolutas `/Users/...`; la evidencia que ya está en `main` hace lo mismo.

## Pendiente

- PR 3: `ReplayRecorder` sin interfaz, con interruptor DEV (§5 punto 3 de la spec).
- Q9 de la spec (video fuera de alcance), para el PO.
