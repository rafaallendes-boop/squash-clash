# Repetición más larga que 40 s — propuesta (solo documentación)

9 dic 2026. Base `main` `08f17eb`. Encargo de SC-PM a pedido de SC-Lead. Redactó Claude (Opus); no hay revisión independiente (§2 de AGENTS). No se tocó código, tests, escenarios ni scripts, no se abrió Unity y no se corrió ninguna puerta. Esta propuesta no decide nada: las decisiones son del PO (§5).

Rutas: `R/` = `Assets/SquashClash/Runtime/`, `C/` = `Assets/SquashClash/Core/`, `T/` = `Assets/SquashClash/Tests/`.

## 1. Comportamiento actual (verificado en `08f17eb`)

**Constantes del grabador.** `R/Visual/ReplayRecorder.cs:42-43`: `MaxSeconds=40f`, `TailSeconds=1f`, `MaxFrameSeconds=.25f`, `CapacityFrames=2500`, `EventCapacity=512`. El comentario dice «40 s at 60 fps with some margin»: 2500 cuadros son 41,7 s a 60 fps. El juego fija `Application.targetFrameRate = 60` (`R/App/AppBootstrap.cs:203`).

**Reserva.** Los dos búferes (`Current` y `Best`) se crean juntos al empezar el primer punto grabado de la sesión (`ReplayRecorder.cs:82`) y después solo se limpian (`:83`, `:118-121`). Al cerrarse un punto elegido, se intercambian en O(1) (`:112-116`).

**Cuadro.** `C/Rally/ReplayBuffer.cs:29-42` y `:51-54` guardan en arreglos separados lo siguiente:

| Campo | Bytes por cuadro |
|---|---|
| tiempo | 4 |
| posición de la pelota | 12 |
| pelota oculta | 1 |
| raíz de las 2 figuras (posición y rotación) | 56 |
| 30 piezas (posición 12 + rotación 16 + escala 12) | 1200 |
| estela encendida y alfa (2 figuras) | 10 |
| 16 puntos de estela | 192 |
| **Total** | **1475** |

Con los 2500 cuadros reservados, cada búfer ocupa 3.687.500 B. Los 512 eventos suman 10.240 B (20 B cada uno, `:40-42`, `:55-56`). En total son ≈3,70 MB por búfer y ≈7,40 MB los dos. La cifra de 3,55 MB por búfer y 7,1 MB en total de la spec §2 corresponde a 1475 × 60 × 40 sin el margen.

**Recorte por tope** (`ReplayBuffer.Append`, `:70-79`):
- con el anillo lleno, se descarta el cuadro más viejo (`:73`);
- después se descartan los cuadros más viejos mientras el tramo retenido supere `MaxSeconds` (`:76`);
- por último se descartan los eventos anteriores al primer cuadro retenido (`:78`).

El reloj del búfer es la suma de los dt. Cada dt queda limitado a `MaxFrameSeconds` (`ReplayRecorder.cs:159`), así que un tirón no expulsa el punto. Como ya observó Codex en la PR 3, con tirones el tope de 40 s abarca más tiempo de pared.

**Qué tope manda.** A 60 fps manda `MaxSeconds`. Por encima de 62,5 fps mandaría `CapacityFrames`: a 120 fps, 2500 cuadros son solo 20,8 s, y ninguna prueba ni comentario avisaría. Hoy no pasa porque `targetFrameRate` vale 60. Es un riesgo latente, aparte de las opciones de §3.

**Eventos (512).** `Add` (`:112-118`) descarta el evento más viejo cuando el anillo de eventos está lleno (`:115`). No hay medición en el repositorio de cuántos eventos deja un punto (contactos no persistentes, golpes del humano, swings del rival y fin del punto).

**Cámara lenta automática.** `C/Rally/ReplaySlowWindow.cs:12-33` busca el primer `PointEnd` y el último `HumanStroke` anterior a él (el ancla). Abre la ventana desde 0,5 s antes del ancla hasta el fin del punto, con un máximo de 2,0 s después del ancla (`R/Visual/ReplayPlayer.cs:21`, `:74`). Solo se usa con «Mejor punto» (`:85`).

**Un punto de más de 40 s.** Spec de la repetición §6: «Puntos de más de 40 s pierden el principio». Concretamente:
- se pierden el saque y los primeros golpes, y la repetición empieza a mitad del rally en el cuadro más viejo retenido (`Head = 0`, `ReplayPlayer.cs:73`);
- se pierden los eventos de ese tramo, entre ellos los sonidos de contacto (`ReplayBuffer.cs:78`);
- el título sigue diciendo «Punto N · K golpes», con K igual a todos los golpes del punto, porque sale del conteo y no del búfer (`R/Rally/RallyHud.Replay.cs:91`, `:103`, `:108`). La línea `replay` de `UserMetrics` lleva ese mismo `shots` (`C/Diagnostics/UserMetrics.cs:17`, `:90`, `:96`).

**Ancla (P12a de la spec de la PR 6).** El búfer guarda los últimos 40 s, y en ellos va la cola de ≤1 s después del fin. El ancla solo se pierde si entre tu último golpe y el fin del punto pasan unos 39 s. En ese caso no hay ventana y la repetición va entera a 1× (P12a). En la semilla 3 del arnés, el último golpe quedó a 1,231 s del fin (`docs/validation/evidence/2026-12-07-repeticion-pr6/green3/README.md:27`). Lo que sí se pierde en puntos largos es el comienzo, no el ancla.

## 2. Datos sobre la duración de los puntos

**En el repositorio no hay duraciones de puntos jugados por personas.**
- `point-end` no lleva duración (`UserMetrics.cs:16`).
- `rally-point` lleva los golpes del punto, pero no los segundos.
- `match-end` lleva `durationSeconds` del partido entero (`UserMetrics.cs:11`).

**Piloto automático, en el repositorio.** Barrido de la PR 6 (`docs/validation/evidence/2026-12-07-repeticion-pr6/red3/README.md:21-42`): piloto, Easy, Fondista, semillas 3 a 20. El «Mejor punto» elegido dura entre 42,3 y 162,8 s, y en las 18 semillas supera los 40 s. La PR 3 registró 46,18 s con la semilla 3 (`docs/reviews/2026-12-06-repeticion-pr3.md:39`). Ese barrido da unos 4 s de punto por golpe aplicado del humano (por ejemplo, 46,2/11 y 162,8/41). Es un cociente derivado de la tabla, no una medición. Cuántos puntos caben según el tope (tope menos 1 s de cola):

| Tope | Semillas cuyo «Mejor punto» cabe entero |
|---|---|
| 40 s | 0 de 18 |
| 60 s | 7 de 18 |
| 90 s | 12 de 18 |
| 120 s | 13 de 18 |
| 165 s | 18 de 18 |

**Persona real, fuera del repositorio.** Es el respaldo local de métricas de la instalación `08f17eb` del 8 dic (`Logs/archive-install-08f17eb-20261208/…/backup-window/metrics`, ignorado y no versionado), y se leyó sin modificarlo. Tiene 31 archivos del 22 nov al 8 dic, de un solo jugador (Rafael) y en builds dev. Solo se usaron campos registrados, sin reconstruir duraciones con las marcas de hora, siguiendo la convención de `scripts/metrics-summary.py`.
- **Golpes por punto:** 221 líneas `rally-point` de partido sin piloto. Mediana 3, p90 8 y máximo 24.
- **Punto más largo de cada partido completo:** 17 partidos completos. El punto más largo de cada uno tuvo entre 2 y 17 golpes, con mediana 10.
- **Segundos por punto:** 17 partidos completos. La mediana es 11,6 s por punto, incluida la pausa entre puntos (rango 6,4–16,4).
- **Estimación derivada, no medida:** un ajuste por mínimos cuadrados de `durationSeconds` contra los puntos y golpes de esos 17 partidos da ≈5,7 s fijos por punto (saque, congelada, pausa) + ≈1,55 s por golpe. Con eso, el punto más largo de cada partido quedaría por debajo de ≈32 s (17 golpes). El de 24 golpes rondaría los 43 s, y no pertenece a un partido completo del respaldo. Es una cota gruesa, con un solo jugador y builds dev, y no dice nada de los usuarios de TestFlight.

**Lectura.** Con el piloto, el tope de 40 s se queda corto siempre. Con el único jugador real medido, casi todos los mejores puntos estimados caben en 40 s. La premisa «los mejores puntos duran más» se cumple en el arnés. Con personas está sin medir.

## 3. Opciones

Costos de memoria según la fórmula del encargo (1475 B × fps × s × 2 búferes, 60 fps). Entre paréntesis va la reserva real si `CapacityFrames` conserva el margen actual (×1,042) más los eventos.

### A. Subir el tope a 60, 90 o 120 s

| Tope | `CapacityFrames` | Total por fórmula | Total reservado | Diferencia con hoy (reservado) |
|---|---|---|---|---|
| 40 s (hoy) | 2500 | 7,08 MB | 7,40 MB | — |
| 60 s | 3750 | 10,62 MB | 11,08 MB | +3,68 MB |
| 90 s | 5625 | 15,93 MB | 16,61 MB | +9,21 MB |
| 120 s | 7500 | 21,24 MB | 22,15 MB | +14,75 MB |

- **CPU y GC:** el costo por cuadro no cambia, porque `Append` y los `Set*` escriben un solo cuadro. `Sample` hace una búsqueda binaria: 13 pasos con 7500 cuadros frente a 12 hoy. No hay GC por cuadro. Lo que crece es la reserva única al empezar el primer punto grabado (`ReplayRecorder.cs:82`). Una reserva de 11 a 22 MB en el heap administrado puede provocar una recolección o un tirón en ese saque. No está medido.
- **Código:** solo las dos constantes de `ReplayRecorder.cs:42-43` y su comentario, más una adenda a la spec (§2 y §6).
- **Pruebas:**
  - `ZReplayRecorderTests.cs:140-142` y `:327-337` usan `ReplayRecorder.MaxSeconds` como símbolo y se adaptan solas.
  - `ReplayBufferTests` y los búferes sintéticos de `ZReplayPlayer`, `ZReplayReticle`, `ZReplayAutoSlow` y `ZReplayDevTrigger` pasan su propio `40f` al constructor y no cambian.
  - b13b (`ZReplayAutoSlowTests.cs:460-466`): con 60 s, la semilla 3 (46,2 s) cabría entera. Entraría por primera vez la rama de igualdad exacta que pide la spec de la PR 6, que hoy no se ejercita. Su resultado se desconoce.
- **Riesgos:**
  - Memoria en el iPhone: no hay medición en el repositorio; la spec la dejó pendiente. El mínimo declarado es iOS 15 (`ProjectSettings.asset:199`), así que entran equipos con menos memoria que el iPhone 16 Pro.
  - Eventos: con 512 por punto, a 120 s, sin medición, no se puede asegurar que alcancen. Si se llenan, se pierden los primeros eventos (sonidos del comienzo); el ancla y el fin no, porque van al final.
  - `UserMetrics`: no cambia.

### B. Muestrear a menor frecuencia e interpolar

| Muestreo | 90 s | 120 s |
|---|---|---|
| 30 Hz | 7,97 MB | 10,62 MB |
| 20 Hz | — | 7,08 MB (lo mismo que hoy) |
| 15 Hz | — | 5,31 MB |

- **CPU y GC:** se escribe menos, la lectura es igual y no hay GC.
- **Código:**
  - `Capture` acumula el dt y graba un cuadro cada N.
  - Hace falta un cuadro forzado en cada contacto. Sin él, a 30 Hz una pelota a 28 m/s (la mayor `speed` de golpe registrada en las líneas `rally-point` del respaldo de §2) recorre 0,93 m entre muestras, y la interpolación corta la esquina del rebote: la pelota no toca la pared.
  - Variante: los últimos 40 s a 60 Hz y lo anterior a 15 Hz en un segundo anillo. Es más código.
- **Pruebas:** (b) de la PR 3, «cuadro grabado = pose viva» (`ZReplayRecorderTests.cs:87-106`), compara el último cuadro con la pose viva. En los cuadros que no se graban hay que redefinirla: es un cambio de criterio y necesita la autorización del PO.
- **Riesgos:**
  - Los swings y la estela se suavizan, porque la raqueta gira mucho en 33 a 66 ms.
  - La cámara lenta a 0,5× deja ver más la interpolación.
  - El ancla no cambia, porque sigue siendo un evento.

### C. Compactar el cuadro

- **C1, sin pérdida:** sacar del cuadro lo que no cambia durante el punto y guardarlo una vez por punto. La escala por pieza no es constante:
  - las extremidades estiran su largo (`R/Visual/VisualKit.cs:198`);
  - la raqueta del rival late al golpear (`R/Visual/CharacterView.cs:407`);
  - las zapatillas y la sombra son fijas (`:106`, `:112`).

  El ahorro máximo es de 360 B (hasta 1115 B por cuadro, −24 %). El real es menor y no está medido.
- **C2, cuantizado:**
  - posiciones en int16, con ≈0,24 mm de resolución en 16 m;
  - rotaciones en «smallest-three» de 32 bits, con un error del orden de 0,1°;
  - escala en int16 y alfa en un byte.

  El cuadro queda en 611 B. Total de los dos búferes: 4,40 MB a 60 s, 6,60 MB a 90 s y 8,80 MB a 120 s.
- **CPU y GC:** codificar unas 32 rotaciones y 50 vectores por cuadro y decodificar 2 cuadros por `Sample`, sin GC si se hace sobre arreglos reservados. Debe caber en el presupuesto de <0,1 ms por cuadro de la spec §2, y no está medido.
- **Código:** `ReplayBuffer` (almacenamiento, `Set*` y `Sample`) y nada más. La interfaz pública se conserva.
- **Pruebas:**
  - (b) de la PR 3 exige 1e-5 m y 0,01° (`ZReplayRecorderTests.cs:88-104`). C2 no cumple esas tolerancias. Cambiarlas es cambiar criterios (AGENTS §3) y solo se hace con la autorización del PO.
  - Las igualdades de `ReplayBufferTests` también se verían afectadas.
- **Riesgos:** temblor visible si la cuantización es gruesa, y un trabajo de implementación mayor que el de A.

### D. Recortar al tramo final del punto

Se mantienen los 40 s o se baja el tope, y se acepta perder el comienzo, pero sin que se note el corte:
- la repetición arranca en el primer golpe retenido, no a mitad de un vuelo;
- el título indica que es el final del punto (por ejemplo, «últimos 40 s»), o K pasa a contar los golpes visibles.

- **Memoria:** 0 MB extra. Bajar a 20 s ahorraría la mitad (3,54 MB por fórmula).
- **CPU y GC:** nada nuevo.
- **Código:** el inicio de `ReplayPlayer.Play` (`ReplayPlayer.cs:73`) y los textos de `RallyHud.Replay.cs:91` y `:108`.
- **Pruebas:** las del reproductor que suponen `Head = 0` al empezar, y las de texto del botón y del título. Cambiarlas es cambiar criterios de las PR 4 y 5 y necesita la autorización del PO.
- **Riesgos:** el jugador no ve el saque, y la línea `replay` seguiría informando `shots` del punto completo salvo que se decida otra cosa.

### E. Búfer dinámico

El búfer crece por bloques (por ejemplo, 10 s = 600 cuadros = 0,885 MB por bloque) hasta un tope alto, y cada búfer ocupa lo que dura su punto. Los puntos reales estimados (≤32 s) ocuparían unos 7 MB entre los dos búferes. Un punto del piloto de 163 s ocuparía unos 15 MB solo en su búfer.
- **CPU y GC:** las reservas ocurren durante el punto. Eso choca con «0 B de GC por cuadro» de la spec §2 y con la prueba (e) de la PR 3 (`ZReplayRecorderTests.cs:573-577`). Reservar los bloques de antemano lo convierte en la opción A. Usar memoria nativa evitaría que el contador lo viera, pero sería esquivar el criterio, no cumplirlo.
- **Código:** `ReplayBuffer` (índice de bloque y desplazamiento) y la política de liberación entre partidos.
- **Pruebas:** (e) y las de anillo de `ReplayBufferTests`.
- **Riesgos:** la memoria máxima depende del jugador, y puede haber tirones por reservas a mitad del punto.

## 4. Recomendación

Subir el tope a 60 s (opción A: `CapacityFrames` 3750, +3,7 MB, solo constantes), con la medición de memoria en el iPhone como condición previa, sin compactar ni decimar mientras los datos reales no muestren puntos de más de 60 s.

**Preguntas abiertas para el PO:**

1. ¿Qué duración tiene que cubrir la repetición: 60 s (cubre la estimación del único jugador medido), 90 s o 120 s (cubren gran parte de los puntos largos del piloto)?
2. ¿Autoriza medir la memoria de la app en el iPhone, dentro de una ventana §8, con el tope nuevo y antes de fusionar? Hoy no hay ninguna medición de memoria en el iPhone en el repositorio.
3. Si un punto supera el tope, ¿se mantiene el comportamiento actual (empieza a mitad del rally y dice «K golpes» del punto entero) o se agrega la opción D como complemento?
4. ¿Se agrega a la línea `replay` de `UserMetrics` un campo aditivo con los segundos retenidos o si hubo recorte, para medir con usuarios reales cuántas repeticiones se cortan?
5. Con 60 s, b13b de la PR 6 ejercitaría por primera vez la igualdad exacta sobre un punto entero (semilla 3). ¿Se acepta que esa rama entre en las puertas, con lo que resulte?
6. ¿Se agrega una guarda para que `CapacityFrames` no quede corto si algún día sube `targetFrameRate` (a 120 fps, hoy serían 20,8 s)?
7. Las opciones B, C2 y D cambian tolerancias o criterios de pruebas existentes. ¿Se descartan, o se piden como propuesta aparte?

## 5. Fuera de alcance

Esta propuesta no cambia ni autoriza cambios en:
- la física, el timing ni el margen de 25 ms;
- `BallSimulationHost`;
- los defaults `207da8f2c636` ni la SimulationKey `166a96e319c7`;
- `RallyParams`, presets ni hashes de §5 de AGENTS;
- criterios ni umbrales existentes, incluidas las tolerancias de las pruebas de la repetición.

Tampoco implementa nada, no corre puertas y no autoriza fusiones ni instalaciones fuera de AGENTS §2 y §8.
