# RED — «Jugar sin escalas» (SP-53), 7 dic 2026

Base: head `003aa10b01e1b93f6a340464cb3a3525277a423a` más el commit de tests `74d72a1734bf1e7b4c20f7091779be5086456fef` (solo `ZPlayDirectTests.cs`, sin código de producción). Scripts oficiales sin modificar, bajo el lock de Unity.

`./scripts/test.sh playmode ZPlayDirect` → **total=21 passed=4 failed=17 skipped=0**, 0 errores CS. XML: `playmode-ZPlayDirect-red.xml`.

Nota de la corrida: un primer intento de la orden terminó con `total=0` antes de abrir Unity («Falta scripts/device.env»); no es una corrida de tests. Se copió `device.env` sin cambios desde el clon principal (AGENTS §3; no se leyó ni se versiona) y se corrió una sola vez.

## Las 17 fallas son por aserción
- 15 por `missing element menu-difficulty` (`Find` de NUnit: «Expected: not null But was: null»), incluidas las 4 de layout C9 (una por teléfono) y las de C2, C3 (×4), C4 (×3), C10, C11 y C13.
- `Menu_NoLongerAsksForALevel_…`: «menu-levels is gone — Expected: null But was: <VisualElement menu-levels …>» (C5).
- `OpenDifficulty_DoesNothing_OutsideTheMenu`: «FirstRunFlow.OpenDifficulty() is missing» (C8).

## Las 4 que pasan (caracterización, no RED)
`Play_StartsTheMatchAtTheSavedLevel_WithOneTap` ×3 (C1) y `Tutorial_StillGuardsTheFirstJugar_…` (C7). La spec §1 afirma que el código ya hace esto; estos tests lo fijan. No se tocaron para forzar fallas.

## Cobertura
C1, C2, C3, C4, C5, C7, C8 (incluye `CloseDifficulty` desde el menú y la pausa), C9 (4 teléfonos × DEV encendido/apagado, en `ZPlayDirectLayoutTests`, que usa `ZDeviceFixture`), C10, C11 (2000 `Refresh` en el test nuevo) y C13. C6 y C12 se verifican con tests existentes y con el diff, no con tests nuevos.
Los XML traen rutas absolutas `/Users/...` (como la evidencia anterior).
