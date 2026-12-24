# Menú de inicio con el Titán al frente (24 dic 2026)

**Autoría:** implementa Claude (Opus). AGENTS §2 pide Sonnet para el código, pero no estaba disponible en esta sesión. **Revisión:** ninguna independiente todavía. Rama `claude/menu-titan-front-c9ypeo`, sobre `claude/titan-gamecenter` (`afb42c99`). [PR #293](https://github.com/rafaallendes-boop/squash-clash/pull/293) en borrador, sin fusionar y sin TestFlight.

## Qué cambia

La [spec](../superpowers/specs/2026-12-24-menu-titan-al-frente.md) trae el diseño, dónde queda cada acceso (§2), los criterios (§4), los que dejan de valer (§5) y lo **DELEGADO a Claude** (§6). En corto:

- El Titán ocupa la portada y se abre desde todo su dibujo. Una tarjeta empieza la etapa que toca del Camino.
- Los quince accesos siguen: diez en el menú y cinco en Ajustes o «Entrena tu golpe».
- Torneos no tiene botón, porque el modo no existe.
- No toca `RallyParams`, física, timing ni umbrales.

## Pruebas

| Puerta | Resultado |
|---|---|
| RED | No se registró. Las pruebas se escribieron junto con el cambio, sin Unity a mano |
| EditMode completo sobre `c8eac766` ([GitHub](https://github.com/rafaallendes-boop/squash-clash/actions/runs/51586462521)) y otra vez sobre `0d3295b` ([GitHub](https://github.com/rafaallendes-boop/squash-clash/actions/runs/51606881124)) | Igual en las dos. 2543 pruebas: 2540 pasan, 0 fallan, 2 omitidas y 1 fallo de entorno conocido en GitHub (`PresetStoreTests.ReadOnlyDirectory…`, AGENTS §3), que en el Mac debe pasar |
| Filtradas de PlayMode sobre `9f59e58` (Mac) | **428/440, FALLIDO.** Ver la sección siguiente |
| Capturas `HomeMenu` y `TitanMenuScreens` sobre `9f59e58` (Mac) | 24, vistas por la sesión que las corrió: sin problemas |
| PlayMode completo | **Sin correr** |
| check-release | **Sin correr** |
| AutoQA | No aplica: no toca timing, gesto ni contrato |

Antes de subir la rama se compiló el código y las pruebas fuera de Unity y se midieron los textos con las fuentes del juego. Eso no reemplaza ninguna puerta.

## Los doce fallos del Mac

Las causas salen de leer el código. La repetición en el Mac está pendiente, así que ninguna corrección está probada en pantalla.

**Un defecto del menú (1).** `ZTouchTargetTests.ARealTouchInTheAddedZone_ActsOnce`: las tres placas y «Tu jugador» habían perdido la zona táctil extra del 22 dic. Se corrigió en el menú: 3 u arriba y abajo. La prueba no cambia, y `ZTitanMenuTests.ATapJustOffAPlateStillCounts` cubre los cuatro botones.

**Pruebas desfasadas (11).** El menú hacía lo correcto:

- `ZTitanMenuTests.EveryEntryOfTheOldMenuIsStillThere` (4): con el Titán en uso, «Tu jugador» abre su ficha desde el 22 dic. La prueba lo exige ahora con y sin Titán, y comprueba que desde la ficha se llega a los demás jugadores.
- `ZTouchTargetTests.Guided_LessonErrorAndSuspended` y `Guided_Summary` (4): con la guía ya vista, se entra por «Entrena tu golpe» y luego «Repetir tutorial». Faltaba el segundo toque.
- `ZPlayerLocalizationTests.PlayerScreensUseTheSelectedLanguage(English)` (1): el recorrido pasa ahora por Ajustes, donde el botón «Español» se llama así en los dos idiomas a propósito. Se exceptúa solo ese botón, y se exige ese texto exacto.
- `ZAudioScapeTests.Buttons_Click_AndTheSoundSwitch…` y `ZMusicTests.MusicSwitch_IsItsOwn…` (2): leían el interruptor antes de abrir Ajustes, que es cuando se escribe su texto. Ahora abren Ajustes primero.

## Lo que falta pedir en el Mac

1. Repetir las clases tocadas: `ZTitanMenuTests`, `ZTouchTargetTests`, `ZPlayerLocalizationTests`, `ZAudioScapeTests` y `ZMusicTests`. Por el cambio en las placas, también `ZShotDrillMenuLayoutTests`, `ZDeviceLayoutTests`, `ZUiLookTests` y `ZCobreEnglishLayoutTests`.
2. PlayMode completo y check-release sobre el head final.

Las capturas no hace falta repetirlas: la zona agregada es transparente.

## Pendiente

- Revisión independiente.
- Que Rafael lo vea y confirme los criterios reemplazados (§5).
