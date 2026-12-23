# Academia de golpes — 23 dic 2026

**«Entrena tu golpe» tiene una pantalla nueva, «Academia de golpes», con cuatro tandas de 8 pelotas: Dejada, Globo, Paralela y Cruzado.** Cada una marca en la cancha dónde tiene que caer la pelota, dice cómo te fue y da de 0 a 3 estrellas. Rafael aprobó empezar («Así es. Empieza.»), porque a Francisco, probador, le costó pegarle a tiempo. La PR queda en borrador: la fusión necesita el sí de Rafael.

## Cómo funciona

- **Antes de pegar** hay una pista corta, como «Bajo y suave». **Cuando bota**, el aviso dice «¡En la zona!» o qué corregir.
- **Primera estrella:** 5 de 8 a tiempo, caigan donde caigan. **Segunda:** además, 3 en la zona. **Tercera:** 6 en la zona.
- **Al final** muestra las estrellas, los conteos y un consejo según el error que más se repitió. Se guarda la mejor marca de cada golpe.
- «Drive», «Volea» y «Recepción» siguen igual, con sus récords.

«A tiempo» es lo que el juego ya juzga. No cambian física, timing, `RallyParams`, presets ni hashes. Spec: `docs/superpowers/specs/2026-12-23-academia-de-golpes.md`.

## Decisiones DELEGADA a Claude

Los cuatro golpes, el tamaño de las zonas, las pelotas de cada tanda y los cortes de las estrellas. En cada pelota hay entre 24 y 127 formas de acertar de 486 probadas, todas con golpe a tiempo. Dejada es la más fácil y Cruzado la más difícil.

## Pruebas

| Corrida | Resultado |
|---|---|
| RED, antes de implementar (`f34e4602`) | EditMode 0 de 29, PlayMode 0 de 26 |
| Primera corrida del código (`12986664`) | EditMode 158 de 159, PlayMode 25 de 26 |
| EditMode de la Academia, tandas y textos (`53987a2c`) | 159 de 159 |
| PlayMode de la Academia y pantallas vecinas (`53987a2c`) | 375 de 375 |

Los dos fallos de la primera corrida eran de esta entrega. Unos textos usaban nombres que el proyecto reserva para plurales; se renombraron. Y un test nuevo buscaba un elemento con un método que falla si no existe, cuando lo que quería era comprobar que no existe; se corrigió esa búsqueda.

**La suite completa, `check-release` y AutoQA se corren una sola vez, en la rama de integración de la 1.1.0**, como permite AGENTS §3.

**Esa suite encontró un fallo de esta entrega, ya corregido en `6740cb21` con el sí de Rafael:** `ZPlayerLocalizationTests.PlayerScreensUseTheSelectedLanguage(Spanish)`. El texto inglés «Long» aparecía en «Long Beach», la etapa 9 del Camino, y el test lo tomaba por inglés en una pantalla en español. Ahora dice «Too long»; el español y el test no cambian. Ese test debió estar entre las pantallas vecinas de arriba. Con el arreglo: PlayMode de idioma y Academia 34 de 34, EditMode 126 de 126.

Miré las capturas a 375×667 y 402×874, en español e inglés: las pantallas caben y las zonas se distinguen. En ellas el aviso sale más arriba que en el juego, porque la captura usa el alto de la ventana de Unity y no el del teléfono. En el juego va bajo la cancha, como los avisos de siempre.

## Límites

- Falta verlo en el iPhone, en especial si la zona se distingue al jugar y si las estrellas cuestan lo justo.
- Las zonas se midieron con golpes calculados, no con personas.
- No incluye golpes a las paredes laterales.
- Autoría y revisión de Claude (Opus), sin Codex: **no es una revisión independiente**.
