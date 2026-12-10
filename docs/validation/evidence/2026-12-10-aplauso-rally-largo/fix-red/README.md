# fix-RED — aplauso de rally largo, P2 de la revisión de Codex (#179) — 10 dic 2026

- Worktree `sc-aplauso-rally-largo`, rama `rafaallendes-boop/sc/aplauso-rally-largo`. Código probado: head `c2e479e5a622374a9f111634b9ddb483af3874c4` (sin cambios de producción) más el test nuevo en `Assets/SquashClash/Tests/PlayMode/ZRallyApplauseTests.cs` (SHA-256 del archivo al correr: `4d1cd5a13ef4ac43b48020b76df779a89891748b1ef02a2a283265c7e88897ea`), sin commit al correr; se commitea tal cual como commit RED, antes del arreglo.
- Test nuevo de esta PR (ningún test de `main` se tocó): `ZRallyApplauseTests.Replay_OpenedAndSkippedDuringTheWait_DropsThePendingApplause`. Deja un aplauso pendiente, abre la repetición (`ReplayProbe` verdadero) durante la espera, la salta (`ReplayProbe` falso) y afirma, según la spec §3.2, que el primer `Tick` con la repetición activa descarta lo pendiente y que, ya saltada la repetición y con el mismo punto en `PointOver`, el aplauso no suena.
- Corrida con el lock de Unity (`/Users/rafaallendes/sc-unity.lock`), lock 11:11:43–11:11:59 Chile:
  `./scripts/test.sh playmode SquashClash.Runtime.Tests.ZRallyApplauseTests.Replay_OpenedAndSkippedDuringTheWait_DropsThePendingApplause`
  → **total=1 passed=0 failed=1 skipped=0**; 0 `error CS` en el log.
- Falla por aserción (no por excepción ni compilación), `ZRallyApplauseTests.cs:205`: «the first tick with the replay active drops the pending applause — Expected: False, But was: True».
- XML: `playmode-results.xml` (SHA-256 `71bbb382869547521885d5fbb2ba81052823aa1b52f63fd5a5de7875bfe72744`). No se guarda el .log.
- Copia en el repositorio: `docs/validation/evidence/2026-12-10-aplauso-rally-largo/fix-red/`.
