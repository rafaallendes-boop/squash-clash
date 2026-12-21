# Animaciones de movilidad de los jugadores (SP-94)

Fecha: 21 dic 2026. Autor: Claude (`claude-opus-5-5`), encargo SP-94 de SC-Lead, aprobado por Rafael el 20 dic 2026 a las 18:42 hora de Chile.

## 1. Objetivo

Que el desplazamiento de los dos jugadores dibujados se lea como squash real desde la cámara de juego, con cuatro estados nuevos o reforzados:

1. **Split-step** cuando golpea el rival.
2. **Preparación temprana** mientras corre a la bola.
3. **Estocada** en las bolas cortas, cerca del frontis.
4. **Recuperación fluida** hacia la T.

Todo ocurre en la capa de dibujo (`CharacterView`). La simulación no se entera de nada.

## 2. Punto de partida (auditoría)

- `Runtime/Visual/CharacterView.cs` dibuja a cada jugador con piezas rígidas y una IK de dos huesos por pierna y brazo. Solo lee estado: la posición que coloca `PlaceholderPlayers.Place`, `PlayerBody` (velocidad, fase, objetivo), `RallyDirector` (fase, plan del rival), `SwingView` (trayectoria de la raqueta humana), `GesturePreview` y `StrokeFx`.
- Ya existían un split-step mínimo (sube 5,5 cm durante 0,24 s, sin aterrizaje), una preparación que empieza solo al llegar (fase `Set` o a menos de 1,1 m del objetivo) y un pequeño empuje del cuerpo al golpear (`lunge`, hasta 8 cm de bajada).
- **Restricción vigente:** en Idle e Intention, la cabeza de la raqueta humana dibujada sigue a `SwingView`. El PO lo autorizó el 16 nov 2026 ([informe E1](../../reviews/2026-11-16-e1-forehand-backhand.md)), porque aceptar y entregar pueden ocurrir en el mismo ciclo. Esta spec no la cambia ni toca `SwingView`. Por eso la preparación temprana del humano se ve en el cuerpo (giro de hombros, codo, brazo libre). En el revés, `SwingView` ya arma la raqueta mientras espera. El rival sí mueve la raqueta. Como el encargo pedía también armar la raqueta humana, se avisa al PO de esta diferencia (AGENTS §1: manda el registro).
- **Alcance E1, decisión registrada (21 dic 2026).** Preparación temprana del humano bajo E1: aceptado que la cabeza de la raqueta del humano siga intacta a SwingView (E1) para no interferir con la lectura directa del gesto/timing del jugador, mientras la preparación temprana se muestra en hombros, codo y brazo libre en el humano y el rival arma la raqueta atrás. Decisión DELEGADA a SC-Lead, 21 dic 2026 04:36 Chile, bajo la delegación de Rafael del 20 dic 18:47 / 21:50 Chile. No es un sí literal de Rafael (AGENTS §2).

## 3. Los cuatro estados

Las curvas viven en una clase pura, `Runtime/Visual/MobilityPose.cs`, que solo recibe números y devuelve pesos entre 0 y 1. `CharacterView` convierte esos pesos en desplazamientos de cadera, pies, tronco y brazos. Todos los pesos se suavizan con `MoveTowards` o con envolventes *smoothstep*: nunca cambian de golpe. Con `dt = 0` (pausa) no cambian.

### 3.1 Split-step

- **Disparo:** el mismo de antes. El humano lo hace cuando el rival golpea con contacto (`RallyDirector.RivalSwing`). El rival lo hace cuando se aplica el golpe del humano (`BallSimulationHost.ShotApplied`).
- **Curva:** con duración `T = 0,24 s` (`SplitStepSeconds`, sin cambios) y `u = t/T`:
  - Despegue (`u < 0,4`): la cadera sube `0,045·sin(πu/0,4)` m y los pies se descargan 2,5 cm.
  - Aterrizaje (`0,4 ≤ u ≤ 1`): la cadera baja `0,07·sin(π(u−0,4)/0,6)` m, con el punto más bajo hacia los 0,17 s.
  - Apertura: sube en `[0; 0,4T]`, se mantiene y baja en un asentamiento de 0,16 s (`SplitSettleSeconds`). Abre cada pie 10 cm hacia fuera, lleva las rodillas hacia fuera y abre el brazo libre. En el rival, sube la raqueta hacia la posición de espera (`ReadyPose`) si no está golpeando.
  - El tronco se inclina 6° hacia delante en el aterrizaje.
- **Prioridad:** al sacar no hay split-step (`WaitingToServe`, igual que antes). Durante el golpe no toca la raqueta.

### 3.2 Preparación temprana al correr

- **Condición:** fase de recepción propia (`HumanReception` el humano, `RivalReception` el rival), cuerpo en `Approaching` y sin golpe en curso. El peso sube en 0,22 s y baja en 0,30 s.
- **Lado:** en el humano, el del plan mostrado (`racketSign`, como antes). En el rival, el del punto de contacto planificado (`RivalPlan.Contact.PStar.x` respecto del cuerpo). Si no hay plan, el de la pelota.
- **Efecto en el rival:** mientras corre, la raqueta va de la posición relajada a la de armado (`BackPose`, o `BackhandPrepPose` si cruza el cuerpo), con la cuerda del armado `wind → 0,6·e`. El armado se adelanta al peso: su destino es `min(1; 1,5·e)` y se sigue con tasa 16, de modo que la raqueta ya está atrás cuando el peso llega a 0,95. Mientras prepara, la guardia del split-step (§3.4) cede.
- **Efecto en los dos:** los hombros giran de lado hacia el golpe sin dejar de correr. El ángulo sale del mismo `twist` de la preparación existente, ponderado por `e`. El giro de carrera se reduce a `travelYaw·(1 − 0,6e)`. Además se carga el cuerpo (`load`) y el brazo libre se recoge en el revés (`freeTuck`).
- **Prioridad:** cuando el jugador llega (`Set` o a menos de 1,1 m) manda la preparación existente, que es más fuerte. La raqueta humana sigue en la referencia de `SwingView` (§2).

### 3.3 Estocada en bolas cortas

- **Disparo:** el golpe con contacto. En el humano, la entrega con contacto (`PresentationDelivered`). En el rival, `RivalSwing` con contacto. Un fallo no dispara la estocada.
- **Delantera:** `f = clamp01((3,6 − z)/1,4)`, donde `z` es la distancia del jugador al frontis (z mundial de la raíz que coloca el juego). Vale 1 hasta 2,2 m del frontis y 0 desde 3,6 m. La línea corta (la T) está a 5,49 m.
- **Envolvente:** el peso nunca cambia más de 12 por segundo, así que un segundo golpe en plena estocada no la corta. Sube con *smoothstep* en 0,14 s, se mantiene hasta 0,38 s y se suelta con *smoothstep* hasta 0,72 s. La amplitud toma `f` en el primer cuadro y, mientras sube y se mantiene, la sigue con tasa 20/s. Al soltarse queda fija.
- **Pose con peso 1:**
  - El pie del lado de la raqueta avanza 0,42 m hacia el frontis y se abre 0,10 m.
  - El pie de atrás retrocede 0,22 m con el talón levantado 4 cm.
  - La cadera baja 0,20 m y avanza 0,12 m.
  - El tronco se inclina 16° más.
  - El brazo libre se abre hacia atrás para equilibrar.
- **Prioridad:** se suma al empuje existente del golpe. En el humano se aplica antes de `ReachForGrip`, así que la raqueta sigue fija en el contacto y solo se dobla el modelo. Antes, `ReachForGrip` solo actuaba en rally. Ahora actúa también si hay estocada en un ejercicio de práctica cerca del frontis (SL5, `human.z` = 1,6), para que la mano no suelte el agarre. Cuando el brazo alcanza, no cambia nada.

### 3.4 Recuperación fluida a la T

- **Condición:** cuerpo en `Recovering`. El peso `r` sube y baja en 0,25 s.
- **Efecto:** la estocada se suelta con su envolvente, sin cortes. En el rival, mientras vuelve y en el aterrizaje del split-step, la raqueta reposa en la posición de espera (alta, delante) en vez de la relajada: es la guardia en movimiento. La guardia cede ante la preparación temprana: guardia · (1 − e).
- **Arreglo:** la apertura de espera (`ready`) pasaba de 0 a 1 de golpe al llegar a `Waiting`, un salto de 5 cm en los pies. Ahora se suaviza en 0,25 s.

### 3.5 Fin del punto (arreglo 1)

Un split-step o una estocada se reproducen solo si la figura llegó a dibujarlos al menos una vez con el punto en juego. Si el resto del punto corre sin dibujar ningún cuadro (una prueba que avanza la simulación de golpe o un tirón largo) y el punto termina (`PointOver` o `MatchOver`), el disparo pendiente se descarta: no se reproduce después. Lo que ya se estaba viendo termina su propia curva, sin cortes. Origen: el PlayMode completo sobre `4be1de4b` falló en `ZPointSummaryTests` (Mini-375x812, Fondista). La demo se juega sin cuadros, el split-step del último punto arrancaba con la partida ya terminada y el aterrizaje bajaba la cadera 0,5 px dentro de la tarjeta de resultado.

## 4. Entradas de solo lectura

`PlayerBody.Phase`, `Velocity`, `Position` y `Target`; `RallyDirector.Phase`, `RivalPlan` y los eventos `RivalSwing` y `ShotApplied`; `ShotController.ShownPlan` y `PresentationDelivered`; y la posición del transform padre. Ninguna se escribe. `CharacterView` solo escribe transforms de sus propias piezas hijas: ni la raíz del jugador ni el transform `Figure`.

## 5. Invariantes

- Cero cambios en física, colisiones, solver, timing, IA, reglas, `DefaultPreset.json`, `SimulationKey`, umbrales y zonas protegidas de AGENTS §4 y §7. No cambia ningún hash de §5.
- No se tocan `SwingView`, el contrato de contacto E1 ni la ventana de contacto. La cabeza humana sigue a `SwingView` en Idle, Intention y contacto.
- Aplica al humano y al rival, con cualquiera de los cuatro perfiles y con las dos manos.
- No hay textos nuevos.
- Se conservan la sombra, la estela, el saludo con raqueta, la reacción al punto, la congelación de fin de punto y la repetición (graba las piezas tal como se dibujan).
- Legibilidad comprobada en capturas de iPhone SE (375×667) y iPhone Pro (402×874).

## 6. Fuera de alcance

Cambios en `SwingView`, la cámara, el modelo o los colores. Las animaciones del saque, el saludo y la reacción al punto. Mover la cabeza de la raqueta humana en Idle (requiere decisión del PO, §2). Restricciones de pie plantado (IK de suelo) y sonidos de pisada.

## 7. Criterios de aceptación

Pruebas EditMode (`MobilityPoseTests`, sobre la clase pura):

1. **Split-step:** cadera por encima de +3 cm en `u = 0,2`, por debajo de −5 cm cerca de `u = 0,7`, apertura de al menos 0,9 en el aterrizaje y todo en cero tras `T + 0,16 s`. A 120 Hz, ningún paso cambia la cadera en más de 1,2 cm.
2. **Preparación:** en recepción propia con `Approaching`, el peso llega a 0,95 o más en 0,25 s. En la recepción del rival se queda en 0. Al salir baja a 0 en 0,35 s, sin subir.
3. **Delantera:** `f(1,5) = 1`, `f(2,9) = 0,5 ± 0,01` y `f(5,5) = 0`.
4. **Estocada:** delante (z = 1,8), el pico es de 0,95 o más antes de 0,16 s y vuelve a 0 tras 0,75 s. Atrás (z = 6), el máximo es de 0,01 o menos. Ningún paso de 1/120 s cambia el peso en más de 0,2.
5. **Recuperación:** el peso llega a 1 en 0,3 s y baja de forma continua. Con `dt = 0` nada cambia.

Pruebas PlayMode (`ZPlayerMobilityTests`, `CharacterView` real):

6. **Split-step de los dos:** la cadera baja al menos 5 cm de la neutra y la separación de los pies crece al menos 15 cm. A los 0,45 s, la cadera vuelve a menos de 1 cm de la neutra.
7. **Estocada del rival:** delante (z = 1,8), la cadera baja al menos 15 cm y el pie del lado de la raqueta queda al menos 0,35 m por delante. Atrás (z = 6), la cadera baja menos de 8 cm.
8. **Estocada del humano:** golpe real entregado (práctica) delante: sí. Atrás: no.
9. **Recuperación sin saltos:** la secuencia estocada → carrera de vuelta → espera, a 60 fps, no tiene saltos por cuadro (en espacio de la figura): cadera ≤ 6 cm, zapatillas ≤ 12 cm y raqueta ≤ 12 cm una vez terminado el golpe. Una teletransportación movería 20 cm o más. Termina sin estocada y con la cadera a menos de 2 cm de la neutra. Como precondición, la estocada previa debe ser completa (peso ≥ 0,9 y cadera ≥ 15 cm más baja).
10. **Preparación en un rally real** (autopiloto, semilla fija): el humano y el rival llegan a `EarlyPrep ≥ 0,8` mientras corren y están a más de 1,5 m del objetivo. La raqueta del rival queda detrás del cuerpo (z local ≥ 0,15) en el lado del plan.
11. **Cero mutación:** la parte de no mutación pasa también en RED, por diseño. La prueba es RED porque exige además ver los cuatro estados. En un rally real, cada `Animate` deja idénticos la posición, la velocidad, la fase y el objetivo de los dos `PlayerBody`, la pelota (`RenderPosition`), la fase del rally y el transform raíz de cada jugador. En ese mismo rally aparecen los cuatro estados.

Arreglo 1 (EditMode y PlayMode):

12. Con el punto terminado, un split-step y una estocada que nunca se dibujaron no se reproducen (`SplitStepping` falso; apertura, cadera y estocada en 0). En un rally real cuyo punto termina sin dibujar, ningún jugador muestra split-step ni estocada en los cuadros siguientes.
13. Si ya se estaban viendo, terminan su curva sin cortes: en el primer paso tras el fin del punto siguen por encima de 0,5, ningún paso cambia la cadera más de 1,2 cm ni la estocada más de 0,2, y a los 0,85 s están en 0.

Las puertas son las de AGENTS §3: EditMode, PlayMode completo, `check-release.sh` y AutoQA `mvp`.

Captura (`ZMobilityCapture`, ensamblado de capturas, fuera de la regresión): rally real en iPhone SE (750×1334 px) e iPhone Pro (1206×2622 px), con el cuadro completo y un recorte por cada estado (split-step, preparación, estocada y recuperación). Claude revisa cada imagen: claridad de la postura, sin piezas cruzadas ni recortes, y compatibilidad con la cámara y el HUD.
