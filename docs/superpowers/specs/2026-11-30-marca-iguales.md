# Marca de iguales 6-6 — rombo mudo junto al marcador

30 nov 2026. Base `main` `1adb5ad`. Solo front. Roles, fusión e instalación según AGENTS §2, §7 y §8. Esta spec no cambia reglas, umbrales ni criterios.

## 1. Contexto y problema

El partido es a 7 con 2 de diferencia y sin tope (`MatchScore.cs:7`, `RallyParams.cs:32`: `MatchTarget=7`, `MatchMargin=2`). Cuando los dos llegan a 6 y siguen empatando (6-6, 7-7, 8-8…) el partido pasa a una fase que en una cancha real se siente distinta: nadie puede cerrar con el próximo punto, hay que ganar dos seguidos o seguir empatando. Hoy el marcador no la distingue de un 3-3.

- El marcador es la fila `rally-score` (`RallyHud.cs:101-107`; estilos `Hud.uss:89-129`, dígitos en `.sc-score-points`, `Hud.uss:105-115`).
- El único aviso de cierre es «Match ball» en la llamada del árbitro (`RefereeCall.cs:14`), y por diseño **6-6 no es match ball** (`RefereeCallTests.cs:38`; tampoco 7-7, `:41`).
- El tutorial explica la regla con texto (`FirstRunFlow.cs:54`, «Partido a {0}, con {1} de ventaja»). Ese texto queda como está.

Lo que falta es una señal visual, silenciosa y mínima: un rombo junto al marcador que diga «aquí se juega a 2 de diferencia».

## 2. Alcance y fuera de alcance

**Alcance (solo front):**

- Un rombo **mudo, sin texto**, junto al marcador, mientras dure la fase de iguales (§3).
- Un predicado en `MatchScore` para decidir la fase (§4), con pruebas.
- Pruebas nuevas de la fase, de la visibilidad por modo y del área segura en los perfiles de `ZDeviceLayoutTests`.

**Fuera de alcance / prohibido:**

- No se tocan `MatchTarget`, `MatchMargin`, umbrales, N2, `RallyParams`, física, IA ni el texto del tutorial. Hashes de AGENTS §5 sin cambios.
- Nunca la palabra «ventaja» en la UI, ni texto nuevo en pantalla (el rombo no lleva etiqueta, tooltip ni texto oculto).
- Los tests existentes no se editan; solo se agregan.
- Sonido, vibración, animación de entrada y cambios de la llamada del árbitro (sigue sin decir nada en 6-6).

## 3. La fase, en términos de puntajes

Sea `T = Target` (7), `M = Margin` (2), `h` y `r` los puntos de cada uno. **El rombo se muestra si y solo si:**

`h == r` **y** `h ≥ T−1` **y** el partido no terminó **y** no hay match ball.

Con el partido real (T=7, M=2) eso es: **6-6, 7-7, 8-8, 9-9…**, sin tope.

| Marcador | ¿Rombo? | Por qué |
|---|---|---|
| 0-0 … 5-5, 5-6, 6-5 | No | Aún no llegaron ambos a 6 / no están empatados |
| **6-6** | **Sí** | Empate con ambos en 6 |
| 7-6, 6-7 | No | Match ball (un punto cierra, `MatchScore.cs:20`) |
| **7-7** | **Sí** | Empate, nadie cierra con el próximo punto |
| 8-7, 7-8 | No | Match ball |
| 9-7, 7-9 | No | Terminó (`Finished`, `MatchScore.cs:16`) |
| **8-8** | **Sí** | Empate en la fase |
| 9-8, 8-9 | No | Match ball |
| 6-4, 4-6, 7-5 | No | No están empatados; 7-5 además terminó |

Detalle: en 7-6 hay match ball, así que el rombo se oculta y reaparece si el rival empata 7-7. Se ve, por tanto, **encendido en los empates y apagado en cada ventaja de un punto**: es la señal de «el próximo punto no cierra».

La condición `h ≥ T−1` se escribe con el objetivo del partido, no con un 6 fijo, igual que `MatchBall` usa el objetivo y el margen del partido (`RefereeCallTests.cs:46-51`). La cláusula «sin match ball» no cambia el resultado con M=2, pero evita un falso positivo con M=1 (donde el empate en T−1 sí es match ball).

## 4. El predicado en `MatchScore.cs`

**Sí hace falta**, por tres razones: la regla ya vive junto a `MatchBall` y `Finished` (`MatchScore.cs:16-21`) y comparte `target`/`margin`; así el HUD no repite números mágicos (6 y 7); y es testeable en EditMode sin Unity ni UI.

Propuesta (nombre e idioma de código en inglés):

```csharp
// True when both players have reached target-1, the game is tied and no point can close it: it is played by margin.
public bool TiedAtTarget=>!Finished&&!MatchBall&&Human==Rival&&Human>=target-1;
```

Es una propiedad de solo lectura, sin estado nuevo; no cambia `Finished`, `MatchBall`, `PointWon` ni la rotación de saque. Si el nombre no gusta, se cambia antes del commit rojo.

## 5. Dónde se ve y dónde no, según el código

El rombo es un hijo de `rally-score`; hereda que la fila se muestra solo con `rally.Active` (`RallyHud.cs:494`).

| Modo | `rally.Match` | Rombo |
|---|---|---|
| Partido desde el menú (`FirstRunFlow.StartMatch`, `FirstRunFlow.cs:491-497`) | Existe | Sí, en la fase de §3 |
| «Partido» DEV (`rally-match`, `RallyHud.cs:115,386`) y demo/autopilot | Existe (`RallyDirector.StartMatch`, `:146-151`) | Sí, igual que el menú: es el mismo `MatchScore` |
| Revancha (`Rematch`, `RallyDirector.cs:239`; botones en `RallyHud.cs:118,135`) | Nuevo `MatchScore` en 0-0 (`NewMatch`, `:159`) | Oculto al instante; reaparece solo si el nuevo partido llega a 6-6 |
| «Rally» DEV (`StartMode`, `RallyDirector.cs:138-143`) | `null` (`:142`) | **Nunca**: no hay objetivo ni margen, así que no hay fase. El HUD trata `Match==null` como falso |
| Práctica (`rally.Active==false`) | — | Oculto: la fila `rally-score` está en `display:none` |
| Pausa del jugador | Existe | El rombo sigue el marcador; no se anima ni se oculta por pausar |
| Fin del partido (`MatchOver`, tarjeta de resultado) | `Finished` | Oculto (`TiedAtTarget` es falso al terminar) |

Se decide en el mismo `Refresh` que ya actualiza los dígitos (`RallyHud.cs:568-569`), con `rally.Match.TiedAtTarget`, y se cachea el último valor para no tocar el estilo en cada cuadro (el HUD se refresca por cuadro; mismo patrón que `serveShown`).

El marcador cambia al terminar el punto, antes del banner (`RallyDirector.cs:599-602`), así que el rombo aparece o desaparece junto con el dígito, no después.

## 6. Dirección visual (elecciones menores, dentro de tokens existentes)

- **Forma:** cuadrado de 8×8 px girado 45° (`rotate: 45deg`), sin borde, sin sombra, sin texto.
- **Color:** `var(--dot)`, el mismo token del punto de saque (`Hud.uss:129`) para quedar dentro de la paleta existente. Si en el iPhone compite con el punto de saque, es una pregunta abierta (§12).
- **Ubicación (corregida el 30 nov, 17:55):** hijo absoluto de `rally-score`, **centrado en horizontal sobre el guion `–` y justo encima de su caja**, sin tocarla (`left`/`top` los calcula `RallyHud.PlaceTie` desde el layout del guion; 0,25 px de aire para el redondeo a píxel). **No participa del flujo**: ni los dígitos, ni los nombres, ni las energías se mueven al aparecer o desaparecer (criterio 9). Literal de Rafael, 30 nov 2026 17:55 (Chile): «Sí, el rombo centrado encima del guion, midiendo antes que quepa, sin cambiar tamaño ni márgenes; si pasa los gates, fusionen e instalen». *Por qué:* esto reemplaza la primera ubicación (extremo derecho, `left:100%`). Sobre el guion la caja de la etiqueta (15×28 px) ocupa casi todo el alto de la fila, pero **encima de la fila** hay una franja libre. Medido a 6-6 en los cuatro perfiles, con el DEV abierto y cerrado: la caja girada del rombo (11,31 px; hasta 11,41 con el redondeo) sobresale ~7,3 px por encima de `rally-score` y queda a 0,6–1,2 px del contenedor de la línea de versión que está arriba (2,6–3,5 px del texto), sin tocar el header, el `boot-header` ni nada más. Se descartó hacerlo hijo del guion: un hijo anula la medida de texto de la etiqueta y la encoge. Tamaño (8 px) y color (`--dot`) sin cambios.
- **Sin animación** de entrada ni de salida: aparece y desaparece junto con el dígito.
- `pickingMode=Ignore`, como el resto de la fila. No debe capturar toques (el gesto ya filtra por nombre, `GesturePreview.OverUi`).
- Nombre del elemento: `rally-score-tie`.

## 7. Criterios de aceptación (numerados y verificables)

**Predicado** (EditMode, sin UI; objetivo 7, margen 2):

1. `TiedAtTarget` es verdadero en **6-6, 7-7, 8-8 y 9-9**, jugados en cualquier orden de puntos.
2. Es falso en **0-0, 5-5, 5-6, 6-5, 6-7, 7-6, 8-7, 7-8, 9-8, 9-7, 7-9, 6-4, 4-6, 7-5**. En particular, en 7-6 y 8-7 (match ball) y en 9-7 (terminó).
3. Para un partido con otro objetivo y margen (11 por 2) es verdadero en 10-10 y 11-11 y falso en 6-6 y en 11-10. Nunca hay 6 fijo.
4. `Finished`, `MatchBall`, `Winner`, `Server` y `Box` dan lo mismo que antes en todos los marcadores anteriores (los tests existentes siguen verdes).

**Visibilidad** (PlayMode):

5. En un partido desde el menú, `rally-score-tie` está **oculto en 5-6** y **visible en 6-6**; oculto en 7-6; visible en 7-7; oculto en 8-7; visible en 8-8; oculto en 9-7 con la tarjeta de resultado.
6. «Rally» DEV (`StartMode`, sin `Match`) con 6-6 en los contadores: rombo oculto. Práctica: la fila entera está oculta.
7. Tras «Revancha» desde 6-6, el rombo queda oculto en el mismo `Refresh` y el marcador vuelve a 0-0.
8. El elemento no tiene texto (`Label` vacío o no es `TextElement`), y ningún texto de la fila contiene «ventaja».

**Layout** (PlayMode, los cuatro perfiles de `ZDeviceFixture.Phones`, `ZDeviceFixture.cs:30`):

9. Con el rombo visible, **ningún elemento de la fila `rally-score` cambia de `worldBound`** respecto a cuando está oculto (diferencia ≤ 0,5 px).
10. El `worldBound` del rombo queda dentro del área segura (`Safe`, `ZDeviceFixture.cs:115`) y **no se superpone** con los dos dígitos, el guion, los nombres, las energías ni los puntos de saque.
11. Con el panel DEV cerrado y con el DEV abierto, y con el rombo visible, `AssertFits("boot-header")` (`ZDeviceFixture.cs:125`) sigue pasando.

**Reglas:**

12. Sin cambios en los hashes de AGENTS §5 (`RallyParams`, defaults, `SimulationKey`) ni en `MatchTarget`/`MatchMargin`: la suite existente lo comprueba.
13. Cero apariciones de «ventaja» en texto nuevo; cero cadenas nuevas en pantalla.
14. **Ubicación sobre el guion** (aprobada el 30 nov 17:55; PlayMode, cuatro perfiles, DEV abierto y cerrado, rombo visible): el centro horizontal de la caja del rombo dista **≤ 0,5 px** del centro de la caja del guion; la caja del rombo queda **por encima** de la caja del guion (`yMax ≤ yMin del guion + 0,01 px`, sin solaparla); y ningún elemento visible que no sea ancestro del rombo toca su caja (holgura ≥ −0,01 px, es decir, sin solape). Los criterios 9 y 10 siguen igual.

## 8. Qué se prueba sin iPhone

- **EditMode (nuevo, archivo propio, p. ej. `Rally/MatchScoreTiedTests.cs`):** criterios 1-4.
- **PlayMode (nuevo, archivo propio, p. ej. `ZMarcaIgualesTests.cs`, sobre `ZDeviceFixture`):** criterios 5-11 y 14. Para llegar a un marcador concreto sin depender de una semilla, el test juega los puntos con `rally.Match.PointWon(...)` (público) y fija `HumanPoints`/`RivalPoints` del director por reflexión, solo en el test. Alternativa si eso resultara frágil: pasar por `Rematch` y empujar puntos reales con el autopilot; se decide en la fase roja y se anota.
- **Layout:** en los cuatro perfiles (SE 750×1334, Mini 1125×2436, Pro 1206×2622, ProMax 1290×2796).
- **AutoQA:** AGENTS §3 lo exige solo si el cambio toca timing, gesto o contrato; este no. Se corre igual (`scripts/autoqa.sh mvp`, PASS/0/nivel 1) porque el encargo lo pide como puerta, y sirve de red de seguridad para el HUD.
- **Puertas oficiales, una vez cada una:** `scripts/test.sh editmode`, `scripts/test.sh playmode`, `scripts/autoqa.sh mvp`, `scripts/check-release.sh`. El Mac del PO es el gate oficial de PlayMode (AGENTS §3). Un test existente que falle se registra y se detiene.

## 9. Qué necesita iPhone (ventana de AGENTS §8, no en este encargo)

- Que el rombo se lea de un vistazo a distancia de juego y no se confunda con el punto amarillo de saque.
- Que quede bien con la isla y el notch, y con la fuente en vivo del marcador.
- Que en un 6-6 real «se sienta» como cierre de partido y no como un adorno.

## 10. Reglas de AGENTS que aplican

- §3: no modificar spec, escenarios, umbrales ni criterios para pasar; TDD con RED por aserción antes de GREEN; no declarar éxito con cero tests ni XML viejo; PlayMode oficial en el Mac del PO; un solo Unity a la vez; código en inglés, documentación en español; sin abstracciones fuera de la necesidad.
- §2: ante un defecto o sorpresa, registrar y detenerse; un incremento = una rama y una PR; fusión con revisión y puertas en verde, sin «sí» por cada vez. Si Claude implementa, su revisión no es independiente y se declara; la revisión cruzada la hace Codex.
- §4: no se tocan zonas protegidas (timing, contrato de contacto, reloj, física P2, solver, `DefaultPreset.json`, `SimulationKey`).
- §8: nada de build ni instalación sin ventana con Rafael.

## 11. Archivos que se tocarán

- `Assets/SquashClash/Core/Rally/MatchScore.cs` — `TiedAtTarget`.
- `Assets/SquashClash/Runtime/Rally/RallyHud.cs` — crear `rally-score-tie` bajo `rally-score` (junto a `:101-107`) y actualizarlo en `Refresh` (junto a `:568-569`).
- `Assets/SquashClash/Runtime/Resources/Visual/Hud.uss` — clase `.sc-score-tie`.
- Nuevos: un archivo de EditMode y uno de PlayMode (más sus `.meta`).
- Esta spec.

No se tocan `RefereeCall.cs`, `FirstRunFlow.cs`, `RallyDirector.cs`, `RallyParams.cs`, scripts ni tests existentes.

## 12. Riesgos

- **Espacio con el marcador del #84.** La fila ya tiene nombre, energía, punto de saque y chip a cada lado en 34 px de alto; el guion es chico y el hueco entre dígitos es angosto. El rombo absoluto debe caber sin tocar nada (criterios 9-10). Si no cabe en el SE 750×1334, se detiene y se pregunta: no se achica un elemento existente.
- **Confusión con el punto de saque** (`.sc-serve`, 6 px, `--dot`). Mismo color, distinta forma y lugar; podría pedir otro color.
- **Cuadro a cuadro:** `Refresh` corre por cuadro; sin caché se reescribiría el estilo cada vez. Se cachea el último estado.
- **Fijar marcadores en PlayMode** por reflexión sobre setters privados es frágil si se renombran. Es solo de prueba y está acotado.
- **El tutorial dice «ventaja»** (`FirstRunFlow.cs:54`), y la UI nueva no puede. Es una incoherencia de vocabulario heredada, no de este cambio.

## 13. Aprobación PO

Rafael, 30 nov 2026, 16:45 (Chile): «Sí, apruebo los criterios con el rombo sin texto».

Criterios aprobados: 6-6, 7-7 y siguientes empates muestran un rombo sin texto junto al marcador; oculto en match ball, al terminar el partido o fuera de esa fase; cabe en el área segura de todos los perfiles de `ZDeviceLayoutTests`; nunca «ventaja»; no tocar `MatchTarget`, `MatchMargin`, umbrales, N2, `RallyParams` ni el texto del tutorial.

## 14. Preguntas para Rafael

Ninguna cambia los criterios aprobados; son de acabado y se resuelven con el iPhone.

1. **Color del rombo.** ¿`--dot` (amarillo, como el punto de saque) o blanco/`--glass-soft`? Recomendación: `--dot` para empezar y revisar en el iPhone si se confunde con el saque.
2. **Texto del tutorial.** Dice «con 2 de ventaja» (`FirstRunFlow.cs:54`); la UI nueva no usa esa palabra. Recomendación: no tocarlo ahora (es lo aprobado) y decidir luego si se cambia a «2 de diferencia».
3. **Llamada del árbitro.** En 6-6 sigue sin decir nada, solo el rombo. Recomendación: dejarlo así; si luego quieres reforzar, es otra spec.
