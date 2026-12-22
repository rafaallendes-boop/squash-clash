# Jefes con personalidad, incremento 3: subjefes y curva del Camino

22 dic 2026 · rama `claude/rival-personas-i3-minibosses`, sobre el incremento 2 · código en `749a031e`; después solo hay documentos.

**Autoría.** Implementó Claude Sonnet 5.6 (subagente). Diseño y revisión: Claude Opus 5.6. Por AGENTS §2 la revisión **no es independiente**. Los valores son **DELEGADA a Claude**. Contrato: [spec §4.2](../superpowers/specs/2026-12-22-jefes-personalidad.md).

## Qué cambia

Cada subjefe suma una costumbre a su estilo, sin modos ni avisos.

| Etapa | Subjefe | Costumbre | Pesos que cambian |
|---|---|---|---|
| 3 | Pancho Sanhueza | Busca el lado contrario al tuyo | `AwayWeight` 0,8 → 2,5 |
| 7 | Tomi Peralta | Ataca también desde media pista | `DropZoneAhead` 1 → 2 |
| 11 | Marcus Reed | Volea casi todo lo que alcanza | `VolleyBias` 0,8 → 1,6; `VolleySteal` 0 → 1; `VolleyMinKS` 0,05 → 0 |
| 15 | Leo Cruz | Espera más atrás y alarga el punto | `WaitBehindT` 0,5 → 0,7; `LongWeight` 1,2 → 1,7 |

**Leo se suavizó en la revisión.** Con los primeros valores (0,9 y 2) el novato perdía 7,7 pp: dentro de la banda, pero la semifinal quedaba mucho más dura que la final. La banda y los criterios no cambiaron.

## Puertas

| Corrida (Unity) | SHA | Resultado |
|---|---|---|
| RED EditMode, subjefes | `2ab7e93d` | 5 de 21 fallan, por aserción |
| GREEN EditMode, `Persona` | `bdcbb5d2` | 73 de 73 |
| RED PlayMode, subjefes | `cd418ca8` | 1 de 3 falla: esperaba `Mover`, había `None` |
| RED PlayMode, subjefe sin avisos | `ac81ef1d` | 1 de 2 falla: salía «¡Ahí le duele! Al fondo» |
| GREEN PlayMode, `Persona` | `44ae41ef` | **62 de 62** |
| RED Nate, criterios 7 ter, 7 y 7 quater | `83b68808`, `e6bff99d`, `57b52d23` | Uno falla en cada uno, por aserción, **fuera de Unity** |
| GREEN Nate, personalidades y avisos | `749a031e` | 23 de 23 y 52 de 52, **fuera de Unity** |
| EditMode completo, los tres incrementos | `749a031e` | **2217 de 2217** |
| PlayMode completo, los tres incrementos | `749a031e` | **2488 de 2488** |

**Primer intento de PlayMode, inválido.** Las corridas en `2ab7e93d`, `81f38116` y `bdcbb5d2` fallaron igual con y sin la función: el test no saltaba el cartel que también tienen los subjefes. Se corrigió el montaje y se rehízo el RED sobre el código sin la función (`refs/evidence/i3-red-*`, locales). Ese RED es posterior a la implementación.

**Carril aparte.** Desde las 12:13, con autorización de Rafael, estas corridas usan un segundo Unity con worktree, Library y candado propios. Llevan un cambio local sin versionar, `companyName`, para no compartir `PlayerPrefs` ni datos con la otra sesión.

## Nate: seguir el consejo (criterio 13)

Rafael pidió que variar rinda más. Cuando te lee, Nate espera más atrás, responde largo, no defiende apurado y no corre a la T después de una corta. Si varías, sigue siendo un «Completo» exacto. El cambio lo escribió Claude Opus.

| Puntos que gana el bot, fuera de Unity | Sin personalidad (600) | Incremento 1 (400) | Ahora (600) |
|---|---|---|---|
| El que varía | 18,8 % | 17,4 % | 16,7 % |
| El que juega siempre largo | 43,9 % | 33,0 % | 11,7 % |
| **Ventaja de seguir el consejo** | −25,1 pp | −15,5 pp | **+5,0 pp** |

**El criterio 13 se cumple.** Con otras semillas (250 partidos) da +7,3 pp. El novato se mueve −1,9 pp, dentro de la banda. La ventaja viene de castigar más el juego repetido: el que varía no gana más que antes.

**Decisión de Rafael.** Con la exigencia anterior de atacar con dos paredes (criterio 7), lo mejor que se logró fue un empate (−0,5 pp). Rafael la quitó: «Sí, quítala» ([registro](2026-11-18-po-approvals.md#22-dic-2026--nate-sin-la-exigencia-de-dos-paredes)). La cifra de +11 pp con que se le planteó salió de 100 partidos y era optimista. Una versión más simple, sin «no se apura» ni «no corre a la T», volvía al empate y se descartó.

## Medición

400 partidos por celda, **fuera de Unity** con el mismo código; el experimento no se corrió dentro de Unity para los subjefes. Error de cada diferencia: cerca de ±1 pp.

| Subjefe | Cambio para el novato | Ventaja de seguir el consejo, sin → con |
|---|---|---|
| Pancho | +2,1 pp | −2,7 → −2,5 pp |
| Tomi | +0,6 pp | +14,4 → +15,6 pp |
| Marcus | 0,0 pp | +6,6 → +8,5 pp |
| Leo | −5,3 pp | −6,6 → −5,5 pp |

- **Los cuatro quedan dentro de ±8 pp.**
- **«Juega corto» no rinde contra Pancho ni Leo**, con o sin personalidad. Puede ser del bot, que deja pelotas flojas, o del consejo ya aprobado. Hay que verlo con personas.
- El bot de «juega corto» se cambió después de ver los primeros resultados: dejaba desde cualquier parte y no servía ni contra el jefe sin personalidad. Es un instrumento de medida, no un criterio.

### Curva del Camino: puntos que gana el novato

| Etapa | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 | 16 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Antes | 56 % | 56 % | 55 % | 58 % | 35 % | 35 % | 35 % | 36 % | 31 % | 18 % | 32 % | 19 % | 18 % | 31 % | 19 % | 23 % |
| Ahora | 56 % | 56 % | 57 % | 61 % | 35 % | 35 % | 36 % | 38 % | 31 % | 18 % | 32 % | 17 % | 18 % | 31 % | **13 %** | 24 % |

La curva ya no subía parejo antes: la etapa 4 es la más fácil, y las 10, 12, 13 y 15 son más duras que la final. Con esto **la 15 queda como la más dura**. Emparejarla exige tocar niveles o factores de jefe, que Rafael dejó para más adelante (21 dic). Aquí no se tocó.

## En el iPhone

1. Etapa 3, Pancho: te cambia de lado más seguido.
2. Etapa 7, Tomi: una pelota a media pista termina en ataque.
3. Etapa 11, Marcus: corta casi todo de volea; los globos altos lo pasan.
4. Etapa 15, Leo: espera atrás y alarga. Fíjate si se siente más dura que la final.
5. Etapa 12, Nate: juega siempre largo y mira si te espera atrás y te devuelve largo; después varía con bajas y dejadas, y mira si se nota la diferencia.
