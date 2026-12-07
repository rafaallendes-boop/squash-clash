# RED de la repetición PR 6 (cámara lenta automática, spec #166)

- Head probado: `cee40d84dbd44dc5576e8c43a164394f3d301bf7` (árbol limpio; `scripts/device.env` copiado sin leer, ignorado, borrado al terminar). Stubs neutros en `dbfe89b`, tests en `7c02145`, `using` faltante en `cee40d8` (el primer intento de EditMode terminó en CS0246, sin XML: no cuenta como RED; se corrigió el `using` y se corrió).
- Comandos, una vez cada uno, con el lock de Unity (`/Users/rafaallendes/sc-unity.lock`, liberado después): `scripts/test.sh editmode "ReplaySlowWindowTests"` y `scripts/test.sh playmode "ZReplayAutoSlow"`. XML: `editmode-results.xml`, `playmode-results.xml`.
- Cuerpos neutros: `ReplaySlowWindow.Find` devuelve `false`; `EffectiveSpeed` devuelve `Speed`; `autoSlow` se ignora; `AutoSlowActive` es `false`; `SlowFrom`/`SlowTo` son NaN.

## Resultado

EditMode: total 9, **6 fallan** (todos por aserción: «a window is found: Expected True But was False»), 3 pasan.
PlayMode: total 16, **12 fallan** (todos por aserción, ningún error de compilación ni excepción), 4 pasan.

**Fallan por aserción (N, 18):** a1 `Anchor_IsTheLastHumanStrokeBeforeThePointEnd_…`; a2 `Order_IsByIndex_WhenTheTimesAreEqual`; a3 `From_NeverBelowZero`, `To_IsThePointEnd_WhenItComesFirst`, `To_IsTheCap_WhenThePointEndComesLater`, `To_IsDuration_WhenThePointEndIsOnTheLastFrame…`; b1 `Speed_IsHalf_InsideTheWindow_AndNormalOutside`, `EffectiveSpeed_FollowsTheHead`; b2 `RealDuration_IsDurationPlusTheWindow_…` (4,983 s en vez de 5,983 s); b3 `AFrame_ThatCrossesTheEdgeOfTheWindow_IsSplit`; b4 `Button_BeforeTheWindow_…`, `Button_InsideTheWindow_…`, `SecondTouch_GivesNormalSpeed_…`, `ANewReplay_StartsWithTheAutomaticOneActive`; b13b `RealMatch_BestPoint_HasAWindow_AnchoredOnTheHumansLastAppliedStroke`. Tres de ellos (b6, b7, b8) son guardas con precondición N, abajo.

**Fallan por la precondición N de una guarda (b6, b7, b8):** `PlayingWithTheWindowActive_…` (b6), `Contacts_InsideTheWindow_…` (b7), `APausedClock_InsideTheWindow_…` (b8): «precondition: the window is active». Por construcción, no las vuelve RED (spec §6).

**Pasan en el RED (guardas, G):** a4 `NoWindow_Cases`; a5 `Find_AllocatesNothing` y `AllocationCounter_SeesADeliberateAllocation_PositiveControl` (solo significan algo tras el GREEN); b5 `Play_WithoutAutoSlow_KeepsTheFixedSpeed_…` y `PlayBest_WithoutAutoSlow_…_OnARealBestPointWithAWindow`; b9 `Tick_AllocatesNothing_InsideAndOutsideTheWindow`.

**b13a pasa en el RED** (`RealMatch_LongestRally_HasNoWindow_AndLastsItsDuration`): la spec la marca N, pero con los cuerpos neutros «sin ventana y dura Duration» ya se cumple, así que no puede fallar por aserción. Se declara como lo que es en el RED (no aporta RED); en el GREEN sigue pasando.

**Recuento de las N de la spec que son RED:** a1, a2, a3, b1, b2, b3, b4 (4 tests), b13b = 12 tests PlayMode/EditMode N… en total 6 EditMode + 7 PlayMode N con fallo propio = 13 por aserción propia, más 3 guardas con precondición N que fallan en la precondición (b6, b7, b8): 12 PlayMode fallidos = 9 N + 3 guardas. Total fallidos 18.

## No escrito: b10, b11, b12 (P13)

Las tres necesitan la capa del HUD con un «Mejor punto» real que tenga un golpe del humano. El arnés de `ZReplayButtonTests` no lo produce (el humano no golpea; con el piloto la capa no ofrece el botón y `RallyHud.autopilotSeen` queda enganchado). Un partido real con ese punto sí se consigue en el nivel del reproductor (piloto + `ReplayRecorder.IncludeAutopilot`, mismo método que `ZReplayRecorderTests`), y de ahí sale b13b. Por P13 no se agrega ninguna costura al código; se para y se consulta (ver el reporte).

Los textos de la observación de b13a/b13b (`TestContext.Out`) aparecen en el XML solo cuando el test llega a escribirlos (b13a sí; b13b no en el RED).
