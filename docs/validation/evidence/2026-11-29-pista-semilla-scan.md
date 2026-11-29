# set36 — escaneo de semilla de la prueba de escena (drive suelto)

Fecha: 29 nov 2026. Head de partida: 75e16a49b503b154004489ee6f32cd8149ccc2c9.
Aprobación: Rafael, 28 nov 19:31 (cita en la spec, «Decisiones del PO»).

## Método
Escaneo único, fuera del UnityTest cronometrado: prueba temporal (no versionada, borrada) con `Timeout(int.MaxValue)`.
Mismo `LooseDrive.Judge` y mismo `StartLoose(seed, Medium, 0, Strong)` (Fondista como lo pone StartLoose) que `Scene_BannerMatchesAnIndependentLooseDrive_AndShowsAtLeastOne`.
Semillas 1 a 24 en orden, deteniéndose en la primera con drive suelto. Bajo el candado de Unity; `device.env` copiado con SHA-256 verificado y borrado después.
Primer intento: error CS0103 por un `using` faltante en la prueba temporal; 0 tests, sin resultados. Segundo intento: total=1 passed=1.

## Resultado: CHOSEN = ninguna
Las 24 semillas corrieron y terminaron (MatchOver, ninguna llegó al tope de 400000 pasos). En ninguna hubo una pausa que califique.
Detalle por semilla (pausas vistas, pasos, terminó): ver docs/validation/evidence/2026-11-29-pista-semilla-scan-seeds.txt.
Cada semilla: 7 pausas (8 en 13, 16, 20 y 23), found=False.

## Consecuencia
La prueba de escena no se cambió; sigue en rojo según la cita del 19:31.
DETENIDO motivo=ninguna semilla 1-24 tiene drive suelto natural.
