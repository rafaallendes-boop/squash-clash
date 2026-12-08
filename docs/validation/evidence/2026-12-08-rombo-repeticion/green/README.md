# GREEN de SP-56 (rombo del objetivo durante la repetición)

- Head probado: `c493fa32872b4cba422fd50984400ed3bd835739` (árbol limpio salvo `scripts/device.env`, ignorado, copiado sin leer con SHA-256 verificado y borrado al terminar).
- Comando, una vez, con el lock de Unity (liberado después): `scripts/test.sh playmode "ZReplay;ReticleVisibilityTests"`. XML: `playmode-results.xml`. (Un primer intento de lanzar el comando falló en el shell antes de abrir Unity —`sed -i` de macOS—, sin tomar el lock ni producir XML; no es una corrida.)
- Resultado: **total 139, 139 pasan, 0 fallan, 0 omitidos.** Incluye los dos tests nuevos de `ZReplayReticleTests` (el que fallaba en el RED y la guarda) y todos los tests existentes de repetición (`ZReplay*`: reproductor, grabador, botón, cámara lenta, disparo DEV) y `ReticleVisibilityTests`.
- Las puertas completas (EditMode, PlayMode, check-release) las corre SC-PM tras la revisión.

## Origen de la corrida (precisión, observación de Codex en la revisión de #169)

- La corrida GREEN empezó a las **11:09:32** y terminó a las **11:11:47 Chile** (XML: `start-time="2026-12-08 14:09:32Z"`, `end-time="2026-12-08 14:11:47Z"`). El commit del arreglo `c493fa3` se creó a las **11:12:02 Chile**, después de la corrida.
- Por eso no se puede afirmar por la cronología de git que la corrida se hizo sobre el commit `c493fa3`: se hizo sobre el árbol de trabajo con el arreglo aplicado, que se registró después como `c493fa3`.
- Entre `c493fa3` y el head del PR `bb63dc5` solo hay documentación (evidencia GREEN y registro de aprobaciones); el código es el mismo.
- Lo verificable: el XML guardado es de esa corrida (139/139) y el RED terminó antes de que empezara el GREEN.
