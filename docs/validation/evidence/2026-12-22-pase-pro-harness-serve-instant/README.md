# El arnés controla el instante del saque — 22 dic 2026 (Chile)

**Resultado: los instantes de saque de `ZPointReactionPoseSimulationTests` ya no dependen del reloj real. Son los mismos, bit a bit, en las dos corridas que compara el test protegido.** No está fusionado y falta la revisión independiente.

Autorización de Rafael, 22 dic 2026, 07:23: en la tarjeta «¿Autorizas un encargo aparte para que el test protegido de Pase Pro controle el instante del saque, cambiando su arnés sin tocar la tolerancia?» eligió «Sí, autorizar ese encargo aparte». [Registro](../../../reviews/2026-11-18-po-approvals.md). [Causa del fallo](../2026-12-21-pase-pro-3d-show-court/root-cause/README.md).

Base `90b82c6a`. RED `f8e51019`. Head probado `af56e124`. Implementación: Claude (Opus). Sin Codex, por instrucción de Rafael de las 07:14.

## Cambio

Un solo archivo: `Assets/SquashClash/Tests/PlayMode/ZPointReactionPoseTests.cs`.

- `Boot` llama a `OwnLaunchInstant`, que pone un manejador al principio de `Host.Launched`. En cada saque, antes de que el juego planifique nada, `AnchorLaunch` mueve el instante a 16384 s más el tiempo transcurrido del propio arnés. Usa la misma receta que `ShotRollbackTests.HostAtRealTime`.
- La base va por delante del reloj real porque el juego fecha con él la presentación de cada plan, y un plan tiene que presentarse antes del golpe que lo usa. Si el editor llevara más de 16384 s (4 h 33 min) abierto, el arnés falla con un mensaje de entorno.
- Test nuevo: `EveryLaunchInstant_AndTheContactPlannedFromIt_AreBitIdentical_InTwoBoots`.

No cambian la tolerancia (la comparación sigue siendo exacta), las aserciones existentes, el reloj, el contrato de contacto, el juego ni otros tests. `Boot` es común, así que el cambio alcanza también a `Rally_NoMatch_SimulationIsIdentical_WithTheReactionOnAndOff`, de la misma clase.

## Resultados

| Corrida | Código | Resultado |
|---|---|---|
| RED, solo el test nuevo ([salida](red.txt)) | `f8e51019` | 0/1, por aserción: los arranques lanzan a 2,10999 s y 2,85424 s |
| Clase del arnés | `af56e124` | 3/3 |
| EditMode completo | `af56e124` | 2138/2142 |
| PlayMode completo | `af56e124` | 2380/2392; los tres tests del arnés pasan |

Las suites completas **no están en verde**. Los 16 fallos son tests del lote 5 de Pase Pro, que está sin implementar, y los 16 ya constaban como fallidos en la evidencia de esa rama ([detalle](results.tsv)).

`lot2-run1.tsv` y `lot2-run3.tsv` siguen registradas como fallidas (87/88) y no se tocaron.

## Límites

- El fallo era intermitente, así que un aprobado por sí solo no demuestra el arreglo. Lo que lo sostiene es que los instantes son idénticos: el test nuevo lo comprueba en los primeros 12 saques, y el resto usa el mismo manejador.
- El reloj real sigue fechando la presentación de los planes. Por lectura del código, solo entra en comparaciones de orden que la base deja resueltas y en campos que el test ya enmascaraba.
- `WaitForBinHeadroom` y `AssertSameBins` quedan como estaban. Con este cambio la espera ya no hace falta y puede costar hasta un minuto por test. Quitarla es otro cambio del test protegido.
- `ZReplayRecorderTests` (a) tiene la misma sensibilidad y no se tocó.
