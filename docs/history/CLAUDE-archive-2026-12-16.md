# Archivo de CLAUDE.md

Original completo de `CLAUDE.md` en el commit `7c5ee36e`, antes de la condensación del 16 dic 2026. No se edita.

@AGENTS.md

## Notas para Claude

- Habla con Rafael en español. Código, identificadores y commits en inglés (AGENTS §3).
- Antes de trabajar sobre `main`: `git fetch` y ponerla al día. El clon local puede estar muy atrasado, y manda AGENTS en `origin/main`. Una revisión en solo lectura de un SHA fijo se hace sobre ese SHA.
- Arquitectura y revisión con Opus. Cuando Claude implementa código, usa Sonnet (AGENTS §2).
- Agentes de Codex en Orca, con `orca worktree create --repo <id> --agent codex --model gpt-6.2-sol --effort high --prompt …` y `orca agent launch --model gpt-6.2-sol --effort high` para las rondas siguientes. Los encargos y resultados van en `/Users/rafaallendes/sc-briefs/`. Usa `gpt-6.2-sol` con esfuerzo `high` para todo el trabajo necesario, incluidas la implementación, las specs y las revisiones. Nunca uses Astra. Antes de cada lanzamiento, consulta `rate_limits` / `used_percent` de las ventanas de 5 h y semanal en el archivo más reciente de `~/.codex/sessions`. Detén el uso al 60 % en cualquiera de las dos ventanas. Para lanzar Codex se requiere una medición fresca de la ventana de 5 h vigente (AGENTS §6).
- Para una revisión cruzada en solo lectura, usa `codex exec -s read-only -m gpt-6.2-sol -c model_reasoning_effort=high "<encargo>" < /dev/null`. Pide un veredicto que empiece por APROBADO, APROBADO CON OBSERVACIONES o CAMBIOS SOLICITADOS. Cuando el mismo modelo implementa y revisa, declara la revisión como no independiente (AGENTS §6).
- Antes de abrir Unity, toma el lock de AGENTS §3: lo comparten los agentes de Orca en `~/orca/workspaces/squash-clash/*`.
- La autoría y la revisión se declaran siempre. Si Claude implementó, su revisión no es independiente. Un sí de Rafael se cita literal. Lo que Claude decide por delegación se registra como DELEGADA a Claude.
- Instalaciones en el iPhone: solo dentro de una ventana coordinada con Rafael, con los pasos de AGENTS §8.
