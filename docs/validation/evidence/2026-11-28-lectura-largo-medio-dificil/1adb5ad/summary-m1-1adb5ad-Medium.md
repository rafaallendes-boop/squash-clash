# Lectura del swing · m1-1adb5ad-Medium

cells: 12 filas; defense: 73504; swing-read: 104321

## 1. Celdas (cells.tsv)

| Estilo | % humano fondo-max | % humano fondo-085 | % humano corto-drop | % humano medio-suave | % rival no llega fondo-max | % rival no llega fondo-085 |
|---|---|---|---|---|---|---|
| Fondista | 81,2 | 58,5 | 45,7 | 27,2 | 4,7 | 0,7 |
| Definidor | 85,9 | 51,7 | 10,1 | 8,0 | 4,6 | 0,6 |
| Completo | 91,9 | 55,6 | 28,2 | 20,7 | 5,4 | 0,6 |

## 2. Defensa (defense.tsv; d = todas, c = contactos)

fondo-max + fondo-085:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 22078 | 0,167 | 14,7 | 0,567 | 10,4 |
| Definidor | 27336 | 0,058 | 16,4 | 0,550 | 7,5 |
| Completo | 24090 | 0,100 | 15,6 | 0,625 | 8,9 |

fondo-max:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 5705 | 0,108 | 17,5 | 0,642 | 18,1 |
| Definidor | 6930 | 0,017 | 22,7 | 0,683 | 14,6 |
| Completo | 5239 | 0,042 | 19,7 | 0,708 | 19,5 |

fondo-085:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 16373 | 0,208 | 13,7 | 0,533 | 7,7 |
| Definidor | 20406 | 0,092 | 14,3 | 0,492 | 5,1 |
| Completo | 18851 | 0,133 | 14,5 | 0,592 | 6,0 |

## 3. Lecturas (swing-read.tsv)

| Estilo | n lecturas | % erradas | % Dirección | % Largo | anticipación med (ms) |
|---|---|---|---|---|---|
| Fondista | 31888 | 24,7 | 12,5 | 12,3 | 102,6 |
| Definidor | 37607 | 25,2 | 12,8 | 12,4 | 102,6 |
| Completo | 34826 | 25,2 | 12,7 | 12,5 | 102,6 |

Grupo fondo:

| Estilo | Lectura | n | % rival no llega | % perdidos en el acto | holgura rival med (s) |
|---|---|---|---|---|---|
| Fondista | Right | 16912 | 1,1 | 10,1 | 0,200 |
| Fondista | Wrong | 5604 | 4,5 | 18,3 | 0,000 |
| Fondista | Direction | 2811 | 3,2 | 13,1 | 0,083 |
| Fondista | Length | 2793 | 5,8 | 23,6 | 0,000 |
| Definidor | Right | 20838 | 1,0 | 7,4 | 0,083 |
| Definidor | Wrong | 7000 | 4,3 | 14,4 | 0,000 |
| Definidor | Direction | 3572 | 2,8 | 10,3 | 0,017 |
| Definidor | Length | 3428 | 5,9 | 18,8 | 0,000 |
| Completo | Right | 18317 | 1,1 | 8,6 | 0,125 |
| Completo | Wrong | 6228 | 4,2 | 16,5 | 0,000 |
| Completo | Direction | 3149 | 3,2 | 11,4 | 0,042 |
| Completo | Length | 3079 | 5,2 | 21,8 | 0,000 |

Grupo corto-drop:

| Estilo | Lectura | n | % rival no llega | % perdidos en el acto | holgura rival med (s) |
|---|---|---|---|---|---|
| Fondista | Right | 0 | — | — | — |
| Fondista | Wrong | 0 | — | — | — |
| Fondista | Direction | 0 | — | — | — |
| Fondista | Length | 0 | — | — | — |
| Definidor | Right | 0 | — | — | — |
| Definidor | Wrong | 0 | — | — | — |
| Definidor | Direction | 0 | — | — | — |
| Definidor | Length | 0 | — | — | — |
| Completo | Right | 0 | — | — | — |
| Completo | Wrong | 0 | — | — | — |
| Completo | Direction | 0 | — | — | — |
| Completo | Length | 0 | — | — | — |

Grupo medio-suave:

| Estilo | Lectura | n | % rival no llega | % perdidos en el acto | holgura rival med (s) |
|---|---|---|---|---|---|
| Fondista | Right | 7087 | 0,0 | 4,3 | 0,708 |
| Fondista | Wrong | 2285 | 0,3 | 4,5 | 0,533 |
| Fondista | Direction | 1164 | 0,6 | 5,5 | 0,550 |
| Fondista | Length | 1121 | 0,0 | 3,4 | 0,525 |
| Definidor | Right | 7289 | 0,0 | 0,7 | 0,433 |
| Definidor | Wrong | 2480 | 1,4 | 2,7 | 0,375 |
| Definidor | Direction | 1255 | 2,7 | 4,5 | 0,250 |
| Definidor | Length | 1225 | 0,0 | 0,8 | 0,408 |
| Completo | Right | 7730 | 0,0 | 2,2 | 0,700 |
| Completo | Wrong | 2551 | 0,6 | 3,0 | 0,483 |
| Completo | Direction | 1265 | 1,3 | 4,3 | 0,508 |
| Completo | Length | 1286 | 0,0 | 1,7 | 0,475 |

