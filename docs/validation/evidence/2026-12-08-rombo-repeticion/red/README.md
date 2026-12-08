# RED de SP-56 (rombo del objetivo durante la repetición)

- Head probado: `f7f96b42ba0131944447e4dd516667941897d449` (árbol limpio; spec en `36efbbf`, test nuevo en este commit). `scripts/device.env` copiado sin leer (SHA-256 verificado), ignorado, borrado al terminar.
- Comando, una vez, con el lock de Unity (`/Users/rafaallendes/sc-unity.lock`, liberado después): `scripts/test.sh playmode "ZReplayReticleTests"`. XML: `playmode-results.xml`.
- Producción sin cambios: el RED corre contra `main` + el test.

## Resultado

Total 2: **1 falla por aserción**, 1 pasa (guarda). Sin error de compilación ni excepción.

- `Reticle_IsNotShownWhilePlaying_AndIsShownAgainWhenItEnds_OrIsCut` **FALLA**: «while the replay plays the live target marker is not shown — Expected: False But was: True». Las precondiciones (rombo congelado visible antes de la repetición) se cumplen.
- `Reticle_TheGameSwitchedOff_IsNotBroughtBack_ByTheEndOfTheReplay` pasa en el RED: es una guarda (si el juego lo apaga, la salida de la repetición no lo vuelve a encender) que solo significa algo tras el GREEN.
