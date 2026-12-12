# Globo defensivo del rival (11 dic 2026)

Rama `feat/globo-defensivo` desde `main` `1444760`. Sin fusionar. Decisiones **DELEGADAS a Claude** como product lead («actúa como un product lead decidiendo por mí si es necesario», Rafael, 11 dic 16:30), no sí literales de Rafael.

## Qué cambia

- Bajo presión, el rival suma dos globos (paralelo y cruzado) apuntados a `DefenseLobAim` 3,6 m del frontis con potencia `DefenseLobPower` 0,7.
- Entre sus opciones de defensa al frontis se queda solo con las que su propio pronóstico da buenas y con primer bote a `DefenseDeepZ` 7 m o más. El boast sigue abierto. Si ninguna llega, usa el set de hoy sin los globos añadidos. Sin sorteos nuevos.
- En Fácil y Medio está encendido. En Difícil queda apagado (`DefenseDeepLobHard` 0).
- `DefenseDeepLob` 0 apaga todo y el rival decide bit a bit como `main` (test con el `Decide` de `main` congelado), también con `DefenseVolleyOwnSlack` 1: la holgura propia de la volea solo se lee con el globo encendido (revisión cruzada, punto 5).
- Un `RivalAi` construido sin su nivel (constructor de cuatro argumentos) cuenta como Difícil: decide como `main` salvo con `DefenseDeepLobHard` 1 (revisión cruzada, punto 6). El juego (`RivalAi.For`) y la calibración pasan el nivel, así que no cambian.

## Decisiones

- **D1** Defensa «alta y larga» (spec §11.3, opción 4 de `2026-11-26-fondo-gana.md`).
- **D2** La volea con su propia holgura (`DefenseVolleyOwnSlack`) queda apagada: no movió el drive al fondo y empeoró N2 en Difícil (Definidor −10,6 pp).
- **D3** Fuera de alcance: el «no llega» (velocidad, alcance, estocada). Es física y cinemática, zona protegida.
- **D4** Criterios predeclarados en Medio: drive al fondo P=0,85 baja ≥ 10 pp; P=1 no sube; medio suave y drop no suben > 5 pp; N2 ningún cambio > 5 pp; faltas del sistema 0.
- **D5** Sin tocar física, timing, contrato, `DefaultPreset.json` ni `SimulationKey`.
- **D6** Apagado en Difícil. Encendido en todos los niveles, N2 sacó Difícil Definidor −8,2 pp y Difícil Completo −5,8 pp (novato). Con `DefenseDeepZ` 6,5 Definidor seguía fuera (−5,7). Para encenderlo en Difícil hay que recalibrar antes su k por estilo.
- **D7** Se acepta aunque falla D4: el globo sí bota al fondo y se ve como defensa real, pero no rompe el «fondo gana». Se deja así para probarlo en el iPhone, sin venderlo como arreglo del drive al fondo.
- **D8 (revisión cruzada, 11 dic): D4 se entrega con #188 y #189 juntas, no con #188 sola.** #188 sola no cumple D4 (con P=0,85 baja como máximo 3,6 pp y con P=1 el Definidor sube 1,7 pp). Con #189 encima, P=0,85 pasa de 93,8 / 84,0 / 92,8 a 78,2 / 73,2 / 79,1 (Fondista / Definidor / Completo; rama base → #189, en [su informe](2026-12-11-rival-alcanza.md); 79,2 antes de que #189 leyera solo golpes legales). Por eso **#188 no se fusiona ni se instala sin #189**. **Aprobada por Rafael el 12 dic, 10:07 America/Santiago** («Apruebo», en Claude Duet), junto con los ajustes a pruebas existentes de #188 y #189.

## Mediciones (fuera de Unity)

Arnés .NET 8 con el `Core` del repo y un shim de `UnityEngine`. Cuadra con el diagnóstico `8a32d42` dentro de ±0,8 pp y con la evidencia N2 de Unity dentro de ±0,78 pp. No reemplaza las puertas oficiales.

Medio, 100 partidos, % de puntos del humano (antes → rama):

| Estilo | Fondo P=1 | Fondo P=0,85 | Fondo σ110 | Bote mediano del globo |
|---|---|---|---|---|
| Fondista | 94,0 → 93,5 | 93,3 → 93,8 | 72,9 → 69,3 | 5,0 → 7,2 m |
| Definidor | 89,9 → 91,6 | 87,6 → 84,0 | 65,1 → 60,9 | 5,4 → 7,3 m |
| Completo | 94,7 → 94,1 | 94,1 → 92,8 | 72,8 → 66,6 | 5,1 → 7,1 m |

- Medio suave y drop sin cambios relevantes. Faltas del sistema 0.
- La mayoría de los puntos que gana el drive al fondo son «no llega» del rival (Fondista P=1: 337 → 239 de 700). Por eso el globo solo no basta.

Fácil, 100 partidos, misma medición (segunda revisión cruzada, 12 dic). Base `main` `4cc2133`, que en el arnés da cifras idénticas a `1444760` en Fácil y Medio. Rama sobre su merge con `main`:

| Estilo | Fondo P=1 | Fondo P=0,85 | Fondo σ110 | Bote mediano del globo |
|---|---|---|---|---|
| Fondista | 93,6 → 94,2 | 90,9 → 94,2 | 74,4 → 78,8 | 5,2 → 7,0 m |
| Definidor | 92,2 → 92,6 | 92,8 → 89,1 | 74,5 → 76,1 | 4,9 → 6,5 m |
| Completo | 95,4 → 95,4 | 91,0 → 93,1 | 80,0 → 80,5 | 4,8 → 6,1 m |

- En Fácil el globo también bota al fondo, pero #188 sola no baja el drive al fondo: con P=0,85 sube en Fondista (+3,3 pp) y Completo (+2,1 pp) y solo baja en Definidor (−3,7 pp). Con σ110 sube en los tres (hasta +4,4 pp). D4 se declaró para Medio; en Fácil no hay criterio predeclarado y esto se informa, no se juzga.
- Medio suave y drop en Fácil: cambios de 1,1 pp o menos. Faltas del sistema 0.
- Los «no llega» del rival en Fácil bajan (Fondista P=1: 334 → 258 de 700), pero siguen siendo la mayor parte de los puntos que gana el drive al fondo.
- N2 repetido tras el merge con `main`: PASA, mismas cifras que antes (máximo −4,37 pp en Medio Fondista).
- N2 (ConfirmPerStyle, 200 partidos, novato): PASA, máximo −4,37 pp en Medio Fondista. Difícil queda igual a `main` (0,00).

## Hashes (propuestos, confirmar en Unity)

- RallyParams `eca759185bb6` → `813cdcf6d0f2`; con «Saque nuevo» apagado `43694933a26e` → `772af20f5ef7` (`RivalAiTests.cs:64-65`).
- Las proyecciones históricas excluyen `Defense*` y no cambian.
- Defaults, P0, `SimulationKey` y `DefaultPreset.json` sin cambio.

## Aprobación del PO

Rafael aprobó el 12 dic, 10:07 America/Santiago («Apruebo», en Claude Duet): la entrega conjunta D8 y los cambios de escenario en pruebas existentes (paridad de FondoAi y firmas congeladas con el globo apagado; filtros de proyección del hash). Orden: #188 y después #189.

## Pendiente para fusionar

- Puertas en el Mac: EditMode, PlayMode, check-release. AutoQA no aplica (no toca timing, gesto ni contrato).
- Probarlo en el iPhone en Medio: drives al fondo y mirar dónde bota el globo del rival.
- Siguiente decisión aparte: el «no llega» del rival (velocidad y alcance), que es lo que de verdad sostiene el «fondo gana».
