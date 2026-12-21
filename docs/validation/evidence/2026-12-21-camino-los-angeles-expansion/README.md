# Evidencia RAL-209 · Camino a Los Ángeles en 16 etapas

[Spec](../../../superpowers/specs/2026-12-21-camino-los-angeles-expansion.md). Autoría: Claude (`claude-opus-5-5`). Unity 6000.3.27f1, Mac del PO, con el lock `sc-unity.lock`. `scripts/device.env` se copió sin leerlo antes de cada corrida, después de verificar su `shasum`, y se borró al terminar. No se versiona.

## RED (`c9805b9a`)

[`red.tsv`](red.tsv) tiene una fila por test, con el resultado y el tipo de fallo:

- **EditMode, `CareerExpansionTests`:** 27 tests. 20 fallan por aserción. Los 7 restantes pasan. Son la guarda de textos corruptos, que también se cumple con 11 etapas porque allí no se lee ningún `4:`.
- **PlayMode, `ZCareerExpansionLayoutTests`:** 19 tests, los 19 fallan por aserción.
- No hubo errores CS ni excepciones.

## GREEN (desarrollo, antes del commit GREEN)

[`green.tsv`](green.tsv) tiene una fila por cada test del RED. Los 27 de EditMode y los 19 de PlayMode pasan.

| Corrida | Resultado |
|---|---|
| EditMode completo | 2109/2109 |
| PlayMode `ZCareerExpansionLayoutTests` (antes de r1) | 19/19 |
| PlayMode focalizado: `ZCareer*`, `ZShowCourt`, `ZCourtTheme`, `ZSidePointLayoutTests`, `ZGuidedRallyFlowTests`, `ZReviewerWalkthroughTests`, `ZPlayerLocalizationTests`, `ZMatchSetupTests` y `ZChallengeReturnTests` | 375/376 |
| PlayMode `ZCareerRestartTests`, tras corregir el literal | 6/6 |

El único fallo de la corrida focalizada fue `ZCareerRestartTests.Yes_ClearsTheLadder…`. Esperaba «Etapa 1 de 11», un literal del recorrido de 11 etapas que faltaba actualizar.

Ese fallo no se resolvió repitiendo la corrida para obtener un Pass. El encargo pide actualizar los tests que asumían 11 etapas, y este test faltaba en esa lista. Se cambió solo el literal a «Etapa 1 de 16», sin tocar el criterio ni el umbral. Después se corrió esa clase una vez y pasó 6/6.

Fue una corrida de desarrollo, no una puerta. La regla de detenerse ante un defecto (AGENTS §2) y la regla de PlayMode del encargo se aplican a las puertas sobre el head final. Esas puertas se corren una sola vez y constan en la PR. Si se lee la regla de forma más estricta, esta corrección quedaría sin autorización expresa, y se declara aquí para la revisión.

## Ronda r1: revisión cruzada de Codex

La revisión r1 de Codex (`gpt-6.2-sol`, esfuerzo alto, solo lectura) pidió cambios. El encargo está en `/Users/rafaallendes/sc-briefs/2026-12-21-ral209-review-r1-codex.md` y el resultado en `…-result.md`.

1. **Un arrastre en un extremo de la lista abría la etapa.**
   - Se agregó `ADragOnThePlateToPlay_NeverStartsTheStage` en SE y 16 Pro, con 0, 8 y 15 etapas ganadas. Es la spec §6, 7 bis.
   - RED: 6/6 fallan por aserción. Constan como filas `playmode-r1` de [`red.tsv`](red.tsv).
   - Causa, confirmada en el código fuente de Unity 6000.3.27f1 y con un registro temporal que se retiró después:
     - El botón captura el puntero al recibir `PointerDown`.
     - Desde ahí, los movimientos solo llegan a la placa.
     - El `ScrollView` toma la captura, y con ella cancela el clic, solo cuando el desplazamiento cambia. En un extremo no la toma.
   - Corrección en `FirstRunFlow`: la placa registra el arrastre a partir de 10 puntos (`CareerDragSlop`). Si lo hubo, el clic de esa placa no inicia la etapa.
   - Antes del arrastre, el test toca la placa con un toque quieto, como control.
   - GREEN: `ZCareerExpansionLayoutTests`, `ZCareerScoutTests` y `ZCareerLayoutTests` pasan 191/191. Constan como filas `playmode-r1` de [`green.tsv`](green.tsv).
2. **Proceso.** La desviación de usar Opus en lugar de Sonnet queda declarada en la spec. La corrección del literal se aclara arriba.
3. **Menor: cobertura en inglés.** `EveryPlate_ScrollsWhollyIntoTheList` ahora corre en los dos idiomas.
4. **Menor: el foco inicial.** Sigue igual. Se apaga al tocar la lista, con la rueda o al cerrar la pantalla. No hay otra vía de desplazamiento en la app.

En los tests sintéticos, el `ScrollView` no se desplaza cuando el arrastre empieza sobre una placa: el desplazamiento queda igual también en mitad de la lista. Por eso **el desplazamiento real con el dedo en el iPhone queda pendiente de verificar con Rafael**.

Las 4 puertas sobre el head final constan en la PR.

## Capturas

En [`capturas/`](capturas/), generadas con `scripts/capture.sh … ZDeviceCapture.CareerShots`. Cada una existe en 375×667 (SE, sin recortes) y en 402×874 (16 Pro, con la isla y el indicador de inicio dibujados), en español y en inglés:

- `01-list-start`: recorrido nuevo, foco en el capítulo I.
- `02-list-california`: 8/16, con el capítulo III abierto.
- `03-list-restart-question`: la pregunta de reinicio, con el consejo oculto.
- `04-list-final`: 15/16, con la final abierta y su consejo.
- `05-list-champion`: 16/16.
- `06-poster-11`: el subjefe Marcus Reed.
- `07-poster-12`: el jefe Nate Holloway.

Se revisaron a ojo. No hay solapes ni textos cortados, y el pie y la franja quedan fijos mientras la lista se desplaza. Cuando la lista llega al final del desplazamiento, la placa superior aparece cortada por la ventana de la lista.
