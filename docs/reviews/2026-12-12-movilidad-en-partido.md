# Movilidad humana en partido · tramo DEV

Alcance **DELEGADO a Claude** e implementación de Codex sobre `34e64e66`. En DEV › Parámetros, el interruptor viene apagado y el selector guarda el ID en `sc.players.selection.v1`. La selección se fija al iniciar un partido o una revancha. Director y `RallySim` usan la misma transformación de velocidad y aceleración base (±12 %) en el cuerpo humano. El catálogo se incluye en el paquete DEV de iOS. La activación para jugadores queda pendiente de Rafael. La revisión cruzada de la primera entrega pidió los cambios de la ronda 2.

**Neutralidad.** Los dos casos congelados de `Off_ReplaysTheFrozenMainReference_BitForBit` pasan contra las firmas de `main`. En la medición, los SHA-256 de las 48 trazas de Completo coincidieron con los de sus controles apagados. Las trazas incluyen los pasos de pelota, cuerpo, energía y resultados registrados.

| Configuración | Antes y después |
|---|---|
| Defaults (132 claves), P0 efectivo, SL5 T3 | `207da8f2c636`, `7a5972dacf1e`, `d09119d6321b` |
| V, SL5 V, ancla VL1 | `28e63d17dfbf`, `8ec4deffc6c1`, `24531a50618a` |
| RallyParams con «Saque nuevo» encendido / apagado | `eca759185bb6` / `43694933a26e` |
| RallyParams, proyecciones vigentes | `c52abd67f633`, `2651908ca0f1`, `b2311f168c30` |
| SimulationKey y proyecciones T3 / P0 | `166a96e319c7`, `0d39e6016bd8` / `8de3f2ecb217` |

**Paridad.** PlayMode avanzó el host explícitamente y comparó llegada, posición, velocidad y fase contra los pasos del simulador. La carrera corta con Fondista y Completo recorrió 0,773 m en 76 pasos con cansancio. La carrera larga de la pareja con Definidor recorrió 1,606 m en 96 pasos sin cansancio. EditMode verificó que Estratega camina con la misma cinemática que el laboratorio.

**Medición.** Ocho semillas × dos estados de cansancio × tres dificultades por condición. El bot humano alternó la intención de drop y drive recto y se alternó el primer sacador. Las 480 recepciones controladas cruzaron ambos lados y pelotas corta/larga. La geometría de esas recepciones se repitió por nivel y semilla, con energía 40 cuando el cansancio estaba encendido. Los 240 partidos registraron 4.843.880 pasos, cero abortos y cero fallos de sistema.

| Perfil | Llegada a blanco común en corto / largo, mediana en pasos | Llegadas posibles en partido | Holgura media en partido | Puntos ganados Fácil / Medio / Difícil | Partidos ganados |
|---|---:|---:|---:|---:|---:|
| Apagado y Completo (48 partidos por condición) | 82 / 176 | 2.993 / 3.172 | 364,1 ms | 76 / 69 / 10 | 4 / 48 |
| Fondista | 82,5 / 172,5 | 3.149 / 3.318 | 358,3 ms | 84 / 68 / 13 | 8 / 48 |
| Definidor | 80,5 / 178,5 | 2.867 / 3.039 | 361,0 ms | 80 / 63 / 11 | 6 / 48 |
| Estratega | 82,5 / 180 | 2.741 / 2.910 | 354,1 ms | 89 / 46 / 11 | 6 / 48 |

Blanco común a 1,00 m y 4,63 m. A 120 Hz, Fondista ganó 29 ms en largo y Definidor 12,5 ms en corto frente a Completo. En corto, la holgura media controlada fue de 275 a 292 ms. En largo, todos los planes libres quedaron estirados con 0 ms. Las victorias se concentraron en Fácil y Medio.

1. **Propuesta para Rafael.** Mantener ±12 % y comparar los perfiles en una prueba humana contrabalanceada con pelotas cerca del límite de llegada. Medir cuántas veces cambia un contacto estirado a colocado y si el jugador identifica la ventaja antes de decidir una activación.

**Puertas en `3800e6c3`, árbol limpio.** EditMode 1.320/1.320. PlayMode 1.479/1.479 en el Mac del PO. `check-release` dev y prod OK, build 1684. AutoQA MVP V 18 PASS, 0 FAIL, 0 inconclusos y 0 sin evaluar. Nivel 1, salida 0. La suite incluyó la regresión de volea v2 con cansancio. La comparación de trayectorias en partido cubre la carrera hacia el bote.

**Evidencia local.** En `Logs/evidence/2026-12-12-movilidad-en-partido/` quedan los XML de los RED por aserción (`red-editmode`, 53/54 y `red-playmode`, 1/4), los GREEN focalizados (86/86 y 6/6), las puertas y el resumen del estudio. AutoQA queda en `Logs/autoqa/20261212T002047Z-3800e6c3-v-21508/`. El XML y las tablas de Editor están en `Logs/experiments/mobility/run-sbQz5Wli/`.

El Core administrado exportado para iOS con `SQUASH_DEV` reprodujo ambas tablas byte a byte en `Logs/experiments/mobility/run-RKkNfKYm/`. La exportación experimental usa `Builds/iOS-mobility-dev`. Los 3.040 archivos de `Builds/iOS-dev` conservaron contenido y fecha de modificación.

## Ronda 2

**Aislamiento en PlayMode.** Antes de cada caso, el arnés guarda el interruptor y el ID de perfil, y desactiva la movilidad. Al terminar los restaura, también tras un fallo del caso. El RED del partido con Fondista guardado observó 181 pasos donde el cuerpo neutral requería 186. El GREEN acreditó los 186 pasos y restauró ambas preferencias.

**Volea v2 en partido.** Definidor recibió con cansancio activo, 60 puntos de energía y factor de cansancio 0,143. Hasta el paso anterior al contacto, la posición, la velocidad y los marcos de contacto coincidieron con la cinemática del perfil. La velocidad se distinguió de la referencia neutral y el golpe usó los marcos de esa misma carrera. El toque eligió la volea y la orden se aplicó como Perfect en el paso 108, antes del bote previsto en el 129. Se cobró el coste de volea y hubo cero fallos de sistema.

**Catálogo.** RED retroactivo sobre `7a155abe`, con solo `BuildScript.cs` sustituido temporalmente en el árbol por la versión de `34e64e66`. DEV falló por aserción al faltar el registro del catálogo y prod pasó. Se restauró el archivo con `git checkout` y ambos casos pasaron. La prueba consulta el contexto de compilación de Unity mediante reflexión. [Código de referencia de Unity 6000.3](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.3/Editor/Mono/BuildPipeline/BuildPlayerContext.cs)

**Puertas completas en `15194f23`, árbol limpio.** EditMode 1.322/1.322 y PlayMode 1.481/1.481 en el Mac del PO. `check-release` dev y prod OK, build 1686. El catálogo exportado en DEV es idéntico al original y prod no lo incluye. AutoQA MVP V dio 18 PASS, 0 FAIL, 0 inconclusos y 0 sin evaluar, nivel 1 y salida 0. Los dos casos congelados de neutralidad volvieron a pasar.

**Evidencia local.** En `Logs/evidence/2026-12-12-movilidad-en-partido/ronda-2/` quedan `red-isolation.xml`, `red-catalog-retroactive.xml`, los GREEN focalizados (`green-mobility.xml` 6/6 y `green-catalog.xml` 2/2), los XML completos y la salida de ambas exportaciones. AutoQA queda en `Logs/autoqa/20261212T022350Z-15194f23-v-17906/`. La revisión de esta ronda queda pendiente.
