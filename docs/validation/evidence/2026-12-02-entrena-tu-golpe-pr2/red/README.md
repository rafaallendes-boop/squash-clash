# RED de «Entrena tu golpe», PR 2

Corridas del 2 dic 2026 en el Mac del PO, bajo el lock de Unity. HEAD `b9b1f911e6b21feec591bfc601d6f9c72b147eb5`. SHA del árbol `caf8876ff597c2736775d3488f8f90cb06953a66`.

| Comando | Total | Pasaron | Fallaron | Omitidos | Errores CS |
|---|---:|---:|---:|---:|---:|
| `./scripts/test.sh playmode ShotDrillMenu` | 51 | 0 | 51 | 0 | 0 |
| `./scripts/test.sh playmode Guard_ProdMenu` | 1 | 0 | 1 | 0 | 0 |

Cada comando salió con código 1 y generó XML nuevo. Los 51 casos nuevos fallaron por la aserción `missing element menu-drill`. La guarda de producción pasó la aserción que exige ocultar «Práctica (dev)» y falló en Q1(i), con 0 entradas «Entrena tu golpe» y 1 esperada. Las guardas existentes de arranque y práctica sin tanda (j), y de alcance y hashes (m), quedan para las puertas completas. EditMode carece de RED porque este incremento agrega pruebas de PlayMode.

`playmode-results.xml` reúne los casos de ambas corridas y conserva sus aserciones y trazas. Se excluyó la salida de consola y se dejaron las rutas de fuente relativas. Se verificó la ausencia de rutas privadas e identificadores del iPhone.
