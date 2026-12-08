# El rombo del objetivo durante la repetición (SP-56)

8 dic 2026. Base `main` `5dfdbef`. Rama `sc/rombo-repeticion`. Solo vista.

## 1. Contexto

Rafael reportó el 7 dic, 22:14, en la build `da55571`: «La repetición final del punto quedó con el rombo amarillo al final pegado». En la repetición del Punto 10 (3 golpes) el rombo amarillo sigue visible arriba a la izquierda del frontis. #166 (cámara lenta, ya en `main`) no toca ese marcador.

**Causa raíz (leída en el código, sin cambiar nada).**
- Lo que dibuja el rombo es `AimReticleView` (`Runtime/Shot/AimReticleView.cs`): un `LineRenderer` que en estado `Frozen` es un anillo de 5 puntos (rombo) amarillo; el aro de 33 puntos es el estado `Aiming`. Su cruz blanca de «puntería factible» (`ShowFeasible`) es otro `LineRenderer` hijo.
- Quien lo enciende al cerrar un golpe es `ShotController` (`SetActive(true)` + `ShowShot`, `ShotController.cs:296-297`). Quien lo apaga es `GesturePreview` al lanzar la siguiente pelota (`OnLaunched`) o al cancelar el sistema. Entre el último golpe y la siguiente pelota queda encendido y congelado en el último objetivo.
- `ReplayPlayer.Play` esconde la pelota viva (`BallView.SetHidden`), las figuras vivas (`PlaceholderPlayers.SetHidden`) y el ritual del saque del rival, pero **no** el marcador del objetivo. Como la repetición se ofrece justo tras el punto, el rombo del último golpe se ve encima de la copia.

## 2. Criterio (decisión DELEGADA a SC-Lead el 8 dic, bajo el literal de Rafael 11:02 «Hoy puedes tomar decisiones por mi»; no es un sí literal de Rafael)

«durante la repetición no se ve el marcador del objetivo del juego en vivo, y al salir vuelve a como estaba».

No se reinterpreta ni se amplía.

## 3. Alcance

- Ocultar el marcador del objetivo del juego en vivo (`AimReticleView` y su cruz de puntería factible) mientras la repetición está activa, y al salir (fin, corte, destrucción del reproductor) devolverlo a como estaba: si estaba visible, vuelve visible; si estaba oculto, sigue oculto.
- Cambio mínimo: `ReplayPlayer` pide ocultarlo igual que a la pelota viva (por una bandera de vista), sin tocar el `SetActive` del juego, para que lo que el juego decida durante la repetición (por ejemplo apagarlo en un lanzamiento) no se deshaga al salir.

## 4. Fuera de alcance

Física, timing, margen de 25 ms, `RallyParams`, presets, umbrales y hashes de AGENTS §5 (`207da8f2c636`, `166a96e319c7`, `249979628e7c`); reloj de producción (`BallSimulationHost`); la cámara lenta de #166; gestos; contrato; escenarios; oráculos; otros elementos del HUD o de la cancha (`BoastPreviewView`, anillo de contacto, rombo de la marca de iguales). Si el arreglo termina tocando timing, gesto o contrato, se detiene y se reporta.

## 5. Reglas de AGENTS.md que aplican

§2 (un incremento = una rama y una PR; commits pequeños; revisión no independiente declarada porque implementa Claude; no se fusiona); §3 (TDD con `scripts/test.sh`: RED válido por aserción antes de GREEN, sin tocar spec ni criterios; un solo Unity a la vez; no versionar `scripts/device.env`; código en inglés, documentación en español); §4 (no se toca zona protegida); §7 (la decisión del criterio es delegada, no literal del PO). AutoQA no aplica: no toca timing, gesto ni contrato. Las puertas completas las corre SC-PM tras la revisión.

## 6. Pruebas (PlayMode, `ZReplayReticleTests`)

1. `Reticle_IsNotShownWhilePlaying_AndIsShownAgainWhenItEnds_OrIsCut`: con el marcador visible (rombo congelado y cruz factible), no se ve mientras se reproduce y se ve igual que antes al terminar y al cortar.
2. `Reticle_TheGameSwitchedOff_IsNotBroughtBack_ByTheEndOfTheReplay` (guarda): si estaba apagado, o el juego lo apaga durante la repetición, sigue apagado al salir.

«Se ve» = el objeto activo en la jerarquía y algún `LineRenderer` suyo habilitado y sin `forceRenderingOff`.
