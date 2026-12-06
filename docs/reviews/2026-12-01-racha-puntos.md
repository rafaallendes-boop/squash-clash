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

## Hechos posteriores a la detención (agregado el 3 dic 2026)

Lo anterior describe el estado al detenerse el 1 dic y se conserva sin cambios. Lo que sigue ocurrió después, el mismo 1 dic. Horas de Chile (UTC−03:00). Fuente general: [PR #134](https://github.com/rafaallendes-boop/squash-clash/pull/134), fusionada.

### Aprobación del ajuste de (b2)

SC-Lead aprobó C+A a las 12:12, con delegación del PO (t222u). En (b2), la Demo se enciende después del primer punto y se apaga cuando gana un punto para el humano, con el partido abierto. El test usa la semilla 9 y el marcador real para comprobar esa premisa. El texto del criterio se aclaró en la spec con `4975b1d`, cuyo mensaje registra la aprobación. [Diagnóstico de (b2)](2026-12-01-racha-puntos-b2-diagnostico.md)

### RED y verde de (b2)

- **RED**, 12:15:43–12:16:23, sobre el esqueleto `fd926cd94562496b110bc73334267084b27a0801` con el test ajustado de `10a0479e12aa7f0d48fef4fcb28327fc3748f288`: `RESULT: total=1 passed=0 failed=1 skipped=0`. La premisa del marcador se cumplió y falló la aserción del criterio `Best ≥ 1`, con `Best = 0`. 0 errores CS. [Evidencia](../validation/evidence/2026-12-01-racha-puntos/red-b2/NOTE.md)
- **Verde**, según el cuerpo de #134: `RESULT: total=1 passed=1 failed=0 skipped=0`; `Best ≥ 1`, clave ausente y sin «Racha de puntos» en `match-result-record`. El XML de esta corrida no está en el repo.

### Puertas oficiales

Sobre el head `aa180cde6010f7ecd11c387f12df7b77c7990525`, con `origin/main` verificado en `1f321da` antes de las puertas. Cifras tomadas del cuerpo de #134; sus XML y salidas no están en el repo.

| Puerta | Resultado |
|---|---|
| EditMode | `RESULT: total=1129 passed=1129 failed=0 skipped=0` |
| PlayMode | `RESULT: total=975 passed=975 failed=0 skipped=0` |
| check-release | `RELEASE-CHECK: OK`, perfiles `dev` y `prod`, build 1310 en ambos |

AutoQA quedó fuera.

### Fusión

#134 se fusionó el 1 dic 2026 a las 13:05 en el merge `683ed6aba370ee749bd59b6ea3b0ff32bbf13faa`, con padres `1f321da620096cc6683bcc43c6d0f66240aa7628` y `aa180cde6010f7ecd11c387f12df7b77c7990525`.
