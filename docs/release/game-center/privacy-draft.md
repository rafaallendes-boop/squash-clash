# Game Center — borrador para la política de privacidad y App Privacy

23 dic 2026 · **Borrador sin publicar.** No toca `gh-pages` ni App Store Connect. Lo publica Rafael cuando Game Center entre en una versión de la tienda; hasta entonces la política de la 1.0 sigue siendo correcta, porque la 1.0 no lleva Game Center.

## 1. Cambios a la política (`gh-pages`, `index.html`)

**Frase inicial.** Hoy dice: «Squash Titans no recopila datos ni los comparte con terceros. La app guarda sus datos en tu iPhone. La app funciona sin conexión y no tiene cuentas.»

Propuesta:

> Squash Titans no recopila datos ni los comparte con terceros. La app guarda sus datos en tu iPhone y funciona sin conexión. No tiene cuentas propias; si usas Game Center, la sesión es la de Apple y es opcional.

> Squash Titans does not collect data or share it with third parties. The app keeps its data on your iPhone and works offline. It has no accounts of its own; if you use Game Center, you sign in with Apple and it is optional.

**«Qué se guarda en tu iPhone».** Agregar al final del primer párrafo:

> También guarda tu racha de días con el desafío diario ganado y, si usas Game Center, los logros que aún no se han enviado.

> It also keeps your run of days with the daily challenge won and, if you use Game Center, any achievements not yet sent.

**Sección «Apple».** Agregar un párrafo:

> Si tienes una sesión de Game Center en tu iPhone, la app envía a Apple tus logros y tus mejores marcas de las tablas de clasificación (etapas ganadas de «Camino a Los Ángeles», mejor racha de victorias y mejor racha del desafío diario). Apple los guarda y los muestra según su política de Game Center. La app no lee tu lista de amigos ni recibe esos datos en un servidor nuestro. Puedes usar el juego sin Game Center, y cerrar la sesión en Ajustes › Game Center.

> If you are signed in to Game Center on your iPhone, the app sends Apple your achievements and your best leaderboard marks (stages won in Road to Los Angeles, best win streak and best daily challenge streak). Apple stores and shows them under its Game Center privacy policy. The app does not read your friends list and does not receive this data on a server of ours. You can play without Game Center, and sign out in Settings › Game Center.

Con un enlace a la página de Apple sobre Game Center y privacidad: https://www.apple.com/legal/privacy/data/en/game-center/ (en español: https://www.apple.com/legal/privacy/data/es-419/game-center/, comprobar que exista antes de publicar).

**Fecha.** Cambiar «Actualizada el …» al día en que se publique.

## 2. App Privacy en App Store Connect

**Recomendación (DELEGADA a Claude): mantener «Data Not Collected».** Rafael decide.

Fuente oficial, [App Privacy Details de Apple](https://developer.apple.com/app-store/app-privacy-details/), leída el 23 dic:

- Define recopilar como enviar datos fuera del dispositivo de forma que *tú* (el desarrollador) o tus socios externos puedan acceder a ellos más tiempo del necesario para atender la solicitud.
- Sobre frameworks y servicios de Apple: «If you collect data about your app from Apple frameworks or services, you should indicate what data you collect and how you use it. You are not responsible for disclosing data collected by Apple.»
- Lo que se procesa solo en el dispositivo no se declara.

Cómo encaja aquí:

- Los logros y puntajes los recibe y guarda Apple. La app no los manda a un servidor nuestro.
- El código del juego no lee el identificador del jugador, su apodo, su avatar ni su lista de amigos (la Social API de Unity inicia la sesión del jugador local y envía los reportes a su nombre, dentro de Game Center). Según la [página de Game Center y privacidad de Apple](https://www.apple.com/legal/privacy/data/en/game-center/) eso es lo que un desarrollador puede pedir.
- La racha del desafío diario y la cola de logros pendientes se quedan en el iPhone.

**Lo que conviene confirmar antes de enviar:** si App Store Connect muestra al desarrollador las entradas de las tablas con datos de los jugadores. Si fuera así, la lectura prudente sería declarar «Gameplay Content» y «User ID» como no vinculados a la identidad y no usados para rastreo. La página de Apple no lo dice para Game Center.

## 3. Ficha

La ficha dice que el juego funciona sin cuentas ni conexión. Sigue siendo cierto; si se quiere, se agrega «Logros y tablas en Game Center (opcional)» en la lista de características. La sección Game Center de la versión se activa al enviarla (paso de Rafael).
