# Aviso de Game Center (24 dic 2026)

**Autoría:** implementa Claude (Opus). AGENTS §2 pide Sonnet para el código; Rafael autorizó a Claude para esta etapa hasta el 25 dic. **Revisión:** otra sesión de Claude, el 24 dic, sobre `6bad18fa`: apto para build de prueba, sin hallazgos altos. No es la revisión cruzada de Codex. Rama `claude/project-thread-2xjiup`, sobre `claude/menu-titan-front-c9ypeo` (`84fed79`). [PR #294](https://github.com/rafaallendes-boop/squash-clash/pull/294) en borrador, sin fusionar y sin TestFlight.

## Qué cambia

Rafael eligió «Agrega el aviso» el 24 dic a las 14:51, hora de Chile. Sin un sí del jugador, el juego no inicia sesión en Game Center ni envía nada. Una tarjeta lo pregunta una vez, al volver al menú tras el primer partido o tanda, y Ajustes tiene un interruptor. La [spec](../superpowers/specs/2026-12-24-aviso-game-center.md) trae textos, criterios y lo **DELEGADO a Claude**: el momento de la tarjeta y el lugar del interruptor.

No toca `RallyParams`, física, timing, umbrales ni hashes.

## Pruebas

| Puerta | Resultado |
|---|---|
| RED | No se registró. Las pruebas se escribieron junto con el cambio, sin Unity a mano |
| EditMode completo sobre `ac836c88` ([GitHub](https://github.com/rafaallendes-boop/squash-clash/actions/runs/51639292152)) | 2582 pruebas: 2579 pasan, 0 fallan, 2 omitidas y 1 fallo de entorno conocido en GitHub (`PresetStoreTests.ReadOnlyDirectory…`, AGENTS §3), que en el Mac debe pasar. Son 39 más que en la base, todas de esta rama. También compilan las pruebas de PlayMode y las capturas |
| EditMode completo sobre `3e9b39a` ([GitHub](https://github.com/rafaallendes-boop/squash-clash/actions/runs/51643102869)) | 2582 pruebas, 0 fallan. Mismo recuento |
| Filtradas de PlayMode sobre `3e9b39a` (Mac) | **303/304, FALLIDO.** Ver la sección siguiente |
| EditMode completo sobre `6bad18fa` ([GitHub](https://github.com/rafaallendes-boop/squash-clash/actions/runs/51665306474)) | 2582 pruebas, 0 fallan. Mismo recuento |
| `ZGameCenterAskTests` sobre `6bad18fa` (Mac) | 13/13 |
| Capturas `GameCenterAsk` sobre `6bad18fa` (Mac) | 8, vistas por la sesión que las corrió: la línea que falló queda en un renglón en iPhone Pro y SE |
| PlayMode completo sobre `6bad18fa` (Mac) | 2899/2899 |
| check-release sobre `6bad18fa` (Mac) | OK |
| Exportación firmada sobre `6bad18fa` (Mac) | 1.1.0 (2517), sin subir. Compila la conexión con Apple |
| `PrivacyInfo.xcprivacy` en Xcode (Mac) | Reconoce User ID y Gameplay Content, vinculados, sin rastreo, para funcionalidad de la app. Van en la app firmada |
| iPhone | **Sin ver** |
| AutoQA | No aplica: no toca timing, gesto ni contrato |

## El fallo del Mac

`ZGameCenterAskTests.TheCardFits_AndCoversTheMenu(Pro-402x874,Spanish)`: «Puedes cambiarlo en Ajustes.» mide 17,95 u de alto y la prueba calculó 32,91, o sea dos renglones. La tarjeta centra lo que contiene, así que esa línea quedaba con el ancho justo de su texto y un redondeo bastaba para pedir otro renglón. El título tenía la misma forma y el mismo riesgo. El párrafo ya ocupaba todo el ancho, porque no cabe en un renglón.

Ahora los tres textos ocupan el ancho de la tarjeta. No cambian la prueba, su tolerancia ni los textos. La causa sale de leer el estilo y la prueba. Con el arreglo (`3e497822`), la prueba pasa en el Mac.

## Lo que falta

Los resultados del Mac los leyó la sesión que los corrió, el 24 dic. La 2517 es para TestFlight: la de la tienda se exporta aparte, con `SC_APP_STORE_RELEASE=1`.

## Antes de la tienda

1. **App Privacy en App Store Connect:** hoy dice «Data Not Collected» y tiene que calzar con el manifiesto. Lo cambia Rafael.
2. **Página de privacidad:** le faltan Game Center y los datos de Mi Titán. El texto está propuesto, sin publicar.
3. **iPhone, con una build de TestFlight:** la tarjeta tras el primer partido, la hoja de Apple después del sí, un logro que llega, el interruptor apagado y un teléfono que venga de la 2504.
4. **Orden de fusión:** [#293](https://github.com/rafaallendes-boop/squash-clash/pull/293) entra antes a `main`.
5. **El sí de Rafael**, por separado: subir la build y cada fusión, sobre su head exacto.

El sí para declarar los datos ya está: 24 dic, 16:57, hora de Chile, «Sí, déjalos» ([registro](2026-11-18-po-approvals.md)). El mensaje de `3e9b39a`, escrito antes, todavía dice que falta.
