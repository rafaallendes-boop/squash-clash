# Menú de inicio con el Titán al frente

24 dic 2026. Rafael eligió este diseño en el prototipo el 23 dic («con el titán al frente») y el 24 dic a las 09:18, hora de Chile, pidió pasarlo a Unity: «Si, empieza con todo». Autoría: Claude, con `/frontend-design`. La revisión de Claude sobre su propio trabajo no es independiente (AGENTS §2).

Sustituye a la jerarquía de [2026-12-20-start-menu-cleanup.md](2026-12-20-start-menu-cleanup.md) y a su enmienda del 23 dic. Solo cambia el menú de inicio, y en Ajustes y «Entrena tu golpe» se suma un botón. No toca `RallyParams`, física, timing, umbrales ni las zonas de AGENTS §4.

## 1. Idea

La barra de Mi Titán se perdía entre quince accesos con peso parecido. Ahora tu Titán **es** la portada: ocupa la parte más grande de la pantalla, con su cara y su ropa, y tocar cualquier punto del dibujo lo abre. Debajo queda lo que se hace al abrir el juego: jugar, seguir el camino o elegir otro modo. Lo que se configura una vez sale de la portada.

```
┌───────────────────────────────┐
│ SQUASH            (sol)  [aj] │  portada: marca, Titán, Ajustes
│  TITANS          ┌─────┐      │
│ Apunta, carga…   │Titán│      │
│▓ Mi Titán ▓▓▓▓▓▓▓▓▓ 120 mon. ›│  placa de 64 u, de borde a borde
│ ┌──────────────┐ ┌──────────┐ │
│ │ Jugar        │ │Tu jugador│ │  76 u
│ └──────────────┘ └──────────┘ │
│ ┌ Camino a Los Ángeles ─────┐ │
│ │ Continuar etapa 5    (cara)│ │  90 u, empieza la etapa
│ │ Contra Feña Riquelme       │ │
│ └────────────────────────────┘ │
│ [Camino]  [Entrena]  [Diario] │  tres placas iguales de 78 u
│ ═══════════ chapa ═══════════ │
│ ¿Cómo se juega? Récords Reto  │  texto tenue, 46 u
└───────────────────────────────┘
```

Los tamaños se miden en unidades de panel (u), como en la spec del 20 dic. El área táctil de cada botón cumple 44 pt reales en el iPhone SE ([2026-12-22-touch-targets-44pt.md](2026-12-22-touch-targets-44pt.md)).

## 2. Dónde queda cada acceso

| Antes, en el menú | Ahora |
|---|---|
| Mi Titán | Portada: el dibujo entero y su placa |
| Jugar | Menú |
| Tu jugador | Menú, al lado de «Jugar», con la cara del elegido. Con el Titán en uso abre su ficha, como antes, y desde ahí se llega a los demás jugadores |
| Camino a Los Ángeles | Menú: la placa abre la lista de etapas; la tarjeta nueva empieza la que toca |
| Entrena tu golpe, Desafío diario | Menú, placas |
| ¿Cómo se juega?, Récords, Aceptar reto | Menú, bajo la chapa |
| Ajustes | Portada, esquina superior derecha |
| Sonido, Música, Mano | Ajustes, donde ya estaban |
| Créditos | Ajustes (`settings-credits`); «Volver» regresa a Ajustes |
| Práctica guiada / Repetir tutorial | «Entrena tu golpe» (`drills-guided-rally`). La primera vez, esa placa y todas las formas de jugar abren la práctica guiada, como antes |

Diez accesos siguen a un toque y cinco quedan a dos. `menu-practice` y `menu-build` siguen solo en DEV.

**Torneos.** El diseño elegido muestra una placa «Torneos». Ese modo no existe en Unity, así que no hay botón ni anuncio: la fila tiene tres placas iguales que ocupan todo el ancho. Cuando exista, la fila admite otra; `FitModes` reparte el ancho entre las que haya.

## 3. Contenido

- **Placa del Titán.** Con Titán: «Mi Titán», nombre y nivel, monedas y una barra con lo que lleva hacia el próximo nivel. Sin Titán: una silueta con un signo de pregunta, «Crear mi Titán» y «Elige su cara y su ropa». Con las herramientas DEV o un guardado de una versión más nueva, Mi Titán no se ofrece (como hasta ahora) y en la portada aparece el jugador elegido, sin placa.
- **Tarjeta del camino.** «Empezar etapa 1», «Continuar etapa N», «Jugar la gran final» o «Camino completo», y contra quién. Tocarla empieza esa etapa con las mismas reglas que la lista (práctica guiada la primera vez, afiche de los jefes). Con el camino completo abre la lista.
- **Cara del rival.** Es el aspecto con el que sale a la cancha según su estilo, en vestuario visitante. Dos rivales del mismo estilo se ven iguales, también en el partido.

El dibujo del Titán, la silueta y las caras se pintan con vectores a partir de los mismos datos de vestuario que usa el personaje de la cancha (`TitanLook`, `PlayerKit`). No hay imágenes nuevas.

## 4. Criterios

En iPhone SE (375×667) y 16 Pro (402×874), español e inglés. Los comprueba `ZTitanMenuTests` salvo donde se indica.

- **M1.** Los quince accesos de antes siguen: diez en el menú y cinco un toque más adentro. Cada uno se ve, está habilitado y abre su pantalla.
- **M2.** Orden y medidas del dibujo de §1. La portada ocupa al menos el 40 % del alto; su placa y la chapa llegan de borde a borde; las tres placas miden lo mismo (±0,5 u). Todo cabe en el área segura sin solaparse.
- **M3.** Cualquier punto de la portada bajo la fila de Ajustes abre el Titán. El centro de Ajustes abre Ajustes. Un toque a 2 u por encima o por debajo de las tres placas y de «Tu jugador» también cuenta, como en el menú anterior.
- **M4.** La placa dice lo que dice §3, con y sin Titán, y con 0, 1 y varias monedas.
- **M5.** La tarjeta dice la etapa y el rival con 0, 4, 15 y 16 etapas ganadas, y su toque hace lo de §3. Los textos los fija también `CareerLadderTests`.
- **M6.** Ningún texto se corta, con un nombre de 12 letras anchas, nivel 50 y 9999 monedas.
- **M7.** «Jugar» es el único botón amarillo y el de letra más grande; la marca es el texto más grande (`ZUiLookTests`).
- **M8.** El cielo llega al borde superior de la pantalla, por detrás de la barra de estado, y termina con la portada.

## 5. Criterios anteriores que dejan de valer

Son consecuencia del diseño que eligió Rafael. Ninguno se cambia para ocultar un fallo, y se listan para que los confirme al ver el menú.

- 20 dic, invariante 4: «Jugar» tenía 1,4 veces el área de cualquier otro botón. La placa del Titán y la tarjeta del camino son más anchas. Lo reemplaza M7.
- 20 dic, invariante 1 y C1: todos los accesos en el menú. Lo reemplaza M1.
- 20 dic, C2, C4 y C5: rejilla 2×2, segunda fila de enlaces e interruptores. Lo reemplaza M2.
- 20 dic, invariante 5, C6 y C8: el póster y la barra de 48 u. Ya no existen; los reemplazan M2 y M3.
- Siguen C3 (chapa) y C7 (nada cortado), dentro de M2 y M6.

## 6. Decisiones DELEGADAS a Claude

No son un sí de Rafael.

- Cuáles cinco accesos pasan a un segundo toque, y a qué pantalla.
- Tres placas en lugar de cuatro mientras no exista Torneos.
- La tarjeta empieza la etapa sin pasar por la lista.
- La cara del rival según su estilo.
- El jugador elegido en la portada cuando Mi Titán no se ofrece.

## 7. Fuera de alcance

Torneos, Santi jugable, compras, copa con marca y circuito semanal.
