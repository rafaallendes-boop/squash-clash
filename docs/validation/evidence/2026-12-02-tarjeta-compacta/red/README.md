# RED de la tarjeta compacta (RAL-191), PR 1

Corrida del 2 dic 2026, en el Mac del PO bajo el lock de Unity, antes de implementar.
HEAD al correr: `2889cf5247be18f3971e99901775b6bc2639e7c6` (base de spec `a7b76d0`).
SHA del árbol exacto de fuentes (solo el test nuevo y su `.meta`, sin cambios de runtime): `6da392a589a010f94ee9b2b93eb0f888ab95d4bf`.

| Comando | Total | Pasaron | Fallaron | Omitidos | Errores CS |
|---|---:|---:|---:|---:|---:|
| `./scripts/test.sh playmode ZCompactResultCard` | 36 | 12 | 24 | 0 | 0 |

Terminó con código 1 y generó XML nuevo.

## RED por aserción (criterios a, b, c)

- `Card_SitsAtTheSafeBottom` (a): 8 de 8 fallan. Hoy la tarjeta mide 340 u y no el 92 % del panel.
- `BothBodies_AreClearOfTheCard` (b): 12 de 12 fallan. El cuerpo del jugador cruza la tarjeta en el contenido (b1).
- `WorstCase_LeavesTorsoHeadAndRacketClear` (c): 4 de 4 fallan. El torso queda bajo la tarjeta.

## Guardas (no cuentan como RED), pasan hoy

- `EverythingFits_AndNoButtonHidesUnderTheDevToggle` (d): 4 de 4.
- `PauseCard_IsUntouched` (e): 4 de 4.
- `OneTap_FromTheFirstFrame` (f): 4 de 4.

## Declaración

La guarda (e) tenía un error mío: la tolerancia del relleno y del filo (±0,01 u) no contaba la escala del panel (el relleno mide 15,94–16,13 u). Se corrigió a ±0,5 u en el test, sin tocar criterios, y el RED se corrió de nuevo. Hubo así tres corridas del filtro: la primera con la tolerancia estricta (guarda (e) en rojo por mi error); la segunda sin efecto, porque mi `sed` falló en macOS y el test no había cambiado; la tercera es la guardada aquí. El XML versionado es el de la tercera. Los `.log` no se versionan (AGENTS §3); se sustituyeron las rutas privadas del XML por `<repo>` y `<home>`.
