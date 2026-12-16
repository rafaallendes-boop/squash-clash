# Línea del rival en la placa de la etapa

15 dic 2026. Base `main` `59301ae7`, rama `sc/linea-rival-spec`. Solo spec: no hay código, RED, tests, builds ni instalaciones.

**Estado: aprobada por Rafael** el 15 dic 2026 a las 19:33 (hora de Chile), en la tarjeta de pregunta del chat de SC-Lead, en forma literal: «Sí, apruebo todo tal como está». El head aprobado es `13d47836`; el detalle está en §10. Escribió la spec Claude (Opus). La revisó Codex en solo lectura, en cinco rondas, todas con CAMBIOS SOLICITADOS; los cambios de cada ronda están en §9.

**Enmienda del 15 dic** (criterios 8 y 11, §10): con la pregunta de reinicio abierta, el consejo se oculta. La decidió Rafael después de que el GREEN de PlayMode fallara.

## 1. Contexto y alcance

**Pedido.** Rafael, 15 dic, 17:51 Chile, literal: «Perfecto. Avanza en esas mejoras.» Es la prioridad 4 de SC-Lead: «Una línea sobre el rival antes de cada etapa del Camino (ojo con ZCareerLayoutTests)». En Linear es [RAL-200](https://linear.app/rallyiq/issue/RAL-200), «Línea con el informe del rival en la placa de la etapa», y en [docs/roadmap.md](../../roadmap.md) está en la lista «En cola para después de la ronda de TestFlight». La idea es de SC-Creativo: antes de jugar una etapa, el jugador lee un consejo de squash real según el estilo del rival.

**Alcance.**

- Una línea de consejo por etapa (8 en total), en español y en inglés, en la placa de la etapa de la lista «Camino a Los Ángeles» (§2).
- Claves nuevas en `LocStrings.cs` y un acceso de solo lectura en `CareerLadder`/`CareerStage` que las lea.
- La vista de la línea en `FirstRunFlow` (lista del camino) y su estilo en `Hud.uss`.
- Tests nuevos de EditMode y PlayMode (§3, §4).

**Fuera de alcance.**

- El comportamiento del rival: `RivalAi`, `RallyParams`, estilos, niveles, ruido y sus hashes (§5 de AGENTS). La línea describe lo que el rival ya hace y no lo cambia.
- La placa «vs» del inicio del partido (`RallyHud.VsPlate.cs`) y la tarjeta de resultado, «Siguiente etapa» incluida (P4).
- Una pantalla intermedia entre la fila y el partido. El toque en la placa sigue el flujo de hoy: `PlayStage`, con el tutorial y la primera elección de jugador cuando tocan (criterio 7).
- Rivales de «Jugar», del Reto y de las prácticas, cuyo estilo sale de la semilla o del código, y no de una etapa.
- `RowText` y sus dos líneas, que fijan `CareerLadderTests` y `CoreEnglishTests`, no cambian.
- Métricas nuevas (`UserEvents`), arte nuevo, íconos y fuentes nuevas.
- La ficha de App Store y los textos de TestFlight, que son de Rafael (§7 de AGENTS).

## 2. Dónde va la línea

**La placa de la etapa** es la fila `career-stage-N` de la lista del camino: un `Button` con la clase `sc-career-stage`, que muestra `CareerLadder.RowText(i)` en dos líneas («4. Regional Metropolitano · Santiago» y «Feña Riquelme · Definidor · Media · Por jugar»). La spec del camino la llama así: «una placa por etapa con dos líneas» (`2026-12-11-camino-a-lima.md`, §4). En `Hud.uss` mide 50 px de alto, con 6 px de margen inferior, letra de 13 px, relleno `3px 10px 3px 14px` y texto centrado en vertical (`middle-left`). Al tocarla, `PlayStage(i)` arranca el flujo de la etapa. La próxima etapa por jugar ya se marca con `sc-career-stage--next`.

**Por qué importa el alto.** En el SE (375×667) el panel mide unas 428×761 u con el escalado del proyecto (`AppPanelSettings`, referencia 390×844, *match* 0,5; cifra de la revisión de Codex, §9). `SafeAreaLayout.Fit` pone arriba `max(MinTop 12, inset) + MenuTop 10` y abajo `inset + MenuBottom 23`. Así quedan unas **716 u útiles**: el SE es el panel **más bajo**. Los más cercanos, por la misma cuenta, son el iPhone16 y el Pro (~720 u); el Mini da ~724 u. No es el más angosto: los otros cinco teléfonos tienen casi la proporción de la referencia y miden unas **389–390 u de ancho**, contra ~428 u del SE (§9, rondas 2 y 3). Por eso el ancho se prueba en los paneles de ~389 u (criterio 11). Una estimación hecha leyendo el USS, **no medida en Unity**, da para la lista:

| Elemento | u aprox. |
|---|---|
| Borde superior, título y regla | ~104 |
| Línea guía (2 líneas) | ~50 |
| 8 placas de 50 + 6 | 448 |
| Pie: «Volver», o «Volver» y «Empezar de nuevo» | ~68 |
| Total, sin la pregunta | ~670 de 716 |
| Con la pregunta «¿Borrar tu avance del camino?» | ~700 de 716 |
| Con la pregunta y una placa con consejo (+~18) | **~718 de 716** |

Una tercera línea en las 8 placas (unas +136 u) no cabe en el SE. Una tercera línea solo en la placa de la próxima etapa cabe con la pregunta cerrada (~688). Con la pregunta abierta queda justo en el límite, o 2 u por encima, según la estimación. Solo PlayMode lo decide (criterios 8 a 11). Si no cabe, se registra, se detiene el trabajo y se lleva a Rafael (§5). No se achica nada por cuenta propia.

**Lo que mostró PlayMode (enmienda del 15 dic, §10).** Con la pregunta abierta y el consejo a la vista, la pregunta quedó sobre la última placa en el SE, el Mini, el Pro y el iPhone16. Rafael decidió ocultar el consejo mientras la pregunta está abierta: la placa vuelve a su alto de hoy y la lista queda como hoy. Con la pregunta cerrada no cambia nada.

**Opciones (P1):**

- **A. Tercera línea solo en la placa de la próxima etapa** (`sc-career-stage--next`). Esa placa crece de 50 a unas 68 u (el valor lo fija la implementación) y las demás no cambian. El consejo va en un `Label` hijo de la placa, `career-stage-N-scout`, con `pickingMode` `Ignore` para que tocarlo sea tocar la placa (criterio 7). Va con `white-space: nowrap` y sin elipsis. Como hoy el texto del botón se centra en vertical, la implementación tiene que reservarle a las dos líneas originales su propia zona encima del consejo: por ejemplo, con relleno inferior o con las dos líneas en un `Label` propio. Los criterios 9 y 10 comprueban que no se pisen; el 9 compara el área de contenido de esa zona, no su borde exterior, así que las dos variantes valen. Con el camino completo (8 ganadas) no hay próxima etapa y no se ve ningún consejo. Con la pregunta de reinicio abierta el consejo se oculta (enmienda del 15 dic, criterio 8). **Recomendada**, con el encaje del SE pendiente de PlayMode.
- **B. Tercera línea en todas las placas abiertas o ganadas.** No cabe en el SE sin achicar la letra o agregar desplazamiento, y cualquiera de los dos cambia el diseño de la lista y lo que hoy comprueba `ZCareerLayoutTests` (todas las filas a la vista, sin desplazamiento). No recomendada.
- **C. En la línea guía** (`career-lead`): «Etapa 4 de 8. Busca la volea: juégale globos altos al fondo.» en lugar de «Gana el partido para abrir la siguiente.». No cambia el alto, pero el consejo queda lejos de la placa y se pierde la explicación de cómo se abre la siguiente etapa. Es la alternativa si A no cabe, siempre con un nuevo sí de Rafael.
- **D. En la placa «vs» del inicio del partido.** Se ve mientras vuela el primer saque, cuando el jugador tiene que preparar la recepción. Además, cambia una pieza que filtra toques (`GesturePreview`, `VsPlateBlocksTouch`), cerca de la zona de gesto. No recomendada.

## 3. Criterios de aceptación

Valen para la opción A. Si Rafael elige otra opción en P1, se reescriben antes de implementar. Los criterios 6 a 12 van en tests **nuevos** de PlayMode (en `ZCareerLayoutTests.cs` o en un `ZCareerScoutTests.cs` nuevo), nunca como `[Values]` agregados a tests existentes.

**Contenido (EditMode)**

1. Cada una de las 8 etapas tiene su consejo en las claves `career.scout.1` a `career.scout.8` de `LocStrings.cs`. Para las 8, `Loc.Has(clave, Language.Spanish)` y `Loc.Has(clave, Language.English)` son verdaderos, y `Loc.Get(clave, idioma)` no está vacío.
2. Los textos son literalmente los de §6, en los dos idiomas.
3. Ningún consejo pasa de 46 caracteres en ninguno de los dos idiomas (tope editorial, P8). Además, medido con las métricas de `Rubik-Bold SDF` a 13 px (avance de cada glifo × 13 / `pointSize`; el asset no tiene pares de kerning), ninguno pasa de 300 u (tope de ancho, P8). Se mide con Bold aunque el consejo use Regular, porque es la peor fuente posible si hereda la de la placa.
4. Los consejos pasan el test que ya existe contra marcas protegidas (§8 de la spec del camino), sin cambiarlo.
5. `CareerLadder.RowText` no cambia. `CareerLadderTests` y `CoreEnglishTests` siguen en verde sin editarse.

**Comportamiento de la lista (PlayMode)**

6. Con 0 a 7 etapas ganadas, la placa de la próxima etapa (`NextStage`) muestra `career-stage-N-scout` con el consejo de esa etapa en el idioma activo. Ninguna otra placa muestra consejo. Con 8 ganadas no se ve ninguno.
7. **Tocar el consejo es tocar la placa, con el flujo real.**
   - El test toca en el centro del `worldBound` de `career-stage-N-scout` a través del panel, con un toque que pasa por el *picking* (por ejemplo, `PointerDown`/`PointerUp` enviados al panel en esas coordenadas). No sirve el `Click` del fixture, que manda un `NavigationSubmitEvent` directo al botón y se salta esa comprobación.
   - El panel debe resolver ese punto a la placa `career-stage-N`: el elemento elegido es la placa o un descendiente cuyo `Button` más cercano es la placa.
   - El toque registra una sola vez el mismo evento que hoy, pantalla `career` y control `career-stage-N` (helper `Add` de `FirstRunFlow`), y sigue el mismo camino que `PlayStage(i)`. Se prueba en tres casos:
     - **(a) Tutorial sin ver:** vuelve al menú y abre el tutorial con esa etapa pendiente, como hoy.
     - **(b) Tutorial visto y jugador sin confirmar:** abre la elección de jugador (`ShowPlayer`) antes del partido.
     - **(c) Los dos hechos:** arranca el partido de esa etapa con su nivel y su estilo (`CareerStagePlaying` = i).

**Layout (PlayMode)**

8. **Matriz completa.** Los 6 teléfonos de `ZDeviceFixture.Phones` (SE-375x667, Mini-375x812, Pro-402x874, ProMax-430x932, ProMax-440x956, iPhone16-393x852), con 0, 3, 6 y 7 etapas ganadas, en español y en inglés, con la pregunta de «Empezar de nuevo» cerrada y abierta (abierta solo cuando hay alguna ganada). En cada caso:
   - `AssertFits("career-layer", …)` pasa.
   - Además, el test comprueba explícitamente que se ven (`Shown`) y están dentro del área segura: `career-title`, `career-lead`, las 8 placas, el consejo `career-stage-N-scout` de la próxima etapa (`NextStage`) **con la pregunta cerrada**, y el pie que corresponda («Volver», «Empezar de nuevo», o la pregunta con «Sí, empezar de nuevo» y «Cancelar»). `AssertFits` solo revisa lo visible y solo detecta solapes entre botones, así que no basta para esto.
   - **El consejo se ve en todos los casos de la matriz con la pregunta cerrada**: como la matriz usa 0, 3, 6 y 7 ganadas, siempre hay próxima etapa. Hace falta porque un consejo con `visibility: hidden` conserva su geometría: pasaría las medidas del criterio 10 mientras `AssertFits` lo omite. Va solo en los tests nuevos.
   - **Con la pregunta abierta, el consejo se oculta** (enmienda del 15 dic, §10). `career-stage-N-scout` de `NextStage` no se ve (`Shown` falso), y la placa vuelve a su alto de hoy. Para comprobarlo, la placa de la próxima etapa se compara consigo misma: su alto con la pregunta abierta es igual al alto de esa misma placa sin consejo, en el mismo teléfono, idioma, lugar de la lista y avance (±0,5 u). La referencia es la misma placa tal como se ve hoy, sin esta función: sin el `Label` del consejo y sin la clase que la hace más alta. Se obtiene en ese mismo caso y no debe pasar por el ocultamiento que se prueba, porque entonces la comparación no probaría nada. Cómo se arma la referencia lo decide la implementación (enmienda 2 del 15 dic, §10). Al cerrar la pregunta con «Cancelar», el consejo vuelve a verse y valen las comprobaciones de la pregunta cerrada; el test lo comprueba al menos una vez, abriendo y cancelando la pregunta.
   - **El pie queda debajo de la última placa.** Con la pregunta abierta (y por tanto con el consejo oculto, aunque haya entre 1 y 7 ganadas), el borde superior del `worldBound` de `career-restart-confirm` queda en o bajo el borde inferior del de `career-stage-8` (−0,5 u). Con la pregunta cerrada y alguna ganada, lo mismo con `career-restart`. Es la misma comprobación y el mismo margen que ya usa `CareerList_WithRestartAndItsQuestion_FitsInsideTheSafeArea`, que la hace con 8 ganadas, cuando no hay consejo. Hace falta porque la pregunta es un `Label` y `AssertFits` no ve sus solapes con una placa. Va en los tests nuevos y vale en toda la matriz; el test existente no se toca (criterio 12).
9. **Las dos líneas originales se leen completas, en dos renglones y sin pisarse.** Llamamos «zona» al elemento que dibuja `RowText` en la placa: la propia placa o un `Label` hijo, según la implementación. Su «área de contenido» es su `contentRect`, sin relleno ni borde: es donde se dibuja el texto. En la placa con consejo:
   - El texto visible de la zona es exactamente `RowText(i)` en el idioma activo, y la zona resuelve `white-space: normal`, como hoy la placa.
   - **Ningún renglón se parte.** Se mide `RowText(i)` dos veces con `MeasureTextSize`, que usa la fuente y el tamaño que resuelve la zona:
     - sin límite de ancho: ancho `0` con `MeasureMode.Undefined` y alto `0` con `MeasureMode.Undefined`, lo que da el alto de los dos renglones;
     - con el ancho del área de contenido: ancho `contentRect.width` con `MeasureMode.Exactly` y alto `0` con `MeasureMode.Undefined`, que reproduce el ajuste de línea de la zona.

     En las dos medidas el alto va con `MeasureMode.Undefined`, para que Unity calcule el alto del texto en vez de devolver uno fijado.

     Los dos altos coinciden (±0,5 u). Si un renglón no cabe en el ancho real, el ajuste lo parte y la segunda medida suma un renglón entero. Este punto no usa holgura de ancho: con +1,5 u, un renglón 1 u más ancho que la zona pasaría aunque la placa lo parta. `AssertFits` y sus márgenes no cambian (criterio 12).
   - El alto del área de contenido es al menos el alto medido con el ancho de la zona.
   - **Sin pisarse.** Se comparan el área de contenido de la zona y el `worldBound` del consejo, ambos en coordenadas del panel (el `contentRect` se pasa al panel con `LocalToWorld`). El borde inferior del área de contenido queda en o sobre el borde superior del consejo (±0,5 u). Se compara el área reservada a `RowText` y no el borde exterior de la zona. Si la zona es la propia placa y el consejo va en su relleno inferior, el borde de la placa queda debajo del consejo aunque los textos no se toquen.
   - Las placas sin consejo cumplen los tres primeros puntos. Si alguna falla sin que esta función la haya cambiado, es un problema previo (ver §6, «Ancho»): se registra, se detiene el trabajo y se lleva a Rafael, sin tocar `RowText` ni la placa por cuenta propia.
10. **El consejo queda entero dentro de su placa y debajo de las dos líneas.**
    - Su `worldBound` está contenido en el de `career-stage-N`.
    - Su texto es exactamente el consejo de esa etapa en el idioma activo.
    - **Ancho:** medido sin límite (ancho y alto con `MeasureMode.Undefined`, como en `AssertFits`), cabe en su ancho de contenido más 1,5 u. `AssertFits` lo comprueba solo si el `Label` es `nowrap` sin elipsis; el test lo comprueba también de forma directa.
    - **Alto:** su alto de contenido es al menos el alto medido del texto. `AssertFits` solo exige el tamaño de letra.
    - La placa sigue midiendo 43,5 u o más.
11. **Las 8 frases en los dos idiomas, en el panel más angosto y en el más bajo.** Para cada etapa i (con i−1 ganadas, así que i es la próxima) y en los dos idiomas:
    - En los **5 teléfonos de ~389–390 u de ancho** (Mini, Pro, los dos ProMax e iPhone16), con la pregunta cerrada, pasan los criterios 8, 9 y 10: 80 casos.
    - En el **SE**, el más bajo, con la pregunta cerrada, pasan los criterios 8, 9 y 10: 16 casos.
    - En el **SE**, cuando i > 1, con la pregunta abierta: 14 casos. Pasa el criterio 8 en su forma con la pregunta abierta: el consejo no se ve, la placa vuelve a su alto de hoy (comparada consigo misma sin consejo, ±0,5 u) y la pregunta queda debajo de la última placa, con el mismo margen. Del criterio 9 siguen valiendo, en las 8 placas y como en la versión aprobada, los tres puntos que no dependen del consejo: el texto visible de la zona es exactamente su `RowText` y resuelve `white-space: normal`, ningún renglón se parte (los dos altos medidos coinciden, ±0,5 u) y el alto del área de contenido es al menos el alto medido con el ancho de la zona. Si una placa falla sin que esta función la haya cambiado, se procede como dice el último punto del criterio 9. Solo dejan de aplicar las partes que miden el consejo, porque está oculto (enmienda del 15 dic, §10): el punto «Sin pisarse» del criterio 9 y el criterio 10 entero.

    Para no arrancar la escena en cada caso, los casos de un mismo teléfono, idioma y estado de la pregunta pueden agruparse en un solo arranque, cambiando el avance y volviendo a abrir la lista.
12. `ZCareerLayoutTests` y `ZDeviceFixture` siguen en verde **sin cambiar ninguno de sus tests, umbrales ni márgenes**: 43,5 u de botón, ±0,5 u de área segura, +1,5 u de corte de texto y alto ≥ tamaño de letra.

**Puertas**

13. Puertas completas sobre el head exacto, integrado con `main`, antes de fusionar: EditMode y PlayMode completos y `check-release`. No aplica AutoQA, porque no toca timing, gesto ni contrato (§3 de AGENTS).
14. No cambia ningún hash de §5 de AGENTS. Se comprueba en las puertas del Mac: el diff no toca `RallyParams.cs`, `DefaultPreset.json` ni SimulationKey, y el EditMode completo, que incluye los tests que fijan esos hashes (`RivalAiTests`, `ServeReceptionMarginTests`, `ServeTests`), queda en verde.

## 4. Qué se prueba sin iPhone y qué necesita iPhone

**Sin iPhone, en el Mac de Rafael con `scripts/test.sh` y `scripts/check-release.sh`:**

- EditMode: criterios 1 a 5, y la parte de hashes del criterio 14.
- PlayMode: criterios 6 a 12, en los 6 tamaños simulados de `ZDeviceFixture`, incluido el SE (375×667), que nadie tiene físicamente.
- `check-release`, criterio 13.

**Necesita iPhone** (una build de TestFlight, §8 de AGENTS; Rafael tiene un iPhone 16 Pro):

- Que el consejo se lea bien a 13 px y que se vea como parte de la placa, y no como un botón aparte.
- Que el consejo se sienta verdadero al jugar la etapa: si seguirlo hace el partido más fácil o, al menos, más entendible. Ningún test lo mide; lo juzga Rafael. La eficacia de los consejos tácticos de §6 (globos altos y largos contra el Definidor y el Completo) queda por observar ahí.
- El SE y el Mini no se pueden ver en el teléfono: los cubre solo PlayMode.

**Cuándo (P10).** La lectura y la utilidad en el iPhone se revisan **después de fusionar**, en la siguiente build de TestFlight, y quedan como pendiente en el roadmap hasta que Rafael las vea. No bloquean la fusión, que exige los criterios 1 a 14. Es la práctica de #223 y #226.

## 5. Reglas de AGENTS.md que aplican

- **§3 TDD.** RED válido por aserción, guardado antes de implementar, y luego GREEN con `scripts/test.sh editmode|playmode [filtro]`. Cero tests, un XML viejo, errores CS o `NotEvaluated` no cuentan como aprobado.
- **§3 Criterios.** No se cambian umbrales ni criterios para que algo pase, tampoco los de `ZDeviceFixture` ni los de `ZCareerLayoutTests` (criterio 12). Si el SE no da con la opción A, se registra, se detiene el trabajo y se lleva a Rafael.
- **§3 Un solo Unity**, con el lock `/Users/rafaallendes/sc-unity.lock`.
- **§3 Idiomas.** Código, identificadores y commits en inglés; documentación en español.
- **§3/§4.** No se toca física, timing, contrato, reloj, `DefaultPreset.json`, SimulationKey ni `RallyParams`.
- **§2 Autoría.** Desde el 13 dic implementa un subagente de Claude (Sonnet) y revisa Opus, y esa revisión **no es independiente**: se declara en la PR. Si se usa Codex para una revisión cruzada, como en esta spec, se declara.
- **§2 Incremento.** Una rama y una PR, con commits pequeños. La fusión sigue las reglas de §2: head exacto, merge commit, `--match-head-commit`.
- **§2 Decisiones.** El sí de Rafael a esta spec se cita literal en la PR y en el [registro](../../reviews/2026-11-18-po-approvals.md). Lo que Claude decida después sin delegación no se presenta como un sí de Rafael.
- **§2 Defectos y repeticiones.** Ante un defecto o una sorpresa se registra y se detiene el trabajo. Una repetición única de PlayMode solo se hace con autorización expresa, y se registra. Excepción de §3: si la prueba (a) de `ZReplayRecorderTests` falla en un PlayMode completo, cuenta como fallo. No se declara verde ni se repite para obtener un Pass (decisión del PO del 6 dic).
- **§8.** Rafael lo prueba por TestFlight. No hay instalación por cable: el perfil gratuito vence el 16 dic.

## 6. Las 8 líneas

**Qué hace cada estilo en el código.** Valores por defecto de `RallyParams` en `main` `59301ae7`, con «Saque nuevo» y «Dos paredes» encendidos, como en §5 de AGENTS; lógica en `RivalAi.cs`. Un estilo cambia solo cómo elige el rival: nunca su velocidad, su alcance, la física ni las reglas (comentario de `RallyParams`, spec 11.2). Por eso ninguna línea dice que un rival corre más o se cansa menos, y la idea de SC-Creativo «Corre todo» queda descartada.

El rival elige por **utilidad**: suma pesos y bonos, resta penalizaciones y sortea con una temperatura. Casi todo lo de abajo son **preferencias**, no reglas: un golpe penalizado puede salir igual.

| | Fondista | Definidor | Completo |
|---|---|---|---|
| Espera tras la T (`WaitBehindT`) | 0,5 m, la más atrás | 0, en la T | 0,2 m |
| Peso del golpe largo | 1,2, el más alto | 0,5 | 1,0 |
| Aversión al riesgo | 1,6, la más alta | 0,6, la más baja | 1,1 |
| Corto: cuándo «se abre» | Solo si el humano está a más de 0,5 m tras la T y le sobra margen (≥ 0,3 s) | Por esa misma vía, o si su contacto está hasta 1 m tras la T | Por esa misma vía, o si su contacto está delante de la T |
| Corto: peso base abierto / cerrado | 0,9 / −4 | 1,6 / −4 | 1,1 / −4 |
| Bono de ataque, en el corto (abierto **o cerrado**) y en los golpes bajos al frontis | Ninguno | 0,8 + 0,4·adelante | 1·adelante |
| Volea, si existe su ventana | Penalizada (sesgo −1, ventana ≥ 0,10 s) | Favorecida (sesgo +0,8, ventana ≥ 0,05 s) | Penalizada (sesgo −0,8, ventana ≥ 0,08 s); si también puede jugar al bote, suma hasta +0,6 según el tiempo que gana |
| Pasa a la defensiva con margen menor que | 0,12 s | 0,06 s (aguanta más atacando) | 0,12 s |
| Saque (con «Saque nuevo»; apagado, el saque es automático) | 75 % globo | 75 % drive | 50/50 |
| Ruido (k) Fácil / Media / Difícil | 1,5 / 1,75 / 2,5 | 1,25 / 1 / 1 | 1,5 / 1,5 / 1,25 |

«Adelante» va de 0 a 1 según cuánto delante de la T está el contacto del rival, en 2 m. El bono de ataque se suma al corto esté abierto o cerrado: un corto cerrado del Definidor vale −4 + 0,8 + 0,4·adelante, no −4. A todo esto se suman los términos comunes de distancia al humano, tiempo y riesgo (`Utility`).

**Nivel.** La temperatura con que elige baja de 1,2 en Fácil a 0,6 en Media y 0,3 en Difícil. En Fácil el estilo se nota menos y en Difícil el rival elige más a menudo su mejor opción. El ruido de ejecución (`AimSigma` y otros) es el del nivel por k. Definidor en Difícil tiene el menor ruido configurado del camino (σ de puntería 0,08), pero eso no acredita que «casi no falle», así que ninguna línea lo dice.

**Lo que agregaron #217, #223, #226 y #231.**

- **Tipos de jugador** (#217, #223, #226: `PlayerTraits`, `PlayerCatalog`). Cambian solo al humano:
  - velocidad;
  - costo de resistencia y recuperación entre puntos;
  - potencia y control (incluido el vector de timing desde #226);
  - impulso de volea y recuperación de posición;
  - potencia y control por lado (Derecha/Revés).

  No prohíben ningún golpe, así que el consejo no cambia con el tipo elegido (P6). Algunos tipos tendrán más difícil seguir un consejo: con menos control, el corto es más arriesgado. Ninguna línea le pide al humano volear. Tres tipos del humano se llaman igual que los estilos del rival (Fondista, Definidor, Completo), así que ninguna línea nombra un estilo; la placa ya lo dice.
- **#231. Globo defensivo profundo**, solo en **Fácil y Media** (`DefenseDeepLobHard` 0). Bajo presión, el rival suma dos globos defensivos (recto y cruzado) y pronostica cada opción defensiva al frontis. Las reglas son estas:
  - Si al menos una tiene un pronóstico bueno que bota a 7 m o más, descarta **todas** las demás opciones defensivas al frontis: las que botan más cerca y también las que se pronostican como falta.
  - Si no hay ninguna tan profunda, conserva las opciones defensivas de antes y descarta solo los globos agregados.
  - El dos paredes queda fuera de ese filtro, pero solo se ofrece cuando existe: con «Dos paredes» encendido y con el contacto en el cuarto de atrás de la cancha (`BoastBackFraction` 0,75) y a no más de 2 m de una pared lateral (`BoastWallMax`; `ShotOptions.AddBoasts`).
- **#231. Recuperación más atrás**, en los **tres niveles** (`RivalFollowEasy` 1, `RivalFollowHard` 1). Funciona así:
  - Después de un golpe propio cuyo primer bote cae a 6 m o más, el rival se recupera más atrás que su espera: hasta 1,5 m más.
  - Esa distancia se escala por su lectura del humano: un promedio de si sus golpes botan a 6,5 m o más. Parte en 0,6 y no actúa hasta pasar 0,75.
  - Depende a la vez de la lectura acumulada y del bote de su propio golpe.
- **Medición de referencia** (`docs/reviews/2026-12-11-rival-alcanza.md`, Media, 100 partidos, bots del humano, % de puntos del humano con la pila). Contra el juego corto: Fondista 52,1, Completo 36,7 y Definidor 13,9. Con largos al fondo: 88,9, 90,0 y 86,0. Es evidencia de bots, no de personas, pero apoya «corto contra el Fondista» y «largo contra el Definidor».

**Vocabulario.** Se usan las palabras que el juego ya usa: «largo/corto» y «deep/short» (resumen), «globo» y «lob», «volea» y «volley», «la T» y «the T». No se usa «drop», que no aparece en los textos del juego (P7). Español neutro con «tú», sin voseo, chilenismos ni giros coloquiales. En inglés, «him», porque los 8 rivales son personajes masculinos inventados, y cada instrucción dice qué hacer, no qué evitar a medias.

| Etapa | Rival · estilo · nivel | Español | Inglés | Qué del código lo respalda |
|---|---|---|---|---|
| 1 | Checho Valdivia · Fondista · Fácil | Espera lejos de la T: juega corto. | Waits deep behind the T: play short. | Espera 0,5 m tras la T, la más atrás de los tres. El consejo de jugar corto es táctico; lo apoya la medición de bots. |
| 2 | Nico Araneda · Definidor · Fácil | En la T suele atacar tus cortos: juega largo. | On the T, short balls invite attack: go deep. | Una tendencia: espera en la T y, contra un golpe corto del humano, su contacto queda cerca o delante de la T, así que el corto se le abre y suma el bono de ataque. Bajo presión esas opciones quedan fuera y, cuando están, compiten en el sorteo con las demás; en Fácil (temperatura 1,2) el sorteo pesa más. En inglés, «short balls invite attack» habla de los cortos del jugador, como «tus cortos»; no dice que el rival juegue corto. |
| 3 | Pancho Sanhueza · Completo · Fácil | De todo un poco: mantenlo detrás de la T. | A bit of everything: keep him behind the T. | Pesos intermedios entre los otros dos. Su bono de ataque crece cuanto más adelante de la T pega. |
| 4 | Feña Riquelme · Definidor · Media | Busca la volea: juégale globos altos al fondo. | Looks for the volley: lob him high and deep. | «Busca la volea»: sesgo +0,8 y la ventana mínima más corta (0,05 s). El globo alto y profundo es un consejo táctico; su eficacia queda por observar (§4). |
| 5 | Facu Giménez · Fondista · Media | Lee tus largos y se va atrás: juega corto. | Reads your deep game, drops back: go short. | `RivalFollow*`: con la lectura alta y tras su propio golpe profundo, espera hasta 1,5 m más atrás. |
| 6 | Cote Errázuriz · Completo · Media | Delante de la T suele atacar: tenlo al fondo. | In front of the T he tends to attack: go deep. | Una tendencia, no una reacción fija: con el contacto delante de la T su corto se abre (también si el humano está atrás) y el bono de ataque (1·adelante) favorece golpes bajos y cortos. Bajo presión esas opciones quedan fuera y, cuando están, compiten en el sorteo con las demás. «Al fondo» / «deep» busca que pegue desde atrás de la T. |
| 7 | Juanca Villacís · Definidor · Difícil | El que más arriesga: juega siempre largo. | Takes the most risks: keep your shots deep. | Aversión al riesgo 0,6, la más baja de los tres, y pasa a la defensiva más tarde (0,06 s). Largo por lo mismo que en la etapa 2. |
| 8 | Lucho Paredes · Completo · Difícil | Más adelantado, más ataca: juega alto y largo. | Further up, he attacks more: lob him deep. | Una tendencia graduada, no un disparador: «más ataca» / «attacks more» dice que ataca más a menudo, no siempre. Cuanto más adelante de la T está su contacto, mayor es su bono de ataque (1·adelante) en golpes bajos y cortos, y delante de la T su corto se abre. Bajo presión esas opciones quedan fuera y, cuando están, compiten en el sorteo con las demás. En Difícil (temperatura 0,3) favorece más a menudo sus opciones de mayor utilidad, pero sigue sorteando y con ruido de ejecución; la línea no promete acierto. «Alto y largo» / «lob him deep» busca mantenerlo atrás: táctica, con su eficacia por observar. |

**Ancho.** Medido con las métricas de los assets de fuente del repo a 13 px (sin kerning en los assets), en u:

| Etapa | ES Bold | EN Bold | ES Regular | EN Regular |
|---|---|---|---|---|
| 1 | 208,4 | 231,4 | 192,7 | 214,7 |
| 2 | 278,9 | 278,5 | 257,7 | 257,0 |
| 3 | 267,5 | 276,1 | 250,7 | 256,2 |
| 4 | 288,6 | 280,7 | 267,8 | 261,4 |
| 5 | 261,8 | 290,7 | 242,1 | 270,9 |
| 6 | 279,1 | 287,1 | 258,8 | 266,8 |
| 7 | 265,3 | 286,0 | 245,2 | 262,8 |
| 8 | 297,7 | 275,3 | 276,5 | 255,4 |

En los paneles de ~389 u, el ancho de texto de la placa con consejo es de unas **313 u**: 389 − 48 de relleno de la capa − 24 de relleno de la placa − 4 de borde. El máximo, 297,7 u en Bold (ES 8), deja unas 15 u. La primera versión (EN 5 en ronda 1) medía 314,0 u en Bold y se habría cortado.

**Ancho de las líneas de hoy (`RowText`).** Con la misma medición en Bold, el renglón más ancho es «Pancho Sanhueza · Completo · Fácil · Bloqueada», con 309,4 u, contra unas 317 u en una placa sin borde. En la placa de la próxima etapa («Por jugar») el máximo es 300,1 u, contra unas 313. Caben, pero con poco margen. Si el criterio 9 muestra que alguno ya se parte hoy, es un problema previo y se lleva a Rafael (§5).

Largos: español 34, 45, 41, 46, 42, 45, 41, 46; inglés 36, 45, 43, 44, 43, 46, 43, 42. Todos caben en el tope de 46 caracteres y en el de 300 u (P8).

**Estilo repetido (P2).** Fondista aparece 2 veces y Definidor y Completo, 3 cada uno. Se propone variar el consejo en cada etapa: el núcleo es el mismo por estilo (corto contra el Fondista; largo o alto contra el Definidor y el Completo) y cada etapa suma un matiz. Así, quien avanza lee algo nuevo en cada placa. Las dos etapas del Completo que hablan de su ataque lo dicen distinto: la 6 como tendencia delante de la T («suele atacar» / «tends to attack») y la 8 como tendencia que crece al adelantarse («más ataca» / «attacks more»).

## 7. Decisiones P

- **P1. Ubicación.** A: tercera línea solo en la placa de la próxima etapa (§2). **Recomendación: A**, con el encaje del SE pendiente de PlayMode. Si no cabe, se vuelve a Rafael con C.
- **P2. Estilo repetido.** Variar el consejo por etapa o repetirlo por estilo. **Recomendación: variar** (8 líneas distintas, mismo núcleo por estilo, §6).
- **P3. Matiz por nivel.** El nivel cambia solo el matiz del texto, sin cifras ni nombres de nivel en el consejo, porque la placa ya dice el nivel. **Recomendación: sí.**
- **P4. Cuándo no se ve el consejo.** Con la opción A no se ve en tres casos, y Rafael debe aceptarlos expresamente:
  - quien repite una etapa ya ganada no ve su consejo;
  - con 8 ganadas no se ve ninguno;
  - «Siguiente etapa», en la tarjeta de resultado, arranca el partido sin pasar por la lista, así que quien avanza por ahí no ve el consejo de esa etapa.

  **Recomendación: aceptar los tres** en esta versión. Mostrar el consejo en la tarjeta de resultado o en las placas ganadas queda para otra entrega.

  **Cuarto caso, por la enmienda del 15 dic (§10):** con la pregunta «¿Borrar tu avance del camino?» abierta, el consejo de la próxima etapa no se ve; vuelve a verse al cerrarla. No es una recomendación: es la consecuencia de la decisión de Rafael sobre los criterios 8 y 11. Los tres casos de arriba no cambian.
- **P5. Aspecto.** 13 px como la placa, en **Rubik Regular**: la placa es Bold, y Regular distingue el consejo y le deja más ancho libre. Un color de tinta más suave que las dos líneas de arriba, sin ícono ni comillas. **Recomendación: así**, con el color elegido entre las variables que ya existen en `Hud.uss` (sin colores nuevos).
- **P6. Tipo de jugador.** El consejo no depende del tipo de jugador elegido. **Recomendación: sí**, porque los tipos no prohíben golpes y una línea por combinación multiplica los textos por 4.
- **P7. Vocabulario.** «corto», «largo», «globo», «volea» y «la T»; en inglés, «short», «deep», «lob», «volley» y «the T»; sin «drop». **Recomendación: sí**, porque son las palabras que el juego ya enseña.
- **P8. Topes de largo y de ancho.** Son dos topes distintos, ambos en EditMode:
  - **editorial:** 46 caracteres por línea y por idioma, para que el consejo siga siendo una frase corta;
  - **de ancho:** 300 u medidas con `Rubik-Bold SDF` a 13 px, frente a las ~313 u de texto en los paneles de ~389 u, que son los más angostos (no el SE).

  El control real es el de PlayMode en esos paneles (criterio 11). **Recomendación: sí.** El consejo va en Rubik Regular si Rafael lo elige en P5; el tope se mide en Bold por si hereda la fuente de la placa.
- **P9. Las 8 líneas de §6**, tal como están, en los dos idiomas. **Recomendación: aprobarlas**, o corregirlas aquí antes de implementar, porque el criterio 2 las fija literalmente.
- **P10. Revisión en el iPhone.** Lectura y utilidad se revisan después de fusionar, en la siguiente build de TestFlight, y quedan como pendiente en el roadmap (§4). **Recomendación: sí.** La alternativa es revisarlas antes de fusionar, con una build de prueba de la rama.

## 8. Estado

**Aprobada** (§10). Parten la fase RED y la implementación. **Enmendada** el 15 dic en los criterios 8 y 11, y otra vez en la comprobación del alto de la placa del criterio 8 (enmienda 2, §10).

## 9. Historial de revisión

**Ronda 1, Codex** (gpt-6.2-sol, high, solo lectura), sobre `3fc0d000`: CAMBIOS SOLICITADOS ([comentario en #234](https://github.com/rafaallendes-boop/squash-clash/pull/234#issuecomment-7749845190)). Claude comprobó cada hallazgo contra el código antes de aceptarlo. Los ocho aplican.

1. **Recortes y solapes.** Comprobado en `ZDeviceFixture.AssertFits`: omite lo no visible, mide el corte solo en textos `nowrap` sin elipsis y busca solapes solo entre botones. Además, `.sc-career-stage` centra su texto en vertical. Criterios 8 a 11 reescritos: elementos visibles de forma explícita, las dos líneas enteras y encima del consejo, las 8 frases en el SE en los dos idiomas, y la matriz de 6 teléfonos con la pregunta abierta.
2. **Flujo real del toque.** Comprobado: `PlayStage` abre el tutorial si no se vio, `StartMatch` pide jugador si no está confirmado, y `Click` del fixture manda un `NavigationSubmitEvent` directo. El evento es `Menu("career","career-stage-N")`, del helper `Add`. Criterio 7 reescrito con un toque por *picking* y los tres casos.
3. **Líneas 4, 7 y 8.** Comprobado:
   - `VolleyWanted` no mira la altura;
   - el ruido bajo de Difícil no acredita «casi no falla»;
   - el robo de tiempo del Completo es un bono que solo existe si también hay opción al bote.

   Líneas nuevas: 4 «Busca la volea: …», 7 «El que más arriesga: …», 8 «Elige bien cada golpe: …», con los globos marcados como táctica por observar.
4. **Preferencias convertidas en reglas.** Comprobado en `Utility` (el corto cerrado vale −4, no está prohibido, y la vía «humano atrás» vale para los tres estilos) y en `Decide` y `Follow` (#231). Tabla y justificaciones reescritas. Se quitó el «solo» de la etapa 6 y se precisaron el globo profundo y la recuperación.
5. **Margen del SE.** Comprobado `SafeAreaLayout.MinTop` = 12. Se adopta la cifra de Codex: unas 428×761 u y ~716 u útiles. Su cálculo del escalado de Unity no lo reproduje. Con la pregunta y el consejo, la estimación queda en ~718: P1-A se mantiene, pero solo PlayMode decide.
6. **Defaults, tipos e idioma.** Comprobado que `ServeTypeOf` usa el estilo solo con «Saque nuevo» encendido, y el resto de `PlayerTraits`. Se precisaron los defaults y se completaron los efectos de los tipos. «Tírale una corta» pasa a «juega corto». En inglés, la 2 pasa a «he attacks short balls: hit deep» y la 7 a «keep your shots deep».
7. **P4, `Loc.Has`, hashes y TestFlight.** Comprobado `Loc.Has(string, Language)`. P4 ahora incluye «Siguiente etapa». El criterio 1 usa los dos idiomas. El criterio 14 y §4 asignan los hashes a las puertas del Mac. Se agregó P10 sobre cuándo se revisa en el iPhone.
8. **Repeticiones.** §5 cita la excepción de `ZReplayRecorderTests` de §3 de AGENTS.

**Ronda 2, Codex** (gpt-6.2-sol, high, solo lectura), sobre `156f1265`: CAMBIOS SOLICITADOS ([comentario en #234](https://github.com/rafaallendes-boop/squash-clash/pull/234#issuecomment-7750083515)). Quedaban abiertos los hallazgos 1, 3 y 4 de la ronda 1, y hubo cuatro nuevos. Claude los comprobó contra el código y los cuatro aplican.

1. **El SE no es el panel más angosto.** Comprobado con la fórmula de escalado (`AppPanelSettings`: referencia 390×844, *match* 0,5). Mini, Pro, los dos ProMax e iPhone16 dan unas 389–390 u de ancho, y el SE unas 428 u. Esta entrada decía «promedio logarítmico» y «430 u»; era un error, corregido en la ronda 3. El criterio 11 ahora prueba las 16 frases en los 5 paneles angostos y deja al SE el alto, con la pregunta abierta. P8 separa el tope de caracteres del de ancho y se agregó la medición de ancho de §6. Esa medición mostró que la frase en inglés de la etapa 5 («…and drops back: go short.», 314 u en Bold) se habría cortado en ~313 u: se acortó a «Reads your deep game, drops back: go short.» (290,7 u). La española de la etapa 7 (301,8 u) pasó a «El que más arriesga: juega siempre largo.» (265,3 u). También se midieron las líneas de `RowText` que ya existen y caben con poco margen (§6).
2. **El criterio 9 aceptaba un tercer renglón.** Cierto: comparar altos no lo detecta si la zona tiene espacio de sobra. El 9 ahora exige que el texto visible sea `RowText(i)` y mide cada renglón sin límite de ancho contra el ancho de contenido, con el +1,5 u de `AssertFits`. El 10 suma el texto exacto del consejo, su ancho medido de forma directa y su alto medido. Con esto se cierra el hallazgo 1 de la ronda 1.
3. **Etapa 8 «Elige bien cada golpe».** Cierto: con temperatura 0,3 el rival sigue sorteando (`Decide`) y con ruido de ejecución. La nueva línea es «Si avanza, te ataca: juégale alto y largo.» / «If he moves up, he attacks: go high and deep.». Se apoya en el bono de ataque por «adelante» y en la apertura del corto delante de la T, y el «alto y largo» queda como táctica por observar. Con esto se cierra el hallazgo 3 de la ronda 1.
4. **§6 omitía condiciones.** Comprobado en `Utility`: el bono de ataque se suma también al corto cerrado. Comprobado en `Decide`: con una opción profunda válida, el filtro descarta toda opción defensiva al frontis sin pronóstico bueno y profundo, incluidas las faltas. Comprobado en `ShotOptions.AddBoasts`: el dos paredes solo existe desde el cuarto de atrás y cerca de una pared lateral. Tabla y texto de #231 corregidos. Con esto se cierra el hallazgo 4 de la ronda 1.

**Ronda 3, Codex** (gpt-6.2-sol, high, solo lectura), sobre `3eee1db3`: CAMBIOS SOLICITADOS ([comentario en #234](https://github.com/rafaallendes-boop/squash-clash/pull/234#issuecomment-7750319176)). Quedaban parciales R1 #1, R1 #3 y R2 #2; hubo tres hallazgos bloqueantes y uno menor. Claude los comprobó contra el código y los cuatro aplican.

1. **El criterio 9 aún aceptaba un tercer renglón.** Comprobado en `Hud.uss`: `.sc-career-stage` usa `white-space: normal`, así que un renglón 1 u más ancho que la zona se parte y pasaba la holgura de +1,5 u. El criterio 9 ya no compara anchos con holgura. Mide `RowText(i)` con el ancho real del área de contenido (`MeasureMode.Exactly`) y exige el mismo alto que sin límite (±0,5 u): un renglón partido suma un renglón entero. `AssertFits` y sus márgenes no cambian. El +1,5 u del criterio 10 se mantiene, porque el consejo es `nowrap` y no puede abrir un renglón nuevo. Ese margen es el mismo que `AssertFits` aplica al corte.
2. **El criterio 9 rechazaba la variante con relleno inferior.** Cierto: si la zona es la placa, su `worldBound` incluye el relleno donde va el consejo. Ahora se compara el área de contenido de la zona (`contentRect` pasado al panel con `LocalToWorld`) con el `worldBound` del consejo, los dos en coordenadas del panel. §2, P1-A, lo dice.
3. **La etapa 8 presentaba el avance como disparador.** Comprobado en `RivalAi.Utility`: «adelante» sale de la posición del **contacto** respecto de la T (`(T.y − at.z)/2`, entre 0 y 1) y da un bono a cortos y golpes bajos. En `Decide`, bajo presión, solo quedan los altos de potencia media que no son cortos, y el dos paredes. Cuando esas opciones están, compiten en el sorteo. Línea nueva, como tendencia: «Adelantado suele atacar: juégale alto y largo.» (46 caracteres, 292,9 u en Bold) y «Up front he tends to attack: go high and deep.» (46, 298,1 u). Conserva «alto y largo» como táctica por observar. Ambas cumplen P8. El máximo en Bold pasa de 291,1 a 298,1 u, con unas 15 u libres en los paneles de ~389 u. Tabla de anchos y largos de §6 al día.
4. **El escalado no es un promedio logarítmico.** Comprobado en el código de Unity 6000.3 (`PanelSettings.ResolveScale`, caso `MatchWidthOrHeight`): `Mathf.Lerp(sizeRatio.x, sizeRatio.y, match)`, una interpolación lineal de las razones de ancho y alto. Con la configuración del repo, el SE da 428,1 × 761,5 u y 716,5 u útiles, como dijo Codex. Los cinco paneles angostos siguen en 389,1–389,9 u de ancho, así que el criterio 11 no cambia. Se corrigió la entrada de la ronda 2. También se corrigió §2: los paneles más bajos después del SE son el iPhone16 (~719,5 u útiles) y el Pro (~720), no el Mini (~724). Los cubre el criterio 8, con la pregunta abierta.

**Ronda 4, Codex** (gpt-6.2-sol, high, solo lectura), sobre `4452f313`: CAMBIOS SOLICITADOS ([comentario en #234](https://github.com/rafaallendes-boop/squash-clash/pull/234#issuecomment-7750671129)). Los cuatro hallazgos de la ronda 3 quedaron resueltos; hubo uno bloqueante y uno medio nuevos. Claude los comprobó contra el código y los dos aplican. Se suma una precisión que pidió Codex al dar por resuelto el hallazgo 1 de la ronda 3.

1. **La etapa 6 presentaba el ataque como una reacción fija.** Cierto: es el mismo caso de la etapa 8 (`RivalAi.Decide`: bajo presión solo quedan los altos de potencia media que no son cortos y el dos paredes; `Utility`: el bono por «adelante» es un peso que compite en el sorteo). Línea nueva, como tendencia: «Delante de la T suele atacar: tenlo al fondo.» (45 caracteres, 279,1 u en Bold) / «In front of the T he tends to attack: go deep.» (46, 287,1 u). La etapa 2 tenía el mismo problema («castiga lo corto» / «he attacks short balls»): pasa a «En la T suele atacar tus cortos: juega largo.» (45, 278,9 u) / «On the T he tends to attack short: hit deep.» (44, 279,0 u). Las cuatro cumplen P8; el máximo en Bold sigue en 298,1 u (EN 8). Tablas de anchos y largos de §6 al día.
2. **La pregunta de reinicio podía quedar sobre la última placa.** Comprobado: `AssertFits` solo busca solapes entre botones y la pregunta es un `Label`; la comprobación «debajo de la última placa» de `ZCareerLayoutTests` corre con 8 ganadas, sin consejo. El criterio 8 la agrega en los tests nuevos, con el mismo margen (−0,5 u), en toda la matriz con la pregunta abierta, y para «Empezar de nuevo» con la pregunta cerrada. El test existente no cambia.
3. **Alto en el criterio 9.** Las dos medidas de `MeasureTextSize` usan `MeasureMode.Undefined` para el alto. El criterio 10 lo dice también para su medida.

**Ronda 5, Codex** (gpt-6.2-sol, high, solo lectura), sobre `ada96451`: CAMBIOS SOLICITADOS ([comentario en #234](https://github.com/rafaallendes-boop/squash-clash/pull/234#issuecomment-7750916533)). Quedaron resueltos la etapa 6, R4 #1 y la precisión del criterio 9; quedaron parciales la etapa 2 y el criterio 8. Hubo dos hallazgos medios nuevos. Claude los comprobó contra el código y los dos aplican. Se suma una variación de redacción pedida en el encargo de la ronda 6.

1. **La matriz podía pasar con el consejo oculto.** Comprobado en `ZDeviceFixture.Shown`: un elemento con `visibility: hidden` no cuenta como visible, pero conserva su `worldBound`, así que pasaría las medidas del criterio 10, y `AssertFits` lo omite. El criterio 8 exige ahora que `career-stage-N-scout` de `NextStage` se vea (`Shown`) en todos los casos de la matriz, con la pregunta cerrada y abierta. Va solo en los tests nuevos; el test existente no cambia.
2. **La etapa 2 en inglés perdía «tus cortos».** Cierto: «he tends to attack short» puede leerse como que el rival suele jugar corto. Pasa a la frase que propuso Codex, «On the T, short balls invite attack: go deep.» (45 caracteres; 278,5 u en Bold, 257,0 u en Regular). El español no cambia.
3. **Las etapas 6 y 8 decían ambas «suele atacar»** (y «tends to attack» en inglés). La 8 pasa a «Más adelantado, más ataca: juega alto y largo.» (46; 297,7 / 276,5 u) / «Further up, he attacks more: lob him deep.» (42; 275,3 / 255,4 u). Sigue siendo una tendencia: «más ataca» dice que ataca más a menudo cuanto más adelante pega, que es lo que hace el bono de 1·adelante, y no que ataque siempre. Se descartó «Más adelante», que en español también se lee como «después». La 6 no cambia.

Las 16 frases se volvieron a medir con las métricas de `Rubik-Bold SDF` y `Rubik-Regular SDF` (sin kerning) y cumplen P8. El máximo en Bold pasa de 298,1 u (EN 8) a 297,7 u (ES 8), con unas 15 u libres en los paneles de ~389 u. Tablas de anchos y largos de §6 al día. No cambia ningún test, umbral ni margen existente.

**Enmienda del 15 dic, después del GREEN** (rama `sc/linea-rival`, head `d61548f7`). El GREEN de PlayMode falló: con la pregunta de reinicio abierta y el consejo a la vista, la pregunta quedó sobre la última placa en el SE (14,27 u), el Pro (6,78), el iPhone16 (5,29) y el Mini (3,47), con 0,5 u de margen permitido. Rafael decidió ocultar el consejo mientras la pregunta está abierta (§10). Cambios:

1. **Criterio 8.** El consejo se exige visible solo con la pregunta cerrada. Con la pregunta abierta debe no verse, y la placa vuelve a su alto de hoy (la misma altura que las demás, ±0,5 u; la enmienda 2, abajo, cambia esta comparación por la de la placa consigo misma sin consejo). Al cancelar la pregunta vuelve a verse. La comprobación de que la pregunta queda debajo de la última placa se mantiene con el mismo margen (−0,5 u), ahora sin consejo.
2. **Criterio 11.** Los casos del SE con la pregunta abierta (14) comprueban el criterio 8 en su forma con la pregunta abierta y, en las 8 placas, los tres puntos del criterio 9 que no dependen del consejo: las dos líneas originales se leen completas, sin partirse y con altura suficiente, como en la versión aprobada. Solo dejan de aplicar las partes que miden el consejo: el punto «Sin pisarse» del criterio 9 y el criterio 10. Los conteos no cambian: 80, 16 y 14.
3. **Texto que depende de esto:** el estado de arriba, §2 (lo que mostró PlayMode), P1-A, el cuarto caso de P4 y §8.

No cambia ningún otro criterio, umbral, margen, línea ni decisión. El fallo B del GREEN («career-stage-N-scout is squashed», criterios 10 y 11, diferencias de hasta 0,00005 u) no es parte de esta enmienda y sigue abierto. Escribió la enmienda Claude (Opus). Codex la revisó en solo lectura con CAMBIOS SOLICITADOS: en los 14 casos del SE con la pregunta abierta, el criterio 11 dejaba fuera el criterio 9 entero, también sus comprobaciones de las dos líneas originales, que no dependen del consejo. Se corrigió en la r2 de la enmienda (punto 2 de arriba y criterio 11), sin cambiar umbrales ni márgenes.

**Enmienda 2 del 15 dic, después del GREEN2** (rama `sc/linea-rival`, head `e87b2bb6`, solo local). El GREEN2 de PlayMode dio 64/70. Fallaron los 6 casos del SE con la pregunta abierta (criterio 8 en ES y EN, el test de «Cancelar» y los 2 del criterio 11), todos en el mismo punto: «la placa mide lo mismo que las demás placas (±0,5 u)». En el SE simulado, las placas de 50 u miden 49,6626 u o 50,2334 u según su lugar en la lista, una diferencia de 0,5709 u. También pasa entre placas sin consejo: con 3 ganadas, la 1 y la 2 ya difieren en esos 0,571 u. La causa probable es el redondeo a la grilla de píxeles; no se midió en `main`. Rafael decidió comparar la placa consigo misma (§10). Cambios:

1. **Criterio 8.** Con la pregunta abierta, la placa de la próxima etapa ya no se compara con las demás placas: se compara consigo misma, en el mismo teléfono, idioma, lugar de la lista y avance, sin consejo, con la misma tolerancia de ±0,5 u. La referencia es la misma placa tal como se ve hoy, sin esta función, y no debe pasar por el ocultamiento que se prueba.
2. **Texto que depende de esto:** el criterio 11 (casos del SE con la pregunta abierta), el punto 1 de la enmienda anterior en este historial (queda con una nota que remite aquí) y §8.

No cambia la tolerancia de ±0,5 u ni ningún otro criterio, umbral, margen, línea o decisión. Escribió la enmienda Claude (Opus).

## 10. Aprobación

Rafael aprobó la spec el 15 dic 2026 a las 19:33 (hora de Chile), en la tarjeta de pregunta del chat de SC-Lead. Texto literal de su respuesta: «Sí, apruebo todo tal como está».

La versión aprobada es la del head `13d47836bfc48213c66a8a4d9a9cf4d69a2e552e` (PR [#234](https://github.com/rafaallendes-boop/squash-clash/pull/234)). El commit que registra la aprobación no cambia criterios, decisiones ni líneas.

Efecto:
- Quedan aprobados los criterios 1–14 de §3, las decisiones P1–P10 de §7, con sus recomendaciones, y las 8 líneas de §6.
- Parten la fase RED y la implementación.
- Consta en el [registro](../../reviews/2026-11-18-po-approvals.md). Una decisión que Rafael delegue después se registrará como **DELEGADA a** quien la tome.

### Enmienda del 15 dic: el consejo se oculta con la pregunta de reinicio abierta (criterios 8 y 11)

**Motivo.** El GREEN de PlayMode de la implementación (rama `sc/linea-rival`, head `d61548f7`) falló: con la pregunta de reinicio abierta, la pregunta quedaba sobre la última placa en el SE, el Mini, el Pro y el iPhone16 (§9). La spec mandaba registrarlo, detener el trabajo y llevarlo a Rafael (§2 y §5).

**Decisión.** Rafael respondió el 15 dic, entre las 20:45 y las 22:39 (hora de Chile), en la tarjeta de pregunta de SC-Lead. Opción elegida, literal: «Ocultar la línea del rival con la pregunta abierta (criterios 8 y 11)». SC-Lead la transmitió así, literal: «Sí, oculta la línea del rival mientras está abierta la pregunta de reinicio; apruebo el cambio a los criterios 8 y 11 solo para ese momento».

Efecto:
- Solo mientras la pregunta de reinicio está abierta, el consejo `career-stage-N-scout` no se ve y la placa vuelve a su alto de hoy. Al cerrar la pregunta, el consejo vuelve a verse.
- Con la pregunta abierta, la pregunta sigue debiendo quedar debajo de la última placa con el mismo margen (−0,5 u), ahora sin consejo.
- Con la pregunta cerrada todo sigue como en la versión aprobada: consejo visible y las mismas comprobaciones.
- No cambia ningún otro criterio, umbral, margen, línea ni decisión. P4 suma este caso como consecuencia de la decisión (§7).
- Los tests nuevos de los criterios 8 y 11 deben ajustarse a la enmienda, con un RED válido antes de implementar el ocultamiento (§5).
- Consta en el [registro](../../reviews/2026-11-18-po-approvals.md).

### Enmienda 2 del 15 dic: la placa se compara consigo misma sin consejo (comprobación del alto, criterio 8)

**Motivo.** El GREEN2 de PlayMode de la implementación de la enmienda anterior (rama `sc/linea-rival`, head `e87b2bb6`) dio 64/70. Los 6 fallos son del SE con la pregunta abierta y están en la comprobación «mide lo mismo que las demás placas (±0,5 u)»: las placas de 50 u miden 49,6626 u o 50,2334 u según su lugar en la lista, también sin consejo (§9).

**Decisión.** Rafael respondió el 15 dic, entre las 22:57 y las 23:02 (hora de Chile), en la tarjeta de pregunta de SC-Lead. Opción elegida, literal: «Compararla consigo misma sin línea, ±0,5 u». SC-Lead la transmitió así, literal: «Sí, cambia el criterio: compara la placa consigo misma en el mismo lugar sin consejo, manteniendo ±0,5 u».

Efecto:
- Con la pregunta abierta, el alto de la placa de la próxima etapa se compara con el alto de esa misma placa sin consejo, en el mismo teléfono, idioma, lugar de la lista y avance, con ±0,5 u. Ya no se compara con las demás placas.
- La referencia es la misma placa como se ve hoy, sin esta función, y no debe pasar por el ocultamiento que se prueba.
- La tolerancia de ±0,5 u no cambia, y tampoco ningún otro criterio, umbral, margen, línea ni decisión.
- Los tests del criterio 8 y del criterio 11 con la pregunta abierta deben ajustarse a esta enmienda, con un RED válido antes de cambiar la implementación (§5).
- Consta en el [registro](../../reviews/2026-11-18-po-approvals.md).
