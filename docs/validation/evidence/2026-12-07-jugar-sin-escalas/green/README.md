# GREEN de filtro — «Jugar sin escalas» (SP-53), 7 dic 2026

Head sobre el que corrió: `242a974` (implementación `dab4365` y ajustes de tests existentes `242a974`, sobre el RED `0a98db1`). Una sola corrida, bajo el lock de Unity, scripts oficiales sin modificar:

`./scripts/test.sh playmode "ZPlayDirect;ZFirstRunMenuTests;ZUserMetricsFlowTests;ZPointEndMetricTests;ZPointSummaryTests;ZAudioScapeTests;ZUiLookTests;ZShotDrillMenuLayoutTests;ZDeviceLayoutTests"`

→ **total=149 passed=149 failed=0 skipped=0**, 0 errores CS, 0 inconclusos. XML: `playmode-filter-green.xml`.

| Clase | Tests |
|---|---|
| `ZPlayDirectTests` + `ZPlayDirectLayoutTests` (nuevos, 17 + 4) | 21 (los 17 que fallaron en RED pasan; los 4 de caracterización siguen pasando) |
| `ZFirstRunMenuTests`, `ZUserMetricsFlowTests`, `ZPointEndMetricTests`, `ZPointSummaryTests`, `ZAudioScapeTests`, `ZUiLookTests` (tabla §6.2) | 14 + 4 + 2 + 16 + 18 + 12 = 66 |
| `ZShotDrillMenuLayoutTests`, `ZDeviceLayoutTests` (sin cambios; C6/C9 los nombran) | 16 + 46 = 62 |

Declarado: las dos últimas clases no figuran en la orden del brief (nuevos + §6.2); se sumaron al mismo filtro porque la spec (C9) exige que `Menu_EntryFitsUnderJugar` y `Menu_FitsInsideTheSafeArea` pasen sin cambios, y no costaron una corrida más. C6 (`ZUiLookTests.Menu_PlayAndTheWordmarkLeadTheHierarchy`) está dentro de `ZUiLookTests`.
No se corrieron EditMode, PlayMode completo, check-release ni AutoQA (el brief los reserva para el head final tras la revisión de Codex).

## Ensamblado de captura (spec §9)
`ZFirstRunCapture.cs` está en `SquashClash.Capture`, que `scripts/test.sh playmode` no ejecuta. Se comprobó que compila: el log de esa corrida (`Logs/playmode.log`, no versionado) muestra `Csc Library/Bee/artifacts/…/SquashClash.Capture.dll` y 0 coincidencias de `error CS`. La captura **no se ejecutó**.

Los XML traen rutas absolutas `/Users/...` (como la evidencia anterior).
