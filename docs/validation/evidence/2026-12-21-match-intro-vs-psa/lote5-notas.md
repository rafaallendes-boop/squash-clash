# Lote 5: «VS» del Camino

## Corridas

| Archivo | Qué es | Resultado |
|---|---|---|
| `red-5.tsv` | RED (antes solo se sacó el avance del cartel a `TickCareerPoster`, sin cambiar lo que hace) | 17 fallan por aserción, 3 pasan (lo que no debe cambiar) |
| `green-5.tsv` | GREEN, con los tests del «VS» clásico y los del Camino que ya existían | 172 de 172 |
| `green-5b.tsv` | Disposición tras poner fondo a la frase, ajustado al texto | 30 de 40: la frase se partía y se cortaba |
| `green-5c.tsv` | Disposición con el fondo a todo el ancho | 40 de 40 |

El primer intento de `red-5` no compiló (faltaba un `using` en el test) y no corrió ningún test.

## Cómo quedó P1 (decisión de Rafael)

- Subjefe: solo «VS», con su frase; lanza a los 2,00 s y abre en 0,24 s.
- Jefe: cartel 1,8 s y luego «VS». Un toque en el cartel va directo a la cancha, sin «VS» y sin líneas «intro» en las métricas.
- Con `MatchIntroView.On` apagado, los carteles duran 2 s y 4 s como antes.

## Capturas

`Logs/art/match-career/` (no versionadas), `ZDeviceCapture.MatchIntroCareerScreens`: etapas 3, 4, 15 y 16 en 402×874 y 375×667, ES y EN. Al mirarlas, la línea media cruzaba por detrás de la frase del subjefe; la frase lleva ahora una franja tinta, como los nombres de las barras. La spec no lo pide ni lo prohíbe.

En el capítulo 4 las líneas de la T son del mismo cítrico que la ficha «vs» (así lo fija §3.4).
