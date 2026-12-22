# Jefes con personalidad en Camino a Los Ángeles

22 dic 2026 · base `bea9ff95` · rama `rafaallendes-boop/feat-jefes-personalidad`. Autoría de la spec: Claude (`claude-opus-5-6`). **Solo spec: no hay código.** La implementación espera las decisiones de §7.

**Pedido de Rafael** (22 dic, 07:49, chat de SC-Lead): «Vamos al 93% de uso semanal. Enfoque en cerrar la build grande. En paralelo en otra rama lance a los jefes con personalidad como otra mejora». Queda fuera de la build grande mientras no tenga las puertas en verde y la aprobación de Rafael sobre el head exacto.

Desarrolla «IA con personalidad (gestos, celebraciones)», de la [spec general §11.5](2026-10-19-squash-clash-design.md). Los rivales son los de [Camino §2](2026-12-21-camino-los-angeles-expansion.md). Los gestos de §3 son propuestas de Claude, no un sí de Rafael.

## 1. Qué cambia

Cambian los ocho rivales de subjefe y jefe, y solo en su etapa del Camino. Cada uno tendrá:

- **Un gesto propio** mientras espera tu saque.
- **Una celebración propia**, corta cuando te gana un punto y más larga cuando te gana el partido.
- **Un estilo de juego reconocible.** Es la parte que depende de Rafael (§4 y D1).

El problema es mayor con los cuatro jefes: todos son «Completo», así que en la cancha comparten la figura 3D y la forma de elegir golpes. Hoy los distinguen el retrato, la frase, el consejo y el nivel.

No cambian los otros ocho rivales, el Partido clásico, los retos, el Desafío diario ni las prácticas. Tampoco las frases, los consejos y los retratos.

## 2. Lo que ya existe en otras ramas

| Rama | Qué tiene | Cómo se relaciona |
|---|---|---|
| `origin/claude/project-thread-u1ve65` (`e81d4c4e`, 22 dic, sin PR) | Spec `2026-12-22-rivales-con-personalidad` y código del **estilo de juego** de los cuatro jefes. Su spec dice que se escribió sin Unity y deja las corridas para el Mac | Es la candidata para §4. Esta spec no la repite ni la modifica |
| `feat-intro-vs-psa` (local) | Celebración de fin de partido, igual para todos (`MatchCelebrationPose`) | La celebración de partido de §3 se apoya en ella y espera su fusión |
| `feat-pase-pro-3d-show-court` (local, sin permiso de fusión) | Amplía `PointReactionPose` | La celebración de punto de §3 toca ese archivo y espera a que se decida si Pase Pro entra |

**Regla que cambia.** El 1 dic, SC-Lead fijó el mismo gesto de punto para todos los estilos y niveles. La intro «VS» y Pase Pro 3D siguen esa línea. Aquí se hace una excepción solo para estos ocho rivales, porque el pedido de jefes con personalidad la necesita. Para el resto, la regla sigue.

## 3. Gestos y celebraciones

La cámara está detrás de los jugadores, así que casi siempre se les ve la espalda. Por eso los gestos usan los brazos abiertos o en alto, la raqueta y el tronco. Las caras y los brazos cruzados no se leerían.

| Etapa | Rival y frase actual | Gesto mientras espera tu saque | Cuando te gana un punto | Cuando te gana el partido |
|---|---|---|---|---|
| 3 · subjefe | **Pancho Sanhueza** «Si me das la T, te hago correr.» | Hace un molinete con la raqueta al costado | Puño corto a un lado, a la altura de la cadera | Raqueta en alto, saludo amplio de lado a lado |
| 4 · jefe | **Santi Tongoy** «Déjame la T, chico» | Señala con la raqueta el piso que pisa: la T (**D2**) | Raqueta vertical en alto (**D2**) | Levanta la raqueta con las dos manos (**D2**) |
| 7 · subjefe | **Tomi Peralta** «A la primera, ataco.» | Abre la raqueta al costado y la sacude dos veces | Gancho rápido con el brazo libre | Apunta la raqueta al frontis y la sube de golpe |
| 8 · jefe | **Cote Errázuriz** «Ese globo se queda corto.» | Sigue con la cabeza y la raqueta un globo imaginario | Apunta la raqueta hacia arriba, donde iría el globo | Raqueta al cielo y brazo libre abierto |
| 11 · subjefe | **Marcus Reed** «En el muelle mando yo.» | Abre los dos brazos, dueño del lugar | Brazos abiertos a media altura | Brazos abiertos que suben despacio |
| 12 · jefe | **Nate Holloway** «Antes de Los Ángeles, estoy yo.» | Raqueta al hombro, sin apuro | Casi nada: asiente una vez | Raqueta al hombro y una mano en alto |
| 15 · subjefe | **Leo Cruz** «Llego a todas.» | Suelta los brazos, listo para correr | Dos puños seguidos | Los dos brazos en alto, dos veces |
| 16 · jefe | **Lucho Paredes** «Esta noche, cada rincón es mío.» | Señala con la raqueta un rincón y luego el otro | Raqueta en alto, quieta, sin puño | Raqueta sobre la cabeza con las dos manos, de cara a la galería |

**Reglas comunes:**

1. **Solo es dibujo.** No cambian la posición del cuerpo, las decisiones, el reloj, las pausas ni lo que el rival sabe.
2. **Sin burlas ni bailes.** Nadie apunta al jugador ni se ríe de él. No hay sonido, texto ni confeti nuevos, y los pies no se mueven.
3. **Gesto de espera.** Va en la pausa de 3 s antes de tu saque, entre 1,1 s y 2,3 s, y solo si el rival ya está quieto. Sale como máximo en una de cada tres de esas pausas. Si sacas antes, se corta en ese cuadro. No va en la pausa del saque del rival, que ya tiene su pique de pelota.
4. **Celebración de punto.** Conserva la ventana de hoy: 0,8 s como máximo y neutra antes del saque. Cambia la forma, no el tamaño: ningún giro supera el mayor de la celebración común vigente.
5. **Celebración de partido.** Dura los 2,0 s de la celebración común, después del saludo. No demora la tarjeta ni sus botones.
6. **Cuando el rival pierde** el punto o el partido, usa el gesto común.

## 4. Estilo de juego

Hoy un estilo es un conjunto de pesos que decide qué golpe elige el rival. Cambiarlos no toca `AimSigma`, `PowerSigma` ni los factores de jefe, pero **sí puede cambiar cuánto cuesta ganarle**. Rafael dejó la dificultad de los jefes para más adelante (21 dic, 19:05), así que esta spec no fija ningún peso y lo consulta en D1.

| Rival | Hoy | Tendencia propuesta | Origen |
|---|---|---|---|
| Santi Tongoy | Completo | Espera sobre la T y busca la volea | Rama `u1ve65` |
| Cote Errázuriz | Completo | Ataca desde delante de la T; desde el fondo juega largo | Rama `u1ve65` |
| Nate Holloway | Completo | Si siempre juegas al fondo, responde corto | Rama `u1ve65` |
| Lucho Paredes | Completo | Busca los rincones y cambia de plan en cada juego de la final | Rama `u1ve65` |
| Pancho Sanhueza | Fondista | Pelotas largas que te sacan de la T | Esta spec |
| Tomi Peralta | Definidor | Ataca la primera pelota que queda a media pista | Esta spec |
| Marcus Reed | Definidor | Volea en cuanto puede | Esta spec |
| Leo Cruz | Fondista | Alarga el punto con globos profundos | Esta spec |

Cada tendencia debe calzar con el consejo ya aprobado de la etapa, para que seguirlo sirva para ganar.

La rama `u1ve65` se puso una banda de ±8 puntos porcentuales en los puntos que gana un novato. Es una banda **delegada a Claude**, no aprobada por Rafael, y no hay resultados publicados en la rama.

## 5. Diseño técnico y lotes

- `Core/Rally/BossGestures.cs`: tabla pura por número de etapa, con los gestos y sus curvas de tiempo. Para las demás etapas devuelve nulo.
- `Runtime/Visual/BossGesturePose.cs`: posa al rival después de `CharacterView`. Vive fuera de la figura, porque la repetición clona la figura y no admite componentes nuevos. Tiene un interruptor estático: apagado, todo se ve como hoy.

| Lote | Contenido | Espera a |
|---|---|---|
| 1 | Gesto de espera | D2, solo para Santi |
| 2 | Celebración de punto | Que se decida si Pase Pro 3D entra |
| 3 | Celebración de partido | Que se fusione la intro «VS» |
| 4 | Estilo de juego | D1 |

Cada lote va con TDD: RED por aserción, guardado antes de implementar. No se tocan `RallyParams`, `DefaultPreset.json`, los hashes de AGENTS §5, el timing, la física ni los tests existentes. Si un test existente choca, el lote se detiene y se consulta.

## 6. Qué se prueba

### Sin iPhone

**EditMode**

1. Solo las etapas 3, 4, 7, 8, 11, 12, 15 y 16 tienen gestos, y los ocho juegos de gestos son distintos entre sí.
2. Las curvas empiezan y terminan en cero y respetan los tiempos y topes de §3.
3. `RallyParams.Hash` sigue en `188e3c238238`, y `CareerStage.Difficulty` da los valores de hoy en las 16 etapas.

**PlayMode**

4. El gesto sale solo en la pausa de tu saque, con el rival quieto, como máximo en una de cada tres. Se corta al sacar, al pausar y al salir.
5. Con gestos y sin ellos, el mismo partido da los mismos golpes, posiciones, marcador y duración de pausas. La prueba fija el instante del saque, porque ya se conoce una diferencia de ≈1,4e-11 ms que depende de él (AGENTS §3).
6. La mano no suelta la raqueta, ninguna pieza baja del piso y los pies no se mueven.
7. La repetición no contiene el gesto de espera: graba hasta 1,0 s después del punto y el gesto empieza a 1,1 s.
8. En las demás etapas y modos, la figura queda igual que hoy.

**Capturas**, revisadas a ojo: los ocho rivales, con gesto y celebraciones, en 402×874 y 375×667.

**Solo si D1 autoriza el lote 4:** bots contra cada rival, con y sin su tendencia, con la banda que fije Rafael antes de medir.

### Con iPhone

- Que cada gesto se entienda de espaldas y al tamaño real, sin explicación.
- Que no distraiga mientras eliges el saque ni canse en un partido largo.
- Que los cuatro jefes se sientan distintos.
- Que el juego siga fluido durante los gestos.
- Con el lote 4: que el estilo se note y que la dificultad percibida no cambie.

## 7. Decisiones para Rafael

**D1. ¿Los jefes pueden elegir golpes distintos ahora, aunque eso mueva algo su dificultad?** Bloquea el lote 4.

- **A. Ahora solo gestos y celebraciones (recomendada).** El estilo de juego entra junto con «más estadísticas», y la dificultad se mide y ajusta una sola vez. El costo es que, por ahora, los cuatro jefes siguen jugando parecido.
- B. También el estilo de juego ahora, partiendo de la rama `u1ve65`. Rafael fija antes cuánto puede moverse la dificultad; la rama propone ±8 puntos. Se nota más en la cancha, pero pide mediciones y calibración.

**D2. ¿El permiso de Santi Tongoy cubre gestos y celebraciones propias?** Bloquea solo los gestos de Santi. Es una persona real. La spec del Camino registra un permiso, y la de `u1ve65` lo describe como permiso para el nombre.

- **A. Preguntarle antes, mostrándole los tres gestos (recomendada).** Mientras tanto usa los gestos comunes.
- B. El permiso ya los cubre. Rafael lo confirma y quedan los de §3.
- C. Santi se queda con los gestos comunes.

**Para SC-PM, no para Rafael:** dos ramas trabajan el mismo tema. Se propone que `u1ve65` quede como dueña del estilo de juego y esta rama, de los gestos y las celebraciones.

## 8. Fuera de alcance

Más estadísticas o dificultad para los jefes, `AimSigma`, `PowerSigma`, los factores de jefe y subjefe, figuras o ropa nuevas, voces, frases nuevas, la intro «VS» y `scripts/`.
