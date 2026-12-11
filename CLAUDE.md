@AGENTS.md

## Notas para Claude

- Habla con Rafael en español. Código, identificadores y commits en inglés (AGENTS §3).
- Antes de trabajar sobre `main`: `git fetch` y ponerla al día. El clon local puede estar muy atrasado, y manda AGENTS en `origin/main`. Una revisión en solo lectura de un SHA fijo se hace sobre ese SHA.
- Arquitectura y revisión con Opus. Cuando Claude implementa código, usa Sonnet (AGENTS §2).
- Agentes de Codex en Orca, con `orca worktree create --repo <id> --agent codex --prompt …` y `orca agent launch` para las rondas siguientes. Los encargos y resultados van en `/Users/rafaallendes/sc-briefs/`.
- Revisión cruzada en solo lectura: `codex exec -s read-only "<encargo>" < /dev/null`. Pide un veredicto que empiece por APROBADO, APROBADO CON OBSERVACIONES o CAMBIOS SOLICITADOS.
- Antes de abrir Unity, toma el lock de AGENTS §3: lo comparten los agentes de Orca en `~/orca/workspaces/squash-clash/*`.
- La autoría y la revisión se declaran siempre. Si Claude implementó, su revisión no es independiente. Un sí de Rafael se cita literal. Lo que Claude decide por delegación se registra como DELEGADA a Claude.
- Instalaciones en el iPhone: solo dentro de una ventana coordinada con Rafael, con los pasos de AGENTS §8.
