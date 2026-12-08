# RED de SP-58 P1b (globo viejo)

8 dic 2026. Código de producción de `4fa38ef` (globo viejo: derecho (3,55; 3,5; 18), izquierdo (2,8; 3,4; 18)) más las pruebas nuevas de `ServeTests.cs` (sin commitear al correr; se commitean con esta evidencia).

- Comando: `scripts/test.sh editmode "SquashClash.Core.Tests.Rally.ServeTests"`, **una sola vez**, con el lock de Unity (`/Users/rafaallendes/sc-unity.lock`).
- Resultado: `total=22 passed=16 failed=6 skipped=0`. XML: `editmode-results-red.xml` (SHA-256 `71fadef80d2fcaa6313d49b9882a8722440b31d2d31fa87713396cb0fce33c17`). La salida de la prueba de control va dentro del XML.
- **Las 6 fallas son por aserción** (ni compilación ni excepción):

| Prueba | Aserción que falla | Cifra de Unity (globo viejo) |
|---|---|---|
| `Lob_SecondBounceEndsWithinHalfAMeterOfTheBackWall` (der.) | segundo bote a ≤ 0,5 m del fondo | 1,2133 m |
| `Lob_SecondBounceEndsWithinHalfAMeterOfTheBackWall` (izq.) | idem | 1,1490 m |
| `Lob_DoesNotTouchTheGlassBeforeTheSecondBounce` (der.) | sin vidrio antes del segundo bote | toca el vidrio ANTES del primer bote (z 9,750, altura 0,145) |
| `Lob_DoesNotTouchTheGlassBeforeTheSecondBounce` (izq.) | idem | toca el vidrio después del primer bote (z 9,750, altura 0,151) |
| `Lob_P1b_MatchesTheReplicaOfTheDiagnosis` (der.) | orden de contactos: 4 esperados | 5: frontis, lateral, vidrio, piso, piso |
| `Lob_P1b_MatchesTheReplicaOfTheDiagnosis` (izq.) | idem | 5: frontis, lateral, piso, vidrio, piso |

- **Pasan hoy y no cuentan como RED:** `Lob_IsLegal_AboveTheServiceLine_AndLandsInTheServiceQuarter` (guarda de legalidad), `Lob_IsHighOnTheFrontWall_TouchesTheSideWall_AndBouncesInTheBackQuarter` (con el mínimo M3 z ≥ 7,5 en lugar de ≥ 9) y `Drive_IsLowAndFast_WithoutTheSideWall` (sin el criterio de `:50`), más las 13 pruebas anteriores de `ServeTests`.
- **Dato adicional:** las cifras de Unity del globo viejo coinciden con `r2.tsv` §2 (der.: lateral z 7,7113, vidrio a 0,145 m de altura, piso z 9,6308, segundo bote z 8,5367; izq.: lateral z 7,4794, piso z 9,5486, vidrio a 0,151 m, segundo bote z 8,6010) y la altura por la T da 3,046 m (der.) y 2,847 m (izq.), frente a los 3,05 m del diagnóstico.

**Nota de la ronda 2:** la prueba `Lob_P1b_MatchesTheReplicaOfTheDiagnosis` que aparece arriba como RED (2 de las 6 fallas) vivía entonces en `ServeTests`; después se movió a un experimento explícito (`../replica/`). Este RED sigue siendo la corrida original, sin cambios; las 4 fallas restantes son las guardas de D2 que siguen en la regresión.
