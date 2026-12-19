# Público e inmersión · Squash Titans

19 dic 2026, ronda 2. Base `65102706`, build 2131. Decisión **DELEGADA a Claude** (product lead). Autoría de la spec e implementación prevista de Codex. La autorización de la ronda no implica aceptación de estos detalles de diseño por Rafael.

## Una cancha que lee el partido

Sobre [Público vivo](2026-12-12-publico-vivo.md), [Canchas](2026-12-13-canchas-design.md) y [Aplauso](2026-12-10-aplauso-rally-largo.md), la misma vista de cancha sirve a todos los modos. El barrio tiene luz de tubo y acento verde, Cobre luz ámbar y Noche luz fría con acento de oro. La galería recibe contraluz, el borde alto y el pasillo detrás del vidrio recogen los colores de la sede. Un barrido de luz recorre las gradas tras los puntos grandes, con una ola de brazos y cuerpos por sectores. Evitar destellos repetidos y color en la superficie jugable, líneas o pelota. Conservar atlas, mallas, pesos, aforo, dos dibujos y materiales existentes. Sin luces físicas ni objetos por espectador.

Durante el juego solo hay respiración y luz ambiente estable. Al recibir `PointEnded` la vista lee el marcador ya actualizado. Gana la primera situación aplicable de la tabla. El criterio de remontada es visual, simétrico y local al partido. No afecta la puntuación.

| Situación | Tratamiento |
|---|---|
| Sin ganador | Sin celebración, sin consumir una remontada pendiente |
| Partido cerrado | Ovación, luz de gala y acercamiento al saludo de ambos |
| Remontada | Al igualar tras ir tres o más abajo desde el último empate, una ola que cruza toda la tribuna. Se consume al empatar |
| Punto de partido | Al quedar en `MatchBall` o salvarlo, la grada se incorpora y se iluminan los bordes. Rigen la meta y el margen de ese partido |
| Rally largo | `LongRally.IsLong` desde 12 golpes con ganador, oleada de palmas con barrido |
| Otros puntos | Se conserva la reacción breve por tramos de Público vivo |

Las reacciones grandes pueden sumar espectadores a los tramos base. La ovación final conserva el 90 %. El sonido queda exclusivamente en `RallyApplause`, con su corte, volumen, demoras y silencios actuales. Al pausar se congelan las animaciones. En la repetición el público se sienta y la iluminación vuelve a la de base. Al cortar reaparece el resultado. Salir, sacar antes o pedir revancha elimina la celebración. Sin memoria de déficit entre partidos.

## Cámara y límites

- AX-1 permanece intacto. Ningún cambio de pose ni de proyección de juego durante el rally. Solo al dibujar un punto importante ya cerrado se acerca la vista con entrada suave tras el instante congelado y salida antes del saque. En el resultado baja más y se sostiene sobre el saludo. Restaurar en el mismo cuadro, incluso al deshabilitar la cámara.
- La elección del saque humano necesita la proyección exacta del frontis para la guía y el gesto. En esa pausa hay luz y público con cámara fija. No se modifica el reloj ni la duración de ninguna pausa.
- La cámara propia de repetición ocupa una localidad lateral según el último lado visible de la pelota, dentro del ancho de cancha. Una toma fija por clip. Reencuadrar todos los centros visibles, los dos jugadores y el frontis con los márgenes existentes. Sin tocar el búfer, la reproducción ni la cámara de entrada.
- Sin cambios a Camino, reglas, tiempos, P2, solver, M2-4, configuración, hashes ni build. El entrenamiento y los menús que muestran la cancha reciben su luz base, sin resultados inventados.

## Validación

EditMode primero en rojo por aserción y después completo en verde con XML nuevo. Cubrir umbrales, ambos lados, empate, punto salvado, revancha, fin, reinicio, pausas de saque, exclusión de fases, restauración de cámara, encuadre de repetición y parámetros de shader en las tres sedes. Sin cambiar pruebas existentes. Para la comprobación visual mirar la legibilidad de pelota y líneas, el saludo entre tarjetas, la salida anticipada y la repetición en SE y Pro. Medición de rendimiento y verificación física pendientes. Esta ronda aplaza PlayMode completo, AutoQA, check-release y revisión cruzada.
