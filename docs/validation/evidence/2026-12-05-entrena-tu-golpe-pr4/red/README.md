# RED de «Entrena tu golpe» PR 4 (récord por tanda)

- **Comando:** `scripts/test.sh playmode DrillRecords` (con el lock compartido de Unity).
- **HEAD de las pruebas:** `a0d9a0a` (esqueleto `6e92c66` más la corrección de dos casos de prueba; el esqueleto de producción no cambió).
- **Totales:** total=22, aprobadas=5, falladas=17, omitidas=0.
- **Errores CS:** 0. **NullReferenceException:** 0.
- **Tipo de falla:** por aserción en las 17. `Find` falla con «missing element drill-end-record» o «missing element records-drills-value» (los elementos no existen), y las pruebas de regla fallan por valor (`ApplyDrill` devuelve `(false, 0)`, `DrillBest` devuelve `null`, `AllKeys()` no contiene las claves nuevas).
- **Guardas que pasan desde el inicio (5):** `CutRuns_DoNotSetARecord` (4 casos: `exit`, `rally`, `rally-while-closing`, `foreign-launch`; el esqueleto no escribe nada, así que son guardas del criterio (c)) y `DrillRecord_KeysAreCoveredByTheMatchPrefix` (solo mira el nombre de `DrillKey`).
- **Nota:** una primera corrida (`6e92c66`) dio 22/4/18; un caso de `CutRuns` y la tercera tanda de `EndCard_ShowsAndUpdatesTheRecord` se ajustaron (error del propio test, no de producción) y se corrió de nuevo.
- Solo se guarda el XML; no se versiona ningún `.log`.

## Cambios posteriores al RED

El commit `9dbd621` ajustó tres cosas después de este RED; ninguna cambia un criterio:
- Quitó la aserción «texto no cortado» sobre `records-drills-value` en `ZDrillRecordsLayoutTests`: el valor más ancho («Drive 12 de 12 · Volea 8 de 8») se parte en dos líneas a 26 px, y `AssertFits` lo permite. El criterio (e) sigue cubierto por `AssertFits`.
- Reemplazó `Shown(label)` por `resolvedStyle.display == Flex` en `ZDrillRecordsTests.cs` (~:121): ese test no cede un cuadro, así que el layout aún no mide la etiqueta y `Shown` (que exige ancho y alto mayores que 0) falla aunque la etiqueta esté visible. La cobertura real de visibilidad está en `EndCard_HiddenAndInertWhenRecordsAreOff` y en `ZDrillRecordsLayoutTests` (~:112).
- Recortó `.sc-records-value` `margin-bottom` de 16 a 8 px en `Hud.uss` para que la pantalla «Tus récords» con la fila nueva quepa en el SE; el addendum permite recortar márgenes y rellenos.
