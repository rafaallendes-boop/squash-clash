# Circuito de temporada sin servidor

22 dic 2026 · base `1332184a` · rama `claude/project-thread-5562jo`. Iniciativa elegida por el product lead (Claude, coordinador del canal), **DELEGADA a Claude** bajo el encargo de Rafael del 22 dic («te doy mi consentimiento para que puedas tomar decisiones», «avanzar en nuevas funcionalidades ambiciosas»). Autoría: Claude Opus (Sonnet no está disponible en esta sesión; se declara como desviación de la regla de modelos de AGENTS §2). **Nada de esta spec está compilado ni probado**: se escribió en Linux sin Unity.

## 1. Qué es

Un circuito semanal que da al jugador un motivo para volver cada semana después del Camino. Hay un ranking de 24 jugadores: el jugador, los 16 rivales del Camino y 7 jugadores nuevos del circuito, todos inventados salvo Santi Tongoy, que ya aparece con permiso. Cada semana (lunes a domingo, fecha local del teléfono) hay un torneo de 8 jugadores con cuartos, semifinal y final. El jugador juega sus partidos de verdad, y los partidos entre rivales se resuelven solos con una semilla por semana. El ranking suma los puntos de las últimas 4 semanas cerradas y se actualiza el lunes.

Todo ocurre en el teléfono: sin red, sin cuentas, sin identificadores y sin datos recolectados. La ficha sigue en «Data Not Collected». La semilla es fija para todos, así que dos jugadores con el mismo puesto ven el mismo torneo esa semana.

## 2. Reglas

- **Semana.** `CircuitWeek.FromDate(fecha local)` = días desde el 1 ene del año 1 (un lunes) dividido por 7. La hora no cuenta.
- **Puntos por ronda alcanzada.** No jugar: 0. Perder en cuartos: 10. Perder la semifinal: 25. Perder la final: 50. Campeón: 100. Si el jugador gana un partido y no juega el siguiente antes del cierre, cuenta como perdido por no presentarse (alcanzó esa ronda).
- **Rivales fuera del cuadro.** Sus puntos de la semana salen de su fuerza (`Strength`) más un ruido gaussiano de σ 15 con la semilla de la semana: ≥85 → 100, ≥70 → 50, ≥55 → 25, ≥40 → 10, si no 0.
- **Rivales dentro del cuadro.** Si el jugador entró (jugó al menos un partido), los rivales del cuadro reciben los puntos de la ronda que alcanzaron en ese cuadro. Si no entró, el cuadro se anula y reciben los puntos de fuera del cuadro.
- **Partido entre rivales.** Gana A con probabilidad `1 / (1 + e^(−(fA − fB)/12))`, con una semilla por semana, ronda y partido.
- **Orden del ranking.** Puntos de las 4 semanas, de mayor a menor. En empate va primero el jugador, después el de más fuerza y después el de menor índice.
- **Cuadro.** Los 8 puestos seguidos del ranking que contienen al jugador, empezando 3 puestos sobre él (ajustado a los bordes). Los dos mejores del cuadro van a los extremos (posiciones 0 y 7) y los otros seis se barajan con la semilla de la semana. Se arma al abrir la semana y no cambia durante ella.
- **Una oportunidad por ronda.** Perder elimina al jugador hasta el lunes. Un partido abandonado no se registra (como en el Camino) y se puede volver a jugar esa ronda.
- **Rival del partido.** El jugador enfrenta el estilo y el nivel de ese rival con la dificultad normal (`RivalStyle.Difficulty`), sin factor de jefe. No se toca `RallyParams`, ni sus hashes, ni física, timing, cansancio o contrato de contacto.
- **Inicio.** La primera vez, los rivales arrancan con 4 semanas simuladas fuera del cuadro y el jugador con 0, así que empieza abajo.
- **Semanas sin abrir.** Cuentan como no jugadas. Saltar semanas da el mismo ranking y el mismo mejor puesto que abrir la app cada semana sin jugar (se repasa como máximo el último año). Si el reloj vuelve atrás, no cambia nada.
- **Mejor puesto.** Se guarda el mejor puesto alcanzado.
- **Guardado.** Clave `sc.circuit.temporada`, formato `1:<semana>:<victorias>:<estado>:<mejor>:<96 marcas>` (4 marcas `0`–`4` por jugador en orden del plantel, de la más antigua a la más nueva). Un texto inválido (incluida una semana posterior al último día del calendario) se descarta y se empieza de nuevo. El orden del plantel es parte del formato: si cambian los rivales del Camino, hay que subir la versión del guardado.

## 3. Criterios verificables (EditMode, `SquashClash.Core.Tests.Circuit`)

1. El plantel tiene 24 jugadores, el 0 es el jugador, los nombres de los rivales son únicos y no vacíos, y están los 16 rivales del Camino con su estilo y nivel. La fuerza media sube de Fácil a Media a Difícil y el más fuerte de Fácil es más débil que el más débil de Difícil.
2. Lunes y domingo de la misma semana dan la misma semana; el lunes siguiente da la siguiente; la hora no cuenta.
3. Al empezar, el jugador tiene 0 puntos, todos los que están sobre él tienen puntos y todos los que están bajo él tienen 0. Empezar dos veces la misma semana da el mismo guardado.
4. El cuadro tiene 8 jugadores distintos, el jugador una vez, son puestos seguidos del ranking, y los dos mejores van en las posiciones 0 y 7. La misma semana da el mismo cuadro y en 8 semanas seguidas hay al menos dos órdenes distintos.
5. En cuartos el rival es la pareja del jugador; tras ganar, el rival es el ganador de la otra llave, es del cuadro y no es el jugador. Tras perder no hay rival y registrar otro partido no hace nada.
6. Con 3 victorias el jugador es campeón y un cuarto partido no hace nada.
7. Al cerrar la semana, los puntos del jugador son 0, 10, 25, 50 o 100 según la ronda; ganar uno y no jugar el siguiente da 25.
8. El rival que el jugador eliminó en cuartos recibe 10 esa semana. Si el jugador no entró, los rivales del cuadro reciben sus puntos de fuera del cuadro.
9. Ser campeón desde abajo sube al jugador en el ranking el lunes, y el informe trae el puesto anterior, el nuevo y los puntos de la semana.
10. Después de 4 semanas más sin jugar, esos 100 puntos salen de la ventana.
11. Saltar 10 semanas da el mismo guardado que abrir cada una de ellas sin jugar. Una semana igual o anterior no cambia nada y no da informe.
12. Guardar y leer a mitad de torneo da el mismo guardado, el mismo rival y el mismo puesto. Se rechazan textos vacíos, de otra versión, de largo incorrecto, con marcas inválidas, con estados incoherentes o con caracteres extra.
13. El puesto proyectado al ser campeón es el puesto real tras cerrar la semana. El mejor puesto nunca empeora.
14. Fuera del cuadro, en 200 semanas el rival más fuerte promedia más puntos que el más débil.
15. Las fuentes del circuito no usan red ni identificadores del dispositivo.
16. Siguen en verde las pruebas de hashes de `RallyParams` y de `DefaultPreset.json` (no se tocan).

## 4. Plan por incrementos

1. **Core puro (esta PR).** `Core/Circuit`: `CircuitPlayer`, `CircuitRoster`, `CircuitWeek`, `CircuitSeason` (ranking, cuadro, rival, registro, cierre, proyección, guardado). `Runtime/Menu/CircuitProgress.cs`, envoltorio de `PlayerPrefs` sin interfaz. Tests EditMode de los criterios 1–15.
2. **Pantallas (en la misma PR #277).** Ver §6.
3. **Personalidad.** Cuando se fusionen los jefes con personalidad (#273/#274), los rivales del Camino llevan su personalidad también en el circuito. Opcional: un torneo «Masters» cada 4 semanas para el top 8.

## 5. Cómo correr el incremento 1 en el Mac

Con el lock de Unity (AGENTS §3):

```bash
until mkdir /Users/rafaallendes/sc-unity.lock 2>/dev/null; do sleep 20; done
git checkout 2e41a84                        # RED: el esqueleto compila y los tests fallan por aserción
scripts/test.sh editmode SquashClash.Core.Tests.Circuit
git checkout claude/project-thread-5562jo   # GREEN
scripts/test.sh editmode SquashClash.Core.Tests.Circuit
scripts/test.sh editmode                    # regresión completa: hashes intactos
rmdir /Users/rafaallendes/sc-unity.lock
```

El incremento 1 no toca timing, gesto ni contrato, así que no pide AutoQA. No necesita PlayMode ni build. El RED se registra con el commit de tests y el esqueleto; algunos tests de rechazo (criterio 12) pueden pasar ya con el esqueleto, que devuelve `null`.

**Evidencia fuera de Unity (no reemplaza la puerta).** Los archivos del circuito, `RallyRng.cs` y los tests de plantel y temporada se compilaron con .NET 8 y NUnit 3.14 en un arnés fuera del repo, con un doble de `CareerLadder` que copia sus 16 filas. Con el esqueleto de `2e41a84` fallan 31 de 31 por aserción. Con la implementación pasan todos. Después de la revisión de compilación se agregaron dos casos (el orden fijo del plantel y una semana fuera del calendario) que no estaban en el RED. `CircuitPrivacyTests` usa `Application.dataPath` y no corrió en el arnés. En el arnés, ganar el torneo cada semana lleva al jugador del puesto 22 al 1 en 4 semanas; llegar a semifinal cada semana lo deja cerca del 12.

## 6. Incremento 2: pantallas

**Dónde está la entrada (DELEGADA a Claude).** El menú de inicio tiene criterios fijos en `ZStartMenuCleanupTests` (spec `2026-12-20-start-menu-cleanup`): 14 entradas, filas de ayuda y «más» con hijos exactos y como máximo 6 filas de botones. Agregar un botón ahí obliga a cambiar esos criterios, y eso le toca a Rafael (AGENTS §3). Por eso el circuito se abre desde la pantalla del «Desafío diario», con un botón «Circuito semanal» entre «Jugar el desafío» y «Volver»: el reto del día y el torneo de la semana quedan juntos. Llevarlo al menú de inicio queda como propuesta para Rafael.

**Pantalla «Circuito semanal»** (`circuit-layer`): el torneo de la semana con sus fechas, el aviso del lunes (solo la primera vez que se abre tras cerrar semanas), el puesto, los puntos y el mejor puesto, el próximo rival (ronda, nombre, estilo y nivel) o cómo terminó la semana, el puesto proyectado (después del primer partido), el ranking completo en una lista con scroll (la fila del jugador resaltada), «Jugar …» (desactivado cuando ya no queda partido) y «Volver», que lleva al Desafío diario.

**Partido.** «Jugar» usa el mismo `StartMatch` que el resto: nivel y estilo del rival, la semilla de la semana para esa ronda, un game estándar como en el Camino, la cancha elegida en Ajustes y el elegir jugador y la práctica guiada si corresponden. Si la semana cambió con la pantalla abierta, o mientras se elegía jugador, no se juega: se muestra la semana nueva o se vuelve al menú.

**Tarjeta de resultado.** La línea del Camino (`match-result-career`) muestra la línea del circuito, y «Siguiente etapa» pasa a «Siguiente ronda» y arranca la ronda siguiente. Una revancha desde la tarjeta es amistosa: no cambia el guardado. El reto entre amigos no se ofrece en partidos del circuito.

**Textos.** Todos en `LocStrings` con claves `circuit.*` en español e inglés, mediante `Core/Circuit/CircuitText.cs`. Los ocho torneos semanales son inventados: Abierto del Pacífico, Copa Cordillera, Torneo de Invierno, Abierto Andino, Copa del Desierto, Abierto Austral, Copa del Puerto y Masters del Circuito.

### Criterios del incremento 2

17. (EditMode) Cada línea del circuito se lee en español y en inglés: no está vacía, no muestra una clave ni un hueco, y en inglés no tiene letras del español fuera de los nombres. Hay 8 torneos distintos.
18. (EditMode) Cada fila del ranking dice puesto, nombre (el jugador es «Tú») y puntos; la línea del puesto dice puesto, total, puntos y mejor puesto.
19. (EditMode) La línea del próximo partido nombra ronda, rival, estilo y nivel, o cómo terminó la semana; el botón dice qué ronda se juega o «Vuelve el lunes».
20. (EditMode) La línea de la tarjeta dice si pasó de ronda (y contra quién sigue), si fue campeón o en qué ronda quedó, con el puesto proyectado; el aviso del lunes dice de qué puesto a qué puesto y con cuántos puntos.
21. (PlayMode) El Desafío diario ofrece «Circuito semanal» y abre la pantalla del circuito; «Volver» regresa al Desafío diario.
22. (PlayMode, ES y EN) La pantalla muestra la semana, el puesto, el rival y las 24 filas tal como las arma `CircuitText`, con la fila del jugador resaltada, y todo queda dentro de la pantalla, con la lista sobre los botones.
23. (PlayMode) Jugar la ronda pone el nivel, el estilo y la semilla de esa ronda.
24. (PlayMode) Ganar guarda la ronda, muestra la línea del circuito y «Siguiente ronda», que arranca la semifinal con su semilla.
25. (PlayMode) Perder deja la semana terminada: sin «Siguiente ronda», «Jugar» desactivado y el puesto proyectado a la vista.
26. (PlayMode) El lunes siguiente la pantalla muestra el aviso con el cambio de puesto y un torneo nuevo. Una revancha no cuenta como ronda, y el Camino sigue ofreciendo «Siguiente etapa».

### Cómo correr el incremento 2 en el Mac

Lista exacta, en orden, con el lock de Unity tomado una vez al principio y soltado al final. El commit de tests del incremento 2 es `5e1be88`; el GREEN es la punta de la rama.

1. `git checkout 2e41a84 && scripts/test.sh editmode SquashClash.Core.Tests.Circuit`: RED del incremento 1 (fallan por aserción; `CircuitPrivacyTests` pasa).
2. `git checkout 5e1be88 && scripts/test.sh editmode SquashClash.Core.Tests.Circuit`: los tests del incremento 1 pasan y `CircuitTextTests` falla por aserción.
3. `scripts/test.sh playmode ZCircuitFlowTests` en `5e1be88`: falla por aserción (falta el botón del circuito y la clave en `ZCareerPrefs`). `TheCamino_StillOffersSiguienteEtapa` pasa.
4. `git checkout claude/project-thread-5562jo && scripts/test.sh editmode SquashClash.Core.Tests.Circuit`: GREEN.
5. `scripts/test.sh editmode SquashClash.Core.Tests.Localization`: las tablas de textos con las claves nuevas.
6. `scripts/test.sh playmode ZCircuitFlowTests`: GREEN, en español y en inglés.
7. `scripts/test.sh playmode "ZStartMenuCleanupTests|ZMatchRetentionTests|ZCareerNextStageTests|ZPlayerLocalizationTests"`: el menú de inicio, el Desafío diario, «Siguiente etapa» y el recorrido bilingüe siguen igual.
8. `scripts/test.sh editmode`: regresión completa (hashes intactos).
9. `scripts/test.sh playmode`: regresión completa. Las fallas de entorno de AGENTS §3 solo valen en Linux, no en el Mac.
10. `scripts/check-release.sh`.

AutoQA no aplica: no se toca timing, gesto ni contrato. Ver en el iPhone la pantalla del circuito y el botón en el Desafío diario queda para la próxima build de prueba.

**Evidencia fuera de Unity del incremento 2.** En el mismo arnés .NET 8, `CircuitTextTests` falla 6 de 6 por aserción con el esqueleto de `5e1be88` y pasa con la implementación; `LocTests` y `LanguageSettingsTests` del repo pasan con las claves nuevas. Las pantallas y los PlayMode no se pudieron compilar ni correr: un subagente los revisó a ojo y encontró tres bloqueos, ya corregidos (la firma de `LaunchMatch` que `MatchRetentionTests` llama por reflexión, la clave de caché de `Refresh` que no tenía bit para la pantalla 16, y un `Shown` antes del primer layout en el test).
