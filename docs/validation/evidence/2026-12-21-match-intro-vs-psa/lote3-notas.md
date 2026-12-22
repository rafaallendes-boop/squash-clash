# Lote 3: notas (22 dic 2026)

Implementa y registra: Claude (Sonnet 5.6). Sin revisión cruzada todavía.

## RED

- **Primera corrida** (`red-3a-pin-sin-aplicar.tsv`): 47 fallan y 6 pasan. `TheIntroComesSwitchedOn` falló por un defecto del propio arnés: `MatchIntroSuitePin` estaba en el espacio global, donde ya vive `AssistedShotSuitePin`, y NUnit no lo aplicó. Además, el teardown de ese test llamaba a `Shutdown` sin haber arrancado (error «Invalid index» en el log).
- **Corrección antes de guardar el RED:** el pin pasa a `SquashClash.Runtime.Tests` (el de capturas, a `SquashClash.Capture`) y el teardown solo cierra si arrancó. No cambia ninguna aserción. `AssistedShotSuitePin` no se tocó.
- **RED guardado** (`red-3.tsv`): 46 fallan por aserción y 7 pasan (las filas de §6 sin intro, el interruptor apagado y el valor por defecto).
