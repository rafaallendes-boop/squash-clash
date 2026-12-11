# Informe de condensación de AGENTS.md — 11 dic 2026

Original: 91.473 bytes y 296 líneas, SHA-256 `2ec8da9e…a36b`. Está archivado byte a byte en [AGENTS-archive-2026-12-11.md](AGENTS-archive-2026-12-11.md) (`main` `1444760`). El `AGENTS.md` nuevo tiene 20796 bytes y 125 líneas. Solo documentación. Pedido de Rafael del 11 dic: «Ahora aprovecha de actualizar agents.md y claude.md para que tengan la info mas actualizada posible». Escribió Claude (Opus).

| Parte del original | Resultado |
|---|---|
| §1 fuentes de verdad | Queda (§1). Agrega `docs/roadmap.md` como estado del producto, la carpeta de specs y `git log`/`gh` como fuente de las fusiones |
| §2 roles, créditos, delegación del 10 dic, autonomía del 22 nov | Quedan (§2), con sus literales |
| §2, §7 y §8 «SC-PM coordina con Rafael una ventana» | Queda igual en los tres. §8 agrega que el 11 dic la ventana la abrió Rafael directamente con Claude |
| §2 fusión, defecto y retiro de worktrees | Quedan (§2). Se explicitan dos prácticas ya registradas en §6: archivar los ignorados en `Logs/archive-…` y que una repetición única necesita autorización expresa. También se explicita cómo se registran los sí literales y las decisiones DELEGADAS |
| §3 reglas inamovibles | Quedan (§3). Agrega la ruta del lock de Unity y la regla de la prueba (a) de `ZReplayRecorderTests` (antes en §6, registro de #158). El RED guardado antes de implementar viene del comentario de #131 (1 dic) |
| §4 zonas protegidas | Queda igual |
| §5 hashes vigentes (defaults, SimulationKey, RallyParams de #173, P0-calib-1) | Quedan (§5), acortados. Las anclas de los tests se verificaron el 11 dic con `grep` |
| §5 hashes anteriores a #173 y la corrección de registro del 1 dic | Solo en el archivo |
| §6 registros de fusiones del 21 nov al 10 dic (#84–#186), con puertas, revisiones y aprobaciones | Solo en el archivo. Los resume `docs/roadmap.md` |
| §6 instalaciones anteriores a la 1676 (865 a 1606, y la 1230 detenida) | Solo en el archivo |
| §6 limpiezas de disco del 5 dic y worktrees retirados | Solo en el archivo |
| §6 app instalada 1676 | Queda (§6), resumida |
| §6 pendientes, aceptaciones acotadas y observaciones abiertas (M1 93,80 % solo para la build de prueba, alcance de #166, #174, #136, #137, #144 (d), #145, #126, #149, #184, decisiones de App Store de #85) | Quedan (§6), agrupadas |
| §6 «Sin registro» de revisiones cruzadas (24 nov–1 dic) | Queda como una línea que remite al archivo |
| §6 página de privacidad, dirección del PO, etapas cerradas | Quedan (§6) |
| §6 globo defensivo del 27 nov (recomendación de no integrar; nada se integra sin el sí del PO) | Queda (§6). Aparte, #188 es una PR nueva sobre el globo del rival, abierta y sin revisar en este registro |
| PR abiertas #188–#193 | Nuevas en §6. No figuraban en el original |
| Rama sin fusionar `codex/sl56-return-rule` | Queda (§6). `codex/sl56-diagnostic-s3-plan` y `experiment/sl56-post-frontis` ya se fusionaron en #31 y #43 |
| §7 autorizaciones | Quedan (§7). Se acorta G1 (la reapertura del 18 nov terminó con el modo product lead) |
| §8 perfil vigente, renovación, condición de instalación | Quedan (§8) |
| §8 perfiles anteriores y el intento de renovación del 9 dic por la mañana | Solo en el archivo. Queda que Xcode puede reusar el perfil vigente |
| Procedimiento de instalación y problemas conocidos | Nuevo en §8, sacado de las notas de instalación registradas en §6 del original y de la del 11 dic |

## Dudas detectadas (no resueltas)

1. La delegación del 10 dic no dice hasta cuándo vale. Se conserva el literal sin agregarle plazo.
2. §2 atribuye a SC-PM la coordinación de las ventanas de instalación. En los hechos la coordinaron SC-PM, SC-Lead o Claude según el día. Se conserva el texto del PO y se anota el caso del 11 dic.
3. Las PR #188–#193 se abrieron el 11 dic desde la cuenta `rafaallendes-boop`. Este registro no sabe quién las implementó ni si tienen revisión y puertas. #188 y #189 cambian la IA del rival y podrían mover los hashes de `RallyParams` de §5.
