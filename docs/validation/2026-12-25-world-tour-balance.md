# World Tour · Balance de la primera ruta

25 dic 2026. Diseño, simulación y revisión de Codex. Revisión no independiente.

**La ruta de 20 partidos da una mediana de 52, 33 y 21 partidos hasta derrotar a Rami**, según el perfil. Quedan 13, 11 y 7 copas pendientes, respectivamente. La principal incertidumbre es el aprendizaje. Un principiante que mantenga la eficacia inicial se queda en la etapa 11 en la mediana. Estos resultados son proyecciones de un modelo de puntos, sin validación de jugadores de World Tour ni del iPhone.

## Decisiones

- **8, 17, 26 y 35 copas más el campeón anterior.** Dejan pendientes hasta 4, 7, 10 y 13 copas. Incluso omitiendo todos los objetivos de perfectos, voleas y dos paredes, las victorias, los puntos por lado y el dominio ofrecen 10, 20, 29 y 38 copas antes de cada puerta. Subir cada requisito una copa lleva de 1 a 4 partidos extra por copas en el percentil 90 del principiante. Bajarlo una copa reduce del 13,7 % al 4,7 % la frecuencia con que necesita repetir por copas.
- **Descanso competitivo.** En la 10 y la 13, Medio a 11 eleva del 0,25 % al 6,86 % la probabilidad teórica de victoria del novato fijo. En la 15, Medio a 7 con Leo pasa del 0,03 % al 5,09 %. La penalización de 5 puntos porcentuales de Leo se extrapola a Medio. El beneficio real necesita una prueba con jugadores.
- **Migración.** Cada victoria antigua aporta una copa. Se conservan los accesos y se descuenta una copa del requisito por victoria importada, sin bajar de una más que las etapas anteriores. La tabla cubre los 16 conteos de victorias positivas ya convertidos a la ruta de 16. Con 11 victorias previas el perfil intermedio necesita hasta 3 partidos extra por copas en el percentil 90. Con 16 entra directamente en Egipto.
- **Validación en teléfono.** Observar los saltos de la 4 a la 5, Nate en la 12 y Rami en la 20. Registrar intentos, abandonos, voleas, perfectos y dos paredes ganadores por partido. Revisar los objetivos técnicos de las finales si resultan tan frecuentes como en el modelo. La baja derrota del experto favorece probar una variante más exigente en el futuro.

## Método y reproducción

Desde la raíz del proyecto, con Python 3.9 y sin dependencia de Unity, se pueden reproducir las tablas y las diez pruebas.

```sh
python3 -B scripts/simulate-world-tour.py --runs 1000 --seed 20261225
python3 -B -m unittest discover -s scripts/tests -p 'test_simulate_world_tour.py'
```

El [simulador](../../scripts/simulate-world-tour.py) consume el [JSON de producción](../../Assets/SquashClash/Runtime/Resources/WorldTour.json). La opción `--catalog` acepta un catálogo candidato. Se usa la misma serie de semillas en cada escenario. Los diez casos de [prueba](../../scripts/tests/test_simulate_world_tour.py) cubren tanteo, alargues y series, condición de victoria, reintentos, migración, inserciones y una pasada perfecta por la ruta real.

- **Habilidad.** El índice 0 usa [la curva de puntos del bot novato del 22 dic](../reviews/2026-12-22-jefes-personalidad-incremento-3.md). El 1 y el 2 usan como referencias los [bots de fondo con σ de 110 ms y potencia 0,85](../reviews/2026-12-11-rival-alcanza.md) en Fácil y Medio. En Difícil se extrapola la diferencia de puntos entre Medio y Difícil del novato por estilo. Se añade el desvío observado de cada personalidad frente a la referencia de nivel y estilo, incluida su precisión original. El modelo no estima por separado el efecto de variar `accuracyPermille`, las tácticas de Egipto, la fatiga, el saque ni la lectura del rival.
- **Aprendizaje supuesto.** Se interpola entre referencias. Principiante parte de 0 y suma 0,03 por partido hasta 1,4. Intermedio parte de 1 y suma 0,015 hasta 1,6. Experto conserva 2. La sensibilidad contempla estancamiento y una pérdida de cinco puntos porcentuales en la probabilidad de ganar cada punto. La IA del juego permanece fija.
- **Marcador.** Puntos independientes hasta 7 u 11 con diferencia de dos. La serie exige dos juegos a 7. Rachas y tantos concedidos incluyen la serie completa. La columna ¹ calcula la probabilidad exacta bajo esa hipótesis, resolviendo el empate con `p² / (p² + (1−p)²)`. Las demás victorias se simulan entre quienes llegaron a la etapa. Las columnas ² son objetivos obtenidos por el intermedio al ganar esa etapa por primera vez.
- **Objetivos.** Se suponen dos contactos humanos por punto y se repite con uno. Para índices 0, 1 y 2 se suponen 24/37/50 % de perfectos, 7/15/23 % de voleas por contacto y 4/8/12 % de dos paredes ganadores por punto ganado. Se atribuye 30 % de los puntos propios al Drive, 60 % al revés y 10 % sin lado. La [medición de noviembre](../reviews/2026-11-22-metricas-iphone.md) daba 37,19 % de perfectos y 31,25 % de voleas con modalidad conocida, mezclando práctica y partido. La [muestra de lados](2026-12-14-y3/M1/sides.tsv) mide golpes, con 29,38 % de Drive en el caso neutral. Ninguna fuente mide directamente las tasas por victoria del Tour.
- **Duración.** Mediana histórica de 14,87 s por punto, obtenida al dividir duración por puntos de cada uno de los 19 partidos cerrados de noviembre, incluidas pausas. Con los cuartiles 11,52 y 22,72 s, la mediana del principiante variaría entre 136 y 268 minutos. Se excluyen menús y abandonos.
- **Recorrido.** Se juega en orden. Si faltan copas, se priorizan encuentros con dos pendientes, luego los menos repetidos y después los primeros. El tope del estudio es de 120 partidos, más 40 opcionales para dominar. Los percentiles de duración, partidos y copas cuentan recorridos terminados. Las derrotas se dividen por todos los partidos del recorrido. Las repeticiones incluyen tanto derrotas como búsqueda de copas. La mediana de partidos extra hasta dominar solo considera a quienes llegan a todas las copas dentro del margen opcional. Estos límites solo se usan en el estudio.

## Resultados reproducibles

Catálogo `c3bf70e44d4b` · 20 etapas · 60 copas · 1000 recorridos por escenario · semilla 20261225.

### Recorrido hasta el último campeón

| Perfil | Terminan | Partidos P50 / P90 | Repetidos P50 | Derrotas | Minutos P50 / P90 | Copas P50 | Dominan con ≤40 más | Extra P50 hasta dominar |
|---|---|---|---|---|---|---|---|---|
| Principiante | 100.0% | 52 / 59 | 32 | 61.7% | 175 / 207 | 47 | 54.4% | 31 |
| Intermedio | 100.0% | 33 / 38 | 13 | 38.9% | 114 / 135 | 49 | 90.7% | 26 |
| Experto | 100.0% | 21 / 22 | 1 | 4.9% | 60 / 68 | 53 | 100.0% | 12 |

### Al derrotar a cada campeón

| Etapa final | Perfil | Partidos acumulados P50 | Copas del destino P50 | Todas las copas del destino | Repiten para abrir el siguiente |
|---|---|---|---|---|---|
| 4 | Principiante | 5 | 10/12 | 10.6% | 0.9% |
| 4 | Intermedio | 4 | 11/12 | 38.9% | 0.0% |
| 4 | Experto | 4 | 12/12 | 58.4% | 0.0% |
| 8 | Principiante | 20 | 9/12 | 2.4% | 2.3% |
| 8 | Intermedio | 10 | 10/12 | 4.7% | 0.0% |
| 8 | Experto | 8 | 11/12 | 17.4% | 0.0% |
| 12 | Principiante | 36 | 9/12 | 0.5% | 6.4% |
| 12 | Intermedio | 19 | 9/12 | 1.3% | 0.6% |
| 12 | Experto | 12 | 10/12 | 10.0% | 0.0% |
| 16 | Principiante | 44 | 9/12 | 1.4% | 6.7% |
| 16 | Intermedio | 25 | 9/12 | 2.2% | 0.5% |
| 16 | Experto | 16 | 10/12 | 11.4% | 0.0% |
| 20 | Principiante | 52 | 9/12 | 2.0% | — |
| 20 | Intermedio | 33 | 9/12 | 1.9% | — |
| 20 | Experto | 21 | 10/12 | 10.3% | — |

### Victoria al primer intento y objetivos en la primera victoria

| Etapa | Novato fijo¹ | Principiante | Intermedio | Experto | Técnica² | Dominio² |
|---|---|---|---|---|---|---|
| 1 `nunoa` | 68.3052% | 67.7% | 97.4% | 100.0% | 100.0% | 96.7% |
| 2 `vina` | 68.3052% | 69.3% | 96.9% | 99.5% | 69.8% | 86.4% |
| 3 `biobio` | 71.0952% | 75.4% | 98.8% | 100.0% | 98.3% | 76.2% |
| 4 `chile-cup` | 81.0252% | 83.9% | 99.6% | 100.0% | 97.7% | 91.1% |
| 5 `metropolitano` | 11.3426% | 15.2% | 45.7% | 96.9% | 97.7% | 87.7% |
| 6 `cuyo` | 11.3426% | 26.9% | 77.8% | 99.1% | 99.3% | 67.9% |
| 7 `plata` | 13.0243% | 22.2% | 53.9% | 98.2% | 40.2% | 51.7% |
| 8 `nacional` | 16.8412% | 45.6% | 79.5% | 100.0% | 93.1% | 50.8% |
| 9 `harbor` | 6.0703% | 20.2% | 38.0% | 93.8% | 98.0% | 50.0% |
| 10 `pasadena` | 6.8589% | 56.6% | 89.9% | 99.8% | 99.8% | 30.2% |
| 11 `pier` | 7.1795% | 26.9% | 48.2% | 94.7% | 90.0% | 49.4% |
| 12 `malibu` | 0.1753% | 13.5% | 29.9% | 77.0% | 50.4% | 31.5% |
| 13 `la-round` | 6.8589% | 84.6% | 91.9% | 99.9% | 100.0% | 34.6% |
| 14 `la-quarter` | 6.0703% | 40.0% | 54.5% | 94.6% | 41.1% | 50.8% |
| 15 `la-semi` | 5.0898% | 71.7% | 78.6% | 97.0% | 89.6% | 68.0% |
| 16 `la-final` | 0.0616% | 51.3% | 60.8% | 98.9% | 100.0% | 58.1% |
| 17 `alexandria` | 0.3511% | 37.6% | 46.7% | 84.8% | 92.7% | 52.0% |
| 18 `nile` | 2.8241% | 58.2% | 62.8% | 96.7% | 97.6% | 40.5% |
| 19 `citadel` | 7.1795% | 61.5% | 67.0% | 95.0% | 53.7% | 54.0% |
| 20 `giza` | 0.0009% | 31.3% | 41.1% | 87.4% | 99.9% | 31.4% |

### Comparación de requisitos y contactos

| Copas | Contactos por punto | Perfil | Repiten por copas | Partidos por copas P50 / P90 | Terminan |
|---|---|---|---|---|---|
| 7 / 16 / 25 / 34 | 2 | Principiante | 4.7% | 0 / 0 | 100.0% |
| 7 / 16 / 25 / 34 | 2 | Intermedio | 0.2% | 0 / 0 | 100.0% |
| 7 / 16 / 25 / 34 | 2 | Experto | 0.0% | 0 / 0 | 100.0% |
| 7 / 16 / 25 / 34 | 1 | Principiante | 25.2% | 0 / 3 | 100.0% |
| 7 / 16 / 25 / 34 | 1 | Intermedio | 3.6% | 0 / 0 | 100.0% |
| 7 / 16 / 25 / 34 | 1 | Experto | 0.0% | 0 / 0 | 100.0% |
| 8 / 17 / 26 / 35 | 2 | Principiante | 13.7% | 0 / 1 | 100.0% |
| 8 / 17 / 26 / 35 | 2 | Intermedio | 1.1% | 0 / 0 | 100.0% |
| 8 / 17 / 26 / 35 | 2 | Experto | 0.0% | 0 / 0 | 100.0% |
| 8 / 17 / 26 / 35 | 1 | Principiante | 43.2% | 0 / 5 | 100.0% |
| 8 / 17 / 26 / 35 | 1 | Intermedio | 9.7% | 0 / 0 | 100.0% |
| 8 / 17 / 26 / 35 | 1 | Experto | 0.0% | 0 / 0 | 100.0% |
| 9 / 18 / 27 / 36 | 2 | Principiante | 28.2% | 0 / 4 | 100.0% |
| 9 / 18 / 27 / 36 | 2 | Intermedio | 4.2% | 0 / 0 | 100.0% |
| 9 / 18 / 27 / 36 | 2 | Experto | 0.0% | 0 / 0 | 100.0% |
| 9 / 18 / 27 / 36 | 1 | Principiante | 62.6% | 1 / 9 | 100.0% |
| 9 / 18 / 27 / 36 | 1 | Intermedio | 20.3% | 0 / 2 | 100.0% |
| 9 / 18 / 27 / 36 | 1 | Experto | 0.2% | 0 / 0 | 100.0% |

### Partidas migradas, perfil intermedio

| Victorias previas | Repiten por copas | Partidos por copas P50 / P90 | Terminan |
|---|---|---|---|
| 1 | 4.5% | 0 / 0 | 100.0% |
| 2 | 6.2% | 0 / 0 | 100.0% |
| 3 | 12.5% | 0 / 1 | 100.0% |
| 4 | 28.4% | 0 / 1 | 100.0% |
| 5 | 54.9% | 1 / 2 | 100.0% |
| 6 | 75.6% | 1 / 2 | 100.0% |
| 7 | 75.1% | 1 / 2 | 100.0% |
| 8 | 79.7% | 1 / 2 | 100.0% |
| 9 | 92.0% | 1 / 2 | 100.0% |
| 10 | 97.2% | 1 / 2 | 100.0% |
| 11 | 100.0% | 2 / 3 | 100.0% |
| 12 | 89.2% | 1 / 2 | 100.0% |
| 13 | 95.3% | 1 / 2 | 100.0% |
| 14 | 100.0% | 1 / 2 | 100.0% |
| 15 | 100.0% | 2 / 2 | 100.0% |
| 16 | 0.0% | 0 / 0 | 100.0% |

### Riesgo si la habilidad se estanca o se sobreestima

| Escenario | Etapas ganadas P50 | Repiten por copas | Partidos por copas P50 / P90 | Terminan |
|---|---|---|---|---|
| Principiante sin aprender | 11 | 5.7% | 0 / 0 | 0.0% |
| Principiante con aprendizaje y −5 pp | 20 | 12.3% | 0 / 1 | 99.9% |
| Intermedio sin aprender | 20 | 2.4% | 0 / 0 | 99.2% |
| Intermedio con aprendizaje y −5 pp | 20 | 3.4% | 0 / 0 | 100.0% |
