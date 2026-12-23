# Circuito semanal, incremento 3 — informe

23 dic 2026 · PR [#290](https://github.com/rafaallendes-boop/squash-clash/pull/290), en borrador, sobre #287 · [spec, §7](../superpowers/specs/2026-12-22-circuito-temporada.md)

**Estado: código terminado y las seis corridas del Mac en verde sobre `76f81cee`.** Faltan verlo en un iPhone y el sí de Rafael.

**Autoría y revisión.** Claude Opus, spec y código (Sonnet no estaba disponible: desviación de AGENTS §2). La revisión es del mismo modelo, **no independiente**. Sin Codex.

## Qué hace

- Una revancha por semana que cuenta y repite la ronda perdida. El botón de siempre se llama «Amistoso» en estos partidos.
- Semifinal y final contra un rival con estilo de jefe, con su dificultad normal.
- Monedas para Mi Titán: 10 en cuartos, 35 en semifinal, 75 en la final y 150 al campeón, sin cobro doble.
- Une la #277 con Mi Titán (#287). La #277 sigue abierta.

## Pruebas

| Corrida | Código | Resultado |
|---|---|---|
| Circuito, RED, fuera de Unity | `320a74f7` | 32 de 65 fallan, todas por aserción |
| Circuito, GREEN, fuera de Unity | `89ab080c` | 65 de 65 |
| EditMode completo en GitHub | `70e85fa3` | 2499 de 2502, 0 fallas. 1 falla solo en Linux (`ReadOnlyDirectory…`, AGENTS §3) y 2 se omiten ahí |

**En el Mac, 23 dic, un solo carril de Unity**, en el orden de la spec (§7):

| Corrida | Código | Resultado |
|---|---|---|
| 1. RED de PlayMode, `ZCircuitFlowTests` | `320a74f7` | 11 de 13 fallan: 10 por aserción o elemento que falta; la otra, por la limpieza del test (abajo) |
| 2. GREEN, `ZCircuitFlowTests` y `ZCircuitScreenTests` | `480814c5` | **26 de 28** |
| 2. GREEN, tras el arreglo | `76f81cee` | 28 de 28 |
| 3. PlayMode que comparten código | `480814c5` | 222 de 222 |
| 4. EditMode completo | `76f81cee` | 2502 de 2502 |
| 5. PlayMode completo, una vez | `76f81cee` | 2835 de 2835 |
| 6. `check-release` | `76f81cee` | OK |

Las dos fallas del GREEN, corregidas en `76f81cee`:

1. **Del juego:** la línea de las monedas seguía en español al pasar a inglés, porque se escribía una sola vez. Ahora se escribe al abrir la pantalla. La cubre `TheScreenShowsTheWeekThePlaceTheRivalAndTheRanking(English)`, que la encontró.
2. **Del test:** `TheCircuitSave_IsBackedUpWithTheOtherKeys` no abre la app, y la limpieza intentaba cerrarla. Ahora solo la cierra si se abrió; lo que comprueba no cambió. En el RED falló por lo mismo, así que ese caso no cuenta como RED válido.

Fuera de Unity se compiló todo el Core con .NET 8 y un doble de los tipos de Unity. Ahí `Fondista_WithVolleyAndCoverOff_ReplaysTheFrozenRallySimSignatures` falla igual en la base (`5853faba`), por la aritmética del arnés.

## Capturas

24, con `ZDeviceCapture.CircuitShots` (nuevo) en `480814c5`: SE y Pro, español e inglés. En orden: Desafío diario, lunes, revancha disponible, fuera de la semana, semifinal perdida (+35) y campeón (+150). [SE](../visual/2026-12-23-circuito-semanal/se-es.jpg) · [Pro](../visual/2026-12-23-circuito-semanal/pro-es.jpg) · [SE, inglés](../visual/2026-12-23-circuito-semanal/se-en.jpg) · [Pro, inglés](../visual/2026-12-23-circuito-semanal/pro-en.jpg)

Claude las miró: los textos caben y la tarjeta muestra el premio. Dos detalles sin cambiar: el ranking abre en el puesto 1, y quien va en el 22 tiene que deslizar para encontrarse (su puesto sale arriba); la tarjeta dice «Partido para Rival», no el nombre del rival.

## Personalidades

Bot novato, σ 90 ms, 300 partidos por celda, fuera de Unity. Banda de ±8 puntos porcentuales, la misma de los jefes. Las diez combinaciones quedan entre −3,9 y +4,0. En Fondista de Media se cambió la de Pancho (+7,4) por la de Leo (−3,3) después de medir.

## Límites conocidos

- Las pantallas se vieron en capturas del editor, no en un iPhone.
- Choca con `claude/build-1.1.0` en una zona de `FirstRunFlow.cs` (la Academia también agrega una pantalla): quien integre suma las dos. Con ambas hay 22 pantallas, dentro de las 32 que admite `Refresh`.
