# B1 — evidencia de diagnóstico (15 dic)

Diagnóstico de los 11 fallos de PlayMode de la pila #188/#189, sobre `fix/rival-stack-playmode` (merge de `origin/main` 87a35edd en `feat/rival-alcanza`).

- `ritual-filtered-merged-head-results.xml`: `scripts/test.sh playmode ZRivalServeRitualTests` en la cabeza fusionada: 7/10, fallan los 3 que esperan que el rival saque (Easy, `Seed=3`).
- `scan1-...txt`: 16 semillas, Easy y Medium, piloto automático σ=0, variante `stack` (valores por defecto) frente a `main` (`DefenseDeepLob=0`, `RivalFollowGain=0` en el mismo código). Tope de 300 000 pasos.
- `scan2-...txt`: 40 semillas Easy hasta el final del partido (líneas `EASY`) y 24 semillas del Definidor con drives cruzados fuertes, 900 s (líneas `VOLLEY`).
- `ZB1DiagTests.cs.txt`: la instrumentación temporal (versión de scan2; scan1 usó una versión anterior del mismo bucle). No se versiona como test.
