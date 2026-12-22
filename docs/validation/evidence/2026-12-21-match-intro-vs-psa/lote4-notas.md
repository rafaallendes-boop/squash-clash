# Lote 4: celebración de fin de partido

## Corridas

| Archivo | Qué es | Resultado |
|---|---|---|
| `red-4.tsv` | RED con el componente neutro | 14 fallan por aserción, 2 pasan (el valor por defecto y «nada antes de tiempo») |
| `green-4a.tsv` | Primer intento de GREEN (incluye `ZRacketGreetingTests`) | 24 de 31 |
| `red-4b.tsv` | RED repetido contra el componente neutro, con los dos arneses corregidos | 5 de 5 fallan por aserción |
| `green-4.tsv` | Segundo intento | 30 de 31 |
| `red-4c.tsv` / `green-4c.tsv` | Test adicional del criterio 18 | falla con el neutro, pasa con la implementación |

Antes de `green-4a.tsv` hubo un intento que no compiló (`MatchIntroTimeline.Ramp` es interno de Core); no corrió ningún test.

## Causas de los 7 fallos del primer intento

- Disposición (4): defecto del arnés. No se fijaba el reloj de `PointEndFreeze`; en un bucle sin cuadros la congelación no termina y el partido no avanza. Se fijó el reloj en el test. Ninguna aserción cambió.
- Repetición (1): defecto del arnés. El juego no ofrece repetición en partidos del autopiloto. El test juega ahora sin tocar la pantalla y sin autopiloto. Ninguna aserción cambió.
- «La raqueta bajó» (1): defecto de la implementación. `CharacterView` puede seguir dibujando la raqueta en alto por el último golpe, y el ganador «bajaba» volviendo a esa pose. Ahora los brazos descansan en una pose propia, baja.
- Revancha (1): aserción mal planteada en un test nuevo. **Queda fallando, pendiente de Rafael.**

## Pendiente de Rafael

`ZMatchCelebrationTests.Rematch_CutsItAtOnce_AndItHappensAgain` falla en `figures.AssertUntouched` (rotación de `ShoeL` en el primer cuadro de la revancha). Esa aserción compara contra la figura antes de que el saludo restaure los zapatos, y `CharacterView` nunca los escribe: fallaría igual sin celebración. No se cambió la aserción. El criterio 18 lo verifica `Rematch_LeavesTheFiguresAsCharacterViewDrawsThem_AndItHappensAgain`, que no compara con ese estado previo. Si Rafael lo acepta, se quita la línea `AssertUntouched` del primero o se borra ese test.

## Decisiones de implementación

- P3 A (delegada a SC-Lead): celebra quien gana.
- §4.2 dice que `AthletePoser` lo comparten la intro y la celebración. La celebración solo usa su convención de lados: mueve los brazos desde los hombros que ya dibujó `CharacterView`, y `AthletePoser` parte de hombros propios.
- Bajo una pantalla (la copa, el menú) las figuras quedan como las deja el saludo.
- El criterio 16 (tarjeta y botones como hoy) se cubre con que Revancha y «Volver al inicio» estén activos en `MatchOver` y con los tests existentes de la tarjeta; la opacidad en 0,28 s no tiene un test nuevo.

## Capturas

`Logs/art/match-celebration/` (no versionadas): 402×874 y 375×667, ES y EN, a 0,45 s, 1,20 s y después de 2 s, con victoria y derrota (`ZDeviceCapture.MatchCelebrationScreens`). Miradas en ES: el ganador mira a la cámara con raqueta y puño en alto sin quedar tapado, el perdedor palmea y los dos quedan en reposo.

**Resuelto el 22 dic** en la implementación (decisión DELEGADA al lead): la revancha deja zapatos y sombra en reposo y `AssertUntouched` se mantiene entera. Ver la cuarta corrida en [suite-completa.md](suite-completa.md).
