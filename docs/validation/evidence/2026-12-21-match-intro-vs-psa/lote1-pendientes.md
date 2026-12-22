# Lote 1 (Core): pendientes y decisiones de implementación

Spec `docs/superpowers/specs/2026-12-21-match-intro-vs-psa.md` (`ec364d33`). Autoría: Claude (`claude-sonnet-5-6`). Sin revisión todavía; una revisión de Claude no sería independiente.

## Preguntas abiertas de §13: nada decidido en el Lote 1

Se decidieron después; ver [decisiones.md](decisiones.md). Core no cambia por ellas: los parámetros de P2 y P3 se fijan donde se usan (lotes 3 y 4).

| Pregunta | Cómo queda en Core | Qué falta |
|---|---|---|
| P1 (Camino: cartel y «VS») | `MatchIntroPlan` solo dice `Boss` o `MiniBoss`; no fija orden ni duración. La tarjeta trae la frase solo del subjefe, como dice §3.2 | Lote 5. Con la opción B habría que decidir dónde va la frase del jefe |
| P2 (qué muestran las barras) | Los atributos son un parámetro de `MatchIntroCard.Classic` y `Career`, sin valor por defecto. Los tests pasan la recomendación (Resistencia, Potencia, Control) | Elegirlos en el lote 3. La opción B (estadísticas de partidas) no cabe en esta entrada y pediría otra |
| P3 (quién celebra) | `MatchCelebration.RoleFor` recibe `MatchCelebrationAudience` (`AnyWinner` o `HumanWinnerOnly`), sin valor por defecto | Lote 4 |
| P4 (copa o celebración primero) | Core recibe `ScreenClear` ya resuelto y no ordena nada | Lote 4 |
| P6 (placa «vs») | El plan no dice nada de la placa | Lote 3 |
| P5 (retos y diario) | No bloquea: sin intro, como la tabla de §6 | – |

## Para los lotes siguientes

- Las filas de §6 sin origen (revancha, «Continuar», tutorial, primer rally, «Entrena tu golpe», DEV) no consultan el plan. Su criterio 1 se prueba en PlayMode.
- **Banda en Camino: la spec dice dos cosas.** §3.2 pide el torneo (`CareerStage.Event`) y §10.1 dice que muestra la sede de `CareerStage.Venue`. La tarjeta sigue §3.2 (`Place` = torneo) y además entrega `Court` = `Venue`. Hace falta que la coordinación confirme cuál se dibuja.
- El formato de Camino sale de la etapa («A 7», o «Mejor de 3» en la final). Si un preset DEV cambiara `match.target`, la tarjeta no lo reflejaría (criterio 6, lote 3).
- `MatchIntroCard` repite la regla estilo → perfil de `PlaceholderPlayers.DressForMatch`, que no se toca (§10.1). Conviene un test PlayMode que compare las dos.
- `NextMatchProfile(true)` devuelve `null` con el laboratorio apagado, igual que antes. La tarjeta lo trata como Completo, que es lo que se ve y se juega.

## Detalles que la spec no fija (elegidos aquí, revisables)

- Las curvas de §3.5 usan `smoothstep`, salvo el avance de cámara, que es lineal. Las barras duran 0,24 s cada una, para empezar cada 0,06 s y terminar en 0,78 s.
- `Show` se ignora mientras hay una intro en `Presenting`, para no perder su lanzamiento.
- Celebración: el perdedor presenta la raqueta durante la primera media palmada (desde 0,35 s) y la baja de 0,60 a 1,60 s. El primer cuadro después de una pausa no suma tiempo.
- La respiración del ganador al final es de la pose (lote 4); la curva no la incluye.

## Cómo se corrieron los tests

- **RED** (`red-1.tsv`): 94 tests de las cinco clases nuevas, 85 fallos por aserción y 9 que pasan porque el valor neutro ya es el esperado (8 etapas sin intro y un caso de `NextMatchProfile`). Sin `error CS`. El worktree no tenía `scripts/device.env`, así que se lanzó Unity `6000.3.27f1` directo, con los argumentos y controles de `scripts/test.sh`.
- **GREEN** (`green-1.tsv`): EditMode completo con `scripts/test.sh editmode`, 2203/2203. La coordinación copió `scripts/device.env` a las 23:02 por decisión de Rafael; no se leyó.
- Ambas con el lock `/Users/rafaallendes/sc-unity.lock`. En la corrida GREEN, al soltarlo (23:17) el directorio ya no existía: lo borró otro proceso.
- Solo EditMode: no se corrieron PlayMode, `check-release` ni AutoQA.
