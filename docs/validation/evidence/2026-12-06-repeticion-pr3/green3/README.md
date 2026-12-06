# GREEN 3 — cambios pedidos por la revisión cruzada de #158, 6 dic 2026

`./scripts/test.sh playmode ZReplayRecorderTests`, bajo el lock, con la implementación de los hallazgos 1–3 sobre el RED 2 (`d7e37bd`). 0 errores CS.

**Resultado: 19 tests, 18 pasan, 1 falla.**

- Pasan los 5 tests RED del RED 2 (3 de piloto/Demo y 2 de cola), el test de L3 para estela y alfa, y los otros 12 de la PR. El test viejo `TheAutopilotAndDemo_AreNotRecorded_UntilTheyAreSwitchedOff` (que esperaba grabar al apagar el piloto, lo contrario de §8.6) ya no existe: lo reemplazan `TheAutopilotAndDemo_AreNotRecorded_FromTheStartOfAMatch` y `Demo_SwitchedOff_InAMatchStartedWithIt_DoesNotEnableRecording`.
- **Falla (a)** `Simulation_Starts_Ends_AndMetrics_AreIdentical_WithTheRecorderOnAndOff`, en «same metrics kind+payload»: índice 339 de 653, `DeltaMs` Expected (apagado) 28.37042684636515, But was (encendido) 28.37042684637936.
  - Son **exactamente los mismos valores e índice que en GREEN 2**: en las corridas filtradas la falla se reproduce con la misma firma (en el RED 2 fue otra línea: índice 231, −37.17534091268…, la misma diferencia de 1,4e-11 ms). Pasó en GREEN 1 y en el gate de PlayMode completo (donde corre mucho después de arrancar el editor).
  - Es coherente con la atribución de Codex (origen de tiempo real del arnés heredado), no con el grabador. No se tocó el arnés ni la comparación y no se repitió para obtener Pass. Queda pendiente de decisión de SC-PM/SC-Lead.
