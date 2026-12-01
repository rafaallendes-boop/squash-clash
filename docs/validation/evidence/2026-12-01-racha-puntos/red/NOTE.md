# RED de «Racha de puntos»

El intento anterior, registrado en `fb6c9cf`, se detuvo por falta de espacio (`ENOSPC`) el 1 dic 2026 a las 10:56, hora de Chile. EditMode dio `RESULT: total=0 passed=0 failed=0 skipped=0`, sin XML ni aserciones. PlayMode quedó sin ejecutar.

El 1 dic 2026 se repitió el RED con el lock de Unity, sobre el esqueleto `fd926cd94562496b110bc73334267084b27a0801`. El HEAD de ejecución fue `fb6c9cff1218313297b03f19c3dc93741015dfc6`, cuyo único cambio respecto del esqueleto era la nota del intento anterior. Cada comando se ejecutó una vez.

- `./scripts/test.sh editmode PointStreakTests`, de 11:52:55 a 11:53:31 (Chile, UTC−03:00).
  `RESULT: total=9 passed=3 failed=6 skipped=0`
- `./scripts/test.sh playmode ZPointStreak`, de 11:53:31 a 11:54:24 (Chile, UTC−03:00).
  `RESULT: total=28 passed=14 failed=14 skipped=0`

Ambos XML se generaron en esta corrida y se copiaron byte a byte. Los dos comandos terminaron con código 1 por aserciones de NUnit. `grep -c 'error CS'` dio 0 en ambos logs. Se liberó el lock al finalizar.

- **EditMode.** Pasaron las tres guardas de (a) con `Best` y `Current` en 0, incluido el reinicio. Los seis casos con `Best` o `Current` distinto de 0 fallaron con el valor observado `(0, 0)`.
- **PlayMode.** Pasaron las guardas de (a) para 0 y abandono, (b3) para el partido fuera del menú, (d) para las claves y valores existentes, los ocho casos de (f) para la tarjeta y **G1**, la guarda del humano pasivo con semilla 9. Fallaron las dos lecturas del récord de (a), las precondiciones `Best ≥ 1` de (b1) y (b2), la búsqueda de la clave en `AllKeys()` de (c) y los nueve casos de (e) por falta de `records-point-streak-value`.
