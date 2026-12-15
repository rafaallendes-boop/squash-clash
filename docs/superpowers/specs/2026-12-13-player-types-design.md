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
