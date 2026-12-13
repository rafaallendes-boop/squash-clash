# Squash Titans

Prototipo de squash para iPhone en Unity 6.3 LTS. First Ball está cerrado y se aceptó con la desviación H17: el p95 sigue en Fail (17,2/16,8 ms frente a ≤16,7 ms), sin cambiar el umbral ([registro de aprobaciones, 24 oct 2026](docs/reviews/2026-10-21-first-ball-po-approvals.md#revisión-final-claude-y-aceptación-po-de-first-ball--2026-10-24); también el cierre I7a/Etapa 7 en [AGENTS.md](AGENTS.md) y el [informe I7a](docs/reviews/2026-10-24-first-ball-i7a-validation.md#revisión-de-claude-y-decisión-del-po--2026-10-24)). First Shot se cerró el 16 de noviembre; el estado vigente está abajo y en [AGENTS.md](AGENTS.md) §6.

[Spec v0.3](docs/superpowers/specs/2026-10-20-squash-clash-design-v0.3.md) · [Plan First Ball r2](docs/superpowers/plans/2026-10-20-squash-clash-first-ball.md) · [Propuesta First Shot r2](docs/superpowers/specs/2026-10-24-first-shot-design.md) · [Plan First Shot r2](docs/superpowers/plans/2026-10-25-squash-clash-first-shot.md) · [Entorno](docs/validation/environment.md) · [AutoQA](docs/autoqa/README.md) · Las reglas y el diario de cierre están en [AGENTS.md](AGENTS.md).

**Estado actual (main `518f9c3`, 22 de noviembre de 2026, America/Santiago):** `518f9c3` es el merge de la [PR #89](https://github.com/rafaallendes-boop/squash-clash/pull/89) (solo AGENTS), sobre `a7b3311`, merge de la [PR #88](https://github.com/rafaallendes-boop/squash-clash/pull/88). En `main` están First Ball (cerrado con la desviación H17), First Shot (cerrado el 16 nov), First Rally R1–R6 y la tanda MVP del 18 al 21 de noviembre (PRs #84–#88). First Rally y First Match no están aceptados: su aceptación es exclusiva del PO. PR abiertas al 22 de noviembre, además de esta (#90): [#81](https://github.com/rafaallendes-boop/squash-clash/pull/81) (borrador de G1 A2, no se fusiona) y #91–#94, solo de documentación (specs y diagnósticos); la #32 está cerrada. Roles, autonomía del 22 de noviembre y detalle de cada entrega: [AGENTS.md](AGENTS.md) §2, §6 y §7.

Editor fijado: **6000.3.27f1 (Apple silicon)** con iOS Build Support. Configurar `scripts/device.env` a partir de `scripts/device.env.example`; el archivo real queda excluido de Git. Requiere la cuenta del PO en Xcode, la licencia de Unity activa en el Hub y el iPhone conectado, desbloqueado y con Modo de desarrollador.

```bash
scripts/test.sh editmode
scripts/test.sh playmode
scripts/check-release.sh
scripts/test.sh editmode BuildInfoTests
scripts/build-ios.sh dev
scripts/install-ios.sh dev --console
scripts/build-ios.sh prod
scripts/install-ios.sh prod
scripts/autoqa.sh mvp
```

`dev` usa `SQUASH_DEV`, IL2CPP Release y Xcode Release, sin Development Player. `prod` omite el define. `debug` es Development Player e IL2CPP/Xcode Debug; sus métricas no son comparables. `--console` mantiene la sesión hasta cerrar la app; sin esa opción la instalación y el lanzamiento retornan.

**Regresión y gate oficial.** `scripts/test.sh editmode` corre `SquashClash.Core.Tests`; `playmode`, `SquashClash.Runtime.Tests`. El gate oficial de PlayMode es el **recuento completo en el Mac del PO**. El último registrado en `main` es **EditMode 961/961 y PlayMode 746/746** (#88, sobre `77c1864`; [informe del 21 de noviembre](docs/reviews/2026-11-21-shot-note-band.md)). El recuento crece con cada entrega, así que se toma del informe más reciente. Por decisión del PO (10 nov 2026, 12:26 America/Santiago, vía SC-Lead): si en Linux fallan `GesturePreviewTests`, `ReticleVisibilityTests` o `ShotRollbackTests`, se tratan como **fallas de entorno**, no como regresión de producto, **siempre que el Mac dé el recuento completo**. En el repo no hay un informe versionado de esas corridas en Linux ni una causa técnica.

**AutoQA.** `scripts/autoqa.sh mvp` es obligatorio cuando el cambio toca timing, gesto o contrato, cualquiera de los tres. Detalle en [docs/autoqa/README.md](docs/autoqa/README.md).

**Perfil de firma vigente:** perfil del equipo personal gratuito (dura 7 días), creado el 2026-11-22T14:03:33Z; vence el **2026-11-29T14:03:33Z (11:03:33 America/Santiago del 29 de noviembre de 2026)**. Es el perfil incorporado en la app instalada (`0.1.0+518f9c3 dev`, CFBundleVersion 1078); la app deja de abrirse a esa hora si no se reinstala con un perfil nuevo. Mientras no se pague el programa de Apple, se renueva cada semana con Rafael. El estado y la renovación del perfil están en [AGENTS.md](AGENTS.md) §8. Comprobar la vigencia efectiva antes de toda instalación.

`scripts/spike.sh baseline|speculative|offset05|solver12|no-ed` ejecuta la campaña de física del editor separada de la regresión. Salida 0 exige informe completo y limpieza de recursos; los veredictos físicos pueden ser Fail y se reportan como datos.

### Resumen de métricas por build

Ejecuta `python3 -B scripts/metrics-summary.py RUTA_AL_RESPALDO` para generar el resumen general y un cuadro por build. El cuadro incluye partidos, mediana de las duraciones registradas, Perfectos, voleas humanas, puntos, devoluciones y energía con los denominadores del resumen general. Ambos muestran también el uso de las repeticiones a partir de los eventos `replay`.

La prueba `test_build_breakdown_uses_only_events_from_that_build` combina dos builds y un evento sin build en el mismo JSONL.

```sh
python3 -B -m unittest discover -s scripts/tests -p test_metrics_summary.py
```

RED del 3 de diciembre de 2026, sobre el script de `ce0c6c3`. Se ejecutaron 7 pruebas, 6 pasaron y la nueva falló por aserción. El script salió con código 0 y su salida no contenía `## Desglose por build`, que la prueba buscaba con `assertIn`. La suite salió con código 1.

GREEN del 3 de diciembre de 2026 con el cuadro por build. Pasaron las 7 pruebas y la suite salió con código 0.

## Historial (First Ball y cierres posteriores)

Los párrafos siguientes se conservan como registro de entregas. No describen el estado vigente: ese está arriba y en `AGENTS.md`.

I1 se preparó en `main` como excepción de bootstrap; Claude revisó los commits locales y el PO validó ambas builds en el iPhone. El remoto y E2 requieren autorización independiente.

**E1/I1 (T1.1–T1.3) cerrado el 2026-10-21**, con revisión de Claude y validación del PO de ambas builds en el iPhone, incluido el giro físico. **T1.4 completada:** [remoto privado verificado](docs/validation/github-remote.md).

**I2 cerrado el 2026-10-22**: PR #1 aprobada por Claude tras AX-1, aceptación visual del PO y merge commit `9ef7422`. Cancha, configuración y cámara fija verificadas; [informe de I2](docs/validation/i2-court.md).

**I3 (T3.1–T3.3) implementado para revisión** — [PR #2](https://github.com/rafaallendes-boop/squash-clash/pull/2) en `firstball/i3-ball`: reloj/contratos, candidato P1 con escenas aisladas, pelota negra, barra mínima dev y pausa del sistema en Runtime. **PlayMode 37/37 y RELEASE-CHECK: OK**; Core conserva EditMode 109/109 de `f075217`, sin cambios posteriores. Builds dev/prod `0.1.0+c49d99b`, firmadas ARM64, con yaw positivo hacia la derecha de pantalla (−X), probado por proyección RED→GREEN. [Informe y evidencia de I3](docs/validation/i3-ball.md).

El PO comunicó la revisión de Claude sin bugs bloqueantes y autorizó la corrección de yaw y la instalación dev/prod para su checkpoint. La pérdida de pausa manual tras «Toca para continuar» queda registrada para I5, sin corregirla ahora. La aceptación del PO sigue pendiente: I3 no está cerrado ni fusionado. P1 no constituye elección de backend: la decisión pertenece al gate I4c. I4 y posteriores sin autorización.

**Checkpoint técnico en iPhone realizado:** dev/prod arrancan como `0.1.0+c49d99b`, 60 FPS observados y Portrait. Cuatro controles dev probados desde Duplicación; prod sin barra, logs `devpanel=present|absent` y reanudación desde segundo plano verificados. El PO confirma bloqueo/desbloqueo físico y «Toca para continuar» correcto en dev. Dev restaurada. [Capturas y resultados](docs/validation/i3-ball.md#checkpoint-técnico-en-el-iphone-completado--2026-10-22).

El bloqueo previo de acceso a Duplicación quedó resuelto por el PO. Su observación de pelota demasiado pequeña queda registrada para las ayudas/escala visual de T6.2, sin cambiar el radio de 20 mm ni adelantar esa etapa. Aceptación global del PO y fusión de I3 pendientes; no se inicia I4 ni se elige backend.

**I3 cerrado el 2026-10-22:** aceptado por el PO en el iPhone y PR #2 aprobada por Claude, fusionada con merge commit `e09a543`. Main sincronizada y worktree I3 retirado. El texto de entrega anterior describe su historial previo al cierre.

**Siguiente incremento autorizado: I4a / T4.1–T4.2**, escenarios y mediciones puras en `firstball/i4a-physics-measures`, con PR para Claude. I4b solo después de su revisión y fusión, en `firstball/i4b-physics-run`; detenerse al entregar su informe. Gate I4c, P2 e I5+ sin autorización. Los resultados que no cumplan se reportan sin cambiar criterios.

**I4a preparado para revisión:** T4.1–T4.2 en `firstball/i4a-physics-measures`; escenarios analíticos y mediciones/informe sintéticos, **155/155 EditMode y 37/37 PlayMode**, código `980529d`. [Informe y evidencia](docs/validation/i4a-physics-measures.md). I4b aún no empieza: requiere revisión de Claude y fusión de I4a. No hay campaña PhysX, gate, elección P1/P2 ni instalación nueva en esta entrega.

Entrega I4a publicada en [PR #3](https://github.com/rafaallendes-boop/squash-clash/pull/3), abierta hacia main. Worktree conservado para la revisión; I4b no iniciado.

I4a cerrado: PR #3 fusionada (`ca50142`), ajustes de Claude verificados RED→GREEN, EditMode 159/159 y PlayMode 37/37. I4b autorizado; gate I4c/P2/I5+ pendientes de autorización.

**Entrega histórica — I4b antes de CCD:** [PR #4 borrador](https://github.com/rafaallendes-boop/squash-clash/pull/4), código `ee76086`, EditMode170/170 y PlayMode43/43. Runner incremental, benchmark y controles de escenario/prueba en dev; exclusión real de prod verificada. Cinco variantes completas del editor, ninguna cumple todos los criterios: [informe físico](docs/reviews/2026-10-22-first-ball-physics-spike-P1.md). Build dev Release ARM64 firmada instalada/abierta; escenario/cancelación comprobados en iPhone, falta campaña completa y C17 nativo. Clasificación de Claude pendiente. [Validación y resoluciones](docs/validation/i4b-physics-run.md). I4b no cerrado; I4c/P2/I5+ siguen sin autorizar.

**Seguimiento de I4b:** cuarto intento físico incompleto por foco, 10 min50 s, nominal→serious, C17 no medido; PO declara app al frente sin interacción. Diagnóstico mínimo de ciclo de vida añadido sin cambiar cancelación ni criterios, PlayMode45/45 RED→GREEN. Sigue pendiente la campaña completa y la revisión/clasificación de Claude; [detalle](docs/reviews/2026-10-22-first-ball-physics-spike-P1.md#cuarto-intento-físico-y-diagnóstico-de-ciclo-de-vida).

Diagnóstico `d14df6f` instalado y verificado en el iPhone con interrupción corta deliberada: conserva cancelación, registra foco/UIKit/temporizador/fase y mantiene C17 no evaluado. La causa del intento largo sigue sin confirmar; no hay campaña completa nueva ni cierre de I4b. [Evidencia nativa del diagnóstico](docs/validation/evidence/2026-10-22-i4b-lifecycle-check.json).
