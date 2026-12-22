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

# Tercera corrida completa (22 dic, sobre `d5a74e65`)

`d5a74e65` es la integración de `origin/main` en `2e31b1d8` (#272, solo `docs/roadmap.md`) más las tres decisiones de Rafael de las 10:00 ([registro](../../../reviews/2026-11-18-po-approvals.md)). Implementa y registra: Claude (Sonnet 5.6). Sin Codex, por instrucción de Rafael. Falta la revisión de otra sesión de Claude, que se declarará no independiente (AGENTS §2).

| Archivo | Resultado |
|---|---|
| `full-editmode-3.tsv` | 2236 de 2236 |
| `full-playmode-3.tsv` | 2540 de 2540 |

Lock de Unity de 11:01:34 a 11:48:26. Sin `error CS`. Una sola corrida de cada suite.

## Los tres cambios

| Test | Cambio |
|---|---|
| `ZMatchIntroStudioTests.TheRivalWearsAwayKitAndTheHandsAreTheirs` | `away shirt` comprueba presencia bajo la franja, como la local. Se retira el helper del color con más superficie, que ya no usa nadie |
| `ZMatchIntroStudioTests.TwentyIntrosLeaveNothingBehind` | La comprobación de figuras excluye las que ya existían al terminar la primera intro |
| `ZMatchCelebrationTests.Rematch_CutsItAtOnce_AndItHappensAgain` | Se quita la llamada a `AssertUntouched`. Se actualiza el comentario del test siguiente, que decía que este fallaba |

Las raquetas en la mano dentro del estudio, que nunca se habían evaluado, pasan.

La llamada quitada de la revancha comprobaba más que el zapato: también que los pesos del saludo fueran 0, todas las piezas contra la pose sin saludo y la transformación de la figura. En este test siguen la comparación con la pose saludada, zapato y sombra. `Rematch_LeavesTheFiguresAsCharacterViewDrawsThem_AndItHappensAgain` comprueba que el saludo terminó, pero no los pesos ni la transformación de la figura.

## Mutación (`red-7.tsv`, solo `ZMatchIntroStudioTests`)

Temporal y revertida antes de las suites; el árbol quedó limpio.

- Defecto 1: el estudio viste al rival de local. Falla `away shirt`.
- Defecto 2: la figura del jugador sobrevive a `Dispose`. Falla `figures left by the twenty intros`.
- Para el defecto 2 se quitó además, solo en esa corrida, el bucle que compara los conteos de objetos: va antes y detendría el test sin llegar a la comprobación nueva.

Resultado: 5 pasan y fallan solo esas dos.

## Antes de fusionar

No se corrieron `check-release.sh` ni AutoQA (puertas de la spec, §12) ni hay revisión. La fusión necesita el sí de Rafael sobre el head exacto.

# Cuarta corrida completa (22 dic, sobre `7f07b076`)

La revancha se resuelve en la implementación, por decisión **DELEGADA al lead** ([registro](../../../reviews/2026-11-18-po-approvals.md)): `AssertUntouched` vuelve entera, zapato izquierdo incluido. La excepción de las 12:20 (`63e69cf7`) queda sin uso; ese estado no se llegó a correr. `7f07b076` integra `origin/main` en `1332184a` (#275, pulido de clips), sin conflictos. Implementa y registra: Claude (Sonnet 5.6). Sin Codex. Sin revisión todavía.

## RED y cambio

- RED, commit `cd911c80` (`red-8.tsv`, solo `ZMatchCelebrationTests`): 12 pasan y falla `Rematch_CutsItAtOnce_AndItHappensAgain` con «first frame of the rematch: figure 0 ShoeL rotation».
- Cambio, commit `7f07b076`, solo `MatchCelebrationPose.cs`: al empezar un punto (`RallyDirector.RallyStarted`, que también avisa en la revancha) pide al saludo que se aplique sin avanzar. Con el partido ya no terminado, eso solo devuelve a reposo los zapatos y la sombra que el saludo había girado. `RacketGreetingPose.cs` y `RallyDirector.cs` no cambian por esto.
- Según el código, no cambia lo que se ve: el saludo ya los restauraba en el mismo cuadro, antes de dibujar. El cambio deja el estado correcto desde el toque.
- No hizo falta volver a la opción 1: ningún otro test falló.

## Puertas

Lock compartido de 13:56:18 a 14:47:30. Sin `error CS`. Una sola corrida de cada paso.

| Paso | Archivo | Resultado |
|---|---|---|
| `ZMatchCelebrationTests` | `green-8.tsv` | 13 de 13 |
| `ZMatchIntroStudioTests` | `studio-4.tsv` | 7 de 7 |
| PlayMode completo | `full-playmode-4.tsv` | 2548 de 2548 |
| `check-release.sh` | `check-release.txt` | `RELEASE-CHECK: OK`, dev y prod, build 2312 |
| `autoqa.sh mvp` | `autoqa-summary.json`, `autoqa-report.md` | PASS, salida 0, nivel 1, 18 PASS, `dirty: false` |
| EditMode completo | `full-editmode-4.tsv` | 2236 de 2236 |

## El comprobador de AutoQA no coincide con el script

El comprobador del operador (`autoqa-check v7`, en `.claude/agents/autoqa-operator.md`), pasado en modo `read` sobre esta corrida, da **nivel 3 (integridad)** y salida esperada 3: sus 41 SHA-256 cuadran, pero exige los hashes `06fed4bd4ac9` (SL1) y `8e22575422f2` (SL5), anteriores a U1. La corrida midió `28e63d17dfbf` y `8ec4deffc6c1`, que son los vigentes (AGENTS §5) y los que espera `Scenario.cs` en `origin/main`.

Las anclas del comprobador no se tocan desde el 14 nov y esta rama no cambia ni el comprobador ni los escenarios. No se corrigió ni se repitió. Queda para el lead o Rafael.
