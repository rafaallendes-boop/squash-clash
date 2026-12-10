# Puertas de «Practicar volea», rondas 3 y 4

Head probado `ac1e53d4d716b9afdf363d0cce77fcdd0346a303`. Incluye `origin/main` `35ebd3d`, que avanzó con #181–#183, solo documentación. El código es idéntico al del GREEN filtrado. Mac del PO, Unity 6000.3.27f1, bajo el lock compartido. Horas de Chile del 10 dic.

| Puerta | Horas | Resultado | Evidencia |
|---|---|---|---|
| `scripts/test.sh editmode`, corrida 1 | 14:31:10–14:33:10 | 1.318/1.319 aprobadas, 1 fallida, 0 omitidas | [Salida](editmode-output.txt), [XML](editmode.xml) |
| `scripts/test.sh playmode` | — | Pendiente por la detención | — |
| `scripts/check-release.sh` | — | Pendiente por la detención | — |

La única falla de la corrida 1 fue `ReplaySlowWindowTests.AllocationCounter_SeesADeliberateAllocation_PositiveControl` (`ReplaySlowWindowTests.cs:138`). El control positivo esperaba que la diferencia de memoria reportada por `GC.GetTotalMemory(false)` fuera mayor que cero y observó −88.018.944 bytes. Una hipótesis es que el recolector de basura corrió entre las dos lecturas. La causa no se ha demostrado. Las 28 pruebas nuevas de EditMode aprobaron y el log no contiene errores CS. El diff de la rama no incluye archivos `Replay*` ni modifica pruebas existentes.

Por AGENTS §2 y el encargo de la ronda 3, la validación se detuvo al fallar la primera puerta. En la ronda 4, Claude autorizó una sola repetición de EditMode sobre `e327ad6d7645e4c7529243f078d9880c723aadff`, mediante una decisión delegada por Rafael el 10 dic. Ese head solo añade la evidencia de la corrida 1 sobre `ac1e53d`.

AutoQA no aplica a este diff. Los criterios 26–27 requieren observación en iPhone.

## Estado de la ronda 4

La repetición quedó pendiente el 10 dic a las 14:41:32 (Chile). Un proceso auxiliar de Chrome ocupó aproximadamente un núcleo de manera sostenida durante las comprobaciones de 14:35 a 14:41, por lo que no se cumplió la condición de ejecutar con el Mac sin otra carga. El lock estaba libre y Unity no se inició. La repetición autorizada sigue disponible en `e327ad6`.

## Inicio de la ronda 5

El 2026-12-10 14:44:47 -0300 (Chile), bajo el lock compartido, `uptime` informó `14:44  up 16 days,  7:45, 74 users, load averages: 2.38 2.72 3.20`. `pgrep -lf "[U]nity.app/Contents/MacOS/Unity"` no encontró otro Unity. Tampoco se detectaron otra build ni otra suite. La precisión delegada de la ronda 5 permitió la actividad de Chrome.

La repetición se ejecuta sobre el commit que añade este registro. Su diff sobre `ac1e53d` contiene solo evidencia de las puertas.
