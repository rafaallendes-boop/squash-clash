# Pase Pro 3D + Show Court

21 dic 2026 · base `f269273a` · rama `rafaallendes-boop/feat-pase-pro-3d-show-court`. Alcance pedido por Rafael el 21 dic 2026 entre las 18:59 y las 19:05 hora de Chile, transmitido por el coordinador de Orca. Spec escrita por Claude (Opus 5.6), así que la revisión de Claude no es independiente. Las decisiones de diseño son de Claude dentro del encargo y quedan como **propuestas**: ninguna es un sí literal de Rafael.

Sigue a [Show Court, estelas y sombras](2026-12-21-show-court-trails-shadows.md), [jugador 3D estilizado](2026-12-21-stylized-3d-player.md), [movilidad](2026-12-21-player-mobility-animations.md), [reacción del punto](2026-12-01-reaccion-punto.md) y [Camino en 16 etapas](2026-12-21-camino-los-angeles-expansion.md).

Las rutas sin prefijo cuelgan de `Assets/SquashClash/`. Esta spec se escribió leyendo código, capturas y atlas. No se abrió Unity ni se corrió ningún test.

## 0. Qué es y qué no es

Un pase de acabado visual, integrado en el Camino a Los Ángeles, con cinco piezas:

| Pieza | Qué cambia en pantalla |
|---|---|
| A. Luz de los jugadores | Volumen, luz principal y contraluz que salen de la parrilla de cada cancha |
| B. Piso de la Show Court | Un barniz que refleja la chapa, el frontis, los focos y a los jugadores |
| C. Equipación y raqueta | Detalle legible desde atrás, que es como se ven los jugadores |
| D. Animación | El golpe termina de verdad y el punto se celebra con todo el tronco |
| E. Presencia en el Camino | La lista anuncia la Show Court donde se juega |

«Pase Pro» es el nombre interno del trabajo. No es un producto de pago y no aparece en ningún texto del juego.

**Fuera de alcance**

- Cosméticos 3D e intro o cierre «VS PSA», que es otra feature.
- Física, timing, solver, IA, reglas, umbrales y criterios.
- `DefaultPreset.json`, SimulationKey, `RallyParams` y los hashes de AGENTS §5.
- `scripts/*.sh`.
- Arte comprado, descargas, SDK y marcas reales (PSA o sponsors).

**Es un fracaso aunque funcione si** la pelota se lee peor que hoy en cualquier cuadro, si los dos jugadores se distinguen menos, si el piso parece agua o espejo, o si el iPhone baja de 60 fps.

## 1. Estado actual verificado

### 1.1 Luz

- Todo lo dibujado en un jugador usa **un único material compartido**, `VisualKit.Toon` (`Runtime/Visual/VisualKit.cs:16-29`): `_LightDir (-.45,.85,.30)`, `_ShadeColor (.68,.62,.71)` y `_RimColor (1,.88,.72,.34)`.
- Esos valores son **iguales en las cuatro canchas**. En la Show Court, con luces blancas frías, los jugadores siguen con el contraluz cálido de Cobre.
- `Runtime/Resources/Visual/Toon.shader:49-53` tiene dos tonos y un contraluz no direccional, que ilumina todo el contorno por igual. No hay rebote del piso, oclusión ni brillo.
- El proyecto usa espacio de color Gamma, sin MSAA, sin luces ni sombras reales y sin texturas de profundidad u opacos.
- La pelota usa el mismo shader con **material propio** (`Runtime/Ball/BallView.cs:40`). El retrato de `Runtime/Menu/PlayerPicker.cs` usa el material compartido.
- La cámara está detrás de la cancha mirando a −z. Los jugadores también miran a −z, así que **se ven casi siempre de espaldas** (+z).

### 1.2 Piso

- `Runtime/Court/CourtView.cs:114-182` dibuja la cancha con 2 `MeshRenderer`: una malla opaca con el atlas del tema y el vidrio. `CobreCourtTests` fija ese número, un material, un pase, menos de 30 000 índices y ninguna luz.
- `Runtime/Resources/Visual/CobreCourt.shader` no tiene rama para el piso jugable. El brillo que se ve está **pintado en el atlas** (`scripts/art/court-theme-atlas.mjs:339-352`), por lo que no se mueve con la cámara ni con los jugadores.
- El shader ya sabe que está en la Show Court: `_ArenaSize.w > 2.5` (línea 94).

Medición sobre los PNG del repo. La luminancia es relativa (WCAG) y el contraste es contra el relleno de la pelota, `214,235,38`:

| Piso | Luminancia media | p99 | Máximo | Contraste con la media | Contraste con el p99 |
|---|---|---|---|---|---|
| `Court-show.png` | 0,031 | 0,121 | 0,174 | 9,78 | 4,61 |
| `Cobre.png` | 0,234 | 0,424 | 0,489 | 2,78 | 1,67 |

El piso de la Show Court es muy oscuro, así que hay margen para reflejar. El límite lo ponen los píxeles claros, no la media.

### 1.3 Equipación y raqueta

- `Runtime/Visual/AthleteModel.cs` esculpe a los cuatro atletas con color por vértice, sin UV ni texturas. `VisualKit.TeardropRacket` hace la raqueta: marco, protector y cuerdas de 6×6 con el centro libre.
- El tope es **menos de 5500 triángulos por atleta con raqueta** (`ZAthleteModelTests`, `ZStylizedPlayerTests:312`). Lo ocupado, según el conteo de esta lectura del código, es 4844 (all-round), 5296 (retriever), 4996 (finisher) y 4872 (tactician). Al retriever le quedan **203**. El lote 0 lo confirma con el test.
- El detalle actual (cuello, V del pecho, banda) está pensado de frente. En la cámara de partido un jugador mide unos 65 pt de alto en el iPhone 16 Pro.

### 1.4 Animación

- **Defecto concreto del remate humano.** En `Runtime/Visual/CharacterView.cs:492-496` el avance dura 0,28 s desde los 0,12 s, pero el regreso empieza a los 0,28 s (`HumanReturnStart`, línea 63). Las dos curvas se pisan: la raqueta llega como máximo al **72 %** de su pose final, a los 0,32 s, y vuelve. El golpe se ve cortado.
- El giro del tronco (`twist`, línea 412) es constante durante todo el golpe: no hay desaceleración ni asentamiento.
- La cabeza de la raqueta humana debe coincidir con `SwingView` hasta los 120 ms (regla E1, `ZE1ContactWindowTests`, `ZAthleteStrokeTests`). La salida no puede superar 8 m/s.
- `Runtime/App/PointReactionPose.cs` ya anima el final del punto: el ganador sube el brazo de la raqueta 25° y el perdedor baja el brazo y la cabeza. El tronco y las caderas no participan y todos los puntos se celebran igual.

### 1.5 Show Court en el Camino

- `Core/Rally/CareerLadder.cs:16` define `Venue => BestOfThree ? CourtThemeId.Show : Court`, y `BestOfThree` es solo la última etapa. **La Show Court aparece únicamente en la etapa 16, la Gran final.** Las etapas 9 a 15 se juegan en Noche.
- También se puede elegir desde el principio en Ajustes y en «Prepara el partido».
- **La lista no la nombra.** La cabecera del capítulo IV muestra `CourtThemes.DisplayName(stage.Court)` de su primera etapa (`Runtime/Menu/FirstRunFlow.cs:580`), que es «Noche en Los Ángeles», y la placa 16 dice «Gran final · Los Ángeles». El jugador descubre la cancha al entrar.
- Que solo la 16 tenga esa sede es un criterio aprobado de RAL-209 y lo fijan `ShowCourtThemeTests:62-65` y `CareerExpansionTests:90`.

## 2. Diseño por pieza

### 2.0 Dirección visual

**Idea.** La noche de la final vista por televisión: una caja azul oscura bajo una barra de luz blanca. Todo lo que brilla tiene una causa visible en esa barra.

**La audacia va en un solo lugar: el piso.** Es lo que nadie espera en un juego de squash de teléfono y lo que hace que los pies pesen. La luz, la ropa y las animaciones acompañan sin pedir atención.

| Token | Valor | Uso |
|---|---|---|
| `Parrilla` | `#EEF4FF` | Contraluz y reflejo de los focos. Ya existe como `Lamp` |
| `Barniz` | `#322F3C` | Tono medio del piso actual, no cambia |
| `Marino` | `#1C2E5B` | Media del frontis, tiñe el pie del reflejo y la sombra de los jugadores |
| `Chapa` | `#D8232C` | Reflejo rojo de la chapa y marca de la sede en la lista. Ya existe como `Brass` |
| `Cítrico` | `#D6EB26` | Exclusivo de la pelota. Ninguna pieza nueva lo usa |

**Jerarquía en cada cuadro:** pelota, jugadores, líneas, reflejos. Si dos capas compiten, baja la de más abajo.

**Descartado por genérico o caro:** bloom, destellos de lente, humo, confeti, haces de luz con polvo, contorno negro de cómic y piso espejo.

### 2.1 A · Luz de los jugadores

Un perfil por cancha, `AthleteLight.For(CourtThemeId)`, que se aplica al material compartido cuando `CourtView.Build` cambia de tema. El shader sigue siendo de un pase, con estos términos:

1. **Tres bandas** en vez de dos: luz, medio tono y sombra. La banda media da volumen a hombros, espalda y muslos sin perder el estilo.
2. **Rebote del piso.** Las normales que miran hacia abajo toman un poco del color del suelo: madera cálida en Barrio, marino frío en Show. Cobre queda como hoy.
3. **Contraluz direccional.** Solo se enciende en los bordes que miran hacia la parrilla. En la Show Court dibuja hombros, pelo y marco de la raqueta contra el piso oscuro.
4. **Oclusión suave por altura** en zapatillas y tobillos, para apoyar la figura en su sombra.
5. **Brillo con máscara.** El alpha del vértice indica cuánto brilla: `gloss = 1 − alpha`. Todas las mallas actuales tienen alpha 1, así que su brillo es 0 hasta que la pieza C lo marque.

Valores de partida, que se ajustan mirando capturas dentro de los criterios de §5:

| Perfil | Luz principal | Sombra | Contraluz | Dirección del contraluz |
|---|---|---|---|---|
| Barrio | cenital, tubos | `#B3A79F` | `#FFF2DC` α .24 | (0, .80, −.60) |
| Cobre | la de hoy | la de hoy | la de hoy | sin dirección, como hoy |
| Noche | lateral alta fría | `#8C8FB0` | `#DCE8FF` α .36 | (−.45, .70, −.55) |
| Show | cenital, (−.25, .92, .30) | `#7F86AE` | `#EEF4FF` α .46 | (0, .75, −.66) |

En la Show Court la parrilla está sobre el frontis, delante de los jugadores. Una luz principal físicamente exacta dejaría en sombra la espalda, que es lo que se ve. Por eso la luz principal viene de arriba y algo desde la cámara, como el segundo banco de focos de una transmisión, y la parrilla queda como contraluz.

**Neutros obligatorios.** Los valores por defecto del shader reproducen la imagen de hoy. Así la pelota no cambia, Cobre no cambia y el retrato del selector usa un material aparte, `VisualKit.ToonStudio`, con el mismo shader y los valores actuales. Sin ese material, el retrato cambiaría según la última cancha jugada.

### 2.2 B · Reflejos en el piso de la Show Court

**Opción elegida: reflejo analítico dentro del shader de la cancha**, solo en la rama de piso y solo con la Show Court. La cancha es una caja conocida, así que basta calcular dónde sale el rayo reflejado:

1. **Chapa y frontis.** Si el rayo llega al frontis, se toma una muestra del mismo atlas. Con la cámara de partido, la chapa roja se refleja en los primeros 0,8 m del piso: es la firma de la pieza. La intensidad baja con la altura y llega a 0 a los 2,5 m, porque más arriba la marca «SQUASH TITANS» caería reflejada sobre la zona de saque.
2. **Laterales.** Solo su color medio, sin muestra de textura, para oscurecer los bordes.
3. **Focos.** La barra de la parrilla se calcula como bandas suaves. Con la cámara de partido caen hacia z = 6,6–6,8 m, detrás de la línea corta. Se parten con el dibujo de las tablas y suben con `_ArenaCue.x`, para que los momentos de `ArenaReaction` también se noten en el piso.
4. **Jugadores.** Cada uno es una cápsula vertical con dos colores, pantalón y camiseta. Se calcula la distancia del rayo a su eje y se obtiene una mancha blanda que nace en los pies y se alarga hacia la cámara. A 1,2 m de altura ya casi no se ve: sugiere barniz, no espejo.

El reflejo crece al mirar rasante (Fresnel), por lo que casi no molesta en la cámara de partido y luce en la repetición a ras de cancha.

**La pelota no se refleja.** Un segundo punto cítrico en el piso engañaría sobre su altura. Su sombra ya da esa lectura.

**Tope de luz.** El reflejo solo añade hasta que el píxel llega a una luminancia de **0,12**, el p99 actual (contraste 4,6 con la pelota). Donde el atlas ya la supera, el reflejo añade 0. Con eso ningún píxel claro nuevo compite con la pelota. La fórmula vive en una función C# pura, `FloorReflection`, que el shader copia y los tests comprueban.

**El atlas no cambia.** Sus reflejos pintados quedan como veta del barniz. Si al sumar los calculados se ven dobles, se baja el calculado. `ShowCourtAtlasTests` sigue igual.

| Alternativa | Por qué no |
|---|---|
| Reflejo planar (segunda cámara) | Repite el dibujo de cancha, público y ~30 piezas de jugadores, y suma una textura del tamaño de la pantalla |
| Cubemap o sonda | No tiene jugadores ni paralaje correcto y pide una textura nueva |
| Figuras espejadas bajo el piso | ~30 dibujos más, stencil y un piso transparente. Rompe los 2 `MeshRenderer` de la cancha |
| Solo pintar más el atlas | No reacciona a la cámara ni a los jugadores, que es lo que falta hoy |

### 2.3 C · Equipación y raqueta

El detalle se decide **por la espalda y a 65 pt de alto**. Lo que no se distingue ahí debe ganarse su lugar en la repetición o en el retrato.

- **Camiseta:** canesú en la espalda con un tono más profundo del mismo color y una marca abstracta propia de cada atleta. Es geométrica: sin letras, números ni logos.
- **Pantalón:** franja lateral del color de la camiseta, visible al correr y en la estocada.
- **Calcetín:** doble franja. **Zapatilla:** talonera de contraste y suela clara, que es lo que se ve al empujar.
- **Raqueta:** marco en dos tonos, con el tono principal actual en la cabeza y uno oscuro en la garganta, y empuñadura con vendaje. El marco conserva el color que distingue a cada jugador.
- **Brillo:** marco 0,55, suela y punta de la zapatilla 0,25, tela y piel 0. Un punto de luz corre por el marco en el golpe sin ningún efecto extra.

El orden de trabajo es recolorear bandas que ya existen, luego mover filas de vértices y añadir triángulos solo si falta. Tope propio: **5450** triángulos por atleta. El público no cambia.

### 2.4 D · Animación

**D1. El golpe termina.** `HumanReturnStart` pasa de 0,28 a **0,34 s**, sin tocar las dos duraciones. La curva llega al **92 %** de la pose en vez del 72 %, a los 0,36 s, y el regreso acaba a los 0,54 s, justo cuando acaba el `Impact` de `SwingView`. La salida no se acelera y el pico del regreso sube un 4 %, así que hay que vigilar el tope de 8 m/s. El criterio pide 85 % porque `CharacterView` suaviza además la posición de la raqueta en cada cuadro.

**D2. El cuerpo acompaña.** Una clase pura nueva, `FollowThroughPose`, al estilo de `MobilityPose`, entrega pesos a `CharacterView` para los dos jugadores:

| Fase desde el contacto | Qué hace |
|---|---|
| 0–0,12 s | Nada. Peso 0 exacto: la ventana E1 queda igual |
| 0,12–0,34 s | El tronco gira hasta 12° más hacia el golpe, la cadera avanza hasta 4 cm y se levanta el talón de atrás |
| 0,34–0,54 s | El tronco se asienta, la cadera baja 2 cm y vuelve al centro |

- La amplitud crece con la potencia. Dejada: 25 %. Volea: 40 %, corta y firme. Globo: el tronco se abre hacia arriba. Fallo: conserva su gesto actual.
- El giro extra se aplica a la rotación del tronco y **no** al campo `yaw`. `CharacterView.Yaw` mantiene su significado y los límites de `ZBackhandPoseTests` (derecha ≤ 45°, revés ≥ 62°) no se tocan. El informe debe decir que el giro visible supera el valor de `Yaw` en hasta 12°.
- Si el jugador ya corre a la siguiente pelota, el peso baja con la velocidad. Ninguna animación retiene al jugador.

**D3. El punto se celebra con el tronco.** Se amplía `PointReactionPose`, sin cambiar su ventana (de 0,1 s a 0,9 s como máximo), su silencio ni su regla de quedar neutra antes del saque:

- **Ganador:** abre el pecho 8°, gira 10° hacia la raqueta y mantiene el puño. La cabeza conserva su orientación.
- **Perdedor:** hunde el tronco 10° y deja caer el hombro libre.
- **Intensidad según el punto**, no según el estilo ni el nivel: 1,0 en un punto normal y 1,3 si el peloteo fue largo (`LongRally.IsLong`) o si cerró un juego, leído del estado público del partido. El final del partido no entra: es de «VS PSA».
- Caderas y piernas quedan quietas, para que los pies no patinen.

### 2.5 E · Show Court en el Camino

**Sin cambiar dónde se juega nada.** La placa de cualquier etapa cuya sede difiera de la cancha de su capítulo (`stage.Venue != stage.Court`) lleva una etiqueta corta con el nombre de la sede:

```
┌──────────────────────────────────────────┐
│ 16. Gran final · Los Ángeles        ♛    │
│ Lucho Paredes · Completo · Difícil · …   │
│ ▌Show Court                              │
└──────────────────────────────────────────┘
```

- Texto blanco sobre `Chapa` (contraste ≈ 5:1), alineado a la izquierda con las otras líneas. Usa la clave existente `court.theme.show`, que dice «Show Court» en ES y EN, así que no hay textos nuevos.
- Se ve también con la etapa bloqueada: es la meta del Camino.
- Convive con la línea del rival (`career-stage-16-scout`). Las placas tienen alto fijo (50 px, y 64 px con la línea del rival, `Hud.uss:557` y `:572`), así que la placa con etiqueta lleva una clase propia más alta. Las demás no cambian.
- La regla sale de los datos. Si Rafael lleva la Show Court a más etapas, las etiquetas aparecen solas.

Llevar la cancha a más etapas es la **pregunta 1** de §8. No se implementa sin respuesta.

## 3. Reparto: frontend y no frontend

| Trabajo | Tipo | Quién |
|---|---|---|
| Shader Toon y perfiles de luz (A) | Frontend complejo | Claude Opus 5.6 con `/frontend-design` |
| Reflejos (B) | Frontend complejo | Claude Opus 5.6 con `/frontend-design` |
| Remate y celebración (D) | Frontend complejo | Claude Opus 5.6 con `/frontend-design` |
| Equipación y raqueta (C) | Frontend acotado | Claude Sonnet 5.6 con `/frontend-design` |
| Etiqueta de sede (E) | Frontend acotado | Claude Sonnet 5.6 con `/frontend-design` |
| Capturas, medición de rendimiento y evidencia | No frontend | Quien designe SC-PM |
| Cambio de `Venue`, solo si Rafael lo aprueba | No frontend (`Core`) | Quien designe SC-PM |

AGENTS §2 (22 nov) dice que Claude implementa código con Sonnet. El uso de Opus para las piezas complejas viene del encargo del coordinador para esta feature y se declara como excepción en el informe.

**Revisión:** Codex en solo lectura (`gpt-6.2-sol`, esfuerzo `high`) si la cuota de AGENTS §2 lo permite. Si no, revisa Claude y el informe dice que la revisión **no es independiente**.

## 4. Arquitectura

### 4.1 Reglas

- Todo es dibujo. Sin colliders, `Rigidbody`, luces ni sombras reales.
- Nada nuevo escribe en `SimulationHost`, `ShotController`, `RallyDirector`, `SwingView` ni en el reloj. Se lee lo que ya es público.
- Nada nuevo lee la posición de la pelota ni la predicción.
- No cambian los 15 hijos de cada figura (`ReplayBuffer.Parts`), sus nombres, la escala raíz ni las constantes de `SwingView`.

### 4.2 Piezas

| Archivo | Cambio |
|---|---|
| `Runtime/Visual/AthleteLight.cs` | **Nuevo.** Perfil por cancha y `Apply(Material, CourtThemeId)`. Datos puros |
| `Runtime/Visual/FollowThroughPose.cs` | **Nuevo.** Pesos según edad del contacto, potencia, golpe y velocidad |
| `Runtime/Court/FloorReflection.cs` | **Nuevo.** Función espejo del reflejo, tope de luz y uniforms |
| `Runtime/Resources/Visual/Toon.shader` | Términos de §2.1 con valores neutros por defecto |
| `Runtime/Resources/Visual/CobreCourt.shader` | Rama de piso para la Show Court |
| `Runtime/Court/CourtView.cs` | Aplica la luz al construir y pasa las figuras al piso en `LateUpdate` |
| `Runtime/Visual/VisualKit.cs` | `ToonStudio` y raqueta en dos tonos |
| `Runtime/Visual/AthleteModel.cs` | Equipación y máscara de brillo |
| `Runtime/Visual/CharacterView.cs` | `HumanReturnStart`, consumo de `FollowThroughPose` y material del retrato |
| `Runtime/App/PointReactionPose.cs` | Tronco e intensidad |
| `Runtime/Menu/FirstRunFlow.cs` y `Runtime/Resources/Visual/Hud.uss` | Etiqueta de sede (lote 6) |

**Datos para el piso.** Por figura: posición en el suelo, color de camiseta y color de pantalón, en uniforms del material de la cancha. En la repetición las figuras vivas están ocultas, así que `CourtView` lee `ReplayPlayer.Playing` y `Stage.Figure(i)`, que ya son públicos. No hace falta editar ningún archivo `Replay*`. Si una figura está oculta, su intensidad es 0.

**Orden de animación.** `CharacterView` dibuja la pose con `FollowThroughPose` dentro. Después actúa `PointReactionPose` (orden 50), que no hace nada mientras `Swinging` es verdadero. No pueden sumarse.

**Interruptor de emergencia.** `FloorReflection.Enabled` y `AthleteLight.Enabled`, como `PointReactionPose.Enabled`. Sirven para comparar antes y después y para apagar una pieza si el iPhone no la aguanta. No son ajustes del jugador.

### 4.3 Presupuesto en iPhone

| Recurso | Tope |
|---|---|
| Dibujos nuevos | **0** |
| `MeshRenderer` de la cancha | 2, como hoy |
| Texturas y `RenderTexture` nuevas | 0 |
| Pases por shader | 1 |
| Muestras de textura en el piso | 2 (hoy 1), solo en la Show Court |
| Sobredibujo | El mismo: el piso ya es opaco y se dibuja una vez |
| Triángulos por atleta | ≤ 5450 |
| Memoria por cuadro en C# | 0 bytes |
| p95 de cuadro en iPhone | ≤ 16,7 ms, y no más de 1 ms sobre la medición del lote 0 |

La rama del piso va protegida por tema y posición, para que las otras tres canchas no paguen el cálculo. Si el p95 no cumple, se quita en este orden: la muestra del frontis (queda su color medio), los focos y las cápsulas.

**Exportación de RAL-212.** El clip vuelve a dibujar la escena desde la cámara de la repetición, así que hereda luz y reflejos sin trabajo extra. También hereda su costo: se comprueba en el lote 7 si RAL-212 ya está en `main`.

## 5. Criterios de aceptación

**Comunes**

1. La simulación, los hashes de AGENTS §5, `DefaultPreset.json` y los tests existentes no cambian. Ningún test se edita para que pase.
2. Capturas en iPhone SE (375×667) y iPhone 16 Pro (402×874), en ES y EN cuando haya texto, con antes y después desde el mismo cuadro y semilla.
3. En esas capturas la pelota conserva su relleno `214,235,38` y su tamaño.

**A. Luz**

4. Con los valores por defecto del shader, el color calculado es igual al de hoy con tolerancia 1/255 en una tabla de normales y vistas.
5. La luz nueva no cambia la pelota, los jugadores en Cobre ni el retrato del selector.
6. Las cuatro canchas tienen perfiles distintos. En Show, el contraluz es más frío que en Cobre: su azul supera a su rojo.
7. En la Show Court, la espalda de cada camiseta conserva al menos el 75 % de la luminancia de hoy, y la distancia de color entre las camisetas de los dos jugadores sigue siendo ≥ 0,45.
8. Cambiar de cancha no crea materiales nuevos.

**B. Piso**

9. Ningún píxel del piso supera la luminancia 0,12 por culpa del reflejo. Donde el atlas ya la supera, el reflejo añade 0.
10. Con la cámara de partido, el contraste de la pelota con el piso reflejado es ≥ 4,5 en una malla de posiciones. Donde el atlas ya está por debajo (su píxel más claro da 3,5), queda exactamente como hoy.
11. La aportación del frontis es 0 por encima de 2,5 m reflejados: no se lee «SQUASH TITANS» en el suelo.
12. La mancha de un jugador nace a menos de 5 cm de sus pies, se alarga hacia la cámara y desaparece cuando la figura está oculta.
13. En la repetición, las manchas siguen a las figuras de la repetición.
14. Barrio, Cobre y Noche se ven igual que hoy. Paredes, chapa, líneas y pasillo no reciben reflejo.
15. Se cumplen los topes de §4.3.

**C. Equipación y raqueta**

16. Cada atleta queda en ≤ 5450 triángulos, con 15 piezas, el centro de las cuerdas libre y los contrastes que ya fijan sus tests.
17. Los cuatro atletas tienen marcas de espalda distintas entre sí, sin letras ni números.
18. El brillo es 0 en piel y tela y mayor que 0 en marco y zapatillas.
19. De espaldas, en la captura del SE, se distinguen canesú, franja del pantalón y marco en dos tonos.

**D. Animación**

20. La raqueta humana alcanza ≥ 85 % de su pose final en drive y globo, con derecha y revés, y para zurdos y diestros.
21. `FollowThroughPose` vale 0 exacto hasta los 120 ms y vuelve a 0 a los 540 ms.
22. `ZE1ContactWindowTests`, `ZAthleteStrokeTests`, `ZE1StrokePoseTests`, `ZBackhandPoseTests` y `ZCharacterFeelTests` pasan sin editarse.
23. Con la pausa puesta, la pose queda quieta.
24. La celebración mueve el tronco, no mueve los pies, dura ≤ 0,8 s y es neutra antes del saque. `ZPointReactionPoseTests` pasa sin editarse.
25. Un peloteo largo se celebra con más amplitud que un punto normal, y la amplitud no depende del estilo ni del nivel del rival.
26. Un partido completo con las animaciones activas y otro sin ellas dan la misma traza de simulación.

**E. Camino**

27. La etiqueta aparece solo en las etapas con `Venue != Court`. Hoy, solo en la 16.
28. Se lee entera en ES y EN en ambos teléfonos, con la etapa bloqueada, por jugar y ganada, y con la línea del rival visible.
29. Tocar la etiqueta equivale a tocar la placa, y arrastrar sobre ella no inicia el partido.
30. Orden, rivales, dificultad, formato y progreso guardado no cambian.

## 6. Plan TDD por lotes

En cada lote: test en RED por aserción, guardado en `docs/validation/evidence/2026-12-21-pase-pro-3d-show-court/red.tsv` antes de implementar; luego GREEN; luego capturas. Commits pequeños. Lock de Unity según AGENTS §3. La implementación empieza desde las **00:10 del 22 dic** (Chile) y la hace otro agente.

| Lote | Contenido | Tests nuevos | Depende de |
|---|---|---|---|
| 0 | Línea base: capturas de antes, conteo de triángulos y medición con `ZVisualPerf` en la Show Court. Sin código de producto | — | — |
| 1 | Luz: shader Toon, `AthleteLight` y `ToonStudio` | EditMode `AthleteLightTests`; PlayMode `ZAthleteLightTests` | 0 |
| 2 | Remate: `HumanReturnStart` y `FollowThroughPose` | EditMode `FollowThroughPoseTests`; PlayMode `ZFollowThroughTests` | 0 |
| 3 | Equipación y raqueta | PlayMode `ZProKitTests` | 1 |
| 4 | Piso: frontis, chapa, focos y tope de luz | EditMode `FloorReflectionTests`; PlayMode `ZFloorReflectionTests` | 0 |
| 5 | Piso: jugadores en vivo y en repetición. Celebración del punto | Amplía `ZFloorReflectionTests`; PlayMode `ZPointCelebrationTests` | 2, 4 |
| 6 | Etiqueta de sede en el Camino | PlayMode `ZCareerVenueTagTests` | «VS PSA» y RAL-212 fusionadas, o turno acordado |
| 7 | Integración con `main`, capturas finales, medición, puertas e informe | — | 1–5, y 6 si ya se puede |

El lote 6 puede ir en una PR aparte para no frenar el resto. Si hay que recortar, el orden de valor es 4, 5, 1, 2, 3, 6.

**Ejemplos de RED válido**

- Lote 1: «la Show Court tiene un contraluz más azul que rojo» falla porque el material conserva `(1, .88, .72)`.
- Lote 2: «la raqueta alcanza el 85 % de su pose» falla con ≈ 0,7.
- Lote 4: «el piso cerca de la chapa recibe rojo reflejado» falla con 0.

Para que el RED sea por aserción y no por compilación, el tipo nuevo se crea primero con valores neutros.

### 6.1 Qué se prueba sin iPhone

- **EditMode** corre sin gráficos: perfiles, curvas y función espejo del reflejo. **PlayMode:** poses, continuidad, presupuesto de malla y dibujo, repetición y traza idéntica.
- La función C# y el shader pueden separarse sin que un test numérico lo note. Un test con gráficos dibuja unos puntos del piso y los compara con `FloorReflection`, con tolerancia 4/255.
- **Capturas** con `scripts/capture.sh` y un método nuevo en `Tests/Capture/ZDeviceCapture.ProPass.cs`: saque, peloteo, remate de derecha y revés, celebración, repetición a ras de cancha, retrato, y lista del Camino en ES y EN.
- **Cuatro puertas** sobre el head final integrado: `scripts/test.sh editmode`, `scripts/test.sh playmode`, `scripts/autoqa.sh mvp` y `scripts/check-release.sh`.
- AutoQA solo es obligatorio si cambia timing, gesto o contrato, y aquí no cambian. Se recomienda correrlo una vez en el head final, porque el lote 2 toca la vista que sigue al golpe.
- Rigen las reglas de AGENTS §2–§3 sobre fallas: parar y registrar. Solo `ZBoastPreviewTests` admite una repetición.

### 6.2 Con iPhone físico

La instalación necesita una ventana coordinada con Rafael (AGENTS §8).

1. Tres peloteos en la Show Court: ¿la pelota se sigue tan fácil como antes?
2. ¿El piso parece barniz y no agua ni espejo?
3. ¿Los pies se ven apoyados al correr y en la estocada?
4. Golpe fuerte de derecha y de revés: ¿el gesto termina sin sentirse más lento?
5. Repetición a ras de cancha: ¿los reflejos siguen a los jugadores?
6. Partido completo: 60 fps sostenidos y temperatura normal.
7. Barrio, Cobre y Noche: ¿los jugadores siguen bien iluminados?
8. Camino: ¿se entiende que la final es en la Show Court?

## 7. Riesgos y límites de archivos

| Archivo | Esta feature | VS PSA | RAL-212 |
|---|---|---|---|
| `Toon.shader`, `CobreCourt.shader`, `VisualKit.cs`, `AthleteModel.cs`, `CourtView.cs` | **Dueña** | No toca | No toca |
| `CharacterView.cs`, `PointReactionPose.cs`, `MobilityPose.cs` | **Dueña** | Solo lee | No toca |
| `RacketGreetingPose.cs`, `CareerPresentation.cs`, `MatchIntro*`, `MatchCelebration*` | No toca | **Dueña** | No toca |
| `FirstRunFlow*.cs` | Solo lote 6: placa de etapa | **Dueña** | No toca |
| `Hud.uss` | Solo lote 6: una regla nueva | Según su spec | La edita |
| `Replay*`, `Clip*`, `RallyHud*`, `LocStrings.cs`, `AppBootstrap.cs` | No toca | Según su spec | **Dueña** |

La columna de RAL-212 sale de su diff en `0cc424b3`. La de VS PSA sale de su encargo: el 21 dic a las 22:03 su rama no tenía commits ni spec, así que hay que **revisarla antes del lote 6**.

| Riesgo | Respuesta |
|---|---|
| `FirstRunFlow.cs` y `Hud.uss` los editan varias features | El lote 6 va último, sobre `main` con «VS PSA» y RAL-212 fusionadas. Solo toca la creación y el refresco de la placa |
| El cartel de la final tampoco nombra la cancha | Es de «VS PSA». Se le pide por el coordinador que muestre `CourtThemes.DisplayName(stage.Venue)` |
| «VS PSA» añade una celebración de partido | `PointReactionPose` sigue sin actuar en `MatchOver`. «VS PSA» no edita `PointReactionPose` ni anima entre puntos |
| `CourtView` depende de `ReplayPlayer.Stage` | RAL-212 conserva ese miembro. Se vuelve a compilar y probar al integrar |
| El material Toon es compartido | Neutros por defecto, `ToonStudio` para el retrato y criterios 4 y 5 |
| El remate choca con el tope de 8 m/s | Se adelanta `HumanReturnStart` hasta cumplir, sin bajar del 85 %. Si no cabe, se para y se informa. El test no se toca |
| El reflejo cuesta más de lo previsto en el iPhone | Orden de recorte de §4.3 |
| Dos features quieren Unity a la vez | Lock compartido, sin excepciones |

**Si se agota la ventana de uso de Claude:** detenerse, dejar el trabajo en un commit local con su estado, e informar la hora de reinicio. No se cambia de modelo para seguir.

## 8. Preguntas abiertas

Ninguna impide empezar los lotes 0 a 5.

1. **¿En qué etapas se juega en la Show Court?** Cambiarlo no toca reglas, dificultad ni orden, pero sí un criterio aprobado de RAL-209 y dos tests, por lo que necesita un sí de Rafael.
   - **A.** Solo la Gran final, como hoy. Es lo que se implementa si no hay respuesta.
   - **B.** Semifinal y final, 15 y 16. **Recomendación de Claude:** más presencia, sin que la final deje de ser especial.
   - **C.** Los jefes de cada capítulo: 4, 8, 12 y 16. Se ve antes, pero rompe la cancha propia de cada región.
   - **D.** Todo el capítulo IV, 13 a 16. Da una cancha por capítulo y diluye la final.
2. **¿La luz nueva va en las cuatro canchas o solo en la Show Court?** La spec propone las cuatro, con Cobre igual que hoy.
3. **¿La celebración puede ser más amplia en los puntos importantes?** SC-Lead decidió el 1 dic un gesto igual para todos los estilos y niveles. Esta spec lo respeta y añade diferencia solo por la importancia del punto.
4. **¿El lote 6 va en esta PR o en otra?** Depende de cuándo se fusionen «VS PSA» y RAL-212.
