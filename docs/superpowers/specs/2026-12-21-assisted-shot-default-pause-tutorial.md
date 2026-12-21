# Golpe asistido por defecto, en Pausa y en el tutorial · 21 dic 2026

Encargo SP-98. Base `origin/main` `4dfacb2f`. Autoría de Claude (Opus 5.5, configurado así por el coordinador de Orca). Revisión cruzada pendiente de Codex en solo lectura.

## 1. Autorización del PO

Rafael, 21 dic 2026, 09:02 hora de Chile, respuestas de tarjeta, literal:

> «Activar modo asistido por defecto + Pausa + Tutorial, y dejarlo en Pausa y Ajustes sin tocar el menú inicial.»
> «Hacerlo después del jugador 3D estilizado.»

Y a las 09:03: «Hoy sacamos al jugador 3D y luego hacemos esta mejora que es rápida y sacamos una build». El jugador 3D (#266) ya está en `main`.

Esta autorización cambia el valor por defecto que fijó #260 (spec `2026-12-20-assisted-rhythm-guide.md` §1, «`sc.shot.assisted` en 0 (valor por defecto)»). El contrato con el modo apagado (C1–C3) sigue igual. Solo cambia qué pasa cuando no hay una elección guardada.

## 2. Qué no cambia

Física, solver, timing, contrato de contacto, `DefaultPreset.json`, SimulationKey, ventana Perfect (±40 ms), E1, `SwingView`, el menú inicial (#263) y `scripts/*.sh`. El margen de 50 ms antes de K-in (`AssistedShot.EarlyMs`) sigue igual. Se aplica igual que antes: se toma al lanzar cada recepción humana y vale para todo ese lanzamiento («configuración efectiva por lanzamiento», AGENTS §3). El piloto automático (Demo) sigue sin asistencia y los ejercicios siguen igual. No cambia ningún hash.

## 3. Diseño

### 3.1 Valor por defecto

- `AssistedShot.Enabled` lee `PlayerPrefs.GetInt("sc.shot.assisted", 1) == 1`. En un primer inicio, sin la clave guardada, el golpe asistido está encendido.
- Una elección explícita se respeta para siempre: apagarlo guarda `0` y borra `sc.shot.assisted.wins`; encenderlo guarda `1`. Quien lo apagó antes de esta versión lo sigue teniendo apagado.
- Pruebas: las de PlayMode que ya existían se escribieron con «sin clave = apagado». Para que sigan midiendo lo mismo, un `SetUpFixture` del ensamblado `SquashClash.Runtime.Tests` guarda el valor del editor, fija `0` durante toda la corrida y lo restaura al final. Es el mismo patrón que `MatchSetup.Key = 0` en `ZDeviceFixture`. No se relaja ningún umbral ni oráculo. Las pruebas del primer inicio borran la clave a propósito. Las variantes «apagado» de `ZAssistedShotTests` ahora guardan `0` en forma explícita, en vez de depender de la ausencia de la clave.
- AutoQA (`SquashClash.AutoQA`) usa práctica con el controlador, sin `RallyDirector`, así que el valor por defecto no la toca.

### 3.2 Interruptor en Pausa

- Fila nueva `pause-assisted-shot` en `pause-card`, bajo Sonido y Música y del mismo ancho (240). Usa los textos de Ajustes, `settings.assistedOn` / `settings.assistedOff` («Golpe asistido: sí / no», «Shot assist: on / off»), y la marca `sc-toggle--off` cuando está apagado (texto salmón `#ff9c7b`, como Sonido y Música).
- A la izquierda de la fila van los tres puntos de la guía (`pause-assisted-dots`): encendidos en cobre, blanco y ámbar si el asistido está activo, y solo con el aro si está apagado. Así se ve que la fila controla la guía de la cancha. Los puntos usan clases propias (`sc-pause-assist-dot*`), no las de la guía (`sc-rhythm-*`), porque C2 de #262 exige que, con el asistido apagado, no haya ninguna pieza de la guía en el árbol. Esto se detectó en GREEN por el oráculo de #262, que no se tocó. El conteo de puntos de la prueba nueva de Pausa se ajustó a esas clases. El texto va alineado a la izquierda, después de los puntos, a 16 px. Alto de 54 px: más de 44 pt en el SE y en el Pro.
- Un solo valor guardado: tocar en Pausa o en Ajustes cambia `AssistedShot.Enabled`, y `ShowSound` vuelve a pintar los dos interruptores.
- El menú inicial no cambia.

### 3.3 Efecto inmediato al reanudar

- La guía de la cancha (`ReceptionCaptionView`) sigue el interruptor en vivo: `RallyDirector.AssistedGuide` = recepción humana, sin Demo y con `AssistedShot.Enabled`. Si se apaga en Pausa, al reanudar la guía sale del árbol (C2), aunque la recepción ya estuviera en curso. Si se enciende, aparece en esa misma recepción.
- El margen temprano de la recepción en curso no cambia a mitad de un lanzamiento: queda el que se tomó al lanzarlo. La guía calcula «¡Suelta!» con el margen vigente (`ServeReceptionEarlyMs`), así que nunca promete una ventana que no existe. La recepción siguiente toma el valor nuevo.
- La racha compacta, el diagnóstico y la invitación a graduarse siguen contando solo recepciones asistidas desde su lanzamiento (`AssistedReception`, como en #262). Un partido en que se encendió a mitad no cuenta para la graduación.
- Si se apaga durante la pausa entre puntos, la fila del diagnóstico (`rally-banner-assist`) sale del banner.

### 3.4 Tutorial (partido guiado)

- Revisión: el partido guiado (`GuidedTutorial`, `FirstRunFlow.Guided.cs`) no pasa por `RallyDirector`. Usa su propia práctica, con su contrato y su consigna paso a paso. #260 y #262 no lo tocaron: ahí nunca aparecía la guía. No se le agrega el margen de 50 ms, porque eso tocaría el timing.
- Con el asistido encendido, la consigna del tutorial (`guided-rally-instruction`) lleva a su izquierda los mismos tres puntos de la guía (`guided-rally-rhythm`), solo los puntos y sin palabra, porque la palabra ya la dice la consigna. Pasos: Apunta (vuelo y apuntar) ● ○ ○; Carga (tirar y esperar el anillo) ● ● ○; Suelta ● ● ●. El borde inferior toma el color del último punto, como en la cancha. Así el tutorial enseña el lenguaje de puntos que el jugador verá después en el partido.
- Los puntos van dentro de la cápsula de la consigna, así que no tapan el texto, el blanco del frontis ni el gesto (la zona que `AllowsAim` protege es la de la consigna). En Ver, Libre y Resumen, con error o en suspensión, no hay puntos.
- Con el asistido apagado, el tutorial queda igual que antes: sin puntos en el árbol y la consigna con su relleno original. Al cerrar el tutorial, los puntos salen del árbol.

## 4. Plan de pruebas (TDD)

RED antes de implementar, que falle por aserción:

1. `ZAssistedShotPinTests`: la corrida de PlayMode parte con `sc.shot.assisted` = 0.
2. `ZAssistedShotTests.FirstLaunch_…`: sin clave, `AssistedShot.Enabled` es verdadero y Ajustes dice «Golpe asistido: sí». Apagarlo guarda 0 y se mantiene.
3. `SettingsOptIn` actualizado: el primer estado es «sí»; apagarlo guarda 0 y borra la racha; encenderlo guarda 1.
4. Pausa: el interruptor existe, refleja el valor y lo cambia, sincronizado con Ajustes y con `sc-toggle--off`.
5. Pausa en el SE y el Pro, en ES y EN, encendido y apagado: dentro de la tarjeta y del área segura, 44 pt o más, sin recortes, sin solapes con otros botones ni con los puntos, y puntos encendidos según el estado.
6. Pausa a mitad de recepción: apagar oculta la guía al reanudar (el margen del lanzamiento sigue en 50 ms); volver a encender la muestra.
7. Pausa entre puntos: apagar saca el diagnóstico del banner.
8. Tutorial en el SE y el Pro: con el asistido encendido, puntos 1, 2, 2 y 3 en Apunta, Tira, Espera el anillo y Suelta, dentro de la consigna y sin recortes; apagado, sin puntos.

Puertas sobre el head final: EditMode, PlayMode completo, check-release y AutoQA mvp, con los logs en `/Users/rafaallendes/sc-briefs/sp98-modo-asistido-defecto-gates-r1/`.

## 5. Capturas

`ZDeviceCapture.AssistPauseScreens` (`scripts/capture.sh <set> <dir> ZDeviceCapture.AssistPauseScreens`) guarda la Pausa en el SE y el Pro, en ES y EN, encendido y apagado, y el primer paso del tutorial con y sin puntos. Las imágenes no se versionan.
