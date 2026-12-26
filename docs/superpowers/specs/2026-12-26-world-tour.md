# World Tour · Diseño y criterios de aceptación

26 dic 2026. Autoría y revisión de Codex, no independiente. Decisiones reversibles de producto para este encargo de Rafael.

## Punto de partida

La base es `ce274893`, integración de la [versión 1.1.0](../../reviews/2026-12-23-build-1.1.0.md) con Academia, gestos de Santi y Mi Titán. En el momento de la auditoría, `main` estaba en `869e0d54` y aún no incluía esas funciones. Titan Motion también desciende de esta integración. Sus cambios posteriores de menú, Game Center y animación quedaron en su rama.

El Camino ya tenía 16 rivales y cuatro capítulos. El estado v4 era un prefijo de victorias, con importación de tres formatos anteriores. El dibujo de los capítulos, los carteles, el partido y los premios dependían de posiciones numéricas. Ganar una vez abría la etapa siguiente. La repetición no ofrecía otro objetivo y el botón de reinicio borraba la ruta. La Academia usa estrellas propias. Las cuatro canchas están disponibles para partidos normales. Mi Titán usa las victorias antiguas para la bienvenida y remunera los partidos que cuentan. Se mantienen estas tres reglas.

## Decisiones de producto

- De las [actualizaciones de Archero](https://apps.apple.com/td/app/archero/id1453651052?platform=ipad) se toma la posibilidad de prolongar la ruta por capítulos. Los jefes exigen aprender a jugar contra un estilo. El catálogo local permite añadir capítulos en la siguiente versión de la app.
- En [Tennis Clash](https://wildlifestudios.com/games/tennis-clash/news/welcome-tours-13-14/) los destinos y trofeos permiten extender el recorrido conservando el acceso. Aquí cada copa es un logro permanente. Nunca se gasta ni se pierde. La victoria ante el campeón es imprescindible aunque ya se haya alcanzado el umbral.
- La separación de torneos y objetivos de dominio del [modo Carrera de PGA Tour](https://www.ea.com/games/ea-sports-pga-tour/pga-tour/news/ea-sports-pga-tour-career-mode-deep-dive) inspira dos finales para cada destino. El trofeo se gana al derrotar al campeón. El dominio se alcanza con todas las copas. Se puede viajar antes de dominar.
- Se conservan Chile, el tramo binacional de Los Andes y los dos torneos de California. Los Ángeles continúa como gran final a dos juegos ganados. Egipto amplía el circuito con rivales y desafíos bilingües propios. Otra variante permanente puede repetir perfiles con IDs nuevos. Un evento temporal necesitaría definir qué pasa con sus copas y accesos antes de sacarlo del catálogo.
- El nivel y el estilo se eligen antes del partido. La precisión de campeones y subjefes y las personalidades existentes ajustan ruido de ejecución y decisiones. El cansancio, el desplazamiento, los controles, la física, los relojes y el contacto conservan su contrato. El consejo del rival se basa en su perfil. No se premia provocar derrotas, alargar a propósito los juegos ni ceder puntos.
- Un partido computable exige el mismo filtro del HUD que usan los récords, la etapa efectivamente lanzada y un marcador cerrado. Se suman los puntos concedidos de todos los juegos. Perfectos y voleas se leen de golpes aplicados. Dos paredes requiere ganar el punto con ese último golpe. Drive y revés usan el recuento por lado del director. Todas las copas requieren ganar en esa misma partida. En la revancha solo se agregan los objetivos pendientes.
- Se usa JSON en Resources por su facilidad de revisión, simulación y validación. La partida se identifica por ID estable del destino y de la etapa, con tres lugares permanentes para las copas. Se guardan los ID de los objetivos secundarios cumplidos. Retocar una meta no revoca una copa ni permite otra en la misma posición. La versión del formato guardado es distinta de la del contenido. El texto desconocido o dañado queda intacto y se avisa en pantalla.
- La clave nueva `sc.worldTour.v1` se guarda antes de actualizar el prefijo de victorias compatible en `sc.career.camino`. Al importar v1–v4 se preservan títulos y la etapa abierta, se atribuye una copa por victoria acreditada y se fija el descuento de migración de la [guía de contenido](2026-12-25-world-tour-content.md). Un campeón anterior de Los Ángeles entra directamente en Egipto. No se otorgan premios de partido al migrar.

## Entregas verificables

| Tramo | Aceptación | Verificación |
|---|---|---|
| WT0 | Se identifican versiones, dependencias y límites del cambio | Auditoría anterior y [ruta detallada](2026-12-25-world-tour-content.md) |
| WT1 | Cada etapa apunta a un perfil y metas válidos. Las puertas son alcanzables | WorldTourCatalogTests y validador del editor |
| WT2 | Las copas requieren victoria, no se duplican y las puertas exigen el campeón | WorldTourProgressTests |
| WT3 | Las personalidades y formatos llegan a la pista. La semifinal ya no usa Difícil | WorldTourCatalogTests, ZMatchIntroCareerTests y ZRivalPersonaTests |
| WT4 | Ruta vertical legible en ambos idiomas. Arrastrar no inicia el partido | ZCareerExpansionLayoutTests, ZCareerScoutTests y ZTouchTargetTests |
| WT5 | El resultado separa lo ganado de lo pendiente. La revancha no borra el historial | ZWorldTourTests, ZCareerRecordTests y ZCareerRestartTests |
| WT6 | Todas las versiones conservan victorias y accesos, sin sobrescribir datos ilegibles | WorldTourProgressTests y ZGuidedRallyFlowTests |
| WT7 | La misma partida pasa de cuatro a cinco destinos y sobrevive a insertar una etapa en Chile | WorldTourCatalogTests y ZWorldTourTests |
| WT8 | Simulación reproducible, regresión de Unity, exportaciones locales y revisión de capturas | [Balance](../../validation/2026-12-25-world-tour-balance.md) e informe de entrega |

## Validación física pendiente

Probar en iPhone una actualización con partida antigua, una sesión nueva y una reanudación tras cerrar la app. Comprobar con el pulgar el desplazamiento y la selección, el contraste de las tres copas y la convivencia con la repetición y los premios de partido. Recoger intentos, abandono, duración y acciones de `world-tour` (ID de etapa, máscara de copas nuevas y total) en los saltos 4→5, 11→12 y 19→20. Verificar coste de apertura, memoria, temperatura y p95 de cuadro durante el partido. La sesión del editor no acredita el rendimiento del teléfono.
