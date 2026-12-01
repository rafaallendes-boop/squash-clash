# RED — Reacción al cerrar el punto

- **Commit RED (esqueleto + tests):** `fbedcb99781f2073c48e3f1ffe7682abd4e45d5f` (rama `feat/reaccion-punto`; aprobación de la spec en `b9632df`).
- **Fecha/hora (Chile):** 1 dic 2026, 10:23 (EditMode) y 10:24 (PlayMode).
- **Implementó:** Claude Sonnet; la revisión de Claude no es independiente (AGENTS §2).
- **Lock de Unity:** tomado con `mkdir /Users/rafaallendes/sc-unity.lock` antes de cada corrida y liberado después.

## Comandos (una vez cada uno, sin reintentos)

```
./scripts/test.sh editmode PointReactionPose   -> RESULT: total=15 passed=3 failed=12 skipped=0
./scripts/test.sh playmode ZPointReactionPose  -> RESULT: total=24 passed=6 failed=18 skipped=0
```

Ambos terminan con «Hay tests fallidos», que es lo esperado. El XML es de esta corrida (el script lo valida). `grep -c "error CS"` en `Logs/editmode.log` y en `Logs/playmode.log`: **0**. Sin error de compilación ni excepción: los 30 fallos son aserciones de NUnit.

## Esqueleto

`PointReactionPose` compila y no hace nada: `RoleFor` → `None`; `Start`, `End`, `Envelope` → 0; `Plays` → `false`; `Weight` → 0; `Current` → `None`; `Apply` y `OnPointEnded` vacíos. La línea de enganche en `PlaceholderPlayers.Player` ya está (por eso el criterio de «cada figura tiene su componente» es guarda).

## RED por aserción (ejemplos)

- EditMode `RoleFor_HumanWon_HumanIsWinner_RivalIsLoser`: `Expected: Winner But was: None`.
- EditMode `End_RallyWithoutMatch_IsTheCapAfterTheFreeze`: `Expected: 0.9d +/- 1e-9d But was: 0.0d`.
- PlayMode `Match_BothFiguresReact_InTheFirstPointOver`: `human figure Expected: greater than or equal to 0.99f But was: 0.0f`.
- PlayMode `Simulation_Metrics_Roles_…`: `not vacuous: both figures reached full weight in a point the human won Expected: True But was: False`.

## Tests en RED (18 de PlayMode, 12 de EditMode)

EditMode: `RoleFor_HumanWon…`, `RoleFor_RivalWon…`, `Start_…`, `End_MatchPauseWithTheRivalServing…`, `End_MatchPauseWithTheHumanServing…`, `End_RallyWithoutMatch…`, `End_NeverLeavesLessThanTheNeutralMargin…`, `Plays_DefaultPauses_AllThree`, `Plays_Omitted_…`, `Envelope_HoldsAtOne…`, `Envelope_RisesInsideTheRamp…`, `Envelope_ShortWindow…`.

PlayMode: (a) `Match_BothFiguresReact…`, `Rally_BothFiguresReact…`; (b) `WhileFrozen_NothingMoves_AndTheFirstWeightComesAfterTheFreeze`; (c) `NaturalEnd_*` (3), `Skip_…`, `ServeTouch_…`, `ClockPause_…`, `Menu_…`; (e) `AtFullWeight_PlaceAndTheFigureOffsetAreUntouched`; (f) `Case_*` (4); (g) `ASwingingFigure_…`; (d)/(e)/(f)/(g) en corrida real: `Simulation_Metrics_Roles_AndNeutralOutsideTheWindow_…` y `Rally_NoMatch_SimulationIsIdentical_…` (por «no vacía»).

## Tests de guarda (pasan desde el inicio, declarados como guarda, no como RED)

EditMode: `RoleFor_NoWinner_NobodyReacts_Guard`, `Envelope_IsZero_OutsideTheWindow_AndAtItsEdges`, `End_NeverLasts_MoreThanTheCapOfTheWindow`.

PlayMode: `EveryFigure_HasItsReaction_WithItsOwnSide` (el enganche ya está), `Practice_NeverReacts`, `MatchOver_NeverReacts`, `Freeze_StillLasts100ms_AndEndsExactlyThere`, `LastFrameBeforeTheServe_IsNeutral`, `NoWinner_NobodyReacts`.

## Constancias

- No se editó ningún test existente ni ningún archivo fuera de: `PointReactionPose.cs` (+ `.meta`), los dos archivos de test nuevos (+ `.meta`), una línea en `PlaceholderPlayers.Player` y la spec (§9 y §10, solo la aprobación).
- Los logs completos de Unity no se versionan; quedan en `Logs/evidence/red-reaccion-punto-fbedcb9/` (ignorado).
- Los XML de esta carpeta son los de las dos corridas del RED, sin editar.
