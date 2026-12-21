# SP-97 · Jugador 3D estilizado pulido

21 dic 2026 · base `48c60009` · rama `rafaallendes-boop/feat-jugador-3d-estilizado`. Objetivo aprobado por Rafael el 21 dic 2026 a las 07:58 hora de Chile, transmitido por SC-Lead (brief SP-97). Autoría: Claude (Opus 5.5), así que la revisión de Claude no es independiente. Las decisiones de diseño de este documento las tomó Claude dentro del brief, y Rafael puede cambiarlas.

Cierra el salto visual de la Show Court (#264, [SP-93](2026-12-21-show-court-trails-shadows.md)) y de las animaciones de movilidad (#265, [SP-94](2026-12-21-player-mobility-animations.md)). Diseño hecho con `/frontend-design`, llevado a 3D.

## 1. Problema

Las figuras actuales («Cobre», `AthleteModel`) ya tienen ropa, cara y peinado por perfil, pero se leen como un muñeco de juguete junto a la Show Court:

- **La cabeza es enorme.** Mide 0,42 m de ancho con orejas y banda, casi lo mismo que los hombros (0,43 m). El cuerpo mide unas 4 cabezas.
- **El torso es un cilindro.** Pecho y espalda son simétricos, no hay hombros. En los perfiles delgados el brazo cuelga por fuera del torso (articulación en ±0,205 m, torso de 0,185 m), y se ve el corte.
- **La raqueta es redonda y con puente.** Aro casi circular, una barra recta de garganta y cuatro cuerdas por lado. Desde la cámara de partido se lee como una paleta.
- **Las zapatillas del rival son un bloque negro.** La suela y el empeine tienen casi la misma luminancia, así que el pie pierde el contacto con el piso oscuro de la Show Court.

Capturas de la base en `docs/validation/evidence/2026-12-21-stylized-3d-player/antes/`.

## 2. Objetivo visual

**Idea: «atleta de transmisión».** Los jugadores deben leerse como en una final televisada: un cuerpo atlético con proporciones creíbles y una raqueta de squash reconocible, dibujados con la misma piel toon (`VisualKit.Toon`) y la luz de borde cálida que ya recortan sobre el azul de la Show Court.

Toda la audacia va en la **silueta**: hombros con deltoides, pecho adelante, cintura en V, cabeza más chica y raqueta lágrima. El color se queda quieto: las paletas de los cuatro perfiles y la regla local/visita no cambian, porque el selector (`PlayerPicker.Shirt`) y los estilos del rival ya las usan.

**Sería un fracaso aunque pase los tests si** el humano y el rival se confunden en algún tema de cancha, si la pelota queda tapada por las cuerdas en el contacto, o si la figura se ve más infantil o más genérica que hoy.

### Tokens

| Token | Valor | Uso |
|---|---|---|
| Proporción | cabeza ≈ 0,78 de la actual; hombros ≥ 1,5 cabezas | Cuerpo de unas 5,5 cabezas, atlético estilizado y no realista |
| Paletas | Sin cambios (`AthleteModel.Kit`) | Local con el color del perfil; visita crema con el color del perfil de acento |
| Tono de volumen | camiseta × 0,82 hacia los costados | Panel lateral que modela el torso sin un material nuevo |
| Suela del humano | caucho oscuro `#2A2433`, franja del color del perfil | Contraste con zapatilla crema |
| Suela del rival | goma clara `#EDE6D8`, franja del color del perfil | Contraste con zapatilla tinta; se lee sobre el piso oscuro |
| Raqueta humano | marco ámbar `#FFA83D` | Igual que hoy (cálido) |
| Raqueta rival | marco turquesa `#21EBC7` | Igual que hoy (frío) |
| Protector y puño | tinta `#1A1E29` con vueltas crema | Cabeza y mango legibles a distancia |
| Cuerdas | crema `#FFF2D1` | Rejilla 6 × 6 fina con el centro libre |

## 3. Alcance

1. **Cabeza** (`AthleteModel.Head`): misma cara, pelo y banda por perfil, a escala 0,78 alrededor de su centro. Así el cuello se ve y la figura gana estatura relativa.
2. **Torso** (`AthleteModel.Jersey`): cuello más largo y trapecios, hombros con deltoides que cubren la articulación del brazo en todos los perfiles, pecho adelante y espalda más plana, cintura en V, paneles laterales en tono de volumen, pretina de los shorts. Se conserva la banda diagonal de cada perfil.
3. **Extremidades** (`Thigh`, `Shin`, `Sleeve`, `Forearm`): perfiles de revolución con cuádriceps, rótula, gemelo, tobillo fino, bíceps, codo, antebrazo y una mano de puño. Siguen siendo **redondas**: `VisualKit.Bone` orienta cada hueso con `FromToRotation`, cuyo giro sobre su eje es arbitrario, así que cualquier asimetría giraría sola de un cuadro a otro.
4. **Zapatillas** (`AthleteModel.Shoe`): suela de contraste con franja del color del perfil, puntera de goma que sobresale, talonera, empeine, lengüeta y cordones. La suela sigue tocando el piso donde lo hacía (−0,049 m).
5. **Raqueta** (`VisualKit.TeardropRacket`, solo para la figura): marco lágrima que baja sin puente hasta la garganta, perfil biselado, protector oscuro arriba, encordado 6 × 6 que deja libre el centro, garganta en Y, mango, puño con vueltas y tapa. El centro de la cabeza sigue en el origen y el puño a 0,32 m (`GripBack`), dentro de la misma caja que escala el swing.

### Fuera de alcance

- **`SwingView` no cambia.** Ni su archivo ni su raqueta (`VisualKit.Racket`, oculta), ni su ruta, ni sus fases. La regla E1 sigue igual: en Idle e Intention la cabeza dibujada de la raqueta humana sigue a `SwingView`.
- **`CharacterView` no cambia de pose ni de partes.** Mismos 15 hijos con los mismos nombres y orden (`ReplayBuffer.Parts`), mismo material compartido más «Contact shadow», mismos huesos, longitudes, IK y curvas de movilidad. Solo cambia qué malla de raqueta crea.
- Física, colisiones, solver, timing, reloj, IA, reglas, `DefaultPreset.json`, SimulationKey y umbrales (AGENTS §3, §4, §7). Ningún hash de §5 cambia.
- Paletas, nombres de perfiles, selector, textos (no hay textos nuevos), shaders, materiales, sombras reales, rig óseo o `Animator`.
- La medición de cuadros y del peso en el iPhone (ventana de §8).

## 4. Arquitectura

- **Mismo rig procedimental.** `CharacterView` sigue posando piezas rígidas con IK de dos huesos (`VisualKit.Joint`, `VisualKit.Bone`) y `MobilityPose` sigue entregando sus pesos. Las mallas nuevas viven en el mismo espacio que las viejas: huesos de largo unitario en +Y escalados solo en Y, cabeza centrada en `hip + spine·(0; 0,745; 0)`, zapatilla puesta en el tobillo sin rotación y raqueta en la caja (0,22; 0,03; 0,30).
- **Un solo material.** Todo sigue siendo color por vértice sobre `VisualKit.Toon`, así que el batcher SRP las dibuja juntas. El tono de volumen de los paneles laterales es color por vértice, no luz.
- **Constructores.** `AthleteModel` gana dos ayudas: anillos con desplazamiento del centro (pecho adelante) y anillos con color por ángulo (paneles laterales). `VisualKit.TeardropRacket` es una función nueva; `VisualKit.Racket` no cambia, porque `SwingView` la usa. La corrección 1 agrega `Tip`, que cierra el último anillo de una extremidad con un abanico hacia el eje, y los anillos vecinos de la banda reciben una fracción de su inclinación.
- **Presupuesto móvil.** Menos de 5500 triángulos por atleta con raqueta, el mismo tope de `ZAthleteModelTests`. Base: 4246 a 4802 según el perfil. Con SP-97: all-round 4776, retriever 5228, finisher 4928 y tactician 4804. Con la corrección 1, que suma 10 triángulos por puño: 4796, 5248, 4948 y 4824. Con la corrección 2, que suma 24 triángulos por zapatilla (las tapas de la suela y del cuello): 4844, 5296, 4996 y 4872. Para no pasarse, los ojos, las cejas y los rulos de la cabeza, que ahora es más chica, usan menos caras. Mismo número de renderers, cero texturas, cero materiales nuevos, cero sombras reales.
- **Costuras de captura, solo en el editor (corrección 1).** `AppBootstrap.MetricsDirectoryOverride`, `FirstRunFlow.OpenAtBootOverride` y `SafeAreaLayout.Simulation` son internos y `#if UNITY_EDITOR`, visibles para el ensamblado `SquashClash.Capture`. Sin override, el juego se comporta igual que antes, y en el iPhone no existen.
- **Las mallas se generan al elegir el perfil**, como hoy (`Dress`), y la repetición comparte la malla viva.

## 5. Criterios de aceptación

Estructurales, en PlayMode (`ZStylizedPlayerTests`), para el humano y el rival y en los cuatro perfiles con la equipación local y la de visita:

1. **Raqueta lágrima:** el largo desde la punta de la cabeza hasta donde el contorno ya tiene el ancho del mango es al menos 1,45 veces el ancho máximo de la cabeza (hoy ≈ 1,2). Al menos 6 cuerdas verticales y 6 horizontales. Ningún triángulo a menos de 0,14 unidades del centro de la cabeza, para que la pelota se vea en el contacto. El extremo del puño entre −1,25 y −1,10 unidades.
2. **Cabeza:** ancho ≤ 0,34 m y alto ≤ 0,40 m con pelo, banda y orejas. Hombros (ancho del torso) ≥ 1,5 veces el ancho de la cabeza.
3. **Torso:** el hombro cubre la articulación del brazo (|x| ≥ 0,245 m entre 0,44 y 0,58 m de altura). El pecho está al menos 0,015 m más adelante de lo que la espalda está atrás. La media anchura en el pecho es al menos 1,2 veces la de la cintura.
4. **Extremidades:** cada anillo es redondo (diferencia de radio < 1 mm). Músculo sobre la articulación: muslo ≥ 1,45 × rodilla, gemelo ≥ 1,45 × tobillo y antebrazo ≥ 1,25 × muñeca.
5. **Zapatillas:** la luminancia de la suela difiere en al menos 0,25 de la del empeine. La puntera sobresale al menos 2 cm del empeine. La suela no baja de −0,05 m.
6. **Humano y rival se distinguen:** en las 16 combinaciones de perfil, el color que más superficie cubre en el torso difiere en al menos 0,45 (distancia RGB) y el tono del color más vivo de cada raqueta en al menos 0,25 (cálido contra frío).
7. **Presupuesto:** menos de 5500 triángulos por atleta y 15 hijos por figura.

Con la base fallan los criterios 1, 2, 3, 4 (el antebrazo mide 1,17) y 5 (la suela del rival difiere solo 0,06 del empeine). Los criterios 6 y 7 son guardas que ya se cumplen y deben seguir cumpliéndose.

Siguen verdes sin tocarlos: `ZCharacterViewTests`, `ZCharacterFeelTests`, `ZAthleteModelTests`, `ZPlayerMobilityTests`, `ZPointSummaryTests`, `ZRacketGreetingTests`, `ZRacketTrailLookTests`, `ZE1ContactWindowTests`, `ZBackhandPoseTests`, `ZPointReactionPoseTests`, `VisualKitJointTests`, `MobilityPoseTests`, `CourtPaletteTests` y el resto de la regresión.

Visuales, en las capturas de SE (375×667) y Pro (402×874) sobre la Show Court:

- Vista de partido: humano y rival se distinguen al primer vistazo; la raqueta se lee como de squash; los pies tocan el piso.
- Primer plano de cada jugador: proporciones atléticas, hombros que cubren el brazo, sin huecos ni piezas atravesadas.
- Estocada y carrera: rodilla, tobillo y zapatilla sin cortes; la raqueta sigue en la mano.
- Raqueta: lágrima, garganta, protector, puño y cuerdas limpias.
- Los cuatro perfiles del selector siguen distinguiéndose por pelo, color y pose.

## 6. Pruebas (TDD)

- **RED** en un commit aparte, solo con los tests y el arnés de captura. Evidencia en `docs/validation/evidence/2026-12-21-stylized-3d-player/red.tsv`.
- **GREEN** con la implementación. Evidencia en `green.tsv`.
- **Dos correcciones del instrumento después del commit RED**, sin cambiar ningún umbral ni criterio, para que los tests midan lo que dicen:
  1. El contorno de la raqueta se medía con los vértices de cada franja de ±0,02. Un aro de 32 segmentos deja franjas sin vértices, y el «cuello» salía en la primera franja vacía. Ahora se mide donde las aristas de los triángulos cortan cada línea z. Re-verificado contra la raqueta base: sigue fallando con 1,32 < 1,45 (al final de `red.tsv`).
  2. `Covers` daba «adentro» cuando el centro caía sobre la recta de una arista sin estar en el triángulo, y la garganta maciza está justo en x = 0. Ahora exige signos estrictos y deja el borde a la distancia a las aristas. El radio (0,14) no cambia.
- **Corrección 1 (revisión cruzada r1 de Codex en la PR #266).** Dos tests nuevos comprueban con la geometría el criterio visual «sin huecos ni piezas atravesadas» de §5, que no cambia. RED en un commit aparte (`fix1-red.tsv`) y GREEN en `fix1-green.tsv`:
  - `Torso_KeepsEveryRingInOrder_SoTheSashNeverFolds_ForEveryKit`: ningún triángulo de la camiseta queda orientado en contra de sus normales. Si un anillo de la banda baja por debajo del anillo inferior o sube por encima del superior, esa franja se da vuelta y se ve un pliegue en el costado. Con `b29c4855` fallaba en las 8 equipaciones.
  - `Fist_IsClosedAtTheEndOfEveryForearm_ForEveryKit`: ninguna arista abierta más allá de la muñequera, con los vértices unidos por posición para que una costura de color no cuente como borde. Con `b29c4855` fallaba en los 16 antebrazos, por el anillo abierto a 1,235 m.
- **Corrección 2 (revisión cruzada r2 de Codex en la PR #266).** Tres tests nuevos. RED en un commit aparte (`fix2-red.tsv`) y GREEN en `fix2-green.tsv`:
  - `Shoe_IsAClosedShell_SoTheLungeNeverShowsItsInside_ForEveryKit` (PlayMode) comprueba con la geometría el criterio «zapatilla sin cortes» de §5, que no cambia. Ninguna zapatilla tiene aristas abiertas de 1 mm o más, con los vértices unidos por posición. Los polos de los óvalos chicos cierran en anillos de centésimas de milímetro. Además, ningún triángulo queda orientado contra sus normales, así que una tapa con el sentido de giro invertido, que se descarta al dibujar, también falla. Con `f0202081` fallaba en las 16 zapatillas, con 48 aristas abiertas entre −0,049 y 0,066 m: el cuello, la base de la suela y la grieta entre la franja y el empeine.
  - `CaptureSeamsStayInTheEditorTests` (EditMode, dos tests) lee el código fuente. `InternalsVisibleTo("SquashClash.Capture")` debe quedar bajo `#if UNITY_EDITOR`, y todo uso de `MetricsDirectoryOverride`, `OpenAtBootOverride` o `SafeAreaLayout.Simulation` desde el ensamblado de captura también. Con `f0202081` fallaban los dos.

| Qué | Dónde | Sin iPhone |
|---|---|---|
| Geometría, proporciones, contraste, presupuesto | `ZStylizedPlayerTests` (PlayMode) | Sí |
| E1, contacto, movilidad, saludo, rastro, resumen | Tests existentes, sin cambios | Sí |
| Lectura en partido, primer plano, estocada, selector | `ZStylizedPlayerCapture` (ensamblado de captura, fuera de la regresión) | Sí, en el editor |
| Nitidez real, cuadros por segundo y calor | iPhone SE y Pro | No |

## 7. Invariantes

- Cero cambios en `SwingView`, física, timing, IA, reglas, `DefaultPreset.json`, SimulationKey, umbrales y zonas de §4 y §7.
- Ningún test existente se cambia ni se debilita.
- La captura no escribe PlayerPrefs propias: la cancha se fija con `AppBootstrap.SetCourtTheme`. Antes del primer arranque guarda las dos claves que toca la carga de Main (valor o ausencia), `Application.targetFrameRate`, `AudioListener.volume`, el override de `OpenAtBoot` tal como estaba y la simulación de área segura. `Shutdown` lo devuelve todo en un `finally`, también si la captura falla, y al final se comprueba que todo volvió a su valor. Las métricas van a una carpeta temporal nueva (`AppBootstrap.MetricsDirectoryOverride`, solo en el editor), que se borra al terminar. Así no se poda ningún archivo de métricas de la app y `install-id.txt` no se crea ni se toca.
- Las costuras de la captura existen solo en el editor (corrección 2). El atributo `InternalsVisibleTo("SquashClash.Capture")` y el fixture `ZStylizedPlayerCapture` están bajo `#if UNITY_EDITOR`. Un Player, también uno con tests, no abre el runtime al ensamblado de captura y compila sin esos miembros. Los demás fixtures de captura no cambian.

## 8. Evidencia

- `docs/validation/evidence/2026-12-21-stylized-3d-player/antes/` y `despues/`, con `scripts/capture.sh <conjunto> <dir> ZStylizedPlayerCapture`: vista de partido, carrera, estocada (completa, recorte y primer plano), primer plano del humano y del rival, raqueta del humano y los cuatro perfiles del selector, en SE y Pro.
- Puertas completas sobre el head final: EditMode, PlayMode, check-release y AutoQA.

## 9. Observaciones

- **Rodilla.** Con una rótula marcada aparte, las dos superficies de 10 lados se cruzaban en un corte dentado al doblar la rodilla. El muslo termina ahora en un solo bulbo suave, y la canilla nace dentro de él.
- **Mano.** La mano de la base terminaba en un anillo abierto (se veía un agujero). En `b29c4855` el anillo se estrechó a 4 mm, pero seguía abierto y el agujero se veía en los primeros planos. La corrección 1 cierra el puño con un abanico de 10 triángulos hacia un vértice sobre el eje.
- **Banda de la camiseta.** La diagonal (Finisher y Tactician) y la V (All-round y Retriever) movían los anillos de la banda más allá de sus vecinos, y la franja intermedia se daba vuelta. En la corrección 1, los anillos vecinos siguen una parte de la diagonal: 0,6 el de abajo, y 0,65 y 0,3 los de arriba. La banda conserva su inclinación y ningún anillo cruza al siguiente.
- **Zapatilla.** El anillo del cuello y la base de la suela quedaban abiertos, y entre la franja y el empeine había una grieta de ~1 mm: el empeine empezaba en un anillo distinto del borde superior de la franja. En la estocada, la zapatilla de atrás mostraba su interior por el cuello. En la corrección 2, el empeine empieza en el mismo anillo que el borde de la franja. Una tapa plana del color de la suela cierra la base. El cuello lo cierra una tapa apenas hundida, del color del calcetín, sobre una copia propia del anillo, con borde duro: a partir del anillo oscuro del cuello, el abanico se degradaba y quedaba como una mancha. Los primeros planos de estocada en SE y Pro salen del mismo cuadro y del mismo ángulo que con `f0202081` (`capturas.txt` idéntico).
- **Fuera de alcance, sin cambios:** en el contacto de una estocada, visto desde atrás, el mango de la raqueta puede cruzar la espalda. Viene de la pose del contacto (`CharacterView`, E1), que este trabajo no toca. Desde la cámara de partido no se ve.

## 10. Qué mirar en el iPhone

- En la Show Court y en Cobre: ¿se distinguen el humano y el rival sin mirar el marcador?
- ¿La raqueta se ve de squash (lágrima) en el saque y en el golpe? ¿La pelota se ve a través de las cuerdas en el contacto?
- En una estocada larga: ¿la rodilla y la zapatilla se ven limpias?
- ¿Los cuadros por segundo se sienten iguales que en la build anterior?
