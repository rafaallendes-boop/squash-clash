# Build 1.1.0 (2504): botón de Mi Titán y Game Center (23 y 24 dic 2026)

**Autoría:** implementa Claude (Opus). **Revisión:** ninguna independiente. Rama `claude/titan-gamecenter`, unión `087bb01f` de `e66010a6` (PR #291, sobre `claude/build-1.1.0`) y `e3323499` (PR #278). PR en borrador, sin fusionar.

## Unión

Un solo conflicto, en `ZPrefsBackup.cs`: se conservan las claves de Mi Titán y la de la racha diaria. No se cambió nada más a mano. No toca RallyParams, física ni timing.

## Pruebas

| Puerta | Head | Resultado |
|---|---|---|
| Filtradas de menú, Titán, toques, récords, tandas y ficha | `087bb01f` | 305/305 |
| EditMode completo | `087bb01f` | 2539/2539 |
| check-release | `087bb01f` | OK |
| Las 2 pruebas que fallaron en la PR #291 | `afb42c99` | 2/2 |
| PlayMode completo, una vez | `afb42c99` | 2866/2866 |

`afb42c99` solo agrega un informe a `087bb01f`. No se corrió AutoQA: el cambio no toca timing, gesto ni contrato (AGENTS §3).

**La corrida fallida de la PR #291 (2864/2866, sobre `79149581`) sigue constando como fallida.** Su causa quedó confirmada: la preferencia `sc.court.theme = noche`, que quedó en las preferencias de prueba del carril 1. Con el «Sí, hazlo» de Rafael (24 dic) se borró solo esa clave, con copia previa, y las 2 pruebas pasaron sin cambiar código. Lo más probable es que viniera de las capturas de la tienda que Claude cortó a la mitad el 23 dic.

## Archivo y subida

Rafael aprobó la build «incluida la subida a Equipo»: «Si, empieza con todo» (24 dic, copiado por el servidor desde otra sesión). El archivo sale de `afb42c99` con `scripts/release-ios.sh --export` y el paso de subida de AGENTS §8. Antes de subir se comprobó: versión 1.1.0, build 2504, bundle, firma válida, carpeta de métricas visible, capacidad de Game Center, `GameKit` opcional y sin exigirlo en `Info.plist`. Xcode confirmó la subida a las 10:09, hora de Chile.

No se fusionó nada a `main`, no se agregó a «Probadores externos» ni se envió nada a revisión.

## Límites

- Falta confirmar en App Store Connect que Apple terminó de procesarla y que llegó a «Equipo», que tiene distribución automática.
- Nada de esto se ha visto en el iPhone. Es la primera build con Game Center en TestFlight.

## Qué probar en el iPhone

1. **Mi Titán:** el botón de arriba del menú abre el creador y, una vez creado, la ficha.
2. **Game Center:** inicio de sesión al abrir el menú sin tapar nada, ganar un partido en Fácil (primera victoria) y «Logros» en «Tus récords».
