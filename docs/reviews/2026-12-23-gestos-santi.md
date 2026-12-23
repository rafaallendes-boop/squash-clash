# Gestos de Santi Tongoy — 23 dic 2026

**Santi ya tiene su gesto en la intro «VS», en la espera, al ganar un punto y al ganar el partido.** Es solo dibujo. Rafael aprobó empezar («Así es. Empieza.») y dijo tener el sí de Santi, que pedía D2. La PR queda en borrador: la fusión necesita el sí de Rafael.

| Momento | Qué hace |
|---|---|
| Intro «VS» | Apunta la raqueta al piso, da dos toques y deja la otra mano en la cadera |
| Espera, antes de tu saque | Una vez por juego, apunta a la T y da dos toques |
| Gana un punto | Brazo arriba con la raqueta vertical |
| Gana el partido | Raqueta tomada con las dos manos sobre la cabeza |

Cuando pierde usa los gestos comunes. Los demás rivales y tu jugador no cambian.

## Excepción a la regla 4, solo para este gesto

La regla 4 de la spec dice que ningún giro supere el mayor de la celebración común. La tabla pide «raqueta vertical en alto». **No caben juntas:** el mayor giro común es de 87,5° y dejar la raqueta vertical pide al menos 97°. Se mantiene el gesto de la tabla, que en las capturas se ve bien, como excepción de Santi al ganar un punto (**DELEGADA a Claude**, por encargo de Rafael; se confirma en el iPhone). El tope general no cambia.

| Parte | Giro al ganar un punto | Tope común |
|---|---|---|
| Tronco y cabeza | Iguales a la celebración común | — |
| Brazo superior | 80,6° | 87,5° |
| Raqueta | 162,9° | lo pasa |
| Antebrazo | 171,9° | lo pasa |

El test comprueba el tronco, la cabeza, las piernas y los brazos superiores, y deja escrito que el antebrazo y la raqueta pasan el tope.

## Otras decisiones DELEGADA a Claude

- La pose de la intro, que la tabla no tenía.
- El gesto de espera puede empezar hasta 1,35 s después del punto, porque Santi suele llegar a la T cerca de 1 s. Siempre termina antes de 2,3 s.

## Pruebas, sobre `cfdc5d89`

| Puerta | Resultado |
|---|---|
| EditMode | 2358 de 2358 |
| PlayMode | 2704 de 2704 |
| `check-release` | OK |

Los tests nuevos se vieron fallar antes de implementar (EditMode 2 de 10 en verde, PlayMode 3 de 12). AutoQA no se corrió: no cambian timing, gesto de entrada ni contrato. Miré las capturas a 375×667 y 402×874; los cuatro gestos se leen en ambos tamaños.

## Límites

- Falta verlo en el iPhone.
- Los otros siete rivales con personalidad siguen con los gestos comunes.
- Se mezcló con Mi Titán (#286, #287) sin choques, en la rama de integración de la 1.1.0.
- Autoría y revisión de Claude (Opus), sin Codex: **no es una revisión independiente**.
