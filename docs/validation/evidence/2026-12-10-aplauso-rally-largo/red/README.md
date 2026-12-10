# RED — «Aplauso al cerrar un rally largo» — 10 dic 2026

- Worktree `sc-aplauso-rally-largo`, rama `rafaallendes-boop/sc/aplauso-rally-largo`, sobre la spec `43adc1b2eaa16bb49cedb7050f740d8ee6e5840e`. Código probado: los tests nuevos y el esqueleto que compila (sin commit todavía al correr; se commitea tal cual como commit RED, antes del GREEN).
- Esqueleto (spec §6): `LongRally.Applauds` devuelve siempre falso; `RallyApplause` con la API pública, sin suscripciones, sin clip y sin fuente (la línea de `AppBootstrap.cs` ya lo agrega); sin botones DEV; sin `scape-applause.wav`.
- Corridas con el lock de Unity (`/Users/rafaallendes/sc-unity.lock`), una a la vez, en el Mac:
  - `./scripts/test.sh editmode SquashClash.Core.Tests.Rally.LongRallyTests` — lock 10:42:22–10:43:03 Chile. **total=2 passed=0 failed=2**, 0 errores CS en el log. XML: `editmode-results.xml` (SHA-256 `faf42dd3cc3de9abcf173238a42d7e040871b2b779f28e68deaedbbcdc5ea587`).
  - `./scripts/test.sh playmode SquashClash.Runtime.Tests.ZRallyApplauseTests` — lock 10:43:09–10:43:31 Chile. **total=9 passed=0 failed=9**, 0 errores CS en el log. XML: `playmode-results.xml` (SHA-256 `a2fe1795e06ad84116d0cc9d75b764762ec092d0a46d58400c38effbebdaa405`).
- Todas fallan por aserción (ninguna por excepción ni compilación):

| Test | Aserción que falla |
|---|---|
| `LongRallyTests.Applauds_FromTwelveShots_ForEitherWinner` | «Human: 12 strokes is long», esperado True, fue False |
| `LongRallyTests.NeverApplauds_UnderTwelve_OrWithoutAWinner` | «Human with 12 strokes (control)», esperado True, fue False |
| `LongRally_AsksOneApplause_OnlyAfterTheJingleHasEnded` | «a closed long rally leaves the applause pending» |
| `InADemoMatch_EveryPointApplaudsIfAndOnlyIfItWasLong_AndNeverDuringPlay` | «rule against the PO's literal: winner Rival, 23 strokes» y «0 applause asked, expected 1» |
| `NextPoint_CutsASoundingApplause_AndDropsAPendingOne` | «the applause is sounding» |
| `Timing_NoOverlapWithTheJingle_AndEndsInsideTheMatchPause` | «scape-applause is loaded», esperado not null |
| `Rematch_LeavingAndReplay_CutIt` | «the applause is sounding» |
| `Pause_HoldsThePendingApplause_AndCutsASoundingOne` | «the pending applause is held, like the jingle» |
| `Mix_EveryLevelStaysUnderTheContactAndUnderTheJingle` | «scape-applause is loaded», esperado not null |
| `SoundOrDevSwitchOff_AsksNothing_AndTheDevButtonsWork` | «control: both on, it asks», esperado 1, fue 0 |
| `Clip_IsLoaded_OneOwnSource_NothingPlaysInBatch_NoAllocation` | «scape-applause is in Resources/Audio», esperado not null |

- Nota de método: con un esqueleto que siempre devuelve falso, una prueba que solo afirma «no aplaude» pasaría en RED. Por eso `NeverApplauds_…` lleva un control positivo (12 golpes con el mismo ganador sí aplaude), y la prueba del partido Demo compara la regla con el literal del PO (`Winner!=null && Shots>=12`), no consigo misma. Se declara como desviación menor en el resultado.
- Copia de los dos XML en el repositorio: `docs/validation/evidence/2026-12-10-aplauso-rally-largo/red/`.
