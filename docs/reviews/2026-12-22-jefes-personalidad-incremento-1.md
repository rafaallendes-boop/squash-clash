# Jefes con personalidad, incremento 1: estilo de juego

22 dic 2026 · rama `claude/project-thread-u1ve65` · código en `b899c47e`; después solo hay documentos.

**Autoría.** Spec, código y revisión: Claude (Opus 5.5 en la nube y Opus 5.6 en el Mac). AGENTS §2 pide Sonnet para implementar: el ajuste de Nate y del experimento lo escribió Opus. La revisión **no es independiente**. Los valores son **DELEGADA a Claude**.

## Qué cambia

Santi, Cote, Nate y Lucho eligen golpes con su propia personalidad y cambian de plan según el partido. Spec: [jefes con personalidad](../superpowers/specs/2026-12-22-jefes-personalidad.md).

## Qué se corrigió del traspaso

- **Nate.** Leyéndote respondía corto, quedaba adelante y el globo siguiente lo pasaba: jugar siempre largo ganaba más contra él que contra un rival sin personalidad. Ahora te espera 0,5 m más atrás y responde con dos paredes. Si varías, es un «Completo» exacto.
- **Bot del consejo.** Jugaba alto con potencia media, que en este motor cae corto, y perdía contra todos. Ahora juega alto y fuerte. La banda no se tocó.

## Puertas

| Corrida (Unity) | SHA | Resultado |
|---|---|---|
| RED EditMode, personalidades | `88710e0c` | 6 de 12 fallan, por aserción |
| RED PlayMode, personalidades | `88710e0c` | 1 de 2 falla, por aserción; la otra es guarda |
| RED EditMode, Nate | `d5c501a0` | 1 de 13 falla, por aserción |
| GREEN EditMode, Nate | `b899c47e` | 13 de 13 |
| EditMode completo | `5dd8a387` | **2155 de 2155** |
| PlayMode completo, 1.ª | `5dd8a387` | **FALLA: 2435 de 2437** |
| PlayMode completo, 2.ª | `be1a8fcc` | **FALLA: 2436 de 2437** |

**Ninguna de las dos corridas propias de PlayMode quedó en verde.** Rafael autorizó la repetición.

- 1.ª: `ZVsPlateTests.C4` y `C4b` (el panel no entrega el toque a la placa «VS»). En la 2.ª **pasaron**: son intermitentes, sin causa demostrada. Ya habían fallado juntos en #190, SP-81 y #259.
- 2.ª: solo `ZBoastPreviewTests`, la intermitencia ya registrada en AGENTS §6. Causa probable: el test usa un margen de 1 ULP que el Input System puede perder al redondear.

**Validación conjunta.** La suite completa de la rama del incremento 3, que contiene este, pasa entera en `749a031e`: EditMode 2217 de 2217 y PlayMode **2488 de 2488**. AGENTS §3 permite validar así varias PR (22 dic). Ahí Nate ya lleva el ajuste del incremento 3.

El primer RED de Nate se confirmó en Unity después de escribir el arreglo; antes solo se había visto fuera de Unity. `RallyParams` sigue en `188e3c238238` y los defaults en `207da8f2c636`.

## Medición oficial

200 partidos por celda, en `5dd8a387`. Puntos que gana el humano; el error de cada diferencia ronda ±1,5 a 2 puntos porcentuales (pp).

| Jefe | Novato, sin → con | Cambio | Ventaja de seguir el consejo, sin → con |
|---|---|---|---|
| Santi | 56,6 % → 61,0 % | +4,4 pp | +5,8 → **+4,1 pp** |
| Cote | 33,8 % → 37,2 % | +3,4 pp | +9,6 → **+11,8 pp** |
| Nate | 16,8 % → 16,0 % | −0,9 pp | −22,6 → **−13,2 pp** |
| Lucho | 21,6 % → 22,7 % | +1,0 pp | +5,1 → **+9,4 pp** |

- **Criterio 12 (±8 pp): se cumple en los cuatro.** Santi, Cote y Lucho quedan algo más fáciles para el novato.
- **Criterio 13 (seguir el consejo gana más): se cumple en tres.** Con Nate no: el bot que siempre juega largo sigue sumando más que el que varía, aunque ahora suma 9 pp menos que antes. El bot que varía es débil y no permite separar cuánto es del bot y cuánto del consejo.
- Con Santi el consejo sirve, pero su personalidad no hace que sirva más.
- La columna `weakness` de `verdict.tsv` compara con y sin personalidad; no es el criterio 13.

## En el iPhone

1. Etapa 4, Santi: espera sobre la T y corta de volea lo de media altura.
2. Pelotas altas y largas: lo sacan de la T.
3. Si te gana 2 puntos seguidos, volea y ataca más.
4. Etapa 12, Nate: si juegas siempre al fondo, te espera más atrás y responde largo (con el ajuste del incremento 3).
