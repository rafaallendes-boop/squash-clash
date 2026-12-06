# RED de «Entrena tu golpe» PR 4 (récord por tanda)

- **Comando:** `scripts/test.sh playmode DrillRecords` (con el lock compartido de Unity).
- **HEAD de las pruebas:** `a0d9a0a` (esqueleto `6e92c66` más la corrección de dos casos de prueba; el esqueleto de producción no cambió).
- **Totales:** total=22, aprobadas=5, falladas=17, omitidas=0.
- **Errores CS:** 0. **NullReferenceException:** 0.
- **Tipo de falla:** por aserción en las 17. `Find` falla con «missing element drill-end-record» o «missing element records-drills-value» (los elementos no existen), y las pruebas de regla fallan por valor (`ApplyDrill` devuelve `(false, 0)`, `DrillBest` devuelve `null`, `AllKeys()` no contiene las claves nuevas).
- **Guardas que pasan desde el inicio (5):** `CutRuns_DoNotSetARecord` (4 casos: `exit`, `rally`, `rally-while-closing`, `foreign-launch`; el esqueleto no escribe nada, así que son guardas del criterio (c)) y `DrillRecord_KeysAreCoveredByTheMatchPrefix` (solo mira el nombre de `DrillKey`).
- **Nota:** una primera corrida (`6e92c66`) dio 22/4/18; un caso de `CutRuns` y la tercera tanda de `EndCard_ShowsAndUpdatesTheRecord` se ajustaron (error del propio test, no de producción) y se corrió de nuevo.
- Solo se guarda el XML; no se versiona ningún `.log`.
