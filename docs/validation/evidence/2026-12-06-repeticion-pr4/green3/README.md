# GREEN 3 — cambios de la ronda 2 de la revisión de #159, 6 dic 2026

Comando: `./scripts/test.sh playmode "ZReplayPlayerTests;ZReplayDevTriggerTests"`, bajo el lock de Unity (tomado solo para la corrida y soltado al terminar). Resultado: total=26 passed=26 failed=0 skipped=0, 0 errores CS. Primera y única corrida de esta ronda.

Cambio en producción, uno solo (`ReplayPlayer.Tick`): la validez del búfer (`buffer==null || Count<2`, lo que pasa cuando el grabador vacía `Best` por Demo, spec 8.6) se comprueba **antes** de las salidas por reloj en pausa y por cuadro final. Si ya no vale, `End(false)`: la repetición se corta, devuelve las vistas y no se anuncia como vista entera.
Hallazgo 4: sin cambios en `ReplayDevSection` ni en `DevControlLog`; la pregunta sigue abierta tal como se formuló. Puertas completas pendientes hasta #126.
