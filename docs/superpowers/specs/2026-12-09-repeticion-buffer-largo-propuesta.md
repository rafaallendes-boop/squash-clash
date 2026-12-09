# Repetición más larga que 40 s — propuesta (solo documentación)

9 dic 2026. Base `main` `08f17eb`. Encargo de SC-PM a pedido de SC-Lead. Redactó Claude (Opus); no hay revisión independiente (§2 de AGENTS). No se tocó código, tests, escenarios ni scripts, no se abrió Unity y no se corrió ninguna puerta. Esta propuesta no decide nada: las decisiones son del PO (§4 y §5).

**Ronda r1 (9 dic).** Cambios por la revisión de Codex («CAMBIOS SOLICITADOS» sobre `911faae5`):
- se retiran la cota de 32 s por punto y la conclusión sobre los puntos humanos (§2);
- se corrige el riesgo de los 512 eventos (§1 y §3 A);
- se explicitan las decisiones del PO: el tope de 40 s de la spec y la línea `replay` (§4 y §5);
- se precisan B, C2, D, la cita de b13b y el alcance de los 60 fps.

Rutas: `R/` = `Assets/SquashClash/Runtime/`, `C/` = `Assets/SquashClash/Core/`, `T/` = `Assets/SquashClash/Tests/`.

## 1. Comportamiento actual (verificado en `08f17eb`)

**Constantes del grabador.** `R/Visual/ReplayRecorder.cs:42-43`: `MaxSeconds=40f`, `TailSeconds=1f`, `MaxFrameSeconds=.25f`, `CapacityFrames=2500`, `EventCapacity=512`. El comentario dice «40 s at 60 fps with some margin»: 2500 cuadros son 41,7 s a 60 fps. El juego fija `Application.targetFrameRate = 60` (`R/App/AppBootstrap.cs:203`). En iOS esa es la frecuencia que rige. En escritorio (editor y pruebas), con VSync activo, puede prevalecer VSync: `ProjectSettings/QualitySettings.asset` tiene `vSyncCount: 1` en cuatro de sus seis niveles ([documentación de Unity](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/application/targetframerate)). La cifra de 60 fps de esta propuesta vale para iOS.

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

Con los 2500 cuadros reservados, cada búfer ocupa 3.687.500 B. Los 512 eventos suman 10.240 B (20 B cada uno, `:40-42`, `:55-56`). En total son ≈3,70 MB por búfer y ≈7,40 MB los dos. Son tamaños calculados de los arreglos, no una medición de memoria. La cifra de 3,55 MB por búfer y 7,1 MB en total de la spec §2 corresponde a 1475 × 60 × 40 sin el margen.

**Recorte por tope** (`ReplayBuffer.Append`, `:70-79`):
- con el anillo lleno, se descarta el cuadro más viejo (`:73`);
- después se descartan los cuadros más viejos mientras el tramo retenido supere `MaxSeconds` (`:76`);
- por último se descartan los eventos anteriores al primer cuadro retenido (`:78`).

El reloj del búfer es la suma de los dt. Cada dt queda limitado a `MaxFrameSeconds` (`ReplayRecorder.cs:159`), así que un tirón no expulsa el punto. Como ya observó Codex en la PR 3, con tirones el tope de 40 s abarca más tiempo de pared.

**Qué tope manda.** A 60 fps manda `MaxSeconds`. Si la captura se sostuviera por encima de 62,5 fps, mandaría `CapacityFrames`: a 120 fps, 2500 cuadros son solo 20,8 s, y ninguna prueba ni comentario avisaría. En iOS no pasa hoy porque `targetFrameRate` vale 60. Es un riesgo latente, aparte de las opciones de §3.

**Eventos (512).** El anillo de eventos es independiente del de cuadros.
- **Descarte.** Cuando está lleno, `Add` descarta el evento más viejo (`:112-118`, descarte en `:115`) **aunque su cuadro siga retenido**. Cualquier evento, también un `HumanStroke`, se pierde cuando se le acumulan 512 eventos posteriores, aunque falten menos de 39 s para el fin del punto.
- **Fechado.** Los eventos llevan la hora del cuadro más nuevo ya guardado (`:106`, `:117`).
- **Costo en la reproducción.** `ReplayPlayer.Show` (`R/Visual/ReplayPlayer.cs:130-143`) recorre todos los eventos retenidos en cada cuadro (`:136-142`), así que el costo crece con la ocupación del anillo.
- **Sin medición.** El repositorio no mide cuántos eventos deja un punto ni a qué ritmo: contactos no persistentes, golpes del humano, swings del rival y fin del punto.

**Cámara lenta automática.** `C/Rally/ReplaySlowWindow.cs:12-33` busca el primer `PointEnd` y el último `HumanStroke` anterior a él (el ancla). Abre la ventana desde 0,5 s antes del ancla hasta el fin del punto, con un máximo de 2,0 s después del ancla (`R/Visual/ReplayPlayer.cs:21`, `:74`). Solo se usa con «Mejor punto» (`:85`).

**Un punto de más de 40 s.** Spec de la repetición §6: «Puntos de más de 40 s pierden el principio». Concretamente:
- se pierden el saque y los primeros golpes, y la repetición empieza a mitad del rally en el cuadro más viejo retenido (`Head = 0`, `ReplayPlayer.cs:73`);
- se pierden los eventos de ese tramo, entre ellos los sonidos de contacto (`ReplayBuffer.cs:78`);
- el título sigue diciendo «Punto N · K golpes», con K igual a todos los golpes del punto, porque sale del conteo y no del búfer (`R/Rally/RallyHud.Replay.cs:91`, `:103`, `:108`). La línea `replay` de `UserMetrics` lleva ese mismo `shots` (`C/Diagnostics/UserMetrics.cs:17`, `:90`, `:96`).

**Ancla (P12a de la spec de la PR 6).** Hay dos vías por las que se pierde el ancla, y entonces no hay ventana y la repetición va entera a 1× (P12a):
- **Por tiempo:** el búfer guarda los últimos 40 s, con la cola de ≤1 s después del fin incluida. El ancla sale del tramo retenido si entre tu último golpe y el fin del punto pasan unos 39 s.
- **Por eventos:** el anillo de 512 la descarta si después de ella se acumulan 512 eventos, sin importar los segundos.

En la semilla 3 del arnés, el último golpe quedó a 1,231 s del fin (`docs/validation/evidence/2026-12-07-repeticion-pr6/green3/README.md:27`). Que el ancla sobreviva en los puntos largos reales no está medido. Los golpes anteriores al ancla quedan más expuestos al descarte por eventos.

## 2. Datos sobre la duración de los puntos

**La duración por punto en partidas humanas no está medida.** No está en el repositorio ni en las métricas:
- `point-end` no lleva duración (`UserMetrics.cs:16`);
- `rally-point` lleva los golpes del punto, pero no los segundos;
- `match-end` lleva solo la `durationSeconds` del partido entero (`UserMetrics.cs:11`).

El respaldo local de métricas del iPhone (instalación `08f17eb`, 8 dic) está fuera del repositorio, es de un solo jugador y viene de builds dev. Tiene esas mismas líneas, así que tampoco da la duración de cada punto. En la primera versión de esta propuesta se estimó una cota de ≈32 s por punto con un ajuste sobre duraciones de partidos completos. **Se retira:** un ajuste sobre totales de partido no acota ningún punto individual. Con eso se retira también la conclusión de que casi todos los mejores puntos humanos caben en 40 s.

**Lo que la evidencia sí sostiene: el barrido del piloto automático.** Viene de la PR 6 (`docs/validation/evidence/2026-12-07-repeticion-pr6/red3/README.md:21-42`), con un solo escenario: piloto, Easy, Fondista, semillas 3 a 20. El «Mejor punto» elegido dura entre 42,3 y 162,8 s, y en las 18 semillas supera los 40 s. La PR 3 registró 46,18 s con la semilla 3 (`docs/reviews/2026-12-06-repeticion-pr3.md:39`). Para que un punto quepa entero, su duración más 1 s de cola no puede pasar el tope:

| Tope | Semillas cuyo «Mejor punto» cabe entero (solo ese escenario) |
|---|---|
| 40 s | 0 de 18 |
| 60 s | 7 de 18 |
| 90 s | 12 de 18 |
| 120 s | 13 de 18 |
| 165 s | 18 de 18 |

**Lectura.** En ese escenario del piloto, el tope de 40 s se queda corto siempre. Cuánto cubriría cada tope en partidas humanas no se puede afirmar con la evidencia actual.

## 3. Opciones

Los costos de memoria siguen la fórmula del encargo: 1475 B × fps × s × 2 búferes, a 60 fps. La columna «reservado» suma el margen actual de `CapacityFrames` (×1,042) y los eventos. Son tamaños calculados, no medidos.

### A. Subir el tope a 60, 90 o 120 s

| Tope | `CapacityFrames` | Total por fórmula | Total reservado | Diferencia con hoy (reservado) |
|---|---|---|---|---|
| 40 s (hoy) | 2500 | 7,08 MB | 7,40 MB | — |
| 60 s | 3750 | 10,62 MB | 11,08 MB | +3,68 MB |
| 90 s | 5625 | 15,93 MB | 16,61 MB | +9,21 MB |
| 120 s | 7500 | 21,24 MB | 22,15 MB | +14,75 MB |

- **Decisión del PO.** Esta opción **sustituye el tope de 40 s** que fija la spec original (`docs/superpowers/specs/2026-12-04-repeticion-mejor-punto.md:23`, y el riesgo aceptado en `:65`). Hace falta una decisión expresa del PO antes de implementarla (§5).
- **CPU y GC al grabar:** el costo por cuadro no cambia, porque `Append` y los `Set*` escriben un solo cuadro. `Sample` hace una búsqueda binaria: 13 pasos con 7500 cuadros frente a 12 hoy. No hay GC por cuadro.
- **Reserva única:** crece la reserva al empezar el primer punto grabado (`ReplayRecorder.cs:82`), con los dos búferes a la vez. Una reserva de 11 a 22 MB en el heap administrado puede provocar una recolección o un tirón en ese saque. No está medido.
- **CPU al reproducir:** aunque `EventCapacity` siga en 512, un tope más largo retiene más eventos por punto. El recorrido de `Show` en cada cuadro (§1) puede crecer hasta 512 eventos. No está medido.
- **Código:** solo las dos constantes de `ReplayRecorder.cs:42-43` y su comentario, más una adenda a la spec (§2 y §6). `EventCapacity` se queda en 512 salvo que la medición diga otra cosa.
- **Pruebas:**
  - `ZReplayRecorderTests.cs:140-142` y `:327-337` usan `ReplayRecorder.MaxSeconds` como símbolo y se adaptan solas.
  - `ReplayBufferTests` y los búferes sintéticos de `ZReplayPlayer`, `ZReplayReticle`, `ZReplayAutoSlow` y `ZReplayDevTrigger` pasan su propio `40f` al constructor y no cambian.
  - b13b: la condición y las aserciones del punto entero ya existen (`ZReplayAutoSlowTests.cs:478-484`). El PO aceptó probar b13b sobre el tramo retenido (`docs/reviews/2026-11-18-po-approvals.md:258`, 7 dic). Con 60 s, si la semilla 3 (46,2 s) cabe entera, corre la aserción del punto entero que ya está escrita. Hoy esa rama no se ejercita y su resultado se desconoce. No hace falta un test nuevo ni un cambio de criterio.
- **Riesgos:**
  - Memoria en el iPhone: no hay medición en el repositorio; la spec la dejó pendiente. El mínimo declarado es iOS 15 (`ProjectSettings.asset:199`), así que entran equipos con menos memoria que el iPhone 16 Pro.
  - Eventos: con más segundos retenidos para los mismos 512 eventos, es más probable que se pierdan eventos dentro del tramo retenido (§1): sonidos de contacto, golpes intermedios y, en el límite, el ancla.
  - `UserMetrics`: no cambia.
- **Medición previa:** antes de fusionar, la medición de la opción de 60 s en el iPhone tiene que cubrir:
  - la ocupación y las pérdidas de eventos por punto;
  - la CPU de la captura (presupuesto de <0,1 ms por cuadro de la spec §2, también pendiente según `docs/reviews/2026-12-06-repeticion-pr3.md:58`);
  - la CPU de la reproducción;
  - el pico de memoria al reservar los dos búferes.

### B. Muestrear a menor frecuencia e interpolar

| Muestreo | 90 s | 120 s |
|---|---|---|
| 30 Hz | 7,97 MB | 10,62 MB |
| 20 Hz | — | 7,08 MB (lo mismo que hoy) |
| 15 Hz | — | 5,31 MB |

- **CPU y GC:** se escribe menos, la lectura es igual y no hay GC.
- **Código:** `Capture` acumula el dt y graba un cuadro cada N. Variante: los últimos 40 s a 60 Hz y lo anterior a 15 Hz en un segundo anillo; es más código.
- **El rebote:** a 30 Hz, una pelota a 28 m/s (la mayor `speed` de golpe registrada en las líneas `rally-point` del respaldo de §2) recorre 0,93 m entre muestras, y la interpolación corta la esquina: la pelota no toca la pared. Forzar un cuadro al recibir un contacto no garantiza capturar el rebote:
  - `ContactRaised` llega en `Update` (`ReplayRecorder.cs:93-99`);
  - el evento se fecha con el último cuadro ya guardado (`ReplayBuffer.cs:106`, `:117`);
  - la pose se lee después, en `LateUpdate` (`ReplayRecorder.cs:70`), con la posición dibujada de ese cuadro, que no es la del instante del contacto.

  Habría que guardar la posición del contacto aparte, y eso cambia el formato del búfer.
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
- **CPU y GC:** en cada cuadro hay que codificar 32 rotaciones, 49 posiciones (pelota, 2 raíces, 30 piezas y 16 puntos de estela) y 30 escalas. En cada `Sample` hay que decodificar 2 cuadros. No hay GC si se trabaja sobre arreglos reservados. Debe caber en el presupuesto de <0,1 ms por cuadro de la spec §2, que sigue sin medirse en el iPhone (`docs/reviews/2026-12-06-repeticion-pr3.md:58`).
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
- **Código:** el inicio de `ReplayPlayer.Play` (`ReplayPlayer.cs:73`) y los textos de `RallyHud.Replay.cs:91` y `:108`. Si D adelanta `Head`, tiene que adelantar también el cursor de audio:
  - `Play` deja `eventsDone = -1` (`:73`);
  - `Show` hace sonar los contactos con `eventsDone < hora ≤ Head` (`:136-142`).

  Si solo se adelanta `Head`, sonarían de golpe todos los contactos anteriores al nuevo inicio.
- **Pruebas:** las del reproductor que suponen `Head = 0` al empezar, y las de texto del botón y del título. Cambiarlas es cambiar criterios de las PR 4 y 5 y necesita la autorización del PO.
- **Riesgos:** el jugador no ve el saque, y la línea `replay` seguiría informando `shots` del punto completo salvo que se decida otra cosa.

### E. Búfer dinámico

El búfer crece por bloques (por ejemplo, 10 s = 600 cuadros = 0,885 MB por bloque) hasta un tope alto, y cada búfer ocupa lo que dura su punto. Un punto de 40 s ocuparía 4 bloques (3,54 MB). Un punto del piloto de 163 s ocuparía unos 15 MB solo en su búfer. Cuánto ocuparía con puntos humanos no se puede estimar (§2).
- **CPU y GC:** las reservas ocurren durante el punto. Eso choca con «0 B de GC por cuadro» de la spec §2 y con la prueba (e) de la PR 3 (`ZReplayRecorderTests.cs:573-577`). Reservar los bloques de antemano lo convierte en la opción A. Usar memoria nativa evitaría que el contador lo viera, pero sería esquivar el criterio, no cumplirlo.
- **Código:** `ReplayBuffer` (índice de bloque y desplazamiento) y la política de liberación entre partidos.
- **Pruebas:** (e) y las de anillo de `ReplayBufferTests`.
- **Riesgos:** la memoria máxima depende del jugador, y puede haber tirones por reservas a mitad del punto.

## 4. Recomendación

Subir el tope a 60 s (opción A: `CapacityFrames` 3750, +3,7 MB calculados, solo constantes) como candidato a medir en el iPhone, con decisión expresa del PO sobre el tope y la medición de eventos, CPU y pico de memoria como condición previa a fusionar.

**Preguntas abiertas para el PO:**

1. ¿Autoriza sustituir el tope de 40 s de la spec original (§2 y §6) por uno mayor? ¿Cuál: 60, 90 o 120 s? En el escenario del piloto cubren 7, 12 y 13 de 18 «Mejores puntos». En partidas humanas no está medido.
2. ¿Autoriza medir en el iPhone, dentro de una ventana §8, con el tope nuevo y antes de fusionar? La medición cubriría la ocupación y las pérdidas de eventos, la CPU de captura y de reproducción y el pico de memoria al reservar los dos búferes. Hoy no hay ninguna medición de memoria en el iPhone en el repositorio.
3. Si un punto supera el tope, ¿se mantiene el comportamiento actual (empieza a mitad del rally y dice «K golpes» del punto entero) o se agrega la opción D como complemento?
4. ¿Se agrega a la línea `replay` de `UserMetrics` un campo con los segundos retenidos o si hubo recorte? **Sería un cambio de formato:**
   - P8 de la spec de la PR 6 fija que la línea no cambia de forma y que un campo nuevo necesita otro sí (`docs/superpowers/specs/2026-12-07-repeticion-pr6-camara-lenta-automatica.md:193`);
   - b11 compara el JSON exacto de siete claves (`T/PlayMode/ZReplayAutoSlowHudTests.cs:183-186`).

   Solo se haría con una decisión expresa del PO, que incluye cambiar el criterio de b11.
5. ¿Se agrega una guarda para que `CapacityFrames` no quede corto si algún día sube `targetFrameRate`? Con una captura sostenida a 120 fps, hoy serían 20,8 s.
6. Las opciones B, C2 y D cambian tolerancias o criterios de pruebas existentes. ¿Se descartan, o se piden como propuesta aparte?

Sobre b13b no hay pregunta nueva: la rama del punto entero ya existe y el PO aceptó la comprobación sobre el tramo retenido (§3 A).

## 5. Fuera de alcance y decisiones pendientes

Esta propuesta no cambia ni autoriza cambios en:
- la física, el timing ni el margen de 25 ms;
- `BallSimulationHost`;
- los defaults `207da8f2c636` ni la SimulationKey `166a96e319c7`;
- `RallyParams`, presets ni hashes de §5 de AGENTS;
- criterios ni umbrales existentes, incluidas las tolerancias de las pruebas de la repetición y el formato de la línea `replay` (P8, b11).

**Excepción pendiente de aprobación:** la opción A sustituye el tope de 40 s de la spec original (`2026-12-04-repeticion-mejor-punto.md:23` y `:65`). No se implementa sin una decisión expresa del PO (pregunta 1).

Tampoco implementa nada, no corre puertas y no autoriza fusiones ni instalaciones fuera de AGENTS §2 y §8.
