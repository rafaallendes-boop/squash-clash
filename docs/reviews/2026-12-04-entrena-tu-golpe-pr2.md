# Entrena tu golpe, PR 2: menú y pantalla de tanda (4 dic 2026)

**Rama:** `feat/entrena-pr2`. **Adenda:** `docs/superpowers/specs/2026-12-02-entrena-tu-golpe-pr2.md`.

## Qué hace la PR 2
Agrega la entrada `menu-drill` («Entrena tu golpe») bajo «Jugar» en el menú, la pantalla de tanda con su barra de sesión y la tarjeta de fin, y mantiene el contraste de la selección durante la interacción. No toca timing, física, solver, `DefaultPreset.json`, SimulationKey ni RallyParams.

## Criterios de la adenda cubiertos
Los de §2 (menú: ubicación, ancho, alto 48, tamaño de fuente, sin solapar «Jugar» ni los enlaces, en los cuatro teléfonos y en perfiles prod y DEV) y §6 (pruebas de diseño del menú, guardas de producción, arranque y alcance), con 51 casos `ShotDrillMenu` y la guarda `Guard_ProdMenu` en verde.

## Cambio de `:41`
`Assets/SquashClash/Tests/PlayMode/ZShotDrillMenuLayoutTests.cs:41`: `Is.EqualTo(10)` pasa a `Is.EqualTo(10).Within(.5f)`, con comentario. Decisión del PO (4 dic 2026): «Tolerancia .Within(.5f)».
Causa: Unity 6000.3 ajusta el margen a píxeles físicos enteros y lo divide por la escala del panel (ScaleWithScreenSize 390×844, match 0,5); en prod mide 10,275 / 10,050 / 10,002 / 9,969 (SE/Mini/Pro/ProMax), es decir 18/29/31/33 px exactos. `Hud.uss:323` sigue pidiendo 10px; no se tocó la UI ni otra aserción.

## Puertas (head `34f8a14`, árbol `6ec46a7`)
- `playmode ShotDrillMenu`: 51/51. `playmode Guard_ProdMenu`: 1/1.
- EditMode 1170/1170. PlayMode 1060/1060 (0 fallas, XML nuevo, 0 errores CS).
- `check-release.sh`: OK (dev y prod, build 1329).
- AutoQA `mvp`: PASS, 102/102, nivel 1.
Una corrida oficial de cada una. Evidencia: `docs/validation/evidence/2026-12-02-entrena-tu-golpe-pr2/green/` (RED en `red/`).

## Autoría y revisión
Implementó Codex (8f7580b, d36256e) y Claude Sonnet (ajuste de :41); revisión de Claude no independiente; revisión cruzada pendiente.

## Pendientes
- La adenda sigue en «propuesta»: la aprobación de Q1–Q10 no tiene registro en el repo.
- Observación en el iPhone en ventana coordinada (el perfil de firma venció el 3 dic).
- No se fusiona: requiere «sí» explícito del PO.
