# Arreglo A: acotar el apuntado X del humano al borde legal

16 dic 2026. Fase 1 (spec y RED) del encargo de SC-PM `sc-briefs/2026-12-16-fix-borde-apuntado-brief.md`. Escribió Claude (Opus). Sin revisión de Codex (AGENTS §6, desde el 13 dic).

## 1. Problema

Rafael, 16 dic, 09:03 Chile, literal: «En 2 pruebas que he hecho me ha salido el 1er punto "fallo del sistema" y después sigue bien».

Diagnóstico (`sc-briefs/2026-12-16-system-fault-diagnostico.md`, §2.1): el control M2-4 acepta un apuntado con `0 ≤ X ≤ 6,40` (`FrontisProjection.cs:39`), pero `ShotSolver` exige `radio ≤ X ≤ Ancho − radio`, es decir `[0,02, 6,38]` (`ShotSolver.cs:37-40`). La capa causal solo acota Y (`CausalQuality.BoundToLegalFront`, `CausalQuality.cs:227-233`). Un apuntado en la franja de 2 cm junto a una pared lateral da `target-or-contact-outside-court` y `ShotController.cs:302` lo marca SystemFault («Fallo del sistema»). Los dos únicos SystemFault de las métricas del iPhone son los dos únicos golpes con X fuera de `[0,02, 6,38]`: X = 6,3885 (16 nov, `22bb2d5`) y X = 6,3834 (13 dic, `1ceada0d`).

## 2. Aprobación

PO, 16 dic, 09:55, chat de SC-Lead (verificada por SC-PM), literal: «Sí, apruebo el arreglo A: acotar el apuntado al borde legal en vez de fallar, para la próxima build interna». Cubre el cambio en la entrada del solver (zona §4 «solver») **solo para el golpe del humano**.

## 3. Criterios de aceptación (tal cual el brief)

- **CA-1** (aclarado por SC-PM el 16 dic a las 10:10, opción (i) de §5). El apuntado X del humano dentro de la franja que hoy acepta M2-4, 0 ≤ X ≤ 6,40, pero fuera de [0,02, 6,38], se acota al borde legal más cercano antes de ShotSolver. Un X fuera de la cancha (X < 0 o X > 6,40) sigue siendo SystemFault, y no cambia ningún test existente.
- **CA-2.** Los dos registros reales del iPhone (X = 6,3885 y X = 6,3834), rejugados, resuelven el golpe y ya no dan SystemFault / target-or-contact-outside-court.
- **CA-3.** El borde derecho, cerca de X = 0, se comporta de forma simétrica.
- **CA-4.** Los apuntados que ya caían dentro de [0,02, 6,38] no cambian (bit a bit).
- **CA-5.** No se tocan física, timing, el margen de 25 ms, BallSimulationHost, DefaultPreset 207da8f2c636, SimulationKey 166a96e319c7 ni los hashes §5. Tampoco los oráculos existentes.

Fuera de alcance (brief): el rival y RallySim (bit a bit), M2-4/`IsInvalid` (opción B), `history-expired` (opciones C/D), la pausa de 72 s, exportar métricas y cualquier cambio de UX o texto.

## 4. Punto de inserción propuesto

En `ShotController.Solve` (`Assets/SquashClash/Runtime/Shot/ShotController.cs:330-338`), en la rama del frontis (`!order.Side.Exists`), **antes** de llamar a `CausalQuality.Solve(reference,body,contact.Position,order.Aim,order.P,cfg,factory,arm)` (línea 338):

- Se acota `order.Aim.x` a `[r, (float)(court.Width − r)]`, con `r = cfg.Physics.BallRadius` y las mismas expresiones en `float` que `ShotSolver.cs:37-38`, y se pasa ese apuntado a `CausalQuality.Solve`. Así llega acotado a la curva de ritmo, a la capa causal, a la intención y a `ShotSolver`.
- Si X ya está dentro, el apuntado se pasa sin tocar: mismo valor y misma ruta (CA-4).
- Si X está fuera de la cancha (X < 0 o X > Ancho), también se pasa sin tocar y sigue dando SystemFault (CA-1 aclarado, §5).
- El mismo apuntado acotado es el que usan, a continuación en `Solve`, las guardias del humano que reciben el apuntado del frontis (`frontAim` en `FrontDeepDrive` y `order.Aim` en `LobGuard`, `ShotController.cs:355` y `:366-369`). Dentro de la banda no cambia nada.

Por qué ahí y no en `CausalQuality`: `CausalQuality.Solve` es la ruta compartida con el rival (`RallyContact.cs:51`) y con `RallySim`; acotar ahí cambiaría al rival. `ShotController` es solo del humano. No se toca `ShotSolver`, `FrontisProjection` (M2-4), `CausalQuality`, `BallSimulationHost` ni `DefaultPreset.json`.

Tampoco cambia (fuera de alcance, sin ampliar): el apuntado que registra `shot` (`AimX` sigue siendo el pedido), la retícula (`ShowShot` recibe `order`) ni el dos paredes (`SolveBoast` y su repliegue al frontis, compartidos con el rival).

## 5. Alcance de CA-1 (pregunta 1, cerrada el 16 dic)

En la fase 1, CA-1 decía: «El apuntado X del humano que cae fuera de [0,02, 6,38], incluida la franja que hoy acepta M2-4 entre 0 y 6,40, se acota al borde legal más cercano antes de ShotSolver». Leído literal, acotaba **todo** X, también fuera de la cancha. Seis tests de PlayMode mandan por la ruta del humano un apuntado X = 8 para provocar SystemFault a propósito, y habrían cambiado de resultado (STOP del brief):

- `ShotControllerTests.SolverUnsolved_IsSystemFaultSwingWithoutContact` (`ShotControllerTests.cs:323`)
- `ShotPresentationTests.SolverUnsolved_SystemFault_DeliversNothing` (`:100`)
- `ShotFeedbackTests.SystemFault_NoAudioNoHaptic` (`:76`) y `SystemFault_InformativeNoteOnly` (`:92`)
- `SwingViewTests.LateRejection_AfterAcceptance_ReturnsToIdle` (`:110`) y el test de `:181`

**Decisión de SC-PM** (16 dic, 10:10, «Aclaración de SC-PM» en el brief): opción (i). Solo se acota la franja que acepta M2-4; X < 0 o X > 6,40 sigue siendo SystemFault. Motivos:

- La redacción amplia de CA-1 era de SC-PM, no de Rafael. Lo que aprobó Rafael es, literal, «acotar el apuntado al borde legal en vez de fallar».
- En el juego, X nunca sale de `[0, 6,40]`: M2-4 (`FrontisProjection.cs:39`), `AimModel` y `SlingModel` acotan a `[0, Ancho]`. La opción (i) cubre todos los apuntados reales y no cambia ningún test existente.

Es una decisión de SC-PM como PM dentro de lo aprobado, no un sí de Rafael. Los tests RED de la fase 1 solo prueban la franja `[0, 6,40]`, así que no cambian.

## 6. Tests

EditMode, `Assets/SquashClash/Tests/EditMode/Shot/HumanEdgeAimReplayTests.cs`:

- `PhoneRecord_…_BoundedAim_ResolvesAtTheRealContact` (×2): rejuega los dos registros del iPhone en su contacto exacto, con Y y potencia del registro, y X acotado a `Ancho − radio` (6,38). Se esperaba que resolviera ya hoy y que, junto con PlayMode, demostrara CA-2 en el contacto real. **Resultado de la corrida RED: el del 16 nov resuelve; el del 13 dic no** (ver §8).
- `SharedCausalPath_NeverMovesTheRequestedX` (×5): la ruta causal compartida con el rival no mueve X. Pasa hoy y debe seguir pasando (rival y RallySim bit a bit).

PlayMode, `Assets/SquashClash/Tests/PlayMode/ShotEdgeAimTests.cs`, por la ruta real del golpe humano (`ShotController`, partida de práctica):

- `PhoneRecordAim_…_IsBoundedAndResolves` (×2, CA-2): X, Y y potencia de los dos registros. **RED.**
- `LeftWallBand_IsBoundedToTheLegalEdge` (6,381, 6,39, 6,40; CA-1). **RED.**
- `RightWallBand_IsBoundedToTheLegalEdge` (0, 0,01, 0,0199; CA-3). **RED.**
- `InsideBand_ReachesTheCausalLayerUnchanged` (6,37, 6,379, 3,2, 0,021 y los bordes 6,38 y 0,02; CA-4): la entrada y la solución causales del humano son bit a bit las de `CausalQuality.Solve` con el apuntado pedido. Controles: pasan hoy.

Los RED exigen que el golpe se resuelva (`Result` distinto de SystemFault, `Applied`) y que el X que llega a la capa causal sea el borde legal (`LastCausal.Input.Aim.x`).

## 7. Puertas y AutoQA

AGENTS §3 exige AutoQA si el cambio toca timing, gesto o contrato. **Este cambio no la exige**: el gesto (M2-4, `ClosedGesture`, la orden y su `Aim`) no cambia; la decisión del contrato (`OpportunityContract.Decide`, `ContactContract`) se toma antes de `Solve` y no se toca; el reloj y el timing no se tocan. Solo cambia la entrada del solver del humano en la franja de 2 cm. Si la implementación tocara algo de eso, AutoQA pasa a ser obligatoria. Puertas de la fase 2: EditMode y PlayMode completos y check-release, sobre el head exacto. El diagnóstico recomendó AutoQA de todos modos; la decisión de correrla es de quien coordina.

Al implementar se declaran los hashes de §5, `DefaultPreset` y SimulationKey: no deben cambiar.

## 8. Resultado de la fase 1 y segunda pregunta abierta

Corrida RED del 16 dic, con el lock de Unity (13:00:20Z–13:01:12Z), sobre `eb9eb450` con los tests sin commit. Evidencia en `sc-briefs/gates-fix-borde-red-20261216/`.

- PlayMode `ShotEdgeAimTests`: 14 tests, 6 pasan y 8 fallan. Los 8 RED fallan por aserción con `target-or-contact-outside-court`: los dos apuntados del iPhone, la franja izquierda (6,381, 6,39, 6,40) y la derecha (0, 0,01, 0,0199). Los 6 controles de CA-4 pasan, también los bordes exactos 6,38 y 0,02 en el contacto de práctica.
- EditMode `HumanEdgeAimReplayTests`: 7 tests, 6 pasan y 1 falla. Las 5 guardas de la ruta compartida pasan, y también el registro del 16 nov acotado a 6,38. **Sorpresa:** el registro del 13 dic, acotado a 6,38 en su contacto real, falla con `no-feasible-low-arc-even-at-lower-target`. En el diagnóstico, el mismo contacto con X = 6,379 resolvía.

Hipótesis, no demostrada: con el centro en `Ancho − radio` la pelota toca la pared lateral al llegar al frontis, y `ShotSolver.Verify` rechaza cualquier primer contacto que no sea el frontis (`ShotSolver.cs:87`). La referencia y el cuerpo de este test son los del fixture del diagnóstico, no los del partido real, así que tampoco está demostrado que el golpe real del 13 dic falle igual.

No se corrigió el test ni se repitió la corrida (AGENTS §2). Si la hipótesis es cierta, acotar al borde exacto no basta para CA-2: el golpe del 13 dic seguiría siendo SystemFault, con otra razón. Pregunta para quien decide: ¿el «borde legal más cercano» de CA-1 puede quedar un poco hacia adentro de `[0,02, 6,38]`, y cuánto? Eso amplía lo aprobado y vuelve a Rafael. Antes, se puede hacer un diagnóstico acotado para confirmar la causa.

## 9. Aprobación de la repetición con la entrada real (16 dic)

Rafael, 10:19 Chile, literal: «Sí, apruebo reemplazar ese test armado por la repetición del golpe real del iPhone (lo que pide CA-2), acotando exacto al borde legal sin margen extra».

El diagnóstico `sc-briefs/2026-12-16-fix-borde-margen-diagnostico.md` §(a) atribuye el fallo de EditMode del 13 dic a los vectores de la referencia sintética. En §(b), los dos golpes registrados resuelven en el borde exacto con la entrada real.

Los casos CA-2 de `HumanEdgeAimReplayTests` del 13 dic y del 16 nov reproducen la primera llamada al solver con el contacto, la altura y la potencia registrados, la velocidad de 28 m/s de `shot-causal` y su único vector de timing con efecto cero. Los dos usan la copia del `P0-calib-1` del iPhone en las fixtures de tests, con SHA-256 `2f1295f201e238d9494bee285dd3f46e5bbb0f98b09ccde90fbd268f0874e4fd`. Se acota X a `(float)(Ancho − radio)` y se comprueba que el solver resuelve con X igual a 6,38. El caso del 16 nov también usaba la referencia sintética, que pasaba al solver 16,8 m/s y una altura distinta de la registrada. Los cinco controles de la capa causal y los catorce casos de PlayMode conservan sus entradas y aserciones.
