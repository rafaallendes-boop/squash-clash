# Guardia de globo del humano (14 dic 2026)

Autorización de Rafael, literal: «Sí, apruébala». Registro: [docs/reviews/2026-11-18-po-approvals.md](../../reviews/2026-11-18-po-approvals.md#14-dic-2026--guardia-de-globo-del-humano-encargo-x). Los detalles (umbral, criterio de «adentro», bisección y traza) son **DELEGADOS a Claude**. Implementó un subagente de Claude Sonnet; la revisión de Opus no es independiente.

## Problema (diagnóstico del encargo X)

- Lejos del frontis la velocidad del golpe es 6 + 22·P m/s y nada la limita para un apuntado alto. El 82 % de los golpes de Rafael sale con P = 1.
- Con un apuntado ≥ 3 m, la proporción que sale fuera o pega en la pared del fondo antes de botar es 0 % con P 0,5, 19 % con 0,6, 58 % con 0,7, 91 % con 0,8 y 100 % con 0,9 y 1,0. Con P = 1 desde el fondo, el 40 % sale por la pared de atrás y el 60 % pega en el fondo sin bote.
- La ventana útil de un globo profundo mide unos 6,6 mm de tirón (de 18 a 25 mm) a 4 m de altura. El Definidor (+0,09 de velocidad) agrava el problema: con P = 1 sube del 80 % al 92 %.
- El rival no tiene el problema: su globo pide como máximo 22° de elevación.

## Diseño

Clase estática `LobGuard` (`Core/Shot/LobGuard.cs`), con el mismo patrón que `FrontDeepDrive`. Solo la llama el `ShotController` del humano, justo después de la guardia de «Drive adelante».

- **Cuándo actúa.** Las tres condiciones: la altura pedida en el frontis es ≥ 3,0 m (constante `MinAimHeight`, el mismo umbral que `RallyParams.ServeKindLobMinAimY`); el golpe no es un dos paredes con lado declarado; y «Drive adelante» no actuó en ese golpe.
- **Qué comprueba.** Simula la solución causal ya resuelta, con el bono del jugador incluido, con las mismas reglas de punto. Si la pelota sale fuera o pega en la pared de fondo antes del primer bote, actúa. Si ya es legal, devuelve el golpe idéntico bit a bit (`already-legal`).
- **Qué hace.** Mantiene el punto del frontis y bisecta la velocidad entre `VMin` y la original en 14 pasos, buscando la mayor con la que la pelota es legal hasta el segundo bote y bota antes de la pared de fondo. Re-resuelve con `ShotSolver` a velocidad fija (sin modificarlo) y descarta un candidato que baje el punto. Tope de evaluaciones: 1 + 14 = 15 (`MaxEvaluations`). Si ninguna velocidad sirve, deja el golpe original (`no-legal-speed`).
- **Interruptor.** `ShotController.LobGuardOn = true`, de desarrollo, no se recuerda y no es clave del preset.
- **Métricas.** Una línea `lob-guard` por golpe evaluado dentro de la zona: `on`, `acted`, `reason`, velocidad original y elegida, `y` y evaluaciones.
- **Retícula.** Con `ReasonActed` se muestra como factible, igual que las otras guardias.

## Lo que no cambia

- El rival, `RallySim` y la predicción de la IA nunca llaman a la guardia.
- Un globo que ya cae adentro queda idéntico bit a bit; los golpes con altura < 3 m, también.
- El dos paredes con lado declarado no pasa por la guardia.
- Sin cambios en `ShotSolver`, la física P2, M2-4, `DefaultPreset.json`, SimulationKey, `RallyParams`, el timing ni `pullFullMm`; los hashes de AGENTS §5 no cambian.
