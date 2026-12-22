# Jefes con personalidad, incremento 2: avisos y tarjeta final

22 dic 2026 · rama `claude/rival-personas-i2-notices`, sobre el incremento 1 · código en `89fd64c2`; después solo hay documentos.

**Autoría.** Implementó Claude Sonnet 5.6 (subagente). Diseño y revisión: Claude Opus 5.6. Por AGENTS §2 la revisión **no es independiente**. Los textos y reglas son **DELEGADA a Claude**. Contrato: [spec §4.3](../superpowers/specs/2026-12-22-jefes-personalidad.md).

## Qué cambia

- Una línea en la pausa cuando un jefe cambia de plan, o cuando ganas el punto donde le duele. Una por pausa; el de debilidad, máximo dos por partido.
- Al ganar con 3 puntos o más en su debilidad, la tarjeta dice cómo le ganaste. Al perder, repite el consejo de la etapa.
- Al salir del partido, la personalidad vuelve a su valor neutro.

El modo que se anuncia y el que se juega salen de la misma función, también entre los juegos de la final.

## Puertas

| Corrida (Unity) | SHA | Resultado |
|---|---|---|
| RED PlayMode, avisos | `a081b0e2` | 48 de 49 fallan, por aserción; la otra es guarda |
| GREEN PlayMode, avisos, 1.ª | `97ed2507` | 36 de 49 |
| GREEN PlayMode, avisos, 2.ª | `89fd64c2` | **49 de 49** |
| EditMode completo | `ab426eaf` | **2203 de 2203** |
| PlayMode completo | `ab426eaf` | **FALLA: 2485 de 2486**, solo `ZBoastPreviewTests`, intermitencia conocida |
| EditMode y PlayMode completos, los tres incrementos | `749a031e` | **2217 de 2217** y **2488 de 2488** |

La primera corrida GREEN **falló** y queda registrada. Los 13 fallos eran del montaje del test: no esperaba el fundido de la guía de saque y una ayuda de primer partido ocupaba el lugar de la nota de energía. No cambió código de producto ni se aflojó ninguna aserción.

Los textos se probaron en español e inglés en los seis tamaños de iPhone. Los puntos de los tests se cierran a mano, por reflexión, para no depender de la suerte.

## Evidencia

Capturas en `89fd64c2`: [375×667](../validation/evidence/2026-12-22-jefes-personalidad/avisos-375x667.jpg) y [402×874](../validation/evidence/2026-12-22-jefes-personalidad/avisos-402x874.jpg). El video de 14 s de la etapa 4 no se versiona.

## Observaciones

- En las capturas, «Seguir» sale blanco con el texto casi ilegible. Ya se ve así en una captura del 20 dic; no se tocó ni se sabe si pasa en el iPhone.
- En el iPhone chico, la nota puede quedar bajo la tarjeta del punto y una ayuda de primer partido. No tapa nada, pero es bastante texto junto.

## En el iPhone

1. Etapa 4: pierde 2 puntos seguidos; debe salir «Santi va en racha y se adueña de la T». Gana el siguiente: «Le cortaste la racha a Santi».
2. Gana un punto al fondo: «¡Ahí le duele! Al fondo», dos veces como máximo.
3. Mira si alcanzas a leer el aviso cuando sacas tú, y si estorba.
4. Pierde el partido: la tarjeta repite el consejo.
