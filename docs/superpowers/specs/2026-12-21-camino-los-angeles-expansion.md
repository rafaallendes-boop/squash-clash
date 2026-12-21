# Camino a Los Ángeles · 16 etapas en cuatro capítulos (RAL-209)

21 dic 2026 · base `c5a9a101` · rama `feat/camino-los-angeles-expansion`. Autoría de spec, código y pruebas: Claude (`claude-opus-5-5`). **Desviación declarada:** AGENTS §2 pide que Claude implemente código con Sonnet. Este encargo lo ejecutó de principio a fin la sesión de Opus que abrió Rafael, y la implementación no se pasó a Sonnet. No consta una autorización para esa excepción. Las decisiones de diseño de esta spec son **DELEGADAS a Claude** por el encargo RAL-209 de SC-PM. Ninguna es un sí de Rafael. Amplía la [carrera de #257](2026-12-19-camino-carrera.md) y conserva la [escalera](2026-12-11-camino-a-lima.md), los [consejos](2026-12-15-linea-rival-etapa.md), las [canchas](2026-12-13-canchas-design.md) y la [Show Court de la final](2026-12-21-show-court-trails-shadows.md).

## 1. Arquitectura elegida: 4 capítulos × 4 etapas

Se pasa de 11 a **16 etapas en cuatro capítulos de cuatro**. En cada capítulo, la etapa 3 es el subjefe y la 4 el jefe.

Se eligió esta forma porque es la que menos cambia lo que ya existe:

- **Las etapas 1–8 no cambian.** Conservan número, rival, ciudad, estilo, nivel, claves de texto y estrellas. Santi Tongoy (permiso del PO) sigue como jefe del capítulo I en la etapa 4. Cote Errázuriz sigue como jefe del capítulo II en la 8.
- Juanca Villacís, Leo Cruz y Lucho Paredes pasan de las etapas 9, 10 y 11 a la **14, 15 y 16**, con sus textos, su estilo y su factor. La final sigue siendo de Lucho, al mejor de tres y en la Show Court.
- Hay un capítulo nuevo, **III · California**, en las etapas 9–12. A la ronda de Los Ángeles se suman los **Octavos de final** (etapa 13).
- No hace falta una cancha nueva. Los capítulos III y IV comparten la cancha Noche, y la final se juega en la Show Court como hoy. Por eso el capítulo ya no se deduce de la cancha, sino del número de etapa: `(Número − 1) / 4 + 1`. Con 3 capítulos de 5 etapas, Santi habría pasado a la etapa 5 y todas las claves de texto se habrían corrido.

| Cap. | Etapas | Cancha (looks) | Nivel | Subjefe · Jefe | Factor jefe / subjefe |
|---|---|---|---|---|---|
| I · Chile | 1–4 | Club del barrio | Fácil | Pancho Sanhueza · **Santi Tongoy** | 0,85 / 0,925 |
| II · Sudamérica | 5–8 | Cobre | Media | Tomi Peralta · Cote Errázuriz | 0,80 / 0,90 |
| III · California | 9–12 | Noche en Los Ángeles | Difícil | Marcus Reed · Nate Holloway | 0,775 / 0,8875 |
| IV · Los Ángeles | 13–16 | Noche; la final en la Show Court | Difícil | Leo Cruz · Lucho Paredes | 0,75 / 0,875 |

## 2. Etapas y rivales

Todos los nombres son ficticios, salvo Santi Tongoy, que tiene permiso del PO. Las ciudades del capítulo III quedan en el condado de Los Ángeles, para que la cancha «Noche en Los Ángeles» siga siendo coherente con la ciudad.

| # | Torneo (ES / EN) | Ciudad | Rival | Estilo | Nivel | Rol |
|---|---|---|---|---|---|---|
| 1 | Liga del barrio / Neighborhood League | Ñuñoa | Checho Valdivia | Fondista | Fácil | |
| 2 | Abierto de verano / Summer Open | Viña del Mar | Nico Araneda | Definidor | Fácil | |
| 3 | Copa del Biobío / Biobío Cup | Concepción | Pancho Sanhueza | Fondista | Fácil | Subjefe |
| 4 | Copa de Chile / Chile Cup | Santiago | Santi Tongoy | Completo | Fácil | Jefe I |
| 5 | Regional Metropolitano / Metropolitan Regional | Santiago | Feña Riquelme | Definidor | Media | |
| 6 | Abierto de Cuyo / Cuyo Open | Mendoza | Facu Giménez | Fondista | Media | |
| 7 | Copa del Plata / Plata Cup | Córdoba | Tomi Peralta | Definidor | Media | Subjefe |
| 8 | Nacional / Nationals | Santiago | Cote Errázuriz | Completo | Media | Jefe II |
| 9 | Abierto del Puerto / Harbor Open | Long Beach | Danny Herrera | Definidor | Difícil | |
| 10 | Clásico de Pasadena / Pasadena Classic | Pasadena | Kenji Sato | Fondista | Difícil | |
| 11 | Copa del Muelle / Pier Cup | Santa Mónica | Marcus Reed | Definidor | Difícil | Subjefe |
| 12 | Abierto de California / California Open | Malibú | Nate Holloway | Completo | Difícil | Jefe III |
| 13 | Octavos de final / Round of 16 | Los Ángeles | Gonza Ibarra | Fondista | Difícil | |
| 14 | Cuartos de final / Quarterfinals | Los Ángeles | Juanca Villacís | Definidor | Difícil | |
| 15 | Semifinal internacional / International Semifinal | Los Ángeles | Leo Cruz | Fondista | Difícil | Subjefe |
| 16 | Gran final / Grand Final | Los Ángeles | Lucho Paredes | Completo | Difícil | Jefe IV, al mejor de tres |

Ninguna etapa repite el estilo de la anterior, y cada capítulo tiene al menos dos estilos. Cada capítulo cierra con un Completo.

**Consejos nuevos** (`career.scout.N`). Cada uno tiene como máximo 46 caracteres y 300 u en Rubik Bold a 13 px, igual que los aprobados. Los consejos 1–8 no cambian, y los de las antiguas 9–11 pasan sin cambios a las claves 14–16.

| # | Español | English |
|---|---|---|
| 9 | Remata lo corto: juega pegado a la pared. | Punishes short balls: hug the side wall. |
| 10 | Corre todo atrás: cánsalo con dejadas. | Chases everything deep: tire him with drops. |
| 11 | Volea en cuanto puede: pásale globos altos. | Volleys whenever he can: lob over him. |
| 12 | Sin punto débil: varía alto, bajo y largo. | No clear weakness: mix high, low and deep. |
| 13 | Paciente atrás: ábrele la cancha con cortos. | Patient at the back: open him up with drops. |

**Frases de presentación** (`career.quote.N`). La 11 (Marcus Reed) dice «En el muelle mando yo.» / «On this pier, I rule.». La 12 (Nate Holloway) dice «Antes de Los Ángeles,\nestoy yo.» / «Before Los Angeles,\nthere’s me.». Las frases de Leo y Lucho pasan sin cambios de la 10 y la 11 a la 15 y la 16.

**Capítulos** (`career.chapter.N`). Son Chile / Chile, Sudamérica / South America, **California / California** y Los Ángeles / Los Angeles. La cabecera usa numerales romanos: I, II, III y IV.

## 3. Dificultad y público

- **Dificultad.** Como en #257, el factor del capítulo multiplica solo `AimSigma` y `PowerSigma` del perfil del estilo y nivel. El subjefe usa `(1 + factor) / 2`. No se tocan la percepción, la posición, el timing ni la temperatura. Tampoco se modifican `RallyParams`, los presets ni los hashes. `RallyParams.Hash` sigue en `188e3c238238`.
- **Público.** `CrowdScale` conserva exactamente los valores de hoy en las etapas 1–8. De la 9 a la 16 crece de forma lineal: `0,98 + 0,0125 × (Número − 8)`. Así la final queda en 1,08, el mismo valor que tiene hoy, y la escala crece en todas las etapas con `0,9 × CrowdScale ≤ 1`.

## 4. Progreso guardado (`sc.career.camino`)

`CareerLadder.Version` pasa de 3 a **4**. Una victoria nueva guarda `4:` seguido de 16 marcas, las ganadas primero. `Restart()` sigue guardando `1:0`. Leer el progreso nunca reescribe la clave. Solo una victoria nueva guarda el formato 4. Las derrotas, las repeticiones y los partidos que no cuentan no cambian nada.

**Regla de migración (DELEGADA a Claude).** La última etapa ganada en el formato viejo conserva su estrella en su nueva posición, y todo lo anterior a ella queda ganado. Con esto no se pierde ninguna estrella, nadie pierde un capítulo completado, la etapa que estaba abierta sigue abierta y quien era campeón sigue siéndolo. El capítulo III nuevo queda por delante de quien solo había completado los capítulos I y II. Juega primero el capítulo nuevo, al mismo nivel Difícil que ya le tocaba.

| Formato leído | Ganadas en el formato | Ganadas en v4 |
|---|---|---|
| `1:N` (8 etapas) | 0 1 2 3 4 5 6 7 8 | 0 1 3 4 5 7 8 15 16 |
| `2:` + 8 marcas | 0 1 2 3 4 5 6 7 8 | 0 1 3 4 5 7 8 15 16 |
| `3:` + 11 marcas | 0 1 2 3 4 5 6 7 8 9 10 11 | 0 1 2 3 4 5 6 7 8 14 15 16 |
| `4:` + 16 marcas | 0…16 | sin cambio |

Los valores de `1:` y `2:` son la composición de la migración de #257 (v1/v2 → v3) con esta (v3 → v4). Se descartan y empiezan de cero los textos corruptos, las longitudes que no corresponden al formato (por ejemplo, `4:` con 11 marcas o `3:` con 16), los unos después de un cero y los caracteres que no sean dígitos.

## 5. Pantalla «Camino a Los Ángeles» (con `/frontend-design`)

Se mantiene el lenguaje visual aprobado: muro de yeso, tinta, placas de dos líneas, jefe en placa oscura con corona, subjefe con rombo, estrella al ganar y cabeceras de tinta con el color del capítulo. El único elemento nuevo que llama la atención es la franja del recorrido.

```
Camino a Los Ángeles                 (título fijo)
────
Etapa 9 de 16. Gana el partido…      (guía fija)
[▮▮▮▮ ▮▮▮▮ ▯··· ····]  ★ 8/16        (franja del recorrido, fija)
┌ lista con desplazamiento ──────┐
│ III  California  Noche…   0/4  │
│ 9. Abierto del Puerto · Long B │  ← al abrir, la etapa abierta
│    + consejo                   │     y la cabecera de su capítulo
│ 10. …                          │     quedan a la vista
└────────────────────────────────┘
[ Volver ] [ Empezar de nuevo ]      (pie fijo)
```

- **Franja del recorrido** (`career-meter`). Tiene 16 marcas en cuatro grupos sobre una cinta de tinta. Una marca ganada se pinta llena con el color de su capítulo, la abierta lleva contorno claro y una bloqueada se ve tenue. A la derecha hay una estrella y el conteo `career-progress`, `X/16`, en Barlow. Es una secuencia real (el recorrido), no un adorno.
- **Cabeceras de capítulo** (`career-chapter-N`). Muestran el numeral romano, el nombre, la cancha y `career-chapter-N-count`, con las ganadas del capítulo sobre 4. El color de cada capítulo es jade, coral, **magenta Pacífico (#FF5FA8, nuevo)** y cítrico. Lucho conserva el cítrico de su retrato.
- **Lista con desplazamiento** (`career-scroll`, `ScrollView` vertical sin barra y con toque limitado a los bordes). Contiene las cuatro cabeceras y las 16 placas. Ocupa el espacio que queda entre la franja y el pie, y el título, la guía, la franja y el pie quedan fijos. Al abrir la lista, el desplazamiento deja arriba la cabecera del capítulo de la etapa abierta, o de la final si ya se ganó todo, siempre dentro del rango posible. Así la placa abierta y su consejo quedan enteros a la vista.
- **Placas.** Miden 48 pt, o 64 pt con el consejo, para que el dedo tenga más espacio. El subjefe lleva un fondo bronce tenue además del rombo. El jefe conserva la placa oscura y la corona.
- **Retratos.** El capítulo III tiene un fondo propio, con horizonte del Pacífico, sol y palmeras. Nate lleva una cinta en la frente y Marcus una perilla. El capítulo IV conserva el horizonte con ventanas, el pelo de Lucho y la barba de Leo.

## 6. Criterios verificables

### Sin iPhone (EditMode y PlayMode)

1. Hay 16 etapas, con la tabla literal de §2. Son 4 capítulos de 4, con jefes en las etapas 4, 8, 12 y 16 y subjefes en la 3, 7, 11 y 15. Solo la 16 se juega al mejor de tres, y solo la 16 tiene sede en la Show Court. Las canchas son Barrio en las etapas 1–4, Cobre en las 5–8 y Noche en las 9–16.
2. Factores de §1 sobre `AimSigma` y `PowerSigma` únicamente. El resto de las etapas tiene la dificultad de su estilo, y `RallyParams.Hash` sigue en `188e3c238238`.
3. `CrowdScale` sigue la regla de §3: los valores de las etapas 1–8 son los de hoy y la 16 queda en 1,08.
4. La migración sigue la tabla de §4, en ida y vuelta. Una derrota o una repetición no cambian lo guardado. `Restart()` deja `1:0`, los textos corruptos empiezan de cero y `CareerProgress.Load()` no escribe la clave.
5. Los textos de torneo, consejo y capítulo existen en ambos idiomas, y también las frases de todos los jefes y subjefes. Los consejos respetan los topes de 46 caracteres y 300 u. Ningún texto nombra el año ni la marca olímpica.
6. Los carteles de presentación duran 2 s con subjefe y 4 s con jefe, y nombran el capítulo en el idioma elegido. La guía dice «Etapa N de 16», y la final dice que ganarla da el título.
7. En PlayMode, en todos los teléfonos simulados y en ambos idiomas, la lista es un `ScrollView` con las 16 placas y las 4 cabeceras, y muestra `X/16` y `n/4` por capítulo. Al abrirla, la placa de la etapa abierta y la cabecera de su capítulo se ven enteras dentro de la lista, y la lista queda dentro del área segura. Cada placa se puede desplazar hasta verse entera. El pie queda debajo de la lista.
   - **7 bis (revisión r1 de Codex).** Un dedo que arrastra más de 10 puntos sobre la placa de la etapa abierta nunca inicia la etapa: ni en el inicio de la lista, ni en su final, donde el desplazamiento no se mueve, ni en el medio. Un toque quieto sobre la misma placa sí la inicia. Se comprueba en SE y 16 Pro.
8. **Medición de la parte visible (DELEGADA a Claude).** `ZDeviceFixture.AssertFits` mide lo que va dentro de un `ScrollView` por la parte que se ve en su ventana: lo que el desplazamiento deja fuera no está en pantalla. No cambia ningún umbral. Ninguna capa que ya se medía tenía un `ScrollView`, así que su resultado no cambia. Las pruebas que exigían que todas las placas estuvieran a la vez dentro del área segura pasan a exigir que cada placa entre entera en la ventana al desplazarla. Con 16 placas eso es lo que pide el encargo, que la lista se pueda desplazar. El cambio queda declarado para la revisión.
9. Se conservan las pruebas existentes de flujo (siguiente etapa, revancha, premio, récord y reinicio) y de geometría del consejo, con los números de etapa nuevos.
10. Hay capturas de la lista (inicio, capítulo III abierto, final abierta y campeón, más la pregunta de reinicio) y de los carteles de los jefes nuevos, en 402×874 y 375×667 y en ES y EN. Están en `docs/validation/evidence/2026-12-21-camino-los-angeles-expansion/` y se revisaron a ojo.

### Con iPhone (pendiente con Rafael)

- Comprobar en el teléfono el desplazamiento con el dedo, el foco inicial y la legibilidad de la franja y del magenta del capítulo III.
- Comprobar que un toque breve sobre una placa abre la etapa y que arrastrar desplaza sin abrirla.
- Medir después la dificultad percibida de los capítulos III y IV.

## 7. Fuera de alcance

No hay cambios en la física P2, `ShotSolver`, `DefaultPreset.json`, `SimulationKey`, `RallyParams` ni sus hashes (§5 de AGENTS). Tampoco en el timing, E1, `scripts/*.sh` ni `scripts/device.env`. No hay compras integradas, publicidad ni SDK de terceros, y no cambia «Data Not Collected». El formato por defecto sigue siendo a 7 puntos, con 11 y al mejor de tres como opciones. Solo la final de la carrera se juega al mejor de tres.
