# Camino a Lima

11 dic 2026. Modo de progresión. Base `main` `1444760`, rama `feat/camino-a-lima`.

**Estado:** encargo del product lead. Las decisiones que no venían en el encargo quedan marcadas **DELEGADA a Claude** (§2 de AGENTS, delegación del 10 dic). Implementó Claude (subagente), así que su revisión no es independiente; falta la revisión cruzada de Codex y las puertas en el Mac del PO (EditMode, PlayMode, check-release). No toca timing, gesto ni contrato, así que no corre AutoQA.

## 1. Qué es

Una escalera de 8 partidos contra rivales inventados, desde el club hasta la final en Lima. Cada etapa fija el estilo del rival (`RivalStyleId`) y su nivel (`AiLevel`): Fácil en las etapas 1–3, Media en 4–6 y Difícil en 7–8, mezclando estilos.

- La etapa 1 parte abierta. Ganar el partido de una etapa abre la siguiente.
- Perder no cambia nada. Se puede repetir cualquier etapa abierta o ganada.
- Ganar la etapa 8 completa el camino: «¡Campeón en Lima!».
- El progreso se guarda en el dispositivo, igual que los récords (`PlayerPrefs`).

## 2. Etapas

Nombres, eventos y ciudades inventados (**DELEGADA a Claude**). No corresponden a personas reales.

| Etapa | Evento | Ciudad | Rival | Estilo | Nivel |
|---|---|---|---|---|---|
| 1 | Liga del barrio | Ñuñoa | Checho Valdivia | Fondista | Fácil |
| 2 | Abierto de verano | Viña del Mar | Nico Araneda | Definidor | Fácil |
| 3 | Copa del Biobío | Concepción | Pancho Sanhueza | Completo | Fácil |
| 4 | Regional Metropolitano | Santiago | Feña Riquelme | Definidor | Media |
| 5 | Abierto de Cuyo | Mendoza | Facu Giménez | Fondista | Media |
| 6 | Nacional | Santiago | Cote Errázuriz | Completo | Media |
| 7 | Semifinal sudamericana | Lima | Juanca Villacís | Definidor | Difícil |
| 8 | Final sudamericana | Lima | Lucho Paredes | Completo | Difícil |

Dos etapas seguidas nunca repiten estilo y cada tramo de nivel tiene al menos dos estilos (**DELEGADA a Claude**; lo fija un test).

## 3. Núcleo (`Core/Rally/CareerLadder.cs`)

- Como las etapas se abren en orden, todo el estado es cuántas etapas seguidas, desde la primera, están ganadas (`Won`). Una etapa está abierta si su índice es menor o igual a `Won`.
- `Record(etapa, ganó)` devuelve qué pasó: `None` (etapa cerrada o inexistente: no cuenta), `Lost`, `StageWon`, `Champion` o `WonAgain`.
- `NextStage`: la primera etapa sin ganar; −1 con el camino completo.
- Formato guardado `"1:<ganadas>"`: versión y etapas ganadas. Si el dato falta, está corrupto, fuera de rango o es de otra versión, se empieza de cero sin excepción (**DELEGADA a Claude**).
- Los textos de la lista, del encabezado y de la tarjeta también están en el núcleo y tienen tests.

Tests: `Tests/EditMode/Rally/CareerLadderTests.cs`, 34 casos (42 tras la revisión, §7). RED por aserción (34/34 fallan con un esbozo que compila) y luego GREEN (34/34), corridos fuera de Unity con el proyecto de verificación del núcleo.

## 4. Runtime

- **Menú.** Entrada «Camino a Lima» justo bajo «Jugar», con el mismo aspecto que «Entrena tu golpe» (**DELEGADA a Claude**: va bajo Jugar porque también es jugar un partido). Se habilita y deshabilita igual que Jugar (`rally.CanStart`).
- **Lista de etapas** (`career-layer`). Sigue el patrón de «Dificultad» y «Tus récords»: título, línea de saque, una línea guía y una placa por etapa con dos líneas (evento · ciudad; rival · estilo · nivel · estado). Una etapa cerrada aparece deshabilitada; la próxima por jugar tiene borde de tinta y las ganadas, el amarillo de la pelota a la izquierda. «Volver» lleva al menú. Sin arte nuevo; solo clases USS nuevas en `Hud.uss`.
- **Empezar.** Tocar una etapa abierta o ganada arranca el partido de inmediato, sin una pantalla intermedia (**DELEGADA a Claude**). Usa el mismo `StartMatch` que Jugar, con el nivel de la etapa y su estilo. El estilo pasa por `rally.StyleOverride` solo durante esa llamada y después se restaura, así que el override DEV no cambia. El nivel guardado de «Dificultad» tampoco cambia. Si el tutorial no se ha visto, se muestra primero, igual que con Jugar, y al terminarlo empieza la etapa.
- **Resultado.** La tarjeta final pide a `FirstRunFlow.CareerResult` una línea, que va bajo la de récords (`match-result-career`, mismo estilo). Cuenta solo si el partido cuenta para los récords (partido del menú que el piloto automático nunca jugó) y si el rival sigue teniendo el nivel y el estilo de la etapa. «Revancha» repite la misma etapa y también cuenta (**DELEGADA a Claude**). Ejemplos: «¡Etapa 3 superada! Se abre la etapa 4: Regional Metropolitano.», «¡Campeón en Lima!», «Camino a Lima · Etapa 3: vuelve a intentarlo.».
- **Récords.** Un partido del camino también cuenta para «Tus récords», con el nivel de la etapa (**DELEGADA a Claude**).
- **Guardado.** `CareerProgress` guarda el texto del núcleo en `sc.career.camino`. En el panel DEV, «Récords personales», hay un botón «Borrar Camino a Lima».
- **Métricas.** `menu`/`career`/`open`, los toques (`career-stage-N`, `career-back`) y, al terminar, `career`/`stage-N-<resultado>`.

## 5. Sin tocar

Física, solver, `DefaultPreset.json`, SimulationKey, timing, contrato de contacto, reloj y `RallyParams`. No cambia ningún hash de §5.

## 6. Pendiente de verificar en Unity

Nada de Runtime se compiló ni se probó aquí. Hay que revisar:

- que el menú siga entrando en el SE (375×667) en DEV con un botón más (estimado: ~720 de 765 u);
- que la lista de 8 etapas entre en el SE y en el Mini;
- que la tarjeta compacta del SE tenga espacio para la línea extra en un partido del camino.

## 7. Cambios tras la revisión cruzada (11 dic)

Sobre el [comentario de Codex en #190](https://github.com/rafaallendes-boop/squash-clash/pull/190#issuecomment-7632597015):

- **Punto 6.** Al terminar una etapa (menú, fin del modo o un nuevo inicio), `rally.Level` vuelve al nivel elegido en «Dificultad». Antes, salir a «Práctica» y pulsar «Partido» en DEV jugaba con el nivel de la última etapa. Es Runtime: no se compiló ni se probó aquí, y falta un test de PlayMode.
- **Punto 7.** `Parse` acepta solo dígitos ASCII tras la versión, así que `"1:3\0"` empieza una escalera nueva. En la etapa 8 la guía dice «Etapa 8 de 8. Gana la final para ser campeón en Lima.» en vez de prometer una etapa siguiente. RED por aserción (3 casos) y luego GREEN.
- **Punto 8.** Tests nuevos con la tabla de §2 y los textos de la lista y de la tarjeta escritos literalmente. Pasan desde el principio: no había un error, sino una cobertura débil. Los tests anteriores no se cambiaron; reescribir sus aserciones necesita el sí del PO.
- **Punto 1.** El roadmap ya enlaza #190 en vez de «sin PR». `AGENTS.md` no se toca: la entrada ya está en `main` (#194).
- **Punto 3** (el límite de `SafeAreaLayout`): ya está corregido en #196.
- Arnés del núcleo fuera de Unity: 488 pases; fallan solo los 4 hashes conocidos del arnés.

## 8. «Camino a Los Ángeles», «Siguiente etapa» y «Empezar de nuevo» (13 dic)

13 dic 2026. Base `integration/quiet-live` @ `a23301a7`, rama `feat/road-to-la`. Implementó un subagente de Claude (Sonnet); la revisión de Claude (Opus) **no es independiente**. Ya no se usa Codex. Pedido de Rafael, literal: «mejoraría el camino a lima: Que sea camino a Los Ángeles 2028 (olimpiadas) y que al finalizar los partidos puedas continuar con el siguiente desafío (tenía que volver atrás y presionar nuevamente). Además la opción de volver a empezar.» Todo lo de abajo que no viene en el pedido es **DELEGADA a Claude**.

- **Nombre, sin año (DELEGADA a Claude).** «Camino a Los Ángeles» / «Road to Los Angeles». No lleva «2028», «LA28», «olímpico/Olympic», «Juegos» ni aros: son marcas protegidas y Apple rechaza las apps que las usan sin licencia. Un test recorre todos los textos del juego, en español e inglés, y falla si aparece alguna. Campeón: «¡Campeón en Los Ángeles!» / «Champion in Los Angeles!». Esta sección reemplaza en el nombre lo que dicen §1–§7 sobre Lima.
- **Etapas.** Las filas 1–6 no cambian. Cambian la 7, «Semifinal internacional» / «International Semifinal» (Los Ángeles, Juanca Villacís, Definidor, Difícil), y la 8, «Gran final» / «Grand Final» (Los Ángeles, Lucho Paredes, Completo, Difícil). Siguen cumpliéndose las reglas de estilos de §2.
- **Progreso guardado.** La clave `sc.career.camino` y el formato `1:<ganadas>` no cambian: quien ya ganó etapas no las pierde.
- **«Siguiente etapa»** (`match-result-next-stage`). Sale en la tarjeta de resultado solo si el partido contó para el camino (`CareerResult` dio línea), el jugador ganó y la etapa `índice+1` existe y está abierta (`CareerLadder.HasOpenStageAfter`). Al tocarla arranca esa etapa de inmediato, por el mismo `StartMatch` que la lista (nivel y estilo de la etapa; el override de estilo y el nivel de «Dificultad» se restauran). Es el botón principal de la tarjeta y «Revancha» pasa a secundario. No sale al perder («Revancha» ya repite la etapa), ni tras ganar la final, ni en partidos que no cuentan (Jugar, DEV, demo). Si se gana otra vez una etapa vieja, también ofrece la siguiente.
- **«Empezar de nuevo»** (`career-restart`). Al pie de la lista, junto a «Volver» para que las ocho etapas sigan cabiendo en el SE. Solo se ve con al menos una etapa ganada. El primer toque cambia el pie por la pregunta «¿Borrar tu avance del camino?» con «Sí, empezar de nuevo» (`career-restart-yes`) y «Cancelar» (`career-restart-no`), en la misma pantalla y sin diálogo nativo. «Sí» deja la escalera en 0, la guarda y redibuja la lista; los récords no se tocan. La pregunta no sobrevive a salir de la lista.
- **Métricas.** `career-next-stage-N` (N: etapa que empieza), `career-restart`, `career-restart-yes` y `career-restart-no`, en la pantalla `career`, con el mismo estilo que `career-stage-N`.
- **Menú.** El botón del menú pasa a dos líneas si el nombre no cabe en una (el nombre nuevo es más largo).
- **Tests.** EditMode: tabla, textos literales ES/EN, `HasOpenStageAfter`, `Restart`, compatibilidad del formato guardado y el guardián de marcas. PlayMode: `ZCareerNextStageTests`, `ZCareerRestartTests` y, en `ZCareerLayoutTests`, el pie de la lista (con y sin la pregunta) y la tarjeta con «Siguiente etapa» en los seis teléfonos, en español e inglés. Los tests que fijaban la tabla y los textos de Lima se actualizaron por pedido del PO; ningún umbral ni criterio de otro test cambió.
- **Sin tocar.** Física, solver, `DefaultPreset.json`, SimulationKey, timing, contrato de contacto, reloj y `RallyParams`. No cambia ningún hash de §5 de AGENTS. No corre AutoQA.
- **Fuera de esta rama.** La ficha de App Store (`docs/release/2026-12-11-ficha-lista.md`) sigue diciendo «Camino a Lima»: es del PO y no se tocó. Los documentos de `docs/reviews/` y `docs/history/` conservan el nombre de su fecha.
