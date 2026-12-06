# RED 3 — layout del botón (decisión de SC-Lead, 6 dic 16:15), sobre `78f3a64`

Paso 0 (medición, `measure2/`): hay franja libre de ≥ 44 u en todos los perfiles y estados (la franja bajo la cabecera mide 203–265 u); no hace falta omitir el botón. Tests nuevos de esta PR, escritos antes de mover nada, una corrida bajo el lock.

`./scripts/test.sh playmode ZReplayButtonTests` → total=48 passed=31 failed=17. XML: `playmode-ZReplayButton-red3.xml`. **Los 17 fallan por aserción**:
- `Button_IsShown_…` (ajustado: la fila es una píldora de la capa del resultado, no una línea de la tarjeta): «a pill of the result layer, not a line of the card».
- `TheCard_IsTheOneOfMain_WithOrWithoutThePill` ×8 (4 perfiles × jugador/DEV, nuevo): «no replay element inside the card» (la fila está dentro de la tarjeta).
- `ThePill_IsInAFreeStrip_InEveryStateOfTheCard` ×8 (nuevo): «not over the card» (la fila está dentro de la tarjeta, así que se cruza con ella); sigue sin evaluar el resto de las aserciones (cuerpos, cabecera, DEV, área segura), que se comprueban en GREEN.
Los otros 31 (los de la ronda anterior) pasan sin cambios. No se tocó ningún test de `main` ni sus umbrales.
