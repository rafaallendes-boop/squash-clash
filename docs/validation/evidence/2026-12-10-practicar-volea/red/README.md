# RED de «Practicar volea»

## Intento 1, inválido por CS0117

- Head probado `e6ba47322adf4761adaa1c20a48cf10c98c3fa9d`. Inicio 2026-12-10 14:16:42 -03, término 2026-12-10 14:17:00 -03.
- Comando `scripts/test.sh editmode MissedStrokeTallyTests`. Unity detuvo la compilación de las pruebas de PlayMode; el script terminó con código 1, 0 pruebas ejecutadas y sin XML.
- Diagnóstico de Unity, extraído de `Logs/editmode.log`.

```text
Assets/SquashClash/Tests/PlayMode/ZVolleyPracticeTests.cs(319,41): error CS0117: 'Is' does not contain a definition for 'AnyOf'
```

La versión de NUnit del proyecto carece de `Is.AnyOf`. Este intento no acredita el RED por aserción. Se detuvo el encargo según AGENTS §2 y §3, sin corrección ni reintento. PlayMode filtrado, implementación, GREEN y puertas finales quedaron pendientes.

## Intento 2, con dos fallos inesperados en PlayMode

- Head probado `ffa224f59488cad291aaa4b609bdb0f512b2cf10`. La ronda 2 autorizó reemplazar `Is.AnyOf` por `Is.EqualTo(...).Or.EqualTo(...)`, con la misma condición. Se cotejaron las demás API de NUnit con usos ya presentes en las pruebas del proyecto.
- EditMode, 14:20:43–14:21:09 (Chile). `scripts/test.sh editmode MissedStrokeTallyTests`: 28 ejecutadas, 28 fallidas por la aserción de que existe el conteo puro, 0 omitidas. [Salida](attempt-2-editmode-output.txt) y [XML](attempt-2-editmode.xml).
- PlayMode, 14:21:09–14:21:29 (Chile). `scripts/test.sh playmode ZVolleyPracticeTests`: 7 ejecutadas, 1 aprobada, 6 fallidas, 0 omitidas. Pasó el control de dos recepciones perdidas, incluida `NotEvaluable`. Cuatro pruebas fallaron al exigir que se mostrara la oferta de volea. [Salida](attempt-2-playmode-output.txt) y [XML](attempt-2-playmode.xml).
- `DemoOrAnyPointWithoutV2_ExcludesTheMatch` falló en `ZVolleyPracticeTests.cs:210`. El arnés agotó los 180 segundos simulados sin observar `PointOver` con la Demo encendida y antes de comprobar la oferta. La causa sigue sin determinarse.
- `RematchStartsAtZero_AndOrdinaryCardsKeepTheirActions` falló en `ZVolleyPracticeTests.cs:257`. La aserción del árbol exige dos hijos. `RallyHud.cs:169` ya agrega `match-result-leave` como tercero en la base y `RallyHud.cs:622` solo lo oculta cuando DEV está apagado.
- Los dos XML se generaron durante sus respectivas corridas y ninguna registró errores de compilación. Por los dos fallos inesperados, se detuvo el encargo según la ronda 2 y AGENTS §2. Quedan pendientes la implementación, GREEN, las puertas y la PR en borrador. Se liberó el lock de Unity y se retiró la copia de `scripts/device.env`.

## Intento 3, RED válido de PlayMode

- Head `2f8001aaf506c8def143a42ccd487eb43a61222a`, 14:26:41–14:27:00 (Chile). `scripts/test.sh playmode ZVolleyPracticeTests`: 7 ejecutadas, 2 aprobadas, 5 fallidas por aserción, 0 omitidas. El XML es de esta corrida y el log no contiene errores CS. [Salida](attempt-3-playmode-output.txt) y [XML](attempt-3-playmode.xml).
- El RED válido de EditMode sigue siendo el intento 2, con 28 de 28 fallas por aserción.
- La revisión del caso Demo en solo lectura confirmó que `NextPoint` inicia el punto con saque automático (`RallyDirector.BeginPoint`), que el HUD registra la Demo al refrescar (`RallyHud.TrackMatch`) y que el límite de 180 segundos pertenece al test. `ZPointStreakFlowTests` usa `ToggleDemo` en medio de un partido y concede hasta 1.500 segundos al flujo con piloto. El intento 2 no registró la fase final ni el estado del controlador, así que no permite identificar qué prolongó el punto. La prueba corregida usa `ToggleDemo`, verifica que la simulación avanza dentro del punto con la Demo encendida y la apaga antes de continuar. En el intento 3 llegó al final de todas las exclusiones.

| Prueba | Resultado esperado del RED |
|---|---|
| `AbandoningAMatch_DoesNotShowOrConsumeItsOffer` | Falla al buscar la oferta en el partido elegible posterior al abandono. |
| `DemoOrAnyPointWithoutV2_ExcludesTheMatch` | Falla al buscar la oferta en el partido elegible posterior a los cuatro controles de exclusión. |
| `QualifyingMatch_OffersVolleyOnOneSeRow_AndStartsTheLinkedDrill` | Falla por ausencia de `match-result-practice-volley`. La tolerancia vertical prevista por el test es un píxel físico convertido a unidades de panel. |
| `ReceptionStillOffersAfterExactlyTwoUnreturnedServes_IncludingNotEvaluable` | Pasa. Comprueba que sigue funcionando la oferta de recepción de #178. |
| `ReceptionWinsWhenBothQualify_AndTheSameSessionCanStillOfferVolley` | Falla al buscar la oferta de volea en la revancha, tras comprobar que la primera tarjeta ofrece recepción. |
| `RematchStartsAtZero_AndOrdinaryCardsKeepTheirActions` | Pasa. Comprueba el árbol base exacto, «Práctica» oculta sin DEV y los botones de las tandas abiertas desde el menú. |
| `SessionControl_SameLossWritesIdenticalPrefs_AndNewFlowCanOfferAgain` | Falla al buscar la primera oferta. Las comparaciones posteriores quedan para el GREEN. |
