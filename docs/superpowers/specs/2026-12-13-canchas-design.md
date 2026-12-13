# Canchas nuevas · diseño

13 dic 2026. Rama `feat/court-themes`, sobre `feat/road-to-la` @ `6613cf8c`.

**Origen.** Rafael, literal: «sigue avanzando en lo que son los diseños de nuevas canchas y ver como integrarlo». Antes había dicho que Squash Kings y Squashy! están «muy adelantados en varios tipos de cancha, el camino, el torneo». Las decisiones de este documento son **DELEGADAS a Claude** (delegación del 10 dic) mientras Rafael prueba la build 1875. Él puede cambiar cualquiera.

## 1. Para qué

- **Que el Camino a Los Ángeles se vea como un viaje.** Hoy las 8 etapas se juegan en la misma cancha. Si el lugar cambia, avanzar se siente como progreso.
- **Igualar a la competencia en variedad sin perder lo que nos distingue.** Hay que mantener una identidad propia, adulta y legible, y no caer en lo infantil que a Rafael no le gustó de Squashy!.
- **Dar una recompensa visible:** las canchas que alcanzas en el camino quedan disponibles para el juego libre.

## 2. Qué no es

- **No cambia el juego.** En el squash real todas las canchas miden lo mismo: 6,40 × 9,75 m. No se tocan dimensiones, física, solver, `DefaultPreset.json`, SimulationKey, timing, reloj ni `RallyParams` (AGENTS §4). Ningún hash de §5 cambia.
- **No usa modelos 3D nuevos, arte comprado ni descargas.** Todo sale del mismo generador procedural (`scripts/art/make-cobre-atlas.mjs`) y de la geometría de paneles de `CobreClub`.
- **No usa marcas.** Nada de «LA28», aros olímpicos, logos de ciudades, equipos ni sponsors reales. La cancha de Los Ángeles se reconoce por el horizonte, las palmeras y la noche, no por un logo.
- **No toca los códigos de reto.** El aspecto de la cancha no viaja en el código.

**Sería un fracaso aunque funcione si:**
- la pelota se lee peor en alguna cancha;
- el iPhone baja de 60 cuadros por segundo;
- una cancha se ve infantil o genérica.

## 3. Las tres canchas

| | **Club del barrio** | **Cobre** (la actual) | **Noche en Los Ángeles** |
|---|---|---|---|
| Etapas | 1–3 (Ñuñoa, Viña, Concepción) | 4–6 (Santiago, Mendoza) | 7–8 (Los Ángeles) |
| Hora | Mediodía | Atardecer | Noche |
| Frontis | Yeso cálido gris claro, gastado, con marcas de pelota | Terracota (actual) | Gris azulado frío, liso, de exhibición |
| Piso | Madera clara, rayada por el uso | Miel (actual) | Madera oscura pulida, con brillo frío |
| Fondo (panorama) | Cordillera nevada de día, cielo celeste y techos de zinc | Andes al atardecer (actual) | Horizonte urbano de noche con ventanas encendidas, palmeras en silueta y cerros oscuros |
| Luces | Tubos fluorescentes, sin torres | Torres cálidas (actual) | Torres blancas frías, más altas, con halo |
| Público | Escaso: una fila, con huecos | Actual | Lleno: 4 filas, sin pasillos vacíos, con banderines de colores sin texto |
| Acento | Verde cancha | Cobre / bronce (actual) | Dorado (final) |
| Tono | Humilde, de barrio | Cálido, andino | Grande, de final |

**Juego libre («Jugar»).** Cobre sigue siendo la cancha por defecto. **Actualizado el 13 dic (PO):** las tres canchas están abiertas desde el inicio. Tras probar la build 1884, Rafael dijo, literal: «En ajustes solo hay 2 canchas. Falta la de Los Ángeles. Además, podría ser que al iniciar el juego te aparezca el selector de personaje, y selector de cancha. Con la opción de saltárselo». A «¿Cuándo se abre la cancha de Los Ángeles?» eligió «Abierta desde el inicio», y a «¿Cuándo aparece el selector?», «Al tocar «Jugar»». «Cancha» en Ajustes recorre Cobre → Barrio → Noche → Cobre; el camino sigue usando la cancha de su tramo (`ForStage`). La elección se guarda en el teléfono (`sc.court.theme`). El menú de inicio mantiene su póster actual.

**Audio (opcional, misma rama).** El volumen de los aplausos sigue el tamaño del público: ×0,6 en Club del barrio, ×1 en Cobre y ×1,25 en Noche, sin superar el tope de mezcla de N1.

## 4. Enfoques considerados

1. **Tema como datos (elegido).** Un `CourtTheme` reúne un atlas propio (`Visual/Court-<id>.png`, 1024², con el mismo diseño de parches que `Cobre.png`) y una paleta para los colores de vértice de `CobreClub`: el carbón, el bronce, la lámpara y los demás tonos que hoy son constantes, además de las camisetas del público. También define la densidad del público (filas y huecos) y el aspecto de las torres de luz.
   - Se carga solo el atlas de la cancha activa.
   - Las mallas, los materiales y las llamadas de dibujo son las mismas, así que el rendimiento queda igual.
   - El generador `.mjs` gana un parámetro de tema y produce los tres atlas.
2. **Solo teñir con el shader.** Un atlas y un color de ajuste por tema. Es lo más barato, pero no cambia el panorama: Los Ángeles seguiría teniendo los Andes detrás. Se descarta porque no cumple el «viaje».
3. **Escenas o prefabs con modelos.** Da más libertad visual, pero rompe el estilo procedural y el presupuesto de triángulos, exige un flujo de arte que no tenemos y pesa más. Se descarta.

## 5. Integración

- **Núcleo** (`Core/Court/CourtTheme.cs` o equivalente). Define el `enum CourtThemeId { Barrio, Cobre, Noche }`, el mapeo `ForStage(index)` (0–2 → Barrio, 3–5 → Cobre, 6–7 → Noche) y la regla de desbloqueo a partir de `CareerLadder`. Lleva tests de EditMode.
- **Runtime.**
  - `CourtView.Build(d, theme)` recibe el tema.
  - `CobreClub` deja de usar constantes de color y lee la paleta del tema. Cobre debe quedar idéntico píxel a píxel con su paleta, y un test de captura lo fija.
  - El cambio de cancha solo ocurre entre partidos (al empezar un partido del camino o al elegirla en Ajustes), nunca durante un punto.
  - La repetición usa la cancha del partido.
- **Selección.**
  - `FirstRunFlow.StartMatch` con una etapa usa `ForStage`.
  - «Jugar», «Entrena tu golpe» y los retos usan la cancha elegida en Ajustes.
  - La métrica es `court`/`theme-<id>` al construir.
- **Legibilidad.** Un test calcula, para cada tema, el contraste entre el color de la pelota (cítrico con borde tinta, `CobreBall.shader`) y los colores medios del frontis, el piso y las laterales. Debe ser ≥ al de Cobre en cada superficie. Si una cancha queda por debajo, se ajusta la cancha, nunca el umbral.
- **Rendimiento.** Se mide p95 de cuadro, de GPU y llamadas de dibujo por tema con el arnés de `ZVisualPerf`. La tolerancia es ±5 % respecto de Cobre. La medición en el iPhone queda para la ventana §8 siguiente.
- **Peso.** Cada atlas PNG pesa ~1–2 MB. El tamaño de la app se declara en el informe.

## 6. Orden de trabajo

1. **Prototipo descartable:** los dos atlas nuevos y sus paletas, y capturas en el juego (402×874 y 375×667) de las tres canchas desde la cámara de juego, para que Rafael elija o corrija antes de integrar. Sin tests.
2. **Con el visto bueno de Rafael:** la integración completa de §5 con TDD, puertas completas y capturas.
3. **Instalación** en el iPhone en una ventana §8.

## 7. Queda para quien construye

Los detalles de los panoramas: forma del horizonte, número de palmeras, textura del yeso. También la tipografía y los banderines del público, y el texto exacto de «Cancha» en Ajustes (ES/EN). Todo dentro de las reglas de §2.

## 8. Implementado

13 dic, rama `feat/court-themes` (plan `docs/superpowers/plans/2026-12-13-canchas.md`). Autoría: Claude (Sonnet), así que la revisión de Claude no es independiente. Todas las decisiones de abajo son **DELEGADAS a Claude** (delegación del 10 dic) y Rafael puede cambiarlas.

- **Hecho:** `CourtThemes` (reglas, núcleo), `CourtPalette` (colores de vértice, público, torres y aplauso por tema), tres atlas de 1024² (`Cobre.png` intacto, `Court-barrio.png`, `Court-noche.png`) generados por `scripts/art/make-cobre-atlas.mjs --theme …`, `CourtView.Build(d, tema)`, cambio de cancha solo al empezar un partido o un entrenamiento, «Cancha» en Ajustes y el volumen del aplauso según el público.
- **Cobre idéntico:** un test fija el hash SHA-256 de la malla del club y del vidrio (medido sobre `bec9cdae`) y el del archivo `Cobre.png`.
- **Legibilidad:** la regla se mide sobre la zona jugable de cada parche (frontis bajo el friso, piso entero, lateral bajo el revestimiento inclinado), porque `CourtView` pinta esas superficies con tinte de vértice blanco: el atlas es lo único que cuenta. Cuenta el mejor contraste WCAG entre el relleno de la pelota y su borde de tinta. Barrio y Noche quedan sobre Cobre en las tres superficies; Noche usa paredes laterales oscuras para ganar contraste con el relleno cítrico.
- **Rendimiento (editor, no iPhone):** dentro de ±5 % de Cobre en cuadro p95, GPU p95 y llamadas de dibujo. La medición en el iPhone queda para la ventana §8.
- **Peso:** los PNG fuente pesan 1,26 MB (Barrio) y 1,07 MB (Noche). En iOS la importación usa ASTC 6x6: unos 0,6 MB por atlas en la build. No se hizo build nativa; el delta real se mide con la próxima build.
- **Aplauso:** ×0,6 en Barrio, ×1 en Cobre y ×1,25 en Noche, con tope en el nivel más alto que ya prueba el test de mezcla de N1 (`.11`).
- **Pendiente conocido, anterior a este cambio:** en el Pro (402 pt) y en español, el segmento «Automático (iPhone)» de Ajustes queda cortado (155,5 contra 147,0). Se midió sobre el commit anterior al botón. No se tocó.

## 9. Cambios del 13 dic (encargo T)

Rama `feat/match-setup`, sobre `feat/court-themes`. Autoría: Claude (Sonnet), así que la revisión de Claude no es independiente. Decisiones **DELEGADAS a Claude**:

- **Canchas abiertas:** `CourtThemes.IsUnlocked` devuelve verdadero para las tres (cita del PO en §3 y en `docs/reviews/2026-11-18-po-approvals.md`). El parámetro del camino se conserva en la firma para poder cerrar una cancha de nuevo sin tocar a los llamadores.
- **«Prepara el partido»** (`match-setup-layer`): aparece solo al tocar «Jugar» en el menú, nunca antes de ver el tutorial (la primera partida sigue el flujo de siempre) y no en Camino, Entrena tu golpe, Revancha ni Reto. «Jugar» guarda y empieza; «Saltar» empieza con lo guardado y descarta lo no confirmado; «Volver» regresa al menú. El interruptor «Mostrar antes de jugar» (`sc.match.setup`, por defecto sí) se guarda al tocarlo, también si luego se pulsa «Saltar», y está además en Ajustes.
- **Jugador:** fila compacta con flechas en vez del selector completo, que tiene un estudio 3D con cámara y textura propias y no cabe bajo el selector de cancha en el SE. Usa el mismo `PlayerSelection`, la misma clave y el mismo guardado (`PlayerPicker.Commit`), sin duplicar lógica.
- **Cancha:** tres tarjetas con una muestra de su paleta (acento, lámpara y tono más oscuro). Guardan en `sc.court.theme` al pulsar «Jugar».
- **Métricas** (`match-setup`): `open`, `play`, `skip`, `back`, `player-<id>`, `court-<clave>` (las dos, al jugar) y `show-on|off`.
- **Ajustes:** el segmento «Automático (iPhone)» se cortaba en el Pro en español (155,5 frente a 147,0). Se corrigió con tipo de 14 px y un `flex-grow` de 2,2 en ese segmento; un test mide los tres segmentos en las dos pantallas y los dos idiomas.
