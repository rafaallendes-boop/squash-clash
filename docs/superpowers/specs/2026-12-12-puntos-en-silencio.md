# Puntos en silencio

12 dic 2026. Decisiones de diseño **DELEGADAS a Claude**, a partir de la prueba de Rafael con la build 1862.

- La música del partido puede sonar en la placa «vs» y antes del primer saque. Al empezar el primer punto, se desvanece con el fundido existente. El silencio musical abarca también las esperas entre puntos. La música vuelve con la tarjeta final, con el mismo fundido. Se conservan la música del menú, el ajuste «Música», la pausa, la interrupción de audio y la atenuación de la repetición.
- El bucle de ambiente de cancha baja suavemente cuando la pelota está en juego y recupera su nivel entre puntos. Los sonidos de pelota, raqueta y pasos conservan mezcla, orden y momento.
- Tras el jingle de cada punto con ganador, independientemente de quién ganó, hasta 3 golpes dan unas pocas palmas, de 4 a 11 un aplauso normal y desde 12 el aplauso largo existente. El resultado final da una ovación. Esta decisión reemplaza el mínimo de 12 golpes del 10 dic. La reproducción varía levemente de tono y respeta los cortes por saque, «Seguir», revancha, pausa, repetición o salida.
- Las nuevas pistas proceden del sintetizador original del proyecto y se registran en su procedencia. Se mantienen los topes de mezcla, la ausencia de asignaciones recurrentes y el silencio en batch.

La introducción usa la placa «vs» existente. En el flujo actual el saque automático se prepara y se lanza en la misma llamada que inicia el partido. Al cerrarse la placa se apaga la música, aunque aún se esté jugando ese primer punto. Cuando la placa está desactivada, el punto empieza sin música de partido. La regla de los 12 golpes de la [aprobación del 10 dic](../../reviews/2026-11-18-po-approvals.md#10-dic-2026-1205--aplauso-en-rally-largo-pr-179-criterios-ak-de-la-10--sí-literal-de-rafael) se conserva para elegir el aplauso largo.
