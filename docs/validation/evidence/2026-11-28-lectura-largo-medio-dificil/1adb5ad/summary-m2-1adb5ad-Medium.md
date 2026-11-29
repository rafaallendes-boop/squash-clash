# Lectura del swing · m2-1adb5ad-Medium

cells: 12 filas; defense: 71497; swing-read: 102583

## 1. Celdas (cells.tsv)

| Estilo | % humano fondo-max | % humano fondo-085 | % humano corto-drop | % humano medio-suave | % rival no llega fondo-max | % rival no llega fondo-085 |
|---|---|---|---|---|---|---|
| Fondista | 76,7 | 57,8 | 45,7 | 27,5 | 4,1 | 0,9 |
| Definidor | 73,0 | 55,4 | 10,1 | 9,3 | 4,5 | 1,8 |
| Completo | 83,7 | 58,2 | 28,2 | 21,9 | 3,8 | 1,1 |

## 2. Defensa (defense.tsv; d = todas, c = contactos)

fondo-max + fondo-085:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 22561 | 0,233 | 13,9 | 0,525 | 9,8 |
| Definidor | 24481 | 0,108 | 13,8 | 0,433 | 7,9 |
| Completo | 24455 | 0,158 | 14,2 | 0,533 | 8,8 |

fondo-max:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 5725 | 0,175 | 16,5 | 0,550 | 18,4 |
| Definidor | 8090 | 0,067 | 14,4 | 0,508 | 11,8 |
| Completo | 6090 | 0,108 | 15,8 | 0,608 | 17,8 |

fondo-085:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 16836 | 0,267 | 13,1 | 0,517 | 6,8 |
| Definidor | 16391 | 0,142 | 13,6 | 0,408 | 5,9 |
| Completo | 18365 | 0,192 | 13,7 | 0,508 | 5,8 |

## 3. Lecturas (swing-read.tsv)

| Estilo | n lecturas | % erradas | % Dirección | % Largo | anticipación med (ms) |
|---|---|---|---|---|---|
| Fondista | 32048 | 25,1 | 12,8 | 12,3 | 205,1 |
| Definidor | 34761 | 24,5 | 12,0 | 12,6 | 205,1 |
| Completo | 35774 | 24,8 | 12,3 | 12,5 | 205,1 |

Grupo fondo:

| Estilo | Lectura | n | % rival no llega | % perdidos en el acto | holgura rival med (s) |
|---|---|---|---|---|---|
| Fondista | Right | 17229 | 0,9 | 8,7 | 0,267 |
| Fondista | Wrong | 5765 | 4,9 | 19,8 | 0,000 |
| Fondista | Direction | 2956 | 3,8 | 12,7 | 0,125 |
| Fondista | Length | 2809 | 6,1 | 27,3 | 0,000 |
| Definidor | Right | 19010 | 1,2 | 8,2 | 0,133 |
| Definidor | Wrong | 6199 | 8,2 | 17,6 | 0,000 |
| Definidor | Direction | 3073 | 6,6 | 14,4 | 0,042 |
| Definidor | Length | 3126 | 9,8 | 20,9 | 0,000 |
| Completo | Right | 18761 | 0,8 | 7,7 | 0,192 |
| Completo | Wrong | 6175 | 5,5 | 19,3 | 0,000 |
| Completo | Direction | 3052 | 3,8 | 12,0 | 0,075 |
| Completo | Length | 3123 | 7,1 | 26,4 | 0,000 |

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
| Fondista | Right | 6772 | 0,0 | 4,4 | 0,725 |
| Fondista | Wrong | 2282 | 0,7 | 5,0 | 0,492 |
| Fondista | Direction | 1148 | 1,5 | 6,0 | 0,500 |
| Fondista | Length | 1134 | 0,0 | 3,9 | 0,483 |
| Definidor | Right | 7226 | 0,0 | 0,8 | 0,450 |
| Definidor | Wrong | 2326 | 2,0 | 3,5 | 0,375 |
| Definidor | Direction | 1088 | 4,3 | 6,5 | 0,192 |
| Definidor | Length | 1238 | 0,0 | 0,9 | 0,400 |
| Completo | Right | 8149 | 0,0 | 2,3 | 0,700 |
| Completo | Wrong | 2689 | 1,5 | 3,8 | 0,450 |
| Completo | Direction | 1350 | 3,0 | 5,9 | 0,475 |
| Completo | Length | 1339 | 0,0 | 1,6 | 0,442 |

