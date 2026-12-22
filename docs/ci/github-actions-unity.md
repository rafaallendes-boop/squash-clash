# Pruebas de Unity en GitHub Actions

El workflow `.github/workflows/unity-tests.yml` corre las pruebas de **EditMode** en máquinas Linux de GitHub, con [GameCI](https://game.ci/docs/github/test-runner/). **PlayMode sigue en el Mac del PO, que es la puerta oficial** (AGENTS §3). Un verde aquí no reemplaza esa puerta ni la revisión.

## Qué corre

- **Cuándo:** en cada PR hacia `main` (salvo cambios solo de documentación) y a mano desde Actions › «Unity tests» › «Run workflow», con un filtro `-testFilter` opcional y sin espacios. Lanzarlo a mano solo funciona cuando el workflow ya está en `main`; mientras viva solo en la rama de una PR, GitHub no ofrece «Run workflow».
- **Qué:** el ensamblado `SquashClash.Core.Tests`, con `-nographics`, igual que `scripts/test.sh editmode`.
- **Caché:** la carpeta `Library` se guarda por versión de Unity, paquetes y ProjectSettings, y se renueva cuando cambian los `Assets`.
- **Resultados:** el job sube su XML y el log de Unity como artefacto `unity-editmode`, imprime las últimas 300 líneas del log y escribe un resumen en la página de la corrida. El job `Summary` falla si falta el artefacto, si el job de pruebas no terminó bien o si ninguna prueba pasó.
- **Versión fija de GameCI:** `game-ci/unity-test-runner@v4.3.3`, la última que corre Unity en Docker sin intermediarios. Desde v4.4.0 la acción pasa por la CLI de GameCI, y el 22 dic 2026 esa CLI (v0.1.84) terminó con código 1 antes de abrir Unity; el único aviso fue que no reconocía la opción `--no-coverageEnabled` que manda la propia acción. Antes de subir de versión, probar en una PR.
- **Imagen de Unity con iOS:** `unityci/editor:ubuntu-<versión>-ios-3`, con la versión leída de `ProjectSettings/ProjectVersion.txt`. El código de editor usa `UnityEditor.iOS.Xcode`, que la imagen base no trae; sin el módulo de iOS la compilación falla con CS0234.
- **Sin cobertura de código:** v4.3.3 siempre pasa `-enableCodeCoverage`, pero el proyecto no incluye el paquete `com.unity.testtools.codecoverage`, así que no se instrumenta nada.

## Por qué PlayMode no corre aquí

Se probó el 22 dic 2026 con tres grupos en paralelo: ninguno terminó en 120 min, cuando en el Mac cada grupo toma de 7 a 12 min. No se colgaba: el juego reportaba `fps=0.4` a `0.6`. Las máquinas gratis de GitHub no tienen GPU, así que Unity dibuja la escena URP por software a la resolución del iPhone (1206×2622), y cada prueba que espera cuadros tarda decenas de veces más. Las alternativas (correr PlayMode con `-nographics`, que es otro entorno, o una máquina de GitHub con GPU, que es de pago) quedaron descartadas por ahora.

## Cómo se decide el veredicto

`scripts/ci/summarize-unity-results.py` repite las comprobaciones de `scripts/test.sh`: que exista el XML, que el total sea mayor que cero, que no haya fallos y que el log no tenga errores de compilación. Además, una prueba `Inconclusive` o `NotEvaluated` nunca cuenta como aprobada, y una corrida sin ninguna prueba aprobada falla.

**Falla de entorno conocida de CI:** `PresetStoreTests.ReadOnlyDirectory_ReturnsErrorsAndKeepsSavedFiles`. La prueba pone la carpeta en `chmod 555` y espera que guardar falle, pero el contenedor de GameCI corre Unity como root y root escribe igual. Se corre, se lista aparte y no pone el job en rojo. No se tocó la prueba, que debe pasar en el Mac. (Decisión del 22 dic 2026, **DELEGADA a Claude**; la línea en AGENTS.md queda para revisión de Rafa.)

El script también conserva la lista de clases de PlayMode que AGENTS §3 da como fallas de entorno en Linux, por si PlayMode vuelve a CI. Aquí no se aplica la repetición única de `ZBoastPreviewTests`: esa regla es para la puerta del Mac.

## Lo que tiene que hacer Rafa (una sola vez)

Ya hecho el 22 dic 2026. Queda como referencia por si hay que renovar la licencia. Tú creas los secretos; nadie más debe ver ni escribir la licencia ni la clave.

1. **Sacar el archivo de licencia Personal (`.ulf`).** En Unity Hub del Mac, Preferencias › Licencias › «Agregar» › «Obtener una licencia personal gratuita». Pulsa «Agregar» aunque ya aparezca una licencia, porque el archivo puede no haberse creado todavía.
2. **Copiar su contenido** sin abrirlo:

   ```bash
   pbcopy < "/Library/Application Support/Unity/Unity_lic.ulf"
   ```

3. **Crear tres secretos** en GitHub › Settings › Secrets and variables › Actions: `UNITY_LICENSE` (el contenido del `.ulf`), `UNITY_EMAIL` y `UNITY_PASSWORD`.
4. **La cuenta de Unity necesita contraseña.** Si entras con Google, la activación falla con «HTTP error code 401» y Unity puede bloquear la cuenta tras varios intentos. Cada corrida activa la licencia una vez, con hasta 3 reintentos propios de GameCI.
5. **Sesión de Unity Hub en el Mac.** GameCI sugiere cerrar sesión en Unity Hub tras copiar el archivo. El Mac la necesita para las puertas, y la activación en CI funcionó sin cerrarla.

Fuente: [GameCI, Activation](https://game.ci/docs/github/activation/) y [Test runner](https://game.ci/docs/github/test-runner/), consultadas el 22 dic 2026.

## Cuánto tarda y cuánto cuesta

- **EditMode:** ~20 min de punta a punta (2.236 pruebas, incluye bajar la imagen e importar el proyecto), medido el 22 dic 2026. En el Mac son ~3 min de pruebas.
- **Repositorio público:** gratis. **Privado:** el plan Free trae 2.000 min al mes; una corrida usa ~20.

## Si algo falla

- **«Faltan secretos del repositorio»:** falta alguno de los tres; los PR desde forks tampoco reciben secretos.
- **«HTTP error code 401» en el log:** correo o contraseña de Unity incorrectos. No relanzar en bucle: revisar la cuenta primero.
- **Errores de `Library/PackageCache`:** borra ese caché en Actions › Caches y vuelve a correr.
- **Una prueba falla solo en CI:** se registra y se compara con el Mac. Sumarla a la lista de entorno requiere la evidencia del Mac y una decisión registrada.
