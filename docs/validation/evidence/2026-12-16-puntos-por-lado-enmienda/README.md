# Medición para la enmienda P7(e) de «Puntos por lado» (16 dic 2026)

Fuera de las puertas. Solo mide: no es RED ni GREEN, ni cuenta para fusionar. La usa la propuesta [2026-12-16-puntos-por-lado-enmienda-opcion-c.md](../../../superpowers/specs/2026-12-16-puntos-por-lado-enmienda-opcion-c.md).

- **Código medido:** rama `sc/stats-lado` en `05779daf`, sin cambios de producción ni de tests versionados. Se agregó solo un arnés temporal no versionado, `Tests/PlayMode/ZTmpSidesTopMeasureTests.cs`, que se borró después junto con su `.meta`. Su fuente se copió aquí como `ZTmpSidesTopMeasureTests.cs.txt` para repetir la medición.
- **Comando:** `scripts/test.sh playmode 'SquashClash.Runtime.Tests.ZTmpSidesTopMeasureTests'`, con el lock compartido. El lock se tomó a las 09:38:16 y se soltó a las 09:40:37 (hora de Chile). Antes lo tenía otra tarea (`linea-rival`).
- **Resultado:** 42/42. Todos «pasan» porque solo miden: las aserciones son de escenario (el partido termina, se ve la píldora, se ve «Siguiente etapa», se ve «Copiado»), no de encaje. Inicio 12:38:27Z y fin 12:40:35Z. Unity 6000.3.27f1, vista de jugador (`app.DevTools = false`), como CA-10.
- **Archivos:**
  - `playmode-measure.xml`: el XML de Unity. Se reemplazaron dos rutas locales por `PERSISTENT_DATA_PATH/` y `WORKTREE/`, sin otro cambio.
  - `measurements.tsv`: las 120 líneas `MEASURE`, con encabezado.
  - `harness-ca10a.txt`: las 18 líneas `HARNESS` sobre el arreglo del fixture de CA-10(a).
  - No hay `.log`.

## Método

- **Ubicación simulada.** El arnés toma la fila real `match-result-sides` y, desde el test, le pone `position: absolute`, `margin-bottom: 0` y `top` = borde inferior de la píldora (`match-result-replay-row`, en coordenadas de la capa) + 8 u. Sin píldora, `top` = 0, el borde superior de la capa. Es la regla de P7(e). La tarjeta y la píldora no se tocan.
- **Escenarios.** Son copias de CA-10:
  - `Career`: el de (c), con «Siguiente etapa». Hay 6 teléfonos × 2 idiomas, con (c1), el récord que produce la partida (2 partes en los 12 casos), y (c2), el récord fijo de cinco partes.
  - `Challenge`: el de (b). Se mide antes y después de pulsar «Retar a un amigo», con «Copiado» visible.
  - `Demo`: la matriz de (a). Son 6 teléfonos × 3 estilos, con los récords (b3) y (c) y la fila en los dos idiomas.
- **Cajas de los jugadores.** Son las de `ZSidePointFixture.FigureBoxes`: el cuerpo entero sin la sombra, o torso, cabeza y raqueta con el récord de cinco partes.
- **Peor cuadro del saludo.** En `Career` y `Challenge` se recorre el saludo completo con `RacketGreetingPose.Apply`, de 0,05 en 0,05 s: 25 muestras, con peso de raqueta 1,000 en las dos figuras. Se toma el borde alto más alto del cuerpo entero, con la raqueta y sin la sombra.
- **Choques revisados en cada caso:** la cabecera, la píldora (`Apart`, tolerancia 0,5), los dos jugadores (`Overlaps` estricto) y cualquier otro texto o botón visible del panel que se cruce con la fila. También se revisa si la fila queda dentro de la zona segura. **Ningún caso dio choque.**

## Lo que no se pudo medir

- **El saludo en la Demo.** En el arnés `Demo`, `PointEndFreeze` no se reinició, así que la pose no se aplicó: hubo 40 muestras con peso de raqueta 0. En la Demo solo se midieron los cuerpos en reposo. Para la raqueta arriba, la propuesta usa las cajas que ya están en el XML de la evidencia verde (`sc-briefs/gates-stats-lado-green-20261216/playmode-new-and-ca13.xml`, CA-10(e), mismo escenario Demo). Esos mensajes traen solo la caja del cuerpo que chocó en cada caso, y la distancia se calcula combinando las dos corridas. Por eso es un dato derivado, no una medición directa de P7(e).
- **La vista DEV.** No se midió. La medición anterior de la franja bajo la cabecera, con la vista DEV, es la del 6 dic (`2026-12-06-repeticion-pr5/measure2/`): 4 perfiles, sobre el código de entonces.
- **El arreglo del fixture tal como se propone.** El arnés hizo `Tick`, `Settle`, `Refresh` y `Tick` otra vez, no la línea propuesta (`Refresh()` antes del `Tick` en `OpenCard`). Confirma el diagnóstico (ver `harness-ca10a.txt`), pero no ejecuta el fixture enmendado.

## Hallazgo del arnés

**Lo medido.** En el arnés `Demo`, sin píldora, la fila quedó entre 133,6 y 135,9 u bajo la cabecera, no a 8 u. En `Career` y `Challenge`, la píldora empezó 8,0 u bajo la cabecera en los 12 casos.

**La causa, por lectura del código y sin demostrar.** En la Demo de los tests (CA-10(a) y (e)), la tarjeta se abre con la vista DEV encendida y el test apaga DEV después. La capa fija su borde superior bajo la cabecera al abrirse (`RallyHud.cs:731-733`) y no lo recalcula. Con la cabecera DEV, más alta, la capa (y con ella la fila de P7(e)) empezaría más abajo. En `Career` y `Challenge`, DEV se apaga antes del partido.

No se cambió nada por esto. La Demo de los tests es, entonces, el caso en que la fila queda más cerca de los jugadores.
