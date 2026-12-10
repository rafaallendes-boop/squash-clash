# Puertas de «Practicar volea», ronda 3

Head probado `ac1e53d4d716b9afdf363d0cce77fcdd0346a303`. Incluye `origin/main` `35ebd3d`, que avanzó con #181–#183, solo documentación. El código es idéntico al del GREEN filtrado. Mac del PO, Unity 6000.3.27f1, bajo el lock compartido. Horas de Chile del 10 dic.

| Puerta | Horas | Resultado | Evidencia |
|---|---|---|---|
| `scripts/test.sh editmode` | 14:31:10–14:33:10 | 1.318/1.319 aprobadas, 1 fallida, 0 omitidas | [Salida](editmode-output.txt), [XML](editmode.xml) |
| `scripts/test.sh playmode` | — | Pendiente por la detención | — |
| `scripts/check-release.sh` | — | Pendiente por la detención | — |

La única falla fue `ReplaySlowWindowTests.AllocationCounter_SeesADeliberateAllocation_PositiveControl` (`ReplaySlowWindowTests.cs:138`). El control positivo esperaba que la diferencia de memoria reportada por `GC.GetTotalMemory(false)` fuera mayor que cero y observó −88.018.944 bytes. La causa de esa diferencia no está determinada. Las 28 pruebas nuevas de EditMode aprobaron y el log no contiene errores CS.

Por AGENTS §2 y el encargo de la ronda 3, se detuvo la validación al fallar la primera puerta. No se corrigió ni reintentó. Quedaron pendientes el push y la PR en borrador, el comentario en #180 y los criterios 26–27 en iPhone. AutoQA no aplica a este diff. Se liberó el lock y se retiró la copia temporal de `scripts/device.env`.
