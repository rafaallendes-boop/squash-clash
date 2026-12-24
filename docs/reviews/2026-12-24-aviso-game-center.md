# Aviso de Game Center (24 dic 2026)

**Autoría:** implementa Claude (Opus). AGENTS §2 pide Sonnet para el código; Rafael autorizó a Claude para esta etapa hasta el 25 dic. **Revisión:** ninguna independiente todavía. Rama `claude/project-thread-2xjiup`, sobre `claude/menu-titan-front-c9ypeo` (`84fed79`). [PR #294](https://github.com/rafaallendes-boop/squash-clash/pull/294) en borrador, sin fusionar y sin TestFlight.

## Qué cambia

Rafael eligió «Agrega el aviso» el 24 dic a las 14:51, hora de Chile. Sin un sí del jugador, el juego no inicia sesión en Game Center ni envía nada. Una tarjeta lo pregunta una vez, al volver al menú tras el primer partido o tanda, y Ajustes tiene un interruptor. La [spec](../superpowers/specs/2026-12-24-aviso-game-center.md) trae textos, criterios y lo **DELEGADO a Claude**: el momento de la tarjeta y el lugar del interruptor.

No toca `RallyParams`, física, timing, umbrales ni hashes.

## Pruebas

| Puerta | Resultado |
|---|---|
| RED | No se registró. Las pruebas se escribieron junto con el cambio, sin Unity a mano |
| EditMode completo sobre `ac836c88` ([GitHub](https://github.com/rafaallendes-boop/squash-clash/actions/runs/51639292152)) | 2582 pruebas: 2579 pasan, 0 fallan, 2 omitidas y 1 fallo de entorno conocido en GitHub (`PresetStoreTests.ReadOnlyDirectory…`, AGENTS §3), que en el Mac debe pasar. Son 39 más que en la base, todas de esta rama. También compilan las pruebas de PlayMode y las capturas |
| Filtradas de PlayMode (Mac) | **Sin correr** |
| Capturas (Mac) | **Sin correr** |
| PlayMode completo y check-release (Mac) | **Sin correr** |
| AutoQA | No aplica: no toca timing, gesto ni contrato |

## Lo que falta pedir en el Mac

1. **Filtradas:** `ZGameCenterAskTests` (nueva) y, por el cambio en Ajustes y en la apertura del menú, `ZTouchTargetTests`, `ZDeviceLayoutTests`, `ZTitanMenuTests`, `ZFirstRunMenuTests`, `ZMatchSetupTests`, `ZPlayerLocalizationTests`, `ZCobreEnglishLayoutTests`, `ZUiLookTests`, `ZReviewerWalkthroughTests` y `ZPlayDirectTests`.
2. **Capturas:** `scripts/capture.sh aviso-game-center <carpeta> ZDeviceCapture.GameCenterAsk`. Son ocho: la tarjeta y Ajustes, en español e inglés, en iPhone SE y Pro.
3. **Suite completa** de PlayMode y check-release sobre el head final, juntas con #293 si conviene (AGENTS §3).
4. **Exportación con Game Center** (`scripts/release-ios.sh --export`), la única que compila la conexión con Apple. Cambió de forma, así que la build 2504 no la acredita.

En el iPhone, con una build de TestFlight: la tarjeta tras el primer partido, la hoja de Apple después del sí, un logro que llega, y apagar el interruptor.

## Pendiente

- Revisión independiente.
- El sí de Rafael al cambio del manifiesto de privacidad y de las dos comprobaciones que hoy exigen «no se recopilan datos». Va en un commit aparte, el último de la rama, y se puede quitar solo. Declara ID de usuario y contenido del juego, vinculados, sin rastreo, para funcionalidad de la app. Los nombres exactos de esas dos categorías no se pudieron leer en la página de Apple: hay que abrir el archivo en Xcode y ver que los reconoce.
