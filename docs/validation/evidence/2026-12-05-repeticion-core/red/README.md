# RED de PR 2 (Core puro): BestPoint y ReplayBuffer

5 dic 2026. Rama `feat/repeticion-core`, commit `40042d3` (pruebas más esqueleto que compila, con métodos que no hacen nada o devuelven valores por defecto).

| Filtro | Total | Pasan | Fallan | Archivo |
|---|---|---|---|---|
| `scripts/test.sh editmode BestPoint` | 10 | 2 | 8 | `editmode-BestPoint-red.xml` |
| `scripts/test.sh editmode ReplayBuffer` | 17 | 1 | 16 | `editmode-ReplayBuffer-red.xml` |

- Todos los fallos son por aserción (`Expected ... But was ...`). Ninguno es excepción ni error CS: la compilación fue limpia.
- Los 3 tests que pasan en RED lo hacen porque el esqueleto devuelve valores por defecto que coinciden (conjunto vacío, contadores en cero, cero asignaciones). **Corrección tras la revisión:** no todos los criterios de §5 punto 2 tuvieron un test en RED. La prueba de cero asignaciones (`Append_AllocatesNothing_InSteadyState`) pasó en RED: es una guarda, no una prueba que fallara antes de implementar. Las demás tienen al menos un test que falla.
- Solo se guardan los XML y este archivo; ningún `.log` se versiona.

## Segunda ronda (revisión de Opus, observaciones L1, L2, L4, N1 y N4)

Archivo `editmode-ReplayBuffer-review-red.xml`: `ReplayBuffer` 23 tests, 19 pasan, 4 fallan, sobre el commit de pruebas (antes de las correcciones). Fallan por aserción o por tipo de excepción esperado: `Constructor_RejectsOutOfRangeArguments` (L4), `Setters_RejectIndicesOutOfRange` (L2; antes salía `IndexOutOfRangeException` o no salía nada), `EventTime_OnAnEmptyBuffer_IsZero` (N4) y `AllocationCounter_SeesADeliberateAllocation_PositiveControl` (L1).

- **Hallazgo de L1:** `GC.GetAllocatedBytesForCurrentThread` devuelve 0 en el runtime de EditMode de Unity (Mono) incluso tras reservar 1 MB, así que la prueba de cero asignaciones original no probaba nada. El control positivo lo reveló. Se midió con `GC.GetTotalMemory(false)`, que sí sube con una asignación deliberada de 4 MB (control positivo en verde) y da 0 en la ventana estable (dos corridas).
- Guardas, sin RED previo (el comportamiento ya era correcto): `Setters_NeverTouchANeighbouringFrame_AtTheEdgeIndices` y `Sample_NearTheNewestFrame_NeverReadsPastTheHeldFrames` (N1: el cambio de `hi` no altera ningún resultado observable).
