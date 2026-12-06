# Registro: PlayMode 956/957 en `1e1c7f7` (Entrena tu golpe, PR 1)

1 dic 2026. Este documento deja constancia del rojo oficial de PlayMode sobre `1e1c7f7`. **No se borra aunque una corrida posterior salga verde.**

## El rojo

- Head: `1e1c7f7603ae105af01f77ba9361ca135069f65b`, sobre `main` `1f321da`.
- Gate oficial, una sola vez, bajo el lock, 12:33–12:43 (hora de Chile).
- EditMode: 1146/1146, 0 fallos, 0 omitidos.
- PlayMode: **957 total, 956 pasaron, 1 falló**, 0 omitidos. XML de esa corrida (ignorado): `Logs/evidence/gates-entrena-golpe-1e1c7f7/playmode-results.xml`.
- Test existente: `ZBoastPreviewTests.TheView_OnlyReads_TheGestureAndTheController_AndWritesNoMetrics`, `NullReferenceException` en `ZBoastPreviewTests.cs:117`. El archivo del test no estaba en el diff de la rama.

## Diagnóstico

Quedó registrado en `docs/reviews/2026-12-01-entrena-zboastpreview-diagnostico.md`, commit [`b95a3dfe75499d28f67de88de75be3175346d85f`](https://github.com/rafaallendes-boop/squash-clash/commit/b95a3dfe75499d28f67de88de75be3175346d85f). Conclusión: el objeto null es `preview.M24`; la rama no lo causa; es un fallo intermitente preexistente (también visto el 30 nov en `4de35fe`, sin `ShotDrill*`).

Tras el rebase sobre `origin/main` `683ed6a` (merge de #134), el mismo diagnóstico queda en `f90a6f1`; el contenido no cambió. El código del PR 1 es el de `1e1c7f7` / `66da66a`, sin cambios.

## Decisión D1

SC-Lead, 1 dic 2026, 13:18 (hora de Chile), con la delegación de Rafael de hoy: sí a D1. Condiciones:

1. El 956/957 sobre `1e1c7f7` queda registrado como falla intermitente preexistente de `ZBoastPreviewTests.TheView_OnlyReads`, con el diagnóstico `b95a3df`. Ese rojo no se borra aunque la nueva corrida salga verde.
2. El rebase no cambia el código del PR. No se toca ningún test existente.
3. Cada gate oficial corre una sola vez sobre el head rebasado. Si `ZBoastPreview` u otro test existente vuelve a fallar, se para y se avisa, sin reintentar.
4. Si todo da verde, el head está verificado y el PR es MERGEABLE, se pide el sí de merge a SC-Lead.

check-release, AutoQA mvp y AutoQA mvp `--suite volley` no se corrieron sobre `1e1c7f7`. La nueva corrida oficial es sobre el head rebasado, no un reintento del Pass de `1e1c7f7`.
