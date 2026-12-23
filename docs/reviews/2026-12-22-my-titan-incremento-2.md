# My Titan, incremento 2 — informe y traspaso

22 dic 2026 · RAL-215 · código en `84b06f09`, apilado sobre #286 · [spec](../superpowers/specs/2026-12-22-my-titan-vestuario.md) · [plan](../superpowers/plans/2026-12-22-my-titan-i2.md)

**Estado (23 dic): código terminado y corrida completa en verde** sobre `959c5491`, que ya incluye `main` en `869e0d54`. Para fusionar faltan que entre antes #286, verlo en un iPhone y el sí de Rafael.

**Autoría y revisión.** Spec, plan y diseño: Claude Opus 5.6. Código y tests: subagentes Claude Sonnet 5.6. Revisión: Claude Opus, **no independiente**. Sin Codex.

## Qué hace

- Una pantalla «Vestuario» en la ficha del Titán: poleras, shorts, raquetas, zapatillas, cintas y lentes, por 60 a 220 monedas.
- Tocar algo propio lo pone. Tocar algo que no es propio solo se lo prueba; comprarlo es otro botón, que dice el precio o cuánto falta.
- Las monedas solo se ganan jugando. Ningún artículo cambia el partido.
- El guardado pasa a la versión 2 y lee los de la versión 1 sin perder nada.

## Corrida completa

23 dic 2026, de 07:30 a 08:19 hora de Chile, en el Mac de Rafael, sobre `959c5491`. Una sola corrida, sin repeticiones.

| Puerta | Resultado | Duración |
|---|---|---|
| EditMode completo | 2436 de 2436 | 3 min |
| PlayMode completo | 2807 de 2807 | 45 min |
| `check-release`, perfiles dev y prod | OK | 1 min |

Ninguna prueba omitida ni inconclusa. AutoQA no se corrió: el cambio no toca timing, gesto ni contrato. Los XML y logs quedan en el worktree, sin versionar, en `Logs/evidence/i2-full-959c5491/`. Lo posterior a `959c5491` es solo este informe.

SHA-256 de los XML:

- EditMode: `a68dc34d8508998a064ce44475a7d93bf9a1337743dfb1ad941f1c4f1fa655bb`
- PlayMode: `2ad51101b6c9c7a2cf3c863a7efb17d21f5a24cf85d67106ea43fa48efb06930`

## Pruebas filtradas

| Corrida | Código | Resultado |
|---|---|---|
| EditMode, reglas del Titán y textos | `84b06f09` | 158 de 158 |
| PlayMode, dibujo, vestuario y Titán en el partido | `84b06f09` | 69 de 69 |
| PlayMode, vestuario, ficha, recompensas y `ReticleVisibilityTests` | `4b1cb27c` | 107 de 107 |

El único cambio de código posterior a `4b1cb27c` es el dibujo y los nombres de los lentes. Hubo además corridas fallidas durante el trabajo: los RED previstos y errores en pruebas nuevas (de compilación, una lectura equivocada y un montaje de la repetición). Constan en los commits o en este resumen; ninguna prueba existente falló.

Que lo comprado se vea en la repetición se probó armando la escena de repetición con las figuras del partido, no con un punto grabado.

En cuatro pruebas existentes cambió un número: la versión que representa «más nueva», de 2 a 3, porque el incremento 2 ya usa la 2. Sus aserciones no cambiaron.

**Una parada durante el trabajo.** El primer plan mezclaba lo gratis y lo de pago en `TitanLookCatalog.Options` y habría obligado a reescribir pruebas existentes. El subagente se detuvo antes de implementar y el diseño cambió (E-4 de la spec).

## Decisiones DELEGADAS a Claude

- Una sola pantalla para tienda e inventario (E-1), los precios de partida (E-2) y comprar sin confirmación (E-3).
- Lo de pago va en una lista aparte (E-4).

## Límites conocidos

- Nada se ha probado en un iPhone.
- «Raqueta» y «Calzado» dejan un espacio vacío, para que el jugador no salte al cambiar de pestaña. «Ropa» queda densa en el SE.
- Los lentes se ven chicos con el jugador de cuerpo entero; los ámbar son los que menos resaltan.
- El Lead miró 8 capturas; el subagente, otra muestra.
- Las muestras oscuras se apoyan en su borde fino. Los nombres de los colores no se ven en pantalla.
- Queda poco margen de geometría para más accesorios.

## Traspaso

- **Worktree:** `~/orca/workspaces/squash-clash/my-titan-i2`, rama `claude/my-titan-i2`. Carril de Unity: `~/sc-unity-mytitan.lock`, compartido con el worktree `my-titan`.
- **Capturas locales, sin versionar:** `Logs/captures/my-titan-i2/`.
- **Archivos clave:** `Core/Titan/TitanShop.cs`, `Core/Titan/TitanSave.cs`, `Runtime/Titan/TitanWardrobe.cs`, `AthleteLook.cs`, `AthleteModel.cs`.

**Próximo paso**

1. Probar en el iPhone lo de abajo y pedir el sí de Rafael, primero para #286 y después para esta PR.
2. Después de fusionar #286, cambiar la base de esta PR a `main`. Si `main` trae código nuevo para entonces, la corrida del 23 dic no cubre ese head.
3. El incremento 3 (RAL-216) no está empezado.

**En el iPhone:** si se distingue lo puesto de lo que se está probando, si los lentes se notan desde la cámara del partido, y si los precios se sienten justos.
