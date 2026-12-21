# Retoque del menú inicial (SP-92)

20 dic 2026. Encargo aprobado por Rafael vía SC-Lead: limpiar y jerarquizar la pantalla de inicio sin quitar ningún modo ni función. Autoría: Claude (Opus 5.5), con `/frontend-design`. La revisión de Claude sobre su propio trabajo no es independiente (AGENTS §2).

## 1. Problema (auditoría del menú en `d3c96308`)

Capturas del estado anterior: `docs/validation/evidence/2026-12-20-start-menu-cleanup/before/`.

Bajo el póster hay 13 accesos públicos repartidos en 7 filas que tienen casi el mismo peso:

1. «Jugar» (76 pt, amarillo).
2. «Camino a Los Ángeles» | «Tu jugador» (placas de 48 pt).
3. «Entrena tu golpe» (placa de 48 pt a todo el ancho).
4. «¿Cómo se juega?» | «Récords» | «Créditos» (texto suelto).
5. «Desafío diario» | «Aceptar reto» | «Ajustes» (texto suelto).
6. «Práctica guiada» o «Repetir tutorial» (texto suelto, solo en su fila).
7. «Sonido» | «Música» | «Mano» (interruptores con borde).

Ruido detectado:

- **Un modo de juego enterrado.** «Desafío diario» es una forma de jugar, pero está entre los accesos utilitarios, con el mismo aspecto que «Créditos».
- **Tres filas de texto suelto** en Rubik Bold de color tiza, el mismo tipo y color que las placas. No se distinguen de las placas ni entre sí. Los 48 pt de cada botón invisible dejan huecos desiguales entre una fila y otra.
- **Una fila huérfana.** «Repetir tutorial» va solo y centrado en su fila, sin relación visual con «¿Cómo se juega?».
- **Lecturas confusas en inglés.** «Daily challenge» y «Accept challenge» quedan pegados en la misma fila y se confunden.
- **Alineaciones mezcladas.** «Camino» y «Tu jugador» centran el texto, «Entrena» lo alinea a la izquierda y los enlaces lo centran en su celda.
- **Sin separación por grupos.** Todos los espacios miden 10 pt: nada indica dónde termina el juego y dónde empiezan los ajustes.

## 2. Jerarquía propuesta

La idea sale del propio deporte: la **chapa** (*tin*), la franja roja al pie del frontón. Lo que está sobre la chapa está en juego y lo que queda debajo ya no es juego. El menú se ordena igual. La chapa ya existe en la identidad Cobre (`sc-menu-tin` en las demás pantallas).

```
┌───────────────────────────────┐
│     póster (crece)            │
│      SQUASH TITANS            │
│   Apunta, carga y suelta.     │
│ ┌───────────────────────────┐ │  1. Jugar: la pelota, 76 pt
│ │ Jugar                   ▶ │ │
│ └───────────────────────────┘ │
│ ┌────────────┐ ┌────────────┐ │  2. Modos: rejilla 2×2 de placas
│ │⛰ Camino a  │ │◎ Entrena tu│ │     de 48 pt, con símbolo y labio
│ │  Los Ángeles│ │  golpe     │ │
│ ├────────────┤ ├────────────┤ │
│ │▦ Desafío   │ │👕 Tu jugador│ │
│ │  diario    │ │            │ │
│ └────────────┘ └────────────┘ │
│ ═══════════ chapa ═══════════ │  franja arcilla de 3 pt a sangre
│ ¿Cómo se juega?  Práctica  Récords │  3. Ayuda y más: texto tenue
│ Aceptar reto   Ajustes   Créditos  │     13 pt, sin fondo
│ [Sonido: sí][Música: sí][Mano]│  4. Interruptores con borde, 12 pt
└───────────────────────────────┘
```

| Nivel | Contenido | Tratamiento |
|---|---|---|
| 1 | «Jugar» | Sin cambios: amarillo pelota, Barlow 36 px, 76 pt. Sigue siendo lo más grande. |
| 2 | «Camino a Los Ángeles», «Entrena tu golpe», «Desafío diario», «Tu jugador» | Rejilla 2×2 de placas iguales (48 pt, 15 px Rubik Bold, tiza sobre `#382d3a`, labio inferior de 3 pt). Símbolo coral a la izquierda y texto alineado a la izquierda, en hasta dos líneas. «Desafío diario» sube aquí con un símbolo de calendario nuevo. |
| — | Chapa | Franja de 3 pt en `--line` (`#a53624`), de borde a borde. Separa el juego del resto. |
| 3 | «¿Cómo se juega?», «Práctica guiada»/«Repetir tutorial», «Récords»; «Aceptar reto», «Ajustes», «Créditos» | Dos filas de tres, con celdas de 46 pt y sin fondo. Rubik Bold de 13 px en `--glass-soft` (`#e0c8bf`), más tenue que las placas. La ayuda va junta en la primera fila. En la segunda, «Aceptar reto» queda lejos de «Desafío diario». |
| 4 | «Sonido», «Música», «Mano» | Interruptores con borde de 46 pt y 12 px. El estado apagado sigue marcado en cobre (`sc-toggle--off`). |

Espacios: 6 pt dentro de un grupo y 12–14 pt entre grupos. La rejilla de modos y las filas de abajo comparten el mismo ancho y los mismos bordes.

Paleta (Cobre, sin colores nuevos): fondo `--ink` `#211c26`, placa `#382d3a`, texto `--glass-text` `#fff3dc`, texto tenue `--glass-soft` `#e0c8bf`, chapa `--line` `#a53624`, pelota `--dot` `#eafa52` y símbolos coral `#ff7b56`. Tipos: Barlow Condensed ExtraBold Italic para la marca y «Jugar», Rubik Bold para el resto.

## 3. Qué queda delante y qué se condensa

- **Delante:** «Jugar» y los cuatro modos.
- **Se reordena:** «Desafío diario» sube a los modos. «Tu jugador» pasa a la segunda fila de modos. «Práctica guiada» o «Repetir tutorial» entra en la fila de ayuda, junto a «¿Cómo se juega?». «Aceptar reto» pasa a la fila de «Ajustes» y «Créditos».
- **Se atenúa:** la ayuda, los ajustes, los créditos y los interruptores, que quedan bajo la chapa con texto más pequeño y tenue.
- **Se condensa:** pasan de 7 filas a 6 y de cinco tratamientos visuales a tres (pelota, placa y texto tenue, más los interruptores).

## 4. Invariantes

1. Ningún acceso desaparece. Los 13 accesos públicos siguen en el menú, con su nombre de elemento (`menu-play`, `menu-career`, `menu-player`, `menu-drill`, `menu-daily`, `menu-howto`, `menu-guided-rally`, `menu-records`, `menu-challenge`, `menu-settings`, `menu-credits`, `menu-sound`, `menu-music`, `menu-hand`), su texto, su acción y su estado habilitado. También siguen `menu-practice` (DEV) y `menu-build` (DEV).
2. Paridad ES/EN: no hay textos nuevos ni cambios de texto, y todas las claves siguen en `LocStrings.cs`.
3. En el iPhone SE (375×667) y el iPhone Pro (402×874), en ES y EN, todo cabe en el área segura, sin cortes ni solapamientos. Cada botón mide al menos 44 pt y el texto mantiene el contraste AA.
4. «Jugar» sigue siendo el botón de mayor área (al menos 1,4 veces cualquier otro) y la marca, el texto más grande.
5. El póster no se achica: en el SE y el Pro, el dibujo (artboard de 390×160) se pinta a todo el ancho de la pantalla, como en `d3c96308`.
6. Cero cambios en física, solver, timing, `DefaultPreset.json`, SimulationKey, umbrales ni en las zonas de §4/§7. No se toca ninguna otra pantalla.

## 5. Criterios de aceptación (tests)

`ZStartMenuCleanupTests`, en SE y Pro, ES y EN:

- C1: los 13 accesos públicos se ven, están habilitados y cada uno abre su pantalla.
- C2: la rejilla `menu-modes` va bajo «Jugar» (los anchos iguales se cotejan con la tolerancia de un píxel físico, porque Unity ajusta los bordes a píxel). Tiene 2×2 placas del mismo tamaño, con «Camino» y «Entrena» arriba y «Desafío diario» y «Tu jugador» abajo, y su ancho es el de «Jugar».
- C3: la chapa `menu-tin` se ve entre la rejilla y la ayuda, de borde a borde y en color `--line`.
- C4: la ayuda (`menu-links`: «¿Cómo se juega?», guiada y «Récords») y los ajustes (`menu-more`: «Aceptar reto», «Ajustes» y «Créditos») van bajo la chapa, sin fondo y con letra más pequeña que las placas. Las placas sí tienen fondo.
- C5: los interruptores van al final y miden 46 pt.
- C6: bajo el póster hay como mucho 6 filas de botones, y `menu-art` mide de alto al menos su ancho × 160/390, así que el dibujo se pinta a todo el ancho.
- C7: ningún texto se corta en ES ni en EN.

Los tests anteriores que fijaban la geometría vieja se actualizan a esta spec, sin relajar su intención:

- `ZShotDrillMenuLayoutTests.Menu_EntryFitsUnderJugar`: «Entrena» es una placa de la rejilla bajo «Jugar», alineada con su borde derecho, de 48 pt y 15 px.
- `ZGuidedRallyLayoutTests`: el acceso guiado va en `menu-links`, justo después de «¿Cómo se juega?».

### Ajuste tras la primera corrida GREEN

El RED (`f5001aa4`) fijaba celdas e interruptores de 44 pt. En la primera corrida GREEN, Unity ajustó esos 44 pt a entre 43,80 y 43,96 u en los teléfonos, por debajo de la regla de 44 pt de los tests anteriores (`MenuAndCredits_EveryButtonIsAtLeast44PtBothWays` y `Menu_OffersTheHand_AndRemembersIt`). Se suben a 46 pt, la altura que ya tenían los interruptores, y C5 pasa a 46 pt. El cambio es más estricto con el tamaño del dedo, no más laxo. La igualdad de anchos de las placas se coteja con un píxel físico de tolerancia (0,57 u en el SE). La corrida midió 187,23 contra 186,66 u, porque Unity ajusta cada borde al píxel.

## 6. Fuera de alcance

- Textos nuevos, subtítulos, badges, el póster y su ilustración, y la marca.
- Las demás pantallas (Ajustes, Camino, Entrena, Desafío diario, Reto, Créditos y Récords).
- Quitar los interruptores duplicados en Ajustes, o pasar «Créditos» a Ajustes. Se descartó para que no desaparezca ningún acceso del menú.
- La altura frágil de `48.3px` de `menu-more` (#207–#209). Desaparece con la rejilla nueva, pero esta spec no la trata como objetivo.
