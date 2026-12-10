# fix-GREEN de desarrollo — aplauso de rally largo, revisión de Codex de #179 (10 dic 2026)

Corridas de desarrollo con filtro, en el Mac y con el lock de Unity, sobre `22bc8829c05fc719c51bc1b980cfcda000aa9b52` (arreglo `475dfc8` y test P3 `22bc882` encima del RED `29a853c`). **No son las puertas oficiales** (EditMode y PlayMode completos y check-release; las corre SC-PM con el sí de Rafael).

- `./scripts/test.sh playmode SquashClash.Runtime.Tests.ZRallyApplauseTests` (lock 11:12:34–11:13:31 Chile, las dos corridas): **10/10**, 0 fallas, 0 omitidas. Incluye el test del fix-RED, `Replay_OpenedAndSkippedDuringTheWait_DropsThePendingApplause`. XML: `playmode-ZRallyApplauseTests.xml` (SHA-256 `5b79bd5ecd84b0e1009d0f6c9d6e7e5654e863e274a3f0102b771692e2dc5b2b`).
- Con las pruebas de audio existentes, sin editarlas: **56/56**, 0 fallas, 0 omitidas: `ZAudioScapeTests` 18, `ZMusicTests` 9, `ZRivalBreathTests` 12, `ZSneakerSqueakTests` 7 y `ZRallyApplauseTests` 10. XML: `playmode-audio-and-applause.xml` (SHA-256 `d9f18413aad852b8046d3a73b43d3f7aa4d616537c5c58262820909f5f43f1a9`).
- 0 `error CS` en el log de la última corrida. No se guardan los .log.
- `LongRallyTests` (EditMode) no se volvió a correr: ni `LongRally.cs` ni ese test cambiaron en esta ronda.
