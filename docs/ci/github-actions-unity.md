# Pruebas de Unity en GitHub Actions

El workflow `.github/workflows/unity-tests.yml` corre las pruebas de EditMode y PlayMode en máquinas Linux de GitHub, con [GameCI](https://game.ci/docs/github/test-runner/). Es un carril extra, en paralelo con el Mac. **La puerta oficial de PlayMode sigue siendo el Mac del PO** (AGENTS §3); un verde aquí no reemplaza esa puerta ni la revisión.

## Qué corre

- **Cuándo:** en cada PR hacia `main` (salvo cambios solo de documentación) y a mano desde la pestaña Actions › «Unity tests» › «Run workflow».
- **Jobs en paralelo:**
  - `editmode`: ensamblado `SquashClash.Core.Tests`, con `-nographics`, igual que `scripts/test.sh editmode`.
  - `playmode-1`, `playmode-2` y `playmode-3`: ensamblado `SquashClash.Runtime.Tests`, partido por nombre de clase en tramos contiguos y exhaustivos (clases sin «Z» más `ZA–ZD`; `ZE–ZQ`; `ZR–ZZ`). Cada tramo conserva el orden alfabético que tienen esas clases en la corrida completa del Mac.
  - `Summary`: junta los tres grupos, suma el total y avisa si una prueba quedó en dos grupos. El total debe coincidir con el del Mac.
- **A mano:** solo funciona cuando el workflow ya está en `main`; mientras viva solo en la rama de la PR, GitHub no ofrece «Run workflow». Se elige `all`, `editmode` o `playmode`, y opcionalmente un filtro `-testFilter` sin espacios (por ejemplo `ZBoastPreviewTests`). Con filtro, PlayMode corre en un solo job.
- **Caché:** la carpeta `Library` se guarda por versión de Unity, paquetes y ProjectSettings, y se renueva cuando cambian los `Assets`.
- **Resultados:** cada job sube su XML y el log de Unity como artefacto `unity-<job>` y escribe un resumen en la página de la corrida.
- **Versión fija de GameCI:** se usa `game-ci/unity-test-runner@v4.3.3`, la última que corre Unity en Docker sin intermediarios. Desde v4.4.0 la acción pasa por la CLI de GameCI, y el 22 dic 2026 esa CLI (v0.1.84) rechazó la opción `--no-coverageEnabled` que la misma acción le manda y terminó con código 1 antes de abrir Unity. Antes de subir de versión, probar con una corrida a mano.
- **Imagen de Unity con iOS:** se usa `unityci/editor:ubuntu-<versión>-ios-3`, con la versión leída de `ProjectSettings/ProjectVersion.txt`. El código de editor usa `UnityEditor.iOS.Xcode`, que la imagen base no trae, y sin el módulo de iOS la compilación falla con CS0234.
- **Sin cobertura de código:** v4.3.3 siempre pasa `-enableCodeCoverage`, pero el proyecto no incluye el paquete `com.unity.testtools.codecoverage`, así que no se instrumenta nada. GameCI advierte que la instrumentación puede botar PlayMode en Unity 6, y `scripts/test.sh` tampoco la usa.

## Cómo se decide el veredicto

`scripts/ci/summarize-unity-results.py` repite las comprobaciones de `scripts/test.sh`: que exista el XML, que el total sea mayor que cero, que no haya fallos y que el log no tenga errores de compilación. Además, una prueba `Inconclusive` o `NotEvaluated` nunca cuenta como aprobada.

Las tres clases que AGENTS §3 ya da como fallas de entorno en Linux, `GesturePreviewTests`, `ReticleVisibilityTests` y `ShotRollbackTests`, se corren igual y sus fallos se listan aparte, sin poner el job en rojo. Siguen valiendo como fallas de entorno solo si el Mac da el recuento completo. No se borra, salta ni afloja ninguna prueba.

Aquí no se aplica la repetición única de `ZBoastPreviewTests`: esa regla es para la puerta del Mac. Un fallo aquí se reporta tal cual.

## Lo que tiene que hacer Rafa (una sola vez)

Tú creas los secretos. Nadie más debe ver ni escribir la licencia ni la clave.

1. **Sacar el archivo de licencia Personal (`.ulf`).** En el Mac, abre Unity Hub con la cuenta de Unity que usarás para CI, ve a Preferencias › Licencias y pulsa «Agregar» › «Obtener una licencia personal gratuita». Pulsa «Agregar» aunque ya aparezca una licencia, porque el archivo puede no haberse creado todavía.
2. **Copiar su contenido.** El archivo queda en `/Library/Application Support/Unity/Unity_lic.ulf`. En Terminal puedes copiarlo al portapapeles sin abrirlo:

   ```bash
   pbcopy < "/Library/Application Support/Unity/Unity_lic.ulf"
   ```

   La licencia no está atada al sistema operativo, así que la del Mac sirve en Linux.
3. **Crear tres secretos en GitHub.** En el repositorio, Settings › Secrets and variables › Actions › «New repository secret»:
   - `UNITY_LICENSE`: pega el contenido completo del `.ulf`.
   - `UNITY_EMAIL`: el correo de tu cuenta de Unity.
   - `UNITY_PASSWORD`: la clave de esa cuenta.
4. **Sesión de Unity Hub en el Mac.** La guía de GameCI sugiere cerrar sesión en Unity Hub después de copiar el archivo, porque así se libera la licencia. El Mac la necesita para las puertas, así que primero prueba sin cerrar sesión. Si la corrida falla por licencia o por cupo de activaciones, ese es el paso siguiente que conviene probar.
5. **Primera corrida.** En Actions › «Unity tests» › «Run workflow», elige `editmode` para probar la licencia en pocos minutos. Si sale bien, corre `all`.

Fuente: [GameCI, Activation](https://game.ci/docs/github/activation/) y [Test runner](https://game.ci/docs/github/test-runner/), consultadas el 22 dic 2026. Las licencias Professional usan `UNITY_SERIAL` en vez de `UNITY_LICENSE`; no es tu caso.

## Cuánto tarda

Medido el 22 dic 2026: EditMode tardó ~20 min de punta a punta (2.236 pruebas; incluye bajar la imagen e importar el proyecto). Los tres grupos de PlayMode llegaron al tope de 120 min sin terminar, así que PlayMode en Linux todavía no está resuelto. La tabla de abajo era la estimación inicial:

| | Mac (corrida del 14 dic) | Linux, primera vez | Linux, con caché |
|---|---|---|---|
| EditMode (~1.540 pruebas) | ~3 min | ~20–25 min | ~8–12 min |
| PlayMode, el grupo más largo | ~30 min la corrida completa | ~40–55 min | ~25–35 min |
| Corrida total (jobs en paralelo) | — | ~45–60 min | ~25–35 min |

En Linux cada job descarga la imagen de Unity (unos minutos) e importa el proyecto; la primera vez la importación es completa. Las máquinas de GitHub tienen 4 núcleos y sin GPU, por eso cada prueba va más lenta que en el Mac, pero los tres grupos corren a la vez.

## Costo en minutos

- **Repositorio público:** las máquinas Linux estándar de GitHub Actions son gratis.
- **Repositorio privado:** el plan Free trae 2.000 minutos al mes. Una corrida completa son 4 jobs, unos 100–140 minutos de cuota con caché. Si el repo vuelve a ser privado, conviene correrlo a mano o solo en la revisión final de cada PR.

## Si algo falla

- **«Faltan secretos del repositorio»:** falta alguno de los tres; los PR desde forks tampoco reciben secretos.
- **Error de licencia en el log:** confirma que puedes entrar con esa cuenta en la web de Unity; GameCI recomienda evitar caracteres especiales en la clave. Si el error aparece solo con los cuatro jobs a la vez, prueba con `max-parallel: 1` en la estrategia del job `test`.
- **Errores de `Library/PackageCache`:** borra ese caché en Actions › Caches y vuelve a correr.
- **Una prueba falla solo en Linux:** se registra y se compara con el Mac. Solo AGENTS puede sumar una clase a la lista de entorno, con la evidencia del Mac.
