# Línea del rival en la placa de la etapa

15 dic 2026. Base `main` `59301ae7`, rama `sc/linea-rival-spec`. Solo spec: no hay código, RED, tests, builds ni instalaciones.

**Estado: pendiente de aprobación literal de Rafael.** Los criterios de §3, las líneas de §6 y las decisiones P de §7 los aprueba Rafael con un sí literal. Hoy no hay delegación para esta función. Escribió la spec Claude (Opus).

## 1. Contexto y alcance

**Pedido.** Rafael, 15 dic, 17:51 Chile, literal: «Perfecto. Avanza en esas mejoras.» Es la prioridad 4 de SC-Lead: «Una línea sobre el rival antes de cada etapa del Camino (ojo con ZCareerLayoutTests)». En Linear es [RAL-200](https://linear.app/rallyiq/issue/RAL-200), «Línea con el informe del rival en la placa de la etapa», y en [docs/roadmap.md](../../roadmap.md) aparece en la lista «En cola para después de la ronda de TestFlight». La idea es de SC-Creativo: antes de jugar una etapa, el jugador lee un consejo de squash real según el estilo del rival.

**Alcance.**

- Una línea de consejo por etapa (8 en total), en español y en inglés, en la placa de la etapa de la lista «Camino a Los Ángeles» (§2).
- Claves nuevas en `LocStrings.cs` y un acceso de solo lectura en `CareerLadder`/`CareerStage` que las lea.
- La vista de la línea en `FirstRunFlow` (lista del camino) y su estilo en `Hud.uss`.
- Tests nuevos de EditMode y PlayMode (§4).

**Fuera de alcance.**

- El comportamiento del rival: `RivalAi`, `RallyParams`, estilos, niveles, ruido y sus hashes (§5 de AGENTS). La línea describe lo que el rival ya hace y no lo cambia.
- La placa «vs» del inicio del partido (`RallyHud.VsPlate.cs`), la tarjeta de resultado y «Siguiente etapa».
- Una pantalla intermedia entre la fila y el partido. `PlayStage` sigue arrancando el partido directo desde la fila.
- Rivales de «Jugar», del Reto y de las prácticas, cuyo estilo sale de la semilla o del código, y no de una etapa.
- `RowText` y sus dos líneas, que fijan `CareerLadderTests` y `CoreEnglishTests`, no cambian.
- Métricas nuevas (`UserEvents`), arte nuevo, íconos y fuentes nuevas.
- La ficha de App Store y los textos de TestFlight, que son de Rafael (§7 de AGENTS).

## 2. Dónde va la línea

**La placa de la etapa** es la fila `career-stage-N` de la lista del camino: un `Button` con la clase `sc-career-stage`, que muestra `CareerLadder.RowText(i)` en dos líneas («4. Regional Metropolitano · Santiago» y «Feña Riquelme · Definidor · Media · Por jugar»). La spec del camino la llama así: «una placa por etapa con dos líneas» (`2026-12-11-camino-a-lima.md`, §4). En `Hud.uss` mide 50 px de alto, con 6 px de margen inferior, letra de 13 px y relleno `3px 10px 3px 14px`. Al tocarla, `PlayStage(i)` arranca el partido.

**Por qué importa el alto.** En el SE (375×667) el panel mide unos 430×765 u: `AppPanelSettings`, referencia 390×844, *match* 0,5. Sin recortes de área segura y con `MenuTop` 10 y `MenuBottom` 23, quedan unas 732 u útiles. Una estimación hecha leyendo el USS, **no medida en Unity**, da para la lista:

| Elemento | u aprox. |
|---|---|
| Borde superior, título y regla | ~104 |
| Línea guía (2 líneas) | ~50 |
| 8 placas de 50 + 6 | 448 |
| Pie: «Volver», o «Volver» y «Empezar de nuevo» | ~68 |
| Total, sin la pregunta | ~670 de 732 |
| Con la pregunta «¿Borrar tu avance del camino?» | ~700 de 732 |

Una tercera línea en las 8 placas (unas +17 u cada una, +136 en total) no cabe en el SE. Una tercera línea solo en la placa de la próxima etapa (unas +18 u) sí cabe según la estimación, pero con poco margen cuando también se ve la pregunta. La medición real es la de PlayMode (§3, criterios 8 a 10).

**Opciones (P1):**

- **A. Tercera línea solo en la placa de la próxima etapa** (`sc-career-stage--next`, la que ya tiene borde de tinta). Esa placa crece de 50 a unas 68 u (el valor lo fija la implementación) y las demás no cambian. La línea es un `Label` hijo de la placa, `career-stage-N-scout`, con `pickingMode` `Ignore`, para que tocarla sea tocar la placa. Va con `white-space: nowrap` y sin elipsis, así que `AssertFits` detecta solo si se corta. Con el camino completo (8 ganadas) no hay próxima etapa y no se ve ninguna línea. **Recomendada.**
- **B. Tercera línea en todas las placas abiertas o ganadas.** Con 7 ganadas, son 8 placas más altas: según la estimación no cabe en el SE sin achicar la letra o agregar desplazamiento. Cualquiera de los dos cambia el diseño de la lista y lo que hoy comprueba `ZCareerLayoutTests` (todas las filas a la vista sin desplazamiento). No recomendada.
- **C. En la línea guía** (`career-lead`): «Etapa 4 de 8. Volea a media altura: juégale globos al fondo.» en lugar de «Gana el partido para abrir la siguiente.». No cambia el alto, pero la línea queda lejos de la placa y se pierde la explicación de cómo se abre la siguiente etapa. Es la alternativa si A no cabe.
- **D. En la placa «vs» del inicio del partido.** Se ve mientras vuela el primer saque, cuando el jugador debe preparar la recepción. Además, cambia una pieza que filtra toques (`GesturePreview`, `VsPlateBlocksTouch`), cerca de la zona de gesto. No recomendada.

## 3. Criterios de aceptación

Los criterios valen para la opción A. Si Rafael elige otra opción en P1, se reescriben antes de implementar.

**Contenido**

1. Cada una de las 8 etapas tiene su línea en español y en inglés, en claves `career.scout.1` a `career.scout.8` de `LocStrings.cs`. Ninguna está vacía y `Loc.Has` es verdadero para las 16.
2. Los textos son literalmente los de §6, en los dos idiomas. Un test de EditMode los fija.
3. Ninguna línea pasa de 46 caracteres en ninguno de los dos idiomas (P8). Un test de EditMode lo comprueba.
4. Las líneas pasan el test que ya existe contra marcas protegidas (§8 de la spec del camino), sin cambiarlo.
5. `CareerLadder.RowText` no cambia. `CareerLadderTests` y `CoreEnglishTests` siguen en verde sin editarse.

**Comportamiento de la lista**

6. Con 0 a 7 etapas ganadas, la placa de la próxima etapa (`NextStage`) muestra `career-stage-N-scout` con la línea de esa etapa en el idioma activo. Ninguna otra placa muestra línea. Con 8 ganadas no se ve ninguna.
7. Tocar la línea arranca la etapa igual que tocar la placa (`PlayStage(i)`, misma métrica `career`). La línea no recibe toques propios.

**Layout**

8. En los 6 teléfonos de `ZDeviceFixture.Phones` (SE-375x667, Mini-375x812, Pro-402x874, ProMax-430x932, ProMax-440x956, iPhone16-393x852), con 0, 3, 6 y 7 etapas ganadas, en español y en inglés, `AssertFits("career-layer", …)` pasa. Así, la línea y la placa quedan dentro del área segura, la línea no se aplasta ni se corta, y las placas y botones no se solapan.
9. Lo mismo vale con la pregunta de «Empezar de nuevo» abierta y la línea a la vista (7 ganadas, `career-restart` tocado), en los 6 teléfonos y los dos idiomas. Es el caso más alto de la lista.
10. La línea queda entera dentro de su placa: su `worldBound` está contenido en el de `career-stage-N`, y la placa sigue midiendo 43,5 u o más.
11. `ZCareerLayoutTests` y `ZDeviceFixture` siguen en verde **sin cambiar ninguno de sus tests, umbrales ni márgenes** (43,5 u de botón, ±0,5 u de área segura, +1,5 u de corte de texto, alto ≥ tamaño de letra). Los casos nuevos de 8 y 9 van en tests nuevos (en el mismo archivo o en `ZCareerScoutTests`), no como `[Values]` agregados a tests existentes.

**Puertas**

12. Puertas completas sobre el head exacto, integrado con `main`, antes de fusionar: EditMode y PlayMode completos y `check-release`. No aplica AutoQA, porque no toca timing, gesto ni contrato (§3 de AGENTS).
13. No cambia ningún hash de §5 de AGENTS. `RallyParams`, `DefaultPreset.json` y SimulationKey no se tocan.

## 4. Qué se prueba sin iPhone y qué necesita iPhone

**Sin iPhone, en el Mac de Rafael con `scripts/test.sh`:**

- EditMode: criterios 1 a 5 (claves, textos literales en ES/EN, largo, marcas, `RowText` sin cambios).
- PlayMode: criterios 6 a 11 en los 6 tamaños simulados de `ZDeviceFixture`, incluido el SE (375×667), que nadie tiene físicamente.
- `check-release`, criterio 12.

**Necesita iPhone** (una build de TestFlight, §8 de AGENTS; Rafael tiene un iPhone 16 Pro):

- Que la línea se lea bien a 13 px y que se vea como parte de la placa y no como un botón aparte.
- Que el consejo se sienta verdadero al jugar la etapa: si al seguirlo el partido se vuelve más fácil o, al menos, más entendible. Esto no lo mide ningún test. Lo juzga Rafael.
- El SE y el Mini no se pueden ver en el teléfono: quedan cubiertos solo por PlayMode.

## 5. Reglas de AGENTS.md que aplican

- **§3 TDD.** RED válido por aserción, guardado antes de implementar, y luego GREEN con `scripts/test.sh editmode|playmode [filtro]`. Cero tests, un XML viejo, errores CS o `NotEvaluated` no cuentan como aprobado.
- **§3 Criterios.** No se cambian umbrales ni criterios para que algo pase, tampoco los de `ZDeviceFixture` ni los de `ZCareerLayoutTests` (criterio 11). Si el SE no da con la opción A, se registra, se detiene el trabajo y se lleva a Rafael. No se achica nada por cuenta propia para obtener un Pass.
- **§3 Un solo Unity**, con el lock `/Users/rafaallendes/sc-unity.lock`.
- **§3 Idiomas.** Código, identificadores y commits en inglés; documentación en español.
- **§3/§4.** No se toca física, timing, contrato, reloj, `DefaultPreset.json`, SimulationKey ni `RallyParams`.
- **§2 Autoría.** Desde el 13 dic implementa un subagente de Claude (Sonnet) y revisa Opus, y esa revisión **no es independiente**: se declara en la PR. Sin Codex.
- **§2 Incremento.** Una rama y una PR, con commits pequeños. La fusión sigue las reglas de §2: head exacto, merge commit, `--match-head-commit`.
- **§2 Decisiones.** El sí de Rafael a esta spec se cita literal en la PR y en el [registro](../../reviews/2026-11-18-po-approvals.md). Lo que Claude decida después sin delegación no se presenta como un sí de Rafael.
- **§2 Defectos.** Ante un defecto o una sorpresa se registra y se detiene el trabajo. Una repetición única de PlayMode solo se hace con autorización expresa, y se registra.
- **§8.** Rafael lo prueba por TestFlight. No hay instalación por cable: el perfil gratuito vence el 16 dic.

## 6. Las 8 líneas

**Qué hace cada estilo en el código** (`RivalAi.cs`, `RallyParams.cs`, valores por defecto en `main` `59301ae7`). Un estilo cambia solo cómo elige el rival: nunca su velocidad, su alcance, la física ni las reglas (comentario de `RallyParams`, spec 11.2). Por eso ninguna línea dice que un rival corre más o se cansa menos. La idea de SC-Creativo «Corre todo» queda descartada por eso.

| | Fondista | Definidor | Completo |
|---|---|---|---|
| Espera tras la T (`WaitBehindT`) | 0,5 m, la más atrás | 0, en la T | 0,2 m |
| Peso del golpe largo | 1,2, el más alto | 0,5 | 1,0 |
| Aversión al riesgo | 1,6, la más alta | 0,6, la más baja | 1,1 |
| Corto (drop) | Solo con el rival atrás (`DropZoneAhead` −∞) | Peso 1,6; abierto si pega hasta 1 m tras la T; bono de ataque 0,8 + 0,4·adelante | Peso 1,1; abierto delante de la T; bono de ataque 1·adelante |
| Volea | La evita (sesgo −1) | La busca (sesgo +0,8, ventana mínima 0,05 s) | Solo si gana tiempo (sesgo −0,8, robo 0,6) |
| Se pone a la defensiva con margen de | 0,12 s | 0,06 s (aguanta atacando) | 0,12 s |
| Saque | 75 % globo | 75 % drive | 50/50 |
| Ruido (k) Fácil / Media / Difícil | 1,5 / 1,75 / 2,5 | 1,25 / 1 / 1 | 1,5 / 1,5 / 1,25 |

**Lo que agregaron #217, #223 y #231.**

- Los **tipos de jugador** (#217, #223: `PlayerTraits`, `PlayerCatalog`) cambian solo al humano: velocidad, resistencia, potencia y control. No prohíben ningún golpe, así que la línea no cambia con el tipo elegido (P6). Ojo: tres tipos del humano se llaman igual que los estilos del rival (Fondista, Definidor, Completo). Por eso ninguna línea nombra un estilo; la placa ya lo dice.
- **#231** suma dos cosas:
  - **Globo defensivo profundo:** bajo presión, el rival solo elige golpes al frontis que botan a 7 m o más. Está en **Fácil y Media** (`DefenseDeepLobHard` 0).
  - **Recuperación más atrás:** el rival lee si el humano juega largo y, tras su propio golpe profundo, espera más atrás. Está en los **tres niveles** (`RivalFollowEasy` 1, `RivalFollowHard` 1).

  El encargo lo describía como «en Fácil y Medio»; eso vale solo para el globo. La línea 5 usa la recuperación, que también existe en Fácil. Ninguna línea promete que un rival de Difícil defienda corto.
- **Medición de referencia** (`docs/reviews/2026-12-11-rival-alcanza.md`, Media, 100 partidos, bots del humano, % de puntos del humano con la pila): contra el juego corto, Fondista 52,1, Completo 36,7 y Definidor 13,9. Con largos al fondo: 88,9, 90,0 y 86,0. Es evidencia de bots, no de personas, pero apoya «corto contra el Fondista» y «largo contra el Definidor».

**Nivel.** La temperatura de elección baja de 1,2 en Fácil a 0,6 en Media y 0,3 en Difícil: en Fácil el estilo se nota menos y en Difícil se nota más. Las líneas de Fácil dan el consejo base, las de Media agregan un matiz y las de Difícil hablan de precisión o de riesgo. Ninguna da cifras.

**Vocabulario.** Se usan las palabras que el juego ya usa: «largo/corto» y «deep/short» (resumen), «globo» y «lob», «volea» y «volley», «la T» y «the T». No se usa «drop», que no aparece en los textos del juego (P7). Español neutro con «tú», sin voseo ni chilenismos. En inglés, «him», porque los 8 rivales son personajes masculinos inventados.

| Etapa | Rival · estilo · nivel | Español | Inglés | Por qué es verdad en el código |
|---|---|---|---|---|
| 1 | Checho Valdivia · Fondista · Fácil | Espera lejos de la T: tírale una corta. | Waits far behind the T: play it short. | Espera 0,5 m tras la T, la espera más atrás; casi no volea. |
| 2 | Nico Araneda · Definidor · Fácil | Vive en la T y ataca lo corto: juega largo. | Lives on the T and attacks short: go deep. | Espera en la T; el corto le abre su ataque (peso 1,6 y bono 0,8). |
| 3 | Pancho Sanhueza · Completo · Fácil | De todo un poco: mantenlo detrás de la T. | A bit of everything: keep him behind the T. | Pesos intermedios; su ataque crece cuanto más adelante de la T pega. |
| 4 | Feña Riquelme · Definidor · Media | Volea a media altura: juégale globos al fondo. | Volleys at mid height: lob him deep. | Busca la volea (sesgo +0,8). Solo volea si la pelota pasa a su alcance: un globo alto le da menos ocasiones (razonamiento, no medido). |
| 5 | Facu Giménez · Fondista · Media | Lee tus largos y se va atrás: juega corto. | Reads your deep game and drops back: go short. | `RivalFollow*`: si lee que juegas largo, espera hasta 1,5 m más atrás. |
| 6 | Cote Errázuriz · Completo · Media | Delante de la T te ataca: tenlo en el fondo. | In front of the T he attacks: keep him deep. | Bono de ataque 1·adelante; su corto solo se abre delante de la T. |
| 7 | Juanca Villacís · Definidor · Difícil | Arriesga y casi no falla: no le dejes cortas. | Takes risks and rarely misses: nothing short. | Aversión al riesgo 0,6; en Difícil, ruido k 1, el rival más preciso del camino. |
| 8 | Lucho Paredes · Completo · Difícil | Volea si gana tiempo: juégale alto y largo. | Steals time on the volley: play high and deep. | Volea cuando le roba tiempo al bote (robo 0,6); si no, la evita (sesgo −0,8). Que alto y largo le quite voleas es razonamiento, no medición. |

Largos: español 39, 43, 41, 46, 42, 44, 45, 43; inglés 38, 42, 43, 36, 46, 44, 45, 46. Todos caben en el tope de 46 (P8).

**Estilo repetido (P2).** Fondista aparece 2 veces y Definidor y Completo, 3 cada uno. Se propone variar la línea en cada etapa: el núcleo del consejo es el mismo por estilo (corto contra el Fondista; largo o alto contra el Definidor y el Completo) y cada etapa suma un matiz. Así, quien avanza lee algo nuevo en cada placa.

## 7. Decisiones P

- **P1. Ubicación.** A, tercera línea solo en la placa de la próxima etapa (§2). **Recomendación: A.** C queda como alternativa si A no cabe en el SE, y se vuelve a Rafael antes de cambiar.
- **P2. Estilo repetido.** Variar la línea por etapa o repetirla por estilo. **Recomendación: variar** (8 líneas distintas, mismo núcleo por estilo, §6).
- **P3. Matiz por nivel.** Que el nivel cambie solo el matiz del texto, sin cifras ni nombres de nivel en la línea (la placa ya dice el nivel). **Recomendación: sí.**
- **P4. Etapas ganadas y camino completo.** Con la opción A, quien repite una etapa ganada no ve su línea, y con 8 ganadas no se ve ninguna. **Recomendación: aceptarlo** en esta versión; mostrarla también en las ganadas es la opción B y no cabe en el SE.
- **P5. Aspecto.** Misma letra de la placa (13 px), en un color de tinta más suave que las dos líneas de arriba, sin ícono ni comillas. **Recomendación: así**, con el color exacto elegido entre las variables que ya existen en `Hud.uss` (sin colores nuevos).
- **P6. Tipo de jugador.** La línea no depende del tipo de jugador elegido. **Recomendación: sí**, porque los tipos no prohíben golpes y una línea por combinación multiplica los textos por 4.
- **P7. Vocabulario.** «corta/corto», «largo», «globo», «volea» y «la T», y en inglés «short», «deep», «lob», «volley» y «the T», sin «drop». **Recomendación: sí**, porque son las palabras que el juego ya enseña.
- **P8. Tope de largo.** 46 caracteres por línea y por idioma, como test de EditMode, además del control de corte de PlayMode. **Recomendación: sí.** Sale de unas 354 u de ancho de texto en la placa del SE con borde de 2 px, en Rubik a 13 px; es una estimación, y el control real es el de PlayMode.
- **P9. Las 8 líneas de §6**, tal como están, en los dos idiomas. **Recomendación: aprobarlas**, o corregirlas aquí antes de implementar, porque el criterio 2 las fija literalmente.

## 8. Estado

**Pendiente de aprobación literal de Rafael.** Sin su sí a P1–P9 y a los criterios de §3 no se escribe RED ni código.
