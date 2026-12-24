# Unión para la próxima build de prueba: botón de Mi Titán y Game Center (23 dic 2026)

**Autoría:** implementa Claude (Opus). **Revisión:** ninguna independiente. Rama `claude/titan-gamecenter`, unión `087bb01f` de `e66010a6` (PR #291, sobre `claude/build-1.1.0`) y `e3323499` (PR #278). PR en borrador, sin fusionar y sin TestFlight.

## Unión

Un solo conflicto, en `ZPrefsBackup.cs`: se conservan las claves de Mi Titán y la de la racha diaria. No se cambió nada más a mano. No toca RallyParams, física ni timing.

## Pruebas sobre `087bb01f`

| Puerta | Resultado |
|---|---|
| Filtradas de menú, Titán, toques, récords, tandas y ficha | 305/305 |
| EditMode completo | 2539/2539 |
| check-release | OK |
| PlayMode completo | **NO CORRIDO** |

**Por qué falta PlayMode.** En la PR #291 fallaron 2 pruebas de 2866 (`ZLiveCrowdTests.CobreCrowdReacts…` y `ZRallyApplauseTests.SoundOrDevSwitchOff…`). La hipótesis es la preferencia `sc.court.theme = noche` que quedó en el carril 1 ([informe](2026-12-23-boton-mi-titan.md)). Sigue ahí, así que la corrida volvería a fallar. Limpiarla y repetir necesita la autorización expresa de Rafael (AGENTS §2).

## Pendiente

- La autorización de Rafael, las 2 pruebas y PlayMode completo.
- El archivo firmado con Game Center: la pantalla del Mac está bloqueada.
- Verlo en el iPhone.
