# Aviso de Game Center

24 dic 2026. Rafael eligió «Agrega el aviso» el 24 dic a las 14:51, hora de Chile, entre las opciones para Game Center en la 1.1. Autoría: Claude. Lo que no venía en esa respuesta es **DELEGADO a Claude** y se marca así. La revisión de Claude sobre su propio trabajo no es independiente (AGENTS §2).

Cambia el §2 de [Game Center](../../release/2026-12-22-game-center.md): el inicio de sesión ya no es automático al abrir el menú. No toca `RallyParams`, física, timing, umbrales ni las zonas de AGENTS §4.

## 1. Regla

Sin un sí del jugador, el juego no inicia sesión en Game Center ni envía nada. Lo que gana queda guardado en el iPhone.

| Respuesta guardada (`sc.gamecenter.consent`) | Qué pasa |
|---|---|
| Ninguna, o un valor desconocido | No inicia sesión ni envía. Los logros ganados quedan en `sc.gamecenter.pending`. La tarjeta pregunta cuando corresponde (§2) |
| 1, sí | Inicia sesión una vez por apertura, en el menú. Envía lo pendiente y lo nuevo |
| 2, no | No inicia sesión ni envía. Los logros se siguen guardando, por si lo enciende. No vuelve a preguntar |

**Quien viene de la build 2504** ya pudo iniciar sesión, pero no tiene respuesta guardada. Se le pregunta igual y nada sale antes de su sí. Los logros que esa build ya envió no se pueden recoger desde el juego.

## 2. La tarjeta

Aparece una sola vez, sobre el menú, **al volver de un partido que cuenta o de una tanda terminada en esa misma apertura** (**DELEGADO a Claude**). Por eso nunca sale:

- en el menú con que se abre el juego, ni la primera vez ni después, aunque haya logros guardados de antes;
- mientras el primer rally guiado siga pendiente;
- encima del partido, de la tarjeta de resultado o de la petición de reseña.

| | Español | Inglés |
|---|---|---|
| Título | ¿Usar Game Center? | Use Game Center? |
| Texto | Tus logros y marcas se envían a Apple, y otros jugadores pueden ver tu apodo y tu puntaje. | Your achievements and scores are sent to Apple, and other players can see your nickname and score. |
| Nota | Puedes cambiarlo en Ajustes. | You can change this in Settings. |
| Sí | Usar Game Center | Use Game Center |
| No | Ahora no | Not now |

«Ahora no» es una respuesta: no se vuelve a preguntar. Quien cierra el juego sin responder no ha respondido, y la verá al volver de otro partido. Los dos botones llevan al menú. Tras un sí, iOS puede mostrar encima su propia hoja de Game Center.

## 3. Ajustes

«Game Center: sí» / «Game Center: no» comparte la fila de «Créditos», así Ajustes no crece y sigue entero en el iPhone SE (**DELEGADO a Claude**). Sin respuesta se lee «no». Encenderlo es dar el sí, con el mismo efecto que en la tarjeta. Apagarlo deja de enviar en el acto y esconde «Logros» en «Tus récords». No cierra la sesión de Game Center del iPhone ni borra lo ya enviado: eso es de iOS.

Si el inicio de sesión falla o el jugador cancela la hoja de iOS, se intenta en la próxima apertura, o al apagar y encender el interruptor.

En una compilación sin Game Center (todas menos el archivo de distribución) no hay tarjeta ni interruptor, y «Créditos» ocupa la fila entera, como hoy.

## 4. Criterios

| | Criterio | Prueba |
|---|---|---|
| C1 | Sin respuesta, nada inicia sesión ni sale, también con la sesión ya iniciada en el iPhone. Los logros quedan guardados | `GameCenterServiceTests` |
| C2 | Un sí inicia sesión una vez y envía lo guardado. Se recuerda en la próxima apertura | `GameCenterServiceTests` |
| C3 | Un no se recuerda, nada sale y no se vuelve a preguntar | `GameCenterServiceTests`, `ZGameCenterAskTests` |
| C4 | Apagarlo corta en el acto. Encenderlo envía lo guardado | `GameCenterServiceTests` |
| C5 | Solo se pregunta tras un partido o tanda de esta apertura y con el rally guiado resuelto | `GameCenterConsentTests`, `GameCenterServiceTests`, `ZGameCenterAskTests` |
| C6 | La tarjeta sale al volver de un partido jugado, no sobre su resultado | `ZGameCenterAskTests` |
| C7 | Tarjeta y Ajustes enteros en iPhone SE y Pro, en los dos idiomas. Con la tarjeta abierta, el menú no recibe toques | `ZGameCenterAskTests` |
| C8 | Sin Game Center en la compilación, no se ve nada nuevo | `ZGameCenterAskTests` |
| C9 | `Social` sigue solo dentro de su guarda | `IosReleaseLaneTests.SocialApi_IsOnlyUsedInsideTheGameCenterGuard` |

Las pruebas usan un Game Center de mentira (`GameCenterService.UseForTests`, solo Editor y pruebas). La conexión real se ve únicamente en un iPhone, con una build de TestFlight.
