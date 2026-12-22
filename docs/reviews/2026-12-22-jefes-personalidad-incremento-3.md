# Jefes con personalidad, incremento 3: subjefes y curva del Camino

22 dic 2026 · rama `claude/rival-personas-i3-minibosses`, sobre el incremento 2 · código en `2dcf65f6`; después solo hay documentos.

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
| RED EditMode, subjefes | `2ab7e93d` | R1 |
| RED PlayMode, subjefes | `2ab7e93d` | R2 |
| RED PlayMode, subjefe sin avisos | `81f38116` | R3 |
| GREEN EditMode, `Persona` | `bdcbb5d2` | R4 |
| GREEN PlayMode, subjefes | `bdcbb5d2` | R5 |
| GREEN PlayMode, subjefe sin avisos | `bdcbb5d2` | R6 |
| EditMode completo, los tres incrementos | `2dcf65f6` | R7 |
| PlayMode completo, los tres incrementos | `2dcf65f6` | R8 |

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
| Ahora | 56 % | 56 % | 57 % | 61 % | 35 % | 35 % | 36 % | 38 % | 31 % | 18 % | 32 % | 18 % | 18 % | 31 % | **13 %** | 24 % |

La curva ya no subía parejo antes: la etapa 4 es la más fácil, y las 10, 12, 13 y 15 son más duras que la final. Con esto **la 15 queda como la más dura**. Emparejarla exige tocar niveles o factores de jefe, que Rafael dejó para más adelante (21 dic). Aquí no se tocó.

## En el iPhone

1. Etapa 3, Pancho: te cambia de lado más seguido.
2. Etapa 7, Tomi: una pelota a media pista termina en ataque.
3. Etapa 11, Marcus: corta casi todo de volea; los globos altos lo pasan.
4. Etapa 15, Leo: espera atrás y alarga. Fíjate si se siente más dura que la final.
