# «Racha de puntos» en Tus récords

1 dic 2026, tanda 2, carril Codex, funcionalidad 2. Base `main` `1f321da` (merge de #132). Rama `feat/racha-puntos`. Esta fase es **solo la spec**: no hay código, tests ni corridas de Unity. Implementará Codex (`gpt-6.2-sol` high) después de que SC-Lead apruebe la spec. Roles, fusión e instalación según AGENTS §2, §7 y §8. Esta spec no cambia reglas, umbrales ni criterios.

**Decisiones ya tomadas por SC-Lead (no se reabren):**
- El texto de la fila es «Racha de puntos».
- No hay récord por nivel.
- El mejor histórico se guarda en una **clave nueva** de `PersonalRecords`.
- El autopiloto y la Demo no cuentan, igual que los demás récords.
- Entra en «¡Nuevo récord!» de la tarjeta solo si `PersonalRecords.Apply` ya devuelve la lista (la devuelve: `List<string>`, `PersonalRecords.cs:42`), **sin cambiar el layout de la tarjeta**.

Todas las citas son `archivo:línea` sobre `1f321da`. Rutas cortas:
- `PersonalRecords.cs` = `Assets/SquashClash/Runtime/Menu/PersonalRecords.cs`
- `FirstRunFlow.cs` = `Assets/SquashClash/Runtime/Menu/FirstRunFlow.cs`
- `RallyHud.cs` = `Assets/SquashClash/Runtime/Rally/RallyHud.cs`
- `RallyDirector.cs` = `Assets/SquashClash/Runtime/Rally/RallyDirector.cs`
- `MatchScore.cs` = `Assets/SquashClash/Core/Rally/MatchScore.cs`
- `ZRecordsTests.cs` = `Assets/SquashClash/Tests/PlayMode/ZRecordsTests.cs`

Unidades: **u** son unidades del panel de UI Toolkit (lo que el USS llama `px`); **px** son píxeles de pantalla.

## 1. Contexto y problema

Tus récords guarda los mejores valores de los partidos propios del jugador, pero ninguno premia **sostener la T punto tras punto**. La racha que ya existe es de partidos ganados, no de puntos. Con `point-end` (#131) los puntos ya se cierran de a uno, y la pantalla Récords ya existe. Una «Racha de puntos» se agrega sin tocar el juego: es un conteo en la vista y una clave más en `PlayerPrefs`.

### 1.1 `PersonalRecords` y las claves que ya existen

- `PersonalRecords` es solo vista y persistencia: «it reads the finished match, never feeds anything back into the game, and only PlayerPrefs (sc.records.*) remembers it» (`PersonalRecords.cs:7-8`).
- Claves (`PersonalRecords.cs:20-22`):

  | Constante | Clave | Qué guarda |
  |---|---|---|
  | `LongestRallyKey` | `sc.records.longestRally` | rally más largo, en golpes |
  | `BestStreakKey` | `sc.records.bestStreak` | mejor racha de **victorias de partido** |
  | `StreakKey` | `sc.records.streak` | racha actual de victorias |
  | `BestMarginKey` | `sc.records.bestMargin` | mayor diferencia en una victoria |
  | `FastestWinKey` | `sc.records.fastestWin` | victoria más rápida, en segundos (float) |
  | `WinsKeyPrefix`+`easy`/`medium`/`hard` | `sc.records.wins.*` | victorias por nivel (contador) |

- `AllKeys()` (`:25-30`) arma la lista de esas claves; `Clear()` (`:40`) borra cada una de `AllKeys()` y guarda.
- `Enabled` (`:23-24`) es el interruptor DEV: si está apagado, `Apply` no escribe nada (`:45`).

**La racha de victorias que ya existe (no se toca).**
- En `Apply`, solo si `HumanWon`: `streak=Streak+1`; si supera `BestStreak` la guarda, y la anuncia **solo desde 2**: «A first win is a streak of one: not worth a celebration» (`:50-59`, `:57-58`). Una derrota pone `StreakKey` en 0 (`:66`).
- En la tarjeta: «Mejor racha: N victorias» (`:58`, `StreakText`, `:41`).
- En Tus récords: fila `records-streak`, «Racha de victorias», con el valor «Mejor N · Actual M» o «—» (`FirstRunFlow.cs:152`, `:167`).

**La funcionalidad nueva es otra cosa:** la racha más larga de **puntos seguidos que gana el humano dentro de un partido**, y el mejor histórico de esa cifra. Va en una clave nueva. Las claves y los valores de arriba no cambian.

### 1.2 `MatchSummary` y `PersonalRecords.Apply`

- `MatchSummary` (`PersonalRecords.cs:9-17`) es un `readonly struct` con `HumanWon, Level, Human, Rival, LongestRally, Seconds` y, desde el 25 nov, `Perfects, BoastWinners, Volleys`. Los tres últimos se agregaron como **parámetros opcionales con valor 0** (`:14`), y `Apply` no los lee (`:12`). Ese es el precedente para el campo nuevo.
- `Apply(MatchSummary)` (`:42-69`) escribe el partido terminado y devuelve una línea por récord batido, en este orden fijo:
  1. «Rally más largo: N golpes», en victoria o derrota (`:46-49`);
  2. «Mejor racha: N victorias», solo en victoria y desde 2 (`:50-59`);
  3. «Mayor diferencia: N puntos», solo en victoria (`:61-62`);
  4. «Victoria más rápida: m:ss», solo en victoria (`:63-64`).

  Un empate con el récord no es récord (operador `>`).
- `CardLine(broken)` (`:70`) une la lista: `"¡Nuevo récord! "+string.Join(" · ",broken)`, o `""` si está vacía.

### 1.3 Dónde se arma y cuándo se aplica: `RallyHud`

- **Conteo del partido.** `TrackMatch` (`RallyHud.cs:481-487`) corre en cada `Refresh` (`:543`):
  - reinicia `MatchSeconds`, `LongestRally`, `countedPoints` y `autopilotSeen` cuando no hay partido activo o cuando `rally.PointsPlayed<countedPoints` (revancha: `Rematch` llama `ResetScore`, `RallyDirector.cs:239`, `:238`) (`:484`);
  - marca `autopilotSeen` en cuanto `rally.Autopilot` es verdadero en cualquier momento del partido (`:485`);
  - con cada punto nuevo (`rally.PointsPlayed!=countedPoints`) lee `rally.LastPoint` y actualiza `LongestRally` (`:486`).
- **Construcción y puerta.** Al aparecer la tarjeta de resultado:
  - `var summary=new MatchSummary(over==1,rally.Level,rally.Match.Human,rally.Match.Rival,LongestRally,MatchSeconds,Strokes.Perfects,Strokes.BoastWinners,Strokes.Volleys);` (`:564`)
  - `var broken=MenuMatch&&!autopilotSeen&&!rally.Autopilot?PersonalRecords.Apply(summary):null;` (`:565`)
  - `CardLine(broken)` va a la etiqueta `match-result-record` (`:567`), creada con la clase `sc-result-record` (`:135`).
- **Qué no escribe récords** (lo cubren tests existentes, §1.6):
  - **Autopiloto y Demo:** el botón «Demo» es `ToggleDemo` y solo invierte `rally.Autopilot` (`:122`, `:408`). Basta con que haya estado encendido un instante: `autopilotSeen` cierra la puerta.
  - **Partido fuera del menú** (botón DEV «Partido», práctica): `MenuMatch` es falso; solo lo pone el menú al empezar con Jugar, y se apaga al dejar de haber partido (`:33-35`, `:484`).
  - **Partido abandonado:** `Apply` solo corre al aparecer la tarjeta de fin de partido; salir al menú a mitad de partido no la muestra.
- **Patrón de acumulador puro: `StrokeOfTheMatch`** (`Assets/SquashClash/Core/Rally/StrokeOfTheMatch.cs`).
  - Clase de Core sin Unity, con `Reset()` y `OnPointEnded(bool humanWon)`.
  - `RallyHud` la alimenta desde `PointEnded` (`:90`, `:340`) y la reinicia cuando cambia la referencia de `rally.Match` (`SyncStrokes`, `:332`).
  - Sus reglas se prueban en EditMode (`Assets/SquashClash/Tests/EditMode/Rally/StrokeOfTheMatchTests.cs`).

### 1.4 Puntos sin ganador

`EndPoint` (`RallyDirector.cs:595-611`):
- suma `HumanPoints`/`RivalPoints` solo si hay ganador (`:599`);
- llama a `Match.PointWon` solo si `rules.Winner.HasValue` (`:601`). El comentario dice: «A point with no winner is replayed from the same box» (`:600`);
- `PointsPlayed` sí sube (`:600`), y `PointResult.Winner` queda en `null` (`:604`).

Los puntos sin ganador son `PointEndCause.None` (tope de golpes) y `LaunchFault`, que no ocurre en partido (spec `2026-12-01-point-end-metric.md` §1.2). **En esos puntos el marcador del partido no se mueve** (`MatchScore.PointWon` no se llama, `MatchScore.cs:30-40`).

### 1.5 Tus récords y «Borrar récords»

- `BuildRecords` (`FirstRunFlow.cs:144-157`) arma cinco filas con `Stat(body,name,caption)` (`:158-162`). Cada `Stat` agrega:
  - una etiqueta de título con la clase `sc-credits-section`;
  - una etiqueta de valor `name+"-value"` con la clase `sc-records-value`, que empieza en «—».
- `ShowRecords` (`:163-172`) llena los valores al abrir la pantalla.
- «Borrar récords» (DEV): `RecordsDevSection.cs:18`, `new Button(()=>DevControlLog.Run(app,"records-clear",PersonalRecords.Clear))`. Cualquier clave que esté en `AllKeys()` queda cubierta sin tocar el panel DEV.
- El fixture de PlayMode también borra `AllKeys()` al arrancar y al cerrar (`ZFirstRunFixture.cs:78`).

### 1.6 Tests existentes que no se pueden editar y que acotan el diseño

| Test | Qué exige | Consecuencia para el diseño |
|---|---|---|
| `SeveralRecords_ShareOneLine_InOrder` (`ZRecordsTests.cs:65-71`) | El texto exacto de `CardLine` con el constructor actual (sin racha de puntos). | El campo nuevo es opcional y vale 0 por defecto. Un 0 no escribe clave ni agrega línea. La línea nueva va **al final** de la lista. |
| `SwitchedOff_WritesNothing_AndReportsNothing` (`:72-77`) | Con `Enabled` apagado, ninguna clave de `AllKeys()` existe. | La escritura nueva va después del `if(!Enabled)return broken;` (`PersonalRecords.cs:45`). |
| `Clear_RemovesEveryKey_UnderTheRecordsPrefix` (`:78-84`) | Toda clave de `AllKeys()` empieza con `sc.records.`. | La clave nueva es `sc.records.bestPointStreak`. |
| `MenuMatch_ShowsOneLineWhenARecordFalls_AndWritesIt` (`:101-110`) | La línea empieza con «¡Nuevo récord! Rally más largo: » y queda dentro de la tarjeta. | La línea nueva va al final (§3.4). Riesgo R1 (§3.8). |
| `NoRecordBroken_HidesTheLine` (`:111-116`) | Con el humano pasivo, semilla 9, `LongestRally`=500 y `Streak`=0, la línea de récord queda **oculta**. | Si el humano pasivo gana puntos en ese partido, la racha nueva no puede anunciarse con ese valor. Riesgo R1 y P2. |
| `Autopilot_NeverWritesRecords` (`:117-123`) | Un partido en autopiloto no deja ninguna clave de `AllKeys()`. | La clave nueva solo se escribe en `Apply`, detrás de la misma puerta. |
| `AMatchStartedOutsideTheMenu_NeverWritesRecords` (`:124-129`) | Ídem, con un partido fuera del menú. | Ídem. |
| `AnAbandonedMatch_NeverWritesRecords` (`:130-138`) | `AnyKey()==false` al salir al menú a mitad de partido. `AnyKey()` recorre `AllKeys()`. | Como la clave nueva entra en `AllKeys()` (hace falta para (c)), **no se escribe ninguna clave a mitad de partido**: ni por punto ni al abandonar. El conteo vive en memoria y solo `Apply` escribe. |
| `Menu_HasARecordsScreen_ThatListsTheBests_AndVolverComesBack` (`:145-167`) | Las cinco filas actuales, por nombre y con sus textos, y botones de 44 u o más. | Se agrega una sexta fila con otro `name`. Las cinco existentes no cambian. |
| `DevPanel_RecordsSwitch_FlipsIt_AndBorrarClearsTheKeys` (`:168-178`) | `Apply(new MatchSummary(true,Hard,7,2,12,200))` deja alguna clave, y «Borrar récords» las borra todas. | Sin efecto: con racha de puntos 0 no se escribe la clave nueva. |
| `Records_FitInsideTheSafeArea` (`ZDeviceLayoutTests.cs:104-110`) | «Tus récords» cabe en el área segura de los 4 perfiles (con valores «—»). | La sexta fila ocupa alto; en el SE el margen es justo. Riesgo R2 (§3.8). |
| `ZStrokeOfTheMatchLayoutTests` (`:20-31`, `:51-79`) | La tarjeta cabe con líneas de récord de 2 y 3 elementos. | No cubre 4 ni 5 elementos. El criterio nuevo (f) lo cubre (§4). |

### 1.7 ¿Puede el criterio (a) vivir en EditMode?

Sí.
- El ensamblado de EditMode `SquashClash.Core.Tests` referencia `SquashClash.Core`, `SquashClash.Editor` y **`SquashClash.Runtime`** (`Assets/SquashClash/Tests/EditMode/SquashClash.Core.Tests.asmdef`). Así que `PersonalRecords` es referenciable desde EditMode.
- Aun así, la **regla de la racha** (qué corta, qué empata, qué reinicia) va en un ayudante puro de Core, como `StrokeOfTheMatch`. Se prueba en EditMode sin `PlayerPrefs` ni escena.
- Las reglas de `PersonalRecords` (clave, `Apply`, `Clear`) usan `PlayerPrefs`. Se prueban en PlayMode, junto a sus pares (`ZPersonalRecordsRulesTests`, «The rules, pure: no scene needed»). Así ningún test de EditMode toca las preferencias del editor; hoy solo lo hace `StorePrepTests`, y únicamente en un comentario.

## 2. Alcance y fuera de alcance

**Alcance:**
- Contar, en cada partido, la racha más larga de puntos seguidos que gana el humano.
- Guardar el mejor histórico en `PersonalRecords`, en la clave nueva `sc.records.bestPointStreak`.
- Mostrar la fila «Racha de puntos» en Tus récords: «Mejor N» o «—».
- Anunciarla en «¡Nuevo récord!» de la tarjeta, al final de la línea que ya existe y sin cambiar el layout (§3.4, P1 y P2).
- Tests nuevos en EditMode y PlayMode.

**Fuera de alcance / prohibido:**
- Rachas por nivel; rachas del rival.
- Mostrar la racha durante el partido (HUD, banner, marcador, árbitro).
- Que cuenten el autopiloto, la Demo, un partido fuera del menú o un partido abandonado.
- Cambiar las claves existentes (`sc.records.longestRally`, `bestStreak`, `streak`, `bestMargin`, `fastestWin`, `wins.*`), sus valores o sus textos.
- Cambiar el panel DEV. «Borrar récords» ya llama a `PersonalRecords.Clear()`, que recorre `AllKeys()`.
- El ítem 3 de la tanda 2: endurecer #129–#131 (tests de `AimReticleView`, caché de `dev-bar`, comentarios en `RallyHud.cs`/`Hud.uss`/`AudioScape.cs`, test cruzado de ganador). Va después y solo si este ítem se fusiona.
- N2, `RallyParams`, umbrales, presets, `DefaultPreset.json`, SimulationKey, hashes de AGENTS §5, tests existentes, `scripts/*.sh`, `scripts/device.env`, #126, RallyIQ/`entrenador-app`.
- `PlaceholderPlayers.cs`, `RallyDirector.cs` y el carril de Claude (worktree `sc-reaccion-punto`, rama `feat/reaccion-punto`).
- `Hud.uss` y el layout de la tarjeta y de Tus récords.

## 3. Diseño para la fase de implementación

### 3.1 Ayudante puro en Core: `PointStreak`

Archivo nuevo `Assets/SquashClash/Core/Rally/PointStreak.cs`, namespace `SquashClash.Core.Rally`, sin `UnityEngine`. Sigue el patrón de `StrokeOfTheMatch`:

```csharp
// The player's longest run of points won in a row inside one match (spec 2026-12-01 racha-puntos). Pure tally.
public sealed class PointStreak
{
    public int Current {get;private set;}
    public int Best {get;private set;}
    public void Reset(){Current=Best=0;}
    // winner: the point's winner; null is a point with no winner (replayed, the score does not move): it leaves the run as it is (P4).
    public void OnPoint(PlayerId? winner)
    {
        if(!winner.HasValue)return;
        if(winner.Value==PlayerId.Human){Current++;if(Current>Best)Best=Current;}
        else Current=0;
    }
}
```

Reglas:
- Un punto del humano alarga la racha actual.
- Un punto del rival la corta (vuelve a 0).
- Un punto sin ganador la deja igual (P4).
- `Best` solo sube con una racha **mayor**: igualarla no la cambia.
- `Reset()` deja todo en 0.
- No sabe nada de partidos, menú, autopiloto ni `PlayerPrefs`: eso lo decide `RallyHud` (§3.3) y lo escribe `PersonalRecords` (§3.2).

`PlayerId` ya está en Core (`PointRules.cs:8`).

### 3.2 `PersonalRecords` y `MatchSummary`

**Clave nueva**, en una declaración propia para no tocar la línea de las constantes existentes (`:20-21`):

```csharp
public const string BestPointStreakKey="sc.records.bestPointStreak";
public static int BestPointStreak=>PlayerPrefs.GetInt(BestPointStreakKey,0);
```

**`AllKeys()`:** una línea nueva, `keys.Add(BestPointStreakKey);`, después del `foreach` de niveles (`:28`) y antes del `return`. Con eso `Clear()`, «Borrar récords», `AnyKey()` de los tests y `ClearPrefs` del fixture cubren la clave nueva sin más cambios. No se modifica la línea del inicializador (`:27`).

**`MatchSummary`:** un campo nuevo `public readonly int PointStreak;` y un parámetro opcional **al final** del constructor, `int pointStreak=0`, que se asigna en el cuerpo. Las llamadas existentes (`RallyHud.cs:564`, `ZRecordsTests.cs:18-19` y `:176`) compilan igual y pasan 0.

**`Apply`:** un bloque nuevo **después** del `if(match.HumanWon){…}else…` (`:50-66`) y **antes** de `PlayerPrefs.Save()` (`:67`). Así queda dentro de la comprobación de `Enabled` (`:45`) y su línea sale **última**:

```csharp
// Best point streak (spec 2026-12-01): in a win or a loss, like the longest rally. A tie is not a record.
if(match.PointStreak>BestPointStreak)
{
    PlayerPrefs.SetInt(BestPointStreakKey,match.PointStreak);
    if(match.PointStreak>=MinPointStreakToCelebrate)broken.Add("Racha de puntos: "+PointStreakText(match.PointStreak));
}
```

- Con `PointStreak==0`, `0>BestPointStreak` siempre es falso (el valor guardado es 0 o más): **no escribe la clave ni agrega línea**. Por eso `SeveralRecords_ShareOneLine_InOrder` y `DevPanel_RecordsSwitch…` quedan iguales.
- Cuenta **en victoria y en derrota**, como `LongestRally` (P3). Ganar 4 seguidos y perder 4-7 sigue siendo una racha de 4.
- `MinPointStreakToCelebrate` es una constante de vista, no un umbral de juego. Vale **2** según la recomendación de P2, que replica la regla de la racha de victorias (`:57`). Con 1 se guarda el valor, pero no se anuncia.
- El texto de la línea se decide en P1. La recomendación es `PointStreakText(n)` = `n+" seguidos"`, que da «Racha de puntos: 4 seguidos».
- El bloque no lee ni escribe ninguna clave existente.

### 3.3 Cómo se cuenta en el partido sin tocar `RallyDirector.cs`

El ayudante se alimenta **en el mismo bloque de conteo que `LongestRally`**, `TrackMatch` (`RallyHud.cs:481-487`). Allí ya se lee `rally.LastPoint` una vez por punto nuevo, y el partido se reinicia con las mismas condiciones que los demás récords:

- **Declaración:** `public PointStreak PointStreak {get;}=new PointStreak();`, que la vista expone para los tests (b). Se escribe junto a `TrackMatch`, con su comentario, para que el diff se quede en ese bloque.
- **Reinicio:** en la rama de reinicio de `:484`, junto a `LongestRally=0`, agregar `PointStreak.Reset();`. Cubre:
  - salir del partido;
  - partido nuevo;
  - revancha (`PointsPlayed<countedPoints`);
  - abandono.
- **Por punto:** en `:486`, dentro de `if(rally.LastPoint.HasValue)`, agregar `PointStreak.OnPoint(rally.LastPoint.Value.Winner);`.
- **Construcción** (`:564`): pasar `pointStreak:PointStreak.Best` como último argumento del constructor de `MatchSummary`. `TrackMatch` corre antes que el bloque de la tarjeta en el mismo `Refresh` (`:543` frente a `:559-567`): el punto de partido ya está contado, igual que en `LongestRally`, y lo confirma el test existente `PersonalRecords.LongestRally==hud.LongestRally` (`ZRecordsTests.cs:105`).
- **La puerta no cambia** (`:565`). Autopiloto, Demo, partido fuera del menú y abandono siguen sin llamar a `Apply`. El ayudante **cuenta** igual en esos casos, pero lo que cuenta no se escribe; los tests de (b) se apoyan en eso para que su oráculo no sea vacío.

**Por qué `TrackMatch` y no una suscripción a `PointEnded`.** El encargo prefería engancharlo a `PointEnded` y, a la vez, limita los cambios en `RallyHud.cs` al bloque de conteo y construcción.
- Una suscripción nueva toca `Start` (`:90`) y `OnDestroy` (`:329`), que son líneas compartidas con `StrokeOfTheMatch` y que el carril de Claude puede tocar.
- `TrackMatch` sí ve cada punto: `rally.LastPoint` es el mismo `PointResult` que se pasa a `PointEnded` (`RallyDirector.cs:605`, `:610`). Entre dos puntos hay siempre una pausa (`PointOver`), así que no pueden cerrarse dos puntos entre dos `Refresh`. `LongestRally` ya depende de esa misma propiedad.
- Si SC-Lead prefiere `PointEnded`, el diseño cambia solo en dónde se llama `OnPoint`. El ayudante y los criterios no cambian.

### 3.4 La tarjeta, sin cambiar el layout

- No se agrega ninguna etiqueta, clase USS ni regla de estilo. La racha entra como **un elemento más de la lista** de `Apply`, que `CardLine` une con « · » en la etiqueta que ya existe, `match-result-record` (`white-space: normal`, `Hud.uss:270`).
- Va **última**. Así no cambia el prefijo «¡Nuevo récord! Rally más largo: …» que exige `MenuMatch_ShowsOneLineWhenARecordFalls_AndWritesIt`, ni el orden de las otras cuatro.
- El caso más largo posible es nuevo: **cinco elementos**. Por ejemplo, la segunda victoria de un jugador que bate el rally, la racha de victorias (2), la diferencia, la victoria más rápida y la racha de puntos a la vez. Hoy los tests de layout solo cubren 2 y 3 elementos (`ZStrokeOfTheMatchLayoutTests.cs:14`). El criterio (f) mide ese peor caso en los 4 perfiles. Si no cabe, se para y se aplica P5; no se toca el layout.

### 3.5 La fila en Tus récords

- En `BuildRecords` (`FirstRunFlow.cs:152-154`), una fila nueva con el `Stat()` que ya existe, **justo después de `records-streak`**, para que las dos rachas queden juntas:

  ```csharp
  recordPointStreak=Stat(body,"records-point-streak","Racha de puntos");
  ```

  También se declara `recordPointStreak` en `:144`, como campo aparte.
- En `ShowRecords` (`:163-172`), una línea nueva:

  ```csharp
  int pointStreakBest=PersonalRecords.BestPointStreak;
  recordPointStreak.text=pointStreakBest>0?"Mejor "+pointStreakBest:"—";
  ```

- **Textos:**
  - título: «Racha de puntos» (decisión de SC-Lead);
  - valor: «Mejor N», sin «Actual», porque la racha de puntos vive dentro de un partido y no hay una «actual» fuera de él;
  - sin datos: «—».
- Los nombres de los elementos son `records-point-streak` (no se ve) y `records-point-streak-value`. Las cinco filas existentes no cambian de nombre, texto ni valor.

### 3.6 Cuándo se aplica y cuándo no (resumen)

| Situación | ¿Cuenta `PointStreak`? | ¿Escribe `sc.records.bestPointStreak`? | ¿Anuncia en la tarjeta? |
|---|---|---|---|
| Partido de menú (Jugar), completo, sin autopiloto, ganado o perdido | sí | sí, si `Best` supera lo guardado | sí, si además `Best ≥ 2` (P2) |
| Ídem, `Best` igual o menor que lo guardado | sí | no | no |
| Autopiloto desde el inicio, o Demo encendida en algún momento | sí (en memoria) | no | no (hoy no hay línea) |
| Partido fuera del menú (DEV «Partido», práctica) | sí (en memoria) | no | no |
| Partido abandonado (Pausa → Menú, a mitad) | sí, y se descarta al salir | no | no hay tarjeta |
| Revancha | empieza de 0 | según la primera fila, por partido | ídem |
| Interruptor DEV «Récords: no» | sí (en memoria) | no | no |

### 3.7 `AllKeys()` / `Clear()`

Con `keys.Add(BestPointStreakKey)` (§3.2), estos borran la clave nueva sin más código:
- `Clear()` (`PersonalRecords.cs:40`);
- «Borrar récords» (`RecordsDevSection.cs:18`);
- el fixture (`ZFirstRunFixture.cs:78`);
- `AnyKey()` de `ZRecordsFlowTests` (`ZRecordsTests.cs:91`).

La clave empieza con `sc.records.`, como exige `Clear_RemovesEveryKey_UnderTheRecordsPrefix`.

### 3.8 Riesgos declarados (se verifican en la implementación, no aquí)

**R1. El partido de prueba de `ZRecordsFlowTests` (humano pasivo, semilla 9).**
- `MenuMatchToTheEnd` (`ZRecordsTests.cs:93-100`) juega un partido de menú con el humano pasivo. El humano saca primero (`RallyDirector.cs:145`, `:158`), así que puede ganar puntos por errores del rival.
- Ese partido lo **pierde** con certeza: si lo ganara, `NoRecordBroken_HidesTheLine` ya mostraría «Mayor diferencia» y fallaría en `main`. Pero no se sabe cuántos puntos gana ni si gana dos seguidos.
- Si su mejor racha llega al mínimo para anunciar (P2), la línea de récord aparece y fallan tests existentes: `NoRecordBroken_HidesTheLine` seguro, y quizá también la aserción «inside the card» de `MenuMatch_ShowsOneLine…`.
- Esto no se puede medir en esta fase (sin Unity). Por eso la implementación agrega primero el **test de guarda G1** (§4), que mide esa racha desde el propio test, sin código de producción, y corre en el RED. Si G1 falla, se registra y se para **antes de escribir el verde**, y vuelve a SC-Lead.

**R2. Tus récords en el SE (375×667).**
- Estimación desde la captura `docs/validation/evidence/2026-11-20-personal-records/16-records.png` (perfil Pro, 846 u de alto):
  - cada fila mide unas 93 u;
  - entre el último valor y «Volver» quedan unas 192 u libres.
- El SE tiene 765 u de alto (`AppPanelSettings.asset`: referencia 390×844, match 0,5), 81 u menos. Le quedarían **unas 18 u** después de la sexta fila.
- Es un margen justo y estimado, no medido. `Records_FitInsideTheSafeArea` (existente) y el criterio (e) lo miden.
- Si no cabe, se registra y se para. Achicar márgenes o letra es cambiar el layout y vuelve a SC-Lead.

**R3. Conflicto con el carril de Claude en `RallyHud.cs`.** Esta spec limita el diff de `RallyHud.cs` a `TrackMatch` (`:480-487`) y a la línea de construcción (`:564`). Si al fusionar hay conflicto con `feat/reaccion-punto`, se registra y se para; no se resuelve a mano sin revisión.

## 4. Criterios de aceptación

Cada criterio tiene su archivo de test nuevo y un oráculo. No se edita ningún test existente: deben seguir en verde tal como están.

- **(a) La racha se cuenta bien: cortes, empates de racha y partido abandonado.**
  - *EditMode*, `Assets/SquashClash/Tests/EditMode/Rally/PointStreakTests.cs` (clase `PointStreakTests`), con `H` = punto del humano, `R` = punto del rival y `·` = punto sin ganador (`null`):

    | Secuencia | `Best` | `Current` | Qué prueba |
    |---|---|---|---|
    | (ninguna) | 0 | 0 | estado inicial |
    | `R R R` | 0 | 0 | sin puntos del humano |
    | `H H H R H H` | 3 | 2 | corte |
    | `H H R H H` | 2 | 2 | igualar la racha no la sube |
    | `H H R H H H` | 3 | 3 | superarla sí |
    | `H H · H` | 3 | 3 | un punto sin ganador no corta (P4) |
    | `H H H H R R R R R R R` | 4 | 0 | partido perdido 4-7: la racha vale igual |
    | `H H H`, `Reset()`, `H` | 1 | 1 | revancha o partido nuevo empieza de 0 |
    | `H H H`, `Reset()` | 0 | 0 | abandono: lo contado se descarta |

    Si SC-Lead elige otra opción en P4, cambia solo la fila `H H · H`: con «corta», `Best`=2 y `Current`=1.
  - *PlayMode*, `Assets/SquashClash/Tests/PlayMode/ZPointStreakRecordsTests.cs`:
    - Clase `ZPointStreakRulesTests`, reglas puras con `PlayerPrefs`, con el mismo `SetUp`/`TearDown` que `ZPersonalRecordsRulesTests`:
      - `Apply(Loss(pointStreak:4))` deja `BestPointStreak`=4, y la lista **termina** con la línea de P1 («Racha de puntos: 4 seguidos»);
      - después, `Apply` con 4 o con 3 no escribe nada nuevo ni agrega esa línea;
      - `Apply` con 1 sobre una clave vacía guarda 1 y **no** agrega línea (P2);
      - `Apply` con 0 sobre una clave vacía deja `HasKey(BestPointStreakKey)==false`.
    - Clase `ZPointStreakFlowTests : ZFirstRunFixture`, partido de menú abandonado:
      - Jugar con el humano pasivo y semilla 9;
      - `Drive` hasta `PointsPlayed>=2`, y luego `flow.OpenMenu()`;
      - resultado: `HasKey(BestPointStreakKey)==false`.
- **(b) El autopiloto y la Demo no cuentan.** En `ZPointStreakFlowTests`, en los tres casos `PlayerPrefs.HasKey(BestPointStreakKey)` es falso. La precondición sobre `hud.PointStreak.Best` hace que el oráculo no sea vacío: el conteo vio la racha, pero no se escribió.
  - **(b1)** Partido de menú en autopiloto desde el inicio, como `Autopilot_NeverWritesRecords`. Precondición: `hud.PointStreak.Best ≥ 1`.
  - **(b2)** Partido de menú con el humano pasivo y la Demo encendida a mitad:
    - `hud.ToggleDemo()` después del primer punto;
    - la Demo sigue encendida hasta que gana un punto del humano; se apaga con el partido abierto, antes de `MatchOver`;
    - `Drive` hasta `MatchOver` y mostrar la tarjeta.

    Precondición: `hud.PointStreak.Best ≥ 1`. Además, `match-result-record` no muestra «Racha de puntos».
  - **(b3)** Partido fuera del menú (`rally.StartMatch()`), como `AMatchStartedOutsideTheMenu_NeverWritesRecords`.
- **(c) «Borrar récords» (DEV) también la borra.** En `ZPointStreakFlowTests`:
  - `PersonalRecords.AllKeys()` contiene `"sc.records.bestPointStreak"`;
  - `Apply(new MatchSummary(true,AiLevel.Hard,7,2,12,200,pointStreak:5))` deja `HasKey(BestPointStreakKey)` en verdadero;
  - `Click("records-clear")` lo deja en falso;
  - al abrir Tus récords, `records-point-streak-value` muestra «—».
- **(d) Las claves y los valores de los récords existentes no cambian.**
  - En `ZPointStreakRulesTests`:
    - **Literales:** `LongestRallyKey=="sc.records.longestRally"`, `BestStreakKey=="sc.records.bestStreak"`, `StreakKey=="sc.records.streak"`, `BestMarginKey=="sc.records.bestMargin"`, `FastestWinKey=="sc.records.fastestWin"`, `WinsKeyPrefix=="sc.records.wins."`.
    - **Mismos valores:** se juega la secuencia fija `Win(rival:3,rally:4,300)`, `Loss(rally:9)`, `Win(rival:1,rally:6,250)`, `Win(rival:5,rally:2,400)`, `Loss(rally:3)` dos veces, con `Clear()` entre una y otra:
      - una vez con `pointStreak` 0;
      - otra con `pointStreak` 3, 5, 2, 6, 1.

      Después de cada `Apply`, cada clave de `AllKeys()` salvo la nueva tiene el mismo `HasKey` y el mismo valor `GetInt`/`GetFloat` en las dos corridas. Además, cada lista devuelta, **quitando las líneas que empiezan con «Racha de puntos»**, es igual elemento a elemento.
  - Guardas que pasan desde el inicio (se declaran como guardas, no como RED):
    - los tests existentes de `ZRecordsTests.cs`, `ZDeviceLayoutTests.cs` y `ZStrokeOfTheMatchLayoutTests.cs` siguen en verde **sin editarse**;
    - `git diff 1f321da -- Assets/SquashClash/Tests` solo agrega archivos; no modifica ninguno existente.
- **(e) La fila sale en Tus récords dentro del área segura de los 4 perfiles.**
  - Archivo nuevo `Assets/SquashClash/Tests/PlayMode/ZPointStreakLayoutTests.cs` (`: ZDeviceFixture`, `[ValueSource(nameof(Phones))]`: SE-375x667, Mini-375x812, Pro-402x874 y ProMax-430x932).
  - Se llenan los seis récords con los valores de la captura del 20 nov (`ZFirstRunCapture.cs:130-131`) y `bestPointStreak`=12, y se abre «Récords». Resultado:
    - `records-point-streak-value` se muestra con «Mejor 12»;
    - la etiqueta anterior a ella en `records-body` dice «Racha de puntos» y va justo después de `records-streak-value`;
    - `AssertFits("records-layer", …)` pasa en los 4 perfiles.
  - Lo mismo con los seis en «—» (pantalla vacía).
  - En `ZPointStreakFlowTests`, el valor dice «—» antes de cualquier partido y «Mejor 4» con la clave en 4.
- **(f) La tarjeta puede anunciar el récord sin cambiar su layout.** En `ZPointStreakLayoutTests`, con el mismo arranque que `ZStrokeOfTheMatchLayoutTests` (partido de demo, semilla 9, `MatchOver`, etiqueta forzada visible con textos fijos), en los 4 perfiles:
  - **Línea de récord sola**, con estos textos:
    - el peor caso de cinco elementos, «¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 2 victorias · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12 · Racha de puntos: 12 seguidos»;
    - un caso de derrota, «¡Nuevo récord! Rally más largo: 23 golpes · Racha de puntos: 4 seguidos».

    Resultado: `AssertFits("match-result", …)` pasa.
  - **Con la línea más larga de «Golpe del partido»** (`ZStrokeOfTheMatchLayoutTests.cs:14`): esa línea queda dentro de la tarjeta y en dos líneas como máximo, y `AssertFits` pasa.
  - Y el oráculo de que el layout no cambió: `git diff 1f321da` no toca `Hud.uss` ni la construcción de la tarjeta (`RallyHud.cs:125-140`).
- **Guarda G1 (para R1, no es un criterio de producto).**
  - En `ZPointStreakFlowTests`, el test juega el mismo partido que `MenuMatchToTheEnd`: humano pasivo, semilla 9, `tutorialSeen`=1 y Jugar.
  - Calcula la mejor racha del humano **en el propio test**, suscrito a `rally.PointEnded`, con su propio contador. No usa `PointStreak` ni ningún código nuevo.
  - Afirma que esa racha es menor que el mínimo para anunciar (2, según P2).
  - Pasa o falla igual antes y después de implementar, así que su resultado se conoce en el RED.

## 5. ¿Aplica AutoQA?

**No.** AGENTS §3 lo pide si el cambio toca timing, gesto o contrato de contacto; también son zona de Codex en §4, junto con el reloj (ClockMap/SimClock). Esta spec no toca ninguno de ellos:
- `PointStreak` es un contador nuevo de Core que nadie de la simulación lee;
- `PersonalRecords` y `FirstRunFlow` son vista y `PlayerPrefs`;
- en `RallyHud` solo se agregan tres llamadas en el bloque de conteo de la vista y un argumento en la construcción de `MatchSummary`.

Además, AutoQA (`scripts/autoqa.sh mvp`) corre el modo práctica, sin partido de menú ni tarjeta (spec `2026-12-01-point-end-metric.md` §5), así que no podría ver este cambio. Si durante la implementación hiciera falta tocar `RallyDirector`, el contrato, el gesto o el reloj, **se para y se declara**: ese cambio está fuera de esta spec.

## 6. Qué se prueba sin iPhone y qué con iPhone

**Sin iPhone.** Gates oficiales en el Mac del PO. Un solo Unity a la vez (lock `/Users/rafaallendes/sc-unity.lock`, que toma la fase de implementación, no esta). Una corrida oficial de cada gate, sin reintentar para obtener un Pass. Si un test existente falla, se registra y se para, sin editarlo.

| Gate | Qué cubre |
|---|---|
| `./scripts/test.sh editmode` | (a) en EditMode (`PointStreakTests`). Siguen en verde todo lo existente y los hashes de §5 (regresiones de `RallyParams`, defaults y SimulationKey). |
| `./scripts/test.sh playmode` | (a) en PlayMode (reglas y abandono), (b), (c), (d), (e), (f) y G1. Siguen en verde `ZRecordsTests`, `ZDeviceLayoutTests`, `ZStrokeOfTheMatchLayoutTests` y el resto. |
| `./scripts/check-release.sh` | En la implementación: dev y prod compilan. La fila y la clave existen en los dos perfiles, igual que los demás récords. |
| `./scripts/autoqa.sh mvp` | No aplica (§5). |

**Cómo se corre y se guarda el RED (regla del día, lección de #131).** La implementación sigue este orden:
1. **Commit de tests + stubs mínimos.** Se escriben los tres archivos de test nuevos (§8) y solo lo necesario para que compilen **sin comportamiento**, de modo que el RED sea por aserción y no por error CS:
   - `PointStreak` con `OnPoint`/`Reset` vacíos, y `Best`/`Current` en 0;
   - `BestPointStreakKey` y `BestPointStreak` devolviendo 0;
   - el parámetro `pointStreak` de `MatchSummary` guardado pero sin leer;
   - `RallyHud.PointStreak` expuesto pero sin alimentar;
   - sin fila en `FirstRunFlow` y sin `keys.Add`.
2. **Corrida del RED**, con el lock tomado: `./scripts/test.sh editmode PointStreakTests` y `./scripts/test.sh playmode ZPointStreak`. Rojo esperado, **por aserción**:
   - en EditMode, los casos de (a) con `Best`/`Current` distintos de 0;
   - en PlayMode, los casos de (a) y (c) que leen la clave o `AllKeys`, las precondiciones `Best ≥ 1` de (b1)/(b2), y (e) (`missing element records-point-streak-value` es una aserción de `Find`).

   Pasan desde el inicio: los casos de 0 de (a), (b3), (d), (f) y **G1**.
   - **Si G1 falla, se para aquí** y se informa a SC-Lead (R1).
   - Si hay errores CS o cero tests, el RED no vale.
3. **Se guarda la evidencia del RED** antes de escribir el verde:
   - `Logs/editmode-results.xml`, `Logs/playmode-results.xml` y las líneas `RESULT:` de cada corrida, copiados a `docs/validation/evidence/2026-12-01-racha-puntos/red/` (sin logs completos ni datos del dispositivo);
   - un commit propio, por ejemplo `test: record RED for best point streak`.
4. **Verde**, en commits pequeños: `PointStreak`, `PersonalRecords`, `RallyHud`, `FirstRunFlow`. Después, las corridas dirigidas.
5. **Gates oficiales completos**, una vez cada uno: `editmode`, `playmode` y `check-release`, sobre el head que se propone fusionar.

**Con iPhone.** Esta fase no instala. Después de fusionar, en la build grande de la tarde, dentro de una ventana coordinada según AGENTS §8, como observación y no como gate:
- la fila «Racha de puntos» aparece en Tus récords, debajo de «Racha de victorias», con «—» antes de jugar y «Mejor N» después de un partido de menú en el que se ganó al menos un punto;
- en el SE y en el iPhone 16 Pro, la pantalla entra entera, sin scroll y sin tapar «Volver»;
- «Borrar récords» (DEV) la deja en «—»;
- un partido con «Demo: sí» no la cambia, aunque el autopiloto gane puntos seguidos;
- si el partido bate la racha (2 o más, según P2), la tarjeta la anuncia al final de «¡Nuevo récord! …», en la misma etiqueta y sin cambiar la tarjeta;
- presets y métricas siguen idénticos byte a byte en el cotejo habitual de `scripts/install-ios.sh`.

## 7. Reglas de AGENTS que aplican

- **§2:**
  - un incremento = una rama/worktree y una PR (`feat/racha-puntos`), con commits pequeños;
  - ante un defecto o sorpresa, se registra y se detiene, sin corregir ni reintentar para obtener un Pass;
  - fusión con head local/remoto exacto, árboles limpios, merge commit con segundo padre = head aprobado y `--match-head-commit`, y worktrees retirados sin `--force`;
  - la implementación la hace **Codex**; la revisión de Claude sobre ese código **sí** cuenta como independiente (revisión cruzada);
  - si se agota el límite de créditos de 5 horas de cualquier agente, se detiene todo hasta que se renueve.
- **§3:**
  - no modificar spec, escenarios, umbrales ni criterios para hacer pasar resultados;
  - TDD con `scripts/test.sh`: RED válido por aserción y luego GREEN. **El RED se corre y se guarda antes de implementar** (§6);
  - no declarar éxito con cero tests, XML viejo ni errores CS;
  - el gate oficial de PlayMode es el Mac del PO;
  - AutoQA solo si se toca timing, gesto o contrato: aquí no (§5);
  - un solo Unity a la vez;
  - código, identificadores y commits en inglés, documentación en español;
  - sin abstracciones fuera de la necesidad inmediata;
  - no versionar `scripts/device.env`, logs, cachés ni builds.
- **§4:** no se tocan timing, contrato de contacto ni reloj (Codex), ni física P2, solver, M2-4, `DefaultPreset.json` y SimulationKey.
- **§5:** los hashes no cambian y se declaran sin cambios en el informe:
  - `RallyParams` `249979628e7c`;
  - defaults T3 `207da8f2c636`;
  - P0 efectivo `7a5972dacf1e`;
  - SL5 T3 `d09119d6321b`;
  - V `28e63d17dfbf`;
  - SL5 V `8ec4deffc6c1`;
  - ancla VL1 `24531a50618a`;
  - SimulationKey `166a96e319c7`.
- **§7:** cambiar umbrales o criterios es exclusivo del PO. Esta spec no lo hace: el mínimo para anunciar de P2 es de vista, no un umbral de juego, y lo decide SC-Lead.
- **§8:** sin ventana coordinada no hay build ni instalación. Esta fase no instala.
- **Encargo de hoy:**
  - no tocar N2, `RallyParams`, umbrales, presets, hashes ni tests existentes;
  - el RED se corre y se guarda antes de implementar;
  - no tocar `PlaceholderPlayers.cs`, `RallyDirector.cs` ni el carril de Claude.

## 8. Archivos que se tocarán en la implementación (estimación)

**Producción:**
- `Assets/SquashClash/Core/Rally/PointStreak.cs` (nuevo) y su `.meta`.
- `Assets/SquashClash/Runtime/Menu/PersonalRecords.cs`:
  - en `MatchSummary`, el campo `PointStreak` y el parámetro opcional `pointStreak=0`;
  - `BestPointStreakKey`, `BestPointStreak`, `MinPointStreakToCelebrate` y `PointStreakText`;
  - `keys.Add` en `AllKeys()`;
  - el bloque nuevo en `Apply`.

  No cambian las constantes, el orden ni los textos existentes.
- `Assets/SquashClash/Runtime/Rally/RallyHud.cs`, solo en:
  - `TrackMatch` (`:480-487`): la propiedad, `Reset()` y `OnPoint(...)`;
  - la construcción de `MatchSummary` (`:564`), con el argumento `pointStreak:`.
- `Assets/SquashClash/Runtime/Menu/FirstRunFlow.cs`: el campo `recordPointStreak`, una llamada a `Stat()` en `BuildRecords` y dos líneas en `ShowRecords`.

**Tests nuevos** (con sus `.meta`):
- `Assets/SquashClash/Tests/EditMode/Rally/PointStreakTests.cs`: (a).
- `Assets/SquashClash/Tests/PlayMode/ZPointStreakRecordsTests.cs`:
  - `ZPointStreakRulesTests`: (a) reglas y (d);
  - `ZPointStreakFlowTests`: (a) abandono, (b), (c), (e) textos y G1.
- `Assets/SquashClash/Tests/PlayMode/ZPointStreakLayoutTests.cs`: (e) área segura y (f).

**Evidencia:** `docs/validation/evidence/2026-12-01-racha-puntos/red/` (XML y líneas `RESULT:` del RED) y el informe de la entrega en `docs/reviews/`.

**No se toca:**
- `RallyDirector.cs`, `PlaceholderPlayers.cs`, `RecordsDevSection.cs`, `Hud.uss`, `MatchScore.cs`, `PointRules.cs`, `StrokeOfTheMatch.cs`, `UserMetrics.cs`, `AppBootstrap.cs`;
- `RallyParams`, `DefaultPreset.json` y presets;
- `scripts/*`, `scripts/device.env` y AGENTS;
- ningún test existente: `ZRecordsTests.cs`, `ZDeviceLayoutTests.cs`, `ZStrokeOfTheMatchLayoutTests.cs`, `ZFirstRunFixture.cs`, `ZDeviceFixture.cs`, `ZFirstRunCapture.cs` y el resto.

## 9. Preguntas abiertas para SC-Lead

No se reabre lo ya decidido: el texto «Racha de puntos», sin récord por nivel, la clave nueva, y que autopiloto y Demo no cuentan.

**P1. Texto de la línea en la tarjeta.** Las líneas vecinas son «Rally más largo: 23 golpes», «Mejor racha: 3 victorias» y «Mayor diferencia: 5 puntos» (`PersonalRecords.cs:48`, `:58`, `:62`). La fila de Tus récords ya está decidida («Racha de puntos»); falta el texto de la tarjeta.
- *Opciones:*
  - (i) «Racha de puntos: 4 seguidos»;
  - (ii) «Racha de puntos: 4 puntos», que reusa `PointsText` (`:41`) pero repite «puntos»;
  - (iii) «Racha de puntos: 4».
- *Recomendación:* **(i)**. Dice qué se mide («seguidos») sin repetir la palabra, y es la más corta que se lee sola. En singular no hace falta caso aparte, porque con P2 = 2 nunca se anuncia una racha de 1.

**P2. Mínimo para anunciar en la tarjeta.** La racha de victorias se guarda desde 1 y se anuncia desde 2: «A first win is a streak of one: not worth a celebration» (`PersonalRecords.cs:57`). Además pesa R1: el partido de `NoRecordBroken_HidesTheLine` puede dar al humano pasivo algún punto suelto.
- *Opciones:*
  - (i) guardar desde 1 y anunciar desde 2, como la racha de victorias;
  - (ii) guardar y anunciar desde 1.
- *Recomendación:* **(i)**. Es la regla que el juego ya aplica a su otra racha, y un punto suelto no es una racha. Además baja el riesgo R1: con (ii), cualquier punto que gane el humano pasivo en ese partido rompe un test existente. G1 lo comprueba en el RED en cualquier caso. Es un mínimo de vista, no un umbral de juego.

**P3. ¿Cuenta en un partido perdido?** Una racha de puntos puede darse en una derrota: ganas 4 seguidos y pierdes 4-7. `LongestRally` se aplica en victoria y en derrota (`:46-49`); margen y victoria más rápida solo en victoria (`:50-65`).
- *Opciones:*
  - (i) cuenta siempre, como el rally más largo;
  - (ii) solo en victoria.
- *Recomendación:* **(i)**. Mide algo del juego que ocurre dentro del partido, no del resultado, igual que el rally más largo. Premia sostener la T también al perder, que es justo lo que busca la funcionalidad.

**P4. Puntos sin ganador.** En `None` (tope de golpes) el punto se repite desde el mismo cuadro y el marcador no se mueve (`RallyDirector.cs:600-601`; `MatchScore.PointWon` no se llama). `LaunchFault` no ocurre en partido.
- *Opciones:*
  - (i) no cortan ni alargan la racha;
  - (ii) la cortan;
  - (iii) la alargan.
- *Recomendación:* **(i)**. «Puntos seguidos que ganas» se lee en el marcador, y un punto repetido no aparece en el marcador. Cortarla castigaría al jugador por algo que el juego no le cuenta como punto, y alargarla le daría un punto que no ganó. Si se elige (ii), solo cambia una fila del criterio (a) (§4).

**P5. Si la tarjeta no cabe con cinco elementos (criterio (f)).** Hoy la tarjeta solo está probada con 2 y 3 elementos. Un cuarto elemento ya es posible en `main` (la segunda victoria que bate rally, racha, margen y tiempo), y esta funcionalidad agrega un quinto.
- *Opciones, solo si (f) falla:*
  - (i) la racha de puntos no se anuncia en la tarjeta y queda solo en Tus récords;
  - (ii) cambiar el layout de la tarjeta, que contradice la decisión de SC-Lead;
  - (iii) anunciarla solo cuando no haya otras cuatro líneas.
- *Recomendación:* **(i)**. Respeta «sin cambiar el layout» y es el cambio más chico. Si (f) falla, se registra, se para y SC-Lead elige antes de seguir; no se aplica ninguna opción por adelantado.

## 10. Aprobación

**Aprobada el 1 dic 2026 a las 10:48 (hora de Chile).** SC-Lead, bajo la delegación de Rafael, aprobó los criterios (a)–(f) y la guarda G1 tal como están en `2d1bafb`. Las opciones de §9 quedan resueltas así.

- **P1 (i).** La tarjeta muestra «Racha de puntos: 4 seguidos» con `PointStreakText(n)` igual a `n+" seguidos"`.
- **P2 (i).** Se guarda desde 1 y se anuncia desde 2 (`MinPointStreakToCelebrate = 2`). Un punto suelto no se celebra.
- **P3 (i).** Cuenta en victoria y en derrota, igual que el rally más largo.
- **P4 (i).** Un punto sin ganador se trata como un let. `OnPoint` con `winner == null` deja la racha tal como estaba.
- **P5 (i), condicionada al fallo de (f).** Si (f) falla, se registra el resultado, se detiene el trabajo y se avisa a SC-Lead. En esta entrega se conserva el anuncio y el layout, y cualquier mitigación queda pendiente de una decisión posterior.

Puede empezar la fase RED. Esta aprobación no acepta etapas ni autoriza fusión o instalación (AGENTS §2, §7 y §8).
