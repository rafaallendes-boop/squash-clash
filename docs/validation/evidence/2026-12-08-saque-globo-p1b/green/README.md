# Verde de SP-58 P1b

8 dic 2026. Código con P1b (`ServeKindLob*`: der. (3,60; 4,40; 13,0), izq. (2,80; 4,40; 13,0)) y los hashes nuevos fijados en las pruebas.

- Comando: `scripts/test.sh editmode "SquashClash.Core.Tests.Rally.ServeTests;…ServePositionsTests;…RivalAiTests;…ServeReceptionMarginTests;…FatigueArmRallyTests;…MatchTests"` (todas en `SquashClash.Core.Tests.Rally`), con el lock de Unity.
- Resultado: **total=74 passed=74 failed=0 skipped=0**. XML: `editmode-results-green.xml` (SHA-256 `4118c2d5f71121a7196aef42875f3cb51e3787272b2191075df6c61a95a9b377`).
- **P1b cumplió los criterios en la primera opción** (no se pasa a P1): segundo bote a 0,3012 / 0,3013 m del fondo, cero contactos con el vidrio hasta el segundo bote, en los dos cuadros.
- **Corridas previas, declaradas:** (1) la misma lista con P1b y los hashes viejos: 74 pruebas, 72 pasan y fallan las 2 de hash (`RivalAiTests.RallyParams_ProjectionWithoutStyleFields_IsTheCurrentHash` y `ServeReceptionMarginTests.DefaultMargin_…`), como se esperaba; ninguna otra falló. (2) Una prueba desechable (no commiteada) que imprimió los cuatro hashes nuevos de una vez, porque `RivalAiTests` se detiene en la primera aserción que falla.
- **Hashes (medidos en Unity):** RallyParams `eca759185bb6` (antes `249979628e7c`); con «Saque nuevo» apagado `43694933a26e` (antes `45faf866376c`); proyección sin `HumanServeEarlyMs` `c52abd67f633` (antes `d39cb1b9f9c9`); histórica apagada `2651908ca0f1` (antes `c1c3beb5e744`). Sin cambio: sin `ServeKind*` `b2311f168c30`.
- **Unity frente a Python** (salida de `Lob_P1b_MatchesTheReplicaOfTheDiagnosis` dentro del XML): ver la tabla del PR. Pasos de Unity 59 / 186 / 202 / 300 frente a 58,8 / 185,2 / 201,5 / 300,0 de `r2.tsv`.
- No se corrieron las puertas completas (EditMode completo, PlayMode, check-release, AutoQA): las corre SC-PM.
