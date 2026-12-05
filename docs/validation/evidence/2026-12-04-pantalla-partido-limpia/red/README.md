# RED de la pantalla de partido limpia

Corrida del 4 dic 2026, en el Mac del PO bajo el lock de Unity, antes de implementar.
HEAD al correr: `ce0c6c355a8a63212ddabd9cde49b245795d485d` (`origin/main`), con solo los tests nuevos y el cambio autorizado de `ZFirstRunMenuTests.cs:131` en el árbol (sin cambios de runtime).

| Comando | Total | Pasaron | Fallaron | Omitidos | Errores CS |
|---|---:|---:|---:|---:|---:|
| `./scripts/test.sh playmode "ZCleanMatchScreen\|Prod_ShowsOnlyThePlayersControls"` | 3 | 0 | 3 | 0 | 0 |

Terminó con código 1 y generó XML nuevo.

## RED por aserción

- `ZCleanMatchScreenTests.BuildVersion_IsHiddenInThePlayerView_AndShownInDev`: falla en «the player view on the menu hides the version».
- `ZCleanMatchScreenTests.StrokesAndTurnLine_IsHiddenInThePlayerView_AndShownInDev`: falla en «the player view hides the line».
- `ZFirstRunMenuTests.Prod_ShowsOnlyThePlayersControls_DevKeepsDemoAndPractice` (aserción de `:131` cambiada con autorización del PO): falla en «2026-12-04: the strokes and turn line is a developer line».

Los `.log` no se versionan (AGENTS §3); se sustituyeron las rutas privadas del XML por `REPO/` y `HOME/`.
