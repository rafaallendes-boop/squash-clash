# Lote 3: notas (22 dic 2026)

Implementa y registra: Claude (Sonnet 5.6). Sin revisión cruzada todavía.

## RED

- **Primera corrida** (`red-3a-pin-sin-aplicar.tsv`): 47 fallan y 6 pasan. `TheIntroComesSwitchedOn` falló por un defecto del propio arnés: `MatchIntroSuitePin` estaba en el espacio global, donde ya vive `AssistedShotSuitePin`, y NUnit no lo aplicó. Además, el teardown de ese test llamaba a `Shutdown` sin haber arrancado (error «Invalid index» en el log).
- **Corrección antes de guardar el RED:** el pin pasa a `SquashClash.Runtime.Tests` (el de capturas, a `SquashClash.Capture`) y el teardown solo cierra si arrancó. No cambia ninguna aserción. `AssistedShotSuitePin` no se tocó.
- **RED guardado** (`red-3.tsv`): 46 fallan por aserción y 7 pasan (las filas de §6 sin intro, el interruptor apagado y el valor por defecto).

## GREEN

- **Primer intento** (`green-3a-margen-salto.tsv`): 41 pasan y 12 fallan. Los 12 son `EveryTextFitsAndNothingOverlaps` (6 teléfonos × 2 idiomas), por una sola causa: la etiqueta «Toca para saltar» ocupaba todo el ancho y no dejaba los 16 u laterales de §3.3. Defecto de la implementación. Se corrige solo el estilo (`MatchIntro.uss`); no se toca ningún test. Se aplica el criterio dado para el lote 2: cumplir las aserciones cambiando solo la implementación.
- **Segundo intento** (`green-3.tsv`): 53 de 53 pasan.

## Pendiente para cerrar el lote

- Capturas miradas a ojo.
- PlayMode completo (los tests existentes, sin editarlos).
