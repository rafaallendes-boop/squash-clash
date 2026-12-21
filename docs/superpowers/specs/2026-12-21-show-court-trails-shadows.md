# SP-93 · Show Court tipo PSA, estelas y sombras

21 dic 2026 · base `d3c96308` · rama `rafaallendes-boop/feat-show-court-estelas`. Objetivo aprobado por Rafael el 20 dic 2026, transmitido por SC-Lead (brief SP-93). Autoría: Claude (Opus 5.5), así que la revisión de Claude no es independiente. Las decisiones de diseño de este documento las tomó Claude dentro del brief y Rafael puede cambiarlas.

Sigue a [Canchas nuevas](2026-12-13-canchas-design.md): misma arquitectura (tema como datos, un atlas por cancha y una paleta de vértices para `CobreClub`).

## 1. Qué es

1. **Una cuarta cancha, «Show Court»**, de exhibición tipo PSA: frontis azul marino oscuro, piso oscuro brillante, líneas rojas vivas, la marca del torneo «SQUASH TITANS» en el frontis e iluminación de estadio. Se elige en Ajustes y en «Prepara el partido», y es la cancha de la **Gran final** del Camino a Los Ángeles (etapa 11).
2. **Estelas y sombras**, como capa visual pura: una estela blanca de la pelota más marcada y limpia, un rastro sutil de la raqueta en los swings rápidos y una sombra suave (*blob shadow*) bajo los jugadores.

## 2. Qué no es

- **No cambia el juego.** No toca dimensiones, física, colisiones, solver, timing, reloj, IA, reglas, `RallyParams`, `DefaultPreset.json`, SimulationKey ni umbrales (AGENTS §3, §4, §7). Ningún hash de §5 cambia. Las claves `aids.*` del preset no cambian: la estela sigue encendida y con la misma duración (`aids.trailSeconds`).
- **La final sigue siendo la misma final.** `CareerStage.Court` y `CourtThemes.ForStage` no cambian, así que el capítulo, el jefe, el factor de dificultad, el público por etapa y el mejor de tres quedan idénticos. Solo cambia **dónde se dibuja** el partido: `CareerStage.Venue`.
- **Cobre queda idéntico.** Los hashes de la malla y del vidrio de Cobre y el SHA-256 de `Cobre.png` siguen fijados por sus tests.
- **No usa marcas reales.** Ni PSA, ni sponsors, ni logos de ciudades. «SQUASH TITANS» es el nombre oficial de la app (registro del 15 dic).
- **No usa arte comprado ni descargas.** El atlas sale del mismo generador procedural (`node scripts/art/make-cobre-atlas.mjs --theme show`, que delega en `scripts/art/court-theme-atlas.mjs`), con una tipografía de palo propia dibujada en el generador.

**Sería un fracaso aunque funcione si** la pelota se lee peor que en Cobre en alguna superficie, la marca invade la zona de juego del frontis, o la cancha parece genérica o infantil.

## 3. Diseño visual de la Show Court

**Idea.** Una final de exhibición televisada: la cancha es una caja azul noche bajo una parrilla de luces blancas. Toda la audacia va en una sola pieza, la marca en el friso; lo demás queda sobrio para que la pelota cítrica sea lo más brillante del cuadro.

| Token | Valor | Uso |
|---|---|---|
| Azul frontis | `#16264F` → `#24396E` bajo la luz | Zona jugable del frontis |
| Azul lateral | `#0F1A38` → `#1C2C58` | Zona jugable de las laterales, más oscura para separar planos |
| Friso | `#0B142E` | Franja fuera de juego, sobre la línea de fuera |
| Rojo línea | `#E8262E` | Tin, servicio, fuera y líneas de piso (`CourtPalette.Line`) |
| Rojo tin | `#B3121C` → `#D5222B` | Placa del tin |
| Piso | `#2A2226` con reflejos fríos `#9FB4E0` | Madera teñida oscura y barnizada |
| Blanco marca | `#F4F6FB` | «SQUASH TITANS» y luces |

- **Frontis.** Azul marino liso, sin rayones ni marcas de pelota, con un brillo suave hacia el centro como el de un foco cenital. La zona jugable (bajo 4,57 m) no lleva texto ni logos: queda limpia para la pelota y los marcadores de golpe.
- **Marca.** «SQUASH TITANS» en blanco en el friso del frontis, entre dos barras rojas, con una tipografía de palo propia: condensada, recta, con inclinación deportiva. El tin repite la marca en blanco sobre rojo, y la banda tras el vidrio y el panorama la llevan también.
- **Piso.** Madera oscura de tablas estrechas, barnizada: dos o tres reflejos largos y fríos de la parrilla de luces corren hacia el frontis y una franja azulada refleja el frontis junto a la pared. Así «brilla» sin shaders nuevos.
- **Líneas.** Rojo vivo en todas las líneas, igual que en una show court real.
- **Iluminación.** Rig nuevo `LightRig.Gantry`: una parrilla negra sobre la galería del frontis, con dos filas de focos LED blancos fríos, columnas a los lados y halos suaves en el pase transparente. El shader proyecta sobre el panorama una banda de luz a la altura de la parrilla.
- **Entorno.** Panorama de arena a oscuras: gradas superiores en silueta, puntos de luz de teléfonos y una cinta LED roja con la marca. Público lleno (4 filas, sin pasillos ni banderines), camisetas de colores apagados y acento rojo. Aplauso ×1,25, como Noche y bajo el tope de mezcla.
- **Contraste.** El relleno cítrico de la pelota contra el azul y el piso oscuro supera con creces el de Cobre (lo mide `ShowCourtAtlasTests`). Las figuras ya tienen luz de borde cálida (`VisualKit.Toon`), que se recorta sobre el azul. El HUD dibuja sobre sus propios paneles, así que no depende del fondo; se verifica en las capturas.

## 4. Selector y final

- **Clave** `show`, guardada en `sc.court.theme` como las demás. Un valor desconocido sigue leyéndose como Cobre.
- **Nombre:** «Show Court» en español y en inglés (`court.theme.show`). Es el término del squash profesional en los dos idiomas, como «Drive» en el selector de jugador.
- **Abierta desde el inicio**, como las otras tres (PO, 13 dic: «Abierta desde el inicio»).
- **Ajustes:** «Cancha» recorre Cobre → Club del barrio → Noche en Los Ángeles → Show Court → Cobre. Los tests del ciclo de tres (`CourtThemeTests.Next_…` y `ZCourtSettingsTests.SettingsCourt_CyclesAllThree`) se amplían a cuatro pasos; conservan todas sus aserciones anteriores salvo la vuelta Noche → Cobre, que ahora pasa por Show Court. Es el cambio de producto que pide el brief, no un ajuste para pasar.
- **«Prepara el partido»:** cuarta tarjeta, `match-setup-court-show`, con la muestra de su paleta. Debe caber en SE y Pro en los dos idiomas.
- **Final:** `CareerStage.Venue` es `Show` para la etapa 11 (`BestOfThree`) y `Court` para las demás. `FirstRunFlow.StartMatch` construye `careerMatch?.Venue`. La revancha de la final repite la Show Court. Los cuartos y la semifinal siguen en Noche.

## 5. Estelas y sombras

- **Estela de la pelota** (`LegibilityAids`, `BallTrailLook`). Blanca, con la cola transparente y la cabeza casi opaca (α 0,92), y un ancho de 1,6 diámetros visuales que se afina hacia la cola. Debajo, una segunda línea de tinta (`Ball trail edge`) un 60 % más ancha y con α 0,32 la recorta sobre paredes claras (Club del barrio). Mismos puntos, misma duración, mismo encendido y misma pausa que hoy.
- **Rastro de raqueta** (`CharacterView`, `RacketTrailLook`). Sigue siendo la línea `Racket trail` que graba la repetición, con las mismas reglas de encendido (al hacer el swing, nunca sobre la pelota en el contacto). Su opacidad ahora depende de la velocidad de la cabeza de la raqueta: 0 bajo 2,5 m/s, sube suave hasta 7 m/s y nunca pasa de α 0,5. Es más angosta (0,06–0,11 m). Conserva el tono de cada caso, aclarado hacia el blanco: cálido el humano, frío el rival, dorado el perfecto y gris el fallo.
- **Sombra bajo los jugadores** (`VisualKit.ContactShadow`, `BlobShadowLook`). La misma pieza `Contact shadow`, con una textura nueva `Blob shadow`: núcleo de α 0,62 que se desvanece con una curva gaussiana hasta 0 en el borde, y una huella un poco mayor (1,10 × 0,80 m) para que se lea sobre el piso oscuro. No proyecta ni recibe sombras reales, así que el costo es el mismo quad.

## 6. Tests (TDD)

RED antes de implementar, por aserción:

- **EditMode** `ShowCourtThemeTests`: clave, parseo, apertura, ciclo de cuatro, nombres ES/EN, `Venue` de las 11 etapas sin cambiar `Court`, capítulo, jefe ni `ForStage`. `ShowCourtAtlasTests`: atlas de 1024², frontis azul marino y oscuro, piso oscuro con reflejos, marca blanca en el friso y en el tin, zona jugable sin marca, legibilidad de la pelota ≥ Cobre en las tres superficies. `ShowCourtPaletteTests`: línea roja viva, rig `Gantry`, halo, sin banderines, aplauso dentro del tope. `TrailShadowLookTests`: estela blanca, perfil de opacidad del rastro por velocidad y perfil de la sombra.
- **PlayMode** `ZShowCourtTests`: la malla de la Show Court difiere de las otras tres y lleva la parrilla; el ciclo y el guardado en Ajustes; «Jugar» construye la Show Court; la tarjeta nueva y su ajuste en SE; la final construye la Show Court y la semifinal Noche; la estela blanca y su borde en juego; el rastro sutil en un golpe fuerte; la sombra `Blob shadow` bajo las dos figuras.

## 7. Evidencia

- `docs/validation/evidence/2026-12-21-show-court-trails-shadows/red.tsv` y `green.tsv`.
- Capturas de SE (375×667) y Pro (402×874) con `scripts/capture.sh show-court <dir> SquashClash.Capture.ZDeviceCapture.ShowCourtLooks`: en juego, en la final y en Ajustes en español e inglés.
- Puertas completas sobre el head final: EditMode, PlayMode, check-release y AutoQA.

## 8. Fuera de alcance

- La medición de cuadros y del peso en el iPhone (ventana §8).
- Paredes de vidrio reales, reflejos dinámicos o shaders nuevos de piso.
- Cambiar los otros paneles de la final (póster, copa) o la cancha de las etapas 9 y 10.
