# Entrena tu golpe, PR 4: récord por tanda (5 dic 2026)

**Rama:** `feat/entrena-pr4`, desde `d5d9857`.
**Adenda:** `docs/superpowers/specs/2026-12-05-entrena-tu-golpe-pr4.md`, aprobada por el PO el 5 dic con Q1–Q4 en la opción (i). Está registrada en `docs/reviews/2026-11-18-po-approvals.md`.

## Qué hace

- **El récord:** cada tanda terminada guarda su mayor número de «Perfecto». Se guarda en `sc.records.drill.<id>.perfect`, dentro de `PersonalRecords`, y entra en `AllKeys()`, así que el «Borrar récords» y el interruptor DEV también lo cubren.
- **Qué cuenta:** las tandas cortadas no cuentan. En «Volea», los golpes después del bote tampoco suman.
- **Tarjeta de fin:** una línea nueva, `drill-end-record`, dice «¡Nuevo récord! k Perfectos» o «Tu récord: k Perfectos», y «1 Perfecto» en singular. Va entre «N pelotas jugadas.» y el resumen.
- **«Tus récords»:** una fila nueva, «Entrena tu golpe», muestra «Drive 9 de 12 · Volea 6 de 8». Si una tanda no tiene récord aparece «Volea —», y si ninguna lo tiene, solo «—».
- **Márgenes:** para que la pantalla quepa en el SE, `.sc-records-value` baja su margen inferior de 16 a 8 px. La adenda permite recortar márgenes; no cambian tamaños de letra ni altos.
- **Qué no se toca:** timing, gesto, contrato, reloj, física, `RallyParams`, presets, `DefaultPreset.json`, SimulationKey, `ShotDrillMode` ni ningún test existente.

## RED (evidencia en `docs/validation/evidence/2026-12-05-entrena-tu-golpe-pr4/red/`)

- Con `playmode DrillRecords` sobre `a0d9a0a`: 22 tests, 5 pasan y 17 fallan, con 0 errores CS. Todas las fallas son por aserción, y las 5 que pasan son guardas declaradas.
- Una primera corrida sobre `6e92c66` tenía dos errores en los propios tests. Se corrigieron antes de guardar la evidencia, y el README lo dice.
- Los cambios hechos después del RED (`9dbd621`) están declarados en el README:
  - una aserción de «texto sin cortar» se quitó, porque el valor más ancho ocupa dos líneas y `AssertFits` lo admite;
  - la comprobación de visibilidad de un test sin cuadros cambió de forma;
  - el margen bajó de 16 a 8 px.

## Puertas sobre `c3b8d67`

Las puertas corrieron sobre un árbol limpio antes y después de cada una, con el lock compartido de Unity.

- EditMode 1216/1216.
- PlayMode 1214/1214. Los XML dan `config=207da8f2c636` en 994 casos. La única aparición de `767d11f3bc2c` viene de `DevPanelViewTests.PresetsSaveVisibleRecoverOnBootExportImportAndRejectReservedName`, que ya estaba en `main`.
- `check-release.sh` OK en dev y prod (build 1420).
- AutoQA `mvp` PASS 18/0/0/0, con el canario FAIL que se espera, nivel 1 (run `20261206T021851Z-c3b8d67-v-7366`).

Antes, sobre `9dbd621`, PlayMode dio 1214/1214. Los commits posteriores a `c3b8d67` son solo de documentación.

## Hashes de AGENTS §5

No cambian: defaults `207da8f2c636`, SimulationKey `166a96e319c7` y `RallyParams` `249979628e7c`.

## Autoría y revisión

Implementó Claude con Sonnet, como subagente. Revisó un subagente Claude Opus en solo lectura, por pedido del PO del 4 dic. Por eso la revisión **no es independiente** (AGENTS §2).

El veredicto fue «Aprobar con observaciones», y se atendieron todas en `c3b8d67`:
- el test de layout ahora limpia los récords de partido que siembra;
- se declararon los cambios hechos después del RED;
- se corrigieron las citas de la adenda.

## Pendiente

- Observación en el iPhone, en una ventana coordinada (§5 de la adenda; el perfil vence el 11 dic):
  - la línea de récord en la tarjeta;
  - el valor de «Tus récords» repartido en dos líneas (la revisión advierte que el corte puede caer dentro de un par, por ejemplo «Volea / 8 de 8»);
  - el margen más chico entre las filas.
