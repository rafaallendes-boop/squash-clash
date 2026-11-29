# Diagnóstico de solo lectura: por qué ninguna pausa de las semillas 1–24 califica como drive suelto (29 nov 2026)

Cita del PO (29 nov 13:34, vía SC-Lead): «Sí, apruebo un diagnóstico de solo lectura, sin cambiar Judge, umbrales, semillas ni la prueba, que anote qué condición falla en cada pausa de esas 24 semillas».

Head de partida `7e3b10c`. No se cambió `LooseDrive.cs` ni `ZLooseDriveHintTests.cs` (diff vacío). Un escáner temporal de PlayMode (`Timeout(int.MaxValue)`, no versionado, borrado) repitió el montaje y el cableado del bucle de semillas de `Scene_BannerMatchesAnIndependentLooseDrive_AndShowsAtLeastOne`: `StartLoose(seed, Medium, 0, Strong)`, mismos handlers `ShotResolved`/`RivalSwing`/`PointEnded`, mismos argumentos de Judge (`lastAppliedHumanStroke = seed_have`, `lobMinAimY = ServeKindLobMinAimY = 3`, `CourtDimensions.Standard()`, `forceForTests = true`). En cada `PointEnded` se evalúan las cláusulas en el orden de Judge (réplica; se verificó que el Judge real devuelve None en las 172 pausas, igual que la réplica). Cada semilla corrió hasta MatchOver. Prueba del escáner: 1/1 verde, 24 semillas completas.

Detalle por pausa: [2026-11-29-pista-diagnostico-pausas.csv](2026-11-29-pista-diagnostico-pausas.csv) (172 filas; entradas, banderas por subcondición de IsDrive, bounce, shortBall/wide, Classify, primera cláusula que falla y si calificaría ignorando solo esa).

## Totales por la primera cláusula que falla (172 pausas)

| Cláusula | Pausas |
|---|---|
| 1. enabled/inMatch/matchOver/humanServePause | **168** (144 con humanServePause=true; 24 con matchOver=true, el último punto de cada partido) |
| 2. autopilot && !forceForTests | 0 |
| 3. !lastAppliedHumanStroke | **4** |
| 4. !IsDrive | 0 |
| 5. rivalRacketContacts != 1 | 0 |
| 6. winner/cause/reception | 0 |
| Pasan todas hasta Classify | **0** |

## Habría calificado si se ignorara solo la primera cláusula que falló

**0 de 172.** Por cláusula: cláusula 1 → 0 de 168; cláusula 3 → 0 de 4. Las 168 pausas de la cláusula 1 fallan además, en cadena, las cláusulas 5 y 6 (patrón 1+5+6 en las 168); las 4 de la cláusula 3 fallan además la 4 y la 5 (una también la 6). Ningún Classify se ejecutó con resultado distinto de None.

## Lo que muestran los datos

- Las 168 pausas con la cláusula 1 son puntos que gana el humano (autopilot): rival ≠ ganador, 0 contactos de raqueta del rival tras el golpe del humano (`rivalRacketContacts`=0 en las 172), y causa/recepción son `Human/DoubleBounce/Air` (94), `Late` (70), `Unreachable` (3), `SystemFault` (1). IsDrive sí se cumple en esas 168 (golpe aplicado, sin volea, sin lateral, power 0,85 > 0,5, aimY < 3).
- Solo 4 de 172 pausas las gana el rival (semillas 13, 16, 20 y 23; `Rival/DoubleBounce`, tres `Unreachable` y una `NoSwing`). En esas cuatro el humano no tuvo un golpe aplicado (Perfect/Valid) en el punto (`lastAppliedHumanStroke`=false), por lo que no hay golpe del humano que juzgar y el bounce es null.
- Ninguna pausa llegó a Classify. Ninguna falló solo en winner/cause/reception. Ninguna falló solo en una subcondición de IsDrive: las subcondiciones de IsDrive solo fallan donde antes ya falló la cláusula 3.

## Resumen por semilla

| Semilla | Pausas | con humanServePause | con matchOver | sin golpe aplicado del humano | gana el rival | llegan a Classify |
|---|---|---|---|---|---|---|
| 1 | 7 | 6 | 1 | 0 | 0 | 0 |
| 2 | 7 | 6 | 1 | 0 | 0 | 0 |
| 3 | 7 | 6 | 1 | 0 | 0 | 0 |
| 4 | 7 | 6 | 1 | 0 | 0 | 0 |
| 5 | 7 | 6 | 1 | 0 | 0 | 0 |
| 6 | 7 | 6 | 1 | 0 | 0 | 0 |
| 7 | 7 | 6 | 1 | 0 | 0 | 0 |
| 8 | 7 | 6 | 1 | 0 | 0 | 0 |
| 9 | 7 | 6 | 1 | 0 | 0 | 0 |
| 10 | 7 | 6 | 1 | 0 | 0 | 0 |
| 11 | 7 | 6 | 1 | 0 | 0 | 0 |
| 12 | 7 | 6 | 1 | 0 | 0 | 0 |
| 13 | 8 | 6 | 1 | 1 | 1 | 0 |
| 14 | 7 | 6 | 1 | 0 | 0 | 0 |
| 15 | 7 | 6 | 1 | 0 | 0 | 0 |
| 16 | 8 | 6 | 1 | 1 | 1 | 0 |
| 17 | 7 | 6 | 1 | 0 | 0 | 0 |
| 18 | 7 | 6 | 1 | 0 | 0 | 0 |
| 19 | 7 | 6 | 1 | 0 | 0 | 0 |
| 20 | 8 | 6 | 1 | 1 | 1 | 0 |
| 21 | 7 | 6 | 1 | 0 | 0 | 0 |
| 22 | 7 | 6 | 1 | 0 | 0 | 0 |
| 23 | 8 | 6 | 1 | 1 | 1 | 0 |
| 24 | 7 | 6 | 1 | 0 | 0 | 0 |

(Las semillas 1–24 tienen 7 pausas, salvo 13, 16, 20 y 23 con 8. Cada columna cuenta pausas; una pausa puede estar en varias columnas.)

## Alcance

Solo evidencia. No se cambió Judge, umbrales, semillas ni la prueba, ni se simuló un cambio en producción; el recuento «ignorando la cláusula» es aritmético sobre las banderas del CSV. No se propone ninguna opción de producto.
