# GREEN de la ronda de arreglo (hallazgos 2–6 de Codex sobre `73a3c35`) — repetición PR 6, spec #166

- Head probado: `a8e6a1cfb923f0a8a8c202d0e9e469863789fc02` (`head.txt`; árbol limpio salvo `scripts/device.env`, copiado sin leer, ignorado y borrado al terminar). Antes: `e849136` (tests de la ronda, RED por mutación en [`../red3/`](../red3/README.md)). Producción de esta ronda: solo `ReplaySlowWindow.Find`, que ahora recorre los eventos una vez (§5.1 de la spec), con el mismo comportamiento. Sin cambios en grabación, `BestPoint`, física, `RallyParams`, presets, hashes de §5, la línea `replay` ni scripts. Ningún test existente se editó.
- Filtros, una vez cada uno, con el lock de Unity: `scripts/test.sh editmode "ReplaySlowWindowTests"` → **9/9** (0 fallas, 0 omitidas); `scripts/test.sh playmode "ZReplayAutoSlow"` → **20/20** (0 fallas, 0 omitidas; los 16 de `ZReplayAutoSlowTests` y los 4 de `ZReplayAutoSlowHudTests`). XML: `editmode-results.xml`, `playmode-autoslow-results.xml`.
- No se corrieron EditMode ni PlayMode completos ni check-release (los ordena SC-PM). `ZReplayButton` no se repitió: `RallyHud` no cambió desde `green2/` (58/58).
- Evidencia histórica que se conserva sin tocar: [`../red/`](../red/README.md), [`../green/`](../green/README.md) (superada), [`../red2/`](../red2/README.md), [`../green2/`](../green2/README.md) (`8da7263` es su commit de código).

## Qué es RED y qué es guarda (esta ronda)

- **RED por aserción (mutación temporal de producción, no commiteada):** el caso discriminante de P1b (hallazgo 2) y la guarda de `autopilotSeen` en `OpenPilotResult` (hallazgo 3; hace fallar b10, b11 y b12). Detalle en `red3/`. Con la producción real pasan.
- **Guardas (G), pasan con producción real y no se vieron fallar:** b7 (+1 por contacto audible en el cuadro que lo cruza, +0 por el suave, 0 entre eventos), b9 (`AutoSlowActive`, avance 1× y 0,5× en el tramo medido), b11 (carga completa de siete claves y `matchId` del `match-start`), b12 (medido antes de la ventana y con música y cabezal avanzando juntos por ambos bordes), a3 (invariante documentada), a5 (`found == 20000`) y la segunda mitad de b10 (reapertura medida con `Head`, botón apagado).
- **Hallazgo 2:** el caso nuevo `PlayBest_OnALongestRally_IgnoresAWindowThatPlayFindsInTheSameBuffer` usa la selección real del grabador hecha «Rally más largo» con la API pública de `BestPoint` (`Reset`, luego un punto que el humano no ganó) y llena el búfer propio del grabador con un punto que sí tiene golpe final: `Play(buffer, 1×, true)` encuentra la ventana y `PlayBest(1×, true)` sigue a 1×; con un `HumanWon` el mismo búfer sí la activa. **Resultado histórico de b13a (semilla 9):** pasó también en el RED original (con el cuerpo neutro no había ventana porque el punto no tiene `HumanStroke`), así que no discriminaba el filtro; sigue como observación del partido real y la discriminación la da el caso nuevo.
- **Hallazgo 5, `Find`:** ahora un solo recorrido (conserva el último `HumanStroke` hasta el primer `PointEnd`); a1–a5 verdes. **a3:** `PointEnd ≤ Duration` es un invariante de `ReplayBuffer` (el evento lleva la hora del último cuadro), así que el caso `Duration` empata con `PointEnd` y el recorte por `Duration` no se discrimina aislado; queda escrito en el test.

## Hallazgo 1 (b13b, bloqueante): NO resuelto como lo pide Codex; se eleva a Rafael

El barrido de `red3/` muestra que en este arnés **ningún** «Mejor punto» cabe entero en el búfer (42–163 s frente a 40 s): la igualdad exacta sobre un punto íntegramente retenido no se puede ejercitar sin cambiar el escenario aprobado, y no se inventa (P13, AGENTS §3). Lo que hace b13b ahora, sobre el escenario aprobado (piloto, Easy, Fondista, semilla 3), con un observador que lleva **su propio reloj absoluto de los cuadros** del grabador (suma en la misma aritmética de `float` los segundos que el grabador guarda por cuadro) y sella con él cada golpe aplicado y el fin del punto:

- Salida de esta corrida: `seed 3, point 5: 46.2 s, held whole: False; observer strokes 11, kept by the buffer 10, HumanStroke events before the end 10`.
- El búfer contiene **exactamente** los golpes del observador que caen dentro de lo que retuvo (10 de 11: el primero quedó antes del cuadro más viejo, comprobado por signo), y cada uno cae en su posición (tolerancia heredada `1e-4`).
- La distancia del último golpe al fin del punto coincide con la del observador (`1e-4`): si el grabador perdiera el último golpe y anclara el penúltimo, fallaría (los golpes distan segundos).
- Si algún día el punto cupiera entero, el mismo test exige la igualdad golpe a golpe.
- **Lo que no prueba:** que el conteo de la spec (§6, b13b) coincida sobre un punto íntegramente retenido. El criterio de la spec no se cambió. Opciones para Rafael: (a) aceptar esta comprobación sobre el sufijo retenido; (b) autorizar otro escenario del arnés (nivel, estilo de rival o piloto) que produzca un punto corto; (c) otra cosa que él decida.

## Observación sin causa (b13b): el desfase ancla–giro

El giro máximo de la pelota dibujada (el método busca el mayor ángulo en ±1 s alrededor del ancla y no identifica qué contacto lo causa) quedó a **+0,033 s** (`green/`) y a **+0,150 s** (`green2/` y esta corrida, con 134,7°) del ancla, con la misma ventana de 1,731 s y la misma distancia al `PointEnd` de 1,231 s. Se conservan ambos valores como observación **sin causa establecida**; no cambia ningún criterio.

## P13 y la reflexión

La reflexión de b10–b12 (limpiar `RallyHud.autopilotSeen`) es una decisión de SC-PM, sin costura de producción. La consulta a Rafael que pide P13 **no consta en el registro**; queda por acreditar. En esta ronda se añadió que, con el piloto apagado y el campo aún en `true`, la fila de la repetición sigue oculta antes de limpiarlo.
