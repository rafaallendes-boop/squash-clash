# SP-58 · Diagnóstico: el saque globo siempre termina en el vidrio (solo diagnóstico)

8 dic 2026. Rama `sc/diag-saque-globo` desde `main` `796b780`. Lo escribió Claude (Opus) y no implementa nada: no cambia código, presets, RallyParams, pruebas ni hashes. Evidencia y método en [evidence/2026-12-08-saque-globo/](evidence/2026-12-08-saque-globo/README.md). Las cifras salen de una réplica de P2 en Python. Los primeros botes coinciden con Unity al milímetro en los controles registrados. **Las alturas y velocidades al vidrio y los segundos botes son solo de Python** y hay que confirmarlos en Unity (§4). No se corrió Unity.

**Ronda 2 (8 dic, tarde).** Corrige el informe según la revisión de Codex (CAMBIOS SOLICITADOS sobre `7375c82`). Verifiqué los cinco hallazgos contra el código y la evidencia, y los cinco son correctos. Las cifras nuevas salen de `r2.py` / `r2.tsv`. Al final hay una tabla con lo que cambió en cada hallazgo.

Pedido: Rafael (llamada 11:39, relatada por SC-Lead) dice que el saque globo siempre termina chocando contra el vidrio. SC-Lead opina, sin que sea una decisión, que un buen globo debería morir en la esquina de atrás. Desde las 11:41 la delegación de Rafael permite proponer cambios a RallyParams, presets, criterios y umbrales. La física general y el margen de 25 ms siguen fuera.

## 1. Causa raíz

**El globo está diseñado para botar a menos de 0,75 m del vidrio. Con la física P2, todos los saques del barrido que botan tan atrás llegan al vidrio antes del segundo bote.** No es mala suerte ni un error de código. Lo producen tres decisiones encadenadas.

### 1.1. El objetivo del globo es botar al fondo, y nada mira qué pasa después

- El diseño del 20 nov eligió globos que botan en z 9,71 / 9,32 (`docs/superpowers/specs/2026-11-20-serve-design.md:137`). La réplica reproduce esos dos botes con las miras y el origen de entonces (`r2.tsv`, §2). Para llegar a ese rincón «ya necesitan 18 m/s» (`:66`).
- Ese bote quedó congelado como criterio en `Assets/SquashClash/Tests/EditMode/Rally/ServeTests.cs:40`: `BounceZ >= 9f`, con el mensaje «bounces in the back corner». La prueba se llama `…_AndDiesInTheBackCorner` (`:34`).
- **Nada comprueba lo que pasa después del primer bote:**
  - `ServePlanner.Typed` (`Core/Rally/ServePlanner.cs:56-69`) sale de `BoxPosition` (`:20-24`) con las miras fijas de `RallyParams` y solo valida con `Forecast`;
  - `Forecast` termina en el primer bote legal: `if(!rules.Serving){firstBounce=e.Point;return true;}` (`:85`);
  - el ayudante `Fly` de la prueba también corta ahí (`ServeTests.cs:23`).
  - Por eso el vidrio, el segundo bote y que «muera» no se miden en ningún lado.
- En #124 las miras se re-eligieron con el mismo criterio (`Tests/Experiments/EditMode/ServeAimsSearch.cs:52`; `docs/superpowers/specs/2026-11-26-posiciones-saque.md:29`). Así quedaron las miras vigentes (`Core/Rally/RallyParams.cs:41`): globo der. (3,55; 3,5) a 18 m/s, izq. (2,8; 3,4) a 18 m/s.

### 1.2. El drive empuja al globo todavía más atrás

`ServeTests.cs:50` exige que el drive bote al menos 0,4 m antes que el globo. El drive derecho bota en z 9,1408, así que el globo derecho tiene que botar en z > 9,54, a menos de 0,21 m del vidrio.

### 1.3. La física no deja morir una pelota que bota tan atrás

- P2 no tiene arrastre ni efecto (`Core/Simulation/AnalyticBallSimulation.cs:42-50`).
- El piso devuelve el 45 % de la velocidad vertical, y su fricción quita solo parte de la horizontal (`physics.floor.restitution` 0,45 y `physics.floor.friction` 0,3 en `Runtime/Resources/DefaultPreset.json`).
- El vidrio devuelve el 55 % (`physics.back.restitution`).

**Los dos cuadros llegan al vidrio por caminos distintos** (`r2.tsv` §2; t en segundos de simulación desde el saque; velocidad normal = componente hacia el vidrio al tocarlo):

| Globo de hoy, 18 m/s | Cuadro der. (3,55; 3,5) | Cuadro izq. (2,8; 3,4) |
|---|---|---|
| Lateral | z 7,71 a 1,83 m de altura | z 7,48 a 1,74 m |
| Primer contacto atrás | **el vidrio ANTES de botar**, t 1,455, a 0,15 m de altura y **8,15 m/s** | bote en z **9,5486** (a 0,49 m de la lateral), t 1,441 |
| Después | bota en z **9,6308**, a **0,12 m** del vidrio, t 1,478 | vidrio **0,038 s** después, a **0,15 m** de altura y **4,72 m/s** |
| Segundo bote | z 8,54: sale **1,21 m** del vidrio | z 8,60: sale **1,15 m** |

- **Cuadro derecho:** la pelota llega al fondo todavía en el aire y choca de lleno contra el vidrio, con 8,15 m/s. El vidrio la devuelve hacia la cancha antes del bote. Esa es la causa directa en este cuadro.
- **Cuadro izquierdo:** bota primero. El bote solo invierte la componente vertical y la fricción quita poco de la horizontal: llega con 8,1 m/s hacia el fondo y sale con 4,72 m/s hacia el fondo y 3,60 m/s hacia arriba. A 0,2 m del vidrio, esa velocidad lo lleva contra el vidrio 0,038 s después, y el vidrio lo devuelve a la cancha.
- **El drive tampoco muere:** toca el vidrio a 8,4–8,5 m/s y sale 0,98 / 1,20 m.

**El origen del saque sí pesa.** #124 movió el sacador de la mitad del cuadro (x 0,8 m, z 6,29) a (0,9; 5,79) (`git show 967797a^1:Assets/SquashClash/Core/Rally/ServePlanner.cs:16-19` frente a `ServePlanner.cs:20-24`). Con las miras de hoy y el origen de antes, la réplica predice que el globo derecho **bota primero** (z 9,46) y llega al vidrio 0,054 s después, a 5,01 m/s. Con el origen nuevo, en cambio, choca contra el vidrio antes de botar. Con las miras y el origen del diseño original, los dos cuadros botan en z 9,71 / 9,32 y llegan al vidrio a 4,82 / 4,98 m/s. **En todas las combinaciones, los dos globos llegan al vidrio.** El cambio de origen explica por qué el derecho choca antes de botar, pero no por qué el globo llega al vidrio.

### 1.4. Hasta dónde llega el barrido

`grid.tsv` tiene 15.008 saques legales, 7.504 por cuadro. Barre la mira del frontis x 0,5–5,9 e y 1,9–4,5, cada 0,1 m, y la velocidad horizontal cada 0,5 m/s: el script ensaya desde 8 m/s (`lobgrid.py`), pero ningún saque entre 8 y 10 m/s pasa el filtro, así que los admitidos van de 10,5 a 22 m/s. Las reglas del saque van aproximadas con margen (`lobgrid.judge`). **Las conclusiones valen dentro de ese rango y esa resolución.** No prueban una regla universal de la física.

- **6.014** saques del barrido botan en z ≥ 8,0, y **los 6.014** tocan el vidrio antes del segundo bote.
- 2.550 botan en z ≥ 9: 1.212 tocan el vidrio antes de botar, y ninguno sale menos de 0,62 m.
- **206** saques del barrido cumplen las aserciones de globo de `ServeTests.cs:39-41` (frontis ≥ 3,4, lateral antes del bote, bote en z ≥ 9 a < 0,5 m de la lateral). Los 206 tocan el vidrio, y 112 lo hacen antes de botar.
  - Velocidad normal contra el vidrio: entre **2,73 y 9,65 m/s**, con mediana **7,22**.
  - Distancia a la que salen del vidrio: entre 0,69 y 1,92 m, con mediana 1,12.
- **127** de esos 206 cumplen además la separación estricta respecto del drive actual (`:50`, bote del drive < bote del globo − 0,4) y son más lentos que el drive (`:52`). Los 127 tocan el vidrio, con 2,73–9,65 m/s.
- **Conclusión acotada:** en el barrido, ninguna forma que cumpla los criterios de hoy evita el vidrio. Para evitarlo hay que cambiar el criterio, y queda fuera de alcance cambiar la física.

**Lo que sí muere** existe en el barrido y es legal. Hay 136 globos que tocan la lateral, botan pegados a ella y cuyo segundo bote queda a ≤ 0,5 m del vidrio. 58 de ellos ni siquiera lo tocan. **Todos botan entre z 6,96 y 8,40**, en la mitad del cuarto trasero y no al fondo. Son más lentos (13–15,5 m/s) y llegan al rincón con el segundo bote, que es lo que hace un globo real.

## 2. Propuestas

Todas cambian solo miras y velocidades del globo en `RallyParams` (`Core/Rally/RallyParams.cs:41`). No tocan código del juego, física ni el margen de 25 ms, y el drive no cambia.

**Hashes, iguales para todas** (Codex los recalculó con la serialización del código):

- **Cambian** (las cifras nuevas se miden en Unity al implementar):
  - RallyParams `249979628e7c`, fijado en `Tests/EditMode/Rally/RivalAiTests.cs:63`;
  - con «Saque nuevo» apagado, `45faf866376c` (`:62`), porque el hash incluye todos los campos;
  - la proyección sin `HumanServeEarlyMs`, `d39cb1b9f9c9` (`ServeReceptionMarginTests.cs:14`);
  - la histórica apagada, `c1c3beb5e744` (`RivalAiTests.cs:61`).
- **No cambian:**
  - defaults `207da8f2c636` (RallyParams no está en el preset) y SimulationKey `166a96e319c7` (sale solo de `physics.*` y `court.*`, `Core/Config/EffectiveConfig.cs:46`);
  - las proyecciones sin `ServeKind*` (`b2311f168c30`, `5cdbb01e4621`, `0f58580f44ea`, `0fe523164363`, `13f88c8d1db2`);
  - P0 y P0-calib-1.

| | **P1 · Globo alto, 13,5 m/s** | **P1b · Mismas miras, 13,0 m/s** | P2 · Globo medio al rincón | P3 · Globo al fondo, más suave |
|---|---|---|---|---|
| Miras der. / izq. (x; altura; m/s) | (3,60; 4,40; 13,5) / (2,80; 4,40; 13,5) | (3,60; 4,40; 13,0) / (2,80; 4,40; 13,0) | (3,70; 3,50; 15,0) / (2,70; 3,50; 15,0) | (3,50; 4,40; 14,5) / (2,90; 4,40; 14,5) |
| Campos `ServeKindLob*` que cambian | **5**: R `AimX`, `AimY`, `Speed`; L `AimY`, `Speed` (conserva `LobLeftAimX` = 2,8) | **5**, los mismos que P1 | **5**: R `AimX`, `Speed`; L `AimX`, `AimY`, `Speed` (conserva `LobRightAimY` = 3,5) | **6** |
| Altura al pasar por la T / ápice (hoy 3,05 / 3,75 m) | **3,01** / 4,66 | **2,65** / 4,62 | 1,97 / 3,62 | 3,63 / 4,76 |
| Lateral | z 6,73 a 1,79 m | z 6,84 a 1,15 m | z 6,97 a 0,64 m | z 7,18 a 2,27 m |
| Primer bote (t) | z 8,10, a 0,36 m de la lateral (1,69 s) | z **7,652**, a **0,217 m** (1,68 s) | z 7,54, a 0,15 m (1,45 s) | z 9,09, a 0,48 m (1,71 s) |
| Vidrio | después del bote, a 0,47 m y **2,33 m/s** | **no lo toca** antes del segundo bote | después del bote, a 0,30 m y 3,49 m/s | después del bote, a 0,72 m y 2,73 m/s |
| Segundo bote: distancia al fondo | **0,22 m** | **0,30 m** | 0,26 m (con 14,5 m/s no toca el vidrio y queda a 0,20 m, pero bota en z 7,18 < 7,5) | 0,77 m |
| Robustez (vecinos a ±0,1 m / ±0,5 m/s, legales y con el segundo bote a ≤ 0,500 m del fondo) | 18/26 | 17/26 | 19/26 | ninguno |
| Paso más cercano al restador bajo 1,82 m (aprox. ±2 cm) | 1,33 m | 1,40 m | 1,48 m | — |
| M3 (bote z ≥ 7,5; drive ≥ 1,4× más rápido y bota en ≤ 75 % del tiempo) | sí: 8,10; 1,63×; ≤ 63 % | sí, por 0,15 m: 7,652; 1,69×; 64 % | sí, por 0,04 m: 7,54 | sí en z; con 14,5 m/s el drive es 1,52× más rápido |
| ¿Cumple `ServeTests` de hoy? | No: `:40` (z ≥ 9) y `:50` (drive 0,4 m más corto) | No: los mismos | No: los mismos | `:40` sí; `:50` no en el cuadro der. (9,09 < 9,14 + 0,4) |

Notas a la tabla:

- Cifras de P1b en `r2.tsv` §3 y `grid.tsv:4125` / `:11199`. Codex mide la altura en la T de otra forma y da 2,68 frente a 3,03; con la fórmula de `cases.py`, la misma para todas las columnas, da 2,65 frente a 3,01.
- **Corrección de la ronda 1:** daba «19/26» para P1 y «20/27» para P2. Con el corte estricto de ≤ 0,500 m y los 26 vecinos da 18/26 para P1, porque un vecino queda a 0,504 m, y 19/26 para P2 (`r2.py`, función `robust`).
- **Corrección de la ronda 1:** decía que P1 cambia 6 campos y que P2 «no cambia `LobRightAimY` ni `LobLeftAimX`». Lo correcto es: P1 cambia 5 (no toca `LobLeftAimX`), P2 cambia 5 (sí cambia `LobLeftAimX`, de 2,8 a 2,7, y conserva `LobRightAimY`) y P3 cambia 6.
- Hoy el criterio de velocidad de M3 (≥ 1,4×) **no se cumple** (1,22×, `serve-design.md:66`). P1 y P1b lo cumplirían de paso.

**Criterio:** todas las propuestas necesitan una **decisión de criterio de SC-Lead**, porque cambian `ServeTests.cs:40` y `:50`. Para P1, P1b y P2 propongo:

- **globo:** frontis ≥ 3,4 m, lateral antes del bote, **bote en z ≥ 7,5 (se conserva el mínimo de M3, `serve-design.md:77`)**, bote a < 0,5 m de la lateral del restador, **sin vidrio antes del primer bote** y **segundo bote a ≤ 0,5 m del fondo**, las dos últimas en los dos cuadros;
- **drive:** frontis ≤ 2,6 m, sin lateral, más rápido que el globo, y bote en el centro (≥ 1,5 m de las laterales; hoy 2,61 / 2,81). Reemplaza a «0,4 m más corto que el globo», que P1, P1b y P2 no cumplen porque el globo ahora bota antes que el drive. **Ojo: este criterio de drive ya pasa con los valores de hoy.** No es un RED. Es un cambio de criterio que se declara como tal.

Por propuesta:

- **P1 y P1b** comparten miras y difieren solo en 0,5 m/s. **La elección entre las dos es concreta:**
  - **P1 conserva la altura por la T de hoy** (3,01 frente a 3,05 m), pero **sigue tocando el vidrio**, aunque bajo y despacio (0,47 m de altura, 2,33 m/s), y queda a 0,22 m.
  - **P1b evita el vidrio**: el segundo bote queda a 0,30 m del fondo sin tocarlo. A cambio, pasa por la T **0,36 m más bajo** (2,65 m), bota pegado a la lateral (0,217 m) y apenas 0,15 m por encima del mínimo de M3. Es un vecino menos robusto (17/26 frente a 18/26).
  - Las dos miran cerca de la línea de fuera del frontis (4,40, con la línea en 4,57). La validación de `Forecast` en Unity lo confirma o lo descarta.
- **P2:** cambia menos la altura del frontis, pero baja mucho el globo al pasar por la T (1,97 m). Queda más a tiro de volea y se parece menos a un globo.
- **P3:** conserva el bote al fondo. Choca más suave con el vidrio (2,73 frente a 8,15 m/s), pero **sigue chocando siempre** y sale 0,77 m. No resuelve el pedido.
- **Descartado (física general, prohibido):** bajar `physics.back.restitution` o `physics.floor.*`. Cambiaría todos los peloteos, los defaults y SimulationKey.

**Riesgos comunes**, todos a medir y ninguno a suponer:

- la tasa de recepción del humano al saque del rival (hoy 99,02 %, aceptada en #124) y la del rival;
- M1 por estilo;
- N2, la calibración por estilo y nivel (`ConfirmPerStyle` frente a `confirm01`): si una celda se mueve > 5 pp, hay que parar y reportar (`serve-design.md:79`);
- `FatigueArmRallyTests.A6`, que exige al menos un vector de cansancio en el partido con semillas fijas;
- las firmas congeladas de RallySim;
- las pruebas de PlayMode sensibles a la recepción del saque del rival (`ZServeReceptionMarginTests`, `ZRingClosePulseMatchTests` U1a, `ZFirstMatchHintsTests`; ver `docs/reviews/2026-11-26-posiciones-saque.md`).

## 3. Recomendación

**Mi recomendación es P1b (13,0 m/s), con P1 como alternativa. La elección la hace SC-Lead.**

Razones:

- **El pedido de Rafael es literal:** «siempre termina chocando contra el vidrio». Con P1, el globo de la IA y el del humano, que son fijos y deterministas, seguirían tocando el vidrio en cada saque y desde los dos cuadros. El toque sería suave y la pelota caería junto al vidrio. Es probable que se lea como un globo que muere en el rincón, pero se sigue viendo un toque. P1b es la única propuesta que, en la réplica, no toca el vidrio en ningún cuadro y cumple M3.
- **Lo que se pierde con P1b no lo pone al alcance del restador.** Pasa por la T a 2,65 m, todavía muy por encima de 1,82 m, y su paso más cercano al restador bajo esa altura queda un poco más lejos que con P1 (1,40 frente a 1,33 m).
- **Lo que sí preocupa de P1b**, y por eso P1 queda de respaldo:
  - el margen de 0,15 m sobre z 7,5: la réplica coincide al milímetro en los primeros botes, pero hay que confirmarlo en Unity;
  - el bote a 0,217 m de la lateral, que puede bajar la recepción más que P1.
- **Regla de cambio, a fijar antes de medir:** si la recepción del humano o N2 quedan fuera de lo que SC-Lead acepte con P1b, se prueba P1 con el mismo protocolo. Si tampoco pasa, se prueba P2.
- **Si SC-Lead prefiere conservar la altura de hoy al pasar por la T,** la elección es P1, aceptando el toque suave del vidrio.

## 4. Verificación

**Sin iPhone** (Unity con lock, en una PR de implementación):

1. **RED antes de implementar,** con las miras de hoy. Las nuevas aserciones del globo necesitan un ayudante que siga después del primer bote, porque `Fly` y `Forecast` cortan ahí:
   - segundo bote a ≤ 0,5 m del fondo, **en los dos cuadros**: hoy falla en los dos (1,21 / 1,15 m);
   - sin vidrio **antes** del primer bote: hoy falla solo en el cuadro derecho, porque el izquierdo toca el vidrio después del bote;
   - se conservan el mínimo de M3 (z ≥ 7,5), el frontis ≥ 3,4, la lateral y la distancia < 0,5 m a la lateral.
   - El criterio nuevo del drive ya pasa hoy y no cuenta como RED.
   - Si se elige P1, que toca el vidrio después del bote, la aserción «sin vidrio antes del primer bote» se mantiene igual.
2. **Control de la réplica en Unity:** una prueba explícita, fuera de la regresión, que imprima `ctx.Predict` de los cuatro globos elegidos y los compare con `r2.tsv` / `cases.tsv`:
   - **orden de los contactos**, idéntico al esperado **según la propuesta elegida**, en los dos cuadros:
     - **P1b:** frontis → lateral → piso → piso, con **cero contactos con el vidrio** hasta el segundo bote, en ambos cuadros (`r2.tsv` §3, filas 13.0);
     - **P1** (y P2 o P3 si se llegara a ellas): frontis → lateral → piso → vidrio → piso, con el vidrio **después** del primer bote (`cases.tsv`);
   - **posiciones** de cada contacto: ≤ 0,01 m;
   - **velocidad normal al vidrio**: ≤ 0,05 m/s, **solo cuando se espera contacto con el vidrio** (P1, P2, P3). Para P1b no hay velocidad que comparar: se exige la ausencia de contacto;
   - **tiempo** de cada contacto: ≤ 1 paso (1/120 s).
   - Si algo queda fuera de tolerancia, se para y se reporta antes de seguir. Con P1b, una traza sin vidrio hasta el segundo bote es la esperada y no obliga a detenerse; sí obliga cualquier contacto con el vidrio antes del segundo bote.
3. **GREEN:** `ServeTests`, `ServePositionsTests` (bote ≥ 0,3 m dentro del cuarto y sin pasar por la cápsula del restador) y `Forecast` legal en los dos cuadros.
4. **Medición antes y después**, con umbrales que SC-Lead fija antes de medir:
   - recepción del humano y del rival con `ServePositionsExperiment` (mismas semillas, 100 partidos por estilo);
   - M1 por estilo con `ServeDiagnosisExperiment`;
   - **N2 por estilo y nivel** (`ConfirmPerStyle` con las semillas de `confirm01`, parada si se mueve > 5 pp).
5. **Puertas:**
   - EditMode completo, incluidas las firmas de RallySim y A6;
   - PlayMode completo;
   - check-release;
   - **AutoQA con las tres suites**: `scripts/autoqa.sh mvp` corre solo `v` por defecto (`scripts/autoqa.sh:7`), y el diseño del saque pide `v`, `t3` y `volley` PASS/0/1 (`serve-design.md:82`; Codex lo citó como `:69`). Por eso hay que correr también `--suite t3` y `--suite volley`. AutoQA es obligatorio porque la trayectoria del saque alimenta el plan de recepción.

**En el iPhone**, tras una build en ventana §8:

- **Trayectoria, sin devolver:** marcar el cuadro y quién saca (rival desde der. e izq.; humano desde der. e izq.) y dejar correr cada globo sin tocarlo hasta el segundo bote. Mirar que toque la lateral, que bote pegado a ella en la mitad del cuarto trasero y que muera junto al vidrio: con P1b sin tocarlo, con P1 tocándolo bajo y sin volver a la cancha.
- **Recepción:** si se puede devolver, si el anillo ámbar y el blanco se leen bien, si aparece la volea, y si el bote, ahora más lento, se siente como un globo y no como una pelota flotando.
- **Repetición del mejor punto:** que el globo se vea bien.

## Ronda 2: qué cambió por hallazgo

| Hallazgo de Codex | Verificación | Cambio |
|---|---|---|
| 1. El barrido no demuestra una regla universal | Correcto. Reproduje 15.008 / 6.014 / 206 / 127 y la velocidad normal de 2,73 a 9,65 m/s, con mediana 7,22 (`r2.tsv` §1) | §1.4 acotada al rango y la resolución del barrido. Se quitó «ninguna mira ni velocidad». Las cifras de los 206 y los 127 aparecen por separado, con mínimo, mediana y máximo |
| 2. La física tiene que distinguir los dos cuadros | Correcto: der. a 0,12 m (no 0,04) y izq. 0,038 s después, a 4,72 m/s. El origen anterior a #124 hace que el derecho bote primero (`r2.tsv` §2) | §1.3 explica cada cuadro por separado. El impulso después del bote se atribuye solo al izquierdo. Se citan `Typed`/origen, `Forecast:85` y `Fly:23`. Se agregó el efecto del origen |
| 3. P1 frente a su variante sin vidrio | Correcto: bote z 7,652 a 0,217 m, segundo bote a 0,301 m, sin vidrio | Columna P1b. Se explicita la elección entre las dos. La recomendación pasa a P1b, con P1 de respaldo y la razón |
| 4. Verificación incompleta | Correcto. `autoqa.sh` corre solo `v` por defecto. La cita del diseño está en `:82`, no en `:69` | RED con segundo bote ≤ 0,5 m en los dos cuadros y sin vidrio antes del bote. Se nota que el drive no es RED. El control en Unity compara orden y velocidad normal con tolerancias. Se agregaron N2, las suites `t3` y `volley`, el mínimo z 7,5 de M3 y la prueba en el iPhone sin devolver |
| 5. Conteo de campos (no bloqueante) | Correcto | P1 = 5, P2 = 5 y P3 = 6. Además corregí la robustez: P1 da 18/26 y P2 19/26 (antes 19/26 y 20/27) |

## Ronda 3: qué cambió por hallazgo

| Hallazgo de Codex (r2) | Verificación | Cambio |
|---|---|---|
| 4. El control de Unity fijaba el orden de P1 (bloqueante) | Correcto: en `r2.tsv` §3 (13,0 m/s) los dos cuadros dan frontis, lateral, piso (z 7,652), piso (z 9,449), sin vidrio | §4.2 da el orden esperado por propuesta: P1b sin vidrio hasta el segundo bote en ambos cuadros; P1 con el vidrio después del primer bote. La tolerancia de 0,05 m/s solo aplica cuando se espera vidrio. Una traza correcta de P1b ya no obliga a detenerse |
| 1. Rango de velocidades del barrido (precisión menor) | Correcto: `lobgrid.py` ensaya desde 8 m/s y la menor velocidad en `grid.tsv` es 10,5 m/s | §1.4 y el README lo aclaran. Las cifras no cambian |
