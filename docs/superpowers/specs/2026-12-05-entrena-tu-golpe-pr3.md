# «Entrena tu golpe», PR 3: contador, resumen y métrica de tanda (adenda)

5 dic 2026. Base `main` `94ebcd8` (#148). Adenda de `docs/superpowers/specs/2026-12-01-entrena-tu-golpe.md` (aprobada por SC-Lead el 1 dic 10:14, §11). Detalla el PR 3 de su §10 **sin cambiarla**. Pedido del PO, 5 dic: «Entrena PR 3».

**Estado: aprobada por el PO el 5 dic** (§9).

Las citas `archivo:línea` son sobre `94ebcd8`. Rutas cortas:
- `FirstRunFlow.cs` está en `Runtime/Menu/` y `ShotDrillMode.cs` en `Runtime/Shot/`.
- `ShotDrills.cs` y `UserMetrics.cs` están en `Core/Shot/` y `Core/Diagnostics/`.
- `Hud.uss` está en `Runtime/Resources/Visual/`.
- Los tests citados están en `Tests/PlayMode/` y `Tests/EditMode/`.

Todo cuelga de `Assets/SquashClash/`.

## 1. Qué hay en `main`

- **Conteo** (`ShotDrills.cs`): `ShotDrillRun` expone `Played`, `Remaining`, `Finished` y `Count(ShotDrillVerdict)`. Las categorías son `Perfect`, `ValidEarly`, `ValidLate`, `Early`, `Late`, `NoSwing`, `AfterBounce` y `Other`. La suma de los `Count` es `Played`, según el criterio (c) del PR 1.
- **Fin y cortes** (`ShotDrillMode.cs`):
  - con la última pelota, `EndReason="finished"` (`:113`);
  - los cortes pasan por `CutRun` (`:125-131`), con `stopped`, `rally` o `foreign-launch`. `CutRun` deja `Current` en `null` antes de que nadie lea los totales.
  - **Nada se persiste.**
- **Pantalla** (`FirstRunFlow.cs`):
  - `drill-bar` tiene el nombre (`drill-bar-name`, `:648`) y «Salir»;
  - la tarjeta `drill-end-card` muestra «TANDA TERMINADA», el nombre y «N pelotas jugadas.» (`:692`), sin totales, como pedía el PR 2;
  - la clave de `Refresh` llega hasta el bit 256 (`:707`).
- **Capas:** `SafeAreaLayout` está lleno: 8 de 8 (`SafeAreaLayout.cs:15`, `:40`). El resumen va **dentro** de `drill-end-card`, como ya preveía la adenda del PR 2 (§3.2).
- **Métricas:** `UserMetrics` escribe una línea por evento con `JsonUtility` (`UserMetrics.cs:22`). El modelo de línea aditiva es `point-end` (`:67-71`, #131), y el de una línea abierta que se cierra al salir de la app es el partido: `EndSession` llama a `EndMatch(true)` (`:37-41`).

## 2. Alcance

**En el PR 3:**
- contador de pelota en la barra de tanda;
- totales por categoría en la tarjeta de fin;
- una línea aditiva `drill-run` en `UserMetrics` por cada tanda terminada o cortada;
- tests nuevos.

**Fuera del PR 3:**
- el récord por tanda (PR 4) y la recepción del saque (PR 5);
- cambiar la palabra por golpe: sigue la de `ShotNoteView` (P6 (i));
- una cifra resumen nueva, como «7 de 12 buenas»: el modo solo muestra lo que el juego ya da;
- los menores que dejó la revisión del PR 2 (`StartDrill` sin manejo de excepción; la rama «sin foco» de (f)).

**Prohibido** (regla fija del modo):
- timing, gesto, contrato de contacto, reloj, N2, `RallyParams`, presets, `DefaultPreset.json`, `ParamCatalog`, SimulationKey y los hashes de AGENTS §5;
- recetas, `PracticeLaunchDefinitions.cs`, `ShotNoteView.cs`, `ShotController.cs`, `PracticeMode.cs`, `RallyDirector.cs` y `SafeAreaLayout.cs`;
- `scripts/*.sh` y `scripts/device.env`;
- los tests existentes, salvo lo que se decida en Q1.

**Archivos que toca la implementación:**
- `ShotDrillMode.cs`: escribe la métrica;
- `UserMetrics.cs`: agrega la línea `drill-run`;
- `FirstRunFlow.cs`: contador y resumen;
- `Hud.uss`;
- uno nuevo en Core, `Core/Shot/ShotDrillSummary.cs` (+ `.meta`), con las filas del resumen como función pura;
- tests nuevos: EditMode `ShotDrillSummaryTests` y `UserMetricsDrillRunTests`; PlayMode `ZShotDrillSummaryTests` y `ZShotDrillSummaryLayoutTests` (+ `.meta`);
- la evidencia RED (§6);
- y `ZShotDrillMenuTests.cs:562-564`, solo si se aprueba Q1.

## 3. Diseño

### 3.1 Contador

Una etiqueta nueva, `drill-bar-count`, dentro de `drill-bar`, entre el nombre y «Salir». Dice «Pelota k de N» (Q2), donde:
- N es `Drill.Launches.Count`;
- k es la pelota en juego, `min(Played + 1, N)`: arranca en «Pelota 1 de 12», sube al resolverse cada pelota y en Cerrando queda en «Pelota 12 de 12»;
- con la tanda cortada por lanzamiento ajeno se oculta; ahí la barra dice «Tanda cortada», como hoy.

`drill-bar-name` no cambia. El texto solo se arma cuando k cambia: `Refresh` sigue sin asignar memoria si nada cambia (criterio (j) del PR 2).

### 3.2 Resumen en la tarjeta de fin

`drill-end-card` conserva su orden actual: kicker, título y «N pelotas jugadas.». Debajo agrega un bloque `drill-end-summary` y después vienen los tres botones de hoy. Cada fila tiene la etiqueta a la izquierda y el número a la derecha; los textos son los de P6 (i):

| Fila (`name`) | Etiqueta | Número | Cuándo se ve |
|---|---|---|---|
| `drill-end-row-perfect` | «Perfecto» | `Perfect` | siempre |
| `drill-end-row-valid` | «Válido» | `ValidEarly + ValidLate` | siempre |
| `drill-end-row-valid-split` | «Adelantado n · Atrasado m» (texto chico bajo «Válido») | — | siempre |
| `drill-end-row-early` | «¡Temprano!» | `Early` | siempre |
| `drill-end-row-late` | «¡Tarde!» | `Late` | siempre |
| `drill-end-row-noswing` | «Sin golpe» | `NoSwing` | siempre |
| `drill-end-row-afterbounce` | «Después del bote» | `AfterBounce` | solo en la tanda «Volea» (Q3) |
| `drill-end-row-other` | «Otros» | `Other` | solo si es mayor que 0 (Q3) |

- Las filas visibles suman `Played`. `AfterBounce` solo puede ser mayor que 0 en «Volea», por cómo funciona `ShotDrillMode.cs:105-107`.
- **Core puro:** `ShotDrillSummary.Rows(ShotDrillRun run)` devuelve las filas visibles en ese orden (`id`, etiqueta, número) y el texto de la división de «Válido». `FirstRunFlow` solo las pinta, así que los textos y la regla de visibilidad se prueban en EditMode.
- **Estilo:** el de la tarjeta de resultado del partido. Etiqueta en `--ink`, 14 px. Número en Rubik Bold, alineado a la derecha. La división, en `--ink-soft`, 12 px. Sin colores nuevos. La tarjeta tiene que caber en los cuatro teléfonos con los tres botones, dev y prod; si no cabe, se recortan solo márgenes y rellenos, nunca altos por debajo de 44 ni tamaños de letra, y si aun así no cabe se para y se avisa.

### 3.3 Métrica `drill-run`

Es una línea aditiva nueva; las existentes no cambian. `UserMetrics` gana dos métodos:
- `BeginDrill(string drill, int total)` abre la tanda y guarda la hora real;
- `EndDrill(string reason, int played, int perfect, int validEarly, int validLate, int early, int late, int noSwing, int afterBounce, int other)` escribe la línea y la cierra. Sin tanda abierta, no hace nada.

Campos de la línea: `drill` (id), `reason` (`finished`, `stopped`, `rally`, `foreign-launch` o `quit`), `total`, `played`, los ocho contadores y `durationSeconds` (tiempo real desde `BeginDrill`, solo observación, como `match-end`).

Quién llama:
- `ShotDrillMode` llama a `BeginDrill` cuando `Begin` acepta;
- llama a `EndDrill` justo donde hoy fija `EndReason` (`:113` y `CutRun`), con los totales leídos **antes** de soltar `Current`;
- usa `app.UserEvents?.` en las dos llamadas: sin métricas, no hace nada.

Cuándo se escribe:
- una tanda escribe **una sola** línea;
- terminar y después `Stop()` no escribe otra;
- cortar con 0 pelotas jugadas escribe la línea con `played=0`, porque el abandono temprano también es un dato.

Si la app se cierra con una tanda abierta, `EndSession` la cierra con `reason="quit"` (Q4), igual que el partido abandonado.

El juego nunca lee esta línea.

**Nota del líder técnico (5 dic, posterior a la aprobación del PO).** El texto aprobado no decía cómo `EndSession` conoce los totales de la tanda abierta, y sin eso la línea `quit` saldría con los contadores en 0. Se agregó un tercer método, `UpdateDrill(played, …ocho contadores)`, a imagen de `UpdateMatchScore`. `ShotDrillMode` lo llama después de cada pelota contada, y `EndSession` escribe la línea `quit` con esos valores. Esto cumple Q4 (i) tal como la aprobó el PO, y no cambia los campos de la línea ni sus criterios.

## 4. Criterios de aceptación

**EditMode:**
- **(a) Filas del resumen.** Con `ShotDrillRun` y registros sintéticos de cada categoría, para «Drive» y «Volea»:
  - las filas, en orden, tienen los ids y las etiquetas literales de §3.2, y sus números son los `Count`;
  - «Válido» vale `ValidEarly + ValidLate`, y la división dice «Adelantado n · Atrasado m»;
  - «Después del bote» aparece solo en «Volea»; «Otros», solo con `Other` mayor que 0;
  - las filas visibles suman `Played`.

  *Test:* `ShotDrillSummaryTests`.
- **(b) Línea `drill-run`.** Con escritor y reloj falsos (como `UserMetricsPointEndTests`):
  - `BeginDrill` seguido de `EndDrill` escribe una línea de tipo `drill-run` con todos los campos de §3.3 y la duración del reloj falso;
  - un segundo `EndDrill` no escribe nada, y `EndDrill` sin `BeginDrill` tampoco;
  - `EndSession` con una tanda abierta escribe `reason="quit"` y, sin tanda, no escribe ninguna línea `drill-run`;
  - las líneas de los demás tipos no cambian (guarda: `UserMetricsTests` en verde sin editar).

  *Test:* `UserMetricsDrillRunTests`.

**PlayMode** (sobre `ZFirstRunFixture` y la trampa de §4 del PR 2: `practice.Tick` a mano, sin ceder cuadros a mitad de una cuenta):
- **(c) Contador.**
  - Para cada tanda, `drill-bar-count` dice «Pelota 1 de N» al empezar y «Pelota k+1 de N» tras k pelotas resueltas;
  - en Cerrando, «Pelota N de N»;
  - con la tanda cortada por lanzamiento ajeno queda oculto y la barra dice «Tanda cortada»;
  - `drill-bar-name` sigue siendo el nombre.

  *Test:* `Counter_FollowsTheBall`, `Counter_HiddenWhenCut`.
- **(d) Resumen.**
  - Jugando una tanda entera con órdenes sintéticas que den al menos `Perfect`, `ValidEarly`, `ValidLate`, `Failed` (`Air` y otro) y una pelota sin orden, cada fila de `drill-end-summary` muestra el `Count` de `Mode.Current` y las filas suman N;
  - en «Volea», un golpe después del bote suma en «Después del bote» y no en «Perfecto» ni en «Válido»;
  - «Repetir» empieza de cero y la siguiente tarjeta muestra solo los totales nuevos.

  *Test:* `Summary_ShowsTheRunTotals` (dos casos), `Summary_ResetsOnRepetir`.
- **(e) Métrica en el flujo real.** Con el `UserMetrics` de la app:
  - una tanda terminada escribe una línea `drill-run` con `reason="finished"`, `played=N` y los contadores iguales a los de la tarjeta;
  - «Salir» a mitad escribe `reason="stopped"` con las pelotas jugadas;
  - un partido a mitad escribe `reason="rally"`;
  - un lanzamiento ajeno escribe `reason="foreign-launch"`;
  - en cada caso, exactamente una línea por tanda.
  - Sin abrir una tanda, la práctica DEV no escribe ninguna línea `drill-run`.

  *Test:* `Metric_OneLinePerRun` (casos por motivo), `Metric_NothingWithoutADrill`.
- **(f) Inerte y sin basura.** 2000 `Refresh()` sin asignar memoria en tanda, con el contador visible, y en Terminada, con el resumen. *Test:* `Refresh_AllocatesNothing_WithCounterAndSummary`. Son guardas existentes: `ZShotDrillMenuTests.Refresh_AllocatesNothing_OnDrillScreens` y `ZShotDrillModeTests`.
- **(g) Layout y lectura.** Sobre `ZDeviceFixture`, en los cuatro teléfonos, dev y prod:
  - `AssertFits` de `drill-end-layer` con el resumen de «Drive» y de «Volea», con y sin «Otros»;
  - `boot-header` en tanda, con el contador en su texto más largo («Pelota 12 de 12»), sin cortar el nombre ni achicar «Salir» por debajo de 44;
  - contraste según la regla de `ZUiLookTests.cs:213-225`.

  *Test:* `ZShotDrillSummaryLayoutTests`. Son guardas existentes: `ZShotDrillMenuLayoutTests` entero, `ZDeviceLayoutTests.cs:79-96` y `ZUiLookTests.cs:148-171`.
- **(h) Nada más cambia.** El diff toca solo los archivos de §2, y los hashes de AGENTS §5 no cambian. Los tests existentes siguen en verde sin editar, salvo lo que se decida en Q1. Las puertas son las de §6.

### Cómo se demuestra el RED

1. **Primer commit:**
   - los tests nuevos;
   - un esqueleto que compila: `ShotDrillSummary.Rows` devuelve una lista vacía; `BeginDrill` y `EndDrill` no hacen nada; `drill-bar-count` y `drill-end-summary` no existen;
   - si se aprueba Q1, la aserción cambiada.
2. `./scripts/test.sh editmode ShotDrillSummary` y `./scripts/test.sh editmode UserMetricsDrillRun` tienen que fallar **por aserción**, con más de cero tests y 0 errores CS.
3. `./scripts/test.sh playmode ShotDrillSummary` también tiene que fallar por aserción, por ejemplo con «missing element drill-bar-count». Una `NullReferenceException` no vale como RED.
4. **(f)** y **(h)**, en su parte de guardas, pasan desde el inicio y se declaran **guarda**.
5. Solo entonces se implementa.

## 5. Qué se prueba sin iPhone y qué lo necesita

**Sin iPhone:** de (a) a (h), con las puertas de §6 en el Mac del PO.

**Con iPhone**, en ventana coordinada (AGENTS §8; el perfil `f343a7d7` vence el **11 dic** a las 12:58 de Chile). Es observación de producto, no puerta. Checklist para Rafael, de unos 4 minutos:
1. Juega una «Drive»: ¿el contador se lee sin buscarlo y no tapa nada?
2. Al terminar: ¿se entiende el resumen de un vistazo? ¿sobra o falta alguna fila?
3. Juega una «Volea» y deja que una bote: ¿se entiende «Después del bote»?
4. «Repetir»: ¿dan ganas de mejorar los números?

## 6. Puertas

| Puerta | Qué tiene que dar |
|---|---|
| `./scripts/test.sh editmode` | todo en verde |
| `./scripts/test.sh playmode` | todo en verde en el Mac del PO, existentes incluidos |
| `./scripts/check-release.sh` | OK, dev y prod |
| `./scripts/autoqa.sh mvp` | PASS 18/0/0/0 + canario, nivel 1 (regla fija del modo) |
| `./scripts/autoqa.sh mvp --suite volley` | PASS, nivel 1 (la spec §10 lo pide para el PR 3, por VL1) |

- Cada puerta oficial corre una vez sobre el head final y se respeta el lock compartido de Unity.
- Si falla un test existente, se registra y se para (AGENTS §2).
- La evidencia RED va en `docs/validation/evidence/2026-12-05-entrena-tu-golpe-pr3/red/`: solo un `README.md` y los XML. **Nunca `.log`.** Antes de abrir la PR se comprueba que `git log --name-only origin/main..HEAD -- '*.log'` no devuelve nada.

## 7. Reglas de AGENTS.md que aplican

- **§2:**
  - implementa Claude con Sonnet y `/frontend-design`, y revisa un subagente Claude Opus distinto, como decidió el PO el 4 dic. La revisión **no es independiente** y se declara;
  - una rama y una PR, con commits pequeños;
  - ante un defecto, se registra y se para;
  - la fusión, con el head exacto, merge commit y `--match-head-commit`.
- **§3:** RED por aserción; un solo Unity; código en inglés, documentación en español; no versionar logs ni `scripts/device.env`.
- **§4 y §5:** fuera de las zonas protegidas; hashes sin cambio, declarados en el informe.
- **§8:** sin ventana coordinada no hay build ni instalación.

## 8. Preguntas para el PO

**Q1 (bloquea). La tarjeta de fin y su test.** `ZShotDrillMenuTests.cs:562-564` (`AssertEnd`) exige que todas las etiquetas de `drill-end-card` sean exactamente las tres del PR 2, y el resumen agrega etiquetas dentro de la tarjeta.
- **(i)** Excepción acotada: `:562-564` pasa a comparar solo las tres primeras etiquetas en orden (`labels.Take(3)`). Las aserciones por nombre (`:565-570`) no cambian, y el resumen se prueba en (d).
- **(ii)** Poner el resumen fuera de `drill-end-card`, como hermano dentro de `drill-end-layer`, para que el test pase sin tocarlo.
- *Recomendación:* **(i)**. Cambia solo lo que el alcance invierte (la tarjeta del PR 2 era «sin totales» a la espera de este PR). La (ii) esquiva el oráculo y separa visualmente el resumen de su tarjeta.

**Q2. Texto del contador.**
- (i) «Pelota 3 de 12».
- (ii) «3 de 12».
- (iii) «3/12».
- *Recomendación:* **(i)**. Se entiende sin contexto y entra en el ancho del SE; lo confirma el test de layout (g).

**Q3. Filas del resumen.**
- (i) Las cinco principales siempre, incluso en 0; «Después del bote» solo en «Volea»; «Otros» solo si es mayor que 0.
- (ii) Solo las filas mayores que 0.
- *Recomendación:* **(i)**. Así el resumen es comparable entre tandas y «Repetir», y un 0 en «¡Tarde!» también es información. «Otros» es raro: si aparece seguido, es un defecto (P4).

**Q4. Métrica `drill-run`.**
- (i) Como en §3.3: una línea por tanda, también las cortadas (incluso con 0 pelotas jugadas), con duración real y `quit` al cerrar la app.
- (ii) Solo las tandas terminadas.
- *Recomendación:* **(i)**. Sin las cortadas no se ve dónde se abandona, y la spec (P5) ya dice que la tanda cortada se registra «con las pelotas jugadas».

## 9. Aprobación

**Aprobada por el PO el 5 dic 2026**, en esta sesión y respondiendo a las preguntas de §8:
- **Q1 (i):** «Autorizo :562-564». Es la única excepción a «tests existentes sin editar»: `ZShotDrillMenuTests.cs:562-564` compara solo las tres primeras etiquetas de `drill-end-card`, en orden, y las aserciones por nombre (`:565-570`) no cambian.
- **Q2 (i):** «Pelota k de N».
- **Q3 (i):** las cinco filas principales siempre, también en 0; «Después del bote» solo en «Volea»; «Otros» solo si es mayor que 0.
- **Q4 (i):** una línea `drill-run` por tanda, también las cortadas, con duración real y `quit` al cerrar la app.

Esta aprobación no acepta la etapa. La fusión sigue AGENTS §2 y la instalación, §8.
