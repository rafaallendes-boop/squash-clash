# World Tour · Guía para crear destinos

25 dic 2026. Diseño, implementación y revisión de Codex. La revisión no es independiente.

El catálogo vive en [WorldTour.json](../../../Assets/SquashClash/Runtime/Resources/WorldTour.json). Sigue la convención de `PlayerCatalog` y se carga al primer uso. Un destino nuevo viaja en la siguiente versión de la app. El catálogo admite cambios de orden, de formato y de perfil sin que la posición en la lista identifique una partida.

## Ruta inicial

| Destino | Copas de entrada¹ | Escenario y desafío | Campeón | Trofeo |
|---|---:|---|---|---|
| Chile | 0 | Barrio. Timing y disputa de la T | Santi Tongoy | Copa de Chile |
| Los Andes | 8 | Cobre. De Santiago a Córdoba y de vuelta. Profundidad frente al ataque | Cote Errázuriz | Copa de los Andes |
| California | 17 | Noche. Variar la longitud para que el rival no lea el siguiente golpe | Nate Holloway | Copa del Pacífico |
| Los Ángeles | 26 | Noche y Show. Adaptarse entre juegos de la gran final | Lucho Paredes | Copa de Los Ángeles |
| Egipto | 35 | Cobre, Noche y Show. Cambiar el plan ante la volea y la defensa de fondo | Rami Nassar | Copa del Nilo |

¹ Una partida nueva necesita las copas y la victoria sobre el campeón anterior. El Camino antiguo solo registraba victorias. Se preservan sus accesos y se descuenta del requisito una copa por victoria importada, con un mínimo de una más que las etapas anteriores. El descuento queda fijo. Cada victoria antigua aporta una sola copa.

Los primeros 16 partidos conservan rival, ciudad, evento, estilo, personalidad y cancha. En [la medición del 22 dic](../../reviews/2026-12-22-jefes-personalidad-incremento-3.md), el bot novato ganaba apenas el 18 %, 18 % y 13 % de los puntos en 10, 13 y 15. World Tour usa Medio en esos tres encuentros. Pasadena y los octavos se juegan a 11 para premiar la consistencia. Leo conserva el juego largo a 7. Los dos últimos campeones exigen ganar dos juegos a 7. Los demás partidos son a 7, salvo el Nocturno del Nilo, a 11. La diferencia de dos se conserva.

## Cómo sumar un país

1. Incrementa `version` y duplica el objeto de `egypt` al final de `tours`. Para la primera prueba conserva sus referencias a perfiles. Elige un `id` nuevo para el destino y para cada etapa. Usa entre 1 y 48 caracteres de `a-z`, `0-9` o guion. La identidad de una etapa es única en todo el catálogo. No recicles un identificador retirado.
2. Cambia `country` (por ejemplo, `BR`), `accent` (hexadecimal `#RRGGBB`), `name`, `tagline` y `reward`. Estos tres últimos se escriben en `es` y `en`. El campo opcional `landscape` elige la vista de la sede entre `Foothills`, `Mountains`, `Coast`, `Pyramids` y `Skyline` (predeterminado). La recompensa es el nombre del trofeo del destino. Las recompensas del partido siguen las reglas de Mi Titán.
3. Ordena las etapas en `stages`. El primer partido abre con el destino, luego cada victoria abre el siguiente partido del mismo destino. **La última etapa es el campeonato**. Un rival con personalidad anterior al campeón es un subjefe. Si añades una etapa a una sede existente, insértala antes del campeón para mantener el mismo hito.
4. En cada etapa nueva usa `legacy: 0`. Escribe `rival` y los textos bilingües `city`, `event` y `scout`. Añade `quote` a campeones y subjefes. Conserva una referencia `legacy` a cada uno de los 16 originales, que reutilizan sus nombres y textos de la app.
5. Elige `profile`, `format` y `venue`. Los formatos son `Seven`, `Eleven` y `BestOfThree`. Las canchas disponibles son `Barrio`, `Cobre`, `Noche` y `Show`. Elige dos objetivos como en el ejemplo siguiente.
6. Ajusta `requiredCups`. Si hay N etapas anteriores, el intervalo válido va de N + 1 a 3N − 1. Tras Egipto serían 21–59. El primer destino exige cero. Usa la simulación para elegir dentro del intervalo y revisa cuánto debe repetir un jugador con pocas copas técnicas.

Ejemplo de una etapa nueva para un campeonato en Brasil, con un perfil que ya existe en el catálogo.

```json
{
  "id": "rio-final",
  "legacy": 0,
  "profile": "regional-front",
  "format": "Eleven",
  "venue": "Show",
  "city": { "es": "Río de Janeiro", "en": "Rio de Janeiro" },
  "event": { "es": "Final de Río", "en": "Rio Final" },
  "rival": "Caio Farias",
  "scout": { "es": "Empújalo al fondo con un globo.", "en": "Lob him to the back." },
  "quote": { "es": "En la T mando yo.", "en": "I own the T." },
  "technical": { "id": "volley", "metric": "Volleys", "target": 2 },
  "mastery": { "id": "defend", "metric": "Conceded", "target": 6 }
}
```

## Objetivos y perfiles

Ganar es la condición de las tres copas. La primera tiene reservado el identificador `win`. Cada objetivo adicional lleva un ID distinto dentro de su etapa. Si cambia una meta, quien ya ganó esa copa la conserva y no puede cobrarla otra vez. Para que un desafío ofrezca tres copas nuevas, crea otra etapa.

| Campo | Métricas | Condición en el partido completo |
|---|---|---|
| `technical` | `Perfects`, `Volleys`, `BoastWinners`, `ForehandPoints`, `BackhandPoints` | Al menos `target` perfectos, voleas, dos paredes ganadores, puntos de Drive o de revés |
| `mastery` | `PointStreak` | Al menos `target` puntos seguidos |
| `mastery` | `Conceded` | Como máximo `target` puntos cedidos, sumados todos los juegos |

Elige metas alcanzables sin alargar el partido. El validador acepta de 1 a 7, 11 o 14 según el formato. Para la racha el máximo es la longitud de un juego. En puntos cedidos se admite también cero.

Para crear una variante añade un objeto a `profiles` con su propio `id`. `style` elige `Fondista`, `Definidor` o `Completo`. `level` selecciona `Easy`, `Medium` o `Hard`. La IA usa sus valores de percepción, ruido de ejecución y decisión. El estilo aporta posición de espera, recuperación, agresividad, elección de golpes y defensa. El rival juega con el cansancio y los límites de movimiento comunes.

| `persona` | Comportamiento |
|---|---|
| `None` | Estilo base |
| `Mover`, `MidcourtAttacker`, `Volleyer`, `Marathoner` | Abre ángulos, ataca desde media pista, anticipa de volea o alarga el punto |
| `FrontAttacker`, `Reader` | Arriesga cuando va abajo o aprende a anticipar envíos profundos |
| `Champion` | Cambia de plan entre juegos. Requiere `BestOfThree` |
| `OwnsTheT` | Reservada a Santi en la etapa original 4 por sus gestos propios |

`accuracyPermille` multiplica la dispersión de puntería y potencia por el valor dividido por 1.000. El intervalo 750–1.000 conserva el rango histórico del Camino. Un partido ordinario requiere 1.000. El factor se aplica en campeonatos y ante subjefes. No cambia la velocidad, la resistencia, la física ni la ventana del golpe.

## Verificación

- En Unity ejecuta **Squash Titans → Validate World Tour**. Si hay una entrada inválida, corrígela antes de abrir el modo. Reinicia Play Mode para cargar los datos editados.
- Bajo el candado de Unity, ejecuta `scripts/test.sh editmode WorldTour` y `scripts/test.sh playmode WorldTour`. Comprueba ambas lenguas, un partido ganado, otro perdido, una repetición y la reapertura con un guardado antiguo.
- Ejecuta `python3 scripts/simulate-world-tour.py --runs 1000 --seed 20261225`. Contrasta con [la simulación inicial](../../validation/2026-12-25-world-tour-balance.md). El modelo aproxima la probabilidad de los puntos. Hace falta observar también a personas jugando.
- [WorldTourCatalogTests](../../../Assets/SquashClash/Tests/EditMode/Rally/WorldTourCatalogTests.cs) carga una ruta de cuatro destinos, guarda 48 copas y agrega Egipto por JSON. Otro caso inserta un quinto encuentro en Chile entre dos victorias y verifica que las copas y los rivales abiertos siguen ligados a sus IDs.

Una nueva métrica necesita un contador fiable, su condición de evaluación, texto en ambos idiomas y pruebas. Un comportamiento completamente nuevo de IA requiere código. Los destinos, combinaciones de perfiles, rivales y metas que usan las opciones de esta guía se editan únicamente en el catálogo.
