# Titan Motion 2.0: movimiento y acabado de los jugadores

Fecha: 25 dic 2026. Autor: Claude (Opus 5.6), por encargo directo de Rafael del 25 dic. Base: `fcd3b24c` (cabeza de la [PR #294](https://github.com/rafaallendes-boop/squash-clash/pull/294), 1.1.0). Resultados, evidencia y decisiones pendientes: [informe](../../reviews/2026-12-25-titan-motion.md).

## 1. Objetivo y límites

Quien conoce el squash debe reconocer en diez segundos de rally el desplazamiento, la preparación, la estocada con su transferencia de peso, el impacto y la vuelta a la T.

El dibujo **lee** el juego y nunca lo controla. No cambian las posiciones de los jugadores, el timing, la ventana de contacto, la física, la velocidad de la pelota, `RallyParams`, `DefaultPreset.json` ni los hashes de AGENTS §5. La prueba `TheMatch_IsTheSame_WithAndWithoutIt` compara pelota, cuerpos, fases y marcador paso a paso.

## 2. Diagnóstico

Medido en un rally sembrado (semilla 5, 14 s, 60 cuadros por segundo) antes de cambiar nada:

| Lo que se veía | Causa en el código |
|---|---|
| Los pies patinan: 0,33 m/s de media con la suela apoyada, con picos de más de 7 m/s | Los pies colgaban del cuerpo y oscilaban con un reloj propio. Ninguno tenía un punto fijo en el suelo |
| La estocada llega tarde | Empezaba **con** el golpe, aunque el juego conoce el contacto casi un segundo antes |
| El cuerpo golpea en bloque | Cadera y hombros giraban juntos y el peso no pasaba de un pie al otro |
| La raqueta del rival salta (63,7 m/s) | Iba de una pose a otra, sin una trayectoria que pasara por la pelota |
| No hay manos | Los dos brazos terminaban en un puño liso y la raqueta flotaba en él |
| El jugador no pesa sobre el suelo | Solo había una mancha difusa bajo los pies, igual en carrera que en estocada |

Ninguna de las 12 PR abiertas el 25 dic rehace la locomoción, la estocada ni los golpes.

## 3. Arquitectura

| | A. Mejorar lo procedural | B. Humanoide con rig, clips y Animation Rigging | **C. Híbrida, sin migrar** |
|---|---|---|---|
| Contacto exacto con la pelota | Sí, por IK | Solo con IK encima de los clips | Sí, por IK |
| Pies fijos en el suelo | No los tenía | Hay que corregir cada clip contra un recorrido que decide el juego | Sí: cada paso se planta y se planifica |
| Mi Titán | Funciona | Rehacer el vestuario: hoy cada cuerpo, peinado y prenda se genera como malla en el teléfono | Funciona sin cambios |
| Repetición y clips | Funciona | Rehacer el grabador, que guarda 15 piezas por jugador | Funciona sin cambios |
| Peso y dependencias | Nada nuevo | Un paquete nuevo, modelo, esqueleto y unas 25 animaciones que no tenemos | Nada nuevo |
| Techo visual | Bajo sin planificar | El más alto, con un animador | Alto a la distancia de esta cámara |

**Se elige C.** Se conserva la figura de 15 piezas y se le agrega una capa que planifica: sabe dónde estará el cuerpo, cuándo llega la pelota y qué pie va adónde. B gana solo si se contrata animación o la cámara se acerca mucho. El paso a B queda más barato que antes, porque esta capa ya entrega las señales que un rig necesitaría.

## 4. Cómo funciona

Todo vive en `Runtime/Visual/Motion/`. `CharacterView` lo alimenta con copias y dibuja la pose que devuelve.

- **`RootPath`: dónde estará el cuerpo.** Avanza una copia de `PlayerBody` con el código del propio juego. El pronóstico es exacto hasta la siguiente orden. Entre dos puntos avanza una copia de la caminata (`Stroll`), con su partida, su rodeo y su frenada.
- **`Footwork`: los pies.** Un pie está plantado y no se mueve, o va hacia su próximo apoyo. Da un paso por tres motivos: el cuerpo corre, el cuerpo se detiene o viene un golpe. En el golpe, los dos últimos pasos se cuentan hacia atrás desde el contacto, y el último cae 60 ms antes. Después del golpe, si el cuerpo ya corre, el pie de atrás se va con él.
- **`StrokeCue` y `StrokeTiming`: el golpe.** El contacto que el juego ya planificó, convertido en curvas puras del tiempo que falta: giro de hombros, carga atrás, paso, cadera, hombros, contacto, terminación y empuje de vuelta. La pose en el contacto es la misma a 30, 60 o 120 cuadros por segundo.
- **`AthleteMotion`: el cuerpo.** La cadera viaja sobre los pies, el tronco gira aparte y las piernas unen ambos. También dibuja el split-step, la respiración, el cansancio y las rodillas al terminar un punto. Las transiciones pasan por resortes críticamente amortiguados, resueltos de forma exacta. Si la pelota pasó de largo y el dedo todavía no suelta, el cuerpo va detrás de ella. En las estocadas más largas la cadera no se hunde: el pie de atrás despega unos centímetros y la acompaña hasta que se detiene.
- **`RacketPath`: la raqueta del rival.** Baja detrás de la pelota, la cruza y termina al otro lado. El cuadro del golpe la muestra sobre la pelota. Para ir de un lado al otro, siempre pasa por delante del cuerpo.
- **La raqueta en la mano, para los dos.** Gira a la velocidad de una muñeca, y las cuerdas y el mango rodean la cabeza y el tronco. Si no hay por dónde, la mano roza la camiseta unos cuadros en vez de dar vuelta la raqueta de golpe.
- **Paralelo o cruzado.** Se distinguen solo después del contacto, por la dirección real de la pelota. En el paralelo el cuerpo queda de lado y la raqueta termina al frente. En el cruzado el pecho se abre y la raqueta sigue la vuelta. Antes del golpe la pose es la misma, para no avisarle al rival.
- **La mirada.** El jugador que espera en la T sigue la pelota por encima del hombro: el pecho se abre hasta 48° y la cabeza hace el resto. No cambia de hombro hasta que la pelota pasó de largo el centro de la espalda.
- **`Stroll`: entre un punto y el siguiente.** El juego deja los cuerpos en la T y pone a cada uno en su lugar en el instante del saque. El dibujo camina hasta ahí desde donde terminó el punto, rodea al otro jugador, frena y llega a tiempo. El que perdió va doblado, con la raqueta colgando; el que ganó, erguido. Si no alcanza a llegar, aparece en su lugar, como siempre.
- **El saque.** El que saca se para al lado de la pelota y la golpea con la raqueta en el cuadro en que el juego la lanza. El rival acompaña con la mano libre los botes que ya existían. Si el jugador saca con el dedo antes de tiempo, la pelota sale al instante y la raqueta la cruza tres cuadros después. El que recibe hace el split-step con el saque.

La cadera dibujada se aparta del punto que da el juego como lo haría un cuerpo que se inclina, y entre puntos la figura entera camina por su cuenta. El punto del juego no se mueve en ningún caso, y el dibujo vuelve a él antes del siguiente golpe.

### La raqueta del jugador y la regla E1

E1 (PO, 16 nov) manda que la raqueta del jugador siga a `SwingView`: espera junto al hombro y llega a la pelota 60 ms después del golpe. Eso **no cambia**.

`AthleteMotion.RacketMeetsTheBall`, **apagado por defecto**, es una propuesta: la raqueta espera justo detrás de la pelota y la cruza en el cuadro del golpe. Si el dedo no suelta, la raqueta se retira sin golpear. `SwingView`, el timing y el partido son idénticos con ella y sin ella.

## 5. Dirección artística

**Estilizado y atlético, no realista.** La figura mide unos 200 px en el teléfono, así que manda la silueta.

- **Silueta primero.** Las poses se eligen por cómo se leen desde la cámara del juego: de lado al preparar, piernas abiertas en la estocada, brazo libre fuera del tronco.
- **El peso se ve en rodillas y cadera.** Ninguna pierna llega a estirarse del todo.
- **Manos.** Cuatro dedos y pulgar cerrados sobre el mango, unidos a la raqueta para que nunca se suelte. La otra mano, abierta, acompaña al codo.
- **Silueta en el suelo.** El cuerpo proyecta su propia forma, con el color y la dirección de las luces de cada cancha. Cae hacia la cámara, donde se ve cada paso. Oscurece una sola vez aunque se crucen dos jugadores, y las líneas y la sombra de la pelota se siguen leyendo encima.
- **Color y luz.** Se conservan los del pase pro de la Show Court (21 dic): ya daban contraste y una luz de contorno por cancha.

**Evaluado y descartado:** sombras en tiempo real (más costo y bordes dentados a este tamaño), mapas de normales y texturas (no se distinguen a 200 px) y más polígonos en cuerpo o cara (el presupuesto de 5450 triángulos se fue en las manos, que sí se ven). **Evaluado y pendiente de decisión:** suavizado MSAA 4x, que limpia bordes de raqueta y líneas.

## 6. Interruptores

Son de desarrollo, no ajustes del jugador. Sirven para comparar y para apagar algo si falla:

| Interruptor | Por defecto | Apagado |
|---|---|---|
| `AthleteMotion.Enabled` | Encendido | Movimiento anterior |
| `AthleteModel.Hands` | Encendido | Puños anteriores |
| `AthleteLight.Silhouettes` | Encendido | Solo la mancha difusa |
| `AthleteMotion.RacketMeetsTheBall` | **Apagado** | Regla E1 |

## 7. Criterios

Cada uno tiene su prueba en `ZTitanMotionTests`, `FootworkTests`, `ZAthleteHandTests` o `ZAthleteSilhouetteTests`:

1. Un pie apoyado se mueve como máximo 4 mm entre cuadros.
2. Un cuarto de segundo antes del golpe, los hombros ya giraron 45° o más. En el golpe hay un paso de al menos 45 cm, el pie delantero está en el suelo y su rodilla se flexiona 45° o más. El rival arma el drive de derecha con el codo a 115° o menos y la mano sobre la altura del cuello.
3. El split-step despega antes del golpe contrario y aterriza con él. Las rodillas ceden primero: la cadera baja 3 cm o más y sube 6 cm o más. No se gasta en una volea que el jugador deja pasar.
4. La raqueta del rival está a 12 cm o menos de la pelota en el cuadro del golpe, y la mano no se separa del mango más de 3 cm.
5. En pausa no se mueve nada, en ningún cuadro del partido. El partido es el mismo con el movimiento nuevo y con el anterior.
6. Cada jugador tiene 5450 triángulos o menos y no asigna memoria por cuadro.
7. Las siluetas se dibujan juntas, después de los cuerpos.
8. Entre puntos nadie salta de lugar: la cadera va a menos de 8 m/s entre cuadros y un pie apoyado se mueve menos de 6 mm. Los dos llegan a tiempo y no pasan a menos de 40 cm uno del otro (3 de 3.000 caminatas al azar como máximo). El que espera el saque tiene la raqueta por debajo de 1,3 m.
9. En el cuadro del saque la raqueta está a menos de 10 cm de la pelota, va hacia la pared frontal a más de 4 m/s y la mano está en el mango. Con el dedo, la raqueta pasa por el lugar de la pelota en menos de 5 cuadros.
10. La mano libre del rival va con la parte alta de cada bote, a menos de 17 cm.
11. La cadera, el tronco y los pies en el golpe son los mismos a 30, 60 y 120 cuadros por segundo, con una diferencia máxima de 1,5 cm, 2° y 2 cm a 60 (cuatro veces eso a 30).
12. El tronco se inclina como máximo 47°, y 29° hacia la cámara. La cadera no baja de 47 cm, o de 41 cm en una estocada junto al frontis.
13. La raqueta pasa a 16 cm o más de la cabeza. Ni la mano ni la raqueta del rival entran en el tronco. La mano del jugador tampoco, salvo donde la regla E1 la obliga (criterio 18).
14. En la T, con la pelota detrás, la cara queda a menos de 40° de ella, o el cuello está girado casi al máximo si la pelota pasa justo por la espalda.
15. Después del contacto, un cruzado abre el pecho más de 18° y lleva la raqueta más de 18 cm más allá que un paralelo. Antes del contacto nada lo delata, y la raqueta termina siempre por delante del cuerpo.
16. La repetición encuadra a cada jugador donde está dibujado, también mientras camina a su lugar.
17. Si el dedo suelta con la pelota 30 cm o más allá del punto previsto, la cadera no pasa de 6 m/s.
18. En 24 partidos de 30 s (cada línea contra cada nivel, con las dos manos y un dedo con error de 0 a 90 ms), el rival no rompe ninguno de estos límites en ningún cuadro:
    - un zapato apoyado plano se mueve 6 mm entre cuadros como máximo. El que rueda sobre la punta o el talón, 8 mm, y gira 13° como máximo;
    - la mano no se separa del mango más de 3 cm, y ni ella ni la raqueta entran en el tronco;
    - la raqueta pasa a 16 cm o más de la cabeza, y lejos del golpe no gira más de 45° de un cuadro a otro;
    - la cadera no pasa de 6 m/s, y se cumple el límite 12.

    El jugador cumple lo mismo, con cuatro excepciones que fuerza la regla E1. Juntas aparecen como máximo una vez cada 10 golpes, contando los de los dos jugadores: la mano roza la camiseta (hasta 1,5 cm) 12 cuadros, o la cruza 2. En dos cuadros como máximo, la mano queda hasta a 8 cm del mango, la raqueta pasa a 10 cm de la cabeza, o gira hasta 90°. Que su raqueta cruce el tronco no se limita: también lo decide E1.
19. Desde 0,3 s después del golpe la raqueta del rival vuelve con el cuerpo: su mano no tiembla contra la cadera (cambia de sentido de golpe una vez por segundo como máximo). La del jugador vuelve a la velocidad de un brazo, también después de fallar, y la de quien saca, después del saque: a menos de 12 m/s contra la cadera entre los 10 y los 60 cuadros que siguen.

Pasar las pruebas no basta: el movimiento se juzga en video, desde la cámara del juego.

## 8. Decisiones delegadas a Claude

Rafael dio autonomía para elegir arquitectura y dividir el trabajo. Son **DELEGADAS a Claude**, no un sí literal de Rafael:

- La opción C, los cuatro interruptores, dibujar siluetas también en Cobre, y repartir el trabajo en PR apiladas sobre la 1.1.0.
- **Dibujar la caminata y el saque entre puntos.** La spec del ritual de saque (24 nov) pedía la figura del rival «quieta en su cuadro de saque, mirando a la pared frontal» y dejaba el brazo fuera de alcance. Ahora llega caminando, bota la pelota quieto y de frente, y se pone de lado en el último medio segundo para golpear. Los tiempos, la pelota del ritual y los cuerpos del juego no cambian.
- Un jefe se queda en la T mientras el jugador elige el saque, porque ahí hace su gesto.
- **Las excepciones del jugador en los criterios 13 y 18.** E1 deja la raqueta en espera al otro lado de un cuerpo que ya giró los hombros. Después la lleva a la pelota y de vuelta en línea recta y en pocos cuadros. Preferí que la mano roce la camiseta un instante, o se atrase del mango, a quitar el giro de hombros, tirar del cuerpo o romper E1. Con la propuesta de `RacketMeetsTheBall` encendida casi no hacen falta.
