# SP-81 · Respuesta a la revisión de #251

Codex implementó y verificó esta respuesta. La comprobación propia carece de independencia. Claude revisó el head anterior `1ff3f8d1` de forma independiente. [Revisión de Claude](https://github.com/rafaallendes-boop/squash-clash/pull/251#issuecomment-7793978521)

## Cambios y decisiones

- Retirados los cambios de FIX1 que consumían el toque ordinario. La implementación de la placa vuelve a coincidir con `main` y se mantiene el receptor de toques guiados de P6 A.
- El product lead aprobó conservar la adaptación de la séptima prueba, `ZPlayerLocalizationTests.PlayerScreensUseTheSelectedLanguage`. El recorrido abre las tarjetas desde «¿Cómo se juega?» y luego entra al partido. Conserva las seis inspecciones y las aserciones en ambos idiomas.
- Las pruebas de carrera, fatiga y métricas verifican el destino esperado directamente, sin saltar las tarjetas si aparecen. CA-11 comprueba que la pista de saque H0 ocupa la primera pausa y que el aviso de estamina sigue oculto y sin acreditar exposición.
- **DELEGADA a SC-Lead.** SC-Lead autorizó la ronda 3 tras el fallo de R2, por delegación de Rafa. Rafa confirmó esa autorización el 17 dic. R2 sigue registrada como fallida por el `BuildInfo.json` ignorado, con la versión 0.1.0. R3 se ejecutó tras integrar #250 y pasó en `1ff3f8d1`. Antes de PlayMode, cotejar el campo `version` del archivo generado con `bundleVersion` de `ProjectSettings.asset`.

## Corrida filtrada de la placa «vs»

Tras la reversión, `ZVsPlateTests` dio 19/20 en el Mac el 17 dic a las 11:38 de Chile. C4 y C4b pasaron. En C2, el lanzamiento 51 de 321 difirió en 12,82 ms, un paso del reloj de la prueba. La ronda 1 anterior conserva las fallas de C4 y C4b.

C2 usa piloto automático. El reloj del host se ancla a la hora real en cada lanzamiento. Un cálculo aislado muestra que el redondeo de las diferencias entre marcas de tiempo puede situar la espera acumulada a ambos lados de la duración de la pausa y producir un paso extra. La causa concreta sigue abierta porque el XML solo guarda la diferencia en el tiempo total. [Diagnóstico y antecedentes](https://github.com/rafaallendes-boop/squash-clash/pull/251#issuecomment-7809620809)

Rafa autorizó completar los ajustes y ejecutar una vez las cuatro puertas, incluido C2 en PlayMode, conservando la falla anterior y dejando intactos C2 y la ruta ordinaria del toque. El comentario final de #251 recoge los resultados de esta ronda.
