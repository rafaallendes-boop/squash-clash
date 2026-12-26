# Titan Motion 2.0 (25–26 dic 2026)

**Autoría:** implementa Claude (Opus 5.6). AGENTS §2 pide Sonnet para el código: es una desviación. **Revisión:** un subagente Opus, en cuatro pasadas de solo lectura. No es independiente. Codex todavía no revisa: el encargo está escrito y falta lanzarlo. [Diseño, arquitectura y dirección artística](../superpowers/specs/2026-12-25-titan-motion.md).

## Qué cambia

Los dos jugadores plantan los pies, preparan el golpe antes, hacen la estocada antes del contacto y vuelven a la T empujando con la pierna delantera. Entre puntos caminan a su lugar y sacan con la raqueta. Tienen manos y proyectan su silueta en el suelo. El partido es el mismo: no cambian posiciones, timing, física, `RallyParams`, presets ni hashes.

Video: [antes y ahora](../validation/evidence/2026-12-26-titan-motion/antes-y-ahora.mp4), misma cámara y mismo partido.

## Antes y ahora

24 partidos de 30 s, los mismos con cada dibujo: 43.200 cuadros y 291 golpes. Cambian la línea, el nivel, la mano y el error del dedo (de 0 a 90 ms). Se cuenta cada vez que algo se rompe, sumando los dos jugadores. La última columna enciende la propuesta de la decisión 1.

| | Antes | Ahora | Con la propuesta |
|---|---|---|---|
| Un pie apoyado patina (más de 6 mm en un cuadro) | 826 | 0 | 0 |
| La raqueta atraviesa el tronco | 397 | 148 | 2 |
| La mano se mete en el tronco | 381 | 19 | 0 |
| La mano se suelta del mango (más de 3 cm) | 269 | 0 | 1 |
| La raqueta gira más de 45° de un cuadro a otro, lejos del golpe | 219 | 2 | 0 |
| La raqueta atraviesa la cabeza | 173 | 2 | 0 |
| La raqueta del rival salta (más de 40 m/s) | 130 | 0 | 0 |
| El cuerpo salta de un lugar a otro entre puntos | 34 | 0 | 0 |
| El tronco se acuesta o la cadera baja demasiado | 34 | 0 | 0 |
| El cuerpo da un tirón al golpear (más de 6 m/s) | 24 | 0 | 0 |
| La raqueta del jugador salta a la pelota (más de 40 m/s) | 24 | 2 | 11 |
| La raqueta del jugador salta al volver (más de 20 m/s) | 6 | 0 | 0 |

Lo que queda en la columna «Ahora» es del jugador y lo fuerza la regla E1. Los 11 saltos de la propuesta son de un dedo que suelta a destiempo. En 96 partidos distintos (1.201 golpes), el rival falla en un solo cuadro: la pelota pasa entre sus pies y el mango le roza el costado.

En el cuadro del saque, la raqueta estaba a 55–80 cm de la pelota y ahora está sobre ella. Si el jugador adelanta el saque con el dedo, la raqueta la cruza tres cuadros después.

## Pruebas

| Puerta, sobre `20b4cfe5` en el Mac | Resultado |
|---|---|
| EditMode completo | 2629 de 2629 |
| PlayMode completo | 3014 de 3014 |
| AutoQA | PASS en las tres suites (102 de 102 cada una), nivel 1 |
| check-release | OK |
| EditMode en GitHub, en las cuatro ramas | Sin fallas, salvo la de entorno que registra AGENTS §3 |
| iPhone | **Sin medir.** Falta una ventana con Rafael |

Antes de implementar se guardaron 47 tandas de pruebas fallidas (`Logs/red/` de la copia de trabajo). Hay tres excepciones. El enganche con la figura se escribió antes que sus pruebas, y se vieron fallar con `AthleteMotion.Enabled` apagado. La de la pelota pegada al cuerpo se vio fallar con el arreglo apagado. La de 30, 60 y 120 cuadros por segundo pasó a la primera.

## Lo que falló en el camino

- **Revisión.** La primera pasada pidió cambios (9 hallazgos; los hombros giraban de espaldas a la pelota). Las otras tres aprobaron con observaciones (7, 7 y 8). Después comprobó los arreglos de la cuarta y dejó tres detalles menores. Todo está corregido, salvo lo que se declara abajo. Descarté un hallazgo de la primera, el split-step gastado en una volea que nadie golpeaba, y la segunda demostró que era real.
- **Rompí la regla E1 dos veces** y la recuperé: la raqueta pasaba de 8 m/s después del golpe, y en espera se apartaba 7 mm. Lo detectaron `ZE1ContactWindowTests` y `ZCharacterFeelTests`, que no toqué.
- **La raqueta del jugador saltaba hasta 1,3 m en un cuadro**, medio segundo después de algunos golpes (3 de 142 en los 24 partidos). Era un defecto mío, y el barrido no lo veía porque solo limitaba la raqueta del rival. Ahora vuelve a la velocidad de un brazo, también después del saque, y la prueba limita las dos.
- **La prueba de la pausa decía pasar por un saque y no llegaba a ninguno.** Ahora pasa por los de ambos. Encontró que pausar justo después movía la raqueta centésimas de milímetro; está corregido.
- **La primera corrida completa de PlayMode falló en 2 de 3007** (`6aa43a5c`): el gesto de quien gana el punto salía hasta 1,6° distinto con el tronco inclinado. Lo corregí en el código y repetí la suite completa sobre la cabeza nueva.
- **Mis tres rallies de prueba escondían defectos.** El barrido de partidos encontró caderas casi en el suelo, raquetas junto a la cara y tirones al golpear. Están corregidos, y 24 partidos quedaron como prueba.
- **Cambié límites de pruebas nuevas después de verlas fallar.** La cadera puede bajar a 0,41 m (antes 0,47) solo en una estocada junto al frontis. La cara puede quedar a más de 40° de la pelota si esta viene casi por la espalda. La mano del jugador puede cruzar el tronco donde E1 la obliga. Ninguna prueba que ya existía cambió de umbral.
- **Una prueba existente cambió de preparación.** `ZAthleteLookTests` compara mallas con un hash fijo, así que ahora apaga las manos nuevas. El hash es el mismo.
- **Toqué código fuera del dibujo, sin cambiar el juego.** `PlayerBody` puede copiarse, `ReplayBuffer` guarda dónde está dibujado cada jugador, `RallyDirector` deja leer el próximo golpe del rival y el próximo saque, y `SwingView` ya no arma el revés entre puntos.

## Lo que queda imperfecto

- **La raqueta del jugador cruza su propio cuerpo** cerca de una vez por golpe suyo, hasta 21 cuadros seguidos. La regla E1 la lleva en línea recta a la pelota y de vuelta, esté donde esté el cuerpo. Antes pasaba más, y es lo primero que arregla la propuesta.
- **Su mano toca la camiseta** 71 veces en 96 partidos, casi siempre un cuadro. La más larga dura 10: espera la pelota con el brazo estirado hacia una raqueta que E1 deja al otro lado del cuerpo. En otro partido la cruza 3 cuadros, uno más que el límite de la prueba, que juega solo 24.
- **Su mano cambia de sentido de golpe** cerca de una vez por segundo mientras la raqueta vuelve, casi igual que antes (92 veces en 24 partidos; antes, 85). Con la propuesta son 14.
- **Con la propuesta**, en 4 de 135 golpes la raqueta llega uno o dos cuadros tarde, porque el dedo suelta con la pelota ya lejos.
- **Nadie lo ha visto en un iPhone.** Todo lo que se juzga aquí sale de videos y capturas del Mac.

## Rendimiento y compatibilidad

Mac M5 a 1206×2622, los mismos momentos del partido con cada dibujo:

| Por cuadro | Antes | Ahora |
|---|---|---|
| Dibujar | 0,375 ms | 0,390 ms |
| Calcular la pose de los dos jugadores | 0,008 ms | 0,032 ms |
| Llamadas de dibujo | 40 | 66 |
| Triángulos | 13.358 | 23.790 |

Las siluetas explican la diferencia al dibujar: sin ellas son 0,375 ms. El suavizado MSAA 4x sumaría 0,13 ms. No se asigna memoria por cuadro y cada jugador cabe en 5450 triángulos. Las partes nuevas se apagan por separado en el panel DEV, y apagadas vuelve el dibujo anterior. En el iPhone falta medir todo.

## Decisiones para Rafael

1. **La raqueta del jugador en el golpe (regla E1).** Hoy se dibuja tarde: en el cuadro del golpe está a 94 cm de la pelota y llega tres cuadros después (mediana de 135 golpes). Una propuesta, apagada, la deja a 1 cm y casi termina con los cruces de la tabla ([imagen](../validation/evidence/2026-12-26-titan-motion/raqueta-en-el-golpe.jpg)). Es la mejora que más se notaría. Recomiendo aprobarla.
2. **La caminata y el saque con raqueta.** Cambian la spec del 24 nov, que pedía al rival quieto en su cajón. Recomiendo aceptarlos.
3. **Las siluetas en las cuatro canchas.** Suman 26 llamadas de dibujo a un presupuesto que era 0. Recomiendo aceptarlas si el iPhone se mantiene bajo 16,7 ms.
4. **Una ventana con el iPhone** para medir cuadros por segundo, tiempo de cuadro y el suavizado MSAA 4x.
5. **«Cansancio visible» encendido por defecto.** La animación está hecha; el ajuste sigue apagado.
6. **El orden de fusión.** Estas PR parten de la [#294](https://github.com/rafaallendes-boop/squash-clash/pull/294), que todavía no está en `main`.
7. **Borrar el movimiento anterior y sus interruptores** cuando aceptes el nuevo.
8. **Idea aparte: acercar la cámara.** Los jugadores ocupan unos 200 de 2.622 píxeles de alto. AX-1 lo prohíbe sin tu decisión.

## Observaciones que no toqué

- `ZRivalVolleyPoseTests.SameSeed_GivesTheSameRally_WithThePoseOnAndOff` es intermitente también sin esta rama: falló 2 de 10 veces en `fcd3b24c`. La pausa de 3 s dura 234 o 235 pasos según cuánto lleve encendida la app, por redondeo en `RallyDirector.TickPointOver`.
- 14 archivos de pruebas anteriores miden memoria con `GC.GetAllocatedBytesForCurrentThread`, que en este Unity siempre da 0. Esas pruebas no detectan nada. Las de esta rama usan `ProfilerRecorder` con un control.
