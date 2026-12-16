# Enmienda de la spec «Puntos por lado»: la fila arriba, bajo la cabecera y la píldora (16 dic 2026)

**Estado: APROBADA por el PO.** Rafael la aprobó el 16 dic 2026 a las 10:02 (Chile), en el chat de SC-Lead, literal: «Sí, apruebo la enmienda P7(e) de Puntos por lado: la fila arriba, 8 u bajo la píldora de repetición (o arriba de la capa si no hay píldora); los textos nuevos de P7 y CA-10(a), (b), (c) y (e), con CA-10(b) y (c) exigiendo la fila bajo la píldora; y el arreglo del arnés de CA-10(a) sin cambiar lo que exige». Los textos de §4 están aplicados en la spec aprobada, [2026-12-15-puntos-por-lado.md](2026-12-15-puntos-por-lado.md), que registra la aprobación en su §15.
**Autoría:** Claude Opus (claude-opus-5-5), por encargo de SC-PM (`sc-briefs/2026-12-16-stats-lado-enmienda-brief.md`, local y no versionado). Es solo la propuesta: no cambia código de producción ni tests versionados.
**Revisión:** Claude Opus (claude-opus-5-5), el 16 dic, sobre `8af044b4`: **APROBADO CON OBSERVACIONES**. No es independiente: la propuesta también la escribió Claude Opus. Informe: `sc-briefs/2026-12-16-stats-lado-enmienda-review-opus.md` (local y no versionado). Sobre Codex, el 16 dic a las 10:02 (Chile) Rafael autorizó, literal: «Actualicen AGENTS para permitir revisiones de Codex en solo lectura (sol high), hasta el 60%». La actualización de AGENTS se hace en otra tarea.
**Base:** rama `sc/stats-lado` en `05779daf`, donde la implementación se detuvo por la condición de parada de P7.
**Nombre.** SC-PM le recomendó a Rafael la «opción (c)»: la fila cerca del borde superior, bajo la cabecera. Es la tercera opción de las «Decisiones pendientes» de la evidencia de la implementación. **No es la P7(c) de la spec**, que está descartada (la fila dentro de la tarjeta, sin nombre). Para no confundirlas, aquí se llama **P7(e)**.

Las rutas de código se entienden bajo `Assets/SquashClash/`. Las medidas están en unidades del panel (`worldBound`), con y hacia abajo.

## 1. Motivo: P7(a) quedó bloqueada

La spec aprobada eligió P7(a): la fila fuera de la tarjeta, justo encima de ella, dejando libre la franja de «Copiado» (de 40 a 8 u sobre la tarjeta). La implementación (`05779daf`, autoría de Claude Sonnet 5.5) corrió los tests nuevos de PlayMode: 285/328, con 43 fallos. Evidencia: `sc-briefs/gates-stats-lado-green-20261216/README.md` y su XML.

- **25 fallos porque la fila pisa a un jugador.** Es la condición de parada de P7: «Si algún test vigente de la capa falla sin cambios, o CA-10 falla en algún teléfono, se detiene y vuelve a Rafael».
  - CA-10(c), 7 de 12. Con «Siguiente etapa» y el récord de 2 partes, entre la tarjeta y los pies del jugador quedan **12,0 a 18,5 u**: SE 13,5 (en los dos idiomas), Mini 12,0, iPhone 16 16,4, Pro 18,4, Pro Max 430 18,1 y Pro Max 440 18,5. Con la franja de «Copiado» libre, la fila necesita unas 34 u o más sobre la tarjeta.
  - CA-10(e), 18 de 18. Durante el saludo, con la raqueta arriba, la fila (de 23,2 a 24,3 u de alto) se cruza con la caja de un cuerpo en los 6 teléfonos y los 3 estilos. Con el Definidor y cuatro récords quedan 33,2 a 33,9 u.
  - **Achicar la fila no alcanza:** en (c1) no caben ni las 24 u de la fila, aun sin la franja de «Copiado». Por eso P7(a2) (la fila pegada a la tarjeta y oculta mientras se ve «Copiado») tampoco entraría.
- **18 fallos de CA-10(a) por el arnés**, antes de medir la fila: la tarjeta queda con opacidad 0 (§5).

## 2. La ubicación nueva: P7(e)

- **Dónde.** La fila sigue siendo hija de la capa `match-result`, en el mismo lugar del árbol (hermana anterior a `match-result-card`), con el mismo nombre, el mismo estilo de vidrio y un solo renglón. Cambia la posición:
  - **sale del flujo** (`position: absolute`), centrada, y la tarjeta queda exactamente como sin la fila;
  - **con la píldora de repetición visible**, la fila va **8 u bajo la píldora**. La píldora no se mueve: sigue colgada 8 u bajo la cabecera (`Hud.uss:330`, `RallyHud.cs:731-733`; líneas en `05779daf`);
  - **sin la píldora** (Demo, piloto automático, partido sin mejor punto), la fila va arriba de la capa, en el lugar de la píldora;
  - la posición se recalcula en cada `Refresh`, a partir de la caja de la píldora, como ya se recalcula el piso de la capa (`PlaceResultFloor`).
- **Lo que cambia en producción** (después del sí y del RED, no ahora): el estilo `.sc-result-sides` en `Hud.uss:304` (posición absoluta y sin el `margin-bottom: 40px` que reservaba la franja de «Copiado») y la colocación en `RallyHud.Sides.cs`. No cambian la tarjeta, la píldora, «Copiado», el conteo, los textos ni el destaque.
- **«Copiado».** El aviso sigue igual: es hijo de la tarjeta y flota de 40 a 8 u sobre ella (`Hud.uss:327` en `05779daf`). La fila ya no está cerca. En los 12 casos medidos del Reto quedan **215,2 a 224,2 u** entre la fila y el aviso, y la fila no se mueve al aparecer «Copiado» (0,0 u). La franja reservada deja de hacer falta.
- **Zona segura.** La fila queda dentro de la zona segura en los 120 casos medidos. Está bajo la cabecera, que ya queda bajo el recorte superior del teléfono.
- **Los dos idiomas.** La fila mide 225,7 a 233,5 u de ancho en español y 263,1 a 271,7 u en inglés. Cabe en un renglón en los 6 teléfonos, también en el SE, de 375 u de ancho.
- **Demo.** No hay píldora, porque solo se muestra sin piloto automático (`RallyHud.Replay.cs:76-80`), así que la fila va arriba de la capa. Aparece igual que en la spec aprobada (CA-9, P9).
- **Reto.** Hay píldora si el partido grabó un mejor punto; la fila va bajo ella, lejos de «Copiado».
- **Camino a Los Ángeles.** Igual que el Reto, también con «Siguiente etapa».
- **Lo que se gana y lo que se pierde.** Se gana espacio: la franja entre la cabecera y los jugadores mide más de 200 u en los 6 teléfonos (§3), y la fila ya no compite con la tarjeta, que es lo que crece con los récords. Se pierde cercanía: la fila queda lejos de «Tus puntos», a 218 u o más de la tarjeta, como un segundo dato bajo la píldora. Que eso se lea bien en el teléfono es una observación de CA-14, no algo que un test acredite.

## 3. Geometría medida

Las medidas se tomaron en Unity el 16 dic, de 09:38 a 09:40 (Chile), sobre `05779daf` y con un arnés temporal que coloca la fila según P7(e) desde el test, sin tocar producción. El arnés se borró. Método, XML saneado, TSV con todas las medidas y la fuente del arnés: [docs/validation/evidence/2026-12-16-puntos-por-lado-enmienda/](../../validation/evidence/2026-12-16-puntos-por-lado-enmienda/README.md).

Se midieron los 6 teléfonos de `ZDeviceFixture.Phones`, en vista de jugador. Las distancias son de borde a borde: positivas cuando hay espacio libre.

- «Cabecera → fila»: del borde inferior de `boot-header` al superior de la fila.
- «Píldora → fila»: del borde inferior de la píldora al superior de la fila.
- «Fila → tarjeta»: del borde inferior de la fila al superior de `match-result-card`.
- «Fila → jugador (modo #144)»: del borde inferior de la fila al borde alto más alto de las cajas de los dos jugadores, en el modo que usa #144 según el récord: cuerpo entero sin la sombra hasta 4 partes, y torso, cabeza y raqueta con 5.
- «Fila → jugador, peor cuadro del saludo»: lo mismo, con el cuerpo entero (raqueta incluida) en el cuadro más alto del saludo completo, muestreado cada 0,05 s. Fueron 25 muestras, con peso de raqueta 1,000 en las dos figuras.
- «Choques» incluye la cabecera, la píldora (`Apart`, 0,5), los dos jugadores (`Overlaps` estricto), cualquier otro texto o botón visible del panel y la salida de la zona segura.

### 3.1 CA-10(c): Camino, con «Siguiente etapa» visible

En los 24 casos, «Siguiente etapa» se veía con el texto de `career.next` en el idioma de la prueba, y la píldora estaba visible. En (c1), la partida produjo un récord de 2 partes en los 12 casos.

| Teléfono | Idioma | Estado | Partes del récord | Cabecera → fila | Píldora → fila | Fila → tarjeta | Fila → jugador (modo #144) | Fila → jugador, peor cuadro del saludo | Alto de la tarjeta | Choques |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| SE-375x667 | es | c1 | 2 | 87,9 | 8,0 | 289,4 | 216,9 | 202,4 | 260,3 | ninguno |
| SE-375x667 | es | c2 | 5 | 87,9 | 8,0 | 274,0 | 216,9 | 202,4 | 275,7 | ninguno |
| SE-375x667 | en | c1 | 2 | 87,9 | 8,0 | 289,4 | 216,9 | 202,4 | 260,3 | ninguno |
| SE-375x667 | en | c2 | 5 | 87,9 | 8,0 | 274,0 | 216,9 | 202,4 | 275,7 | ninguno |
| Mini-375x812 | es | c1 | 2 | 88,7 | 8,0 | 249,2 | 222,1 | 206,0 | 306,7 | ninguno |
| Mini-375x812 | es | c2 | 5 | 88,7 | 8,0 | 218,0 | 222,1 | 206,0 | 337,9 | ninguno |
| Mini-375x812 | en | c1 | 2 | 88,7 | 8,0 | 299,4 | 222,1 | 206,0 | 256,5 | ninguno |
| Mini-375x812 | en | c2 | 5 | 88,7 | 8,0 | 283,8 | 222,1 | 206,0 | 272,1 | ninguno |
| iPhone16-393x852 | es | c1 | 2 | 86,3 | 7,9 | 250,8 | 219,2 | 203,1 | 304,4 | ninguno |
| iPhone16-393x852 | es | c2 | 5 | 86,3 | 7,9 | 220,4 | 219,2 | 203,1 | 334,8 | ninguno |
| iPhone16-393x852 | en | c1 | 2 | 86,3 | 7,9 | 301,1 | 219,2 | 203,1 | 254,2 | ninguno |
| iPhone16-393x852 | en | c2 | 5 | 86,3 | 7,9 | 285,9 | 219,2 | 203,1 | 269,4 | ninguno |
| Pro-402x874 | es | c1 | 2 | 85,5 | 8,1 | 253,6 | 219,6 | 203,5 | 303,6 | ninguno |
| Pro-402x874 | es | c2 | 5 | 85,5 | 8,1 | 222,9 | 219,6 | 203,5 | 334,3 | ninguno |
| Pro-402x874 | en | c1 | 2 | 85,5 | 8,1 | 303,6 | 219,6 | 203,5 | 253,6 | ninguno |
| Pro-402x874 | en | c2 | 5 | 85,5 | 8,1 | 288,1 | 219,6 | 203,5 | 269,1 | ninguno |
| ProMax-430x932 | es | c1 | 2 | 86,7 | 8,2 | 257,4 | 224,1 | 208,0 | 305,7 | ninguno |
| ProMax-430x932 | es | c2 | 5 | 86,7 | 8,2 | 226,6 | 224,1 | 208,0 | 336,5 | ninguno |
| ProMax-430x932 | en | c1 | 2 | 86,7 | 8,2 | 307,5 | 224,1 | 208,0 | 255,6 | ninguno |
| ProMax-430x932 | en | c2 | 5 | 86,7 | 8,2 | 292,1 | 224,1 | 208,0 | 271,0 | ninguno |
| ProMax-440x956 | es | c1 | 2 | 87,9 | 8,0 | 255,9 | 221,9 | 205,8 | 305,5 | ninguno |
| ProMax-440x956 | es | c2 | 5 | 87,9 | 8,0 | 225,3 | 221,9 | 205,8 | 336,1 | ninguno |
| ProMax-440x956 | en | c1 | 2 | 87,9 | 8,0 | 306,1 | 221,9 | 205,8 | 255,4 | ninguno |
| ProMax-440x956 | en | c2 | 5 | 87,9 | 8,0 | 290,7 | 221,9 | 205,8 | 270,7 | ninguno |

Mínimos: 202,4 u hasta un jugador (SE, durante el saludo) y 218,0 u hasta la tarjeta (Mini, español, cinco partes). Con P7(a), en este mismo escenario, quedaban de 12,0 a 18,5 u entre la tarjeta y los pies.

### 3.2 CA-10(b): Reto, con «Copiado» visible

Récord de cinco partes, golpe del partido, oferta de práctica de recepción y píldora visible.

| Teléfono | Idioma | Cabecera → fila | Píldora → fila | Fila → «Copiado» | Fila → tarjeta | Fila → jugador (torso, cabeza, raqueta) | Fila → jugador, peor cuadro del saludo | Se mueve al salir «Copiado» | Choques |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| SE-375x667 | es | 87,9 | 8,0 | 220,9 | 254,6 | 215,1 | 205,4 | 0,0 | ninguno |
| SE-375x667 | en | 87,9 | 8,0 | 220,9 | 254,6 | 215,1 | 205,4 | 0,0 | ninguno |
| Mini-375x812 | es | 88,7 | 8,0 | 215,2 | 249,5 | 220,1 | 209,3 | 0,0 | ninguno |
| Mini-375x812 | en | 88,7 | 8,0 | 215,2 | 249,5 | 220,1 | 209,3 | 0,0 | ninguno |
| iPhone16-393x852 | es | 86,3 | 7,9 | 218,1 | 252,2 | 217,2 | 206,4 | 0,0 | ninguno |
| iPhone16-393x852 | en | 86,3 | 7,9 | 218,1 | 252,2 | 217,2 | 206,4 | 0,0 | ninguno |
| Pro-402x874 | es | 85,5 | 8,1 | 220,7 | 254,6 | 217,6 | 206,8 | 0,0 | ninguno |
| Pro-402x874 | en | 85,5 | 8,1 | 220,7 | 254,6 | 217,6 | 206,8 | 0,0 | ninguno |
| ProMax-430x932 | es | 86,7 | 8,2 | 224,2 | 258,0 | 222,1 | 211,3 | 0,0 | ninguno |
| ProMax-430x932 | en | 86,7 | 8,2 | 224,2 | 258,0 | 222,1 | 211,3 | 0,0 | ninguno |
| ProMax-440x956 | es | 87,9 | 8,0 | 222,6 | 256,8 | 219,9 | 209,1 | 0,0 | ninguno |
| ProMax-440x956 | en | 87,9 | 8,0 | 222,6 | 256,8 | 219,9 | 209,1 | 0,0 | ninguno |

### 3.3 CA-10(a) y (e): Demo, sin píldora

Mínimos sobre los 3 estilos, los 2 idiomas de la fila y los 2 récords, (b3) y (c): 12 casos por teléfono.

| Teléfono | Cabecera → fila | Fila (de arriba a abajo) | Fila → tarjeta, mín. | Fila → jugador en reposo, mín. | Fila → jugador con la raqueta arriba (derivado) | Tarjeta igual con y sin fila | Choques |
|---|---:|---|---:|---:|---:|---|---|
| SE-375x667 | 135,3 | 227,2–251,2 | 256,3 | 163,6 | 160,3 | sí, en los 12 | ninguno |
| Mini-375x812 | 135,9 | 267,2–291,5 | 235,3 | 168,4 | 164,7 | sí, en los 12 | ninguno |
| iPhone16-393x852 | 134,2 | 272,0–295,5 | 236,6 | 164,6 | 161,0 | sí, en los 12 | ninguno |
| Pro-402x874 | 133,6 | 272,6–295,9 | 238,8 | 164,9 | 161,2 | sí, en los 12 | ninguno |
| ProMax-430x932 | 134,1 | 266,7–290,0 | 243,2 | 170,0 | 166,4 | sí, en los 12 | ninguno |
| ProMax-440x956 | 135,3 | 269,5–292,8 | 242,1 | 167,8 | 164,2 | sí, en los 12 | ninguno |

- **Por qué la fila queda a unas 135 u de la cabecera.** En la Demo de los tests de (a) y (e), la tarjeta se abre con la vista DEV encendida y el test apaga DEV después. La capa fija su borde superior al abrirse (`RallyHud.cs:731-733`), así que empieza más abajo que en el juego. Esta causa sale de leer el código; no se demostró. Es el caso en que la fila queda más cerca de los jugadores, y aun así sobran 160 u o más.
- **«Con la raqueta arriba (derivado)» no es una medición directa de P7(e).** En este arnés el saludo no se aplicó (`PointEndFreeze` siguió activo; peso de raqueta 0 en las 40 muestras). La columna resta el borde inferior de la fila, medido aquí, del borde alto más alto de los cuerpos con la raqueta arriba que registró el XML de la evidencia verde de CA-10(e), en el mismo escenario Demo: SE 411,5, Mini 456,2, iPhone 16 456,5, Pro 457,1, Pro Max 430 456,4 y Pro Max 440 457,0. Esos mensajes traen solo la caja del cuerpo que chocó en cada caso, no la del otro.

### 3.4 Lo que no se midió

- La vista DEV, con la cabecera más alta. La medición anterior de la franja bajo la cabecera con DEV es la del 6 dic (`docs/validation/evidence/2026-12-06-repeticion-pr5/measure2/`): de 203 a 209 u con DEV, en 4 perfiles y con el código de entonces. Aquí, la píldora más el espacio y la fila ocupan unas 104 u. No se volvió a medir.
- Un partido real jugado a mano en el teléfono. Eso queda para CA-14.
- El fixture enmendado de CA-10(a), tal como se propone en §5 (ver §5).

## 4. Criterios que cambian, con el texto literal de antes y de después

Solo cambian **P7** y **CA-10**, en los cuatro textos de abajo. **Ningún otro criterio cambia:** CA-1 a CA-9 y CA-11 a CA-14, P1 a P6 y P8 a P13, y los incisos (d) de CA-10 y el resto del texto de (a), (b), (c) y (e) siguen literalmente como están en la spec aprobada. En particular, **CA-13 no cambia**: P7(e) no exige tocar ningún oráculo de §1.2, porque la tarjeta no gana descendientes y la fila sigue en el mismo lugar del árbol. Si Rafael aprueba, la spec aprobada se edita con estos textos y se le agrega una §15 con su sí literal.

**4.1 P7: una opción nueva, después de (d).** Antes no había nada entre la opción (d) y la recomendación. Después se agrega:

> - (e) **Fuera de la tarjeta, arriba: bajo la cabecera y la píldora** (enmienda del 16 dic). La fila es la misma de (a) (`match-result-sides`, hermana anterior a `match-result-card`, mismo estilo de vidrio), pero fuera del flujo (`position: absolute`), centrada. Con la píldora de repetición visible va 8 unidades bajo ella; sin la píldora, arriba de la capa, en el lugar de la píldora. Se recalcula en cada `Refresh`. La tarjeta, la píldora y «Copiado» no cambian, y la franja de «Copiado» deja de reservarse, porque la fila ya no está junto a la tarjeta. Con los jugadores se usa `Overlaps` estricto, sin tolerancia, como en (a). Si algún test vigente de la capa falla sin cambios, o CA-10 falla en algún teléfono, se detiene y vuelve a Rafael.

**4.2 P7: la recomendación.**

Antes:

> *Recomendación: (a), con la franja de «Copiado» libre; si Rafael prefiere la fila dentro de la tarjeta, (b) con su sí explícito al cambio de oráculo.*

Después:

> *Recomendación (enmienda del 16 dic): (e). (a) se detuvo por su condición de parada: la fila pisa a los jugadores en CA-10(c) y (e) (enmienda del 16 dic, §1). Si Rafael prefiere la fila dentro de la tarjeta, (b) con su sí explícito al cambio de oráculo.*

**4.3 CA-10(a): la referencia a P7.**

Antes:

> Con P7(a), el `worldBound` de `match-result-card` es igual con y sin la fila.

Después:

> Con P7(e), el `worldBound` de `match-result-card` es igual con y sin la fila.

**4.4 CA-10(b): la fila bajo la píldora.**

Antes:

> - la fila no se cruza con la píldora (`match-result-replay-row`), con la misma condición `apart` de `AssertFits`: separadas en x o en y, admitiendo hasta 0,5 unidades de cruce;

Después:

> - la fila queda **bajo** la píldora (`match-result-replay-row`) sin cruzarse con ella: `fila.yMin ≥ píldora.yMax − 0,5`, con la misma tolerancia de solapamiento de 0,5 unidades de `AssertFits` (P7(e));

**4.5 CA-10(c): la misma condición.**

Antes:

> la tarjeta y la fila bajo `boot-header`, la fila sin cruzarse con la píldora (como en (b))

Después:

> la tarjeta y la fila bajo `boot-header`, la fila bajo la píldora sin cruzarse con ella (como en (b))

**4.6 CA-10(e): la referencia a P7.**

Antes:

> Se usa `Overlaps` estricto, sin tolerancia, como P7(a) para los jugadores

Después:

> Se usa `Overlaps` estricto, sin tolerancia, como P7(e) para los jugadores

Notas sobre estos cambios:

- **4.4 y 4.5 endurecen el criterio.** `apart` admite que la fila esté al lado de la píldora, encima o debajo. «Bajo la píldora» fija la ubicación de P7(e). La tolerancia de 0,5 es la misma, y en los 36 casos medidos con píldora la distancia fue de 7,9 a 8,2 u.
- **Ningún umbral nuevo.** Las 8 u bajo la píldora son la posición del diseño, no un criterio de aceptación: CA-10 no exige 8 u, solo que la fila quede bajo la píldora sin cruzarla. Si Rafael quisiera exigir una distancia mínima a los jugadores, sería un umbral suyo. Esta propuesta no lo pide.
- **El resto de CA-10 no cambia** y sigue valiendo con P7(e): la fila sobre «Copiado» con `fila.yMax ≤ copiado.yMin + 0,5`, en el mismo lugar con el aviso y sin él, bajo `boot-header`, un renglón, `Overlaps` estricto con los jugadores, la foto de (d) y la fila en el árbol durante toda la tarjeta en (e).

## 5. Arreglo del arnés de CA-10(a)

Es una corrección del arnés de test. No cambia lo que exige CA-10(a): la misma matriz, los mismos límites de #144, la tarjeta igual con y sin la fila, y la fila en un renglón, sin tapar a los jugadores ni `boot-header`.

- **El defecto, por lectura del código** (evidencia verde, «Bloqueo 2»):
  - `ZDeviceFixture.Boot` deja `hud.enabled = false`, y `ZSidePointFixture.Run` avanza el partido sin llamar a `Refresh`.
  - `ZSidePointFixture.OpenCard` (`Tests/PlayMode/ZSidePointFixture.cs:170-174`) llama a `hud.Tick(RallyHud.ResultInSeconds)` antes del primer `Refresh`. Ese `Tick` ocurre con la tarjeta cerrada y no hace nada.
  - El `Refresh` de `Settle` abre la tarjeta con opacidad 0 (`RallyHud.cs:754`), y ya no hay otro `Tick` que la haga aparecer.
  - Los 18 casos de (a) fallan en `ZSidePointLayoutTests.cs:93` (`Shown(summary)`) antes de medir la fila.
- **El arreglo:** una línea, `Refresh();` antes del `hud.Tick` de `OpenCard`, como ya hace `ZPointSummaryTests` al refrescar en cada paso.
- **Lo que confirma la medición.** En los 18 casos de la matriz, el arnés temporal hizo primero lo de hoy y después un `Refresh` y otro `Tick`:
  - con lo de hoy, la opacidad de la tarjeta es 0,0 y «Tus puntos» no se ve;
  - después, la opacidad es 1,0 y «Tus puntos» se ve.

  Esto confirma el diagnóstico (`harness-ca10a.txt` en la evidencia). **No ejecuta el fixture enmendado:** esa secuencia no es la línea propuesta. El fixture enmendado se prueba recién en el RED de §6.
- **A quién alcanza.** `OpenCard` lo usa `FinishDemo`, y a este lo llaman (a) y 11 lugares de `ZSidePointCountTests` (CA-3b, 6, 7, 8 y 9), clase que hoy pasa 21/21. Con el arreglo, esos escenarios ven la tarjeta visible. Sus aserciones no cambian, pero hay que volver a correrlos.

## 6. Impacto en tests y oráculos

- **Oráculos de CA-13** (`PointSummaryTests`, `ZPointSummaryTests`, `ZReplayButtonTests`, `ZRacketGreetingTests`, `ZChallengeTests` y `ZCareerLayoutTests`): **ninguno cambia**. La tarjeta no gana descendientes con nombre, la fila sigue en el árbol en el mismo lugar (el número de elementos de `ZRacketGreetingTests` no cambia), y en esos escenarios no hay puntos con lado, así que la fila está oculta. Con P7(a) pasaron 239/239 sin modificarse, y la producción de P7(e) cambia solo la posición de la fila. Que sigan pasando con P7(e) es una expectativa, no un resultado: se comprueba en las puertas.
- **Tests nuevos de esta rama**, guardados en el RED `c4f562e5`. Cambiarlos después del RED es cambiar criterios y escenarios, así que **necesita el sí de Rafael** (AGENTS §3 y §7):
  - `ZSidePointLayoutTests.cs:264` (b) y `:341` (c): `Apart(…, pill)` pasa a «la fila bajo la píldora», `row.yMin ≥ pill.yMax − 0,5` (§4.4 y §4.5), con los comentarios que citan P7(a).
  - `ZSidePointFixture.cs:170-174`: el arreglo de §5.
  - `ZSidePointGreetingTests` (e) y el resto de `ZSidePointLayoutTests` no cambian sus aserciones.
- **Producción:** `Hud.uss` (`.sc-result-sides`) y `RallyHud.Sides.cs`. Nada de física, timing, gesto, contrato, `DefaultPreset.json`, `RallyParams`, `SimulationKey` ni IA. Los hashes de §5 de AGENTS no cambian. AutoQA sigue sin aplicar.
- **Orden, si Rafael dice que sí:**
  1. Se editan la spec y los tests de arriba.
  2. Se guarda un RED nuevo con los tests enmendados contra la producción de `05779daf`, en `docs/validation/evidence/`. Se espera que (a), (c) y (e) fallen por aserción, porque la fila sigue sobre la tarjeta. Si no fallan así, se detiene y se informa.
  3. Se implementa P7(e).
  4. Se corren el GREEN con los mismos filtros y las puertas completas sobre el head exacto, integrado con `main`.

## 7. Pregunta para Rafael

> **¿Apruebas la enmienda P7(e) de «Puntos por lado»?** Es decir: la fila de puntos por lado arriba, 8 u bajo la píldora de repetición (o arriba de la capa si no hay píldora), en vez de sobre la tarjeta; los textos nuevos de P7 y CA-10(a), (b), (c) y (e) de §4, con CA-10(b) y (c) exigiendo la fila bajo la píldora; y el arreglo del arnés de CA-10(a) de §5 (`Refresh()` antes del `Tick` en `OpenCard`), sin cambiar lo que exige CA-10(a). **Sí o no.**

Si dice que no, la implementación sigue detenida y las otras opciones de P7 siguen abiertas: (b), la fila dentro de la tarjeta, con su sí al cambio del oráculo `ZReplayButtonTests.cs:204`, no está medida; y (a2) no entra, según §1.

Esta propuesta no aprueba nada ni autoriza implementar, fusionar o instalar (AGENTS §2, §7 y §8).
