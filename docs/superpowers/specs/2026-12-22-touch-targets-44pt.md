# Zonas táctiles de 44 pt en el iPhone SE (RAL-211, SP-95)

22 dic 2026 · base `main` `bea9ff95` · rama `rafaallendes-boop/ral211-touch-targets-44pt`. Rafael eligió este trabajo el 22 dic 2026 a las 07:17 hora de Chile, en la tarjeta «¿Qué sumamos en paralelo con Claude para aprovechar los tokens?» del chat de SC-Lead. Auditoría, spec y diseño: Claude (`claude-opus-5-6`) con `/frontend-design`. El código lo escribe un subagente Claude Sonnet (AGENTS §2, 22 nov). Una revisión de Claude sobre este trabajo no es independiente si la hace la misma sesión; la hará una sesión nueva.

## 1. Alcance

El issue pide: «Auditoría global de las zonas táctiles para confirmar ≥ 44 pt reales en iPhone SE». Es el ítem que dejó aparte [el retoque del menú](2026-12-20-start-menu-cleanup.md) (§2.1). El SE es el peor caso: 375×667 pt a 2x.

- 1 u de panel = √((750·1334)/(390·844)) = 1,7434 px = 0,872 pt.
- 44 pt = 88 px = **50,47 u**. Una zona de 51 u mide 88,9 px y, ajustada al píxel, nunca baja de 88.

| Alto dibujado | En el SE | Dónde |
|---|---|---|
| 46 u | 40,1 pt | Enlaces e interruptores del menú, «Pausa», «Salir» de la tanda, tarjeta de resultado, repetición, clip, pie de Camino, «Mostrar antes de jugar» |
| 48 u | 41,8 pt | Placas del menú, segmentos de nivel, formato, idioma de tanda, etapas de Camino, tutorial guiado, «Tu jugador», «Saltar» y «Volver» de «Prepara el partido» |
| 50 u | 43,6 pt | Botones de «Entrena», «Desafío diario», «Aceptar reto» y fin de tanda, «Compartir» del clip |
| 52 u o más | ≥ 45,3 pt | Ajustes, enlaces de tienda, tutorial, tarjeta de pausa, «Jugar», «Volver» de las pantallas. **Ya cumplen** |

«Seguir» ya calcula su tamaño en pt ([spec](2026-12-01-seguir-pulgar.md) §3) y cumple.

**Fuera de alcance:** los controles que solo existen en DEV (`dev-toggle`, `dev-bar`, `dev-panel`, `menu-practice`, `rally-toggle`, `rally-match`, `rally-rematch`, `rally-demo`, `match-result-leave`), la ventana de selección del Editor, el escalado de `AppPanelSettings.asset`, los textos, `GesturePreview.cs` y los tests, specs y umbrales existentes.

## 2. Diseño

**La zona táctil crece; el dibujo no.** La zona táctil es la región donde un toque activa el botón. Hoy es idéntica al rectángulo pintado. Entre casi todos los botones hay 4–12 u de hueco que no responden a nada, y con 3–6 u de ese hueco alcanza para 44 pt. Así la jerarquía que Rafael aprobó en el menú, la tarjeta compacta y las alturas que fijan los tests (48 y 46 ±0,5 u) quedan como están.

- **Almohadilla (`TouchTarget`).** Un hijo transparente y absoluto del `Button`, que sobresale arriba y abajo lo que falta. UI Toolkit entrega el toque al hijo, y `Clickable` lo cuenta como del botón: misma acción, un solo clic, mismo estado presionado. `OverUi` lo reconoce sin cambios, porque su ancestro es un `Button`.
- **Ancho del texto.** Un `Button` con hijos deja de medir su texto. Donde el ancho sale del texto (tarjeta de resultado, «Pausa», «Salir», «Ver repetición» sin clip, tutorial guiado y «Volver» de «Tu jugador»), un segundo hijo invisible con el mismo texto conserva esa medida.
- **Reparto.** Cada par de vecinos reparte su hueco sin solaparse. Una almohadilla nunca tapa la parte pintada de otro control.
- **Donde no hay hueco, crece el botón.** Las etapas de Camino están a 1 u de distancia, en una lista que se desplaza: pasan de 48 a 51 u. Los botones de 50 u pasan a 51 u (medio punto).

| Zona | Extensión (arriba / abajo, u) |
|---|---|
| Placas del menú (48) | 2 / 2, en huecos de 6 |
| Enlaces: ayuda (46) · más (46) | 5 / 0 · 0 / 5 |
| Interruptores del menú (46) | 2 / 4 |
| Segmentos (48 en fila con borde de 2) | hasta el borde de la fila: 52 |
| «Mostrar antes de jugar» (46) · «Saltar» y «Volver» (48) | 3 / 3 · 3 / 1 |
| Pie de Camino (46) | 0 / 6 |
| «Pausa» y «Salir» de la tanda (46) | 3 / 3 |
| Tarjeta de resultado (46) | 3 / 2 por fila; el margen superior de los botones pasa de 2 a 3 y el del contenedor de la tarjeta compacta, de 2 a 1: con una sola fila la tarjeta mide lo mismo que en `main` |
| Oferta de jugar sin ayuda (46) | 4 / 2 |
| Píldora y controles de la repetición, clip (46) | 3 / 3 |
| Tutorial guiado (48, separación de 4) | 2 / 2 |
| «Tu jugador»: «Volver» (48) · flechas (48×48) | 2 / 2 · 2 por lado |

Descartado:

1. **Agrandar los botones a 51 u.** Choca con `ZShotDrillMenuLayoutTests` y con C2 y C5 de `ZStartMenuCleanupTests`, y le quita al resultado el espacio que deja libres a los jugadores.
2. **Cambiar el escalado del panel.** Mueve toda la app en todos los teléfonos; la spec del menú lo excluye.
3. **Ampliar la zona desde el filtro de gestos.** Toca el contrato del gesto (AGENTS §4) y obligaría a reenviar toques a mano.

## 3. Criterios de aceptación

`ZTouchTargetTests`, PlayMode, en el SE, en ES y EN, con la vista del jugador. La zona se mide con `panel.Pick`, el mismo camino que sigue un toque real, no con `worldBound`.

- **T1.** En cada pantalla de §4, cada `Button` visible tiene una zona de **≥ 88 × 88 px (44 × 44 pt)**, sin tolerancia: desde su centro, y en píxeles, `Pick` resuelve a ese botón en 88 px seguidos de alto y de ancho, y en todo el cuadrado de 88 px de lado que esos tramos definen.
- **T2.** Ninguna zona tapa a otra: en toda la parte pintada de cada botón (una rejilla con 1 px de margen), `Pick` resuelve a ese botón.
- **T3.** Un toque real (bajar y levantar) en la zona agregada, fuera del dibujo, ejecuta la acción una sola vez: menú, «Pausa» y «Revancha».
- **T4.** En el partido, un dedo en la zona agregada de «Pausa» queda filtrado (`UiBlocker` verdadero), y 6 u por debajo de la zona no.
- **T5.** El ancho de un botón que mide su texto sigue al texto cuando cambia: «Pausa» → «Reanudar».
- **T6.** Los tests existentes siguen en verde sin editarlos.

Si T6 falla por un choque con un test existente, se registra y se consulta; no se edita el test.

## 4. Pantallas

Menú (guiada pendiente y vista) · tutorial, 6 pasos · Créditos · Récords · Ajustes · Dificultad · Aceptar reto · Desafío diario · Entrena tu golpe · Prepara el partido · Tu jugador · Camino a Los Ángeles (las 16 etapas, pie y pregunta) · tutorial guiado (lección, error, suspendido y resumen) · encabezado del partido · «Seguir» · tarjeta de pausa · resultado (simple, oferta de práctica, compartir, siguiente etapa, retar, devolver y jugar sin ayuda) · píldora con y sin clip · repetición · clip (creando y listo) · barra de tanda · fin de tanda (suelta y enlazada).

La portada de etapa, la placa «vs» y «Toca para continuar» responden en toda la pantalla o en su capa, así que no tienen botón que medir. El campo de código del reto mide 52 u.
