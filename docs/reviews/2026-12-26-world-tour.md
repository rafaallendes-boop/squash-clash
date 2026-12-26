# World Tour · Entrega y validación

26 dic 2026 · `codex/world-tour` · base `ce274893` (integración 1.1.0). Diseño, código y pruebas de Codex con revisión de otros agentes de Codex. Revisión no independiente.

## Qué se puede jugar

World Tour sustituye el Camino en el menú. Reúne 20 partidos y 60 copas. Conserva los 16 rivales del Camino. Chile enseña el ritmo, Los Andes exige profundidad, California pide variar el ataque y Los Ángeles decide el título al mejor de tres. Egipto continúa la ruta con cuatro rivales nuevos. Rami Nassar lee el juego profundo en la final de Guiza.

Se necesita vencer al campeón anterior y sumar 8, 17, 26 o 35 copas. Cada partido da hasta tres, por ganar y por cumplir dos metas en una victoria. La tarjeta separa las nuevas en verde lima, las anteriores en dorado y las pendientes en gris. **Copas pendientes** lleva a una etapa ya ganada. Repetir el mismo logro o perder conserva el historial y el acceso.

La migración reconoce los guardados v1–v4. Mantiene victorias y accesos, concede una copa por victoria acreditada y compensa las metas que antes no se medían. Quien ya era campeón de Los Ángeles puede entrar en Egipto. Un guardado ilegible queda intacto y se bloquea su escritura. La prueba de expansión carga cuatro destinos con 48 copas, añade Egipto por JSON y gana tres más sin volver a cobrar la final anterior. Otra inserta una etapa entre dos victorias.

[Diseño y criterios WT0–WT8](../superpowers/specs/2026-12-26-world-tour.md) · [Crear otro destino](../superpowers/specs/2026-12-25-world-tour-content.md) · [Catálogo](../../Assets/SquashClash/Runtime/Resources/WorldTour.json) · [Simulación reproducible](../validation/2026-12-25-world-tour-balance.md)

## Verificación local

Sobre `3cad2f62`, en una única pasada de cada suite completa. [Recuentos, huellas de XML y módulos exportados](../validation/evidence/2026-12-26-world-tour/validacion.json). Los informes completos se conservan localmente en `Logs/evidence/`.

| Control | Resultado |
|---|---|
| Simulación | 10/10 pruebas. Las tablas se reprodujeron con la semilla 20261225 y el catálogo `f8e22334cd8b` |
| PlayMode filtrado y captura | 131/131 y 32 imágenes en ES y EN para SE y Pro simulados |
| EditMode completo | 2.514/2.514, sin omisiones ni inconclusos |
| PlayMode completo | 2.862/2.862, sin omisiones ni inconclusos |
| AutoQA MVP | 102/102 pruebas, 18/18 escenarios, PASS, salida 0, nivel 1 |
| `scripts/check-release.sh` | OK en dev y prod. Exportaciones nuevas de Unity para iOS |

La llamada que abre la ruta en la suite completa tomó 4,746 ms. Las diez reaperturas reutilizaron las mismas filas y conservaron el guardado byte a byte. Mediana de 0,722 ms y máximo de 0,834 ms. Con el filtro, 2,810 ms al abrir y mediana de 0,385 ms al reabrir. Son tiempos de editor sin dibujo de pantalla.

La primera regresión parcial dejó 48 fallos de 371. Se corrigieron altura de nombres, superficie táctil, inercia al arrastrar y la preparación de una final que ahora exige copas. En la prueba de la tarjeta con premio de Mi Titán solo cambió el progreso inicial de World Tour. Se mantuvieron todas las comprobaciones. Otras pruebas reprodujeron el total al retirar etapas, la numeración, la pista para Egipto, el marcador de la captura y la condición para repetir. Las dos ejecuciones tempranas con error de compilación quedaron excluidas de los aprobados.

[Inicio](../validation/evidence/2026-12-26-world-tour/chile.png) · [Copas pendientes](../validation/evidence/2026-12-26-world-tour/repetir.png) · [Resultado](../validation/evidence/2026-12-26-world-tour/resultado.png) · [Egipto](../validation/evidence/2026-12-26-world-tour/egipto.png). Capturas originales de Unity en tamaños simulados. El arnés prepara el marcador y los contadores para probar la tarjeta, por eso la duración de la partida es cero.

## Pendientes

- En la simulación de 1.000 recorridos por perfil, el principiante que mejora tarda una mediana de 52 partidos, el intermedio 33 y el experto 21. Sin aprendizaje, ningún principiante termina en 120 intentos. Observar abandonos, derrotas y duración en las etapas 5, 12 y 20 antes de fijar el balance definitivo.
- En el iPhone falta probar la actualización con partida antigua, cerrar y reabrir, jugar una serie, revisar controles y contraste y medir memoria, temperatura y p95 de cuadro. No se instaló ni se distribuyó ninguna versión.
- La integración futura con Titan Motion necesita conciliar el menú en `FirstRunFlow.cs`. En la comprobación de fusión en memoria con `7ca77afb` fue el único conflicto textual. Mantener la construcción de Inicio de aquella rama y el flujo de campaña de `FirstRunFlow.WorldTour.cs`. En `FirstRunFlow.Home.cs`, cambiar la tarjeta y `PlayNextFromMenu` para consultar la primera etapa abierta sin victoria en `WorldTourStore`, usar el título de World Tour y abrir la ruta si faltan copas. Volver a validar el conjunto integrado. Se mantienen intactos Titan Motion, el funcionamiento de Mi Titán y los contratos protegidos del partido.
