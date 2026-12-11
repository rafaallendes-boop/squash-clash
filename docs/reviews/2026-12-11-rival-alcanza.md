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

## Hashes (propuestos, confirmar en Unity)

- RallyParams `813cdcf6d0f2` → `188e3c238238`; con «Saque nuevo» apagado `772af20f5ef7` → `39bfc6642a1d` (`RivalAiTests.cs:66-67`).
- Las proyecciones históricas excluyen `Defense*` y `RivalFollow*` y no cambian. Dos aserciones nuevas fijan que sin `RivalFollow*` los hashes son los de la rama base.
- Defaults, P0, `SimulationKey` y `DefaultPreset.json` sin cambio.

## Pendiente para fusionar

- Puertas en el Mac: EditMode, PlayMode (compila `RallyDirector`, que aquí no se pudo compilar), check-release. AutoQA no aplica (no toca timing, gesto ni contrato).
- Probarlo en el iPhone en Medio: drives al fondo seguidos y mirar si el rival se para más atrás tras su propio tiro largo.
- Márgenes justos: confirmar en Unity que P=0,85 baja al menos 10 pp en los tres estilos.
