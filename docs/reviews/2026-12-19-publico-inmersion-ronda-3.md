# Público e inmersión · ronda 3 del 19 dic 2026

La repetición autorizada de `ZDeviceCapture.CourtLooks` pasó en el Mac del PO y generó 28 PNG nuevos. La captura original de la [ronda 2](2026-12-19-publico-inmersion.md) sigue registrada como fallida.

## Causa y corrección

La preparación de la captura marcaba como vistas las tarjetas del tutorial antiguo. La práctica guiada guarda su propio progreso en `sc.firstRun.guidedRally`. Si ese estado está pendiente, `FirstRunFlow.Play` abre la práctica antes de llegar a `LaunchMatch`, donde se aplica `CourtChoice.Current`. Por eso la primera aserción esperaba Barrio y leía Cobre, el tema inicial de `AppBootstrap`.

`CourtLooks` prepara la práctica como saltada con `GuidedRallyProgress.Skip(null)`, la misma operación que usa «Saltar». Sigue seleccionando cada cancha con `CourtChoice.Set` y entrando al partido por «Jugar». Amplía el `finally` existente para restaurar el progreso guiado y la preferencia «Prepara el partido» a su valor o ausencia original. Las aserciones y las escenas de captura se conservan.

## Evidencia

| Corrida | Commit probado | Resultado |
|---|---|---|
| Original, guardada como RED antes de corregir | `1578fb3f` | 0/1 por aserción en la línea 68, Barrio esperado y Cobre obtenido. Unity 2 y 0 PNG. [Extracto RED](../validation/evidence/2026-12-19-publico-inmersion/captura.xml) |
| Única repetición autorizada | `5d4f828dc1cb17c7a088c22ae9ada95743a23cfa` | 1/1, 0 fallos, 0 omisiones, 0 inconclusas. Unity 0, XML nuevo y sin errores CS ni cancelación. [Extracto GREEN](../validation/evidence/2026-12-19-publico-inmersion/captura-ronda-3.xml) |

```sh
scripts/capture.sh arena-courts "$PWD/Logs/capture" SquashClash.Capture.ZDeviceCapture.CourtLooks
```

En `Logs/capture/arena-courts/` se verificaron 14 PNG nuevos de 1125×2001 y 14 de 1206×2622, con integridad y decodificación comprobadas. Para cada resolución hay cuatro tomas por cancha (saque, rally, punto y repetición) y dos de Ajustes (ES y EN). Los XML íntegros, los logs de ambas corridas y el inventario SHA-256 de los PNG quedan locales en `Logs/evidence/publico-inmersion/ronda-3/`.

Autoría y verificación de Codex (`gpt-6.2-sol`, high), no independiente. Quedan pendientes la revisión visual de legibilidad y encuadre, la medición de rendimiento, la comprobación en dispositivo, la revisión cruzada y las puertas aplazadas (PlayMode completo, AutoQA y check-release).
