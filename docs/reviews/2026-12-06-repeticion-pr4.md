# Repetición del mejor punto, PR 4: `ReplayStage` y `ReplayPlayer` con disparo DEV (6 dic 2026)

Spec `docs/superpowers/specs/2026-12-04-repeticion-mejor-punto.md` §4, §5.4 y §6; respuestas del PO en su §8. Brief de SC-PM del 6 dic. Implementó Claude (Sonnet); **sin revisión independiente todavía**: SC-PM lanzará la revisión cruzada de Codex (§2 de AGENTS).

## Qué hace
- `ReplayStage` (`Runtime/Visual/ReplayStage.cs`): la pelota copia (malla, material y halo compartidos, como `RivalServeRitualView`) y una copia de cada «Figure» hecha con `Instantiate` bajo un padre inactivo, a la que se le quitan `PointReactionPose`, `RacketGreetingPose` y `CharacterView` (con `DestroyImmediate`, antes de activar). Queda solo lo que dibuja: transforms, `MeshFilter`, `MeshRenderer` y el `LineRenderer` de la estela. Nada se crea por instancia: mallas, materiales y texturas son los vivos.
- `ReplayPlayer` (`Runtime/Visual/ReplayPlayer.cs`): reproduce un `ReplayBuffer` (`Play`) o el mejor punto del `ReplayRecorder` (`PlayBest`). Cabezal en tiempo real × velocidad (1× o 0,5×, `SetSpeed` durante la reproducción), `Sample` con lerp/slerp, contactos por `AudioScape.BallContact` (una vez cada uno, a cualquier velocidad). Oculta la pelota y las figuras vivas y las devuelve al terminar o al cortar (`Cut`); avisa con `Ended(bool completada)`. No llama al director, al host ni al controlador y no mueve la cámara. La sombra de la pelota sigue a la copia (`LegibilityAids.StandIn`, encadenando el del ritual).
- `BallView`: **motivos de ocultamiento separados** (`BallHideReason.ServeRitual` y `Replay`). `SetHidden(bool)` sigue siendo el del ritual, así que su comportamiento no cambia; `RivalServeRitualView` ahora lo llama con su motivo explícito (misma conducta).
- `PlaceholderPlayers.SetHidden(bool)`: oculta o muestra los renderers de las dos figuras; la cápsula de referencia sigue sin dibujarse.
- Disparo DEV: sección `ReplayDevSection` en `SquashClash.DevPanel` («Repetición del mejor punto (DEV)»: `replay-dev-play` 1×, `replay-dev-slow` 0,5×, `replay-dev-cut`), con `DevControlLog` como las demás.

## Cómo se garantiza que el disparo no existe en prod
1. Vive en el ensamblado `SquashClash.DevPanel`, cuyo asmdef tiene `defineConstraints: SQUASH_DEV || UNITY_EDITOR`.
2. `check-release` falla si el export de prod trae un módulo que no sea Core y Runtime. Dio OK (build 1467): módulos prod = Core, Runtime; dev = Core, DevPanel, Runtime.
3. Búsqueda directa en los exports: `ReplayDevSection` aparece en 7 archivos de IL2CPP del export dev y en 0 del de prod (`gates/dev-trigger-absent-in-prod.txt`).
4. Nada de Core ni Runtime llama a `Play` o `PlayBest`: solo la sección DEV. `ReplayPlayer` sí viaja en prod, inerte (no tiene `Update` útil si no está reproduciendo); el botón que lo llamará es de la PR 5.
5. `ZReplayDevTriggerTests` fija esas tres cosas (dónde vive, qué la deja fuera de prod, que ningún tipo de los ensamblados de producto es un disparo).

## Criterios (PlayMode, 18 tests nuevos)
| # | Criterio | Test |
|---|---|---|
| 1 | cuadro k del muñeco = cuadro k grabado | `Stage_Frame_K_IsTheRecorded_Frame_K` (punto armado a mano, cada campo función de k) y `PlayBest_ShowsTheFramesTheRecorderKept` (el mejor punto de un partido real, cuadro a cuadro contra `Sample`) |
| 2 | vistas vivas ocultas y restauradas, ritual incluido | `LiveViews_AreHiddenWhilePlaying_…`, `LiveViews_AreRestoredWhenCut`, `TheServeRitual_AndTheReplay_DoNotUndoEachOther` (con el `Refresh` real del ritual), `BallView_HidingReasons_AreIndependent`, `Players_SetHidden_…` |
| 3 | no cambia `Phase`, `Match`, `LaunchId`, `host.Current` ni métricas | `Playing_ChangesNeitherThePhase_…` (también cámara principal, marcador y búfer del grabador) |
| 4 | 0,5× dura el doble | `HalfSpeed_LastsTwiceAsLong`, `SetSpeed_…` |
| 5 | sin colliders ni componentes de juego | `Stage_HasNoColliders_NorGameComponents` |
| 6 | sin mallas ni materiales sueltos | `Stage_LeavesNoLooseMeshesNorMaterials` (3 rondas, por fin y por corte: mallas, materiales y transforms iguales antes, durante y después) |
| 7 | el disparo DEV no existe en prod | `ZReplayDevTriggerTests` (2) y la evidencia de check-release de arriba |

Guardas propias, de §6 de la spec: `APausedClock_HoldsTheHead` (la app en segundo plano pausa el reloj: la repetición espera), `AHitch_DoesNotSkipTheReplay` (un cuadro largo avanza a lo sumo `MaxFrameSeconds`) y `Play_IsRefused_WhileAPointIsBeingRecorded_AndANewPointCutsIt` (la repetición cede si empieza un punto, para que el grabador nunca grabe su ocultamiento).

## Puertas y evidencia (sobre `9524fa8`, antes de la ronda 1 de la revisión)
EditMode 1249/1249; PlayMode 1256/1256 (1238 + 18); check-release OK (build 1467); AutoQA no corrido (no toca timing, gesto ni contrato). RED 17/17 más 1/1, GREEN 18/18. Evidencia en `docs/validation/evidence/2026-12-06-repeticion-pr4/` (`red/`, `green/`, `gates/`).
Sin cambios en `RallyParams`, presets, física, `DefaultPreset.json`, `BallSimulationHost` ni la prueba (a) de la PR 3; defaults `207da8f2c636` en el log de PlayMode; las pruebas de EditMode que fijan SimulationKey y RallyParams pasan.

## Desvíos y observaciones
- **Tinte de la estela.** El búfer guarda solo el alfa de la estela, no su color. La copia conserva el color que tenía la figura viva cuando se armó el escenario; un «Perfecto» dorado o un fallo gris no se reproducen con su tinte. Para el PR 6 (efectos) o una ampliación del búfer; no cambia la spec.
- **Primera corrida de GREEN: 17/18** por mi test, no por el código (alfa de 8 bits del degradado); se corrigió el generador del test, no la tolerancia (`green/README.md`).
- **Sombra.** Mientras reproduce, la sombra de la pelota va bajo la copia incluso en un cuadro en que la pelota grabada estaba oculta (solo ocurre con el ritual del saque, que no se graba).
- **Disparo DEV y métricas.** Los botones DEV pasan por `DevControlLog`, que escribe líneas `dev-control` como todos los controles DEV; es el registro del propio botón, no de la repetición. El criterio 3 se prueba sobre la API (`PlayBest`), que no escribe ninguna línea.
- **Fuera de alcance, no empezado:** botón y capa, `AssertFits`, habilitación tras el saludo, música, métrica `replay`, efectos y cámara lenta automática.

## Preguntas abiertas
Ninguna de producto. Una técnica para la PR 5: ¿la capa cortará con `Cut()` y escuchará `Ended(bool)`? La API ya está para eso.

## Ronda 1 de la revisión cruzada de Codex (CAMBIOS SOLICITADOS sobre `403d0b1`)
Tests nuevos en `ZReplayPlayerTests` (RED en `red2/`, GREEN en `green2/`; los 23 tests focalizados en verde en la primera corrida de GREEN).
1. **Alta, destruir el reproductor bajo reproducción:** `ReplayPlayer.OnDestroy` devuelve pelota y figuras, destruye el escenario y restaura el `StandIn`. Test `DestroyingThePlayer_WhileItPlays_GivesTheLiveViewsBack` (escena en pie, sin `Cut()` previo, con control positivo de la sombra y del escenario).
2. **Alta, segunda pelota con el ritual:** `RivalServeRitualView.Suppressed`; el ritual sigue en su estado y no dibuja pelota ni halo durante la repetición, y vuelve al terminar o cortar. Test `WithTheServeRitualOn_…` con el ritual real (`Refresh`), control positivo de `Showing` y de lo que se dibuja antes, durante y después, en una ronda cortada y otra terminada.
3. **Media, último cuadro:** se dibuja y el escenario se retira en el `Update` siguiente. Test `TheLastFrame_IsDrawn_BeforeTheStageGoes` (compara el cuadro 59 con el escenario visible). La duración sube un cuadro y `HalfSpeed_LastsTwiceAsLong` sigue pasando sin cambios.
4. **Media, criterio 3 desde el disparo DEV:** **parcial, con pregunta abierta.** Hecho: `host.Current` completo, `Velocity` incluida (test endurecido). Sin decidir: probar que no cambian las líneas de métricas *desde el botón* choca con la convención del DevPanel (los botones escriben `dev-control` con `DevControlLog`); pregunta exacta en el resultado de la ronda.
5. **Media, Demo bajo una repetición abierta:** la repetición se corta (`Ended(false)`, vistas devueltas). Test `DemoSwitchedOnUnderAnOpenReplay_CutsIt`.
- Checklist de Codex: `AModeChange_AndARematch_CutAnOpenReplay` (StopMode y revancha cortan una repetición abierta). Pasó sin RED: el código ya cortaba por `ModeChanged` y `RallyStarted`; queda como cobertura.

**Puertas completas pendientes hasta #126.** Por prioridad del PO (12:44) no se corrieron EditMode, PlayMode completo ni check-release sobre el head nuevo; se harán tras incorporar `origin/main` con #126. Los números de «Puertas y evidencia» valen para `9524fa8`, no para este head.

## Ronda 2 de la revisión cruzada de Codex (CAMBIOS SOLICITADOS sobre `186ae45`)
RED en `red3/` (26 tests: 24 pasan, 2 fallan por aserción), GREEN en `green3/` (26/26 a la primera). Los hallazgos 1, 2 y 3 de la ronda 1 los dio Codex por resueltos.
1. **Media, Demo bajo una repetición en pausa o en el cuadro final:** `ReplayPlayer.Tick` comprueba que el búfer siga siendo válido antes de las salidas por pausa y por fin; si no, `End(false)`. Tests `DemoSwitchedOn_UnderAPausedReplay_CutsIt` y `DemoSwitchedOn_OnTheLastFrame_CutsIt_NotAFinishedReplay` (con control positivo de que `Best` quedó vacío y de que, pausada, la cabeza no avanza).
2. **Baja, test de destrucción:** `DestroyingThePlayer_WhileItPlays_…` exige ahora que `StandIn` vuelva a ser el mismo delegado que instaló el ritual (con control de que antes no lo era) y que la raíz del escenario, guardada antes, esté destruida tras el frame. Pasó sin RED: endurecimiento de un test de esta PR.
3. **Hallazgo 4, sigue abierto, no decidido:** `ReplayDevSection` y `DevControlLog` no se tocaron. Se agregó evidencia desde el botón (`FromTheDevButtons_TheOnlyMetricsAreTheTwoDevControlLinesOfEachClick`, sin RED): el archivo de métricas conserva su prefijo, cada clic agrega exactamente las dos líneas `dev-control` del propio botón (`activation` y `result`) y reproducir hasta el final o cortar no agrega ninguna. La pregunta, tal como se formuló: el criterio 3 («reproducir no cambia las líneas de métricas») desde el disparo DEV, ¿prevalece sobre la convención `DevControlLog`? (a) los botones siguen con `DevControlLog` y el criterio 3 se acota a «la reproducción no escribe líneas»; (b) los tres botones no pasan por `DevControlLog`, como `PresetsSection.cs:35`, `LatencyCalibration.cs:135` y `DevBar.cs:49`, y el criterio se prueba literal desde el botón.

**Puertas completas siguen pendientes hasta #126** (EditMode, PlayMode completo con los tests del ritual, check-release): valen solo para `9524fa8`.

## Hallazgo 4: resuelto por SC-Lead (6 dic, 13:19), no por el PO
Eligió la opción (a): el criterio «reproducir no cambia las líneas de métricas» se aplica a la reproducción misma; los botones DEV siguen con `DevControlLog` y escriben sus dos líneas `dev-control`. **No es un sí literal del PO**: SC-Lead lo tomó citando una delegación que reportó (Rafael, 12:56, textual según SC-Lead: «anda avanzado y tomando decisiones por mí hoy. Te doy mi consentimiento»); SC-PM no verificó la cita. El texto del criterio no cambia; hay una nota de interpretación bajo el punto 4 de §5 de la spec y el registro está en `docs/reviews/2026-11-18-po-approvals.md`. No autoriza cambios de código, umbrales ni criterios, ni fusión ni instalación. Las menciones anteriores de este informe a una «pregunta abierta» quedan resueltas así.

## Puertas finales sobre `origin/main` con #126 (merge `18e7427`)
Una vez cada una, bajo el lock, sin reintentos (`gates2/`): EditMode **1253/1253**, PlayMode **1301/1301** (incluye `ZRivalServeRitualTests` 10/10, `ZReplayPlayerTests` 23/23 y `ZReplayDevTriggerTests` 3/3), check-release **OK** (build 1505; prod = Core + Runtime). `ReplayDevSection`: 7 archivos en el export dev, 0 en prod. Defaults `207da8f2c636`, SimulationKey `166a96e319c7` y RallyParams `249979628e7c` sin cambios. **Estas cifras reemplazan a las de `9524fa8`** (1249 / 1256 / build 1467), que valían solo para ese código. Cierra el pendiente de la ronda 1 de correr `ZRivalServeRitualTests` tras el cambio de `Suppressed`.

