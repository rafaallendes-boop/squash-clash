# Botón de Mi Titán en el menú de inicio (23 dic 2026)

**Autoría:** implementa Claude (Opus). **Revisión:** ninguna independiente todavía. Rama `claude/titan-menu-button`, sobre `claude/build-1.1.0` (`ce274893`). PR en borrador, sin fusionar y sin TestFlight.

## Qué cambia

- `menu-titan`: una barra de 48 u, del ancho de «Jugar», encima del póster. Dice «Crear mi Titán» sin Titán y abre el creador; dice «Mi Titán» con él y abre su ficha. Cancelar o volver regresa al inicio.
- «Tu jugador» no cambia. El botón no sale con las herramientas DEV ni con un guardado de una versión más nueva, igual que el del selector.
- Los accesos públicos pasan de 14 a 15, por el botón que aprobó Rafael («Si dale, igual con el prototipo puedes agregarlo»). El lugar es una decisión **DELEGADA a Claude**. Detalle en la [spec, §7](../superpowers/specs/2026-12-20-start-menu-cleanup.md#7-enmienda-del-23-dic-2026-mi-titán-tiene-su-botón).
- `ZStartMenuCleanupTests` contaba las 6 filas en todo el menú. Ahora las cuenta bajo el póster, como dice C6, y exige que encima esté solo `menu-titan`. El límite sigue en 6.
- No toca RallyParams, física ni timing.

## Pruebas sobre `79149581`

| Puerta | Resultado |
|---|---|
| RED (`red1`) | 32 fallos de 36, porque falta `menu-titan` |
| Filtradas del botón y el menú | 36/36 |
| Vecinas (Titán, menú, toques, inglés) | 276/276 |
| EditMode completo | 2476/2476 |
| PlayMode completo | **2864/2866, FALLIDO** |
| check-release | OK |

### Los dos fallos de PlayMode

- `ZLiveCrowdTests.CobreCrowdReactsToThePointAndResult_FreezesOnPauseAndReplay`: `MissingReferenceException`, el material de la cancha ya no existe.
- `ZRallyApplauseTests.SoundOrDevSwitchOff_AsksNothing_AndTheDevButtonsWork`: volumen 0,0875 donde espera 0,07.

**Hechos.** Las preferencias de prueba del carril 1 tienen `sc.court.theme = noche`. Las dos pruebas suponen la cancha Cobre y no limpian esa clave. Con Noche el aplauso se multiplica por 1,25 (0,07 × 1,25 = 0,0875), y pasar de Cobre a Noche al pulsar «Jugar» destruye el material que la primera prueba tenía guardado. Las capturas de la App Store de hoy, en el mismo carril, eligen Noche, y Claude cortó dos de esas corridas antes de que restauraran las preferencias.

**Seguimiento, 24 dic.** Con el «Sí, hazlo» de Rafael se borró solo esa clave y las 2 pruebas pasaron, sobre la unión con Game Center (`afb42c99`, PR #292), donde PlayMode completo dio 2866/2866. La causa queda confirmada; que el valor viniera de las corridas cortadas sigue siendo una inferencia. **Esta corrida, sobre `79149581`, consta como fallida** y no se repitió en esta PR.

## Capturas

En [`docs/validation/evidence/2026-12-23-titan-menu-button`](../validation/evidence/2026-12-23-titan-menu-button): SE (375×667) y 16 Pro (402×874), ES y EN, sin y con Titán. Vistas una por una: todo cabe, nada se corta y el póster ocupa todo el ancho. Son del editor, no de un iPhone.

## Pendiente

- Verlo en el iPhone.
