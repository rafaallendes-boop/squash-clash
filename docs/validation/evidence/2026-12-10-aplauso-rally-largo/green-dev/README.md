# GREEN de desarrollo — aplauso de rally largo (10 dic 2026)

Corridas de desarrollo con filtro, en el Mac y con el lock de Unity. **No son las puertas oficiales** (EditMode y PlayMode completos y check-release; las corre SC-PM).

- `./scripts/test.sh editmode SquashClash.Core.Tests.Rally.LongRallyTests` (lock 10:44:12–10:44:25 Chile): 2/2. XML: `editmode-LongRallyTests.xml`.
- `./scripts/test.sh playmode SquashClash.Runtime.Tests.ZRallyApplauseTests`, primera corrida (lock 10:44:25–10:44:42): 8/9. Falló `SoundOrDevSwitchOff_AsksNothing_AndTheDevButtonsWork` en «Sonido off: nothing asked» (Pending era True), por un defecto de aislamiento de la prueba nueva: el primer punto real con la semilla 9 ya fue largo y dejó un aplauso pendiente antes de la llamada sintética. Se corrigió la prueba nueva (empieza con `applause.Cut()`), sin cambiar el criterio ni la implementación.
- La misma corrida, repetida tras la corrección (lock 10:44:53–10:45:11): 9/9.
- Con las pruebas de audio existentes, sin editarlas (lock 10:45:17–10:45:56): 55/55. Son `ZAudioScapeTests` 18, `ZMusicTests` 9, `ZRivalBreathTests` 12, `ZSneakerSqueakTests` 7 y `ZRallyApplauseTests` 9. XML: `playmode-audio-and-applause.xml`.
- `python3 scripts/audio/make_audioscape.py`: salida en `make_audioscape-output.txt`. Los 15 `scape-*.wav` anteriores dan el mismo SHA-256 que antes de correrlo (comparado con `shasum -a 256`). `scape-applause.wav` mide 1400 ms, con pico 0,600 y SHA-256 `b7f4f5889d12ae08157329e66b194f2fe2c030c5f108c7eca584a60ba93b5913`.
