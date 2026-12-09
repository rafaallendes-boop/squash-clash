# SP-57 «Recepción del saque» (PR #170) — puertas completas sobre el head `1e214b1`

- Head probado: `1e214b1b8fa6827cb386339d0846bb5d6ebaa0ef` (confirmado antes y después; árbol limpio antes y después).
- Revisión de código de Codex r3 (`gpt-6.2-sol`, high, solo lectura): APROBADO, salvo el hallazgo 1 (`Hud.uss`, margen de la fila de «Tus récords» 8→4 px), pendiente de decisión de Rafael.
- Lock `/Users/rafaallendes/sc-unity.lock`: tomado 20:53:27, liberado 21:16:16 (hora de Chile).
- `scripts/device.env`: copiado sin cambios, verificado solo con shasum (`4e994051…962683`); copia borrada al terminar; nunca versionado.
- Una sola corrida por puerta; sin reintentos.

| Puerta | Inicio–fin (Chile) | Resultado |
|---|---|---|
| `./scripts/test.sh editmode` | 20:53:27–20:55:20 | exit 0 · 1289/1289 · failed 0 · skipped 0 |
| `./scripts/test.sh playmode` | 20:55:20–21:13:56 | exit 0 · 1451/1451 · failed 0 · skipped 0 |
| `./scripts/check-release.sh` | 21:13:56–21:15:36 | exit 0 · RELEASE-CHECK: OK (dev y prod build=1603, icon 1024, launch 1290x2796, flags OK) |
| `./scripts/autoqa.sh mvp` | 21:15:36–21:15:58 | exit 0 · PASS · 102/102 · ESCALATION_LEVEL=1 · run `20261209T001537Z-1e214b1-v-5971` |
| `./scripts/autoqa.sh mvp --suite volley` | 21:15:58–21:16:16 | exit 0 · PASS · 102/102 · ESCALATION_LEVEL=1 · run `20261209T001558Z-1e214b1-volley-6280` |

Evidencia: README + XML + salidas sin `.log`. Pendiente: decisión de Rafael sobre `Hud.uss`, sí para fusionar, observación en iPhone.
