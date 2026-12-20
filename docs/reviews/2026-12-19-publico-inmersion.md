# Público e inmersión · ronda 2 del 19 dic 2026

**Borrador bloqueado por la captura.** EditMode pasó completo. Al iniciar la comprobación visual, `ZDeviceCapture.CourtLooks` esperaba Barrio y obtuvo Cobre en `ZDeviceCapture.Courts.cs:68`. Unity salió con código 2, sin errores de compilación y sin producir PNG. Causa sin determinar. Se liberó el lock y se detuvo el trabajo técnico según AGENTS §2, sin corregir ni repetir. Hace falta autorización expresa para retomar el diagnóstico y repetir la captura.

**Decisión DELEGADA a Claude** (product lead). Rafael autorizó la ronda a las 09:48 de Chile, «Dale con eso», con la excepción temporal de Astra y del tope semanal hasta el reinicio de hoy. Spec, código y pruebas de Codex (`gpt-6.3-astra`, high), sin subagentes. Comprobación propia no independiente. Revisión cruzada aplazada.

## Alcance

- [Spec previa](../superpowers/specs/2026-12-19-publico-inmersion.md) en `222dc11a`. Barrio, Cobre y Noche usan la luz de cada sede en gradas, luminarias y pasillo exterior. El shader reutiliza los dos dibujos, las mallas y los atlas.
- La tribuna reacciona a los 12 golpes con ganador, al quedar en punto de partido o salvarlo y al empatar tras ir tres abajo desde el último empate. Ese último criterio es una elección de diseño visual. Se conserva el aplauso sonoro existente.
- Acercamiento al cerrar un punto importante y al saludo final, solo durante el dibujo. AX-1 y la guía del saque humano mantienen su encuadre. La repetición toma asiento según el último lado visible de la pelota y ajusta el campo a los fotogramas grabados.
- Base `65102706`, build 2131. Sin cambios a Camino, reglas, física, solver, M2-4, reloj, timing, presets ni hashes de §5. Sin fusión.

## Evidencia en el Mac

| Paso | Resultado |
|---|---|
| `782acf99` · `scripts/test.sh editmode ArenaReactionTests` | [RED](../validation/evidence/2026-12-19-publico-inmersion/red.xml) · 15/15 fallos por aserción guardados antes de implementar |
| `1578fb3f` · `scripts/test.sh editmode` | [GREEN](../validation/evidence/2026-12-19-publico-inmersion/green.xml) · 1.827/1.827, incluidas las 15 nuevas. Cero omitidas e inconclusas |
| `1578fb3f` · arnés gráfico aislado `scripts/capture.sh`, filtro `SquashClash.Capture.ZDeviceCapture.CourtLooks` | [Fallo](../validation/evidence/2026-12-19-publico-inmersion/captura.xml) · 0/1. Sin evidencia visual de las tres canchas |

XML frescos. Se publican extractos con totales y casos relevantes. Los originales quedan locales en `Logs/evidence/publico-inmersion/`. Pendientes la comprobación visual en SE y Pro, rendimiento y dispositivo. PlayMode completo, AutoQA y check-release aplazados por encargo.
