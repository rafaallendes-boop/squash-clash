# Selección de jugador V1 · Informe de revisión

**2 de diciembre de 2026.** Base `8673d65` (#135), rama `codex/player-selection-v1`. Se entrega un catálogo humano de cuatro perfiles, persistencia local por ID y un selector de Unity UI Toolkit para retrato. Se abre con **Squash Clash → Player Selection Lab**. La ficha presenta fortaleza, coste y los cuatro pilares. La prueba de cancha compara dos carreras y un ejemplo de técnica. [Auditoría, matriz de los 22 atributos, criterios y fases propuestas](../superpowers/specs/2026-12-02-player-selection-v1.md)

| Validación focalizada en el Mac | Resultado observado |
|---|---|
| RED catálogo | 1/1 falló por aserción al faltar el JSON. |
| RED selector | 1 pasó, 1 falló por la ausencia del botón de Completo. |
| RED reglas | De 14 casos, fallaron por aserción la persistencia y las dos pruebas deportivas. |
| GREEN reglas | 14/14. Incluye ID ausente o retirado, dato inválido, neutralidad, no dominancia en la tabla y ventajas cruzadas en 1/6 m. La persistencia se comprobó al crear una instancia nueva. |
| Seguimiento del selector con `scripts/test.sh editmode PlayerSelection` | 15/16 pasaron. El fixture llamó a `EditorWindow.ShowUtility()` con `-nographics`. Unity emitió «No graphic device is available to initialize the view.» y el test quedó fallido. |

**Resolución del 2 de diciembre.** Con la decisión delegada por Rafa, EditMode construye el árbol de la misma ventana sobre una raíz sin gráficos. Una primera compilación del nuevo fixture usó un constructor de longitud inexistente; se registró como cero pruebas con XML viejo y se corrigió antes del RED válido. El nuevo RED de EditMode observó `100%` donde la pantalla SE debía conservar 375 puntos. Los dos RED de PlayMode detectaron que el perfil guardado desaparecía al explorar. Los XML y el diagnóstico del compilador quedan en `Logs/player-selection/` del worktree.

**Interacción y aspecto.** En dos paneles UI Toolkit con gráficos, un toque sintético en Estratega cambia la ficha y mantiene visible a Completo como selección guardada. El test abre el pilar técnico, desplaza el contenido hasta Amague, verifica que queda visible por encima del botón y confirma por toque. Comprueba un blanco de al menos 44 × 44 puntos, el área segura del botón y la selección al crear otra instancia. La ventana conserva las dimensiones del modelo y permite desplazar el marco si el escritorio es menor. [Captura SE](../validation/evidence/2026-12-02-player-selection-v1/selector-375.png) · [Captura Pro con área segura](../validation/evidence/2026-12-02-player-selection-v1/selector-402.png)

**Puertas sobre el código `1a3c21d`.** EditMode 1187/1187 (17 casos específicos), PlayMode 1011/1011 (2 específicos) en el Mac del PO y check-release dev/prod OK (build 1331, ambos con árbol limpio). AutoQA no aplica al selector aislado. Los cambios respecto a la base son adiciones fuera de Main, entrenamiento, tarjeta final, saludo, reloj, física, solver y presets. La validación gráfica usa tamaños simulados en el Mac. El dispositivo y el balance en partidos quedan pendientes.

**Decisión que se solicita sobre gameplay.** Revisar primero movilidad en Director/Sim e identidad exacta de Completo. Alcance y técnica tienen dependencias documentadas del PO, en particular coincidencia de frames en recepción y contacto, mano deportiva y significado del drop humano. Los valores candidatos son de laboratorio y el balance entre partidos sigue abierto.

Implementación y diseño de Codex con consultas de lectura a subagentes de Codex. Es una autorrevisión del equipo implementador. La revisión cruzada del flujo del proyecto sigue pendiente.
