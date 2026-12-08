# GREEN de SP-56 (rombo del objetivo durante la repetición)

- Head probado: `c493fa32872b4cba422fd50984400ed3bd835739` (árbol limpio salvo `scripts/device.env`, ignorado, copiado sin leer con SHA-256 verificado y borrado al terminar).
- Comando, una vez, con el lock de Unity (liberado después): `scripts/test.sh playmode "ZReplay;ReticleVisibilityTests"`. XML: `playmode-results.xml`. (Un primer intento de lanzar el comando falló en el shell antes de abrir Unity —`sed -i` de macOS—, sin tomar el lock ni producir XML; no es una corrida.)
- Resultado: **total 139, 139 pasan, 0 fallan, 0 omitidos.** Incluye los dos tests nuevos de `ZReplayReticleTests` (el que fallaba en el RED y la guarda) y todos los tests existentes de repetición (`ZReplay*`: reproductor, grabador, botón, cámara lenta, disparo DEV) y `ReticleVisibilityTests`.
- Las puertas completas (EditMode, PlayMode, check-release) las corre SC-PM tras la revisión.
