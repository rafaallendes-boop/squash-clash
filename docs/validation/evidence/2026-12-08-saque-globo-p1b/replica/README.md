# Control de la réplica de P1b (SP-58, ronda 2)

8 dic 2026. Experimento explícito `SquashClash.Experiments.EditMode.ServeP1bReplicaControl` (`Assets/SquashClash/Tests/Experiments/EditMode/ServeP1bReplicaControl.cs`), fuera de la regresión (AGENTS §3; patrón de `ServeAimsSearch`). Antes era `ServeTests.Lob_P1b_MatchesTheReplicaOfTheDiagnosis`; la revisión de Codex (bloqueante 2) pidió sacarlo de la regresión porque fijaba coordenadas y pasos de P1b.

- Comando (una sola vez, con el lock, 12:23:28–12:23:37 Chile; `scripts/*.sh` no se tocó, se invocó Unity directamente con el mismo patrón de `scripts/diagnose-serve-positions.sh`): `Unity -batchmode -nographics -runTests -testPlatform EditMode -assemblyNames SquashClash.EditMode.Experiments -testFilter SquashClash.Experiments.EditMode.ServeP1bReplicaControl`.
- Resultado: **total=2 passed=2 failed=0 skipped=0**, exit 0, sin errores CS. XML: `replica-results.xml` (SHA-256 `fc4e8fc225d833a17ad54dcf05c0bb34a2df06e6a2392cde3b7abd72369448bb`); la salida del control va dentro del XML.
- Compara con `docs/reviews/evidence/2026-12-08-saque-globo/r2.tsv` §3 (filas 13,0): orden de contactos `frontis → lateral → piso → piso`, posiciones ≤ 0,01 m, paso ≤ 1 (más el redondeo de 3 decimales del tsv) y ningún contacto con el vidrio.

| | Derecho | Izquierdo |
|---|---|---|
| Contactos (Unity) | frontis, lateral izq., piso, piso | frontis, lateral der., piso, piso |
| Pasos | 59 / 186 / 202 / 300 | 59 / 186 / 202 / 300 |
| Primer bote | z 7,6516 (x 6,1825) | z 7,6516 (x 0,2175) |
| Segundo bote | z 9,4488 → 0,3012 m del fondo | z 9,4487 → 0,3013 m del fondo |
| Altura por la T (z 5,49) | 2,653 m | 2,653 m |
| Contactos con el vidrio hasta el 2.º bote | 0 | 0 |

Las cifras son las mismas que dio la ronda 1 dentro de `ServeTests`; esta corrida no cambia ninguna conclusión.
