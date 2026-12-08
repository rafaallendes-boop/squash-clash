# RED de SP-56 (rombo del objetivo durante la repetición)

- Head probado: `f7f96b42ba0131944447e4dd516667941897d449` (árbol limpio; spec en `36efbbf`, test nuevo en este commit). `scripts/device.env` copiado sin leer (SHA-256 verificado), ignorado, borrado al terminar.
- Comando, una vez, con el lock de Unity (`/Users/rafaallendes/sc-unity.lock`, liberado después): `scripts/test.sh playmode "ZReplayReticleTests"`. XML: `playmode-results.xml`.
- Producción sin cambios: el RED corre contra `main` + el test.

## Resultado

Total 2: **1 falla por aserción**, 1 pasa (guarda). Sin error de compilación ni excepción.

- `Reticle_IsNotShownWhilePlaying_AndIsShownAgainWhenItEnds_OrIsCut` **FALLA**: «while the replay plays the live target marker is not shown — Expected: False But was: True». Las precondiciones (rombo congelado visible antes de la repetición) se cumplen.
- `Reticle_TheGameSwitchedOff_IsNotBroughtBack_ByTheEndOfTheReplay` pasa en el RED: es una guarda (si el juego lo apaga, la salida de la repetición no lo vuelve a encender) que solo significa algo tras el GREEN.

## Origen de la corrida (precisión, observación de Codex en la revisión de #169)

- La corrida RED terminó a las **11:08:50 Chile** (XML: `end-time="2026-12-08 14:08:50Z"`). El commit `f7f96b4` se creó a las **11:09:00 Chile**, después de la corrida.
- Por eso no se puede afirmar por la cronología de git que la corrida se hizo sobre el commit `f7f96b4`: se hizo sobre el árbol de trabajo que contenía el test nuevo (`ZReplayReticleTests.cs`), y ese árbol se registró después como `f7f96b4`. `f7f96b4` agrega solo el test y su `.meta` sobre la spec `36efbbf`; la producción no cambia entre `36efbbf` y `f7f96b4`.
- Lo verificable: el XML guardado es de esa corrida (2 tests, 1 falla por aserción) y el orden RED → GREEN queda acreditado por los XML (RED 11:08:50, GREEN 11:09:32–11:11:47 Chile).
