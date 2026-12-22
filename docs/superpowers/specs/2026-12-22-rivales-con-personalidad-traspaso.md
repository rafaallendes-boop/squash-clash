# Traspaso: Rivales con personalidad, de la sesión en la nube a Claude Code en el Mac

> **Historia.** La spec vigente es [jefes con personalidad](2026-12-22-jefes-personalidad.md). Los valores de Nate en §3 y los pendientes de §6 cambiaron en la revisión del 22 dic.

22 dic 2026, 07:55 Chile. Rama `claude/project-thread-u1ve65`, base `main` `bea9ff95`. Lo escribió Claude (Opus 5.5) en una sesión en la nube sin Unity. Rafael decidió a las 07:51 que el diseño mejorado y la implementación siguen en Claude Code en su Mac (Opus 5.6), donde hay Unity; esta sesión queda como revisora.

## 1. Recomendación (DELEGADA a Claude)

Rivales con personalidad + jefes especiales, frente a dos alternativas:

- **Academia del timing** (drills por golpe, responde a Francisco): útil, pero el asistido por defecto (#267) ya cubre parte y diferencia poco.
- **Retos de situación** (empezar desde un marcador): barato con `MatchScore` y `ChallengeCode`, pero se juega una vez. Queda como capa sobre los jefes.

Por qué: hoy los jefes del Camino solo fallan un poco menos (`CareerStage.Difficulty`, `BossFactors`). Ya tienen nombre, frase (`career.quote.N`), consejo aprobado (`career.scout.N`), retrato y presentación (`CareerPresentation`), pero en la cancha juegan igual que su estilo. Darles conducta propia reutiliza todo eso y no toca zonas protegidas.

## 2. Plan por incrementos

| # | Qué | Estado |
|---|---|---|
| 1 | Personalidad de los 4 jefes de capítulo (4, 8, 12, 16): conducta, modos y experimento de calibración | **Escrito en la rama, sin compilar ni correr.** Spec: [2026-12-22-rivales-con-personalidad.md](2026-12-22-rivales-con-personalidad.md) |
| 2 | Que se note: aviso cuando el jefe cambia de modo («Santi se adueña de la T»), aviso cuando le pegas donde le duele, y «cómo le ganaste» en la tarjeta final | Por hacer. Usar `RallyDirector.PersonaId` / `PersonaMode` |
| 3 | Subjefes (3, 7, 11, 15) con su personalidad, alineada con su frase y consejo, y calibración de la curva del Camino | Por hacer |
| 4 | Propuesta para 1.2: rivales con nombre en «Jugar» y en el desafío diario, revancha «leyenda», retos de situación con jefes | Solo propuesta |

## 3. Debilidad táctica de cada jefe

Diseñadas para que el consejo **ya aprobado** de la etapa sea la forma de ganarle (sin cambiar textos).

| Etapa | Jefe | Conducta | Modo | Debilidad (= consejo aprobado) |
|---|---|---|---|---|
| 4 | Santi Tongoy (persona real, con permiso) | Espera sobre la T (`WaitBehindT` 0) y busca la volea (`VolleyBias` .4, `VolleySteal` 1, `VolleyMinKS` .05) | **En racha** con 2 puntos seguidos: `VolleyBias` .9, `AttackAhead` 1,5 | Globos altos y largos lo sacan de la T. «Mantenlo detrás de la T». Solo táctica, nada sobre su carácter. |
| 8 | Cote Errázuriz (inventado) | Delante de la T ataca: `AttackAhead` 2,2, `DropZoneAhead` .5, `DropWeight` 1,4. Desde el fondo, igual que el Completo | **Al todo o nada** 2 o más abajo: `RiskAversion` .5, `AttackBase` .6 | «Tenlo al fondo». |
| 12 | Nate Holloway (inventado) | Base casi Completo | **Leyéndote** con lectura de profundidad ≥ 0,75: `BoastWeight` 1,4, `DropWeight` 1,6, `AttackBase` .3 | «Varía alto, bajo y largo»: si siempre juegas al fondo, te responde corto. |
| 16 | Lucho Paredes (inventado) | `AwayWeight` 1,2, `AttackAhead` 1,8 | Game 1 **Paciente**, game 2 **Al ataque**, game 3 **Decisivo** (= su base); en su bola de game, **Seguro** (`RiskAversion` +.5) | «Más adelantado, más ataca: juega alto y largo». |

Todos parten del estilo Completo de su etapa. Los valores son míos y son un punto de partida; el experimento (criterio 12) dice si mueven la dificultad.

## 4. Archivos y sistemas

En la rama (3 commits sobre `bea9ff95`):

- `5f7716f` spec. `88710e0` RED: tests + esqueleto sin conducta (para que el RED falle por aserción). `e81d4c4` implementación.
- `Core/Rally/RivalPersona.cs`: `RivalPersonaId`, `RivalPersonaMode`, `PersonaSituation`, `RivalPersona` (`For`, `Get`, `Mode`, `Apply`) y `PersonaRuns`.
- `Core/Rally/RivalAi.cs`: constructor nuevo que recibe un `RivalStyle`; el de hoy delega en él.
- `Runtime/Rally/RallyDirector.cs`: en `BeginPoint`, si la etapa es jefe de capítulo, arma el estilo con la personalidad, el marcador antes del punto, las rachas y la lectura arrastrada. Expone `PersonaId`, `PersonaMode`, `RivalPlayStyle`. Rachas en `EndPoint`, reinicio en `ResetScore`.
- Tests: `Tests/EditMode/Rally/RivalPersonaTests.cs` (criterios 1–9 y 11), `Tests/PlayMode/ZRivalPersonaTests.cs` (criterio 10).
- Experimento: `Tests/Experiments/EditMode/RivalPersonaExperiment.cs` y `scripts/run-rival-persona-experiment.sh` (criterios 12–13, no es regresión).

Para el incremento 2: `RallyHud` (avisos), `CareerPresentation` (ya muestra la frase), tarjeta de resultado. **Ojo:** la rama del Mac `feat-intro-vs-psa` toca la placa «vs» y la presentación; coordinar para no chocar.

## 5. Zonas protegidas que se evitan

- `RallyParams`: ningún campo nuevo; hash `188e3c238238` igual (criterio 1). Por eso los valores viven en `RivalPersona` y no en el catálogo. Mover un valor a `RallyParams` cambia el hash y necesita el sí de Rafael.
- Sin cambios en física P2, solver, `DefaultPreset.json`, SimulationKey, cansancio, timing, contrato de contacto ni ruido del rival (AGENTS §4). La personalidad solo cambia cómo elige, como un estilo (spec 2026-11-19, §11.2).
- Rivales de «Jugar», Reto, diario, prácticas, etapas normales y subjefes deciden igual que hoy.
- No toca la build 1.0 (2131) ni App Store Connect. Nada a `main` sin el sí de Rafael.

## 6. Revisión hecha (no independiente)

Un subagente Claude (Opus 5.5) revisó el diff en solo lectura: **APROBADO CON OBSERVACIONES**. No halló errores de compilación al cotejar cada símbolo, y estima que los criterios 5–8 pasan (Santi volea ~0,15 → ~0,59; Nate ~0,43 → ~0,75). Pendientes para el Mac:

1. Criterio 6 (Cote, adelante): margen estimado ~6 pp sobre el umbral. Si falla, registrar y parar (AGENTS §2), sin ajustar.
2. Criterios 3 y 6 (fondo) son guardas: dan Δ=0 por construcción. Dejarlo comentado.
3. Nate base pone `BoastWeight` .2, pero la spec dice que en base es un Completo normal (0). Decidir y alinear código o spec.
4. Experimento: renombrar `adviceGain`/`newcomerGain` a `adviceEdgeOn`/`adviceEdgeOff`; los modos cuentan también puntos repetidos.
5. Spec §8: el RED debe fallar por aserción (hay esqueleto), no por compilación.
6. El modo «Decisivo» de Lucho no tiene valores propios: dejarlo explícito.

## 7. Riesgos

- **Dificultad de los jefes.** Cambiar cómo eligen cambia lo fuertes que son. Banda que fijé antes de medir: ±8 pp en los puntos del novato respecto al jefe sin personalidad. Fuera de la banda se registra y va a calibración (incremento 3), no se ajusta para pasar.
- **Nunca compilado.** Puede haber errores que la revisión no vio.
- **Santi es persona real.** Mantener su personalidad solo táctica; cualquier rasgo de carácter necesita el visto bueno de Rafael.

## 8. Cómo verificar en el Mac

Con el lock de Unity (AGENTS §3):

1. RED: `git checkout 88710e0` y `scripts/test.sh editmode RivalPersona` y `scripts/test.sh playmode ZRivalPersona`. Deben fallar por aserción (C3 y el test de etapa normal pasan: son guardas).
2. GREEN: `git checkout claude/project-thread-u1ve65` (o el head que suba el Mac), `scripts/test.sh editmode` y `scripts/test.sh playmode` completos.
3. Experimento: `scripts/run-rival-persona-experiment.sh i1` y leer `Logs/experiments/rival-personas/i1/verdict.tsv`.
4. AutoQA no es obligatorio (no toca timing, gesto ni contrato).
5. En el iPhone: Camino, etapa 4. Santi debe quedarse sobre la T y volear lo de media altura; los globos altos y largos lo sacan de la T. Si gana 2 puntos seguidos, volea y ataca aún más.
