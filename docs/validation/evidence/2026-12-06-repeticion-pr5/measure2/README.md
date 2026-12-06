# Medición 2 (paso 0 del brief de layout, 6 dic 2026): franjas libres para una píldora fuera de la tarjeta

Fuera de las puertas. Arnés temporal `ZTmpMeasure2Tests` (24 casos, todos «pasan» porque solo miden; borrado después, como el de `measure/`). Mismo cálculo de cajas de cuerpo que `ZCompactResultCardTests` (esquinas de `MeshRenderer.bounds` sin `Contact shadow`, proyectadas con `Camera.main`), partido a mano sin gestos como en `ZReplayButtonTests`. Unidades: las del panel (`worldBound`). Datos crudos: `rows.csv` (144 filas: perfil, vista, estilo, estado, y 15 medidas) y `playmode-measure2.xml`. Cuerpos con la raqueta arriba (saludo en su punto más alto) y en reposo: el borde alto no cambió.

Se midieron las dos franjas candidatas:

- **A. Entre el borde inferior del cuerpo más bajo y el borde alto de la tarjeta** (la franja «sobre la tarjeta»). Es el mínimo entre los tres estilos de rival.
- **B. Entre el borde inferior de `boot-header` y el borde alto del cuerpo más alto** (la franja «bajo la cabecera», sin tarjeta de por medio; no depende del contenido de la tarjeta).

## B. Bajo la cabecera, hasta el cuerpo más alto (≥ 44 u necesarios)

| Perfil | Vista | Borde inferior de la cabecera | Borde alto del cuerpo más alto | Franja libre |
|---|---|---|---|---|
| SE-375x667 | jugador | 159.8 | 418.4 | **258.6** |
| SE-375x667 | DEV | 215.2 | 418.4 | **203.2** |
| Mini-375x812 | jugador | 198.9 | 463.9 | **265.0** |
| Mini-375x812 | DEV | 255.1 | 463.8 | **208.7** |
| Pro-402x874 | jugador | 205.8 | 464.8 | **259.0** |
| Pro-402x874 | DEV | 260.4 | 464.9 | **204.5** |
| ProMax-430x932 | jugador | 199.7 | 464.1 | **264.4** |
| ProMax-430x932 | DEV | 254.7 | 464.1 | **209.4** |

En los 8 perfiles/vistas la franja B mide entre 203 y 265 u (≥ 4 veces los 44 u necesarios), con los tres estilos, y no depende del estado de la tarjeta ni del botón DEV (que está abajo). **Cabe una píldora de ≥ 44 u (con holgura de sobra) en todos los casos: no hace falta omitir el botón.**

## A. Sobre la tarjeta (mínimo sobre los tres estilos; negativo = el cuerpo ya cruza la tarjeta aun sin botón)

| Perfil | Vista | sin nada | golpe | récord | golpe+récord | golpe+4 récords | golpe+5 récords |
|---|---|---|---|---|---|---|---|
| SE-375x667 | jugador | 92.7 | 73.2 | 74.4 | 55.0 | 24.2 | 24.2 |
| SE-375x667 | DEV | 62.4 | 43.0 | 44.1 | 24.7 | -6.1 | -6.1 |
| Mini-375x812 | jugador | 90.0 | 71.3 | 72.0 | 53.3 | 22.1 | 6.5 |
| Mini-375x812 | DEV | 90.0 | 71.3 | 72.0 | 53.3 | 22.1 | 6.5 |
| Pro-402x874 | jugador | 94.9 | 76.5 | 77.5 | 59.1 | 28.4 | 13.3 |
| Pro-402x874 | DEV | 94.9 | 76.5 | 77.5 | 59.1 | 28.4 | 13.3 |
| ProMax-430x932 | jugador | 95.2 | 76.5 | 77.7 | 58.9 | 28.1 | 12.7 |
| ProMax-430x932 | DEV | 95.2 | 76.5 | 77.7 | 58.9 | 28.1 | 12.7 |

La franja A **no sirve en todos los estados**: con 4 o 5 récords mide entre −6,1 y 28,4 u (< 44 u) en los 4 perfiles, y en el SE con la fila DEV ya con «golpe» solo da 43,0 u. Por eso la píldora no va sobre la tarjeta.

## Decisión de colocación
La píldora va en la franja B, centrada, 8 u bajo la capa del resultado (que ya arranca bajo `boot-header`): es el mismo lugar donde la capa de la repetición pone su etiqueta, así que al pulsar «Ver repetición» la píldora se convierte en esa etiqueta. No toca la tarjeta, que queda como en `main`.

Casos donde habría que omitir el botón: **ninguno**.
