# Cobre en pantalla

[Peloteo de diez segundos](cobre/rally.mp4) · [Dirección de arte](../README.md)

| Menú | Definidor | Contacto | Repetición |
|---|---|---|---|
| ![Portada](cobre/es-se-375x667-01-menu.png) | ![Ficha del Definidor](cobre/es-se-375x667-04-player-finisher.png) | ![Devolución a ras de suelo](cobre/es-se-375x667-12-contact.png) | ![Vista desde la grada](cobre/es-se-375x667-10-replay.png) |

Escena Main en Unity con el perfil de jugador, en español e inglés. El SE se renderiza a 750 × 1334 y el 16 Pro a 1206 × 2622, con zona segura simulada. La copia para revisar el Pro se reduce a la mitad. Son imágenes del Editor.

La referencia es `4cc21338` con el mismo guion de captura de esta rama. El partido sin Demo recorre saque, pausa, resultado y repetición. Durante el saludo se ve el botón de repetición desactivado. El guion espera a que se habilite para abrirla. En el segundo partido, con Demo y semilla 9, se detiene el avance de la pelota al recibir el golpe y se deja llegar a la raqueta a la clave de contacto de `SwingView` (60 ms). Las tomas se eligen por evento. Pueden diferir el instante del saludo y la fase de la estela.

| Pantalla | SE · Español | SE · English | 16 Pro · Español | 16 Pro · English |
|---|---|---|---|---|
| Menú | [Antes](antes/es-se-375x667-01-menu.png) · [Cobre](cobre/es-se-375x667-01-menu.png) | [Antes](antes/en-se-375x667-01-menu.png) · [Cobre](cobre/en-se-375x667-01-menu.png) | [Antes](antes/es-pro-402x874-01-menu.png) · [Cobre](cobre/es-pro-402x874-01-menu.png) | [Antes](antes/en-pro-402x874-01-menu.png) · [Cobre](cobre/en-pro-402x874-01-menu.png) |
| Placa vs | [Antes](antes/es-se-375x667-02-vs.png) · [Cobre](cobre/es-se-375x667-06-vs.png) | [Antes](antes/en-se-375x667-02-vs.png) · [Cobre](cobre/en-se-375x667-06-vs.png) | [Antes](antes/es-pro-402x874-02-vs.png) · [Cobre](cobre/es-pro-402x874-06-vs.png) | [Antes](antes/en-pro-402x874-02-vs.png) · [Cobre](cobre/en-pro-402x874-06-vs.png) |
| Saque | [Antes](antes/es-se-375x667-03-serve.png) · [Cobre](cobre/es-se-375x667-07-serve.png) | [Antes](antes/en-se-375x667-03-serve.png) · [Cobre](cobre/en-se-375x667-07-serve.png) | [Antes](antes/es-pro-402x874-03-serve.png) · [Cobre](cobre/es-pro-402x874-07-serve.png) | [Antes](antes/en-pro-402x874-03-serve.png) · [Cobre](cobre/en-pro-402x874-07-serve.png) |
| Pausa | [Antes](antes/es-se-375x667-04-pause.png) · [Cobre](cobre/es-se-375x667-08-pause.png) | [Antes](antes/en-se-375x667-04-pause.png) · [Cobre](cobre/en-se-375x667-08-pause.png) | [Antes](antes/es-pro-402x874-04-pause.png) · [Cobre](cobre/es-pro-402x874-08-pause.png) | [Antes](antes/en-pro-402x874-04-pause.png) · [Cobre](cobre/en-pro-402x874-08-pause.png) |
| Resultado y saludo | [Antes](antes/es-se-375x667-05-result.png) · [Cobre](cobre/es-se-375x667-09-result.png) | [Antes](antes/en-se-375x667-05-result.png) · [Cobre](cobre/en-se-375x667-09-result.png) | [Antes](antes/es-pro-402x874-05-result.png) · [Cobre](cobre/es-pro-402x874-09-result.png) | [Antes](antes/en-pro-402x874-05-result.png) · [Cobre](cobre/en-pro-402x874-09-result.png) |
| Repetición | [Antes](antes/es-se-375x667-06-replay.png) · [Cobre](cobre/es-se-375x667-10-replay.png) | [Antes](antes/en-se-375x667-06-replay.png) · [Cobre](cobre/en-se-375x667-10-replay.png) | [Antes](antes/es-pro-402x874-06-replay.png) · [Cobre](cobre/es-pro-402x874-10-replay.png) | [Antes](antes/en-pro-402x874-06-replay.png) · [Cobre](cobre/en-pro-402x874-10-replay.png) |
| Peloteo | [Antes](antes/es-se-375x667-07-rally.png) · [Cobre](cobre/es-se-375x667-11-rally.png) | [Antes](antes/en-se-375x667-07-rally.png) · [Cobre](cobre/en-se-375x667-11-rally.png) | [Antes](antes/es-pro-402x874-07-rally.png) · [Cobre](cobre/es-pro-402x874-11-rally.png) | [Antes](antes/en-pro-402x874-07-rally.png) · [Cobre](cobre/en-pro-402x874-11-rally.png) |
| Contacto | [Antes](antes/es-se-375x667-08-contact.png) · [Cobre](cobre/es-se-375x667-12-contact.png) | [Antes](antes/en-se-375x667-08-contact.png) · [Cobre](cobre/en-se-375x667-12-contact.png) | [Antes](antes/es-pro-402x874-08-contact.png) · [Cobre](cobre/es-pro-402x874-12-contact.png) | [Antes](antes/en-pro-402x874-08-contact.png) · [Cobre](cobre/en-pro-402x874-12-contact.png) |

## Selector

En la referencia el jugador no podía entrar al selector desde el menú. El catálogo de laboratorio era exclusivo de DEV.

| Perfil | SE · Español | SE · English | 16 Pro · Español | 16 Pro · English |
|---|---|---|---|---|
| Completo | [Ver ficha](cobre/es-se-375x667-02-player-all-round.png) | [Ver ficha](cobre/en-se-375x667-02-player-all-round.png) | [Ver ficha](cobre/es-pro-402x874-02-player-all-round.png) | [Ver ficha](cobre/en-pro-402x874-02-player-all-round.png) |
| Fondista | [Ver ficha](cobre/es-se-375x667-03-player-retriever.png) | [Ver ficha](cobre/en-se-375x667-03-player-retriever.png) | [Ver ficha](cobre/es-pro-402x874-03-player-retriever.png) | [Ver ficha](cobre/en-pro-402x874-03-player-retriever.png) |
| Definidor | [Ver ficha](cobre/es-se-375x667-04-player-finisher.png) | [Ver ficha](cobre/en-se-375x667-04-player-finisher.png) | [Ver ficha](cobre/es-pro-402x874-04-player-finisher.png) | [Ver ficha](cobre/en-pro-402x874-04-player-finisher.png) |
| Estratega | [Ver ficha](cobre/es-se-375x667-05-player-tactician.png) | [Ver ficha](cobre/en-se-375x667-05-player-tactician.png) | [Ver ficha](cobre/es-pro-402x874-05-player-tactician.png) | [Ver ficha](cobre/en-pro-402x874-05-player-tactician.png) |

## Reproducir en el Editor

Con el bloqueo de Unity adquirido, ejecutar `SQUASH_MOVIE=1 scripts/capture.sh after "$PWD/Logs/art" ZDeviceCapture.Identity`. Sin la variable se omite el vídeo. Para la referencia, llevar solo el arnés de captura a una copia de la revisión de origen y usar `before`. El vídeo muestra el peloteo en Demo a 30 imágenes por segundo y sin audio.

Para medir el partido en cada revisión, usar `scripts/capture.sh match-cobre "$PWD/Logs/art" ZVisualPerf` y cambiar el nombre de la serie a `match-reference` en la copia de referencia. El prefijo `match-` activa el partido con marcador y el perfil Completo. Tras 180 cuadros de calentamiento se toman 20 s de juego sin límite de cuadros con una vista de 1206 × 2622. El informe local incluye el p95 de `FrameTimeStats`, muestras de CPU y GPU, contadores de `ProfilerRecorder` y memoria de texturas. El tiempo de render del Editor depende de la carga del Mac.
