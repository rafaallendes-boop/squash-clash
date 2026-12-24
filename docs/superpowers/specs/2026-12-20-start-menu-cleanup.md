# Retoque del menú inicial (SP-92)

> **24 dic 2026:** la jerarquía y los criterios de esta spec los reemplaza [2026-12-24-menu-titan-al-frente.md](2026-12-24-menu-titan-al-frente.md), el diseño que eligió Rafael. Su §5 dice qué criterio cae y cuál sigue. El texto de abajo queda como registro.

20 dic 2026. Encargo aprobado por Rafael vía SC-Lead: limpiar y jerarquizar la pantalla de inicio sin quitar ningún modo ni función. Autoría: Claude (Opus 5.5), con `/frontend-design`. La revisión de Claude sobre su propio trabajo no es independiente (AGENTS §2).

r2 (20 dic): corrección tras la revisión r1 de Codex (`CAMBIOS SOLICITADOS`). Se aplica la opción (b), **DELEGADA a SC-Lead** por Rafael para la tanda de hoy; no es un sí de Rafael. Cambios: el tamaño mínimo se mide en unidades de panel (§2.1), C2 vuelve a ±0,5 u (§5.2) y el recuento pasa a 14 accesos.

## 1. Problema (auditoría del menú en `d3c96308`)

Capturas del estado anterior: `docs/validation/evidence/2026-12-20-start-menu-cleanup/before/`.

Bajo el póster hay 14 accesos públicos (1 principal, 4 placas, 6 enlaces y 3 interruptores) repartidos en 7 filas que tienen casi el mismo peso:

1. «Jugar» (76 u, amarillo).
2. «Camino a Los Ángeles» | «Tu jugador» (placas de 48 u).
3. «Entrena tu golpe» (placa de 48 u a todo el ancho).
4. «¿Cómo se juega?» | «Récords» | «Créditos» (texto suelto).
5. «Desafío diario» | «Aceptar reto» | «Ajustes» (texto suelto).
6. «Práctica guiada» o «Repetir tutorial» (texto suelto, solo en su fila).
7. «Sonido» | «Música» | «Mano» (interruptores con borde).

Ruido detectado:

- **Un modo de juego enterrado.** «Desafío diario» es una forma de jugar, pero está entre los accesos utilitarios, con el mismo aspecto que «Créditos».
- **Tres filas de texto suelto** en Rubik Bold de color tiza, el mismo tipo y color que las placas. No se distinguen de las placas ni entre sí. Los 48 u de cada botón invisible dejan huecos desiguales entre una fila y otra.
- **Una fila huérfana.** «Repetir tutorial» va solo y centrado en su fila, sin relación visual con «¿Cómo se juega?».
- **Lecturas confusas en inglés.** «Daily challenge» y «Accept challenge» quedan pegados en la misma fila y se confunden.
- **Alineaciones mezcladas.** «Camino» y «Tu jugador» centran el texto, «Entrena» lo alinea a la izquierda y los enlaces lo centran en su celda.
- **Sin separación por grupos.** Todos los espacios miden 10 u: nada indica dónde termina el juego y dónde empiezan los ajustes.

## 2. Jerarquía propuesta

La idea sale del propio deporte: la **chapa** (*tin*), la franja roja al pie del frontón. Lo que está sobre la chapa está en juego y lo que queda debajo ya no es juego. El menú se ordena igual. La chapa ya existe en la identidad Cobre (`sc-menu-tin` en las demás pantallas).

```
┌───────────────────────────────┐
│     póster (crece)            │
│      SQUASH TITANS            │
│   Apunta, carga y suelta.     │
│ ┌───────────────────────────┐ │  1. Jugar: la pelota, 76 u
│ │ Jugar                   ▶ │ │
│ └───────────────────────────┘ │
│ ┌────────────┐ ┌────────────┐ │  2. Modos: rejilla 2×2 de placas
│ │⛰ Camino a  │ │◎ Entrena tu│ │     de 48 u, con símbolo y labio
│ │  Los Ángeles│ │  golpe     │ │
│ ├────────────┤ ├────────────┤ │
│ │▦ Desafío   │ │👕 Tu jugador│ │
│ │  diario    │ │            │ │
│ └────────────┘ └────────────┘ │
│ ═══════════ chapa ═══════════ │  franja arcilla de 3 u a sangre
│ ¿Cómo se juega?  Práctica  Récords │  3. Ayuda y más: texto tenue
│ Aceptar reto   Ajustes   Créditos  │     13 px, sin fondo
│ [Sonido: sí][Música: sí][Mano]│  4. Interruptores con borde, 12 px
└───────────────────────────────┘
```

| Nivel | Contenido | Tratamiento |
|---|---|---|
| 1 | «Jugar» | Sin cambios: amarillo pelota, Barlow 36 px, 76 u. Sigue siendo lo más grande. |
| 2 | «Camino a Los Ángeles», «Entrena tu golpe», «Desafío diario», «Tu jugador» | Rejilla 2×2 de placas iguales (48 u, 15 px Rubik Bold, tiza sobre `#382d3a`, labio inferior de 3 u). Símbolo coral a la izquierda y texto alineado a la izquierda, en hasta dos líneas. «Desafío diario» sube aquí con un símbolo de calendario nuevo. |
| — | Chapa | Franja de 3 u en `--line` (`#a53624`), de borde a borde. Separa el juego del resto. |
| 3 | «¿Cómo se juega?», «Práctica guiada»/«Repetir tutorial», «Récords»; «Aceptar reto», «Ajustes», «Créditos» | Dos filas de tres, con celdas de 46 u y sin fondo. Rubik Bold de 13 px en `--glass-soft` (`#e0c8bf`), más tenue que las placas. La ayuda va junta en la primera fila. En la segunda, «Aceptar reto» queda lejos de «Desafío diario». |
| 4 | «Sonido», «Música», «Mano» | Interruptores con borde de 46 u y 12 px. El estado apagado sigue marcado en cobre (`sc-toggle--off`). |

Espacios: 6 u dentro de un grupo y 12–14 u entre grupos. Entre las dos columnas de placas el hueco mide 6 u como mínimo y crece uno o dos píxeles físicos para que cada placa mida un número entero de píxeles (§5.2). La rejilla de modos y las filas de abajo comparten el mismo ancho y los mismos bordes.

Paleta (Cobre, sin colores nuevos): fondo `--ink` `#211c26`, placa `#382d3a`, texto `--glass-text` `#fff3dc`, texto tenue `--glass-soft` `#e0c8bf`, chapa `--line` `#a53624`, pelota `--dot` `#eafa52` y símbolos coral `#ff7b56`. Tipos: Barlow Condensed ExtraBold Italic para la marca y «Jugar», Rubik Bold para el resto.

### 2.1 Unidades: los tamaños se miden en unidades de panel

Todos los tamaños de esta spec, sus tests y su USS se miden en **unidades de panel (u)**, igual que en `main` y en el resto de la app: placas de 48 u, «Jugar» de 76 u, y enlaces e interruptores de 46 u. El mínimo táctil de SP-92 es de 44 u, la misma regla que ya aplican `MenuAndCredits_EveryButtonIsAtLeast44PtBothWays` y `Menu_OffersTheHand_AndRemembersIt`, que comparan 44 con `worldBound`. Los tamaños de letra se dan en px del USS.

`AppPanelSettings.asset` escala con `ScaleWithScreenSize` (referencia 390×844, match 0,5), así que 1 u no siempre es 1 pt real. En el iPhone SE (375×667) 1 u equivale a unos 0,876 pt. Las placas de 48 u miden unos 42 pt reales y los enlaces e interruptores de 46 u, unos 40 pt. Es una limitación que ya existe en `main` (`d3c96308`), donde las placas también medían 48 u, y que afecta a toda la app. En el Pro (402×874) las mismas medidas dan unos 49,6 y 47,5 pt.

Decisión **DELEGADA a SC-Lead** (opción b, 20 dic 2026, tanda de hoy): SP-92 se acota a unidades de panel y no cambia tamaños para alcanzar 44 pt reales. No se tocan la altura de 48 ±0,5 u de `ZShotDrillMenuLayoutTests.Menu_EntryFitsUnderJugar` ni el escalado de `AppPanelSettings.asset`. La revisión global de ≥ 44 pt reales en el iPhone SE queda como **ítem aparte después de esta tanda**.

## 3. Qué queda delante y qué se condensa

- **Delante:** «Jugar» y los cuatro modos.
- **Se reordena:** «Desafío diario» sube a los modos. «Tu jugador» pasa a la segunda fila de modos. «Práctica guiada» o «Repetir tutorial» entra en la fila de ayuda, junto a «¿Cómo se juega?». «Aceptar reto» pasa a la fila de «Ajustes» y «Créditos».
- **Se atenúa:** la ayuda, los ajustes, los créditos y los interruptores, que quedan bajo la chapa con texto más pequeño y tenue.
- **Se condensa:** pasan de 7 filas a 6 y de cinco tratamientos visuales a tres (pelota, placa y texto tenue, más los interruptores).

## 4. Invariantes

1. Ningún acceso desaparece. Los 14 accesos públicos (1 principal, 4 placas, 6 enlaces y 3 interruptores) siguen en el menú, con su nombre de elemento (`menu-play`, `menu-career`, `menu-player`, `menu-drill`, `menu-daily`, `menu-howto`, `menu-guided-rally`, `menu-records`, `menu-challenge`, `menu-settings`, `menu-credits`, `menu-sound`, `menu-music`, `menu-hand`), su texto, su acción y su estado habilitado. También siguen `menu-practice` (DEV) y `menu-build` (DEV).
2. Paridad ES/EN: no hay textos nuevos ni cambios de texto, y todas las claves siguen en `LocStrings.cs`.
3. En el iPhone SE (375×667) y el iPhone Pro (402×874), en ES y EN, todo cabe en el área segura, sin cortes ni solapamientos. Cada botón mide al menos 44 u, en unidades de panel (§2.1), y el texto mantiene el contraste AA.
4. «Jugar» sigue siendo el botón de mayor área (al menos 1,4 veces cualquier otro) y la marca, el texto más grande.
5. El póster no se achica: en el SE y el Pro, el dibujo (artboard de 390×160) se pinta a todo el ancho de la pantalla, como en `d3c96308`.
6. Cero cambios en física, solver, timing, `DefaultPreset.json`, SimulationKey, umbrales ni en las zonas de §4/§7. No se toca ninguna otra pantalla.

## 5. Criterios de aceptación (tests)

`ZStartMenuCleanupTests`, en SE y Pro, ES y EN:

- C1: los 14 accesos públicos se ven, están habilitados y cada uno abre su pantalla.
- C2: la rejilla `menu-modes` va bajo «Jugar». Tiene 2×2 placas del mismo tamaño, con «Camino» y «Entrena» arriba y «Desafío diario» y «Tu jugador» abajo, y su ancho es el de «Jugar».
- C3: la chapa `menu-tin` se ve entre la rejilla y la ayuda, de borde a borde y en color `--line`.
- C4: la ayuda (`menu-links`: «¿Cómo se juega?», guiada y «Récords») y los ajustes (`menu-more`: «Aceptar reto», «Ajustes» y «Créditos») van bajo la chapa, sin fondo y con letra más pequeña que las placas. Las placas sí tienen fondo.
- C5: los interruptores van al final y miden 46 u.
- C6: bajo el póster hay como mucho 6 filas de botones, y `menu-art` mide de alto al menos su ancho × 160/390, así que el dibujo se pinta a todo el ancho.
- C7: ningún texto se corta en ES ni en EN.

Los tests anteriores que fijaban la geometría vieja se actualizan a esta spec, sin relajar su intención:

- `ZShotDrillMenuLayoutTests.Menu_EntryFitsUnderJugar`: «Entrena» es una placa de la rejilla bajo «Jugar», alineada con su borde derecho, de 48 u y 15 px.
- `ZGuidedRallyLayoutTests`: el acceso guiado va en `menu-links`, justo después de «¿Cómo se juega?».

### 5.1 Ajuste tras la primera corrida GREEN (antecedente)

El RED (`f5001aa4`) fijaba celdas e interruptores de 44 u. En la primera corrida GREEN, Unity ajustó esos 44 u a entre 43,80 y 43,96 u en los teléfonos, por debajo de la regla de 44 u de los tests anteriores (`MenuAndCredits_EveryButtonIsAtLeast44PtBothWays` y `Menu_OffersTheHand_AndRemembersIt`). Se suben a 46 u, la altura que ya tenían los interruptores, y C5 pasa a 46 u. El cambio es más estricto con el tamaño del dedo, no más laxo. En `08cb5d85`, la igualdad de anchos de las placas se cotejaba con un píxel físico de tolerancia (0,57 u en el SE), porque la corrida midió 187,23 contra 186,66 u: Unity ajusta cada borde al píxel. La revisión r1 de Codex lo señaló como un cambio de criterio sin autorización, y r2 lo retira (§5.2).

### 5.2 r2: C2 vuelve a ±0,5 u, resuelto desde el layout

- **RED** (`4e6009fa`): C2 en `ZStartMenuCleanupTests` y la comparación de anchos de `ZShotDrillMenuLayoutTests.Menu_EntryFitsUnderJugar` vuelven a la tolerancia original de ±0,5 u. Sobre el layout de `08cb5d85` fallan 3 de 40 por aserción, los tres en el SE: 187,23 contra 186,66 u. Evidencia: `docs/validation/evidence/2026-12-20-start-menu-cleanup/red-r2.tsv`.
- **Arreglo**: con `flex-grow`, cada placa medía (ancho de «Jugar» − 6 u) / 2, un número fraccionario de píxeles, y el ajuste al píxel de sus bordes dejaba una placa un píxel más ancha que la otra. Ahora `FirstRunFlow.FitModes` da a las cuatro placas el mismo ancho, un número entero de píxeles físicos (`scaledPixelsPerPoint`), y la fila reparte el sobrante en el hueco central (`justify-content: space-between`). Un borde desplazado en un número entero de píxeles se ajusta igual, así que las placas miden lo mismo en todos los teléfonos. Las de la derecha siguen terminando en el borde de «Jugar». El hueco mide 6 u como mínimo.
- **GREEN**: 343 de 343 en las 13 clases del menú y sus vecinas, con 40 de 40 en las dos clases de C2 (los 6 teléfonos de `Menu_EntryFitsUnderJugar`). Evidencia: `green-r2.tsv`.

## 6. Fuera de alcance

- Textos nuevos, subtítulos, badges, el póster y su ilustración, y la marca.
- Las demás pantallas (Ajustes, Camino, Entrena, Desafío diario, Reto, Créditos y Récords).
- Quitar los interruptores duplicados en Ajustes, o pasar «Créditos» a Ajustes. Se descartó para que no desaparezca ningún acceso del menú.
- La altura frágil de `48.3px` de `menu-more` (#207–#209). Desaparece con la rejilla nueva, pero esta spec no la trata como objetivo.

## 7. Enmienda del 23 dic 2026: «Mi Titán» tiene su botón

Rafael probó la 1.1.0 (2484) y no encontró Mi Titán, que solo estaba dentro de «Tu jugador». Citas literales, copiadas por el servidor desde otra sesión: «Yap perfecto está weno, solo que está un poco escondido mi titán. No lo vi la verdad por eso vine a preguntar». A la propuesta de darle su propio botón en la portada («¿Lo encargo para la próxima build de prueba?») respondió: «Si dale, igual con el prototipo puedes agregarlo. Ahí tiene que venir una mejora completa al menú».

Lo que cambia:

- Los accesos públicos pasan de 14 a **15**: se suma `menu-titan`. Es consecuencia directa del botón aprobado.
- **Lugar (DELEGADA a Claude, no es un sí de Rafael):** una barra de 48 u, del ancho de «Jugar», encima del póster. Así no se toca nada de lo demás: la rejilla sigue en 2×2, bajo el póster sigue habiendo como mucho 6 filas y el dibujo se pinta a todo el ancho.
- **Texto:** «Crear mi Titán» sin Titán y «Mi Titán» con él. Son textos que ya existían.

Criterios nuevos y precisados, en SE y Pro, ES y EN:

- C1: son 15 accesos. `menu-titan` abre el creador o la ficha.
- C6: las 6 filas se cuentan bajo el póster, como dice su texto. Encima solo puede estar `menu-titan`.
- C8: `menu-titan` mide 48 u, llega de borde a borde de «Jugar», no toca el dibujo del póster y se lee entero.

El rediseño completo del menú se dibuja aparte y no forma parte de este cambio.
