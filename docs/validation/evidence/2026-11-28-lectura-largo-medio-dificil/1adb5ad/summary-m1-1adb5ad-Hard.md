# Lectura del swing · m1-1adb5ad-Hard

cells: 12 filas; defense: 111919; swing-read: 142502

## 1. Celdas (cells.tsv)

| Estilo | % humano fondo-max | % humano fondo-085 | % humano corto-drop | % humano medio-suave | % rival no llega fondo-max | % rival no llega fondo-085 |
|---|---|---|---|---|---|---|
| Fondista | 79,5 | 45,3 | 38,9 | 11,4 | 3,2 | 0,1 |
| Definidor | 84,7 | 43,7 | 1,1 | 1,8 | 1,5 | 0,3 |
| Completo | 91,9 | 39,0 | 5,1 | 4,1 | 2,2 | 0,2 |

## 2. Defensa (defense.tsv; d = todas, c = contactos)

fondo-max + fondo-085:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 30371 | 0,167 | 8,0 | 0,658 | 6,7 |
| Definidor | 41147 | 0,033 | 15,5 | 0,642 | 5,0 |
| Completo | 40401 | 0,083 | 12,6 | 0,725 | 4,5 |

fondo-max:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 10065 | 0,108 | 15,1 | 0,733 | 10,2 |
| Definidor | 15056 | 0,008 | 18,9 | 0,783 | 7,5 |
| Completo | 15322 | 0,033 | 16,0 | 0,817 | 6,7 |

fondo-085:

| Estilo | n | holgura rival med d (s) | % stretched d | holgura humano med c (s) | % perdidos en el acto d |
|---|---|---|---|---|---|
| Fondista | 20306 | 0,233 | 4,5 | 0,617 | 4,9 |
| Definidor | 26091 | 0,092 | 13,5 | 0,525 | 3,5 |
| Completo | 25079 | 0,158 | 10,5 | 0,658 | 3,2 |

## 3. Lecturas (swing-read.tsv)

| Estilo | n lecturas | % erradas | % Dirección | % Largo | anticipación med (ms) |
|---|---|---|---|---|---|
| Fondista | 39508 | 24,7 | 12,3 | 12,3 | 102,6 |
| Definidor | 51479 | 24,7 | 12,3 | 12,4 | 102,6 |
| Completo | 51515 | 24,9 | 12,5 | 12,4 | 102,6 |

Grupo fondo:

| Estilo | Lectura | n | % rival no llega | % perdidos en el acto | holgura rival med (s) |
|---|---|---|---|---|---|
| Fondista | Right | 23122 | 0,9 | 6,4 | 0,200 |
| Fondista | Wrong | 7628 | 2,3 | 12,1 | 0,025 |
| Fondista | Direction | 3796 | 1,9 | 8,0 | 0,117 |
| Fondista | Length | 3832 | 2,6 | 16,3 | 0,000 |
| Definidor | Right | 31166 | 0,5 | 4,6 | 0,058 |
| Definidor | Wrong | 10317 | 1,7 | 9,0 | 0,000 |
| Definidor | Direction | 5131 | 1,2 | 7,7 | 0,017 |
| Definidor | Length | 5186 | 2,2 | 10,3 | 0,000 |
| Completo | Right | 30784 | 0,7 | 4,0 | 0,117 |
| Completo | Wrong | 10044 | 2,1 | 10,3 | 0,000 |
| Completo | Direction | 5098 | 1,7 | 6,1 | 0,042 |
| Completo | Length | 4946 | 2,5 | 14,6 | 0,000 |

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
| Fondista | Right | 6645 | 0,0 | 1,4 | 0,800 |
| Fondista | Wrong | 2113 | 0,0 | 1,6 | 0,658 |
| Fondista | Direction | 1083 | 0,0 | 1,7 | 0,700 |
| Fondista | Length | 1030 | 0,0 | 1,5 | 0,625 |
| Definidor | Right | 7577 | 0,0 | 0,1 | 0,400 |
| Definidor | Wrong | 2419 | 0,2 | 0,7 | 0,333 |
| Definidor | Direction | 1216 | 0,4 | 1,1 | 0,196 |
| Definidor | Length | 1203 | 0,0 | 0,2 | 0,400 |
| Completo | Right | 7919 | 0,0 | 0,3 | 0,758 |
| Completo | Wrong | 2768 | 0,0 | 0,4 | 0,550 |
| Completo | Direction | 1350 | 0,1 | 0,7 | 0,608 |
| Completo | Length | 1418 | 0,0 | 0,1 | 0,533 |

