# RED de PR 2 (Core puro): BestPoint y ReplayBuffer

5 dic 2026. Rama `feat/repeticion-core`, commit `40042d3` (pruebas más esqueleto que compila, con métodos que no hacen nada o devuelven valores por defecto).

| Filtro | Total | Pasan | Fallan | Archivo |
|---|---|---|---|---|
| `scripts/test.sh editmode BestPoint` | 10 | 2 | 8 | `editmode-BestPoint-red.xml` |
| `scripts/test.sh editmode ReplayBuffer` | 17 | 1 | 16 | `editmode-ReplayBuffer-red.xml` |

- Todos los fallos son por aserción (`Expected ... But was ...`). Ninguno es excepción ni error CS: la compilación fue limpia.
- Los 3 tests que pasan en RED lo hacen porque el esqueleto devuelve valores por defecto que coinciden (conjunto vacío, contadores en cero, cero asignaciones). Ninguno es un criterio de la lista de §5 punto 2 que quede sin RED: cada criterio tiene al menos un test que falla.
- Solo se guardan los XML y este archivo; ningún `.log` se versiona.
