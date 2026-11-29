# Lectura del swing · m2-1adb5ad-Hard

cells: 12 filas; defense: 107571; swing-read: 138004

## 1. Celdas (cells.tsv)

| Estilo | % humano fondo-max | % humano fondo-085 | % humano corto-drop | % humano medio-suave | % rival no llega fondo-max | % rival no llega fondo-085 |
|---|---|---|---|---|---|---|
| Fondista | 65,0 | 44,4 | 38,9 | 10,5 | 2,8 | 0,2 |
| Definidor | 68,5 | 45,5 | 1,1 | 5,3 | 4,0 | 1,2 |
| Completo | 64,9 | 42,3 | 5,1 | 3,8 | 2,1 | 0,6 |

## 2. Defensa (defense.tsv; d = todas, c = contactos)

fondo-max + fondo-085:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 32240 | 0,233 | 10,8 | 0,617 | 6,1 |
| Definidor | 34762 | 0,100 | 14,7 | 0,467 | 4,8 |
| Completo | 40569 | 0,142 | 13,3 | 0,667 | 4,4 |

fondo-max:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 11360 | 0,175 | 14,4 | 0,642 | 9,0 |
| Definidor | 12113 | 0,067 | 16,4 | 0,550 | 7,2 |
| Completo | 17344 | 0,108 | 14,3 | 0,725 | 5,5 |

fondo-085:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 20880 | 0,292 | 8,9 | 0,608 | 4,6 |
| Definidor | 22649 | 0,142 | 13,8 | 0,425 | 3,6 |
| Completo | 23225 | 0,217 | 12,5 | 0,608 | 3,6 |

## 3. Lecturas (swing-read.tsv)

| Estilo | n lecturas | % erradas | % Dirección | % Largo | anticipación med (ms) |
|---|---|---|---|---|---|
| Fondista | 41203 | 24,7 | 12,2 | 12,4 | 205,1 |
| Definidor | 45584 | 25,3 | 12,8 | 12,5 | 205,1 |
| Completo | 51217 | 24,8 | 12,2 | 12,6 | 205,1 |

Grupo fondo:

| Estilo | Lectura | n | % rival no llega | % perdidos en el acto | holgura rival med (s) |
|---|---|---|---|---|---|
| Fondista | Right | 24561 | 0,8 | 5,8 | 0,267 |
| Fondista | Wrong | 8069 | 2,4 | 11,8 | 0,017 |
| Fondista | Direction | 3968 | 2,2 | 7,8 | 0,162 |
| Fondista | Length | 4101 | 2,7 | 15,7 | 0,000 |
| Definidor | Right | 26568 | 1,3 | 5,7 | 0,133 |
| Definidor | Wrong | 9011 | 5,4 | 10,8 | 0,000 |
| Definidor | Direction | 4508 | 3,9 | 8,4 | 0,050 |
| Definidor | Length | 4503 | 6,8 | 13,2 | 0,000 |
| Completo | Right | 30889 | 0,7 | 4,1 | 0,167 |
| Completo | Wrong | 10217 | 3,1 | 10,2 | 0,000 |
| Completo | Direction | 5038 | 2,7 | 6,3 | 0,075 |
| Completo | Length | 5179 | 3,6 | 14,1 | 0,000 |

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
| Fondista | Right | 6472 | 0,0 | 1,3 | 0,833 |
| Fondista | Wrong | 2101 | 0,0 | 1,3 | 0,608 |
| Fondista | Direction | 1074 | 0,0 | 1,2 | 0,650 |
| Fondista | Length | 1027 | 0,0 | 1,4 | 0,583 |
| Definidor | Right | 7476 | 0,0 | 0,4 | 0,400 |
| Definidor | Wrong | 2529 | 1,1 | 1,9 | 0,317 |
| Definidor | Direction | 1312 | 2,1 | 3,2 | 0,167 |
| Definidor | Length | 1217 | 0,0 | 0,6 | 0,400 |
| Completo | Right | 7607 | 0,0 | 0,3 | 0,783 |
| Completo | Wrong | 2504 | 0,2 | 0,6 | 0,517 |
| Completo | Direction | 1212 | 0,3 | 1,0 | 0,571 |
| Completo | Length | 1292 | 0,0 | 0,2 | 0,500 |

