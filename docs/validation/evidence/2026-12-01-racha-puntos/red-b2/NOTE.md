# RED de (b2) ajustado

El 1 de diciembre de 2026, de 12:15:43 a 12:16:23 (hora de Chile, UTC−03:00), se ejecutó una vez `./scripts/test.sh playmode DemoUsedMidMatchPreventsStoringAndAnnouncingThePointStreak` con el lock de Unity. El código era el del esqueleto `fd926cd94562496b110bc73334267084b27a0801`, con el test (b2) ajustado de `10a0479e12aa7f0d48fef4fcb28327fc3748f288` y la semilla 9.

`RESULT: total=1 passed=0 failed=1 skipped=0`

La Demo ganó un punto para el humano antes de `MatchOver` y se apagó con el partido abierto. Al terminar, falló la aserción del criterio `Best ≥ 1`: el esqueleto devolvió `0`. La premisa del marcador se cumplió.

El comando terminó con código 1. El XML corresponde a esta corrida y `grep -c 'error CS'` dio 0. Se liberó el lock al terminar. G1 y los demás tests quedaron fuera de esta corrida, al igual que AutoQA.
