# Rivales con personalidad: jefes de capítulo (incremento 1)

22 dic 2026. Base `main` `bea9ff95`, rama `claude/project-thread-u1ve65`.

**Autoría y estado.** Pedido de Rafael del 22 dic a las 07:38 (Chile): «Evalúa como candidata principal Rivales con personalidad + jefes especiales: estilos tácticos diferenciados, debilidades explotables, comportamientos propios y encuentros memorables». La elección de la iniciativa, el diseño y los valores de esta spec son **DELEGADA a Claude** (Opus), como product lead. Escribió e implementó Claude (Opus; esa sesión no tenía Sonnet). La spec general, con avisos, subjefes y gestos, es [jefes con personalidad](2026-12-22-jefes-personalidad.md). Sin revisión independiente todavía: la revisión de Claude sobre su propio trabajo no es independiente (AGENTS §2).

## 1. Problema

Los jefes del Camino ya tienen nombre, frase, retrato y presentación, pero en la cancha juegan igual que cualquier rival de su estilo: `CareerStage.Difficulty` solo les baja el ruido de apuntado y potencia (`BossFactors`). Santi Tongoy dice «Déjame la T, chico» y juega como cualquier «Completo». El consejo de la etapa («De todo un poco: mantenlo detrás de la T») no tiene una conducta propia detrás que lo haga verdad.

## 2. Qué cambia

Cada jefe de capítulo (etapas 4, 8, 12 y 16) recibe una **personalidad**: una capa sobre los pesos de decisión de su estilo (`RivalStyle`), con un modo que cambia según el partido. La personalidad se diseña para que el consejo ya aprobado de la etapa (spec 2026-12-15-linea-rival-etapa) sea la forma de ganarle. Las frases y los consejos no cambian.

| Etapa | Jefe | Frase (ya existe) | Consejo (ya existe) | Conducta | Modo |
|---|---|---|---|---|---|
| 4 | Santi Tongoy | «Déjame la T, chico» | «De todo un poco: mantenlo detrás de la T.» | **Dueño de la T**: espera sobre la T y busca la volea. Sacado de la T es un «Completo» normal. | **En racha** tras ganar 2 puntos seguidos: más volea y más ataque desde adelante. |
| 8 | Cote Errázuriz | «Ese globo se queda corto.» | «Delante de la T suele atacar: tenlo al fondo.» | **Atacante de adelante**: desde delante de la T ataca mucho (dejada y golpe bajo); desde el fondo juega largo. | **Al todo o nada** cuando va 2 o más abajo: arriesga más, también desde atrás. |
| 12 | Nate Holloway | «Antes de Los Ángeles, estoy yo.» | «Sin punto débil: varía alto, bajo y largo.» | **El lector**: si le juegas siempre al fondo, lo lee: te espera más atrás, no se apura y responde largo. Si varías, es un «Completo» normal. | **Leyéndote** cuando su lectura de tu profundidad llega a 0,75. |
| 16 | Lucho Paredes | «Esta noche, cada rincón es mío.» | «Más adelantado, más ataca: juega alto y largo.» | **El campeón**: busca los rincones y ataca más cuanto más adelante pega. Cambia de plan en cada game de la final. | Game 1 **Paciente**, game 2 **Al ataque**, game 3 **Decisivo**; en su bola de game, **Seguro** (menos riesgo). |

Santi Tongoy es una persona real que dio su permiso para el nombre (registro del canal, 19 dic). Su personalidad es solo táctica; nada en ella habla de su carácter. Los otros nombres son inventados.

## 3. Reglas que no se tocan

- La personalidad cambia **solo cómo elige** el rival (pesos de `RivalStyle`), igual que un estilo (spec 2026-11-19, §11.2): nunca el ruido, el alcance, la física, las reglas, el timing ni lo que el rival sabe. El ruido de jefe sigue siendo `CareerStage.Difficulty`.
- `RallyParams` no gana ni pierde campos: su hash `188e3c238238` (AGENTS §5) queda igual. Los valores de las personalidades viven en `RivalPersona`, fuera del catálogo de parámetros.
- Los rivales de «Jugar», del Reto, del desafío diario, de las prácticas, las etapas que no son jefe de capítulo y los subjefes (3, 7, 11 y 15) deciden exactamente como hoy. Los subjefes reciben su personalidad en el incremento 3.
- Sin cambios de física, solver, `DefaultPreset.json`, SimulationKey, cansancio, timing ni contrato de contacto (AGENTS §4).

## 4. Diseño técnico

- `Core/Rally/RivalPersona.cs`: `RivalPersonaId`, `RivalPersonaMode`, `PersonaSituation` (marcador del game, games, rachas, bola de game y la lectura de profundidad del rival) y `RivalPersona` con `For(CareerStage)`, `Mode(situation)` y `Apply(style, situation)`. Funciones puras.
- `RivalAi`: nuevo constructor que recibe un `RivalStyle` ya armado. El constructor de hoy delega en él con `RivalStyle.For`, así que decide igual.
- `RallyDirector.BeginPoint`: en un jefe de capítulo arma el estilo con la personalidad y el marcador de ese punto. Expone `PersonaId` y `PersonaMode` (para los avisos del incremento 2) y lleva las rachas de puntos seguidos.

## 5. Criterios de aceptación

EditMode (`RivalPersonaTests`):

1. `new RallyParams().Hash` sigue en `188e3c238238`.
2. Solo las etapas 4, 8, 12 y 16 tienen personalidad; las demás, `null`.
3. El constructor nuevo de `RivalAi` con `RivalStyle.For(p, id)` decide exactamente como el de hoy (mismas 400 decisiones, mismos sorteos).
4. Ninguna personalidad cambia el estilo base (`Style.Id`) ni produce pesos no finitos.
5. Santi: espera más cerca de la T que el «Completo» y, con una volea disponible, la elige más (al menos +15 pp). En racha, aún más que en su modo base.
6. Cote: con el contacto delante de la T, ataca más que el «Completo» (al menos +10 pp); con el contacto al fondo, no más de 5 pp sobre el «Completo». Al todo o nada, ataca más desde el fondo que en su modo base.
7. Nate: con lectura 0,75 o más pasa a «Leyéndote». Desde la esquina del fondo ataca como mucho 5 pp más que en su modo base. *(Cambiado por Rafael el 22 dic: antes exigía atacar al menos 10 pp más, con dos paredes. [Registro](../../reviews/2026-11-18-po-approvals.md#22-dic-2026--nate-sin-la-exigencia-de-dos-paredes).)*
   - **7 bis** (agregado el 22 dic). Leyéndote, espera entre 0,3 y 0,6 m más atrás que el «Completo», sin más dejadas. Si varías, sus pesos son exactamente los del «Completo».
   - **7 ter** (agregado el 22 dic, a pedido de Rafael; fijado antes de elegir valores). Leyéndote, desde media pista juega largo al menos 10 pp más que en su modo base.
   - **7 quater** (agregado el 22 dic). Leyéndote, no defiende por falta de tiempo y, tras una corta suya, vuelve a su espera en vez de correr a la T.
8. Lucho: el modo sigue al game (1 Paciente, 2 Al ataque, 3 Decisivo) y su bola de game manda («Seguro»); en el game 2 ataca más que en el 1. «Decisivo» son sus pesos base, a propósito: el campeón tal como es.
9. Los modos dependen solo de la situación (misma situación, mismo modo) y respetan las prioridades de §2.

10. (PlayMode, `ZRivalPersonaTests`) Al empezar la etapa 4, el rival del partido tiene la personalidad de Santi y su estilo espera a 0 m detrás de la T. En una etapa normal (la 1), no hay personalidad.
11. (EditMode, `PersonaRuns`) Tras 2 puntos seguidos del rival, el modo de Santi es «En racha», y vuelve al base cuando el humano gana un punto; un punto sin ganador no cambia las rachas.

Experimento (no es regresión, `RivalPersonaExperiment`, `[Explicit]`):

12. Puntos que gana el novato (`NewcomerBot`, σ 90 ms) contra cada jefe con y sin personalidad, 200 partidos por celda, semillas fijas. Banda que fijo antes de medir: la personalidad mueve los puntos del novato **como mucho 8 pp** respecto al mismo jefe sin personalidad. Fuera de la banda, se registra y se lleva a calibración (incremento 3); no se ajusta para pasar.
13. Debilidad: un bot que sigue el consejo de la etapa gana más puntos contra el jefe con personalidad que un bot que no lo sigue (diferencia positiva). Se informa la cifra; no es una puerta.

## 6. Cómo probarlo en el iPhone

Camino a Los Ángeles, etapa 4 (Santi). Con la build de esta rama:

- Santi debe verse plantado sobre la T entre golpes y cortando de volea las pelotas a media altura.
- Globos altos y largos lo sacan de la T; ahí debería fallar más.
- Si te gana 2 puntos seguidos, debería volear y atacar aún más.

Para jugar las etapas 8, 12 y 16 sin ganar las anteriores, usar el panel DEV o un avance sembrado.

## 7. Riesgos

- **Dificultad de los jefes.** Cambiar cómo eligen cambia lo fuerte que son. El experimento del criterio 12 lo mide; la banda de ±8 pp es mía (delegada). La calibración fina va en el incremento 3.
- **Choque con ramas del Mac.** La intro «VS» toca la placa «vs» y la presentación. Este incremento no toca la interfaz.
- **Sin Unity en la sesión que escribió esto.** Los RED y GREEN se corren en el Mac de Rafael (§8).

## 8. Puertas

En el Mac, con el lock de Unity (AGENTS §3):

1. RED: `git checkout <commit de los tests>` y `scripts/test.sh editmode RivalPersona` (debe fallar por aserción: el commit trae el esqueleto sin conducta).
2. GREEN: `git checkout <head>`, `scripts/test.sh editmode` y `scripts/test.sh playmode` completos.
3. Experimento: `scripts/test.sh editmode RivalPersonaExperiment` con la categoría `Experiments` (como el resto de experimentos).
4. No toca timing, gesto ni contrato: AutoQA no es obligatorio (AGENTS §3).
