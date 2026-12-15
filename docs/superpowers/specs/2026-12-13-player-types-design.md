# Tipos de jugador que se sienten distintos — diseño

13 dic 2026. Autor: Claude (Opus), product lead por la delegación del 10 dic. Las decisiones de este documento son **DELEGADAS a Claude** salvo las citas literales de Rafael.

## 1. Intención

Rafael probó la build 1886 y dijo, literal: «Yo iría mejorando a los tipos de jugadores, ya que hasta ahora no veo una diferencia entre uno y otro la verdad».

Hoy cada jugador del catálogo (`Players.v1.json`) tiene 22 atributos, pero el juego solo lee dos: velocidad y aceleración. Además, el efecto es de ±6 % en la carrera (`PlayerTrials.MovementFor`, coeficiente 0,12). El resto solo aparece en el texto del selector.

**Objetivo:** que cada tipo se note en los primeros puntos, con una ventaja y un costo claros, y que el selector muestre de forma honesta qué hace cada uno.

**Anti-objetivos:**
- Mostrar números que no hacen nada en el juego, que es justo el problema de hoy.
- Romper el jugador de referencia «Completo»: con él, todo debe quedar idéntico bit a bit.
- Tocar al rival, los umbrales, el timing o el contrato de contacto.

## 2. Autorización del PO

Claude preguntó: «¿Incluyo también la potencia y la precisión del golpe, o hago solo lo seguro (carrera, cansancio, volea y vuelta a la T)?». Rafael respondió, literal: «Si, me parece. Y al revisar los jugadores podría ser como tipo esos rombos con los distintos porcentajes mostrando de 0 a 100, o de 1 a 5. Luego agregaría también algunos con mejor revés que derecho. Pero como idea. Vamos paso a paso. Avanza con eso. Y tu toma las decisiones.»

**Alcance de ese sí, dentro de la reserva de AGENTS §4:**
- Solo para el jugador humano, se puede añadir un vector causal de potencia y escalar los vectores de mala posición («stretch», «jam») antes del solver.
- No cambian el solver, la física P2, `DefaultPreset.json`, SimulationKey ni `RallyParams`, ni sus hashes.

## 3. Enfoques considerados

1. **Solo exagerar la carrera.** Es barato, pero un solo eje sigue sintiéndose parecido entre tipos. Descartado.
2. **Seis atributos visibles, cada uno con un efecto en un sistema distinto** (carrera, cansancio, golpe, volea y vuelta a la T). **Elegido.** Cada tipo se nota de una forma distinta, y lo que se ve en el gráfico es exactamente lo que actúa.
3. **Los 22 atributos influyendo en todo.** Es difícil de balancear, invisible para el jugador y toca más zonas protegidas. Descartado.

## 4. Los seis atributos y su efecto

`o = (rating − 50) / 50`, en [−1, 1]. Con `o = 0` el efecto es nulo y exacto. Los coeficientes son constantes de código en `Core/Players/PlayerTraits.cs`, no claves de preset.

| Eje visible | Atributo | Efecto en el partido (solo el humano) |
|---|---|---|
| Velocidad | `Speed` | `Accel` y `MaxSpeed` × (1 + 0,30·o) |
| Resistencia | `Endurance` | Todo el gasto de energía (por metro, golpe fuerte y volea) × exp(−1,0·o), y la recuperación entre puntos (`recoverBetween`) × (1 + 0,50·o). La recuperación en reposo dentro del punto no se escala (calibración del 14 dic, sección 11) |
| Potencia | `Power` | Vector causal «player-power» con `DeltaSpeedFraction` = +0,15·o. `shot.vCap` sigue limitando |
| Control | `Control` | Los vectores «stretch» y «jam» × (1 − 0,60·o), además de la ganancia del cansancio |
| Volea | `Volley` | Extra del sprint de volea: `1 + (s − 1)·(1 + 0,80·o)`, sobre el sprint ya limitado por el cansancio, con piso 1 |
| Colocación | `Positioning` | Velocidad máxima durante la fase `Recovering` (vuelta a la T) × (1 + 0,40·o) |

Los otros 16 atributos se quedan en el catálogo sin efecto ni presencia en la interfaz.

## 5. Los perfiles

Cada perfil reparte el mismo presupuesto (suma 300 en los seis ejes, igual que Completo) para que ninguno sea simplemente mejor.

| Perfil | Vel | Resistencia | Potencia | Control | Volea | Colocación |
|---|---|---|---|---|---|---|
| Completo | 50 | 50 | 50 | 50 | 50 | 50 |
| Fondista | 75 | 85 | 30 | 45 | 25 | 40 |
| Definidor | 45 | 25 | 80 | 60 | 70 | 20 |
| Estratega | 40 | 45 | 30 | 80 | 40 | 65 |

**Cómo se traduce en la cancha:**
- **Fondista:** corre un 15 % más rápido, gasta la mitad de energía y se recupera más entre puntos, pega un 6 % más suave y el extra de su sprint de volea baja un 40 %. Gana los puntos largos.
- **Definidor:** pega un 9 % más fuerte, sus errores por mal parado bajan un 12 % y su sprint de volea rinde un 32 % más. Corre un 3 % más lento, gasta un 65 % más de energía, se recupera un 25 % menos entre puntos y vuelve a la T un 24 % más lento. Gana los puntos cortos. (Estos porcentajes son notas de diseño; los textos del juego no los dan.)
- **Estratega:** sus errores por estar mal parado bajan un 36 % y vuelve a la T un 12 % más rápido. Corre un 6 % más lento y pega un 6 % más suave. Gana con la colocación.

Los textos de identidad, fuerte y débil del catálogo (y su versión en inglés) se reescriben para decir esto en palabras simples y sin porcentajes (PO, segunda ronda). La «Aceleración» deja de tener efecto propio: Velocidad mueve las dos.

## 6. Selector: el rombo

- **«Tu jugador»:** un gráfico de radar de seis ejes, dibujado con `Painter2D`. Lleva cada eje con su nombre y su valor de 0 a 100. Debajo, en tono tenue, va el hexágono de Completo (50) como referencia, para que se vea qué está por encima o por debajo de la media. Reemplaza las líneas que hoy describen ventajas sin efecto; se conservan la identidad, el fuerte y el débil.
- **«Prepara el partido»:** un radar pequeño, sin nombres ni números, junto al nombre del jugador. Debe caber en el iPhone SE (375×667) sin scroll. Si no cabe, se omite allí y se declara.
- Se elige 0–100 y no 1–5 porque el catálogo ya usa esa escala y distingue mejor 75 de 85.
- Los nombres de los ejes van en `LocStrings`, en español e inglés.

## 7. Dónde se aplica

- Una sola fuente: `PlayerTraits.For(PlayerProfile)` devuelve los seis multiplicadores. Con `null` o Completo devuelve la identidad exacta.
- Se aplica al humano en `RallyDirector` (partido) y en `RallySim`, para que los tests puedan simular. El rival nunca la recibe.
- Prácticas y entrenamientos quedan como hoy, con el humano neutro. El partido libre, el camino, la revancha y los retos usan el jugador elegido, como hoy con la movilidad.
- Reemplaza a `PlayerTrials.MovementFor` en el partido. `PlayerTrials` queda solo para la ventana DEV, que se actualiza para usar `PlayerTraits`.

## 8. Criterios de aceptación

1. Con Completo, o sin perfil, la partida es idéntica bit a bit. Lo prueba un test que compara `RallySim` con y sin perfil de referencia, golpe por golpe y energía por energía.
2. Fondista termina una simulación fija de 10 puntos con más energía que Definidor.
3. Con la misma entrada, el golpe de Definidor sale más rápido que el de Completo, y el de Fondista, más lento.
4. Con la misma mala posición, el error de altura de Estratega es menor que el de Completo.
5. Definidor alcanza un `S'` de volea igual o posterior al de Completo, y Fondista, igual o anterior. En la oferta de prueba fija, la diferencia es estricta.
6. Desde el mismo punto, Estratega vuelve a la T en menos pasos que Completo.
7. Los hashes de AGENTS §5 no cambian.
8. El radar se ve completo y legible en 402×874 y en el SE, con capturas de `ZDeviceCapture`.
9. EditMode, PlayMode y check-release en verde, y AutoQA PASS nivel 1, porque se toca la composición del golpe.

## 9. Fuera de alcance

- Jugadores con mejor revés que derecho, la idea de Rafael para más adelante («Pero como idea. Vamos paso a paso»).
- Recalibrar al rival según el tipo del humano. Las dificultades se calibraron con Completo, y la desviación se mira en TestFlight.
- Cambiar el aspecto 3D de cada tipo.

## 10. Implementación

Hecha por Claude (Sonnet) en `feat/player-traits`; la revisión de Opus no es independiente. Estado al terminar la implementación, antes de las puertas finales:

- `PlayerTraits` (Core/Players), aplicado al humano en `RallySim.ForPlayer` y en `RallyDirector`: costo de energía (`FatigueState.CostFactor`), vector «player-power» y escala de stretch/jam (`FatigueArm.WithPlayer`), sprint de volea (`PlayerTraits.Sprint`, `HumanVolley.OfferDetail`) y velocidad de vuelta a la T (`PlayerBody.RecoveryFactor`, solo en `Recovering`). Con Completo o `null` todo toma la rama neutra y devuelve los valores originales.
- Radar `TraitRadar` en el selector (con nombres y números) y en «Prepara el partido» (pequeño). Se reutilizó `picker-motion` como leyenda de la escala.
- Desviaciones y tests existentes que fallan por el cambio del catálogo: ver el informe `sc-briefs/2026-12-13-u-result.md`.

### Segunda ronda (13 dic)

Rafael aprobó actualizar las cuatro pruebas que fijaban el modelo viejo y pidió: textos sin porcentajes, más control para el Definidor, «Resistencia» en vez de «Aguante» y que los cuatro sumen el mismo total (registro en `docs/reviews/2026-11-18-po-approvals.md`). Hecho:
- Definidor: Velocidad 45, Resistencia 25, Potencia 80, Control 60, Volea 70, Colocación 20 (suma 300). Factores: velocidad 0,97, control 0,88, volea 1,32, potencia +0,09, recuperación 0,76, costo de energía 1,30.
- Textos de los jugadores cualitativos (es y en); leyenda del radar: todos suman lo mismo, la línea tenue es Completo.
- Pruebas actualizadas: `InvalidCatalogIsRejected` (literal `[75, 35,`), `MovementTrialUsesTheActualBodyAndRewardsDifferentDistances` y `OnlyTheHumanGetsTheSelectedMovementAtConstruction` (orden por `PlayerTraits.SpeedFactor`), `MatchVolleyV2UsesTheActiveProfileWhileFatigued` (costo de volea × `EnduranceCostFactor`).

## 11. Calibración del 14 dic (fase B, DELEGADA a Claude)

Rafael probó la build 1899 y dijo, literal: «aún pasa por ejemplo que el definidor tiene harta resistencia. No lo vi cansado en ningún instante y se nota que pega más fuerte». Opus aprobó (DELEGADA a Claude, no es un sí de Rafael) la propuesta medida en la fase A (informe `sc-briefs/2026-12-14-v-result-A.md`). Cambios: costo de energía `exp(−1,0·o)` (antes `1 − 0,60·o`), recuperación entre puntos × (1 + 0,50·o) (`FatigueState.RecoverFactor`, solo humano y partido, ramificada como `CostFactor`; con 1 la aritmética es la de antes), y Estratega con Velocidad 40 y Colocación 65 (suma 300). Los `fatigue.*` globales, `DefaultPreset.json`, RallyParams, la física y el solver no cambian. Los textos siguen siendo ciertos (el Estratega corre más lento, 0,94, y vuelve antes a la T, 1,12).

**Por qué el Definidor no se cansaba.** El costo ×1,30 se compensaba con la recuperación entre puntos, proporcional al déficit: el déficit de equilibrio es costo/0,08. Y los efectos globales del cansancio son pequeños (piernas ≤ 6 % incluso en rojo).

**Telemetría real usada.** 534 puntos con evento `fatigue` y 817 `rally-point` de los respaldos de `Logs/evidence/install-*` (humano con Completo): mediana de 3 golpes por punto (media 4,1), 11–14 m, volea 1,7 y golpe fuerte 1,6 de costo por punto, el humano gana ~39 % de los puntos. Energía media al terminar el punto: 93,5 / 81,0 / 65,7 / 50,3 en los puntos 1–3 / 4–6 / 7–9 / 10–13.

**Escenario R.** Experimento `PlayerCalibrationExperiment` (Explicit, fuera de la regresión): humano casual (`hum30q0.2`: deja pasar el 20 % de las bolas, mezcla de intenciones, volea y golpe fuerte), rival Medium con los tres estilos, sesiones de 14 puntos, 120 partidos, defaults `207da8f2c636`. Un multiplicador de carga solo del experimento (×1,6 sobre todo costo del humano, también Completo) iguala la curva de Completo a la real (sim 90 / 77 / 66 / 57).

| Perfil | % puntos bajo 70 (antes → después) | % puntos bajo 25 | Mínima media por partido |
|---|---|---|---|
| Completo | 54 → 54 | 0,7 → 0,7 | 47 → 47 |
| Fondista | 5 → 0 | 0 → 0 | 74 → 82 |
| Definidor | 63 → 75 | 3,8 → 27 | 36 → 12 |
| Estratega | 58 → 61 | 0,2 → 1,5 | 44 → 39 |

**Límites.** El humano casual pierde el 85 % de los puntos (el real, 61 %), así que no sirve para puntos ganados: para eso se usó un escenario de mezcla (puntos largos, carga ×0,8), donde el Definidor baja de 59,6 % a 53,2 % de los puntos, Fondista 60,4 % y Estratega 40,6 % (Completo 50,4 %). La carga ×1,6 es un artificio para igualar la telemetría. Sensibilidad: con carga ×1,2 el Definidor queda en 63 % ámbar y 6 % rojo; con ×2,0, en 82 % y 46 %. No hay telemetría real de perfiles no neutros. No se simuló un efecto mayor del cansancio sobre piernas, brazo y reacción (no aprobado) ni la recuperación en reposo dentro del punto. Pruebas actualizadas al modelo nuevo (aprobación DELEGADA de Opus): `PlayerTraitsTests` (Fondista, Definidor, Estratega) y `PlayerTraitsMatchTests` (la prueba de costos pasa a «escala costos y recuperación entre puntos, no la de reposo»; nueva: Completo y `null` no tocan la recuperación, bit a bit).

## 12. Adenda del 14 dic: revés y balance de Fondista y Estratega (fase 1, diseño; DELEGADA a Claude)

Autor: subagente Claude Sonnet; la revisión de Opus no es independiente. Rafael dijo, literal (13 dic): «Luego agregaría también algunos con mejor revés que derecho. Pero como idea. Vamos paso a paso. Avanza con eso. Y tu toma las decisiones.» Solo diseño y medición: no hay cambios de producción. Experimento: `Tests/Experiments/EditMode/PlayerSideExperiment.cs` (Explicit); specs y resultados en `docs/validation/2026-12-14-y3/`.

### 12.1 Cómo distingue hoy el juego derecha y revés
- `BodyFrame.SideFor(pelota)` clasifica cada golpe: `Drive` si `ball.x <= body.x`, si no `Backhand`. En física el humano es siempre diestro (`BodyFrame.From` pasa `rightHanded=true`).
- «Mano: diestro/zurdo» (`Handedness.Left`) es solo visual: `SwingView.Across` dibuja el brazo cruzado en `Backhand` para el diestro y en `Drive` para el zurdo.
- Los atributos `Forehand` y `Backhand` existen en el catálogo, pero ninguna regla los lee (solo la ventana DEV).
- **Medición.** En el escenario de calibración, 4 perfiles, 3 estilos de rival y dos modelos de humano, el lado `Backhand` es el 67–72 % de los golpes del humano (`M0`/`R0`/`T1b`, `sides.tsv`). Los golpes reales del iPhone (457 en `human-strokes.tsv` del scratchpad de Claude) dan 64 % con contacto en la mitad izquierda de la cancha (x > 3,2).

### 12.2 Definición del revés (propuesta)
- **Revés = el golpe que el brazo dibujado cruza.** Para el diestro es el lado `Backhand` de `SideFor`; para el zurdo, el lado `Drive`. Así lo que se ve en la cancha es lo que actúa. La física, el timing y el contrato no cambian.
- **Atributos:** se reutilizan `Forehand` («Derecha») y `Backhand` («Revés») del catálogo. Regla del catálogo: `Forehand + Backhand = 100`, y Completo 50/50. El presupuesto de los seis ejes (300) no cambia; el par suma 100.
- **Efecto**, con `o = (rating del lado − 50)/50` y un peso por lado `w` (ver abajo), solo el humano, antes del solver, como vectores causales:
  - Potencia: vector «player-power» extra de `+0,25·w·o` en ese golpe.
  - Control: la escala de los vectores stretch/jam pasa de `1 − 0,60·oControl` a `1 − 0,60·oControl − 1,0·w·o` (piso 0,2).
- **Peso por lado.** Como el 70 % de los golpes cae en el lado `Backhand` geométrico, un coeficiente igual daría una ventaja neta a quien tenga «mejor revés». Para que el efecto promedio sea cero (presupuesto honesto), el lado más usado pesa menos: `w = 0,3` en el lado geométrico `Backhand` y `w = 0,7` en el `Drive`, sea quien sea el que se dibuje como revés (el zurdo pesa al revés, porque el peso sigue a la geometría y el rating a lo dibujado). Constantes de código en `PlayerTraits`, recalibrables.
- **Qué cambia en el código (fase 2):** `PlayerTraits` (offsets de lado, `IsNeutral` exige también 50/50), `FatigueArm` (potencia y control por lado, `WithPlayer(traits, left)`), `CausalQuality.Solve/SolveBoast` (`ApplyFatigue(vectors, arm, body.SideFor(contact))`), la vista previa del dos paredes (`BoastPreview.Estimate` y `HumanPreviewArm` reciben el lado del contacto planeado), y validación del catálogo (par = 100). Completo y `null` siguen por la rama neutra: bit a bit idéntico.

### 12.3 Perfiles propuestos (suma de los seis ejes = 300; el par = 100)
| Perfil | Vel | Resist. | Potencia | Control | Volea | Colocación | Derecha | Revés |
|---|---|---|---|---|---|---|---|---|
| Completo | 50 | 50 | 50 | 50 | 50 | 50 | 50 | 50 |
| Fondista | 65 | 80 | 30 | 50 | 30 | 45 | 50 | 50 |
| Definidor | 45 | 25 | 80 | 60 | 70 | 20 | 65 | 35 |
| Estratega | 50 | 45 | 35 | 75 | 40 | 55 | 30 | 70 |

Cambian Fondista (75/85/30/45/25/40 antes) y Estratega (40/45/30/80/40/65 antes); Definidor solo gana el par 65/35.

### 12.4 Mediciones (previas, `docs/validation/2026-12-14-y3/`)
**Balance** (humano con la mezcla de intenciones, rival Medio, 3 estilos, 120 partidos; puntos ganados %, sesión sin tope; carga ×0,8):
| Perfil | Hoy | Propuesta |
|---|---|---|
| Completo | 48,2 | 48,2 |
| Fondista | 57,8 (75 % de partidos) | 53,5 |
| Definidor | 51,9 | 51,9 |
| Estratega | 42,9 (26 % de partidos) | 48,6 |

Escenario R de la §11 (14 puntos, carga ×1,6, % de puntos con energía final bajo 70 / mínima media): Completo 54 / 47; Fondista 0 → 0,4 / 82 → 78; Definidor 75 / 12; Estratega 61 / 39 → 66 / 35. El Estratega deja de parecerse a Completo en cansancio y el Fondista deja de dominar. Alternativas medidas (C1, C3–C5) en `M1/R1`. Aviso: las distancias entre perfiles en los seis ejes bajan (L1 Fondista–Estratega 150 → 100), y la diferencia nueva la pone el par Derecha/Revés. El Estratega ya no «corre más lento» (50): su texto cambia.

**Efecto del lado** (precio posterior sobre los golpes registrados, no se reproduce la partida; `T1b`, humano con σ de suelta 150 ms, que da errores de altura 10–13 cm como los 14,6 cm de la telemetría real). Error de altura por mala posición (cm) y fracción de velocidad (%), derecha / revés:
| Perfil | Hoy | Con el efecto (S1) |
|---|---|---|
| Definidor | vel +4,4 / +3,5 | +9,7 / +1,1 (la derecha pega ~5 pp más fuerte, el revés ~2 pp más suave) |
| Estratega | vel −9,1 / −10,1 | −16,3 / −6,9 (derecha ~7 pp más suave, revés ~3 pp más fuerte) |

Con el control del Estratega y la opción B de abajo, el error total de altura queda en 11,0 cm de derecha y 8,0 de revés (Completo 11,8 / 13,2).

**Hallazgo clave.** Control hoy solo escala stretch y jam: esos errores promedian 1–2,5 cm, frente a 10–13 cm de error de timing (`T1b`). Por eso Control casi no se nota. **Opción B (pregunta abierta):** que el factor de control escale también el vector `timing`. Sigue siendo precisión por vectores causales antes del solver, pero cambiaría el error de timing de Fondista (factor de control 1,00, sin cambio), Definidor (0,88) y Estratega (0,70), así que necesita aprobación explícita y recalibrar. No está incluida en las cifras de la propuesta de perfiles.

### 12.5 Textos del selector
- Gráfico: bajo el radar de seis ejes, una barra de dos tramos «Derecha NN · Revés NN» (nombres `trait.forehand`/`trait.backhand`: «Derecha»/«Revés», «Forehand»/«Backhand»). En «Prepara el partido», solo dos números pequeños si cabe en el SE; si no, se omite y se declara.
- Leyenda `picker.motion`: «Escala de 0 a 100. Todos suman lo mismo; la línea tenue es Completo. Derecha y Revés suman 100.» / «Scale of 0 to 100. All add up to the same total; the faint line is the All-rounder. Forehand and Backhand add up to 100.»
- Fondista, plus: «Corre más rápido y casi no se cansa.» (sin cambio); minus: «Pega más suave y le cuesta llegar a la volea.» (sin cambio).
- Definidor, plus: «Pega más fuerte, sobre todo de derecha, y llega a más voleas.» / “Hits harder, especially off the forehand, and reaches more volleys.”; minus: «Se cansa antes, vuelve lento a la T y su revés es flojo.» / “Tires sooner, is slow getting back to the T and has a weak backhand.”
- Estratega, style: «Abre la cancha y varía el largo.» (sin cambio); plus: «Falla menos mal parado, vuelve antes a la T y tiene el mejor revés.» / “Misses less off balance, gets back to the T sooner and has the best backhand.”; minus: «Se cansa antes que Completo, pega más suave y su derecha es floja.» / “Tires sooner than the All-rounder, hits softer and has a weak forehand.”

### 12.6 Criterios para la fase 2 (propuestos)
1. Completo y `null` idénticos bit a bit con el efecto de lado. 2. Definidor: potencia de derecha > potencia de revés con la misma entrada; Estratega al revés. 3. Con la misma mala posición, el error de altura del Estratega de revés < el de derecha. 4. Con `Handedness.Left`, el lado afectado se invierte. 5. Los hashes de §5 no cambian. 6. Los tests de balance del escenario R/M quedan en las bandas de arriba, sin cambiar sus límites.

### 12.7 Decisiones de Opus, 15 dic (DELEGADA a Claude, bajo el consentimiento de Rafael del 14 dic: «Para las mejoras, tienes mi consentimiento para tomar la decisión por mi»; no es un sí de Rafael)
1. Pesos por lado 0,7 / 0,3 (efecto neto cero): aceptados.
2. Opción B (Control también sobre el vector `timing`): **rechazada por ahora**. El vector de timing queda fuera de la autorización del PO del 13 dic, que cubre el vector de potencia y stretch/jam, y toca el área de timing. Queda en la spec como propuesta para Rafael y no se implementa.
3. Las distancias L1 menores en los seis ejes: aceptadas por el balance medido (Fondista 57,8 → 53,5; Estratega 42,9 → 48,6). La tabla de §12.3 vale tal como está.
4. Textos honestos. Sin la opción B, el revés del Estratega no es «el mejor revés» del catálogo: su velocidad de revés (−6,9 %) queda bajo la del Definidor (+1,1 %). Las afirmaciones de lado se hacen respecto del otro lado del mismo jugador, y cada una la respalda un test o una medición (§12.8).
5. La barra Derecha/Revés va en el selector. En «Prepara el partido» solo si cabe en el SE sin cambiar otros diseños; si no, se omite y se declara.
6. Sin quinto perfil.
Criterios de §12.6 vigentes (el 3 se evalúa solo con stretch/jam).

### 12.8 Textos finales y su respaldo
- Fondista: «Corre más rápido y casi no se cansa.» (velocidad 1,09; costo de energía e^−0,6) / «Pega más suave y le cuesta llegar a la volea.» (potencia −0,06; sprint de volea 0,68). Sin cambio de texto.
- Definidor: «Pega más fuerte, sobre todo de derecha, con buen control, y llega a más voleas.» (corregido el 15 dic por la revisión de Opus: «sobre todo de derecha» no puede colgar de las voleas, porque el lado actúa sobre potencia y control; EN «Hits harder, especially off the forehand, with good control, and reaches more volleys.»; los textos EN de lado dicen «the backhand is …/the forehand is …») / «Se cansa antes, vuelve lento a la T y su revés es más flojo que su derecha.» Respaldo: potencia +0,09; control 0,88; sprint 1,32; derecha +14,3 pp y revés +6,8 pp de potencia (`PlayerSideTraitsTests`).
- Estratega: «Falla menos mal parado y su revés es mejor que su derecha.» / «Se cansa antes que Completo, pega más suave y su derecha es más floja que su revés.» Respaldo: control 0,70 (revés 0,58, derecha 0,98); costo e^0,1 y recuperación 0,95; potencia −0,045 (revés −0,015, derecha −0,115).
- El texto del Estratega ya no dice que vuelve antes a la T (su factor es 1,04, marginal).

### 12.9 Implementación y medición sobre el head final (fase 2, 15 dic)
Implementó un subagente de Claude Sonnet; la revisión de Opus no es independiente; sin Codex. Código: `PlayerTraits.PowerFractionFor/ControlFactorFor`, `FatigueArm.ForSide` y `WithPlayer(traits, leftHanded)`, `CausalQuality.Solve/SolveBoast` (lado de `body.SideFor(contact)`), `RallyDirector` (mano dibujada), vista previa del dos paredes (`ForSide(plan.Side)`), validación del catálogo (par = 100), `SideBar` en el selector (retirada en §13). La barra Derecha/Revés **se omite en «Prepara el partido»** (no se probó su encaje en el SE; ese diseño no se toca). No se tocó timing, contrato, solver, `DefaultPreset.json` ni `RallyParams`; los hashes de §5 no cambian.

Medición con el efecto ya activo en la partida (`docs/validation/2026-12-14-y3/final-*`, 120 partidos; las filas «S1» de `final-T` aplican el prototipo encima y no valen):
- Completo, idéntico a la medición previa (bit a bit en puntos, golpes y energía): 48,17 % de puntos, 16,55 golpes/punto, energía final 64,47.
- Puntos ganados (mezcla): Completo 48,2; Fondista 53,5; Definidor 51,2; Estratega 47,6 (partidos ganados 45 / 61 / 49 / 44 %).
- Escenario R de la §11 (% de puntos con energía final bajo 70 / mínima media): Completo 54 / 47; Fondista 0,4 / 78; Definidor 76 / 11; Estratega 61 / 40.
- Efecto de lado medido en la partida (σ 150 ms), fracción de velocidad derecha / revés: Definidor +9,7 % / +0,8 %; Estratega −16,1 % / −6,6 %. El Estratega de revés queda bajo la velocidad de revés del Definidor, como dice §12.7.

Criterios de §12.6: 1 `PlayerTraitsMatchTests.NeutralArm_ChangesNothing`, `ReferenceAndNullHaveNoSideEffectAtAll` y las pruebas de partida con Completo; 2 `FinisherHitsHarderOffTheForehandThanOffTheBackhand`, `TacticianHitsBetterOffTheBackhand…`; 3 `Control_TacticianMissesLessOffTheBackhandThanOffTheForehandWhenBadlyPlaced` (stretch/jam); 4 `ALeftHandedDrawnPlayer…` y la misma prueba de `Solve`; 5 las pruebas de hash de la suite; 6 las mediciones de arriba. Pruebas cambiadas, con su motivo, en el informe de la PR.

## 13. Control sobre el timing y Derecha/Revés dentro del rombo (A1, 15 dic; DELEGADA a Claude)

**Autorización del PO (literal, 15 dic, 09:04 Chile):** «Vamos por partes. Primero que todo, me parece que haga esa mejora con el control. Por otro lado, si es que ya hizo una mejora con el revés y el derecho, que aparezca dentro de el rombo de análisis al escoger un jugador.» Esto aprueba la opción B de §12.4 (que §12.7 había dejado como propuesta) y mueve Derecha/Revés al radar. Registro en `docs/reviews/2026-11-18-po-approvals.md`.

Autor: subagente Claude Sonnet; la revisión de Opus no es independiente; sin Codex. Los detalles son **DELEGADOS a Claude**.

### 13.1 Control escala también el vector `timing` (opción B)
- El vector causal `timing` del humano se escala con el factor **general** de Control, `1 − 0,60·oControl`, sin el término de lado ni la ganancia de cansancio. El efecto Derecha/Revés queda como está (solo stretch y jam).
- Solo el humano, en `CausalQuality.ApplyFatigue`, antes del solver. No cambian las ventanas de timing, el contrato de contacto, el reloj, la calificación Perfecto/Válido ni el gesto: cambia cuánto desvía el golpe un error de timing ya medido.
- Completo, `null` y el rival siguen por la rama neutra (mismo arreglo, bit a bit). Un factor general exactamente 1 (Fondista) tampoco toca el vector.

### 13.2 Derecha/Revés dentro del radar
- `TraitRadar` pasa a ocho ejes: los seis de antes más «Derecha» y «Revés». Se quita la `SideBar` del selector. La leyenda `picker.motion` sigue siendo cierta: los seis ejes suman lo mismo y Derecha y Revés suman 100.

### 13.2b Nombre en español: «Drive» (15 dic, 09:41 Chile)
Rafael dijo, literal: «En el rombo deberías agregar revés y drive. Así se ve la diferencia entre cada uno de los jugadores». Eso confirma el radar de ocho ejes. En español el eje de la derecha pasa a llamarse **«Drive»** (en el squash en español los dos lados son drive y revés); en inglés sigue «Forehand». Cambian `trait.forehand`, la leyenda `picker.motion` («Drive y Revés suman 100») y los textos del Definidor y el Estratega (`sobre todo de drive`, `su revés es más flojo que su drive`, `su revés es mejor que su drive`, `su drive es más flojo que su revés`), tanto en `LocStrings` como en `Players.v1.json`. Los textos de §12.5/§12.8 que dicen «derecha» se leen ahora «drive». El atributo `PlayerAttribute.Forehand` no cambia; la etiqueta «Derecha» del laboratorio DEV (`PlayerSelectorView`) tampoco, porque ahí «Drive» ya nombra otro atributo (`PlayerAttribute.Drive`).

### 13.3 Mediciones sobre el head final (15 dic)
Mismo método que §12.9 (experimento `PlayerSideExperiment` sobre la partida con el efecto ya activo, 120 partidos; specs y resultados en `docs/validation/2026-12-15-a1/`, carpetas `a1-M`, `a1-R`, `a1-T`). Completo, idéntico bit a bit a la medición previa (48,17 % de puntos, 16,55 golpes/punto, energía final 64,47; escenario R 54,23 % / 46,9).
- **Error de timing (σ 150 ms, `a1-T`, cm de altura, derecha / revés):** Completo 10,0 / 10,8; Fondista 9,7 / 11,5 (factor 1,00, sin cambio); Definidor 8,0 / 9,8 (antes 10–13); Estratega 6,8 / 7,5. Error total de altura: Completo 11,8 / 13,2; Definidor 8,9 / 12,4; Estratega 9,1 / 9,2 (con la opción B de §12.4 estimada en 11,0 / 8,0: la medición real queda en el mismo orden).
- **Puntos ganados, mezcla (`a1-M`)** antes (§12.9) → ahora: Completo 48,2 → 48,2; Fondista 53,5 → 53,5; Definidor 51,2 → 52,9; Estratega 47,6 → 46,8 (partidos ganados 45 / 61 / 57 / 43 %). Las bandas de §12.4/§12.7 (Fondista 53,5, Definidor 51,9, Estratega 48,6) se cumplen dentro de ±2 pp (Definidor +1,0, Estratega −1,8); con ~1.400 puntos por perfil el error típico es ≈1,3 pp. No hizo falta un coeficiente propio para timing.
- **Escenario R (`a1-R`)**, % de puntos con energía final bajo 70 / mínima media: Completo 54 / 47; Fondista 0,4 / 78; Definidor 75 / 11; Estratega 62 / 40. Sin cambio apreciable respecto de §12.9.
- Los hashes de §5 no cambian. La vista previa del dos paredes parte del timing nominal (vector `timing` en 0), así que sigue coincidiendo con el golpe real (`BoastPreviewTests`).

### 13.4 Tests
Nuevos: `PlayerTimingControlTests` (timing escala con el factor general en ambos lados y para zurdo/diestro, sin la ganancia de cansancio; Fondista, Completo y `null` bit a bit; `Solve` con un contacto tardío: error de altura del Estratega = 0,70 × Completo y del Definidor = 0,88 ×), `PlayerSideTraitsTests.TheRadarHasEightAxes…`. Cambiados por la nueva regla: `PlayerSideTraitsTests.StretchAndJamScaleBySideAndTimingOnlyByTheGeneralFactor` (antes «timing nunca se toca») y `PlayerTraitsMatchTests.Control_ScalesStretchAndJamOnTopOfTheFatigueGain` (la aserción de timing); `ZTraitRadarTests` (ocho ejes en lugar de seis y sin `SideBar`).
