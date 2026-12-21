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
| PlayMode `ZCareerExpansionLayoutTests` | 19/19 |
| PlayMode focalizado: `ZCareer*`, `ZShowCourt`, `ZCourtTheme`, `ZSidePointLayoutTests`, `ZGuidedRallyFlowTests`, `ZReviewerWalkthroughTests`, `ZPlayerLocalizationTests`, `ZMatchSetupTests` y `ZChallengeReturnTests` | 375/376 |
| PlayMode `ZCareerRestartTests`, tras corregir el literal | 6/6 |

El único fallo de la corrida focalizada fue `ZCareerRestartTests.Yes_ClearsTheLadder…`. Esperaba «Etapa 1 de 11», un literal del recorrido de 11 etapas que faltaba actualizar. Se corrigió a «Etapa 1 de 16» y la clase pasó 6/6. Fue durante el desarrollo, no en una puerta final.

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
