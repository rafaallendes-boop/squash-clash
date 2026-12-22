# Lote 3: notas (22 dic 2026)

Implementa y registra: Claude (Sonnet 5.6). Sin revisión cruzada todavía.

## RED

- **Primera corrida** (`red-3a-pin-sin-aplicar.tsv`): 47 fallan y 6 pasan. `TheIntroComesSwitchedOn` falló por un defecto del propio arnés: `MatchIntroSuitePin` estaba en el espacio global, donde ya vive `AssistedShotSuitePin`, y NUnit no lo aplicó. Además, el teardown de ese test llamaba a `Shutdown` sin haber arrancado (error «Invalid index» en el log).
- **Corrección antes de guardar el RED:** el pin pasa a `SquashClash.Runtime.Tests` (el de capturas, a `SquashClash.Capture`) y el teardown solo cierra si arrancó. No cambia ninguna aserción. `AssistedShotSuitePin` no se tocó.
- **RED guardado** (`red-3.tsv`): 46 fallan por aserción y 7 pasan (las filas de §6 sin intro, el interruptor apagado y el valor por defecto).

## GREEN

- **Primer intento** (`green-3a-margen-salto.tsv`): 41 pasan y 12 fallan. Los 12 son `EveryTextFitsAndNothingOverlaps` (6 teléfonos × 2 idiomas), por una sola causa: la etiqueta «Toca para saltar» ocupaba todo el ancho y no dejaba los 16 u laterales de §3.3. Defecto de la implementación. Se corrige solo el estilo (`MatchIntro.uss`); no se toca ningún test. Se aplica el criterio dado para el lote 2: cumplir las aserciones cambiando solo la implementación.
- **Segundo intento** (`green-3.tsv`): 53 de 53 pasan.

## Capturas (también las poses del lote 2)

`Logs/art/match-intro/` (no versionadas): 402×874 y 375×667, ES y EN, a 0,40 s, 1,20 s y 2,10 s, contra los tres estilos y con jugador zurdo. Se generan con `scripts/capture.sh match-intro <directorio> SquashClash.Capture.ZDeviceCapture.MatchIntroScreens`. La primera corrida falló porque el código de captura no fijaba la preferencia del rally guiado; se corrigió ahí.

Miradas: la composición de §3.2, la T, las barras, las tres poses y la apertura sobre la cancha con el saque en vuelo se ven como dice la spec. Observaciones, sin cambios:

- Sobre las figuras queda bastante espacio vacío, porque el encuadre es siempre de 2,3 m de ancho (§4.4).
- En el jugador zurdo con brazos cruzados, la cabeza de la raqueta tapa parte de la mejilla vista desde la cámara. El límite de §7 (0,20 m al centro de la cabeza, en 3D) se cumple.

## Cierre

PlayMode completo: ver `suite-completa.md`. Los tests existentes pasan sin editarse.
