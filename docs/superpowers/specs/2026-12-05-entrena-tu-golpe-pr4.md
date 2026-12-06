# «Entrena tu golpe», PR 4: récord por tanda (adenda)

5 dic 2026. Base `main` `d5d9857`. Adenda de `docs/superpowers/specs/2026-12-01-entrena-tu-golpe.md` (§4 y §10: «PR 4 (opcional): récord por tanda (por ejemplo, más «Perfecto») en «Récords»»). No cambia esa spec. Pedido del PO, 5 dic: arrancar el PR 4 ya, con el cupo que queda.

**Estado: aprobada por el PO el 5 dic** (§8). Respondió las cuatro preguntas con la opción recomendada.

Las citas `archivo:línea` son sobre `d5d9857`. Rutas cortas: `PersonalRecords.cs` y `FirstRunFlow.cs` están en `Runtime/Menu/`; `Hud.uss` está en `Runtime/Resources/Visual/`. Todo cuelga de `Assets/SquashClash/`.

## 1. Qué hay en `main`

- **Récords personales** (`PersonalRecords.cs`):
  - viven en `PlayerPrefs` con el prefijo `sc.records.*` y se listan en `AllKeys()` (`:27-33`);
  - el interruptor DEV `Enabled` (`:26`) apaga toda escritura;
  - `Clear()` borra todas las claves (`:42`);
  - `Apply(MatchSummary)` devuelve una línea por récord batido, y `CardLine` arma «¡Nuevo récord! …» (`:83`).
  - Todo esto es solo vista y persistencia: el juego nunca lee los récords.
- **Pantalla «Tus récords»** (`FirstRunFlow.cs:164-176`, `ShowRecords :255-266`): seis filas `Stat` con etiqueta y valor. Su ajuste en los cuatro teléfonos lo vigilan `ZDeviceLayoutTests.cs:109` y `ZPointStreakLayoutTests.cs:75`, `:91`.
- **Tarjeta de fin de tanda** (PR 3): kicker, título, «N pelotas jugadas.», `drill-end-summary` y tres botones. Se llena en `TickDrillEnd` (`FirstRunFlow.cs:~699`). Solo la ve una tanda **terminada**.

## 2. Alcance

**En el PR 4:**
- récord de «Perfecto» por tanda, guardado en `PlayerPrefs`;
- una línea de récord en la tarjeta de fin;
- una fila nueva en «Tus récords»;
- tests nuevos.

**Fuera del PR 4:**
- métricas nuevas: la línea `drill-run` ya lleva `perfect`;
- récords de partido sin cambios;
- la recepción del saque (PR 5).

**Prohibido** (regla fija del modo):
- timing, gesto, contrato, reloj, N2, `RallyParams`, presets, `DefaultPreset.json`, `ParamCatalog`, SimulationKey y los hashes de AGENTS §5;
- recetas, `ShotDrillMode.cs`, `ShotController.cs`, `PracticeMode.cs`, `ShotNoteView.cs`, `RallyDirector.cs` y `SafeAreaLayout.cs`;
- `scripts/*.sh` y `scripts/device.env`;
- los tests existentes: no se edita ninguno.

**Archivos que toca la implementación:**
- `PersonalRecords.cs`, `FirstRunFlow.cs` y `Hud.uss`, si hace falta;
- tests nuevos de PlayMode: `ZDrillRecordsTests.cs` y `ZDrillRecordsLayoutTests.cs` (+ `.meta`);
- la evidencia RED (§6).

## 3. Diseño

### 3.1 Qué es el récord (Q1 (i), Q3 (i))

- El récord de una tanda es el **mayor número de «Perfecto»** (`Count(ShotDrillVerdict.Perfect)`) en una tanda **terminada**. En «Volea», los golpes después del bote van en `AfterBounce` y no cuentan (P8).
- Las tandas cortadas no compiten. Una tanda que terminó pero se cortó por un partido durante el cierre (solo DEV) tampoco, porque nunca abre la tarjeta.
- **Claves:** `sc.records.drill.<id>.perfect`, una por tanda de `ShotDrills.All` (hoy `drive` y `volley`). Entran en `AllKeys()`, así que `Clear()` y la guarda de prefijo las cubren. Que la clave exista significa que la tanda se terminó al menos una vez, aunque sea con 0.
- **API:**
  - `PersonalRecords.ApplyDrill(string drillId, int perfect)` devuelve `(bool broken, int best)`;
  - `PersonalRecords.DrillBest(string drillId)` devuelve `int?`, `null` si la tanda nunca se terminó;
  - con `Enabled` en `false` no se escribe nada y `ApplyDrill` devuelve `(false, best actual)`.
- **Se bate** cuando `perfect` es mayor que el récord guardado, o cuando no hay récord y `perfect` es mayor que 0. Si no hay récord y `perfect` es 0, se guarda 0 sin celebrar.

### 3.2 Tarjeta de fin (Q2 (i))

`FirstRunFlow` llama a `ApplyDrill` una sola vez al abrir la tarjeta de una tanda terminada, en el mismo punto donde hoy arma el resumen. Si «Repetir» lleva a otra tarjeta, esa es otra tanda y aplica de nuevo.

La etiqueta nueva `drill-end-record` va **entre** `drill-end-text` y `drill-end-summary`, con el estilo `.sc-result-record` de la tarjeta del partido:
- si bate el récord: «¡Nuevo récord! 9 Perfectos»;
- si no: «Tu récord: 9 Perfectos».

En singular dice «1 Perfecto». Con `Enabled` apagado la etiqueta se oculta.

### 3.3 «Tus récords» (Q4 (i))

- **Fila nueva:** se llama `records-drills`, tiene la etiqueta «Entrena tu golpe» y va al final, después de «Victoria más rápida».
- **Valor:** es `records-drills-value`. Para cada tanda de `ShotDrills.All`, en orden, muestra «Drive 9 de 12» (Perfectos de N) si hay récord o «Drive —» si nunca se terminó, y las dos van unidas con « · ».
- **Sin récords:** si ninguna tanda tiene récord, el valor es «—», igual que las demás filas.
- **Si no cabe:** la pantalla tiene que caber en los cuatro teléfonos, con y sin récords. Se recortan solo márgenes y rellenos, nunca tamaños de letra ni altos por debajo de 44. Si aun así no cabe, se para y se avisa.

## 4. Criterios de aceptación (PlayMode)

- **(a) Regla del récord.** Sobre `PersonalRecords`, con `PlayerPrefs` limpio:
  - el primer `ApplyDrill("drive", 5)` bate y deja el récord en 5;
  - un 3 después no bate y no cambia nada;
  - un 7 bate;
  - un 0 como primera tanda guarda 0 sin batir, y la clave existe;
  - las tandas son independientes entre sí;
  - con `Enabled=false` no se escribe ninguna clave;
  - `Clear()` borra las claves nuevas, que empiezan con `sc.records.`.

  *Test:* `DrillRecord_RuleAndKeys`.
- **(b) Tarjeta.**
  - Jugando una tanda «Drive» completa con k Perfectos sintéticos (patrón del PR 3, `ZShotDrillSummaryTests`), la tarjeta muestra `drill-end-record` «¡Nuevo récord! k Perfectos», entre el texto y el resumen;
  - «Repetir» con menos Perfectos muestra «Tu récord: k Perfectos»;
  - el singular «1 Perfecto» se cumple;
  - con el interruptor de récords apagado, la etiqueta se oculta y no se escribe nada;
  - en «Volea», un golpe después del bote no suma al récord.

  *Test:* `EndCard_ShowsAndUpdatesTheRecord` y `EndCard_VolleyAfterBounceDoesNotCount`.
- **(c) Las cortadas no cuentan.** «Salir» a mitad de una tanda, y un partido a mitad, no escriben ninguna clave `sc.records.drill.*`. *Test:* `CutRuns_DoNotSetARecord`.
- **(d) Pantalla.**
  - Sin récords, `records-drills-value` dice «—»;
  - con solo «Drive», «Drive 9 de 12 · Volea —»;
  - con las dos, «Drive 9 de 12 · Volea 6 de 8».

  *Test:* `RecordsScreen_ShowsTheDrillRow`.
- **(e) Layout.** Sobre `ZDeviceFixture`, en los cuatro teléfonos, dev y prod:
  - `AssertFits` de `records-layer`, con y sin récords de tanda;
  - `AssertFits` de `drill-end-layer` con la línea de récord y el resumen de «Drive» y de «Volea»;
  - contraste según la regla de `ZUiLookTests`.

  *Test:* `ZDrillRecordsLayoutTests`. Son guardas existentes: `ZDeviceLayoutTests`, `ZPointStreakLayoutTests` y `ZShotDrillSummaryLayoutTests`.
- **(f) Nada más cambia.**
  - El diff solo toca los archivos de §2;
  - los récords de partido no cambian: guardas `ZRecordsTests` y `ZPointStreakRecordsTests` en verde sin editar;
  - `Refresh` sigue sin asignar memoria: guardas `ZShotDrillMenuTests` y `ZShotDrillSummaryTests`;
  - los hashes de §5 no cambian.

### RED

1. **Primer commit:** los tests nuevos y un esqueleto que compila. `ApplyDrill` y `DrillBest` no hacen nada, y no existen `drill-end-record` ni `records-drills`.
2. `./scripts/test.sh playmode DrillRecords` tiene que fallar **por aserción**, con más de cero tests y 0 errores CS. La evidencia (solo `README.md` y XML, **nunca `.log`**) va en `docs/validation/evidence/2026-12-05-entrena-tu-golpe-pr4/red/`.
3. Las guardas de (f) pasan desde el inicio y se declaran como tales.

## 5. iPhone

Es observación de producto, no puerta, en ventana coordinada (AGENTS §8; el perfil vence el 11 dic):
1. ¿la línea de récord se ve sin tapar el resumen?
2. ¿«Repetir» con una meta a la vista dan ganas de mejorar?
3. ¿«Tus récords» se lee bien en el teléfono?

## 6. Puertas

| Puerta | Qué tiene que dar |
|---|---|
| `./scripts/test.sh editmode` | todo en verde |
| `./scripts/test.sh playmode` | todo en verde en el Mac del PO |
| `./scripts/check-release.sh` | OK, dev y prod |
| `./scripts/autoqa.sh mvp` | PASS 18/0/0/0 + canario, nivel 1 (regla fija del modo) |

Cada puerta corre una vez sobre el head final, con el lock compartido de Unity. Si falla un test existente, se registra y se para.

Antes de abrir la PR se comprueba que `git log --name-only origin/main..HEAD -- '*.log'` no devuelve nada.

## 7. Reglas de AGENTS.md

- **§2:** implementa Claude con Sonnet y revisa un subagente Claude Opus; la revisión **no es independiente**. Una rama y una PR. Ante un defecto se registra y se para. La fusión es con el head exacto y `--match-head-commit`. Si se agota el límite de 5 horas, se detiene todo hasta que se renueve.
- **§3:** RED por aserción, un solo Unity, código en inglés y documentación en español.
- **§4, §5 y §8:** fuera de las zonas protegidas; hashes sin cambio; sin ventana coordinada no se instala.

## 8. Preguntas del PO y aprobación

Respondidas por el PO el 5 dic, en esta sesión, con la opción recomendada en las cuatro:
- **Q1 (i), «Más «Perfecto»»:** el récord es el mayor número de Perfectos.
- **Q2 (i), «Siempre»:** la tarjeta muestra «¡Nuevo récord! …» o «Tu récord: …».
- **Q3 (i), «Solo las terminadas».**
- **Q4 (i), «Una fila para las dos»** en «Tus récords».

Esta aprobación no acepta la etapa. La fusión sigue AGENTS §2 y la instalación, §8.
