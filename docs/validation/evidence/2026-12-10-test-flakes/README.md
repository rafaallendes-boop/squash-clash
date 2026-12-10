# Estabilización de pruebas EditMode, 10 dic 2026

La implementación y el cambio de las pruebas existentes fueron autorizados por decisión **DELEGADA a Claude**. La rama `codex/test-flakes-1210` parte de `eebc41f4a9d2e7484ba8afc790bf89c607b426a8`, verificado contra `origin/main`.

**Benchmark.** Se inspeccionó `83bf00d8` en el clon local que lo contiene y se verificó que su diff aplica sobre la base con `git apply --check`. El constructor de prueba inyecta las duraciones de las muestras y el camino público conserva el cronómetro. Si se incluye alguno de los primeros 20 reinicios, el máximo sintético es 5 ms. Si se omite el reinicio 21, desaparece la muestra de 0,75 ms. La prueba también exige 200 muestras, 220 reinicios y cero instancias vivas. La revisión fue estática y el commit no se incorporó.

**Laboratorio de asignaciones.** En un proyecto temporal separado de la regresión se intentó comparar los contadores de `System.GC` con las muestras de `GC.Alloc` en EditMode de Unity 6000.3.27f1, bajo el lock compartido. La única corrida salió con código 1 y no generó XML. El compilador informó `Assets/AllocationLabTests.cs(32,73): error CS0117: 'ProfilerCategory' does not contain a definition for 'Any'`. El error está en el arnés temporal. No se obtuvo ninguna medición ni se verificó el comportamiento ante una recolección. El código y el log del laboratorio quedaron en la ruta apuntada por el archivo local ignorado `Logs/test-flakes-20261210/lab-path`.

**Detención.** Según el encargo y AGENTS.md, no se corrigió ni repitió la corrida. Quedaron pendientes el cherry-pick, el cambio de contador, las diez corridas filtradas, las puertas finales y la PR en borrador. El lock se liberó y `scripts/device.env` no se llegó a copiar.

## Ronda 2

Por decisión **DELEGADA a Claude**, el CS0117 del laboratorio se corrige sustituyendo `ProfilerCategory.Any` por `ProfilerCategory.Internal`, la categoría que documenta Unity para `GC.Alloc`. [Referencia de Unity 6000.3](https://docs.unity.com/en-us/engine/6000.3/script-reference/unity/profiling/profilerrecorderoptions/collectonlyoncurrentthread).

El laboratorio aislado dio 1/1 (salida 0) en Unity 6000.3.27f1 con Mono. `GC.GetTotalAllocatedBytes(bool)` no existe y `GetAllocatedBytesForCurrentThread()` dio 0 en las tres lecturas. Tras liberar 4 MiB y forzar dos recolecciones, `GetTotalMemory(false)` pasó de 14.102.528 a 18.300.928 y bajó a 11.821.056 B. El registro `GC.Alloc`, limitado al hilo de la prueba y sin sobrescritura, pasó por 0 → 1 (arreglo de 1 B) → 2 (4 MiB) → 2 (dos recolecciones, contador de GC 81 → 83) → 3 (arreglo de 1 B posterior). Las lecturas acreditan que una recolección no borra las muestras y que el registro sigue capturando asignaciones después de ella.

**RED por aserción.** Una corrida filtrada con mutaciones locales dio 3 fallos de 3 pruebas y salida 1. Al conservar temporalmente la muestra 20, `Benchmark_DiscardsWarmup` midió un máximo de 5 ms frente al límite de 1 ms. Al activar temporalmente la asignación de 4 MiB en las dos pruebas que exigen cero asignaciones, cada una registró 1 frente a 0. No hubo errores CS. Se retiraron las tres mutaciones antes de la tanda de estabilidad.

**Implementación.** Se incorporó `83bf00d8` con cherry-pick. El benchmark obtiene duraciones sintéticas en el test y mantiene su cronómetro en la ruta pública. Los dos pares de pruebas de repetición registran muestras `GC.Alloc` en el hilo que ejecuta el bucle. Conservan el cero exacto como criterio y usan una asignación deliberada de 4 MiB para el control positivo. El contador mide eventos de asignación durante cada bucle calentado. `ReplaySlowWindowTests` sigue exigiendo que las 20.000 llamadas encuentren una ventana válida.

**Estabilidad.** Diez corridas consecutivas de `scripts/test.sh editmode <filtro>` sobre `492528e2e51cf3992c3daa29b89ea2e63225ac28`, con el lock compartido. El filtro juntó `Benchmark_DiscardsWarmup` y los dos controles de cada fixture de repetición. Se cotejaron los cinco nombres y el resultado de cada prueba en cada XML fresco. Horas de Chile del 10 dic.

| Corrida | Horas | Aprobadas | Fallidas | Omitidas | Salida del script |
|---|---|---:|---:|---:|---:|
| 1 | 15:17:29–15:17:42 | 5/5 | 0 | 0 | 0 |
| 2 | 15:17:42–15:17:51 | 5/5 | 0 | 0 | 0 |
| 3 | 15:17:51–15:18:01 | 5/5 | 0 | 0 | 0 |
| 4 | 15:18:01–15:18:10 | 5/5 | 0 | 0 | 0 |
| 5 | 15:18:10–15:18:20 | 5/5 | 0 | 0 | 0 |
| 6 | 15:18:20–15:18:30 | 5/5 | 0 | 0 | 0 |
| 7 | 15:18:30–15:18:40 | 5/5 | 0 | 0 | 0 |
| 8 | 15:18:40–15:18:50 | 5/5 | 0 | 0 | 0 |
| 9 | 15:18:50–15:19:00 | 5/5 | 0 | 0 | 0 |
| 10 | 15:19:00–15:19:09 | 5/5 | 0 | 0 | 0 |

**Puertas oficiales.** Una sola corrida por puerta sobre el head limpio `cc8930adc78db1a119971b1b1a0866650d1a5558`, en el Mac del PO con el lock compartido. El commit posterior añade exclusivamente esta evidencia.

| Puerta | Horas de Chile | Resultado | Salida del script |
|---|---|---|---:|
| `scripts/test.sh editmode` | 15:19:21–15:21:27 | 1.319/1.319, 0 fallidas, 0 omitidas | 0 |
| `scripts/test.sh playmode` | 15:21:28–15:40:33 | 1.476/1.476, 0 fallidas, 0 omitidas | 0 |
| `scripts/check-release.sh` | 15:40:33–15:42:03 | OK en dev y prod, build 1670 | 0 |

Los dos perfiles registraron `gitHash=cc8930ad` y `gitDirty=false`. Los XML y logs se conservaron localmente en `Logs/test-flakes-20261210/r2/`. Se retiró la copia de `scripts/device.env` al terminar la validación.
