# Entrena tu golpe, PR 3: contador, resumen y métrica de tanda (5 dic 2026)

**Rama:** `feat/entrena-pr3`, desde `94ebcd8`. **Adenda:** `docs/superpowers/specs/2026-12-05-entrena-tu-golpe-pr3.md`, aprobada por el PO el 5 dic con Q1–Q4 en la opción (i) (§9 de la adenda y `docs/reviews/2026-11-18-po-approvals.md`).

## Qué hace
- **Contador:** en la barra de tanda aparece «Pelota k de N» (`drill-bar-count`). Se oculta cuando la tanda se corta por un lanzamiento ajeno.
- **Resumen:** la tarjeta de fin ahora tiene un bloque con los totales. Las filas Perfecto, Válido (con «Adelantado n · Atrasado m» debajo), ¡Temprano!, ¡Tarde! y Sin golpe se muestran siempre. «Después del bote» se muestra solo en «Volea» y «Otros», solo si es mayor que 0. Las filas salen de `Core/Shot/ShotDrillSummary.cs`, que es una función pura.
- **Métrica:** cada tanda escribe una línea aditiva `drill-run` en `UserMetrics`, también si se corta (`finished`, `stopped`, `rally`, `foreign-launch` o `quit`). Lleva las pelotas jugadas, los ocho contadores y la duración real. El juego no la lee.
- **Fuera de alcance, sin tocar:** timing, gesto, contrato, reloj, física, `RallyParams`, presets, `DefaultPreset.json`, SimulationKey y `SafeAreaLayout`. No se agregan capas nuevas.

## Decisiones y excepciones
- **Q1 (i), autorización del PO:** la única aserción existente que cambia es `ZShotDrillMenuTests.cs:563`. Ahora compara solo las tres primeras etiquetas de `drill-end-card` (`Take(3)`); las aserciones por nombre (`:565-570`) quedan igual.
- **`UpdateDrill`, decisión del líder técnico tomada después de la aprobación** (nota en §3.3 de la adenda): este tercer método lleva los totales a la línea `quit`. Sin él, esa línea saldría en 0. Cumple Q4 (i) y no cambia los campos de la línea.
- **Un test nuevo cambió después del RED:** en `bcaf398`, la suelta tardía de `Summary_ShowsTheRunTotals_Drive` pasó a las recetas 2 y 4, porque en las recetas 0 y 1 la ventana se cierra unos 6 ms después de T*. Las aserciones son las mismas. Está registrado en el README del RED.

## RED (evidencia en `docs/validation/evidence/2026-12-05-entrena-tu-golpe-pr3/red/`)
Las corridas fueron sobre `0900324`, con 0 errores CS y fallas por aserción:
- `editmode ShotDrillSummary`: 7/0/7.
- `editmode UserMetricsDrillRun`: 7/1/6, con una guarda.
- `playmode ShotDrillSummary`: 22/1/21, con una guarda.

Hubo un RED adicional para los totales de `quit` (`db2978f`): 9/8/1. También se hizo una comprobación por mutación de `Metric_QuitMidRunCarriesTheTotals`: con la llamada a `UpdateDrill` quitada, falla 0/1 por aserción. La mutación no se commiteó.

## Puertas sobre `8403f30` (árbol limpio antes y después de cada una, lock compartido de Unity)
- EditMode 1216/1216.
- PlayMode 1192/1192. Los XML dan `config=207da8f2c636` en 972 casos. La única aparición de `767d11f3bc2c` es de `DevPanelViewTests.PresetsSaveVisibleRecoverOnBootExportImportAndRejectReservedName`, un test que ya estaba en `main`.
- `check-release.sh`: OK en dev y prod (build 1406).
- AutoQA `mvp`: PASS, 18/0/0/0, canario FAIL como se espera, nivel 1 (run `20261206T000110Z-8403f30-v-29498`).
- AutoQA `mvp --suite volley`: PASS, 18/0/0/0, canario FAIL como se espera, nivel 1 (run `20261206T000128Z-8403f30-volley-9393`).

Antes, sobre `62dac41`, PlayMode había dado 1189/1189. Después se agregaron tres tests de cobertura y la limpieza de un test de layout.

Los commits posteriores a `8403f30` solo agregan documentación.

## Hashes de AGENTS §5
No cambian: defaults `207da8f2c636`, SimulationKey `166a96e319c7` y `RallyParams` `249979628e7c`. Ningún archivo que los define está en el diff.

## Autoría y revisión
Implementó Claude con Sonnet (subagente). Revisó un subagente Claude Opus, en solo lectura, distinto del implementador, como pidió el PO el 4 dic. Por eso la revisión **no es independiente** (AGENTS §2).

El veredicto fue «Aprobar con observaciones»; ninguna bloqueaba. Se atendieron:
- tests de PlayMode para `quit` a mitad de tanda, «Repetir» con dos líneas y un partido durante el cierre sin una segunda línea;
- la limpieza del caso «Otros» hecho a mano en el test de layout;
- el registro de `UpdateDrill` y del cambio posterior al RED.

Quedan sin cambiar:
- «volea» se decide de dos maneras: el resumen mira el id `volley` y la clasificación mira la receta 6. Hoy coinciden, pero una tanda mixta futura los separaría;
- `BeginDrill` sobre una tanda abierta descarta su línea sin avisar. En producción no puede pasar, porque `Begin` llama antes a `Stop()`.

## Pendiente
- Observación en el iPhone, en una ventana coordinada (AGENTS §8): la checklist de §5 de la adenda. El perfil vence el 11 dic.
- El PR 4 (récord por tanda) está sin empezar.
