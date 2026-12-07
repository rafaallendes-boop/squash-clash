# Puertas de #164 («Jugar sin escalas», SP-53), una vez cada una, sobre el head final

Head probado y fusionado: `ba9a1a48531d619f16b261427d4f0dce2088c2ce` (segundo padre del merge `bece243c6f231ec6bac5434f17d6f278237f5ea2`). Con el lock de Unity, 7 dic 13:28:14–13:46:54 Chile, sin reintentos.

| Puerta | Resultado | Hora (Chile) |
|---|---|---|
| `scripts/test.sh editmode` | 1261/1261, 0 fallas, 0 omitidas | 13:28:14–13:30:09 |
| `scripts/test.sh playmode` | 1380/1380, 0 fallas, 0 omitidas | 13:30:09–13:45:38 |
| `scripts/check-release.sh` | RELEASE-CHECK OK (dev y prod, build 1538) | 13:45:38–13:46:54 |
| `scripts/autoqa.sh mvp` | No corre: no toca gesto, timing ni contrato de contacto (AGENTS §3); lo confirmó la revisión de Codex | n/a |

XML de EditMode y PlayMode en este directorio (sin `.log`).
