# Circuito semanal, incremento 3 — informe

23 dic 2026 · PR [#290](https://github.com/rafaallendes-boop/squash-clash/pull/290), en borrador, sobre #287 · [spec, §7](../superpowers/specs/2026-12-22-circuito-temporada.md)

**Estado: código terminado y EditMode en verde en GitHub. PlayMode no se ha corrido.** Faltan la corrida en el Mac, verlo en un iPhone y el sí de Rafael.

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
| PlayMode | — | sin correr |

Fuera de Unity se compiló todo el Core con .NET 8 y un doble de los tipos de Unity. Ahí `Fondista_WithVolleyAndCoverOff_ReplaysTheFrozenRallySimSignatures` falla igual en la base (`5853faba`), por la aritmética del arnés.

## Personalidades

Bot novato, σ 90 ms, 300 partidos por celda, fuera de Unity. Banda de ±8 puntos porcentuales, la misma de los jefes. Las diez combinaciones quedan entre −3,9 y +4,0. En Fondista de Media se cambió la de Pancho (+7,4) por la de Leo (−3,3) después de medir.

## Límites conocidos

- Nada se ha visto en una pantalla: ni el ajuste en el SE ni la tarjeta con el premio.
- El RED de PlayMode no se ha visto fallar.
- Choca con `claude/build-1.1.0` en una zona de `FirstRunFlow.cs` (la Academia también agrega una pantalla): quien integre suma las dos. Con ambas hay 22 pantallas, dentro de las 32 que admite `Refresh`.
