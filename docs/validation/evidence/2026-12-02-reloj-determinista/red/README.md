# RED del reloj determinista B y D3

Corridas del 2 dic 2026 en el Mac del PO con el lock de Unity, antes de implementar.
HEAD al correr `5a42af59234084089d0149f4bc907812a69931c0`.
Árbol de fuentes `3ca5888b9c6512a43943263f22a7df9b852c7d2a`.

| Comando | Total | Pasaron | Fallaron | Omitidos | Errores CS |
|---|---:|---:|---:|---:|---:|
| `./scripts/test.sh editmode ClockMapReachedTests` | 3 | 2 | 1 | 0 | 0 |
| `./scripts/test.sh playmode 'ZRallyClockDeterminismTests;ZBeganRejectionLogTests'` | 17 | 4 | 13 | 0 | 0 |

Ambos comandos devolvieron 1 y produjeron XML nuevo. Los fallos exigidos por
(a) se observaron por aserción.

- **(b)** Las cuatro comparaciones de trazas fallaron. Con σ=0 divergieron
  todas las anclas comparadas con 0,5033 s en Partido y Rally. Con σ=25
  coincidieron 3,034, 45, 100, 300 y 3 000 s en Partido. En Rally también
  coincidieron 9,3 y 65 530 s y el ancla continua. El XML conserva el primer
  tick y campo de cada divergencia.
- **(c)** El Partido observó 196 y 235 ticks donde se exigían 195 y 234.
  El Rally a 0,5 s observó 40 donde se exigían 39. La pausa de 1,6 s dio
  125 ticks en todas las anclas.
- **(d)** En ocho anclas el primer tick con pelota muerta dejó al cuerpo
  humano atrás de su clon de un paso.
- **(e)** Hubo 16 508 disparos ausentes en el paso objetivo. El primer caso
  fue el paso 103 del ancla de 0,5 s. La aserción de disparo temprano pasó.
- **(i)** Los cinco casos de rechazo encontraron cero líneas de consola.
  Las aserciones de métricas previas a esa comprobación pasaron.

Pasaron las guardas (f) de medio paso, cámara lenta, pausa, hueco, tramo
anterior al lanzamiento y horas no finitas, las dos de (g) sobre el contrato
del reloj y la pausa, y la de (j) sobre `Moved` y `Ended` filtrados. La otra guarda
de (j), `AcceptedBeganMovedAndEnded_AreSilent`, falló antes de comprobar la
consola porque `preview.Active` era falso tras el toque de control.

El intento anterior sobre `8e07bcd` dio CS0117 por `Assert.Multiple` y no ejecutó
tests. La corrección autorizada conservó las dos aserciones y los mismos casos,
anclas y semillas. Los XML de la corrida válida solo tienen las rutas
absolutas convertidas a relativas o reemplazadas por un marcador local.
Se buscaron identificadores del iPhone antes de versionarlos. Los logs
originales quedaron en `Logs/evidence/`.
