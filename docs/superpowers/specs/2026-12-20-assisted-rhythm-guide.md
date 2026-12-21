# Golpe asistido: guía de ritmo en 3 pasos · 20 dic 2026

Encargo de Rafael (20 dic), con las 7 mejoras de SC-Creativo. Base `origin/main` `e194dbd4`. Autoría de Claude (Opus). Revisión cruzada pendiente de Codex en solo lectura.

Parte de «Golpe asistido» (#260). Allí la cápsula del anillo decía «Drive» o «Revés». Ahora es una guía viva del tempo del golpe. **Nada de esto cambia el contrato.** Siguen iguales los 50 ms antes de K-in (`AssistedShot.EarlyMs`), Perfect ±40 ms, el límite tardío, el piloto automático (`!Autopilot`) y los ejercicios. Es solo presentación y un contador guardado.

## 1. Contrato con el modo apagado (control)

Con `sc.shot.assisted` en 0 (valor por defecto):

- C1. La cápsula del anillo blanco sigue mostrando solo «Anillo blanco: espera el bote y golpea.» (`ReceptionRule.White`), en la recepción del saque y con las mismas condiciones que antes.
- C2. No se crea la guía (`rhythm-guide`) ni sus puntos o su acento lateral. El banner entre puntos no trae diagnóstico (`rally-banner-assist` fuera del árbol). La tarjeta final no trae invitación (`match-result-assist` fuera del árbol).
- C3. La única diferencia visible en Ajustes es la bajada fija bajo la fila del interruptor (§8). Esa bajada se ve siempre, porque explica para qué sirve el interruptor antes de encenderlo.

## 2. Paso de la guía (mejoras 1 y 4)

Función pura `RhythmGuide.StepFor(waitBounce, holding, releaseOpen)` en `Core/Shot/RhythmGuide.cs`. La prioridad va de arriba abajo:

| Condición | Paso | Texto es / en | Puntos |
|---|---|---|---|
| `releaseOpen` | Release | «¡Suelta!» / «Release!» | ● ● ● |
| `holding` | Charge | «Carga» / «Charge» | ● ● ○ |
| `waitBounce` | WaitBounce | «Espera el bote» / «Wait for the bounce» | ● ○ ○ |
| ninguna | Aim | «Apunta» / «Aim» | ● ○ ○ |

- `holding`: hay un dedo apoyado y se sigue el gesto (`GesturePreview.Active`).
- `releaseOpen`: `RhythmGuide.ReleaseOpen` repite la lógica del contrato sin llamarlo. Para la oportunidad visible (bote o volea), soltar en ese instante no cae ni antes de K-in menos el margen temprano vigente (`ServeReceptionEarlyMs`, 50 ms con asistido) ni después de K-out. El margen temprano compensa `latencyCompMs` igual que `ContactContract`. Si `timing.validLimit` está encendido, se intersecta además con ±`validMs` alrededor de T*. Con los defaults (`validLimit` 0), la ventana es [K-in − 50 ms, K-out].
- `waitBounce`: el anillo visible es el blanco (no la volea) y la pelota todavía no toca el suelo por primera vez, en la recepción del saque del rival o ante un globo del rival (`ShotHeight.High`). La hora del bote es el primer contacto con el suelo de la predicción, llevado al reloj real con `ClockMap`.
- El reloj de la guía es `Host.ObservedRealTime`, el mismo que usan los gestos.

La guía se muestra solo si el anillo está visible y la recepción es asistida (`RallyDirector.AssistedReception`). Con asistido, la guía reemplaza a la cápsula de texto: «Espera el bote» ocupa el lugar del recordatorio del anillo blanco.

## 3. Modo compacto (mejora 2)

`RhythmStreak` es puro. Arranca en modo completo.

- Bueno: un golpe aplicado (Perfect o Valid) en una recepción asistida. Fallo: `Failed` (antes o tarde) o `NoOrder` en una recepción asistida. `Unreachable`, `NotEvaluable` y `SystemFault` no cuentan. Se cuenta una sola vez por lanzamiento.
- Con 3 buenos seguidos pasa a compacto. Un fallo en modo completo reinicia la racha de buenos.
- En compacto, al sumar 2 fallos desde que entró, vuelve a completo con la racha en cero. Un bueno no borra los fallos ya sumados.
- Se reinicia al empezar un partido nuevo (otro `MatchScore`), al salir del modo partido o rally y al cambiar `AssistedShot.Enabled`.
- Compacto: solo los puntos y el acento lateral, salvo en Release, donde se suma «¡Suelta!».

## 4. Puntos de fase (mejora 3)

Tres puntos de 7 px. Rellenos: cobre (`--copper`), blanco y ámbar (`--volley`), en ese orden. Vacíos: solo el aro (`--glass-edge`). El borde inferior de la cápsula toma el color del último punto encendido, así la fase se lee también por el color del borde.

## 5. Lado insinuado (mejora 6)

Un acento de 3 px en el borde izquierdo o derecho de la cápsula (`sc-rhythm--left` / `sc-rhythm--right`), con el mismo cálculo que #260: `drive = (plan.Side == Drive) != Handedness.Left`. Drive va a la derecha y revés a la izquierda. La guía no escribe «Drive» ni «Revés».

## 6. Diagnóstico entre puntos (mejora 5)

`RhythmGuide.Diagnose(assisted, humanLost, doubleBounce, reception)`:

- Solo si la última recepción humana del punto fue asistida, el humano perdió el punto y la causa es doble bote con su recepción: `Air` → «Soltaste antes», `Late` → «Soltaste tarde», `NoSwing` → «Faltó cargar».
- En cualquier otro caso (punto ganado, tin, fuera, `Unreachable`, `SystemFault`, `NotEvaluable`, sin asistido) no hay diagnóstico.
- Se muestra solo en el banner de la pausa entre puntos (`RallyPhase.PointOver`), nunca durante el rally. Al terminar el partido no hay pausa, así que tampoco hay diagnóstico.
- Fila `rally-banner-assist` dentro del banner, con tres puntos chicos que marcan hasta dónde llegó el jugador: ● ○ ○ faltó cargar, ● ● ○ antes y ● ● ● tarde. Se agrega al árbol solo cuando hay diagnóstico.

## 7. Graduación (mejora 7)

- `sc.shot.assisted.wins`: partidos ganados seguidos con asistido. Un partido cuenta si terminó, no hubo piloto automático, el asistido seguía encendido al final y ninguna recepción humana del partido se jugó sin asistido. Un partido que se gana sin recepciones (por ejemplo, con saques ganadores) también cuenta. Ganar suma 1. Perder, o terminar un partido no asistido, lo deja en 0. Apagar el asistido lo borra.
- Con 2 o más, la tarjeta final de un partido ganado y asistido trae `match-result-assist`: «Ya dominas el ritmo. ¿Pruebas sin ayuda?» y el botón `match-result-assist-off`, «Jugar sin ayuda» / «Play without help». Al tocarlo, el asistido queda apagado y la línea pasa a «Golpe asistido: no» (el texto del interruptor de Ajustes).

## 8. Ajustes

La etiqueta del interruptor sigue igual («Golpe asistido: sí/no»). Bajo esa fila va la bajada fija `settings-assisted-note`: «Te marca cuándo apuntar, cargar y soltar» / «Shows you when to aim, charge and release». Todo debe caber en el iPhone SE (`AssertFits`) y en el Pro, en ambos idiomas.

## 9. Pruebas

EditMode `RhythmGuideTests`: tabla de pasos, puntos, ventana con sus bordes inclusivos y la latencia, racha, diagnóstico, graduación y claves de texto en ambos idiomas. PlayMode `ZAssistedShotTests`: interruptor y bajada, guía en vivo (Apunta → Carga → ¡Suelta!, acento lateral y espejo zurdo), 50 ms intactos, control apagado sin guía, Espera el bote en el saque, modo compacto, diagnóstico en el banner, invitación y su botón, y encaje en el SE y el Pro.
