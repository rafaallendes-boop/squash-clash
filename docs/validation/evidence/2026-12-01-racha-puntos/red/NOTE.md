# RED inválido por falta de espacio

El 1 dic 2026, de 10:55:58 a 10:56:09 (hora de Chile, UTC−03:00), se ejecutó una vez `./scripts/test.sh editmode PointStreakTests` sobre el esqueleto `fd926cd94562496b110bc73334267084b27a0801`, con el lock de Unity tomado.

```text
RESULT: total=0 passed=0 failed=0 skipped=0
```

Unity se detuvo al resolver paquetes por falta de espacio (`ENOSPC` en `com.unity.burst` y `com.unity.shadergraph`). El script terminó con código 1. `grep -c 'error CS' Logs/editmode.log` dio `0`. La corrida no llegó a ejecutar aserciones ni generó `editmode-results.xml`, por lo que este intento no es un RED válido.

PlayMode se canceló antes de iniciar. No hay línea `RESULT:` ni `playmode-results.xml`. G1, el criterio (f) y las demás guardas que requieren Unity quedaron sin evaluar. El diff desde `1f321da` solo agrega los tres archivos de test y sus `.meta` en el árbol de pruebas.

Se liberó el lock al detener la corrida. El esqueleto queda como punto de partida. El verde y los gates oficiales quedan pendientes.
