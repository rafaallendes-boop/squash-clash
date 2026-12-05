# RED de la guarda del saludo (RAL-191), PR #139

Corrida del 3 dic 2026, en el Mac del PO bajo el lock de Unity, antes de cambiar el runtime. Guarda autorizada por SC-Lead el 3 dic (12:08).
HEAD al correr: `c83c926cdc2b125e625ed521d3142406896e6d8b` (runtime sin cambios).
SHA del árbol exacto de fuentes (HEAD más el test nuevo y su `.meta`): `5e5495d71dc70f8579860741a94425b9c4f039a6`.

| Comando | Total | Pasaron | Fallaron | Omitidos | Errores CS |
|---|---:|---:|---:|---:|---:|
| `./scripts/test.sh playmode ZGreetingGuard` | 2 | 0 | 2 | 0 | 0 |

Se corrió una vez. Terminó con código 1 y generó XML nuevo.

## RED por aserción

Los dos casos parten con ambas figuras saludando y la raqueta arriba.

| Test | Qué se destruye | Falla |
|---|---|---|
| `DestroyedApp_SwitchesTheGreetingOff` | La app (`PlayModeTestWorld.ClearApp`); las figuras siguen en la escena | `Assert.DoesNotThrow`: `MissingReferenceException` en `AppBootstrap.get_Clock` ← `RacketGreetingPose.Advance` línea 78. Es la excepción que falló en el PlayMode completo |
| `DestroyedRally_SwitchesTheGreetingOff` | Solo `RallyDirector` | Aserción: la figura sigue saludando (`Greeting` = true) |

## Saneado

Los `.log` no se versionan (AGENTS §3). En el XML se sustituyeron las rutas privadas por `REPO/` y `HOME/`, y el nombre de compañía de la ruta de datos de Unity por `COMPANY`. Las rutas `/Users/bokken/…` de las trazas son del servidor de compilación de Unity, vienen en el binario del motor. No trae identificadores del teléfono.
