# Entrena tu golpe, PR 2: menú y pantalla de tanda (4 dic 2026)

**Rama:** `feat/entrena-pr2`. **Adenda:** `docs/superpowers/specs/2026-12-02-entrena-tu-golpe-pr2.md`.

## Qué hace la PR 2
Agrega la entrada `menu-drill` («Entrena tu golpe») bajo «Jugar» en el menú, la pantalla de tanda con su barra de sesión y la tarjeta de fin, y mantiene el contraste de la selección durante la interacción. No toca timing, física, solver, `DefaultPreset.json`, SimulationKey ni RallyParams.

## Criterios de la adenda cubiertos
Los criterios (a)–(m) de §4 de la adenda (menú: ubicación, ancho, alto 48, tamaño de fuente, sin solapar «Jugar» ni los enlaces, en los cuatro teléfonos y en perfiles prod y DEV; pantalla de tanda; guardas de producción; alcance), con 51 casos `ShotDrillMenu` y la guarda `Guard_ProdMenu` en verde. Las puertas son las de §6.

## Cambio de `Guard_ProdMenu` (Q1 (i))
Única excepción a «tests existentes sin editar» de (m), según Q1 (i) de la adenda: en `ZShotDrillModeTests.cs:307` la aserción pasa de exigir cero entradas «Entrena tu golpe» a exigir **una**, y el test se renombra de `Guard_ProdMenuKeepsPracticeHiddenAndHasNoDrillEntry` a `Guard_ProdMenuKeepsPracticeHiddenAndHasOneDrillEntry`. La aserción de «Práctica (dev)» oculta (`:306`) queda igual. La vuelta DEV de `Menu_EntryFitsUnderJugar` corrió por primera vez en esta PR (antes prod fallaba antes de llegar) y pasó; no es un efecto de `Guard_ProdMenu`.

## Hashes de §5
No cambian. Los XML filtrados muestran `config=207da8f2c636` (defaults T3) en los 52 casos.

## Cambio de `:41`
`Assets/SquashClash/Tests/PlayMode/ZShotDrillMenuLayoutTests.cs:41`: `Is.EqualTo(10)` pasa a `Is.EqualTo(10).Within(.5f)`, con comentario. Decisión del PO (4 dic 2026): «Tolerancia .Within(.5f)».
Causa: Unity 6000.3 ajusta el margen a píxeles físicos enteros y lo divide por la escala del panel (ScaleWithScreenSize 390×844, match 0,5); en prod mide 10,275 / 10,050 / 10,002 / 9,969 (SE/Mini/Pro/ProMax), es decir 18/29/31/33 px exactos. `Hud.uss:323` sigue pidiendo 10px; no se tocó la UI ni otra aserción.

## Puertas (head `719f88b`, árbol `Assets` `8ea3f9a`)
Tras traer `origin/main` (`ce0c6c3`) con un merge, sobre árbol limpio (`git status --porcelain` vacío antes de cada corrida) y una corrida oficial de cada una:
- `playmode ShotDrillMenu`: 51/51. `playmode Guard_ProdMenu`: 1/1.
- EditMode 1170/1170. PlayMode 1146/1146 (0 fallas, XML nuevo, 0 errores CS).
- `check-release.sh`: OK (dev y prod, build 1348, etiqueta `0.1.0+719f88b` sin `*`).
- AutoQA `mvp`: PASS, 102/102, nivel 1.
El commit posterior solo agrega documentación (`git diff 719f88b HEAD -- . ':!docs'` vacío): el código del head final es idéntico al de las corridas. Evidencia liviana y saneada (68 KB): `docs/validation/evidence/2026-12-02-entrena-tu-golpe-pr2/green/` (RED en `red/`). Las puertas anteriores (head `34f8a14`) quedan reemplazadas.

## Autoría y revisión
Implementó Codex (8f7580b, d36256e) y Claude Sonnet (ajuste de :41 y esta vuelta de saneado).

## Revisión
Revisor: Claude Opus, distinto de los implementadores, por decisión del PO del 4 dic («la revision hazla con un sub agente»). **No es independiente** (§2). Veredicto: **Aprobar con observaciones**.
- Arreglado en esta vuelta: se trajo `origin/main`, la evidencia GREEN se rehízo más liviana y sin rutas rotas, y este informe corrige los criterios citados, declara el cambio Q1 (i) y que los hashes de §5 no cambian.
- Queda: la aprobación del PO de Q1–Q10 no tiene registro (la adenda sigue en «propuesta»).
- Menores no arreglados en esta PR: `StartDrill` (`FirstRunFlow.cs:634-642`) no maneja que `LaunchCurrent` lance (misma forma que `StartMatch`); el lanzamiento DEV desde el panel durante el cierre de tanda; falta un test directo de la rama «sin foco» del criterio (f).
- Para la PR 3: `SafeAreaLayout` está lleno (8/8 capas); reutilizar `drill-end-layer`.

## Pendientes
- La adenda sigue en «propuesta»: la aprobación de Q1–Q10 no tiene registro en el repo.
- Observación en el iPhone en ventana coordinada (el perfil de firma venció el 3 dic).
- No se fusiona: requiere «sí» explícito del PO.
