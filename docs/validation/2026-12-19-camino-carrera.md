# Camino a Los Ángeles · evidencia de EditMode

19 dic 2026, Mac del PO, hora de Chile. Se tomó el directorio de exclusión compartido antes de cada ejecución de Unity y se liberó al terminar. Sin repeticiones. Los XML y logs permanecen en `Logs/evidence/camino-carrera/{red,green}/` del worktree, fuera de Git. Los resúmenes siguientes permiten cotejarlos.

| Fase | Código | Inicio del XML | Casos | Pasan | Fallan | Omitidos o inconclusos |
|---|---|---|---:|---:|---:|---:|
| RED | `5933ac1b` (tests y esbozos) | 09:14:18 | 10 | 0 | 10 | 0 |
| GREEN | `05be41e1` | 09:19:21 | 190 | 190 | 0 | 0 |

El script verificó que cada XML era posterior al inicio de su ejecución. Se comprobó además la ausencia de errores CS en ambos logs y el resultado de cada caso. El RED se copió y cotejó antes de implementar.

## RED

`scripts/test.sh editmode CareerCampaignTests`

- Tres jefes con error de puntería normal de 0,42, 0,24 y 0,10 frente a los valores pedidos por la prueba de 0,357, 0,192 y 0,075.
- Capítulo 0 en lugar de 1. La primera victoria seguía como `1:1` en lugar de `2:10000000`.
- Dos finales cerradas al primer parcial y una bola de partido prematura.
- Faltaba el retrato en los dos idiomas.

SHA-256 del XML RED `46afb2e9d8376f707f0234c27608ef327f56412fff2116c1caef9a1a4069f260`.

## GREEN

```sh
scripts/test.sh editmode 'CareerCampaignTests;CareerLadderTests;CareerScoutTests;CourtThemeTests;MatchScoreTests;MatchScoreTiedTests;RefereeCallTests;ChallengeCodeTests;LocTests;CoreEnglishTests;RivalAiTests.RallyParams_ProjectionWithoutStyleFields_IsTheCurrentHash;EffectiveConfigTests'
```

El XML registra 10 casos de carrera nueva, 47 de escalera, 27 de consejos, 9 de canchas, 28 de marcador, 6 de árbitro, 27 de retos, 28 de idiomas, 1 de proyecciones de RivalAi y 7 de configuración efectiva. Defaults `207da8f2c636`, SimulationKey `166a96e319c7`, RallyParams `188e3c238238` y `39bfc6642a1d` sin Saque nuevo.

SHA-256 del XML GREEN `dc5b6ee09ec2afb497fae1eb3b3c7060005bba1f2ed8a3b0ea6b83cfb02b4295`.

La prueba de presentación construye los elementos, comprueba textos y presencia de retrato y copa, y llama al temporizador, al salto y a la cancelación. No renderiza la pantalla ni inyecta un toque físico. Falta verificar el recorrido en escena y el guardado real de PlayerPrefs. No se ejecutó la regresión completa.
