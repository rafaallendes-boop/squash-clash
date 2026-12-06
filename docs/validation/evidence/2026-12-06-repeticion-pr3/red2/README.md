# RED 2 — cambios pedidos por la revisión cruzada de #158, 6 dic 2026

Base: `1b503d6`. Cambios de producción antes del RED: solo extraer el cuerpo de `LateUpdate` como `ReplayRecorder.Tick(float)` (sin cambio de comportamiento; es la costura para probar la ruta real del reloj en el hallazgo 2). Corrida: `./scripts/test.sh playmode ZReplayRecorderTests`, bajo el lock. 0 errores CS.

## `playmode-ZReplayRecorderTests-red2.xml`: 19 tests, 12 pasan, 7 fallan

| Test | Hallazgo | Resultado |
|---|---|---|
| Demo_SwitchedOnDuringAHumanPoint_DropsThatPoint_AndTheMatchLeavesNoSelection | 1 | **RED por aserción**: «Demo switched on mid-point: not recording», esperado False, fue True |
| Demo_SwitchedOnAfterAPointWasKept_DropsTheSelection | 1 | **RED por aserción**: «no selection», esperado False, fue True |
| Demo_SwitchedOff_InAMatchStartedWithIt_DoesNotEnableRecording | 1 | **RED por aserción**: «no selection» tras apagar el piloto, esperado False, fue True |
| TheTail_NeverRecordsPastOneRealSecond_EvenAfterAFrameJump | 2 | **RED por aserción**: «the tail closes at one real second», esperado False, fue True |
| TheTail_ClosesOnABigJumpRightAfterTheEnd | 2 | **RED por aserción**: «a 1.2 s jump closes the tail», esperado False, fue True |
| TheAutopilotAndDemo_AreNotRecorded_FromTheStartOfAMatch | 1 | pasa (guarda: el piloto de principio a fin ya no grababa; reemplaza al test que esperaba grabar al apagar el piloto) |
| RecordedTrailFlagAndAlpha_AfterTheRingWrapped_… | 4 | **falló por un defecto de mi test**, no por falta de comportamiento: comparé el alfa con la fórmula, y `LineRenderer.endColor` lo guarda en 8 bits (20/255 y no 1/13). Se corrigió comparando con la pose viva (`AssertLive`). Ver abajo. |
| Simulation_Starts_Ends_AndMetrics_AreIdentical_WithTheRecorderOnAndOff | (a) | **falla, intermitente y sin relación con los hallazgos**: `DeltaMs` −37.175340912682489 (apagado) contra −37.175340912668278 (encendido), 1,4e-11 ms, índice 231 de 653. Mismo tipo que GREEN 2 (revisión de Codex: origen de tiempo real del arnés heredado). No se tocó el arnés ni la comparación ni se repitió para obtener Pass. |

Los otros 11 tests de la PR pasan.

## Test del hueco L3 (hallazgo 4): corridas focalizadas (el test solo agrega un caso; el código ya escribía la estela)
- `playmode-RecordedTrail-unmutated.xml`: con el código actual **pasa** (1/1), como se espera.
- `playmode-RecordedTrail-MUTATED-SetTrail-removed.xml`: con `SetTrail` quitado del grabador, **falla** («frame 2601: trail alpha»: esperado 0,078; fue 0,0).
- `playmode-L3-tests-MUTATED-trail-first-lap-only.xml`: con la estela escrita solo durante la primera vuelta del anillo (las ranuras conservan los valores obsoletos del cuadro k−2500), **el test viejo de L3 pasa** (confirma el hueco que señaló Codex: los cuadros 2799/2800 coinciden con 299/300) y **el nuevo falla** («frame 2600: trail on»).
- Las mutaciones se hicieron sobre una copia y se revirtieron desde un respaldo exacto; ninguna está en ningún commit.
