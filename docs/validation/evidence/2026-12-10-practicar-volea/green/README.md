# GREEN de «Practicar volea»

Head probado `ac78db4daec302899b6706b1cd2d308ecc2ad76c`. Mac del PO, Unity 6000.3.27f1, bajo el lock compartido. Horas de Chile del 10 dic.

| Comando | Horas | Resultado | Evidencia |
|---|---|---|---|
| `scripts/test.sh editmode MissedStrokeTallyTests` | 14:30:10–14:30:22 | 28/28 aprobadas, 0 fallidas, 0 omitidas | [Salida](editmode-output.txt), [XML](editmode.xml) |
| `scripts/test.sh playmode ZVolleyPracticeTests` | 14:30:22–14:30:39 | 7/7 aprobadas, 0 fallidas, 0 omitidas | [Salida](playmode-output.txt), [XML](playmode.xml) |

PlayMode comprobó la fila del SE simulado, la tanda de volea enlazada, el regreso al partido, la prioridad de recepción y el límite de una oferta por sesión. Los XML corresponden a estas corridas y los logs no contienen errores CS.
