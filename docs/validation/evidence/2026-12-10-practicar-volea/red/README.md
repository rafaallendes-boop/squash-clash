# RED de «Practicar volea»

## Intento 1, inválido por CS0117

- Head probado `e6ba47322adf4761adaa1c20a48cf10c98c3fa9d`. Inicio 2026-12-10 14:16:42 -03, término 2026-12-10 14:17:00 -03.
- Comando `scripts/test.sh editmode MissedStrokeTallyTests`. Unity detuvo la compilación de las pruebas de PlayMode; el script terminó con código 1, 0 pruebas ejecutadas y sin XML.
- Diagnóstico de Unity, extraído de `Logs/editmode.log`.

```text
Assets/SquashClash/Tests/PlayMode/ZVolleyPracticeTests.cs(319,41): error CS0117: 'Is' does not contain a definition for 'AnyOf'
```

La versión de NUnit del proyecto carece de `Is.AnyOf`. Este intento no acredita el RED por aserción. Se detuvo el encargo según AGENTS §2 y §3, sin corrección ni reintento. PlayMode filtrado, implementación, GREEN y puertas finales quedaron pendientes.
