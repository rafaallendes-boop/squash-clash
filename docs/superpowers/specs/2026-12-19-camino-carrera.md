# Camino a Los Ángeles · carrera

19 dic 2026 · base `65102706` · rama `feat/camino-carrera`. Decisión de avanzar **DELEGADA a Claude** como product lead. Propuesta de implementación de Codex para revisión. Conserva la [escalera y sus acciones](2026-12-11-camino-a-lima.md#8-camino-a-los-ángeles-siguiente-etapa-y-empezar-de-nuevo-13-dic), los [consejos](2026-12-15-linea-rival-etapa.md), las [canchas](2026-12-13-canchas-design.md) y el [público vivo](2026-12-12-publico-vivo.md).

## Recorrido

Las ocho etapas siguen visibles juntas. Una cabecera de color identifica cada capítulo y su cancha. La última placa del tramo distingue al jefe. Cada victoria nueva da una estrella visible en su placa. Se mantienen los nombres ficticios, las ciudades, la mezcla de estilos, los tres niveles base, el consejo de la próxima etapa y el reinicio con confirmación.

| Capítulo | Etapas | Cancha y ambiente | Jefe ficticio | Factor de error |
|---|---|---|---|---|
| I · Chile | 1–3 | Barrio, gradas dispersas, jade | Pancho Sanhueza, Concepción | 0,85 |
| II · Sudamérica | 4–6 | Cobre, tribuna llena, coral | Cote Errázuriz, Santiago | 0,80 |
| III · Los Ángeles | 7–8 | Noche, banderines y focos, cítrico | Lucho Paredes, Los Ángeles | 0,75 |

En cada punto del jefe, multiplicar solo las desviaciones de puntería y potencia del perfil Completo de su nivel por el factor de la tabla. Conservar percepción, posición, timing, temperatura, semilla y reglas. La revancha conserva el jefe. Al salir se descarta. No mutar parámetros, presets ni hashes. Medir la dificultad percibida después. Crece la participación en las reacciones por etapa hasta la final, manteniendo las bandas de largo de rally, la mayoría de pie al cierre, el silencio en repetición, la pausa y los topes de mezcla por cancha.

## Presentación y final

Desde la lista o Siguiente etapa, tras tutorial y selección, el jefe ocupa la pantalla antes de lanzar el saque. Durante 4 s entra un retrato vectorial original de brazos cruzados con el lenguaje gráfico del cartel de inicio. La ficha incluye capítulo, nombre, ciudad, estilo, nivel, frase y aviso de salto. Un toque en cualquier parte o el fin del tiempo inicia el partido una sola vez. Revancha va directo al juego. Todo el texto se ofrece en español e inglés y respeta el área segura del iPhone 16 Pro.

Solo la etapa 8 se juega al mejor de tres parciales. Cada parcial conserva la meta y el margen vigentes. El ganador saca desde la derecha al abrir el siguiente. El marcador muestra puntos y parciales. No se corta el partido, el cansancio ni el conteo de puntos al cambiar de parcial. La bola de partido exige poder ganar la serie. Al segundo parcial ganado hay un único resultado de partido. La victoria válida en la final presenta la copa antes de dejar la tarjeta disponible y permite saltar la premiación. Un código de reto ordinario no representa un jefe ni una serie, por lo que no se ofrece en esos partidos.

## Datos y verificación

La clave local `sc.career.camino` acepta el formato histórico `1:N` y deriva una estrella por cada etapa ganada. Al guardar avance se escribe `2:` seguido de ocho marcas binarias en orden, primero las ganadas. Reiniciar conserva el vacío compatible `1:0`. La lectura no reescribe datos. Pérdidas, repeticiones y partidas no contabilizadas no quitan premios. Sin servidor, identificadores nuevos ni cambios a Data Not Collected.

- EditMode con RED de aserción previo a la implementación y GREEN para recorrido, perfiles y hashes, migración, marcador, textos y presentación. Mantener los criterios de las pruebas existentes.
- Mañana quedan PlayMode de flujo y geometría en ambos idiomas, salto y espera desde las dos entradas, aislamiento de revancha y salida, resultados 2–0, 2–1 y derrota, público y premio, revisión cruzada y puertas de integración. Los casos históricos que presuponen inicio inmediato del jefe o final a un parcial requieren reconciliar el recorrido con esta spec antes de la puerta. No se da por vista la pantalla en el teléfono.
