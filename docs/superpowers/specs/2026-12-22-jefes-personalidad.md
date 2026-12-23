# Jefes con personalidad en Camino a Los Ángeles

22 dic 2026 · revisión 2 · rama `claude/project-thread-u1ve65`. Autoría: Claude (`claude-opus-5-6`), que también la revisó; esa revisión **no es independiente** (AGENTS §2).

**Este es el documento único de «Jefes con personalidad»**: cómo juegan, qué avisa el juego y qué gestos hacen. El detalle del estilo de juego de los cuatro jefes sigue en [rivales con personalidad](2026-12-22-rivales-con-personalidad.md); el [traspaso](2026-12-22-rivales-con-personalidad-traspaso.md) queda como historia. La revisión 1 está en `rafaallendes-boop/feat-jefes-personalidad` (`3343d678`); esta la reemplaza y esa rama ya no se fusiona aparte.

### Qué cambió en la revisión 2 y por qué

| Cambio | Por qué |
|---|---|
| Una sola spec para juego, avisos y gestos | Dos ramas describían a los mismos jefes con tablas distintas |
| El estilo de juego va **ahora** (D1 resuelta) | Rafael pidió implementar los incrementos (§7) |
| El orden pasa a ser juego → avisos → subjefes → gestos | Un gesto sin conducta detrás es adorno. Con la conducta y el aviso, el jugador entiende qué cambió y qué hacer |
| Los gestos marcan un momento del partido, no un sorteo de «una de cada tres» | Un gesto al azar no dice nada y se vuelve ruido. Atado al cambio de modo, informa |
| Santi en racha y Lucho en su bola de game llevan aviso y no gesto | El que gana el punto saca: esos dos modos nacen justo cuando saca el rival, y ahí los gestos de espera no van |
| Nate espera más atrás cuando te lee, en vez de responder corto | Respondiendo corto quedaba adelante y el globo siguiente lo pasaba: jugar siempre largo ganaba **más** contra él |

**Pedido de Rafael** (22 dic, 07:49, chat de SC-Lead): «Vamos al 93% de uso semanal. Enfoque en cerrar la build grande. En paralelo en otra rama lance a los jefes con personalidad como otra mejora». Queda fuera de la build grande mientras no tenga las puertas en verde y la aprobación de Rafael sobre el head exacto.

Desarrolla «IA con personalidad (gestos, celebraciones)», de la [spec general §11.5](2026-10-19-squash-clash-design.md). Los rivales son los de [Camino §2](2026-12-21-camino-los-angeles-expansion.md). Los gestos de §3 son propuestas de Claude, no un sí de Rafael.

## 1. Qué cambia

Cambian los ocho rivales de subjefe y jefe, y solo en su etapa del Camino. Cada uno tendrá, en este orden de entrega:

- **Un estilo de juego reconocible**, con una debilidad que coincide con el consejo ya aprobado de su etapa (§4).
- **Avisos breves** cuando el jefe cambia de plan y cuando le pegas donde le duele, y una línea final que dice cómo le ganaste (§4.3).
- **Un gesto propio** mientras espera tu saque.
- **Una celebración propia**, corta cuando te gana un punto y más larga cuando te gana el partido.

El problema es mayor con los cuatro jefes: todos son «Completo», así que en la cancha comparten la figura 3D y la forma de elegir golpes. Hoy los distinguen el retrato, la frase, el consejo y el nivel.

No cambian los otros ocho rivales, el Partido clásico, los retos, el Desafío diario ni las prácticas. Tampoco las frases, los consejos y los retratos.

## 2. Lo que ya existe en otras ramas

| Rama | Qué tiene | Cómo se relaciona |
|---|---|---|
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
3. **Gesto de espera.** Va en la pausa de 3 s antes de tu saque, entre 1,1 s y 2,3 s, y solo si el rival ya está quieto. Sale en dos momentos: la **primera pausa de tu saque de cada juego** (su presentación) y la pausa en que **entra a un modo nuevo**, si sacas tú (Cote al todo o nada, Nate leyéndote, Lucho al cambiar de plan). Entre dos gestos pasan al menos dos pausas de tu saque. Si sacas antes, se corta en ese cuadro. No va en la pausa del saque del rival, que ya tiene su pique de pelota: por eso la racha de Santi y la bola de game de Lucho solo llevan aviso (§4.3).
4. **Celebración de punto.** Conserva la ventana de hoy: 0,8 s como máximo y neutra antes del saque. Cambia la forma, no el tamaño: ningún giro supera el mayor de la celebración común vigente.
5. **Celebración de partido.** Dura los 2,0 s de la celebración común, después del saludo. No demora la tarjeta ni sus botones.
6. **Cuando el rival pierde** el punto o el partido, usa el gesto común.

**Santi Tongoy, implementado el 23 dic** ([informe](../../reviews/2026-12-23-gestos-santi.md)). Decisiones **DELEGADA a Claude**:

- **Pose en la intro «VS»**, que la tabla no tenía: apunta la raqueta al piso, da dos toques y deja la otra mano en la cadera. Es su mismo gesto de espera, visto de cerca.
- **Regla 3:** Santi suele llegar a la T cerca de 1 s después del punto. El gesto lo espera hasta 1,35 s, dentro de la misma ventana de 1,1 a 2,3 s. Si no llega a tiempo, lo hace en la siguiente pausa de tu saque de ese juego.
- **Regla 4, excepción solo para este gesto** (la raqueta vertical de Santi al ganar un punto; se confirma en el iPhone). La regla general no cambia y sigue valiendo para los demás. «Raqueta vertical en alto» y «ningún giro supera el mayor de la celebración común» no caben juntas: en reposo la raqueta apunta atrás y abajo, dejarla vertical pide 97° como mínimo y el mayor giro común es de 87,5°. El tronco y la cabeza se mueven igual que en la común y los brazos superiores quedan bajo su tope; solo el antebrazo y la raqueta lo pasan.

## 4. Estilo de juego y avisos

Un estilo es un conjunto de pesos que decide qué golpe elige el rival. Una personalidad los cambia según el partido. No toca `AimSigma`, `PowerSigma`, los factores de jefe ni `RallyParams`, pero **sí puede cambiar cuánto cuesta ganarle**. Por eso se mide (§4.4). Los valores son **DELEGADA a Claude**, no un sí de Rafael.

### 4.1 Jefes (incremento 1)

| Rival | Conducta | Modo | Debilidad (= consejo aprobado) |
|---|---|---|---|
| Santi Tongoy | Espera sobre la T y busca la volea | **En racha**, con 2 puntos seguidos | Alto y largo, para sacarlo de la T |
| Cote Errázuriz | Ataca desde delante de la T; desde el fondo juega como «Completo» | **Al todo o nada**, 2 o más abajo | Tenerlo al fondo |
| Nate Holloway | «Completo» normal si varías | **Leyéndote**: te espera más atrás, no se apura y responde largo | Variar alto, bajo y largo |
| Lucho Paredes | Busca los rincones y ataca más cuanto más adelante pega | Un plan por juego: **Paciente**, **Al ataque**, **Decisivo**; **Seguro** en su bola de game | Alto y largo |

### 4.2 Subjefes (incremento 3)

Una sola costumbre cada uno y **sin modos**: el subjefe enseña a leer a un rival y el jefe suma el cambio de plan. Parten de los pesos de su estilo actual.

| Etapa | Rival | Costumbre | Debilidad (= consejo aprobado) |
|---|---|---|---|
| 3 | Pancho Sanhueza (Fondista) | Te mueve: busca más el lado contrario al tuyo | Se queda atrás: juega corto |
| 7 | Tomi Peralta (Definidor) | Ataca también desde media pista | No dejarle la pelota a media pista |
| 11 | Marcus Reed (Definidor) | Volea casi todo lo que alcanza | Globos altos que lo pasen |
| 15 | Leo Cruz (Fondista) | Espera más atrás y alarga el punto | Una dejada que lo saque del fondo |

Los subjefes no llevan avisos ni línea en la tarjeta: el texto de los jefes («Al fondo») contradiría sus consejos.

**Criterios**, fijados antes de elegir los valores: Pancho elige el lado contrario al menos 10 puntos porcentuales (pp) más que su estilo. Tomi ataca desde media pista al menos 10 pp más, y desde la esquina del fondo como mucho 5 pp más. Marcus volea lo que alcanza al menos 15 pp más. Leo espera entre 0,2 y 0,6 m más atrás y juega largo al menos 5 pp más.

### 4.3 Avisos y tarjeta final (incremento 2)

Solo en los cuatro jefes. Una línea breve, sin botones, en la pausa entre puntos. Desaparece al empezar el punto.

| Momento | Español | Inglés |
|---|---|---|
| Santi entra en racha | «Santi va en racha y se adueña de la T» | “Santi is on a run and owns the T” |
| Le cortas la racha | «Le cortaste la racha a Santi» | “You broke Santi’s run” |
| Cote va 2 abajo | «Cote va al todo o nada» | “Cote is going for broke” |
| Nate te lee | «Nate te está leyendo: varía» | “Nate is reading you: mix it up” |
| Nate deja de leerte | «Nate ya no te lee» | “Nate can’t read you anymore” |
| Lucho, juego 2 | «Lucho cambia de plan: sale al ataque» | “Lucho switches plans: he’s on the attack” |
| Lucho, juego 3 | «Lucho se juega todo en este juego» | “Lucho puts it all on this game” |
| Lucho en su bola de game | «Bola de juego: Lucho no arriesga» | “Game ball: Lucho plays it safe” |
| Debilidad: Santi, Cote, Lucho | «¡Ahí le duele! Al fondo» | “That’s the weak spot! Deep” |
| Debilidad: Nate | «¡Ahí le duele! No supo leerte» | “That’s the weak spot! He couldn’t read you” |

Reglas:

1. El aviso de modo dice **el modo con que se va a jugar el punto siguiente**, no el que ya pasó. Si no coincide con el que se juega, es un defecto.
2. Un aviso por pausa. El cambio de modo gana al de debilidad, y el aviso de energía gana a los dos.
3. El de debilidad sale cuando ganas el punto con una pelota al fondo (la misma clasificación «largo» de la tarjeta final). Con Nate, cuando ganas el punto con un golpe ganador y él no te estaba leyendo. Como máximo dos por partido, para que no canse.
4. No tapa el marcador, la guía de saque ni la tarjeta del punto, en ningún tamaño de iPhone.
5. No aparece en autopiloto, en otras etapas ni en otros modos.

En la tarjeta final, una sola línea:

- Si ganas con 3 puntos o más en su debilidad: «Le ganaste al fondo: N puntos» / “You beat him deep: N points”. Con Nate: «No pudo leerte: N puntos» / “He couldn’t read you: N points”. Con menos de 3, no hay línea.
- Si pierdes: «Para la revancha:» y el consejo ya aprobado de la etapa / “For the rematch:”.

### 4.4 Medición

Bots contra cada rival, con y sin personalidad, con semillas fijas. Banda fijada antes de medir: los puntos del novato se mueven **como mucho ±8 puntos porcentuales**. Fuera de la banda se registra y se calibra la personalidad, nunca los factores de jefe. El detalle está en [rivales con personalidad §5](2026-12-22-rivales-con-personalidad.md).

## 5. Diseño técnico y lotes

- `Core/Rally/BossGestures.cs`: tabla pura por número de etapa, con los gestos y sus curvas de tiempo. Para las demás etapas devuelve nulo.
- `Runtime/Visual/BossGesturePose.cs`: posa al rival después de `CharacterView`. Vive fuera de la figura, porque la repetición clona la figura y no admite componentes nuevos. Tiene un interruptor estático: apagado, todo se ve como hoy.

| Entrega | Contenido | Espera a |
|---|---|---|
| Incremento 1 | Estilo de juego de los cuatro jefes | Nada |
| Incremento 2 | Avisos y tarjeta final | Incremento 1 |
| Incremento 3 | Costumbre de los subjefes y curva del Camino | Incremento 1 |
| Gestos A | Gesto de espera | Santi: hecho el 23 dic. Los otros siete: pendientes |
| Gestos B | Celebración de punto | Santi: hecho el 23 dic. Los otros siete: pendientes |
| Gestos C | Celebración de partido | Santi: hecho el 23 dic. Los otros siete: pendientes |

Los avisos leen `RallyDirector.PersonaId` y `PersonaMode`. Al terminar el modo, ambos vuelven a su valor neutro, para que nada quede de un partido anterior.

Cada entrega va en su propia PR borrador y con TDD: RED por aserción, guardado antes de implementar. No se tocan `RallyParams`, `DefaultPreset.json`, los hashes de AGENTS §5, el timing, la física ni los tests existentes. Si un test existente choca, la entrega se detiene y se consulta.

## 6. Qué se prueba

### Sin iPhone

**EditMode**

1. Solo las etapas 3, 4, 7, 8, 11, 12, 15 y 16 tienen gestos, y los ocho juegos de gestos son distintos entre sí.
2. Las curvas empiezan y terminan en cero y respetan los tiempos y topes de §3.
3. `RallyParams.Hash` sigue en `188e3c238238`, y `CareerStage.Difficulty` da los valores de hoy en las 16 etapas.

**PlayMode**

4. El gesto sale solo en la pausa de tu saque, con el rival quieto, en los momentos de §3 y con dos pausas entre uno y otro. Se corta al sacar, al pausar y al salir.
5. Con gestos y sin ellos, el mismo partido da los mismos golpes, posiciones, marcador y duración de pausas. La prueba fija el instante del saque, porque ya se conoce una diferencia de ≈1,4e-11 ms que depende de él (AGENTS §3).
6. La mano no suelta la raqueta, ninguna pieza baja del piso y los pies no se mueven.
7. La repetición no contiene el gesto de espera: graba hasta 1,0 s después del punto y el gesto empieza a 1,1 s.
8. En las demás etapas y modos, la figura queda igual que hoy.

**Capturas**, revisadas a ojo: los ocho rivales, con gesto y celebraciones, en 402×874 y 375×667.

**Avisos (incremento 2):** el modo anunciado es el que se juega; las reglas 1 a 5 de §4.3; los textos caben en español e inglés en todos los tamaños de `ZDeviceFixture`; y la tarjeta final conserva sus botones a la vista.

### Con iPhone

- Que cada gesto se entienda de espaldas y al tamaño real, sin explicación.
- Que no distraiga mientras eliges el saque ni canse en un partido largo.
- Que los cuatro jefes se sientan distintos.
- Que el juego siga fluido durante los gestos.
- Que el estilo se note, que seguir el consejo ayude y que la dificultad percibida no cambie.
- Que los avisos se alcancen a leer sin estorbar el saque.

## 7. Decisiones para Rafael

**D1. Estilo de juego ahora o después. RESUELTA el 22 dic: ahora.** Rafael pidió literalmente: «Implementa los incrementos en orden, con TDD y los gates existentes». Los incrementos son los del traspaso y el primero es el estilo de juego. Su pedido no fija valores ni la banda de ±8 puntos: ambos siguen siendo **DELEGADA a Claude**.

**D2. ¿El permiso de Santi Tongoy cubre gestos y celebraciones propias?** **Respondida el 22 dic:** Rafael dijo «Tengo el si de Santi» ([registro](../../reviews/2026-11-18-po-approvals.md)). Hasta entonces bloqueaba solo los gestos de Santi; su estilo de juego y sus avisos hablan solo de táctica. Es una persona real. La spec del Camino registra un permiso, y la de `u1ve65` lo describe como permiso para el nombre.

- **A. Preguntarle antes, mostrándole los tres gestos (recomendada).** Mientras tanto usa los gestos comunes.
- B. El permiso ya los cubre. Rafael lo confirma y quedan los de §3.
- C. Santi se queda con los gestos comunes.

## 8. Fuera de alcance

Más estadísticas o dificultad para los jefes, `AimSigma`, `PowerSigma`, los factores de jefe y subjefe, figuras o ropa nuevas, voces, frases nuevas, la intro «VS» y `scripts/`.
