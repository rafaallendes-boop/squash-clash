# GREEN — ReplayStage + ReplayPlayer (Repetición PR 4), 6 dic 2026

Comando: `./scripts/test.sh playmode "ZReplayPlayerTests;ZReplayDevTriggerTests"`, bajo el lock de Unity, sobre el código real.

- Primera corrida (`playmode-run1-17of18.xml`): total=18 passed=17 failed=1. La falla era `Stage_Frame_K_IsTheRecorded_Frame_K`: «frame 1: trail alpha, figure 0, esperado 0,1 ± 0,001, fue 0,10196». No era del código: el degradado de `LineRenderer` guarda el alfa en 8 bits (0,1 → 26/255) y el test generaba alfas que no caben en 8 bits. La tolerancia no se tocó; el generador del test pasó a alfas múltiplos de 1/255 (`k%10*25/255f`). Declarado: es un cambio a un test escrito en esta misma PR, no a un test existente ni a un umbral.
- Segunda corrida (`playmode-ZReplayPlayer-ZReplayDevTrigger-green.xml`): total=18 passed=18 failed=0 skipped=0, 0 errores CS.

Qué quedó implementado: `BallHideReason` y motivos de ocultamiento en `BallView`; `PlaceholderPlayers.SetHidden`; `ReplayStage`; `ReplayPlayer` (`Play`, `PlayBest`, `SetSpeed`, `Cut`, `Tick`, evento `Ended`); la sección DEV `ReplayDevSection` en el ensamblado `SquashClash.DevPanel`.
