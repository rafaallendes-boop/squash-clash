# SP-58 P1b: mediciones previas a la fusión (PR #173), solo medir

8 dic 2026. Rama `sc/saque-globo-p1b`. Brief: `/Users/rafaallendes/sc-briefs/2026-12-08-saque-globo-p1b-medicion.md`. Implementó Claude (Sonnet 5.5); esta medición no cambia código de producción ni pruebas de regresión. El head probado para el código sigue siendo `f108f23`.

**ANTES** = `main` `4c4a3cc` (worktree temporal de solo lectura, RallyParams `249979628e7c`). **DESPUÉS** = head `f108f2320c9d76f9b9cdf3c7cc5bdd2eaea37d50` (RallyParams `eca759185bb6`). Defaults `207da8f2c636` y SimulationKey `166a96e319c7` en las dos. Unity 6000.3.27f1, lock global, una corrida cada una, sin reintentos, todas con exit 0 y XML `Passed 1/1`, árboles limpios.

Se midieron las dos bases porque las cifras de #124 (94071d6) y de la spec del saque (`confirm01`, `new01`, 19–20 nov) son de bases anteriores. Control: la recepción del humano en ANTES da **99,02 % (1917/1936)**, idéntica a la cifra aceptada en #124.

## Métodos (los existentes, sin cambios)

| Medida | Experimento | Semillas / N |
|---|---|---|
| Recepción humano/rival | `ServePositionsExperiment.MeasureServePositions` (vía el método de `scripts/diagnose-serve-positions.sh`) | `20261126+100000·estilo`, 100 partidos por estilo, Medio, novato σ 90 ms que saca globo |
| M1 por estilo (y por tipo de saque) | `ServeDiagnosisExperiment.MeasureNewServe`, `points.tsv` (saque del rival, recepción del humano = primer golpe en `Contact`, igual que `new01-points-summary.tsv` de la tanda del 20 nov) | `20261120+1000·estilo`, 200 partidos por estilo, Medio |
| N2 por estilo y nivel | `RivalStylesCalibrationExperiment.ConfirmPerStyleNewServe` (`ConfirmPerStyle` con «Saque nuevo»), cada celda: 200 partidos, novato σ 90 y bot30 | `20261121` (Fondista Difícil) y `20261219` (resto), k de RallyParams sin recalibrar |

Script de análisis: `analyze.py`; corridas: `run_exp.sh` y `chain.sh`. Datos crudos en `before/` y `after/`; huellas en `manifest.sha256`.

## 1. Recepción al saque (misma regla de #124: cambio máximo ±1 pp y ≥ 99 %)

| receiver | style | beforeContact | beforeServes | beforePct | afterContact | afterServes | afterPct | deltaPp |
|---|---|---|---|---|---|---|---|---|
| Human | Fondista | 647 | 653 | 99.08 | 646 | 656 | 98.48 | -0.61 |
| Human | Definidor | 627 | 637 | 98.43 | 643 | 645 | 99.69 | +1.26 |
| Human | Completo | 643 | 646 | 99.54 | 663 | 670 | 98.96 | -0.58 |
| Human | all | 1917 | 1936 | 99.02 | 1952 | 1971 | 99.04 | +0.02 |
| Rival | Fondista | 481 | 481 | 100.00 | 502 | 502 | 100.00 | +0.00 |
| Rival | Definidor | 526 | 526 | 100.00 | 520 | 520 | 100.00 | +0.00 |
| Rival | Completo | 450 | 450 | 100.00 | 475 | 475 | 100.00 | +0.00 |
| Rival | all | 1457 | 1457 | 100.00 | 1497 | 1497 | 100.00 | +0.00 |

Humano: **99,02 % → 99,04 % (+0,02 pp)**. Rival: 100 % → 100 %. La recepción del humano no cae. Por estilo, el humano se mueve entre −0,61 y +1,26 pp (ruido de muestra: 637–670 saques por estilo).

Geometría (`geometry.tsv`, paso horizontal más cercano de la pelota a la cápsula del restador antes del primer bote, mínimo exigido 0,30 m): globo, cuadro derecho 1,555 → 1,380 m y cuadro izquierdo 1,503 → 1,380 m; el drive y el Auto no cambian. Ningún saque atraviesa la cápsula (`through`=0 en todas las filas).

## 2. M1 por estilo, Medio (recepción del humano al saque del rival)

| file | style | type | beforeContact | beforeN | beforePct | afterContact | afterN | afterPct | deltaPp |
|---|---|---|---|---|---|---|---|---|---|
| points.tsv | Fondista | * | 1269 | 1276 | 99.45 | 1290 | 1309 | 98.55 | -0.90 |
| points.tsv | Fondista | Lob | 988 | 988 | 100.00 | 998 | 1008 | 99.01 | -0.99 |
| points.tsv | Fondista | Drive | 281 | 288 | 97.57 | 292 | 301 | 97.01 | -0.56 |
| points.tsv | Definidor | * | 1278 | 1307 | 97.78 | 1271 | 1289 | 98.60 | +0.82 |
| points.tsv | Definidor | Lob | 322 | 322 | 100.00 | 323 | 323 | 100.00 | +0.00 |
| points.tsv | Definidor | Drive | 956 | 985 | 97.06 | 948 | 966 | 98.14 | +1.08 |
| points.tsv | Completo | * | 1279 | 1282 | 99.77 | 1266 | 1269 | 99.76 | -0.00 |
| points.tsv | Completo | Lob | 642 | 642 | 100.00 | 630 | 630 | 100.00 | +0.00 |
| points.tsv | Completo | Drive | 637 | 640 | 99.53 | 636 | 639 | 99.53 | -0.00 |
| points.tsv | ALL | * | 3826 | 3865 | 98.99 | 3827 | 3867 | 98.97 | -0.03 |
| points.tsv | ALL | Lob | 1952 | 1952 | 100.00 | 1951 | 1961 | 99.49 | -0.51 |
| points.tsv | ALL | Drive | 1874 | 1913 | 97.96 | 1876 | 1906 | 98.43 | +0.46 |

Total: **98,99 % (3826/3865) → 98,97 % (3827/3867), −0,03 pp**. Por estilo: Fondista −0,90, Definidor +0,82, Completo −0,00 pp. M1 está fuera de la banda 80–90 de la spec, pero ya lo estaba en la base (98,99 %). La referencia registrada en #106 (93,80 %) es anterior a #124 y de otro experimento; no se comparan.

## 3. N2: ConfirmPerStyle con «Saque nuevo», ANTES frente a DESPUÉS (participación de puntos del novato / bot30)

| phase | level | style | reference | beforeK | afterK | beforePoints | afterPoints | beforeSharePct | afterSharePct | deltaPp | exceeds5Pp |
|---|---|---|---|---|---|---|---|---|---|---|---|
| fondista-hard | Hard | Fondista | newcomer | 2.5 | 2.5 | 1727 | 1757 | 19.05 | 19.69 | +0.64 | False |
| confirm | Easy | Fondista | newcomer | 1.5 | 1.5 | 2334 | 2358 | 56.08 | 54.62 | -1.46 | False |
| confirm | Easy | Fondista | bot30 | 1.5 | 1.5 | 2361 | 2317 | 47.18 | 46.01 | -1.18 | False |
| confirm | Easy | Definidor | newcomer | 1.25 | 1.25 | 2432 | 2390 | 54.81 | 56.23 | +1.42 | False |
| confirm | Easy | Definidor | bot30 | 1.25 | 1.25 | 2384 | 2438 | 48.83 | 48.89 | +0.07 | False |
| confirm | Easy | Completo | newcomer | 1.5 | 1.5 | 2298 | 2311 | 59.79 | 59.32 | -0.47 | False |
| confirm | Easy | Completo | bot30 | 1.5 | 1.5 | 2335 | 2354 | 55.67 | 55.69 | +0.02 | False |
| confirm | Medium | Fondista | newcomer | 1.75 | 1.75 | 2244 | 2259 | 39.44 | 40.77 | +1.33 | False |
| confirm | Medium | Fondista | bot30 | 1.75 | 1.75 | 1939 | 1948 | 28.73 | 28.75 | +0.02 | False |
| confirm | Medium | Definidor | newcomer | 1 | 1 | 2357 | 2326 | 41.49 | 39.64 | -1.85 | False |
| confirm | Medium | Definidor | bot30 | 1 | 1 | 2025 | 2002 | 30.57 | 29.82 | -0.75 | False |
| confirm | Medium | Completo | newcomer | 1.5 | 1.5 | 2395 | 2283 | 41.96 | 38.55 | -3.42 | False |
| confirm | Medium | Completo | bot30 | 1.5 | 1.5 | 1911 | 1916 | 26.37 | 26.25 | -0.12 | False |
| confirm | Hard | Fondista | newcomer | 2.5 | 2.5 | 1748 | 1750 | 19.62 | 20.06 | +0.43 | False |
| confirm | Hard | Fondista | bot30 | 2.5 | 2.5 | 1545 | 1555 | 9.39 | 9.97 | +0.58 | False |
| confirm | Hard | Definidor | newcomer | 1 | 1 | 2173 | 2126 | 35.20 | 35.23 | +0.03 | False |
| confirm | Hard | Definidor | bot30 | 1 | 1 | 1582 | 1583 | 11.50 | 11.56 | +0.06 | False |
| confirm | Hard | Completo | newcomer | 1.25 | 1.25 | 1734 | 1781 | 19.09 | 21.06 | +1.97 | False |
| confirm | Hard | Completo | bot30 | 1.25 | 1.25 | 1493 | 1494 | 6.23 | 6.29 | +0.06 | False |

**Ninguna celda se mueve más de 5 pp.** El máximo, en valor absoluto, es **−3,42 pp (Completo, Medio, novato)**; le siguen +1,97 (Completo, Difícil, novato) y −1,85 (Definidor, Medio, novato). La tabla trae las nueve celdas del novato, las nueve de bot30 y la celda de búsqueda `fondista-hard`; esta última usa k = 2,5 en las dos.

## 4. ¿Se activa alguna parada de la spec?

No. Criterios de la spec (§8 y diagnóstico §2/§4): N2 > 5 pp en alguna celda (no: máximo 3,42 pp); recepción del humano o del rival que caiga (no: +0,02 y 0,00 pp); M1 (sin umbral nuevo; −0,03 pp). No se agregó ningún criterio ni umbral.

## Límites y notas

- No se corrieron las puertas (EditMode/PlayMode, check-release, AutoQA): ya existen sobre este head.
- `FatigueArmRallyTests.A6`, firmas de RallySim y las pruebas de PlayMode sensibles a la recepción quedan fuera de este brief.
- La referencia histórica de N2 (`confirm01`) no se volvió a comparar: el brief pide ANTES/DESPUÉS sobre `main` `4c4a3cc`, que ya incluye las desviaciones aceptadas del saque nuevo.
- Las celdas `confirm` de N2 en ANTES difieren ligeramente de `n2-base-cells.tsv` de #106 por los cambios de `main` posteriores (#124 y otros), como es de esperar.
