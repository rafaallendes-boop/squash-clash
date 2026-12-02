# Selección de jugador V1 · Informe de revisión

**2 de diciembre de 2026.** Base `8673d65` (#135), rama `codex/player-selection-v1`. Se entrega un catálogo humano de cuatro perfiles, persistencia local por ID y un selector de Unity UI Toolkit para retrato. Se abre con **Squash Clash → Player Selection Lab**. La ficha presenta fortaleza, coste y los cuatro pilares. La prueba de cancha compara dos carreras y un ejemplo de técnica. [Auditoría, matriz de los 22 atributos, criterios y fases propuestas](../superpowers/specs/2026-12-02-player-selection-v1.md)

| Validación focalizada en el Mac | Resultado observado |
|---|---|
| RED catálogo | 1/1 falló por aserción al faltar el JSON. |
| RED selector | 1 pasó, 1 falló por la ausencia del botón de Completo. |
| RED reglas | De 14 casos, fallaron por aserción la persistencia y las dos pruebas deportivas. |
| GREEN reglas | 14/14. Incluye ID ausente o retirado, dato inválido, neutralidad, no dominancia en la tabla y ventajas cruzadas en 1/6 m. La persistencia se comprobó al crear una instancia nueva. |
| Seguimiento del selector con `scripts/test.sh editmode PlayerSelection` | 15/16 pasaron. El fixture llamó a `EditorWindow.ShowUtility()` con `-nographics`. Unity emitió «No graphic device is available to initialize the view.» y el test quedó fallido. |

**Incidencia y parada (§2).** Se conservaron los cuatro XML anteriores y el del fallo de entorno en `Logs/player-selection/` del worktree (ignorados). La corrección propuesta separa la construcción de la vista en EditMode de la interacción y el render con gráficos en PlayMode, con idénticos requisitos de catálogo, botones y confirmación. Se ha solicitado la autorización para continuar. El aspecto final, la pulsación, el alcance del scroll y el área segura del CTA quedan sin verificar. La revisión estática también identificó que el tamaño máximo del marco puede reducirse en una ventana estrecha y que el nombre confirmado deja de verse al consultar otro perfil.

**Estado de las puertas.** EditMode completo, PlayMode y check-release pendientes. AutoQA se exige si una posterior integración toca timing, gesto o contrato. Los cambios del incremento son archivos nuevos respecto a la base; Main, entrenamiento, tarjeta final, saludo, reloj, física, solver y presets conservan sus archivos de origen. No hubo instalación ni fusión.

**Decisión que se solicita sobre gameplay.** Revisar primero movilidad en Director/Sim e identidad exacta de Completo. Alcance y técnica tienen dependencias documentadas del PO, en particular coincidencia de frames en recepción y contacto, mano deportiva y significado del drop humano. Los valores candidatos son de laboratorio y el balance entre partidos sigue abierto.

Implementación y diseño de Codex con consultas de lectura a subagentes de Codex. Es una autorrevisión del equipo implementador. La revisión cruzada del flujo del proyecto sigue pendiente.
