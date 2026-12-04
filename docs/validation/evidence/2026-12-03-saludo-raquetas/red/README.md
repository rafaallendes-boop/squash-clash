# RED del saludo con raqueta (RAL-191), PR 2

Corrida del 3 dic 2026, en el Mac del PO bajo el lock de Unity, antes de implementar.
HEAD al correr: `72d4c1aa56837f7b381dfe9ba66fd057a182d006` (merge de #138; spec `a7b76d0`, §4).
SHA del árbol exacto de fuentes (tests nuevos, esqueleto neutro y la línea que lo engancha, con sus `.meta`): `8f1837e4a0a62734e0d9350e28a191372d57a763`.

| Comando | Total | Pasaron | Fallaron | Omitidos | Errores CS |
|---|---:|---:|---:|---:|---:|
| `./scripts/test.sh playmode ZRacketGreeting` | 31 | 9 | 22 | 0 | 0 |

Se corrió una vez. Terminó con código 1 y generó XML nuevo. El esqueleto (`RacketGreetingPose`) tiene pesos 0 y no escribe ninguna pieza.

## RED por aserción

| Criterio | Test | Fallan | Aserción |
|---|---|---:|---|
| a | `Greets_FacesAndLifts_WithinTheCap` | 1 de 1 | Los dos están en `Waiting` y la figura no saluda |
| a | `SettledPose_IsTheSamePoseTurned` | 1 de 1 | Premisa «están saludando» |
| b | `LeavingCutsItAtOnce` (0, 0,6 y 1,5 s × 2 botones) | 6 de 6 | Premisa «están saludando» |
| e | `GreetingIsVisible` (4 perfiles × 3 estilos) | 12 de 12 | Premisa «peso de raqueta = 1» |
| diseño §4.2 | `RaisedRacket_KeepsTheGrip_AndTheHeadLooksAhead` (diestro y zurdo) | 2 de 2 | Premisa «están saludando» |

El último no es un criterio de §4.3: cubre el diseño de §4.2 (agarre, brazo libre y cabeza al frente).

## Guardas (no cuentan como RED), pasan con el esqueleto

- `NeverOutsideMatchOver` (a, negativos): 1 de 1.
- `AddsNoTimeOrTaps` (c): 4 de 4.
- `CardIsTheSame` (d): 4 de 4.

## Saneado

Los `.log` no se versionan (AGENTS §3). En el XML se sustituyeron las rutas privadas por `REPO/` y `HOME/`, y el nombre de compañía de la ruta de datos de Unity por `COMPANY`. No trae identificadores del teléfono.
