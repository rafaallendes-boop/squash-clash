# SP-58 · Diagnóstico: el saque globo siempre termina en el vidrio (solo diagnóstico)

8 dic 2026. Rama `sc/diag-saque-globo` desde `main` `796b780`. Lo escribió Claude (Opus) y no implementa nada: no cambia código, presets, RallyParams, pruebas ni hashes. Evidencia y método en [evidence/2026-12-08-saque-globo/](evidence/2026-12-08-saque-globo/README.md). Las cifras salen de una réplica de P2 en Python, validada al milímetro contra cifras de Unity ya registradas. No se corrió Unity.

Pedido: Rafael (llamada 11:39, relatada por SC-Lead) dice que el saque globo siempre termina chocando contra el vidrio. SC-Lead opina, sin que sea una decisión, que un buen globo debería morir en la esquina de atrás. Desde las 11:41 la delegación de Rafael permite proponer cambios a RallyParams, presets, criterios y umbrales. La física general y el margen de 25 ms siguen fuera.

## 1. Causa raíz

**El globo está diseñado para botar a ≤ 0,75 m del vidrio, y con la física P2 cualquier saque que bota tan atrás llega al vidrio con fuerza.** No es mala suerte ni un error de código. Lo producen tres decisiones encadenadas:

1. **El objetivo del globo es botar al fondo.**
   - El diseño del 20 nov eligió globos que botan en z 9,71 / 9,32 (`docs/superpowers/specs/2026-11-20-serve-design.md:137`). Para llegar a ese rincón «ya necesitan 18 m/s» (`:66`).
   - Ese bote quedó congelado como criterio en `Assets/SquashClash/Tests/EditMode/Rally/ServeTests.cs:40`: `BounceZ >= 9f`, con el mensaje «bounces in the back corner». La prueba se llama `…_AndDiesInTheBackCorner` (`:34`), pero nunca mira qué pasa después del bote: el ayudante `Fly` corta en el primer bote (`:23`).
   - En #124 las miras se re-eligieron con el mismo criterio (`Tests/Experiments/EditMode/ServeAimsSearch.cs:52`; `docs/superpowers/specs/2026-11-26-posiciones-saque.md:29`). Así quedaron las miras vigentes (`Core/Rally/RallyParams.cs:41`): globo der. (3,55; 3,5) a 18 m/s, izq. (2,8; 3,4) a 18 m/s. Ambos botan en el último 0,2 m antes del vidrio.
2. **El drive empuja al globo todavía más atrás.** `ServeTests.cs:50` exige que el drive bote al menos 0,4 m antes que el globo. El drive derecho bota en z 9,14, así que el globo derecho tiene que botar en z ≥ 9,54, a menos de 0,21 m del vidrio.
3. **La física no deja morir una pelota que bota tan atrás.**
   - P2 no tiene arrastre ni efecto (`Core/Simulation/AnalyticBallSimulation.cs:42-50`). El piso devuelve el 45 % de la velocidad vertical, y su fricción solo quita parte de la horizontal (`physics.floor.restitution` 0,45 y `physics.floor.friction` 0,3 en `Runtime/Resources/DefaultPreset.json`).
   - El globo de hoy sale del frontis con 9 m/s hacia el fondo y llega al bote con unos 8 m/s hacia el fondo. Después del bote sale con unos 4,5 m/s hacia el fondo y 3,6 m/s hacia arriba, y vuela unos 3 m antes de botar otra vez.
   - Con el bote a menos de 0,75 m del vidrio, el choque con el vidrio es seguro. El vidrio devuelve el 55 % (`physics.back.restitution`), y la pelota vuelve a salir hacia la cancha.

**Medido** (`evidence/…/cases.tsv`; t en segundos de simulación desde el saque):

| Globo de hoy | Cuadro der. (3,55; 3,5; 18) | Cuadro izq. (2,8; 3,4; 18) |
|---|---|---|
| Lateral | z 7,71 a 1,83 m de altura | z 7,48 a 1,74 m |
| **Primer contacto con el fondo** | **el vidrio ANTES de botar**, t 1,455: (x 5,93; y 0,15 m), a **8,15 m/s** contra el vidrio | bote en z 9,55 (x 0,49), t 1,441 |
| Después | bota en z 9,63, a 0,04 m del vidrio | vidrio 0,04 s después, a 0,15 m de altura y **4,72 m/s** |
| Segundo bote | z 8,54: **sale 1,21 m del vidrio** | z 8,60: **sale 1,15 m** |

El drive tampoco muere: toca el vidrio a 8,4–8,5 m/s y sale 0,98 / 1,20 m.

**Generalidad** (`grid.tsv`, 15.008 saques legales desde los dos cuadros):

- **De los 6.014 saques legales que botan en z ≥ 8,0 m, los 6.014 tocan el vidrio antes del segundo bote.** Ninguno se salva.
- De los 2.550 que botan en z ≥ 9, 1.212 tocan el vidrio antes de botar, y ninguno sale menos de 0,62 m.
- Las 206 formas que cumplen hoy `ServeTests` como globo tocan el vidrio las 206 (112 antes del bote). Contra el vidrio llevan entre 2,7 y 7,2 m/s (mediana 7,2) y salen entre 0,69 y 1,9 m (mediana 1,13).
- **Con el criterio actual, «siempre termina en el vidrio» es literalmente cierto.** Ninguna mira ni velocidad lo evita sin cambiar el criterio o la física.

**Lo que sí muere** existe y es legal: 136 globos que tocan la lateral y botan pegados a ella, y cuyo segundo bote queda a ≤ 0,5 m del vidrio. 58 de ellos ni siquiera lo tocan. **Todos botan entre z 6,96 y 8,40**, es decir, en la mitad del cuarto trasero y no al fondo. Son más lentos (13–15,5 m/s) y llegan al rincón con el segundo bote, que es lo que hace un globo real.

## 2. Propuestas

Las tres cambian solo miras y velocidades del globo en `RallyParams` (`Core/Rally/RallyParams.cs:41`), sin tocar código del juego, física ni el margen de 25 ms. El drive no cambia.

**Hashes, iguales para las tres:**

- **Cambian** (las cifras nuevas se miden en Unity al implementar):
  - RallyParams `249979628e7c`, fijado en `Tests/EditMode/Rally/RivalAiTests.cs:63`;
  - con «Saque nuevo» apagado, `45faf866376c` (`:62`), porque el hash incluye todos los campos;
  - la proyección sin `HumanServeEarlyMs`, `d39cb1b9f9c9` (`ServeReceptionMarginTests.cs:14`);
  - la histórica apagada, `c1c3beb5e744` (`RivalAiTests.cs:61`).
- **No cambian:**
  - defaults `207da8f2c636` (RallyParams no está en el preset) y SimulationKey `166a96e319c7` (sale solo de `physics.*` y `court.*`, `Core/Config/EffectiveConfig.cs:46`);
  - las proyecciones sin `ServeKind*` (`b2311f168c30`, `5cdbb01e4621`, `0f58580f44ea`, `0fe523164363`, `13f88c8d1db2`);
  - P0 y P0-calib-1.

| | **P1 · Globo alto y lento (recomendada)** | P2 · Globo medio al rincón | P3 · Globo al fondo, más suave |
|---|---|---|---|
| Miras der. / izq. (x; altura; m/s) | (3,60; 4,40; 13,5) / (2,80; 4,40; 13,5) | (3,70; 3,50; 15,0) / (2,70; 3,50; 15,0) | (3,50; 4,40; 14,5) / (2,90; 4,40; 14,5) |
| Campos | `ServeKindLob{Right,Left}{AimX,AimY,Speed}` (6) | los mismos (no cambian `LobRightAimY` ni `LobLeftAimX`) | los mismos 6 |
| Altura al pasar por la T / ápice (hoy 3,05 / 3,75 m) | **3,01 / 4,66** | 1,97 / 3,62 | 3,63 / 4,76 |
| Lateral | z 6,73 a 1,79 m | z 6,97 a 0,64 m | z 7,18 a 2,27 m |
| Primer bote (t) | z 8,10, a 0,36 m de la lateral (1,69 s) | z 7,54, a 0,15 m (1,45 s) | z 9,09, a 0,48 m (1,71 s) |
| Vidrio | después del bote, a 0,47 m de altura y **2,33 m/s** | a 0,30 m y **3,49 m/s** | a 0,72 m y 2,73 m/s |
| Segundo bote: sale del vidrio | **0,22 m** | 0,26 m (con 14,5 m/s no toca el vidrio y sale 0,20 m; bota en z 7,18) | 0,77 m |
| Robustez (vecinos ±0,1 m / ±0,5 m/s que siguen saliendo ≤ 0,5 m) | 19/26 | 20/27 | — (no cumple ninguno) |
| Paso más cercano al restador, bajo 1,82 m | 1,33 m (cápsula 0,30 m) | 1,48 m | — |
| ¿Cumple `ServeTests` de hoy? | No: `:40` (z ≥ 9) y `:50` (drive 0,4 m más corto) | No: los mismos | `:40` sí; `:50` no en el cuadro der. (9,09 < 9,14 + 0,4) |

- Las tres necesitan una **decisión de criterio de SC-Lead**: cambiar `ServeTests.cs:40` y `:50`. Para P1 y P2 se propone lo siguiente:
  - globo: frontis ≥ 3,4 m, lateral antes del bote, bote a < 0,5 m de la lateral del restador, sin vidrio antes del bote y segundo bote a ≤ 0,5 m del vidrio;
  - drive: frontis ≤ 2,6 m, sin lateral, más rápido, y bote en el centro (≥ 1,5 m de la lateral; hoy 2,61 / 2,81) en vez de «0,4 m más corto que el globo».
  - El criterio del diseño M3 (bote en z ≥ 7,5, `serve-design.md:77`) se cumple en P1 y P2.
- **P1:** el globo sigue alto (pasa por la T a la misma altura que hoy y su ápice está más arriba) y muere en la esquina. Bota antes, en la mitad del cuarto, y llega al rincón con el segundo bote. Va más lento: bota 0,2–0,25 s más tarde. Mira cerca de la línea de fuera del frontis (4,40, con la línea en 4,57): la validación de `Forecast` en Unity lo confirma o lo descarta.
- **P2:** cambia menos la altura del frontis, pero baja el globo al pasar por la T (1,97 m). Queda más a tiro de volea y se parece menos a un globo.
- **P3:** conserva el bote al fondo. Choca más suave con el vidrio (2,73 frente a 8,15 m/s), pero **sigue chocando siempre** y sale 0,77 m. No resuelve el pedido.
- **Descartado (física general, prohibido):** bajar `physics.back.restitution` o `physics.floor.*`. Cambiaría todos los peloteos, los defaults y SimulationKey.

**Riesgos comunes de P1–P3**, todos a medir y ninguno a suponer:

- la tasa de recepción del humano al saque del rival (hoy 99,02 %, aceptada en #124) y la del rival;
- M1 por estilo;
- `FatigueArmRallyTests.A6`, que exige ≥ 1 vector de cansancio con las miras;
- las pruebas de PlayMode sensibles a la recepción del saque del rival (`ZServeReceptionMarginTests`, `ZRingClosePulseMatchTests` U1a, `ZFirstMatchHintsTests`; ver `docs/reviews/2026-11-26-posiciones-saque.md`).

## 3. Recomendación

**P1.** Es la única que deja el globo alto, como hoy, y hace que muera en la esquina: toca el vidrio bajo y despacio y sale 0,22 m. Hoy lo golpea antes o justo después del bote, a 4,7–8,2 m/s, y sale 1,2 m. Se implementa con 6 campos de `RallyParams` y un cambio de criterio en `ServeTests`. Decide SC-Lead con la delegación ampliada. Si la recepción del humano cae fuera de lo que SC-Lead acepte, el siguiente candidato es P2.

## 4. Verificación

**Sin iPhone** (Unity con lock, en una PR de implementación):

1. **RED:** nuevas aserciones del globo en `ServeTests`, más el cambio de criterio del drive. Tienen que fallar por aserción con las miras de hoy, que tocan el vidrio.
2. **Control de la réplica:** una prueba explícita que imprima `ctx.Predict` de los 4 globos nuevos y compare el bote, el vidrio y el segundo bote con `cases.tsv` (tolerancia de 1 cm).
3. **GREEN:** `ServeTests`, `ServePositionsTests` (bote ≥ 0,3 m dentro del cuarto y sin pasar por la cápsula del restador) y `Forecast` legal en los dos cuadros.
4. **Medición antes/después** con `ServePositionsExperiment` (mismas semillas, 100 partidos por estilo). Recepción del humano y del rival; SC-Lead fija el umbral antes de medir. M1 por estilo con `ServeDiagnosisExperiment`.
5. **Puertas:** EditMode completo (incluidas las firmas de RallySim y A6), PlayMode completo, **AutoQA mvp** y check-release. AutoQA es obligatorio porque la trayectoria del saque alimenta el plan de recepción.

**En el iPhone**, tras una build en ventana §8:

- **Globo del rival desde los dos cuadros:** que toque la lateral, bote pegado a ella en la mitad del cuarto trasero y muera junto al vidrio, con poco rebote y sin volver a la cancha.
- **Globo propio, apuntando alto:** lo mismo.
- **Recepción:** si se puede devolver, si el anillo ámbar y el blanco se leen bien, si aparece la volea, y si el bote, que ahora es más lento, se siente como un globo y no como una pelota flotando.
- **Repetición del mejor punto:** que el globo se vea bien.
