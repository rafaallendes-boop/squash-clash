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
