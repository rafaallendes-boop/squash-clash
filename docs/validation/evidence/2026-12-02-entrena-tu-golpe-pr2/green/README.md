# GREEN de «Entrena tu golpe», PR 2

Corridas del 4 dic 2026 en el Mac del PO, bajo el lock de Unity, sobre el head `719f88b27d95425ef53ed7413badb286ce9bc630` (merge de `origin/main` `ce0c6c3` en `feat/entrena-pr2`), con `git status --porcelain` vacío antes de cada corrida. SHA del árbol `Assets` de las corridas: `8ea3f9a12ef7521dc389437a039b3c6f537e1cf7`. El commit de esta evidencia solo toca `docs/`, así que el código del head final es idéntico al de las corridas (`git diff 719f88b HEAD -- . ':!docs'` vacío). Esta evidencia reemplaza la anterior (head `34f8a14`, antes de traer main).

| Comando | Total | Pasaron | Fallaron | Omitidos | Errores CS |
|---|---:|---:|---:|---:|---:|
| `./scripts/test.sh playmode ShotDrillMenu` | 51 | 51 | 0 | 0 | 0 |
| `./scripts/test.sh playmode Guard_ProdMenu` | 1 | 1 | 0 | 0 | 0 |
| `./scripts/test.sh editmode` | 1170 | 1170 | 0 | 0 | 0 |
| `./scripts/test.sh playmode` | 1146 | 1146 | 0 | 0 | 0 |
| `./scripts/check-release.sh` | OK (dev y prod, build 1348, etiqueta `0.1.0+719f88b`, sin `*`) | | | | |
| `./scripts/autoqa.sh mvp` | PASS, 102/102, nivel de escalación 1 | | | | |

Una corrida oficial de cada una; cada comando salió con código 0 y generó XML nuevo.

## Archivos
- `playmode-ShotDrillMenu-results.xml` y `playmode-Guard_ProdMenu-results.xml`: XML de las corridas filtradas, con los bloques `<output>` de consola quitados. Los 52 casos mostraron `config=207da8f2c636` (defaults de §5, sin cambio) en su salida original.
- `editmode-summary.tsv` y `playmode-summary.tsv`: totales por suite (fixture) de las corridas completas y la lista de casos que no pasaron (ninguno). Los XML completos pesaban ~0,9 MB cada uno aun sin `<output>`, por eso solo se versiona el resumen.

## Saneado
Los XML se tratan con un script que quita los bloques `<output>` y reemplaza `$HOME` por `HOME` y la ruta del worktree por `REPO`. Se excluyeron los `.log`. Se verificó con grep la ausencia de `/Users/`, del nombre de usuario y de identificadores del iPhone.
