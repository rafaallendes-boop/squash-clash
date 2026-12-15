# Devolver el reto: spec

15 dic 2026. **Pendiente de aprobación de Rafael.** Es solo la spec: no hay código, tests ni RED. La implementación no empieza hasta que Rafael apruebe, en forma literal, los criterios de §7 y las decisiones de §9.

- **Autoría:** Claude Opus (`claude-opus-5-5`), en el rol de arquitectura, con el brief `2026-12-15-devolver-reto-spec.md`. No hubo revisión cruzada: desde el 13 dic no se usa Codex (AGENTS §6).
- **Base:** `main` en `59301ae7` (merge de #232).
- **Origen:** Rafael aprobó hoy, a las 17:51 (hora de Chile): «Perfecto. Avanza en esas mejoras. Empieza a desplegar.» La prioridad 1 de SC-Lead es: «Devolver el reto: quien juega un Reto responde con uno nuevo, con semilla nueva.» Hasta ahora, `docs/roadmap.md` (§«Después de TestFlight») tenía «Devolver el reto» en cola y «sin desarrollo por ahora (SC-Lead, 15 dic)». La P6 pregunta en qué build entra.

## 1. Qué hace hoy el Reto (en `main`)

Llegó a `main` con #208 (reto entre compañeros) y #211 (hoja de compartir de iOS). El informe es [docs/reviews/2026-12-11-reto.md](../../reviews/2026-12-11-reto.md).

### 1.1 El código

`Assets/SquashClash/Core/Rally/ChallengeCode.cs`, `struct ChallengeCode`:

- **Contenido.** Nivel (`Level`), estilo del rival (`Style`), marcador de quien reta (`Human`, `Rival`) y, si cabe, el número de partido (`MatchNumber`) que siembra el azar del rival. `Seeded` es `MatchNumber>=0`. `NoMatchNumber=-1` y `MaxMatchNumber=32767`, porque son 15 bits.
- **`TryCreate`.** Solo acepta marcadores finales válidos: `MatchScore.IsFinalScore(human, rival, RallyParams.DefaultMatchTarget, RallyParams.DefaultMatchMargin)`, con objetivo 7 y diferencia 2 (`RallyParams.cs:32`). Si el número de partido no cabe en 0..32767, el código se crea sin semilla.
- **Formato.** `Encode()` da 8 caracteres si ambos marcadores caben en 5 bits, con versión 1 en 2 bits, mezcla invertible y CRC-8. Si no caben, da el formato extendido de 20 caracteres.
- **`TryDecode`.** Acepta el código solo o el mensaje entero. Gana la **última** palabra que sea un código válido. Rechaza una versión distinta de 1.
- **`Compare(human, rival)`.** Gana la mayor diferencia de puntos. Si la diferencia es igual, gana quien recibió menos puntos. Con el mismo marcador es `ChallengeOutcome.Tied`.
- **`ShareText`.** Arma el mensaje de quien reta con las claves `challenge.text.won` y `challenge.text.lost`. **`ResultLine`** arma la línea de comparación con las claves `challenge.result.won`, `.lost` y `.tied`.

### 1.2 La semilla

- `RallyDirector.PickStyle()` (`RallyDirector.cs:161-165`) calcula `MatchSeed = RallyRng(Seed*1000003 + StyleCounter++)` cuando `RandomStyles` está encendido. El rival usa `RivalAi.For(…, MatchSeed+PointsPlayed*7919)` en cada punto (`RallyDirector.cs:279`).
- El contador propio del teléfono está en PlayerPrefs, con la clave `FirstRunFlow.RivalMatchesKey` (`"sc.firstRun.rivalMatches"`).
- `FirstRunFlow.LaunchMatch` (`FirstRunFlow.cs:965-999`) trata distinto los dos casos:
  - **Reto con semilla:** usa el `MatchNumber` del código solo para ese inicio y no toca el contador propio.
  - **Reto sin semilla o partido normal:** usa el contador propio y lo avanza.
- En los dos casos, `matchNumber = nextCounter-1` es el número con que se jugó el partido.
- `RallyDirector.Rematch()` («Revancha») no vuelve a elegir: conserva `MatchSeed`, `Style` y `challengePlaying`.

### 1.3 Crear y compartir

- `RallyHud.ShowChallenge` (`RallyHud.Challenge.cs:33-55`) corre una vez cuando se llena la tarjeta final. Le pide el texto a `FirstRunFlow.ChallengeToShare(counted, human, rival)` (`FirstRunFlow.cs:479-483`).
- Ese texto existe solo en un partido contado del menú (`counted = MenuMatch && !autopilotSeen && !rally.Autopilot`, `RallyHud.cs:745`). Lleva `rally.Level`, `rally.Style`, el marcador y `matchNumber`.
- El botón «Retar a un amigo» (`match-result-challenge`, clave `result.challenge`) llama a `ChallengeShare.Send` (`Runtime/App/ChallengeShare.cs`).
- En iOS, `ChallengeShare.Send` abre `UIActivityViewController` mediante `Assets/Plugins/iOS/SquashChallengeShare.mm`. Si la hoja no se puede presentar, copia el texto al portapapeles y muestra «Copiado. Pégalo en WhatsApp» (`challenge.copied`) durante `RallyHud.ChallengeCopiedSeconds = 2.5f`. En el Editor y en batch el envío se ignora, salvo que un test reemplace `ChallengeShare.Copy`.

### 1.4 Aceptar y comparar

- «Aceptar reto» (`menu-challenge`) abre el panel `challenge-layer`. `FirstRunFlow.AcceptChallenge()` (`FirstRunFlow.cs:467-475`) decodifica el código, pasa por el tutorial si no se ha visto y llama a `StartMatch(false, -1, code)`.
- En la tarjeta de un partido de reto, `FirstRunFlow.ChallengeLine` (`FirstRunFlow.cs:485-491`) muestra la línea `match-result-challenge-line`, por ejemplo «Tu amigo: 7–4. Tú: 7–2. ¡Ganaste el reto!». Esa línea solo aparece si el partido cuenta, hay un `challengePlaying` y el nivel y el estilo coinciden con los del código.

### 1.5 Lo que ya pasa hoy en la tarjeta de un reto

En la tarjeta final de un partido de reto, «Retar a un amigo» **ya** comparte un código con el mismo rival, el marcador de quien lo jugó y la **misma** semilla del reto recibido: `matchNumber` es el `MatchNumber` del código, porque `LaunchMatch` puso `StyleCounter` en ese número.

El test existente `ZChallengeTests.Challenge_AcceptsSharesAndComparesAnExtendedScore` lo fija. Acepta un reto con semilla 42, comparte desde la tarjeta y espera `MatchNumber == 42`. Después vuelve a aceptar lo compartido y espera el mismo `MatchSeed`.

Por eso, hoy se puede «devolver» un reto con la misma semilla, aunque sin un texto que lo diga. Lo nuevo de esta función es el **texto de devolución**, que compara los dos marcadores, y la **semilla nueva**.

### 1.6 Los tests existentes que limitan el diseño

No se pueden modificar (AGENTS §3):

- `ZChallengeTests.Challenge_AcceptsSharesAndComparesAnExtendedScore`: en la tarjeta de un reto, `match-result-challenge` se muestra y comparte la misma semilla. Por eso **«Devolver el reto» no puede reemplazar a «Retar a un amigo»**.
- `ZChallengeTests.SeededChallenge_PreservesTheLocalCounter`: tras un reto con semilla, con o sin «Revancha», al volver al menú el contador propio y la existencia de la clave quedan iguales. Por eso **mostrar la tarjeta no puede consumir el número nuevo**.
- `ZChallengeTests.FullResultAndCopyNotice_FitEveryPhone`: la tarjeta de reto más cargada (oferta de práctica, cinco récords, golpe del partido, línea de comparación y aviso) cabe en los seis teléfonos simulados, en español y en inglés. El botón nuevo tiene que caber ahí sin romper ese test.
- Los demás tests de `ChallengeCodeTests` y `ChallengeShareTests` cubren formato, CRC, decodificación y envío. Siguen igual.

### 1.7 El ejemplo de SC-Creativo

El texto propuesto, «Me ganaste 11–7. Te toca a ti.», trae un **marcador inválido**. Con objetivo 7 y diferencia 2, un partido termina en 7–x con x ≤ 5, o en 8–6, 9–7, 10–8, etc. El 11–7 no es final, porque el partido habría terminado antes. `MatchScore.IsFinalScore` lo rechaza, y por eso `ChallengeCode.TryCreate` no puede crear ese código.

Además, «Me ganaste» es ambiguo: no queda claro quién habla ni contra quién. Esta spec usa solo marcadores finales válidos.

## 2. Alcance

**Entra:**

- Un botón nuevo, «Devolver el reto», en la tarjeta final de un partido de reto.
- Un código de vuelta: el mismo rival (nivel y estilo), el marcador de quien devuelve como objetivo y una semilla nueva (§3.2).
- Un mensaje nuevo, en español y en inglés, con los dos marcadores y el código al final.
- El envío por la misma ruta de hoy: `ChallengeShare.Send` (hoja de iOS, con el portapapeles y «Copiado» como respaldo).

**Queda fuera:**

- Cambiar el formato del código: no hay versión 2, marca de «devolución», profundidad de cadena ni nombre del jugador. Las builds ya publicadas, como la 1954 y la 2018, aceptan el código devuelto tal cual.
- Cambiar «Aceptar reto», `ChallengeCode.Compare`, «Retar a un amigo» o la línea de comparación.
- Llevar en el código el tipo de jugador del humano, la cancha o el «Saque nuevo». Hoy tampoco se llevan; ver §10.
- Game Center (#193), enlaces profundos, notificaciones y servidores.
- La física, el timing, el margen de 25 ms, `BallSimulationHost`, `DefaultPreset.json`, los Defaults `207da8f2c636`, la SimulationKey `166a96e319c7`, los RallyParams y cualquier hash de AGENTS §5.

## 3. Flujo propuesto

### 3.1 Dónde y cuándo aparece

- «Devolver el reto» aparece en la tarjeta final **si y solo si** aparece la línea de comparación del reto: el mismo criterio que `FirstRunFlow.ChallengeLine` (partido contado, `challengePlaying` presente, mismo nivel y estilo).
- No aparece en un partido de Jugar ni de «Volver a jugar», en una etapa de «Camino a Los Ángeles», en la Demo o el piloto automático, en el «Partido» DEV ni en las tandas.
- En la tarjeta de un reto conviven «Retar a un amigo», con la misma semilla (sin cambios, §1.5), y «Devolver el reto», con la semilla nueva. La ubicación es la P3.
- Nombre de elemento propuesto: `match-result-challenge-return`. No existe hoy. Como todo botón de la tarjeta creado con `RallyHud.Add` (`RallyHud.cs:438-443`), su toque se registra solo, como `UserEvents.Menu("result", "match-result-challenge-return")`.

### 3.2 Qué código genera

Sea **N** el número con que se jugó el partido de reto (`FirstRunFlow.MatchNumber`): el del código recibido si tenía semilla, o el del contador propio si no la tenía.

| Campo | Valor |
|---|---|
| Nivel | `rally.Level`, igual al del código recibido |
| Estilo | `rally.Style`, igual al del código recibido |
| `Human`, `Rival` | Marcador final de quien devuelve: el objetivo del amigo |
| `MatchNumber` | **M**, la semilla nueva (P1) |

**Qué significa «semilla nueva» en el código real.** Es la P1. Recomendada: M sale del contador propio de quien devuelve (`sc.firstRun.rivalMatches`).

1. M es el valor actual del contador. Si M == N, se usa M+1, para que la semilla sea distinta de la jugada.
2. Al **primer toque** de «Devolver el reto» en esa tarjeta, el contador queda en M+1 y se guarda con `PlayerPrefs.Save()`, como en `LaunchMatch`. Ningún otro momento lo toca: mostrar la tarjeta no lo consume (§1.6).
3. Si M no cabe en 15 bits, `ChallengeCode.TryCreate` deja el código sin semilla, como hoy. El amigo juega entonces con su propio contador.
4. El texto se arma una vez por tarjeta. Si el jugador vuelve a tocar (por ejemplo, tras cancelar la hoja), se envía el mismo texto y el contador no vuelve a avanzar.

**Consecuencia que Rafael debe conocer.** Con una semilla nueva, el amigo enfrenta tiradas del rival que **nadie jugó**: el objetivo se logró con la semilla N y el amigo juega con M. La promesa del Reto original, «el amigo enfrenta las mismas tiradas del rival» (informe del Reto, §2), no se cumple en la devolución. La comparación pasa a ser «mismo rival y mismo nivel, distinta suerte».

Quien quiera las mismas tiradas sigue teniendo «Retar a un amigo» en la misma tarjeta. El informe del Reto ya reconoce que el partido no se repite igual, porque los golpes de cada jugador son distintos.

### 3.3 Cómo se comparte

Igual que hoy: `ChallengeShare.Send(texto)`.

- En iOS, la hoja nativa (`SquashChallengeShare.mm`).
- Si no se puede presentar, el portapapeles y «Copiado. Pégalo en WhatsApp» durante 2,5 s (`RallyHud.ChallengeCopiedSeconds`, decidido en #208/#211).
- Si se cancela la hoja, no hay aviso y la tarjeta sigue igual. Un nuevo toque abre la hoja con el mismo texto.

El amigo pega el mensaje en «Aceptar reto», como hoy. Del lado de quien recibe no cambia nada.

### 3.4 Textos exactos

En español neutro, con «tú», y en inglés. Las claves son propuestas y no existen hoy. La marca sale de `GameBrand.Title` («Squash Titans»), como en `challenge.text.*`.

| Clave propuesta | Español | Inglés |
|---|---|---|
| `result.challengeReturn` (botón) | Devolver el reto | Challenge back |
| `challenge.return.won` | Te devuelvo el reto en Squash Titans contra el {4} ({5}). Tú: {0}–{1}. Yo: {2}–{3}. Te gané; te toca a ti. Código: {6} | Challenge back in Squash Titans against the {4} ({5}). You: {0}–{1}. Me: {2}–{3}. I beat your score; your turn. Code: {6} |
| `challenge.return.lost` | Te devuelvo el reto en Squash Titans contra el {4} ({5}). Tú: {0}–{1}. Yo: {2}–{3}. Me ganaste; juguemos otra. Código: {6} | Challenge back in Squash Titans against the {4} ({5}). You: {0}–{1}. Me: {2}–{3}. You beat me; let's go again. Code: {6} |
| `challenge.return.tied` | Te devuelvo el reto en Squash Titans contra el {4} ({5}). Tú: {0}–{1}. Yo: {2}–{3}. Empatamos; ¿desempatas? Código: {6} | Challenge back in Squash Titans against the {4} ({5}). You: {0}–{1}. Me: {2}–{3}. We tied; can you break it? Code: {6} |

Los parámetros:

- {0}–{1}: el marcador del código recibido, del amigo que retó.
- {2}–{3}: el marcador de quien devuelve.
- {4}: el estilo, con `RivalStyle.DisplayName` (Fondista, Definidor o Completo; en inglés Retriever, Attacker o All-round).
- {5}: el nivel, con `CareerLadder.LevelName`.
- {6}: el código.

La variante sale de `ChallengeCode.Compare` del código recibido contra el marcador propio, el mismo criterio de la línea de comparación.

El código va **al final** porque `TryDecode` toma la última palabra válida. Algunas palabras del mensaje tienen 8 letras del alfabeto, como «Attacker»; quedan antes del código y no lo afectan.

Ejemplos con marcadores válidos. El amigo retó con 7–4 contra el Fondista en Media.

- Quien devuelve hace 7–2 y gana el reto: «Te devuelvo el reto en Squash Titans contra el Fondista (Media). Tú: 7–4. Yo: 7–2. Te gané; te toca a ti. Código: XXXXXXXX». El amigo ve en su próxima tarjeta «Tu amigo: 7–2. Tú: …».
- Hace 5–7 y pierde el reto: «… Tú: 7–4. Yo: 5–7. Me ganaste; juguemos otra. …».
- Hace 7–4 y empata: «… Empatamos; ¿desempatas? …».
- Ejemplo de desempate de `Compare`: un 8–6 supera a un 9–7. La diferencia es +2 en los dos, y 8–6 recibió menos puntos.

### 3.5 Casos borde

| Caso | Comportamiento |
|---|---|
| Reto ganado, perdido o empatado | Se ofrece en los tres casos (P2), con el texto de la variante que corresponda. |
| Partido perdido, reto ganado (5–7 contra un 4–7) | Manda `Compare`, no el ganador del partido: va el texto `won`. |
| Reto recibido sin semilla | N es el número del contador propio que ya se consumió al jugar. M es el siguiente, y no puede ser igual a N. |
| Contador por encima de 32 767 | El código devuelto va sin semilla (`TryCreate`), con el mismo texto. |
| Abandonar a mitad del partido (pausa y menú) | No hay tarjeta ni botón, y el contador no cambia. El reto se pierde, como hoy (`OpenMenu`, `EndFixedLevelMatch`). |
| Salir de la tarjeta sin tocar «Devolver» | El contador no cambia (§1.6). |
| Compartir cancelado | Sin aviso. Un nuevo toque abre la hoja con el mismo texto y el contador no vuelve a avanzar. |
| Hoja no disponible | Portapapeles y «Copiado», como hoy. |
| «Revancha» dentro del reto | La revancha mantiene el reto y la semilla N (`Rematch`). Su tarjeta vuelve a ofrecer «Devolver» con el marcador de la revancha, y un toque ahí toma un M nuevo, distinto del de la tarjeta anterior. |
| Cadena de devoluciones | Cada devolución es un código normal. El amigo puede devolverla a su vez sin límite (P5). La cadena no se registra. |
| Marcador extendido (por ejemplo, 32–30) | Código de 20 caracteres, como hoy. |
| Idioma | El texto sale en el idioma activo cuando se arma. Ajustes no se puede abrir desde la tarjeta. |

## 4. Superficie de código prevista (orientativa, sin código)

- `Core/Rally/ChallengeCode.cs`: armar el texto de devolución a partir del código recibido y del código devuelto. Si la regla de M vive en Core, se puede probar en EditMode. El formato, `Encode`, `TryDecode` y `Compare` no cambian.
- `Core/Localization/LocStrings.cs`: las 4 claves de §3.4.
- `Runtime/Menu/FirstRunFlow.cs`: el texto de devolución con las mismas condiciones que `ChallengeLine`, y la elección y el consumo de M.
- `Runtime/Rally/RallyHud.Challenge.cs`: el botón, una lectura para tests análoga a `ChallengeShareText` y el envío por `ChallengeShare.Send`.
- `Runtime/Resources/Visual/Hud.uss`: lo que exija la ubicación de P3.

`RallyDirector`, `ChallengeShare` y el plugin de iOS no se tocan.

## 5. Qué se prueba sin iPhone y qué necesita iPhone

- **Sin iPhone (EditMode):** textos y variantes, que el mensaje se pueda decodificar, el contenido del código devuelto, la compatibilidad de formato, la regla de M y las claves bilingües.
- **Sin iPhone (PlayMode):** cuándo aparece el botón, el contador, la estabilidad ante varios toques, el ida y vuelta completo, la revancha, el abandono, el respaldo de copiar con `ChallengeShare.Copy`, la métrica y el layout en los seis teléfonos simulados, en español y en inglés.
- **Con iPhone:** la hoja nativa con el texto de devolución, el ciclo de cancelar y volver a tocar, el envío real por WhatsApp o Mensajes, pegar en «Aceptar reto» y la lectura real en el SE y en el 16 Pro. Esto sigue pendiente también para el Reto base (roadmap, «Ver en el iPhone lo que falta»).

## 6. Reglas de AGENTS.md que aplican

- **TDD (§3):** RED válido por aserción, guardado antes de implementar, y luego GREEN con `scripts/test.sh editmode|playmode`. No se declara éxito con cero tests, XML viejo ni errores CS. `NotEvaluated`, cancelado o incompleto nunca cuenta como aprobado.
- **Lo que no se modifica para hacer pasar (§3):** tests existentes (en especial los de §1.6), la spec, los escenarios, los umbrales y los criterios. Ante un defecto o una sorpresa, se registra y se detiene (§2).
- **Zonas que no se tocan (§3, §4 y §5):** la física general, el timing, el margen de 25 ms, `BallSimulationHost`, `DefaultPreset.json`, los Defaults `207da8f2c636`, la SimulationKey `166a96e319c7`, los RallyParams (`188e3c238238`) ni ningún hash de §5.
- **Unity (§3):** un solo Unity a la vez, con el lock `/Users/rafaallendes/sc-unity.lock`.
- **Scripts (§3):** no se tocan `scripts/*.sh` ni `scripts/device.env`, y este último no se versiona.
- **Textos (§3):** bilingües, con español e inglés en cada clave. Código, identificadores y commits en inglés; documentación en español.
- **Implementación:** solo tras la aprobación literal de Rafael de §7 y §9. Implementa un subagente de Claude con Sonnet (§2) y revisa Opus, declarando que la revisión **no es independiente** (sin Codex desde el 13 dic).
- **Fusión (§2):** con las puertas completas sobre el head exacto, integrado con `main`: EditMode, PlayMode y `check-release`. AutoQA no aplica, salvo que el cambio toque timing, gesto o contrato. Las builds y su envío a TestFlight siguen §8.

## 7. Criterios de aceptación

Los marcados **[E]** se prueban en EditMode, **[P]** en PlayMode y **[i]** en el iPhone. Todos los [E] y [P] van en tests nuevos; los existentes no se tocan.

- **C1 [E]** Para las tres variantes (ganado, perdido y empatado según `Compare`), los dos idiomas, los tres estilos y los tres niveles, el texto de devolución es exactamente el de §3.4 con sus parámetros. El código va al final.
- **C2 [E]** `ChallengeCode.TryDecode` del mensaje entero devuelve el código devuelto en todas las combinaciones de C1, incluido un marcador extendido (por ejemplo, 32–30).
- **C3 [E]** El código devuelto tiene el nivel y el estilo del código recibido, el marcador de quien devuelve y `MatchNumber == M`. Es un código de versión 1 que el `TryDecode` actual de `main` acepta sin cambios de formato.
- **C4 [E/P]** Regla de M:
  - (a) M es el contador propio; si es igual a N, es M+1.
  - (b) M ≠ N siempre, también cuando el reto recibido no tenía semilla.
  - (c) Si M > 32 767, el código va sin semilla.
- **C5 [P]** «Devolver el reto» (`match-result-challenge-return`) aparece en la tarjeta si y solo si aparece `match-result-challenge-line`. No aparece tras Jugar, una etapa, la Demo o el piloto automático, el «Partido» DEV ni una tanda.
- **C6 [P]** En la tarjeta de un reto, «Retar a un amigo» sigue compartiendo la misma semilla N. Los tests existentes de `ZChallengeTests`, `ChallengeCodeTests` y `ChallengeShareTests` pasan sin modificarse.
- **C7 [P]** Contador:
  - (a) Sin tocar «Devolver», el contador propio y la existencia de su clave no cambian.
  - (b) El primer toque lo deja en M+1, guardado.
  - (c) Otros toques en la misma tarjeta envían el mismo texto y no lo cambian.
- **C8 [P]** Ida y vuelta completo:
  1. El amigo A reta con un código con semilla N y la persona B lo juega.
  2. B toca «Devolver», y el texto capturado con `ChallengeShare.Copy` se pega en «Aceptar reto».
  3. `ChallengePlaying` es igual al código devuelto, `rally.Level` y `rally.Style` coinciden, y `MatchSeed` sale de M y es distinto del de N.
  4. Al terminar, la línea muestra «Tu amigo:» con el marcador de B.
- **C9 [P]** En la «Revancha» de un partido de reto se mantienen la semilla N y la línea. «Devolver» vuelve a aparecer con el marcador de la revancha, y su toque toma un M distinto del de la tarjeta anterior.
- **C10 [P]** Si se abandona a mitad del partido de reto, no hay tarjeta y el contador no cambia. Si se sale de la tarjeta sin tocar, el contador tampoco cambia, y el siguiente Jugar usa el contador propio, como hoy.
- **C11 [P]** Respaldo:
  - Con `ChallengeShare.Copy` reemplazado, «Copiado. Pégalo en WhatsApp» aparece durante `ChallengeCopiedSeconds` y luego se oculta.
  - En el Editor sin reemplazo, el toque se ignora y no hay aviso, igual que en `ShareInEditorWithoutCopyOverride_DoesNotShowCopiedNotice`.
- **C12 [P]** Layout: en los seis teléfonos simulados, en español y en inglés, con la tarjeta de reto más cargada (la del test `FullResultAndCopyNotice_FitEveryPhone` más el botón nuevo):
  - la tarjeta cabe bajo el encabezado;
  - los dos botones del reto se leen en una línea, sin recortes;
  - el aviso «Copiado» no se recorta.
- **C13 [P]** El toque registra `result` / `match-result-challenge-return` por la ruta existente (`RallyHud.Add`), sin otros eventos nuevos.
- **C14 [E]** Las 4 claves nuevas existen en español y en inglés.
- **C15 [puertas]** Sobre el head exacto, integrado con `main`: EditMode y PlayMode completos en verde, y `check-release` OK. No cambian los hashes de §5, `DefaultPreset.json` ni las zonas de §4.
- **C16 [i]** En el iPhone, «Devolver el reto» abre la hoja nativa con el texto de devolución. Cancelar y volver a tocar la abre otra vez con el mismo texto, y sin aviso de «Copiado».
- **C17 [i]** Se envía por WhatsApp o Mensajes, se pega el mensaje entero en «Aceptar reto» (en otro teléfono o en el mismo) y el partido arranca. La tarjeta muestra «Tu amigo:» con el marcador devuelto.
- **C18 [i]** En el iPhone de Rafael (16 Pro), en español y en inglés, los dos botones del reto se leen enteros. La verificación en un SE físico queda sujeta a que haya uno disponible; si no lo hay, vale la simulación de C12.

## 8. Fuera de los criterios

Hay un caso que no se exige, pero que se gana sin trabajo extra: que una build anterior, como la 2018, acepte un código devuelto. C3 ya lo garantiza, porque el formato no cambia.

## 9. Decisiones de producto

- **P1. Qué semilla lleva el código devuelto.**
  - (a) **Nueva, del contador propio** de quien devuelve, distinta de N (§3.2). Las tiradas son nuevas y la comparación se hace con otra suerte.
  - (b) La misma N. Es lo que ya hace hoy «Retar a un amigo» en esa tarjeta, así que «Devolver» solo agregaría el texto.
  - (c) Nueva, pero derivada de N con una fórmula fija, sin tocar el contador.

  **Recomendación: (a).** Es la prioridad aprobada («con semilla nueva»), reutiliza el mecanismo del contador y deja (b) disponible en la misma tarjeta. (c) evita escribir en PlayerPrefs, pero agrega una fórmula sin otro uso.
- **P2. Cuándo se ofrece.**
  - (a) Siempre en la tarjeta de un reto, haya ganado, perdido o empatado quien devuelve.
  - (b) Solo si ganó o empató el reto.

  **Recomendación: (a).** Mantiene viva la conversación entre amigos y no esconde el botón con una regla que el jugador no ve.
- **P3. Dónde va el botón.**
  - (a) En la fila del reto, junto a «Retar a un amigo», cada uno con la mitad del ancho y «Devolver el reto» primero.
  - (b) En una fila propia, bajo «Retar a un amigo».
  - (c) Reemplazar a «Retar a un amigo» en la tarjeta de un reto. **Queda descartada**: rompería tests existentes (§1.6).

  **Recomendación: (a).** No agrega altura en el SE. Si en la fase RED los textos no caben en una línea a la mitad del ancho, se detiene y se informa; no se reduce la letra ni se cambia el criterio C12.
- **P4. Textos.** Aprobar los textos de §3.4. La alternativa para el botón en inglés es «Send it back». **Recomendación:** los de §3.4.
- **P5. Límite de la cadena de devoluciones.**
  - (a) Sin límite.
  - (b) Con un límite N, a definir por Rafael. Exige un campo nuevo en el código, una versión 2 del formato, y las builds 1954 y 2018 no la aceptarían.

  **Recomendación: (a).**
- **P6. En qué build entra.** El roadmap la tenía «después de TestFlight, sin desarrollo por ahora». El mensaje de Rafael de hoy («Empieza a desplegar») parece adelantarla.
  - (a) Entra en la próxima build de TestFlight, antes de la ronda externa.
  - (b) Entra después de la revisión beta de la 1954.

  **Recomendación: (a).** No toca nada protegido y el formato es compatible. Que la build se envíe a la revisión beta sigue siendo decisión de Rafael (AGENTS §7).

No hay valores numéricos nuevos. Los que se usan ya están decididos en el repo: 2,5 s del aviso (`ChallengeCopiedSeconds`, #208), 15 bits y 32 767 para el número de partido, y el objetivo 7 con diferencia 2 (`RallyParams`).

## 10. Preguntas abiertas

1. **Tipo de jugador.** El código no lleva el tipo de jugador del humano (#217, #223 y #226) ni la cancha. Dos amigos con tipos distintos se comparan igual. Hoy pasa lo mismo con el Reto base. ¿Se deja así por ahora?
2. **El mensaje y las tiradas.** Con P1 (a), ¿debe el mensaje decir que el rival tendrá «otras tiradas»? La recomendación es no: es jerga y alarga el texto.
3. **El roadmap.** Al aprobarse esta spec, `docs/roadmap.md` debe mover «Devolver el reto» de la cola de «Después de TestFlight». Eso queda para la PR de implementación o para una de documentación.

## 11. Aprobación

La fase RED y la implementación parten **solo** tras la aprobación literal de Rafael de los criterios C1–C18 y de las decisiones P1–P6. Su respuesta se citará textualmente en el [registro](../../reviews/2026-11-18-po-approvals.md). Una decisión que Rafael delegue se registrará como **DELEGADA a** quien la tome. Hasta entonces, esta spec y su PR quedan en borrador.
