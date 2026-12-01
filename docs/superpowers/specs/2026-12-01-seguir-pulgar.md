# «Seguir» en la zona del pulgar

1 dic 2026. Base `main` `47819d3`. Solo front. Roles, fusión e instalación según AGENTS §2, §7 y §8. Esta spec no cambia reglas, umbrales ni criterios. Decisión de SC-Lead, ya tomada: el botón va **abajo al centro** y su texto sigue siendo «Seguir».

Unidades: **u** son unidades del panel de UI Toolkit (lo que el USS llama `px`); **px** son píxeles de pantalla; **pt** son puntos de iOS (SE = 2 px por pt; Mini, Pro y ProMax = 3 px por pt).

## 1. Contexto y problema

Entre puntos (`RallyPhase.PointOver`) el jugador puede saltarse la pausa con «Seguir». Hoy ese botón está en el encabezado, arriba, junto a «Pausa», debajo de la isla o el notch. Con el teléfono en una mano, el pulgar no llega.

**El botón hoy.**
- Se crea en la fila `rally-buttons`, dentro de `rally-hud`, que está dentro de `boot-header` (`RallyHud.cs:117`, `:121`): `next=Add(row,"rally-next","Seguir",()=>rally.SkipWait())`.
- `Add` (`RallyHud.cs:338-340`) registra `UserEvents.Menu("game","rally-next")` antes de la acción y le da la clase `.sc-button`, que mide **44 u** de alto y 52 u de ancho mínimo (`Hud.uss:61-63`).
- Se muestra solo si `active&&rally.Phase==RallyPhase.PointOver` (`RallyHud.cs:516`), igual en DEV y en prod (`:507-508`: el jugador ve marcador, estado, «Pausa» y «Seguir»).
- El encabezado crece cuando aparece «Seguir», y el banner lo sigue (`RallyHud.cs:158-159`, `:408-411`).

**`SkipWait`** (`RallyDirector.cs:161`): `if(Active&&Phase==RallyPhase.PointOver)waited=double.MaxValue/4;`. En cualquier otra fase no hace nada. En el `Tick` siguiente, `TickPointOver` ve la espera cumplida y arranca el punto (`RallyDirector.cs:616-622`). Lo llaman dos sitios:
- el botón «Seguir» (`RallyHud.cs:121`);
- `ChooseHumanServe` (`RallyDirector.cs:214-220`), cuando un toque en el frontis elige el saque durante la pausa del saque propio con «Saque nuevo».

Si «Seguir» se usa en esa pausa, no hay saque elegido y sale el globo, como cuando se acaba la barra (`RallyDirector.cs:275-276`: `humanServe??ServeType.Lob`, `LastServeChosen=false`).

**El filtro del gesto, `GesturePreview.OverUi`** (`GesturePreview.cs:60`, `:64-72`). Se instala como `input.UiBlocker`. `TouchInputAdapter` lo consulta solo en `Began`, después de `IsPointAllowed` (`Screen.safeArea`, `TouchInputAdapter.cs:29`, `:71`). Si da verdadero, el toque queda suprimido entero y no hay gesto ni mira. `OverUi` devuelve verdadero:
- con la capa «Toca para continuar» visible, con el juego en pausa o con la espera de feedback de Sling;
- si al recorrer hacia arriba lo que hay bajo el dedo (`panel.Pick`) aparece `dev-bar`, `dev-toggle`, `dev-panel`, `resume-overlay` o **cualquier `Button`**.

Por eso, si el nuevo «Seguir» sigue siendo un `Button` que recibe toques y no hay nada encima que también los reciba, `OverUi` ya lo filtra y **no hay que sumarle nada**. Solo habría que agregarlo por nombre si el área táctil fuera otro elemento (por ejemplo, un contenedor más grande que no es `Button`). Esta spec elige que el área táctil sea el `Button` mismo (§3).

**`ZDeviceLayoutTests` y sus 4 perfiles** (`ZDeviceFixture.cs:30-36`). Cada perfil es una pantalla vertical en px con los insets que reporta iOS (barra de estado oculta). Izquierda y derecha son 0.

| Perfil | Pantalla px | pt | Inset arriba px | Inset abajo px |
|---|---|---|---|---|
| `SE-375x667` | 750×1334 | 375×667 (2×) | 0 | 0 |
| `Mini-375x812` | 1125×2436 | 375×812 (3×) | 150 | 102 |
| `Pro-402x874` | 1206×2622 | 402×874 (3×) | 186 | 102 |
| `ProMax-430x932` | 1290×2796 | 430×932 (3×) | 177 | 102 |

- El área segura se simula con `SafeAreaLayout.Simulate` (`ZDeviceFixture.cs:22`, `:64`). `Safe` la pasa a u (`:115-122`).
- `AssertFits` (`:125-153`) exige que todo esté dentro del área segura y que los botones no se pisen, y llama «finger sized» a un botón de **≥ 43,5 u** (`:135`). Eso no es lo mismo que 44 pt (ver §5).
- El panel escala con la pantalla: `ScaleWithScreenSize`, referencia 390×844, `match` 0,5 (`AppPanelSettings.asset:21-29`).
- La prueba de partido mira encabezado, banner, pausa y resultado (`ZDeviceLayoutTests.cs:123-149`). La de la guía del saque mira sus leyendas (`:25-64`).

**Vecinos del botón.**
- **Tarjeta del árbitro** `rally-referee` (`RallyHud.cs:152-156`). Se ve en `PointOver` de un partido sin terminar (`:466-484`). Mide 22 u de alto (`Hud.uss:34-39`) y va 3 u bajo el encabezado, o 6 u bajo la leyenda inferior de la guía del saque en la pausa del saque propio (`RallyHud.cs:486-493`).
- **Banner del punto** `rally-banner` (`RallyHud.cs:143-151`). Va 28 u bajo el encabezado (`:408-411`), se ve en `PointOver` y se oculta en la pausa del saque propio (`:548-566`). Estilos en `Hud.uss:134-169`.
- **Otros vecinos en la franja de abajo, fuera de los criterios:**
  - la nota del golpe (`ShotNoteView.cs:28`, `:56-87`), de 34 u de alto (`Hud.uss:172-187`), centrada en la franja entre el borde de la cancha y el piso seguro; sigue visible en la pausa con el último golpe;
  - la píldora de la guía del saque (`RallyHud.cs:274-293`);
  - el botón `dev-toggle`, de 40×28 u, en la esquina inferior derecha (`DevPanelView.cs:55`, `:86-87`);
  - `dev-bar`, visible solo con el panel DEV abierto (`DevBar.cs:33-57`).

**Una restricción de los tests existentes:** `ZRallyHudTests.cs:146-152` exige que todo lo visible dentro de `rally-hud` quede por encima del frontis. El nuevo «Seguir» **no puede quedar dentro de `rally-hud`** (ni de `boot-header`).

## 2. Alcance y fuera de alcance

**Alcance (solo front):**
- Mover «Seguir» (`rally-next`, `RallyHud.cs:121`) del encabezado a una franja inferior, **abajo al centro, dentro del área segura**.
- Se muestra solo en `PointOver`, con el **mismo texto** («Seguir») y la **misma acción** (`rally.SkipWait()`).
- Se suma a `GesturePreview.OverUi` solo si hace falta para que el toque no abra un gesto. Con el diseño de §3 no hace falta, y el criterio (c) lo comprueba.
- Un archivo nuevo de PlayMode con los criterios a–e.

**Fuera de alcance / prohibido:**
- La duración de la pausa, «Pausa»/«Reanudar», la tarjeta del árbitro y la tarjeta de resultado.
- Botones nuevos. Textos nuevos o cambiados.
- N2, `RallyParams`, umbrales, presets, `DefaultPreset.json` y los hashes de AGENTS §5.
- Tests existentes: no se editan. Si uno falla en la implementación, se registra y se para, sin reintentar y sin editarlo.
- `scripts/*.sh`, `scripts/device.env`, #126 y RallyIQ.

## 3. Diseño

- **Capa propia.** `rally-next-layer`, absoluta, con `pickingMode=Ignore`, hija de la raíz como el banner y el árbitro (`RallyHud.cs:143`, `:152`). Contiene el mismo `next`, creado con el mismo `Add(…,"rally-next","Seguir",()=>rally.SkipWait())`. Así se conservan el nombre, el texto, la acción y el evento de métricas, y los tests que hacen `Click("rally-next")` siguen igual (`ZRallyHudTests.cs:142-145`, `ZFirstMatchHintsTests.cs:235`, `:243`, `:251`, `:448`).
- **Visibilidad.** La regla de `RallyHud.cs:516` (`active&&Phase==PointOver`), más una condición: oculto mientras la tarjeta de pausa del jugador está abierta (decisión P2, criterio (f)).
- **Tamaño (área táctil = el `Button`).** Alto y ancho mínimo = máx(44 u, ⌈44 pt⌉ en u).
  - u por pt = (alto del panel ÷ alto de la pantalla en px) × px por pt.
  - px por pt = 2 si el lado corto de la pantalla mide menos de 1000 px; si no, 3. Así el SE da 2× y Mini, Pro y ProMax dan 3×. Se lee de la pantalla que usa `SafeAreaLayout`, que los tests simulan.
  - Mismo estilo `.sc-button`, mismo texto de 13 px.
  - *Por qué:* con 44 u fijos, el botón tendría 38,4 pt en el SE y 42,3 pt en el Mini (§5).
- **Posición.**
  - Centrado en horizontal dentro del área segura.
  - Borde inferior = `SafeAreaLayout.Bottom` + alto de `dev-bar` si está visible (el mismo piso que la nota, `ShotNoteView.cs:68`) + 2 u.
  - Con el panel DEV cerrado, que es el estado del jugador, queda entre el piso seguro y la nota del golpe, sin moverla.
- **`OverUi`.** Sin cambios: el `Button` es lo que recoge el toque (`GesturePreview.cs:70`). La capa no recibe toques, así que fuera del botón el frontis sigue recibiendo toques igual que hoy.
- **Efecto lateral.** En DEV, el encabezado ya no crece cuando aparece «Seguir», y el banner y el árbitro dejan de saltar. En prod, «Pausa» y «Seguir» compartían una fila, así que no cambia de alto.

## 4. Criterios de aceptación (a–f)

PlayMode, en los cuatro perfiles de `ZDeviceFixture.Phones`. Panel DEV cerrado salvo que se diga otra cosa. Se mide en la pausa normal y en la pausa del saque propio con «Saque nuevo». El criterio (f) se agregó el 30 nov 2026 (21:34, Chile) con la decisión P2 de §9.

- **(a)** En `PointOver`, `rally-next` está visible (`Shown`) **abajo**:
  - su caja (`worldBound`) queda dentro de `Safe` y por debajo del borde de la cancha en pantalla (`ShotNoteView.CourtBottomEdge`);
  - su centro horizontal queda a ≤ 0,5 u del centro del área segura;
  - su **alto y su ancho son ≥ 44 pt**: u por pt = `root.worldBound.height / phone.Height` × 2 (SE) o × 3 (Mini, Pro, ProMax).
- **(b)** Ya no aparece en el encabezado: en ninguna fase `rally-next` es descendiente de `boot-header` ni de `rally-hud`, y el encabezado no tiene ningún `Button` con el texto «Seguir».
- **(c)** Un toque llama a `SkipWait` **una sola vez** y no inicia gesto ni mira:
  - con el dedo en el centro del botón, `input.UiBlocker` (que es `OverUi`) devuelve verdadero, `GesturePreview.Active` es falso y la mira (`AimReticleView`) no se activa;
  - un clic avanza `Host.LaunchId` en exactamente 1, deja un solo evento de menú `rally-next` y no cambia `PointsPlayed`;
  - en la pausa del saque propio, el saque sale como si se acabara la barra: `LastServeType` es globo y `LastServeChosen` es falso.
- **(d)** Está oculto en las demás fases y pantallas: `HumanReception`, `RivalReception`, práctica (modo inactivo), menú (`FirstRunScreen.Menu`) y `MatchOver` con la tarjeta de resultado.
- **(e)** Con el botón visible, su caja **no se superpone** (holgura ≥ 0 u) con `rally-referee-card` ni con `rally-banner-card`, en las dos pausas.
- **(f)** (decisión P2) En `PointOver`, con la tarjeta de pausa del jugador abierta, `rally-next` **no está visible ni es clicable**; al cerrar la pausa vuelve a verse (y a ser clicable). Se comprueba en los cuatro perfiles.

## 5. Medición previa de 44 pt (hecha leyendo el código, sin Unity)

**Supuestos.**
- Escala del panel = √((ancho/390)·(alto/844)) (`AppPanelSettings.asset`).
- Cámara del preset por defecto: altura 8, retroceso 5, mira a 0,4, FOV vertical 90 (`DefaultPreset.json:58-72`, `CourtCameraRig.cs:19-21`). La cancha mide 9,75 × 6,40 (`CourtDimensions.cs:8`). El FOV es vertical y no depende del aspecto, así que el borde cercano del suelo cae al **20,27 %** del alto desde abajo y el pie del frontis al 48,94 %, en todos los perfiles.
- El encabezado, el banner y el árbitro se estiman con los estilos. El peor caso es un encabezado DEV con los botones en dos filas y un banner con la causa en dos líneas y la pista en tres. La prueba nueva los mide de verdad.
- Coordenadas y en u, desde arriba.

| | SE | Mini | Pro | ProMax |
|---|---|---|---|---|
| Panel (u) | 430,2×765,2 | 389,9×844,2 | 389,1×846,0 | 389,7×844,7 |
| u por pt | 1,147 | 1,040 | 0,968 | 0,906 |
| Inset arriba | 0 px · 0 pt · 0 u | 150 px · 50 pt · 52,0 u | 186 px · 62 pt · 60,0 u | 177 px · 59 pt · 53,5 u |
| Inset abajo | 0 px · 0 pt · 0 u | 102 px · 34 pt · 35,3 u | 102 px · 34 pt · 32,9 u | 102 px · 34 pt · 30,8 u |
| Área segura y | 0–765,2 | 52,0–808,9 | 60,0–813,1 | 53,5–813,9 |
| Borde de la cancha y | 610,1 | 673,1 | 674,5 | 673,4 |
| **Franja inferior segura** (borde de la cancha → piso seguro) | **155,1 u = 135 pt** | **135,8 u = 131 pt** | **138,6 u = 143 pt** | **140,4 u = 155 pt** |
| 44 pt en u | 50,5 | 45,8 | 42,6 | 39,9 |
| 44 u en pt (alto actual de `.sc-button`) | 38,4 ✗ | 42,3 ✗ | 45,5 | 48,6 |
| Alto elegido (§3) | 51 u = 44,5 pt | 46 u = 44,2 pt | 44 u = 45,5 pt | 44 u = 48,6 pt |
| Caja de «Seguir» y | 712,2–763,2 | 760,9–806,9 | 767,1–811,1 | 767,9–811,9 |
| Banner, yMax estimado ≤ | 435 | 475 | 483 | 477 |
| Árbitro, yMax ≤ (pausa normal / saque propio) | 250 / 419 | 290 / 459 | 298 / 460 | 292 / 459 |
| Holgura mínima a banner y árbitro | 277 u | 286 u | 284 u | 291 u |
| Nota del golpe y (holgura, sin pop) | 670,6–704,6 (7,6 u) | 724,0–758,0 (2,9 u) | 726,8–760,8 (6,3 u) | 726,6–760,6 (7,3 u) |
| `dev-toggle` x / «Seguir» x (≈60 u de ancho) | 384–424 / ≈185–245 | 344–384 / ≈165–225 | 343–383 / ≈165–225 | 344–384 / ≈165–225 |

En la pausa del saque propio, la cota del árbitro no es una estimación. La leyenda «Toca abajo» nunca baja del pie del frontis (`RallyHud.cs:262-266`), y el árbitro va 6 u bajo ella con 22 u de alto.

**Conclusión:**
- **Un área táctil de 44 pt cabe abajo al centro en los cuatro perfiles**, dentro del área segura, en una franja de 131 a 155 pt de alto, a más de 270 u del banner y del árbitro. El encaje de (a) y (e) queda cerrado.
- El único hallazgo es que el alto actual de `.sc-button` (44 u) **no llega a 44 pt en el SE ni en el Mini**. Por eso «Seguir» lleva su propio alto (§3).
- Con el panel DEV abierto, «Seguir» sube sobre `dev-bar` (112 a 150 u) y entra en la cancha. Es un estado solo de desarrollo y no se mide.

## 6. Qué se prueba sin iPhone y qué con iPhone

**Sin iPhone.** Gates oficiales en el Mac del PO, una corrida de cada uno, un solo Unity a la vez (AGENTS §3):

| Gate | Qué cubre |
|---|---|
| `./scripts/test.sh editmode` | Nada de a–e (es UI). Cuida que `RallyParams`, los defaults, la SimulationKey y los hashes de §5 no cambien, y que no haya errores CS. |
| `./scripts/test.sh playmode` | **a–e**, en un archivo nuevo sobre `ZDeviceFixture`, en los 4 perfiles y en las dos pausas. También que sigan en verde `ZRallyHudTests` (`rally-next` visible y clicable), `ZFirstMatchHintsTests` («Seguir» no marca pistas), `ZRallyDirectorTests` (`SkipWait`) y `ZDeviceLayoutTests` (encabezado, banner, pausa y resultado). |
| `./scripts/autoqa.sh mvp` | Obligatorio porque el cambio toca el camino del filtro del gesto (`OverUi`). PASS/0/nivel 1 confirma que el contrato de gesto y timing no cambió. No prueba el botón. |
| `./scripts/check-release.sh` | Los perfiles dev y prod se construyen bien. Prod también muestra «Seguir», así que el cambio entra en las dos. |

Si un test existente falla, se registra y se para, sin reintentar y sin editarlo (AGENTS §2, §3).

**Con iPhone** (después de fusionar en `main`, en una ventana coordinada según AGENTS §8; esta fase no instala):
- que en `PointOver` el pulgar llegue a «Seguir» con una mano y el botón se lea bien;
- que tocarlo no abra gesto ni mira, y que en la pausa del saque propio no elija saque;
- que no choque con la tarjeta del árbitro ni con el banner, y cómo convive con la nota del golpe y el indicador de inicio de iOS.

## 7. Reglas de AGENTS que aplican

- **§2:**
  - un incremento = una rama/worktree y una PR;
  - ante un defecto o sorpresa, registrar y detenerse;
  - fusión con head exacto, merge commit con segundo padre = head aprobado, `--match-head-commit` y worktrees retirados sin `--force`;
  - autonomía de fusión con revisión aprobada y puertas en verde;
  - si Claude implementa, lo hace con Sonnet y su revisión no es independiente: se declara, y la revisión cruzada la hace Codex.
- **§3:**
  - no modificar spec, escenarios, umbrales ni criterios para pasar;
  - TDD con `scripts/test.sh`, con RED válido por aserción y luego GREEN;
  - no declarar éxito con cero tests ni con XML viejo;
  - el gate oficial de PlayMode es el Mac del PO;
  - AutoQA obligatorio si se toca el gesto;
  - un solo Unity a la vez (`pgrep` con `[U]nity.app/...`);
  - código en inglés, documentación en español;
  - sin abstracciones fuera de la necesidad;
  - no versionar `scripts/device.env`, logs ni builds.
- **§4:** no se tocan zonas protegidas (timing, contrato de contacto, reloj, física P2, solver, `DefaultPreset.json`, SimulationKey). Si la implementación tuviera que cambiar `OverUi`, se declara en el informe.
- **§5:** los hashes vigentes no cambian.
- **§8:** sin ventana coordinada con Rafael no hay build ni instalación.
- **Encargo:** no tocar `scripts/*.sh`, `scripts/device.env`, #126 ni RallyIQ.

## 8. Archivos que se tocarán (fase de implementación)

- `Assets/SquashClash/Runtime/Rally/RallyHud.cs`: la capa `rally-next-layer`, el botón movido (línea 121), su tamaño y su posición.
- `Assets/SquashClash/Runtime/Resources/Visual/Hud.uss`: solo si hace falta una clase para la capa.
- Nuevo: un archivo de PlayMode (por ejemplo, `ZSeguirThumbTests.cs`) con su `.meta`.

No se tocan `GesturePreview.cs`, `ShotNoteView.cs`, `FirstRunFlow.cs`, `RallyDirector.cs`, `ZDeviceFixture.cs` ni ningún test existente.

## 9. Preguntas para SC-Lead (resueltas el 30 nov 2026, 21:34 Chile)

El encaje de 44 pt quedó cerrado (§5). Las dos preguntas se resolvieron así:

- **P1: decidida, se deja así.** La nota del golpe y la píldora de la guía del saque no se mueven ni entran en los criterios; se revisan en el iPhone. Si la nota o la píldora tapan el botón o le roban el toque, se trata como bug en **otro PR**, sin ampliar este.
- **P2: decidida, opción (i).** «Seguir» se oculta mientras la tarjeta de pausa del jugador está abierta. Pasa a ser el criterio verificable (f) de §4.

Texto original de las preguntas, para el registro:

1. **Nota del golpe y píldora de la guía del saque.** No están en (e).
   - Con la nota fija, «Seguir» queda debajo con 2,9 a 7,6 u de holgura (§5).
   - El «pop» de la nota (×1,3 durante 0,22 s, `ShotNoteView.cs:12`) la agranda 5,1 u hacia abajo: en el Mini puede rozar el botón un instante.
   - Sin nota visible (`timing.showNotes` en 0, o antes del primer golpe juzgado), la píldora de la guía del saque se centra en la franja y se superpone con «Seguir» unos 9 a 14 u (estimado con la píldora en 3 líneas).
   - *Recomendación:* dejarlo así, porque mover la nota o la píldora es otro cambio, y mirarlo en el iPhone. Si quieres que cuente como criterio, hay que decidir qué se mueve.
2. **Pausa del jugador durante `PointOver`.**
   - Hoy «Seguir» sigue visible y se puede tocar con la pausa abierta, porque el velo empieza bajo el encabezado (`FirstRunFlow.cs:519`).
   - Abajo, el velo de pausa, que se crea después del HUD (`AppBootstrap.cs:295`, `:301`; `FirstRunFlow.cs:428`), lo taparía: se vería atenuado y no se podría tocar.
   - *Opciones:* (i) ocultarlo mientras la tarjeta de pausa del jugador está abierta; (ii) dejarlo bajo el velo, inerte; (iii) subirlo por encima del velo, igual que hoy.
   - *Recomendación:* (i), porque con la pausa abierta lo que se usa es «Continuar».

## 10. Aprobación

**Aprobado** el 30 nov 2026, 21:34 (hora de Chile), por SC-Lead, con la delegación de Rafael del t222u: criterios (a)–(e) tal como están en la spec `3ade46a`, sin cambios. Se suman P1 y P2 como en §9, con (f) como criterio verificable. La fase roja (TDD) puede empezar. Esta aprobación no acepta la etapa ni autoriza fusión o instalación (AGENTS §2, §7 y §8).
