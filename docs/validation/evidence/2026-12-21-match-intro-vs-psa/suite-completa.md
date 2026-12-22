# Suites completas (22 dic, sobre `5db5bc7f`)

| Archivo | Resultado |
|---|---|
| `full-editmode.tsv` | 2203 de 2203 |
| `full-playmode.tsv` | 2453 de 2457 |

Los 4 fallos están en tests nuevos de este trabajo. Ningún test anterior falla y ninguno se editó.

| Test | Motivo | Detalle |
|---|---|---|
| `ZMatchIntroStudioTests.TheRivalWearsAwayKitAndTheHandsAreTheirs` | La aserción pide un color exacto y la malla lo mezcla en los costados | `lote2-fallos.md` |
| `ZMatchIntroStudioTests.TheStudioIsIsolatedAndItsLensFramesTheScene` | Pide profundidad 24 y Unity entrega 32 | `lote2-fallos.md` |
| `ZMatchIntroStudioTests.TwentyIntrosLeaveNothingBehind` | Cuenta las figuras vivas que dejó otro test | `lote2-fallos.md` |
| `ZMatchCelebrationTests.Rematch_CutsItAtOnce_AndItHappensAgain` | Compara antes de que el saludo restaure los zapatos | `lote4-notas.md` |

Los dos primeros cortan el test antes de comprobar: camiseta de visita y raqueta en la mano dentro del estudio, MSAA, formato y tope de 1440 px de la textura, y `StopRendering`. Eso queda sin evaluar.

No se corrieron `check-release.sh`, AutoQA ni la revisión cruzada: son del Lote 6.

# Segunda corrida completa (22 dic, sobre `f21987f9`)

`f21987f9` es la integración de `origin/main` en `bea9ff95` (#271, RAL-212), sin conflictos, más el cambio de las dos aserciones que Rafael autorizó a las 07:12 ([registro](../../../reviews/2026-11-18-po-approvals.md)). Implementa y registra: Claude (Sonnet 5.6). Sin revisión cruzada todavía.

| Archivo | Resultado |
|---|---|
| `full-editmode-2.tsv` | 2236 de 2236 |
| `full-playmode-2.tsv` | 2537 de 2540 |

Lock de Unity de 07:18:20 a 08:01:44. Sin `error CS`. Una sola corrida: no se repitió ni se corrigió nada después.

| Test que falla | Motivo | Estado |
|---|---|---|
| `ZMatchIntroStudioTests.TheRivalWearsAwayKitAndTheHandsAreTheirs` | `away shirt`: esperaba (255,243,216) y leyó (252,240,214) | **Nuevo a la vista**, pendiente de Rafael |
| `ZMatchIntroStudioTests.TwentyIntrosLeaveNothingBehind` | Encuentra las dos `CharacterView` vivas de `Reference Players` | Pendiente de Rafael |
| `ZMatchCelebrationTests.Rematch_CutsItAtOnce_AndItHappensAgain` | Rotación de `ShoeL` en el primer cuadro de la revancha | Pendiente de Rafael |

## El cambio autorizado

- Antes de la corrida completa se comprobó que las dos aserciones nuevas pueden fallar, con una mutación temporal y revertida del estudio (jugador de visita y profundidad de 16 bits): fallan las dos (`red-6.tsv`, solo esa clase).
- En la corrida completa pasa `home shirt`, y `TheStudioIsIsolatedAndItsLensFramesTheScene` pasa entero, incluido lo que antes no se evaluaba: MSAA, formato, tope de 1440 px y `StopRendering`.

## `away shirt`

- Es la aserción siguiente a la autorizada y no se había evaluado nunca. La autorización, tal como se encargó, se limita a la camiseta local y a la profundidad, así que no se cambió.
- Tiene la misma causa que la local ([lote2-fallos.md](lote2-fallos.md)): los costados tiñen la camiseta hacia el short y el tono con más superficie no es el exacto. Cambiando solo la implementación no se cumple sin repintar la malla, retocar el equipamiento o tocar `AthleteModel.cs`.
- El test se detiene ahí: **la raqueta en la mano correcta dentro del estudio sigue sin evaluar**. En la figura sola sí se prueba (`ZMatchIntroPoseTests.TheHandStaysOnTheGrip_AndItIsTheChosenHand`).
- Según el código (no se corrió), la comprobación de presencia bajo la franja también serviría para la visita.

## Los otros dos

No se cambió código ni aserciones.

- **`TwentyIntrosLeaveNothingBehind`.** Las figuras son del juego, no del estudio. Borrarlas pediría cambiar `PlaceholderPlayers.cs` (§10.1: solo se lee) o el cierre de la app solo para aislar un test.
- **`Rematch_CutsItAtOnce…`.** Podría intentarse que la celebración deje zapatos y sombra en reposo en el momento de tocar Revancha; no se probó. No cambia nada en pantalla, porque el saludo ya los restaura en ese mismo cuadro antes de dibujar, así que sería código escrito solo para la aserción. El criterio 18 lo cubre `Rematch_LeavesTheFiguresAsCharacterViewDrawsThem_AndItHappensAgain`, que pasa.
