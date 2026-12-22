@AGENTS.md

## Notas para Claude

- Habla con Rafael en español.
- Antes de trabajar sobre `main`: `git fetch` y ponerla al día. El clon local puede estar muy atrasado, y manda AGENTS en `origin/main`. Una revisión en solo lectura de un SHA fijo se hace sobre ese SHA.
- Agentes de Codex en Orca, con `orca worktree create --repo <id> --name <nombre> --agent codex --model gpt-6.2-sol --effort high --prompt …` y `orca agent launch --agent codex --worktree path:<ruta> --model gpt-6.2-sol --effort high --prompt …` para las rondas siguientes. Los encargos y resultados van en `/Users/rafaallendes/sc-briefs/`. Sigue la regla de cuota y lanzamiento de Codex de AGENTS §2.
- Para la revisión cruzada en solo lectura de lo que implementen Claude o sus subagentes (AGENTS §2), usa `codex exec -s read-only -m gpt-6.2-sol -c model_reasoning_effort=high "<encargo>" < /dev/null`. Pide un veredicto que empiece por APROBADO, APROBADO CON OBSERVACIONES o CAMBIOS SOLICITADOS.
- Para distribuir builds en TestFlight, sigue AGENTS §8.
