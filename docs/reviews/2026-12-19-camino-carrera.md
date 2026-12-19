# Camino a Los Ángeles · carrera en borrador

19 dic 2026 · `feat/camino-carrera` desde `main` en `65102706`. Autoría de spec, código y pruebas de Codex (`gpt-6.3-astra`, high). Autocomprobación **no independiente**. Revisión cruzada pendiente.

**Decisión DELEGADA a Claude**, product lead, de avanzar con la carrera. Rafa dijo a las 08:54 de Chile «Podríamos avanzar en alguna de las ideas con Astra pero que sea más ambicioso. O bien varios de los pendientes. Vamos viendo una idea. Tú lo orquestas» y a las 09:04 «Recuerda bien los modelos al orquestarlo en astra». El encargo limita la excepción de Astra y del 60 % semanal a tres agentes hasta el reinicio de hoy, aproximadamente a las 21:00 de Chile. Se mantiene el límite de 5 h. No se lanzaron subagentes.

## Alcance inicial · ocho etapas

- Las ocho etapas se agrupan en Chile, Sudamérica y Los Ángeles. Barrio, Cobre y Noche conservan sus gradas y mezcla. La participación del público crece por etapa. Cada victoria nueva deja una estrella local. Se lee `1:N` y se migra en la siguiente victoria sin perder etapas. Se conserva el reinicio confirmado.
- Pancho, Cote y Lucho, rivales ficticios de las etapas 3, 6 y 8, tienen retratos vectoriales de brazos cruzados y fichas ES/EN de 4 s que se saltan con un toque. Se reduce la dispersión de puntería y potencia de su nivel un 15 %, 20 % y 25 % respectivamente. Queda por medir el efecto en juego.
- La final exige ganar dos parciales, con la misma meta y margen. Hay copa al ganar. La revancha va directa. Se omite compartir retos de jefe porque el código no representa sus ventajas ni la serie. El récord de margen usa los puntos del parcial decisivo y el resultado muestra parciales.
- Sin servidor ni datos personales. Data Not Collected, zonas protegidas, hashes de §5 y build 2131 sin cambios. Sin acciones de Apple, distribución ni fusión.

## Evidencia inicial

[Spec](../superpowers/specs/2026-12-19-camino-carrera.md) · [Evidencia y filtros](../validation/2026-12-19-camino-carrera.md). RED guardado antes de implementar, 10 fallos por aserción en `5933ac1b`. GREEN filtrado sobre `05be41e1`, 190/190 en EditMode con XML nuevo, sin errores CS, omisiones ni repeticiones.

## Ronda 2 · 19 dic · ocho etapas

Decisión **DELEGADA a Claude** con la autorización de Rafa a las 09:48 de Chile «Dale con eso» y la misma excepción temporal. Codex implementó el arnés y los ajustes y realizó la comprobación visual **no independiente**. Se equilibró la frase de Lucho, se retiraron los rombos parcialmente tapados y se redujo la repetición del nombre de la ciudad en la copa. El primer intento de compilar el arnés quedó sin XML por un import faltante. Tras el RED de presentación, EditMode filtrado dio 118/118 en `d0f352f3`. La escena usa un marcador preparado para mostrar el tercer parcial y la victoria 2–1. Build 2131 intacta. Siguen aplazados PlayMode completo, AutoQA, check-release y revisión cruzada.

## Reanudación · once etapas

Decisión **DELEGADA a Claude**. Codex G incorporó los tres subjefes y la migración de partidas en la ronda 3. Esta comprobación de Codex es **no independiente**. La revisión anterior corresponde a `a6d41d52`. Los jefes de Chile, Sudamérica y Los Ángeles son ahora Santi Tongoy, Cote Errázuriz y Lucho Paredes en las etapas 4, 8 y 11. La [galería anterior](https://github.com/rafaallendes-boop/squash-clash/pull/257#issuecomment-7867467065) documenta las ocho etapas.

El EditMode completo de `3be23863` se interrumpió durante el corte de cuota. Se descartó el XML anterior y no se repitió la corrida. Tras la renovación se retomó la captura gráfica puntual con el mismo código de juego en `5632c083`. La escena Main abrió los jefes desde partidas antiguas. El arnés preparó el tercer parcial con 1–1 en la serie y 3–2 en puntos y cerró la final 2–1. La copa mostró 11 de 11 estrellas. El área segura del teléfono es simulada.
