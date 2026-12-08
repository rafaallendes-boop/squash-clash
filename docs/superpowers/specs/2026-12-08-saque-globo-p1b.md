# Saque globo P1b (SP-58, fase A)

8 dic 2026. Rama `sc/saque-globo-p1b`, base `main` `4c4a3cc6c86f985c64c34ade6383ec87b3898554` (incluye #171 y el diagnóstico #172). Implementa Claude (Sonnet 5.5); la revisión de Claude no es independiente (AGENTS §2) y la cruzada es de Codex. Esta spec no cambia física, defaults ni el margen de 25 ms.

Las decisiones D1 y D2 son de SC-Lead, **DELEGADAS** por Rafael (8 dic, 11:40, «todas las decisiones»). **No son un sí literal de Rafael.** Registro en [docs/reviews/2026-11-18-po-approvals.md](../../reviews/2026-11-18-po-approvals.md).

## 1. Contexto

Rafael reportó (relatado por SC-Lead, 8 dic 11:39) que el saque globo siempre termina chocando contra el vidrio. El diagnóstico ([2026-12-08-diagnostico-saque-globo.md](../../reviews/2026-12-08-diagnostico-saque-globo.md), aprobado por Codex) muestra que el globo actual (derecho (3,55; 3,5; 18 m/s), izquierdo (2,8; 3,4; 18 m/s)) bota a menos de 0,75 m del vidrio y, con la física P2, llega al vidrio antes del segundo bote en los dos cuadros. Hoy los criterios de `ServeTests.cs:40` (bote z ≥ 9) y `:50` (el drive bota 0,4 m más corto que el globo) fijan esa forma. Nada mide lo que pasa después del primer bote.

## 2. Decisión D2: P1b

Mismas miras que P1, a 13,0 m/s. Solo cambian campos `ServeKindLob*` de `RallyParams` (`Core/Rally/RallyParams.cs:41`):

| Campo | Hoy | P1b |
|---|---|---|
| `ServeKindLobRightAimX` | 3,55 | **3,60** |
| `ServeKindLobRightAimY` | 3,5 | **4,40** |
| `ServeKindLobRightSpeed` | 18 | **13,0** |
| `ServeKindLobLeftAimX` | 2,8 | 2,80 (sin cambio) |
| `ServeKindLobLeftAimY` | 3,4 | **4,40** |
| `ServeKindLobLeftSpeed` | 18 | **13,0** |

Cinco campos cambian, como dice el diagnóstico. No cambia `ServeKindLobMinAimY` (3), que decide lob/drive del humano y solo lo leen `RallyDirector`, `RallyHud` y `FirstRunFlow`.

## 3. Orden de respaldo (fijado antes de medir)

**P1b → P1 (13,5 m/s; mismas miras) → P2 (derecho (3,70; 3,50; 15,0), izquierdo (2,70; 3,50; 15,0)).**

Solo se pasa a la siguiente opción si la actual **falla los criterios nuevos (§4) en Unity (EditMode)**, con la evidencia guardada. Cualquier otro motivo (una prueba existente que se rompe, un hash inesperado, una falla de entorno): detenerse y reportar, sin ajustar nada. Cada corrida se hace una vez.

## 4. Criterios nuevos

Reemplazan `ServeTests.cs:40` y `:50`. Redacción exacta de SC-Lead:

> el segundo bote queda a ≤ 0,5 m de la pared de fondo en los dos cuadros de saque, y la pelota no toca el vidrio antes del segundo bote

Importa el tramo entre el primer y el segundo bote, no solo «antes del primer bote». Se agregan:

- **Guarda de legalidad:** el saque toca el frontis sobre la línea de saque (`ServiceLower` 1,78 m) y bajo la línea de fuera (`FrontOutLower` 4,57 m), y cae dentro del cuadro de servicio (más allá de la línea del medio del lado correcto y tras la línea corta). `ServePlanner.Forecast` ya lo juzga con las reglas reales; la prueba lo confirma con aserciones geométricas explícitas.
- **Se conservan** (M3 vigente, `serve-design.md:77`): frontis ≥ 3,4 m, toca la lateral entre el frontis y el bote, bote a < 0,5 m de la lateral del restador y **bote en z ≥ 7,5 m** (reemplaza al `≥ 9`).
- **`:50` (el drive bota ≥ 0,4 m más corto que el globo) se elimina** y se declara: con un globo que bota antes, ya no tiene sentido. La prueba del drive conserva frontis ≤ 2,6 m, sin lateral y «el drive es el más rápido». No se agrega ningún umbral nuevo.

Qué se prueba en cada tramo se mide con un ayudante que sigue la traza de `ctx.Predict` (que corta en el segundo bote del piso) y registra el orden de contactos no persistentes.

## 5. Pruebas

1. **RED** (globo viejo, corrida filtrada de las pruebas nuevas): deben fallar por aserción, no por compilación ni excepción. Evidencia en `docs/validation/evidence/2026-12-08-saque-globo-p1b/red/` (README + XML).
2. **Control de la réplica** (diagnóstico §4.2): un **experimento explícito**, fuera de la regresión (AGENTS §3), `Assets/SquashClash/Tests/Experiments/EditMode/ServeP1bReplicaControl.cs` (patrón de `ServeAimsSearch`: `[Test, Explicit, Category("Experiments")]`, ensamblado `SquashClash.EditMode.Experiments`). Compara en Unity el orden de contactos y las posiciones (≤ 0,01 m) de P1b con `r2.tsv` §3 (filas 13,0): `frontis → lateral → piso → piso`, sin vidrio hasta el segundo bote, en los dos cuadros; también el paso (≤ 1 paso de 1/120 s más el redondeo de 3 decimales del tsv). Registra primer bote, segundo bote (distancia al fondo), altura por la T y si toca vidrio. Se corre una vez, con el lock, y su evidencia (README + XML) va en `.../replica/`. **Corrección de la ronda 2 (revisión de Codex, 8 dic):** la primera versión metía este control en `ServeTests`, donde fijaba coordenadas y pasos de P1b en cada corrida de regresión; se movió aquí. En la regresión quedan solo las guardas de D2 (§4), sin coordenadas ni pasos de P1b.
3. **GREEN** con P1b: filtro de cinco clases de `SquashClash.Core.Tests.Rally`: `ServeTests`, `ServePositionsTests`, `ServeReceptionMarginTests`, `RivalAiTests` y `FatigueArmRallyTests`. Evidencia en `.../green/`. Las clases `ServePlayTests`, `MatchScoreTests` y `ServeRulesTests` (del archivo `MatchTests.cs`) **no** entran en esa corrida: las cubre solo la puerta de EditMode completo que corre SC-PM (§8).

## 6. Qué se toca y qué no

**Se toca:** campos `ServeKindLob*` en `RallyParams.cs`; `ServeTests.cs` (criterios nuevos y ayudante, sin el control de la réplica); el experimento nuevo `ServeP1bReplicaControl.cs`; los hashes de `RallyParams` fijados en `RivalAiTests.cs` y `ServeReceptionMarginTests.cs`; AGENTS §5; el registro del PO; esta spec; la evidencia.

**No se toca (prohibido por el brief):** defaults `207da8f2c636`, SimulationKey `166a96e319c7`, margen de 25 ms, física general, `DefaultPreset.json`, `BallSimulationHost`, `scripts/*.sh`, `scripts/device.env` (copia sin cambios, verificada por shasum, ignorada por git). Tampoco umbrales, tolerancias ni oráculos de otras pruebas: si una prueba existente que no sea de hash se rompe por el globo nuevo, se detiene y se reporta.

**Usos del globo revisados** (código y pruebas): `ServePlanner.Typed` (lee los campos), `RallyDirector`/`RallyHud`/`FirstRunFlow` (solo `ServeKindLobMinAimY`), PlayMode `ZServeTests`, `ZFirstMatchHintsTests` y `ZSeguirThumbTests` (solo comprueban el tipo `Lob`, no su trayectoria), `ServePositionsTests` (legalidad, margen de 0,3 m y cápsula del restador; corre en el verde), y los experimentos de `Tests/Experiments` (no son regresión). La tanda «Recepción» (SP-57, #170) usa el globo y hará rebase sobre esta fusión.

## 7. Hashes esperados

- **Cambian:** RallyParams `249979628e7c` (`RivalAiTests.cs:63`), con «Saque nuevo» apagado `45faf866376c` (`:62`), la proyección sin `HumanServeEarlyMs` `d39cb1b9f9c9` (`ServeReceptionMarginTests.cs:14`) y la histórica apagada `c1c3beb5e744` (`RivalAiTests.cs:61`). Valores medidos en Unity: RallyParams `eca759185bb6`, apagado `43694933a26e`, sin `HumanServeEarlyMs` `c52abd67f633`, histórica apagada `2651908ca0f1`; anotados en AGENTS §5 y en el PR.
- **No cambian:** defaults `207da8f2c636`, SimulationKey `166a96e319c7`, P0 `7a5972dacf1e`, las proyecciones sin `ServeKind*` (`b2311f168c30` y las anteriores) y P0-calib-1.

## 8. Puertas

Las puertas completas (EditMode completo, PlayMode completo, check-release, AutoQA `v`, `t3` y `volley`) **no se corren en esta fase**: las corre SC-PM después de la revisión de Codex. AutoQA es obligatorio porque la trayectoria del saque alimenta el plan de recepción. Quedan a medir, antes de fusionar, los riesgos del diagnóstico §2: recepción del humano y del rival (hoy 99,02 %), M1 por estilo, N2 (parada si un estilo se mueve > 5 pp), `FatigueArmRallyTests.A6`, las firmas de RallySim y las pruebas de PlayMode sensibles a la recepción del saque del rival.

## 9. Sin iPhone y en el iPhone

**Sin iPhone:** lo de §5. **En el iPhone** (fuera de esta fase, en una ventana §8): dejar correr cada globo sin devolverlo y mirar que toque la lateral, bote pegado a ella en la mitad del cuarto trasero y muera junto al vidrio sin tocarlo; luego la recepción (anillo ámbar y blanco legibles, volea, bote más lento que se sienta como globo) y la repetición del mejor punto.
