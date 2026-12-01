# «Racha de puntos» detenida en la verificación dirigida

1 dic 2026, hora de Chile (UTC−03:00). La implementación se probó en `a4cf4683792a57ca15547d738d747f4ad9e15d5e`, sobre la base `1f321da620096cc6683bcc43c6d0f66240aa7628`. SC-Lead aprobó la spec el 1 dic a las 10:48 en `345fdad`, con los criterios (a)–(f), G1 y las decisiones P1–P5. [Spec](../superpowers/specs/2026-12-01-racha-puntos.md)

El RED válido quedó publicado en `ffb6c50d24bb51549dabfddc542234249a32170f`. Las dos corridas fallaron por las aserciones esperadas de NUnit, con XML nuevos, 0 errores CS y G1 aprobada. [Evidencia del RED](../validation/evidence/2026-12-01-racha-puntos/red/NOTE.md)

## Verificación dirigida

| Comando | Hora Chile | Resultado |
|---|---|---|
| `./scripts/test.sh editmode PointStreakTests` | 11:55:57–11:56:06 | `RESULT: total=9 passed=9 failed=0 skipped=0` |
| `./scripts/test.sh playmode ZPointStreak` | 11:56:07–11:56:49 | `RESULT: total=28 passed=27 failed=1 skipped=0` |

PlayMode falló en `ZPointStreakFlowTests.DemoUsedMidMatchPreventsStoringAndAnnouncingThePointStreak`, criterio (b2). Al terminar el partido, la aserción de precondición esperaba que `hud.PointStreak.Best` fuera como mínimo 1 y observó 0. Las aserciones posteriores sobre la persistencia y el anuncio quedaron sin ejecutar en ese caso. G1 y los 16 casos de layout de (e) y (f) pasaron. No hubo errores CS. Los XML y las salidas de resumen de esta corrida quedan en `Logs/evidence/2026-12-01-racha-puntos/green/` del worktree.

Se liberó el lock y se detuvo el ciclo según AGENTS §2. Los gates oficiales de EditMode, PlayMode y check-release quedaron sin ejecutar. La implementación quedó en commits locales. El remoto conserva el RED y no se abrió PR.
