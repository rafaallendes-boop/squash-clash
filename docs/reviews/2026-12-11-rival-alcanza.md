# El rival alcanza el drive al fondo (11 dic 2026)

Rama `feat/rival-alcanza` desde `feat/globo-defensivo` `96a64cc`. Sin fusionar. Decisiones **DELEGADAS a Claude** como product lead (delegación del 10 dic, §2), no sí literales de Rafael. Implementó Claude con un subagente: la revisión no es independiente.

## Diagnóstico

En Medio, con drives al fondo a P=1, el rival no llega aunque su planificador sea correcto:

- Cuando el humano pega, el rival está quieto en su espera (z 5,5–6,0 m).
- La pelota bota por primera vez a z≈8,75 m unos 0,89 s después del golpe; el último instante golpeable es ~1,06 s.
- La posición que necesita está a 3,7–3,9 m. Arranca tras 0,225–0,25 s (reacción + percepción) y llega a ~1,31 s: en mediana 0,25–0,28 s tarde.

No se toca velocidad, aceleración ni alcance (física y cinemática, zona protegida §4). Se cambia dónde espera.

## Qué cambia

- Tras su propio tiro profundo (primer bote a `RivalFollowFromZ` 6 m o más), el rival se recupera más atrás que su espera: `min(RivalFollowMax, RivalFollowGain·(z−RivalFollowFromZ))` m.
- Esa distancia se escala por su «lectura» del rival: un promedio exponencial (peso `RivalFollowRead` por golpe recibido) de «el golpe del humano botó a `RivalFollowReadZ` o más», desde `RivalFollowPrior`. Los saques no cuentan. Escala 0 hasta `RivalFollowReadFloor`, 1 cuando la lectura es 1.
- Solo cuentan los golpes legales: los contactos pronosticados pasan por `PointRules` y un golpe que ya perdió el punto (tin, fuera, por encima de la pared o bote antes del frontis) no se lee (revisión cruzada, punto 4).
- Solo usa la pelota recibida y el predictor compartido. Sin sorteos nuevos: la lectura nunca cambia una decisión (test).
- `RivalAi.OpponentRead` es pública (lectura y escritura). `RallyDirector` la pasa de un punto al siguiente y la reinicia al empezar partido, modo o revancha (`ResetScore`), igual que la energía.
- `RallySim.PlayMatch` también la reinicia (`RivalAi.ResetRead`) junto con la energía, así que un `RallySim` reutilizado no arrastra la lectura al partido siguiente (revisión cruzada, punto 6). Ningún test de firmas congeladas cambia.
- `RivalFollowGain` 0, o el nivel apagado con `RivalFollowEasy`/`RivalFollowHard` 0, deja la recuperación bit a bit como la rama base (test con su `Recovery` congelado).

Valores: `RivalFollowGain` 2, `RivalFollowFromZ` 6, `RivalFollowMax` 1,5, `RivalFollowRead` 0,2, `RivalFollowReadZ` 6,5, `RivalFollowPrior` 0,6, `RivalFollowReadFloor` 0,75, `RivalFollowEasy` 1, `RivalFollowHard` 1.

## Decisiones

- **D1** Atacar el «no llega» por la espera, no por la física.
- **D2** Escalar por la lectura, para no castigar a quien no juega al fondo: medio suave, drop y bot30 quedan iguales.
- **D3** Encendido en los tres niveles: N2 pasa también en Difícil.
- **D4** Se acepta con márgenes justos (Definidor P=0,85 −10,8 pp, apenas sobre el criterio de −10 pp de la revisión del globo). D4 lo entregan #188 y #189 juntas: #188 sola no lo cumple (D8 de la revisión del globo).

## Mediciones (fuera de Unity)

Mismo arnés .NET 8 que la revisión del globo defensivo, un `RivalAi` por partido (mide la lectura arrastrada). Medio, 100 partidos, % de puntos del humano (rama base → esta rama):

| Estilo | Fondo P=1 | Fondo P=0,85 | Fondo σ110 | Medio suave | Corto drop |
|---|---|---|---|---|---|
| Fondista | 93,5 → 88,9 | 93,8 → 78,2 | 69,3 → 58,2 | 29,8 → 29,8 | 52,1 → 52,1 |
| Definidor | 91,6 → 86,0 | 84,0 → 73,2 | 60,9 → 46,9 | 30,7 → 30,7 | 13,9 → 13,9 |
| Completo | 94,1 → 90,0 | 92,8 → 79,1 | 66,6 → 56,4 | 28,6 → 28,6 | 36,7 → 36,7 |

- Faltas del sistema 0.
- N2 (200 partidos, novato) contra la base de `main`: PASA, máximo −4,57 pp en Medio Fondista (la rama base daba −4,37). Contra la rama base: máximo −1,76 pp (Fácil Definidor; antes de leer solo golpes legales, −1,92). bot30 sin cambio.
- Medido de nuevo tras leer solo golpes legales (`7a09a26`): solo cambian Completo P=0,85 (79,2 → 79,1) y los dos σ110 por unas pocas jugadas (Completo 56,7 → 56,4). Contra la medición anterior de esta rama, N2 se mueve como máximo 0,41 pp.

### Pila completa contra `main` (segunda revisión cruzada, 12 dic)

Base `main` `4cc2133` (en el arnés da cifras idénticas a `1444760`); pila = esta rama con `feat/globo-defensivo` y `main` integrados (`0f5b0bc`). Mismo arnés, 100 partidos, % de puntos del humano (`main` → #188 → pila):

| Nivel y estilo | Fondo P=1 | Fondo P=0,85 | Fondo σ110 |
|---|---|---|---|
| Medio Fondista | 94,0 → 93,5 → 88,9 | 93,3 → 93,8 → 78,2 | 72,9 → 69,3 → 58,2 |
| Medio Definidor | 89,9 → 91,6 → 86,0 | 87,6 → 84,0 → 73,2 | 65,1 → 60,9 → 46,9 |
| Medio Completo | 94,7 → 94,1 → 90,0 | 94,1 → 92,8 → 79,1 | 72,8 → 66,6 → 56,4 |
| Fácil Fondista | 93,6 → 94,2 → 93,0 | 90,9 → 94,2 → 88,2 | 74,4 → 78,8 → 74,3 |
| Fácil Definidor | 92,2 → 92,6 → 91,9 | 92,8 → 89,1 → 82,9 | 74,5 → 76,1 → 72,6 |
| Fácil Completo | 95,4 → 95,4 → 93,7 | 91,0 → 93,1 → 92,6 | 80,0 → 80,5 → 78,3 |

- **Medio, contra `main`:** P=0,85 baja −15,1 / −14,4 / −15,0 pp (Fondista / Definidor / Completo) y P=1 baja en los tres (−5,1 / −3,9 / −4,7 pp). Confirma las cifras de la revisión cruzada. El −10,8 pp del Definidor citado arriba usa #188 como base.
- **Fácil, contra `main`:** el efecto es mucho menor. P=0,85 baja −2,7 pp en Fondista y −9,9 pp en Definidor, y **sube +1,6 pp en Completo**. P=1 baja entre 0,3 y 1,7 pp. Contra #188, esta rama baja P=0,85 −6,0 / −6,2 / −0,5 pp. D4 se declaró solo para Medio; en Fácil no hay criterio predeclarado y esto se informa, no se juzga.
- Medio suave y drop: iguales a #188 en Fácil y Medio. Faltas del sistema 0 en todas las celdas.
- N2 de la pila (200 partidos, novato) contra `main`: PASA, máximo −4,57 pp en Medio Fondista. Contra #188: máximo −1,76 pp (Fácil Definidor). bot30 sin cambio contra #188.
- `RallyDirector` resuelve el conflicto con `main` conservando las dos cosas al empezar el punto: la movilidad humana DEV de #198 y el traspaso de la lectura del rival. El arnés no compila `Runtime`, así que compilarlo queda para las puertas en el Mac.

## Hashes (propuestos, confirmar en Unity)

- RallyParams `813cdcf6d0f2` → `188e3c238238`; con «Saque nuevo» apagado `772af20f5ef7` → `39bfc6642a1d` (`RivalAiTests.cs:66-67`).
- Las proyecciones históricas excluyen `Defense*` y `RivalFollow*` y no cambian. Dos aserciones nuevas fijan que sin `RivalFollow*` los hashes son los de la rama base.
- Defaults, P0, `SimulationKey` y `DefaultPreset.json` sin cambio.

## Aprobación del PO

Rafael aprobó el 12 dic, 10:07 America/Santiago («Apruebo», en Claude Duet): la entrega conjunta con #188 y los cambios de escenario en pruebas existentes (firmas congeladas con `RivalFollowGain=0`; filtros de proyección del hash). Se fusiona después de #188.

## Pendiente para fusionar

- Puertas en el Mac: EditMode, PlayMode (compila `RallyDirector`, que aquí no se pudo compilar), check-release. AutoQA no aplica (no toca timing, gesto ni contrato).
- Probarlo en el iPhone en Medio: drives al fondo seguidos y mirar si el rival se para más atrás tras su propio tiro largo.
- Márgenes justos: confirmar en Unity que P=0,85 baja al menos 10 pp en los tres estilos.
