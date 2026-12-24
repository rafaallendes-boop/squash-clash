# Menú de inicio con el Titán al frente (24 dic 2026)

**Autoría:** implementa Claude (Opus). AGENTS §2 pide Sonnet para el código, pero no estaba disponible en esta sesión. **Revisión:** ninguna independiente todavía. Rama `claude/menu-titan-front-c9ypeo`, sobre `claude/titan-gamecenter` (`afb42c99`). [PR #293](https://github.com/rafaallendes-boop/squash-clash/pull/293) en borrador, sin fusionar y sin TestFlight.

## Qué cambia

La [spec](../superpowers/specs/2026-12-24-menu-titan-al-frente.md) trae el diseño, dónde queda cada acceso (§2), los criterios (§4), los que dejan de valer (§5) y lo **DELEGADO a Claude** (§6). En corto:

- El Titán ocupa la portada y se abre desde todo su dibujo. Una tarjeta empieza la etapa que toca del Camino.
- Los quince accesos siguen: diez en el menú y cinco en Ajustes o «Entrena tu golpe».
- Torneos no tiene botón, porque el modo no existe.
- No toca `RallyParams`, física, timing ni umbrales.

## Pruebas sobre `c8eac766`

| Puerta | Resultado |
|---|---|
| RED | No se registró. Las pruebas se escribieron junto con el cambio, sin Unity a mano |
| EditMode completo ([GitHub](https://github.com/rafaallendes-boop/squash-clash/actions/runs/51586462521)) | 2543 pruebas: 2540 pasan, 0 fallan, 2 omitidas y 1 fallo de entorno conocido en GitHub (`PresetStoreTests.ReadOnlyDirectory…`, AGENTS §3), que en el Mac debe pasar |
| PlayMode, filtradas y completo | **Sin correr** |
| Capturas SE y 16 Pro | **Sin correr** |
| check-release | **Sin correr** |
| AutoQA | No aplica: no toca timing, gesto ni contrato |

Antes de subir la rama se compiló el código y las pruebas fuera de Unity y se midieron los textos con las fuentes del juego. Eso no reemplaza ninguna puerta.

## Lo que falta pedir en el Mac

1. Filtradas: `ZTitanMenuTests`, `ZGuidedRallyFlowTests`, `ZGuidedRallyLayoutTests`, `ZShotDrillMenuLayoutTests`, `ZUiLookTests`, `ZTouchTargetTests`, `ZDeviceLayoutTests`, `ZFirstRunMenuTests`, `ZTitanScreenTests`, `ZTitanDressTests`, `ZReviewerWalkthroughTests`, `ZPlayerLocalizationTests`, `ZCobreEnglishLayoutTests`, `ZMusicTests`, `ZAudioScapeTests`, `ZHandednessTests`, `ZAssistedShotTests` y `ZCareerLevelTests`.
2. Capturas `HomeMenu` y `TitanMenuScreens`, para verlas una por una.
3. PlayMode completo y check-release sobre el head final.

## Pendiente

- Revisión independiente.
- Que Rafael lo vea y confirme los criterios reemplazados (§5).
