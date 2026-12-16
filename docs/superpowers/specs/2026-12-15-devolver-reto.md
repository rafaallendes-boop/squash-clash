# Devolver el reto: spec

15 dic 2026, versión r3. **Aprobada por Rafael** el 15 dic 2026, en forma literal: «Sí, apruebo C1–C18 y P1–P7 tal como están». SC-Lead la transmitió a las 18:50 (hora de Chile); el detalle está en §11. Es solo la spec: no hay código, tests ni RED. Con la aprobación parten la fase RED y la implementación.

- **Autoría:** Claude Opus (`claude-opus-5-5`), en el rol de arquitectura, con los briefs `2026-12-15-devolver-reto-spec.md`, `2026-12-15-devolver-reto-fix-r1.md`, `2026-12-15-devolver-reto-fix-r2.md` y `2026-12-15-devolver-reto-aprobacion.md`.
- **Revisión cruzada (r1):** Codex revisó `4baf992d` (r0) con el veredicto **CAMBIOS SOLICITADOS**: 3 hallazgos bloqueantes y 4 menores, en el [comentario de la PR #235](https://github.com/rafaallendes-boop/squash-clash/pull/235#issuecomment-7749756446). La versión r1 (`896f40cb`) los resolvió; el detalle está en §12.
- **Revisión cruzada (r2):** Codex revisó `896f40cb` (r1) con el veredicto **CAMBIOS SOLICITADOS**: 2 hallazgos bloqueantes y 1 menor, en el [comentario de la PR #235](https://github.com/rafaallendes-boop/squash-clash/pull/235#issuecomment-7749975914). Dio por resueltos los hallazgos 3 a 7 de r1 y por parciales el 1 y el 2. Esta versión r2 corrige los tres; el detalle está en §12.1.
- **Revisión cruzada (r3):** Codex revisó `978aa029` (r2) con el veredicto **APROBADO CON OBSERVACIONES**: 1 hallazgo menor, en el [comentario de la PR #235](https://github.com/rafaallendes-boop/squash-clash/pull/235#issuecomment-7750212855). La versión r3 aplica solo esa aclaración; el detalle está en §12.2.
- **Uso de Codex:** según el brief de esta ronda, Rafael autorizó el 15 dic a las 17:51 (hora de Chile) volver a usar Claude y Codex normalmente. Eso reemplaza la mención «sin Codex desde el 13 dic» de la versión anterior. AGENTS §6 todavía dice lo contrario; su actualización no es parte de esta spec.
- **Base:** `main` en `59301ae7` (merge de #232).
- **Origen:** Rafael aprobó a las 17:51: «Perfecto. Avanza en esas mejoras. Empieza a desplegar.» La prioridad 1 de SC-Lead es: «Devolver el reto: quien juega un Reto responde con uno nuevo, con semilla nueva.» Hasta ahora, `docs/roadmap.md` (§«Después de TestFlight») tenía la función en cola y «sin desarrollo por ahora (SC-Lead, 15 dic)». La P6 pregunta en qué build entra.

**Numeración.** C1–C18 y P1–P6 conservan su número de la versión r0, con el contenido precisado. Lo nuevo:

- **P7:** qué hacer cuando el contador no da una semilla representable.
- Las preguntas abiertas 1 y 2 de r0 pasan a §2 (configuración local) y a P4(b) (mención de las tiradas).

**Correspondencia r1 → r2.** Los números C1–C18 y P1–P7 no cambian. Cambian:

- **C4:** (b) se limita al caso sin vuelta; (c), (e) y (f) fijan M y el valor de la clave; se agregan (h), la vuelta con salto de N, e (i), el extremo del dominio del contador. Se separa lo que se comprueba en EditMode (el cálculo) de lo que se comprueba en PlayMode (la persistencia).
- **C6:** «Retar a un amigo» se exige con N ≤ 32 767, como ya decía; §1.5, §3.1 y §3.2 lo acotan igual.
- **C8 y C9:** citan también P2 y P7 entre sus decisiones, y §9.1 dice cómo se prueban con P2(b).
- **P1(c)** pasa a descartada. **P7(b)** y **P7(c)** quedan fuera del alcance de esta spec. Las letras no se reutilizan.

## 1. Qué hace hoy el Reto (en `main`)

Llegó a `main` con #208 (reto entre compañeros) y #211 (hoja de compartir de iOS). El informe es [docs/reviews/2026-12-11-reto.md](../../reviews/2026-12-11-reto.md).

### 1.1 El código

`Assets/SquashClash/Core/Rally/ChallengeCode.cs`, `struct ChallengeCode`:

- **Contenido.** Nivel (`Level`), estilo del rival (`Style`), marcador de quien reta (`Human`, `Rival`) y, si cabe, el número de partido (`MatchNumber`) que siembra el azar del rival. `Seeded` es `MatchNumber>=0`. `NoMatchNumber=-1` y `MaxMatchNumber=32767`, porque son 15 bits.
- **`TryCreate`.** Solo acepta marcadores finales válidos: `MatchScore.IsFinalScore(human, rival, RallyParams.DefaultMatchTarget, RallyParams.DefaultMatchMargin)`, con objetivo 7 y diferencia 2 (`RallyParams.cs:32`). Un número de partido fuera de 0..32767 se descarta: el código se crea **sin semilla** (`ChallengeCode.cs:33-39`).
- **Formato.** `Encode()` da dos formatos:
  - **Compacto, 8 caracteres:** si ambos marcadores caben en 5 bits. Lleva una marca de versión de 2 bits (hoy 1), mezcla invertible y CRC-8.
  - **Extendido, 20 caracteres:** para marcadores mayores. Lleva nivel, estilo, marca de semilla, número, marcadores y CRC-8, pero **no** lleva marca de versión (`ChallengeCode.cs:41-53` y `114-133`).
- **`TryDecode`.** Acepta el código solo o el mensaje entero. Gana la **última** palabra que sea un código válido. En el formato compacto, rechaza una versión distinta de 1.
- **`Compare(human, rival)`.** Gana la mayor diferencia de puntos. Si la diferencia es igual, gana quien recibió menos puntos. Con el mismo marcador es `ChallengeOutcome.Tied`.
- **`ShareText`.** Arma el mensaje de quien reta con las claves `challenge.text.won` y `challenge.text.lost`. **`ResultLine`** arma la línea de comparación con las claves `challenge.result.won`, `.lost` y `.tied`.

### 1.2 La semilla y el contador

**Cómo se calcula.** `RallyDirector.PickStyle()` (`RallyDirector.cs:161-165`) calcula `MatchSeed=RandomStyles?(long)(new RallyRng(Seed*1000003L+StyleCounter++).NextBits()>>2):Seed`. El rival usa `RivalAi.For(context,Level,Style,MatchSeed+PointsPlayed*7919L)` en cada punto (`RallyDirector.cs:279`).

**El contador propio.** Está en PlayerPrefs, con la clave `FirstRunFlow.RivalMatchesKey` (`"sc.firstRun.rivalMatches"`). Si la clave no existe, se lee como 0.

**Al iniciar un partido.** `FirstRunFlow.LaunchMatch` (`FirstRunFlow.cs:965-999`) trata distinto los dos casos:

- **Reto con semilla:** usa el `MatchNumber` del código solo para ese inicio. Después devuelve `rally.StyleCounter` y `rally.RandomStyles` a sus valores anteriores y **no** escribe la clave.
- **Reto sin semilla o partido normal:** usa el contador propio y, **al iniciar**, lo deja en el número siguiente (`PlayerPrefs.SetInt(RivalMatchesKey,nextCounter)`, línea 997). El avance ya ocurrió aunque el partido se abandone después.
- **En los dos casos,** `FirstRunFlow.MatchNumber` (`matchNumber=nextCounter-1`) es el número con que se jugó el partido.

**En la «Revancha».** `RallyDirector.Rematch()` (`RallyDirector.cs:255`) no vuelve a elegir: conserva `MatchSeed` y `Style`. El campo `challengePlaying` de `FirstRunFlow` (`FirstRunFlow.cs:60-61`) también se conserva, porque `Rematch` no apaga el modo: no llama a `ModeChanged` y no pasa por `EndFixedLevelMatch`.

### 1.3 Crear y compartir

- `RallyHud.ShowChallenge` (`RallyHud.Challenge.cs:33-55`) corre una vez cuando se llena la tarjeta final. Le pide el texto a `FirstRunFlow.ChallengeToShare(counted, human, rival)` (`FirstRunFlow.cs:479-483`).
- Ese texto existe solo en un partido contado del menú (`counted=MenuMatch&&!autopilotSeen&&!rally.Autopilot`, `RallyHud.cs:745`). Lleva `rally.Level`, `rally.Style`, el marcador y `matchNumber`.
- El botón «Retar a un amigo» (`match-result-challenge`, clave `result.challenge`) llama a `ChallengeShare.Send` (`Runtime/App/ChallengeShare.cs:17-32`):
  - En iOS abre `UIActivityViewController` mediante `Assets/Plugins/iOS/SquashChallengeShare.mm`.
  - Si la hoja no se puede presentar, **o si la anterior se está cerrando** (`.mm:10-11`), copia el texto al portapapeles y muestra «Copiado. Pégalo en WhatsApp» (`challenge.copied`) durante `RallyHud.ChallengeCopiedSeconds = 2.5f`.
  - En el Editor y en batch, el envío se omite, salvo que un test reemplace `ChallengeShare.Copy`.
  - El juego no sabe si el mensaje se mandó: el plugin solo informa si presentó la hoja.

### 1.4 Aceptar y comparar

- «Aceptar reto» (`menu-challenge`) abre el panel `challenge-layer`. `FirstRunFlow.AcceptChallenge()` (`FirstRunFlow.cs:467-475`) decodifica el código, pasa por el tutorial si no se ha visto y llama a `StartMatch(false, -1, code)`.
- En la tarjeta de un partido de reto, `FirstRunFlow.ChallengeLine` (`FirstRunFlow.cs:485-491`) muestra la línea `match-result-challenge-line`, por ejemplo «Tu amigo: 7–4. Tú: 7–2. ¡Ganaste el reto!». Esa línea solo aparece si el partido cuenta, hay un `challengePlaying` y el nivel y el estilo coinciden con los del código.

### 1.5 Lo que ya pasa hoy en la tarjeta de un reto

En la tarjeta final de un partido de reto, «Retar a un amigo» **ya** comparte un código con el mismo rival, el marcador de quien lo jugó y la **misma** semilla N del partido: `matchNumber` es el `MatchNumber` del código recibido, si tenía semilla.

Eso vale solo si N cabe en el formato (0..32 767). Si el reto recibido no tenía semilla y el contador propio ya pasó de 32 767, N no es representable: `TryCreate` descarta el número y «Retar a un amigo» comparte **sin semilla** (`ChallengeCode.cs:38`, `FirstRunFlow.cs:479-483`). Esta función no cambia eso.

El test existente `ZChallengeTests.Challenge_AcceptsSharesAndComparesAnExtendedScore` lo fija. Acepta un reto con semilla 42, comparte desde la tarjeta y espera `MatchNumber == 42`. Después vuelve a aceptar lo compartido y espera el mismo `MatchSeed`.

Por eso, hoy se puede «devolver» un reto con la misma semilla (si N ≤ 32 767), aunque sin un texto que lo diga. Lo nuevo de esta función es el **texto de devolución**, que compara los dos marcadores, y la **semilla nueva**.

### 1.6 Los tests existentes que limitan el diseño

No se pueden modificar (AGENTS §3):

- `ZChallengeTests.Challenge_AcceptsSharesAndComparesAnExtendedScore`: en la tarjeta de un reto, `match-result-challenge` se muestra y comparte la misma semilla. Por eso **«Devolver el reto» no puede reemplazar a «Retar a un amigo»**.
- `ZChallengeTests.SeededChallenge_PreservesTheLocalCounter`: tras un reto con semilla, con o sin «Revancha», al volver al menú el contador propio, la existencia de su clave y `rally.StyleCounter` quedan iguales. Por eso **mostrar la tarjeta no puede consumir el número nuevo**.
- `ZChallengeTests.FullResultAndCopyNotice_FitEveryPhone`: la tarjeta de reto más cargada (oferta de práctica, cinco récords, golpe del partido, línea de comparación y aviso) cabe en los seis teléfonos simulados, en español y en inglés. El botón nuevo tiene que caber ahí sin romper ese test.
- `ZChallengeTests.ShareInEditorWithoutCopyOverride_DoesNotShowCopiedNotice`: en el Editor sin reemplazo, el envío se omite y no hay aviso.
- Los demás tests de `ChallengeCodeTests` y `ChallengeShareTests` cubren formato, CRC, decodificación y envío. Siguen igual.

### 1.7 El ejemplo de SC-Creativo

El texto propuesto, «Me ganaste 11–7. Te toca a ti.», trae un **marcador inválido**. Con objetivo 7 y diferencia 2, un partido termina en 7–x con x ≤ 5, o en 8–6, 9–7, 10–8, etc. El 11–7 no es final, porque el partido habría terminado antes. `MatchScore.IsFinalScore` lo rechaza, y por eso `ChallengeCode.TryCreate` no puede crear ese código.

Además, «Me ganaste» es ambiguo: no queda claro quién habla ni contra quién. Esta spec usa solo marcadores finales válidos.

## 2. Alcance

**Entra:**

- Un botón nuevo, «Devolver el reto», en la tarjeta final de un partido de reto.
- Un código de vuelta: el mismo rival (nivel y estilo), el marcador de quien devuelve como objetivo y una semilla nueva, que es un número M en 0..32767 distinto de N (§3.2).
- Un mensaje nuevo, en español y en inglés, con los dos marcadores y el código al final.
- El envío por la misma ruta de hoy: `ChallengeShare.Send`.

**Queda fuera:**

- Cambiar el formato del código: no hay versión 2, marca de «devolución», profundidad de cadena ni nombre del jugador. Las builds 1954 y 2018 aceptan el código devuelto tal cual.
- Cambiar «Aceptar reto», `ChallengeCode.Compare`, «Retar a un amigo» o la línea de comparación.
- **Configuración local.** El tipo de jugador del humano (#217, #223 y #226), la cancha (`CourtChoice.Current`, `FirstRunFlow.cs:982`) y el «Saque nuevo» siguen usando la configuración local de cada teléfono, como en el Reto base. El código no los lleva, así que dos amigos con tipos distintos se comparan igual.
- Game Center (#193), enlaces profundos, notificaciones y servidores.
- La física, el timing, el margen de 25 ms, `BallSimulationHost`, `DefaultPreset.json`, los Defaults `207da8f2c636`, la SimulationKey `166a96e319c7`, los RallyParams y cualquier hash de AGENTS §5.

## 3. Flujo propuesto

Esta sección y §7 están redactadas **sobre las recomendaciones** de §9. Cómo cambia cada criterio con otra opción está en §9.1.

### 3.1 Dónde y cuándo aparece

- «Devolver el reto» aparece en la tarjeta final **si y solo si** aparece la línea de comparación del reto: el mismo criterio que `FirstRunFlow.ChallengeLine` (partido contado, `challengePlaying` presente, mismo nivel y estilo). Con la P2(a), aparece tanto si el reto se ganó como si se perdió o se empató.
- No aparece en un partido de Jugar ni de «Volver a jugar», en una etapa de «Camino a Los Ángeles», en la Demo o el piloto automático, en el «Partido» DEV ni en las tandas.
- En la tarjeta de un reto conviven «Retar a un amigo», con la misma semilla N si N ≤ 32 767 o sin semilla si no (sin cambios, §1.5), y «Devolver el reto», con la semilla nueva M.
- Ubicación (P3(a)): en la fila del reto (`match-result-challenge-row`), cada botón con la mitad del ancho y «Devolver el reto» primero.
- Nombre de elemento propuesto: `match-result-challenge-return`. No existe hoy. Como todo botón de la tarjeta creado con `RallyHud.Add` (`RallyHud.cs:438-443`), su toque se registra solo, como `UserEvents.Menu("result", "match-result-challenge-return")`.

### 3.2 Qué código genera y cuándo se toma el número

Sea **N** el valor de `FirstRunFlow.MatchNumber` en la tarjeta: el número con que se jugó el partido de reto. Es el del código recibido si tenía semilla, o el del contador propio si no la tenía. Puede ser mayor que 32 767 si el contador ya pasó de ese valor.

| Campo | Valor |
|---|---|
| Nivel | `rally.Level`, igual al del código recibido |
| Estilo | `rally.Style`, igual al del código recibido |
| `Human`, `Rival` | Marcador final de quien devuelve: el objetivo del amigo |
| `MatchNumber` | **M**, en 0..32767, siempre con semilla (P1(a) y P7(a)) |

**Momento de referencia.** Sea **c** el valor de `sc.firstRun.rivalMatches` leído **al primer toque** de «Devolver el reto» en esa tarjeta (0 si la clave no existe). Ese valor ya incluye lo que hizo el inicio del reto:

- **Reto con semilla:** c es el valor de antes del reto, y la clave existe solo si ya existía.
- **Reto sin semilla:** c es el valor de antes más uno, que `LaunchMatch` guardó al iniciar.

**Regla (P1(a) y P7(a)):**

1. M = c mod 32 768.
2. **Salto de N.** Si M == N, entonces M = (M+1) mod 32 768, que es lo mismo que (c+1) mod 32 768. Esto solo puede pasar si N ≤ 32 767. Es el único caso en que se considera c+1. La semilla siempre es distinta de la del partido que se responde. Con un reto sin semilla, N = c−1 (el número ya consumido) y M ≠ N sin necesidad de este paso.
3. La clave queda en c+1, o en c+2 si se aplicó el paso 2. Se guarda con `PlayerPrefs.Save()`, como en `LaunchMatch`. El «mod 32 768» viene del límite del formato (`MaxMatchNumber`), no es un umbral nuevo.

Ejemplos de la regla, que C4 fija:

| c | N | M | Clave después |
|---|---|---|---|
| 42 | 7 | 42 | 43 |
| 41 | 41 | 42 | 43 |
| 32 767 | 5 | 32 767 | 32 768 |
| 32 767 | 32 767 | 0 | 32 769 |
| 32 768 | 5 | 0 | 32 769 |
| 32 768 | 0 | 1 | 32 770 |
| 32 773 | 5 | 6 | 32 775 |
| 32 768 (sin semilla) | 32 767 | 0 | 32 769 |
| 40 001 (sin semilla) | 40 000 | 7 233 | 40 002 |

**Dominio del contador.** La clave es un `int` de PlayerPrefs, y `RallyDirector.StyleCounter` también es `int` (`RallyDirector.cs:77`). La garantía de esta regla vale para **0 ≤ c ≤ 2 147 483 645** (`int.MaxValue − 2`). En ese dominio:

- el contador **nunca retrocede**: la clave queda en c+1 o c+2, sin desbordar;
- ninguna operación intermedia da un número negativo, porque el paso 2 se calcula desde M (que está en 0..32 767), no desde c+1;
- M siempre está en 0..32 767.

Fuera de ese dominio (c negativo, o c mayor que `int.MaxValue − 2`), esta spec no garantiza nada. Solo se llega ahí editando PlayerPrefs a mano o tras unos 2 100 millones de partidos. Hoy `PickStyle` ya desborda `StyleCounter++` en `int.MaxValue` (`RallyDirector.cs:163`), y esta función no lo toca.

**Reserva.** El número se reserva **al primer toque, sea cual sea el resultado del envío**: la hoja se mostró, se canceló, se copió o se omitió (en el Editor o en batch sin reemplazo de `ChallengeShare.Copy`). El juego no puede saber si el mensaje se mandó (§1.3).

**Lo que no cambia.**

- El texto se arma una vez por tarjeta. Si el jugador vuelve a tocar, se envía el mismo texto y no se reserva otro número.
- Devolver no cambia `rally.StyleCounter`, `rally.RandomStyles`, `rally.MatchSeed`, `FirstRunFlow.MatchNumber` ni el texto de «Retar a un amigo» (`RallyHud.ChallengeShareText`), que sigue con N si N cabe en el formato y sin semilla si no (§1.5).
- **Sin toque no hay reserva.** Si se abandona el partido (sin tarjeta) o se sale de la tarjeta sin tocar, la clave queda en su valor posterior al inicio del reto.

**Qué significa «nueva».** M es distinta de la semilla **del partido que se responde** (N). No es única en toda la cadena: los contadores de dos teléfonos pueden volver a una semilla anterior. Por ejemplo, A reta con 4, B devuelve con 3, A devuelve con 5 y B devuelve con 4.

**Consecuencia que Rafael debe conocer.** El objetivo se logró con la semilla N y el amigo juega con M, así que enfrenta otras tiradas del rival. La promesa del Reto original, «el amigo enfrenta las mismas tiradas» (informe del Reto, §2), no se cumple en la devolución: la comparación pasa a ser «mismo rival y mismo nivel, distinta suerte». Quien quiera la misma semilla tiene «Retar a un amigo» en la misma tarjeta, siempre que N ≤ 32 767; si no, ese botón comparte sin semilla, como hoy (§1.5). El informe del Reto ya reconoce que el partido no se repite igual, porque los golpes de cada jugador son distintos.

### 3.3 Cómo se comparte

Igual que hoy: `ChallengeShare.Send(texto)`.

- En iOS, la hoja nativa.
- Si no se puede presentar, o si la anterior se está cerrando, el portapapeles y «Copiado. Pégalo en WhatsApp» durante 2,5 s (`RallyHud.ChallengeCopiedSeconds`, decidido en #208/#211).
- Si se cancela la hoja, no hay aviso y la tarjeta sigue igual. Un nuevo toque, con la hoja ya cerrada, la abre con el mismo texto.

El amigo pega el mensaje en «Aceptar reto», como hoy. Del lado de quien recibe no cambia nada, y puede volver a devolver (P5(a)).

### 3.4 Textos (P4)

En español neutro, con «tú», y en inglés. Las claves son propuestas y no existen hoy. La marca sale de `GameBrand.Title` («Squash Titans»), como en `challenge.text.*`.

| Clave propuesta | Español | Inglés |
|---|---|---|
| `result.challengeReturn` (botón) | Devolver el reto | Challenge back |
| `challenge.return.won` | Te devuelvo el reto en Squash Titans contra el {4} ({5}). Tú: {0}–{1}. Yo: {2}–{3}. Te gané; te toca a ti. Código: {6} | I'm sending you a new challenge in Squash Titans against the {4} ({5}). You: {0}–{1}. Me: {2}–{3}. I beat your score; your turn. Code: {6} |
| `challenge.return.lost` | Te devuelvo el reto en Squash Titans contra el {4} ({5}). Tú: {0}–{1}. Yo: {2}–{3}. Me ganaste; juguemos otra. Código: {6} | I'm sending you a new challenge in Squash Titans against the {4} ({5}). You: {0}–{1}. Me: {2}–{3}. You beat me; let's go again. Code: {6} |
| `challenge.return.tied` | Te devuelvo el reto en Squash Titans contra el {4} ({5}). Tú: {0}–{1}. Yo: {2}–{3}. Empatamos; ¿puedes desempatar? Código: {6} | I'm sending you a new challenge in Squash Titans against the {4} ({5}). You: {0}–{1}. Me: {2}–{3}. We tied. Can you break the tie? Code: {6} |

Los parámetros:

- {0}–{1}: el marcador del código recibido, del amigo que retó.
- {2}–{3}: el marcador de quien devuelve.
- {4}: el estilo, con `RivalStyle.DisplayName` (Fondista, Definidor o Completo; en inglés Retriever, Attacker o All-round).
- {5}: el nivel, con `CareerLadder.LevelName`.
- {6}: el código.

La variante sale de `ChallengeCode.Compare` del código recibido contra el marcador propio, el mismo criterio de la línea de comparación. El mensaje **no** menciona que cambian las tiradas (P4(b)).

El código va **al final** porque `TryDecode` toma la última palabra válida. Algunas palabras del mensaje tienen 8 letras del alfabeto, como «Attacker»; quedan antes del código y no lo afectan.

**Ejemplos copiables.** El amigo retó con 7–4 contra el Fondista en Media, y M es 13.

Los códigos se calcularon fuera del repo con una réplica del algoritmo de `ChallengeCode`. La réplica reproduce el `32Y8SZXS` de los tests existentes, y el `HGZFCU9U` coincide con el del informe del Reto para 7–4 y el partido 13. Los tests deben obtener los códigos de `Encode()`.

- Quien devuelve hace 7–2 y gana el reto: «Te devuelvo el reto en Squash Titans contra el Fondista (Media). Tú: 7–4. Yo: 7–2. Te gané; te toca a ti. Código: 3EV9HPEU». El amigo ve en su próxima tarjeta «Tu amigo: 7–2. Tú: …».
- Hace 5–7 y pierde el reto: «Te devuelvo el reto en Squash Titans contra el Fondista (Media). Tú: 7–4. Yo: 5–7. Me ganaste; juguemos otra. Código: Y28C9MGM».
- Hace 7–4 y empata: «Te devuelvo el reto en Squash Titans contra el Fondista (Media). Tú: 7–4. Yo: 7–4. Empatamos; ¿puedes desempatar? Código: HGZFCU9U».
- Ejemplo de desempate de `Compare`: un 8–6 supera a un 9–7. La diferencia es +2 en los dos, y 8–6 recibió menos puntos.

### 3.5 Casos borde

| Caso | Comportamiento |
|---|---|
| Reto ganado, perdido o empatado | Se ofrece en los tres casos (P2(a)), con el texto de la variante que corresponda. |
| Partido perdido, reto ganado (5–7 contra un 4–7) | Manda `Compare`, no el ganador del partido: va el texto `won`. |
| Reto recibido sin semilla | N es el número que ya se consumió al iniciar, y c = N+1. M = c mod 32 768, que nunca es igual a N, y la clave queda en c+1. Por ejemplo, con N = 41: M = 42 y clave 43. Con N = 32 767: c = 32 768, M = 0 y clave 32 769. Con N = 40 000: M = 7 233 y clave 40 002; «Retar a un amigo» comparte sin semilla (§1.5). |
| c = 32 767 y N ≠ 32 767 | M = 32 767. La clave queda en 32 768. |
| c = 32 767 y N = 32 767 | M = 0 (paso 2). La clave queda en 32 769. |
| c = 32 768 | M = 0 y la clave queda en 32 769; si N = 0, M = 1 y la clave queda en 32 770. Siempre con semilla (P7(a)). |
| c > 32 768 y c mod 32 768 == N | Paso 2: M = (c+1) mod 32 768 y la clave queda en c+2. Por ejemplo, c = 32 773 y N = 5 dan M = 6 y clave 32 775. |
| c fuera de 0..2 147 483 645 | Fuera del dominio contemplado (§3.2). |
| Abandonar a mitad del partido (pausa y menú) | No hay tarjeta ni reserva. La clave queda en su valor posterior al inicio del reto: igual que antes con semilla, más uno sin semilla. El reto se pierde, como hoy (`OpenMenu`, `EndFixedLevelMatch`). |
| Salir de la tarjeta sin tocar «Devolver» | Sin reserva. La clave queda en su valor posterior al inicio del reto. |
| Compartir cancelado | El número ya quedó reservado. Un nuevo toque, con la hoja cerrada, la abre con el mismo texto y no reserva otro. |
| Hoja no disponible o cerrándose | Portapapeles y «Copiado», como hoy. El número queda reservado. |
| Editor o batch sin reemplazo de `Copy` | El envío se omite y no hay aviso, pero el número queda reservado. |
| «Revancha» dentro del reto | Se mantienen el reto, la semilla N y la línea. La tarjeta de la revancha ofrece «Devolver» con el marcador de la revancha, y su primer toque reserva un M nuevo, distinto del reservado en la tarjeta anterior. |
| Cadena de devoluciones | Cada devolución es un código normal. Quien la recibe puede devolverla a su vez, sin límite (P5(a)). La cadena no se registra. |
| Marcador extendido (por ejemplo, 32–30) | Código de 20 caracteres, sin marca de versión, como hoy. |
| Idioma | El texto sale en el idioma activo cuando se arma. Ajustes no se puede abrir desde la tarjeta. |

## 4. Superficie de código prevista (orientativa, sin código)

- `Core/Rally/ChallengeCode.cs`: armar el texto de devolución a partir del código recibido y del código devuelto. Conviene que la regla de M sea una función pura en Core, para probarla en EditMode. El formato, `Encode`, `TryDecode` y `Compare` no cambian.
- `Core/Localization/LocStrings.cs`: las 4 claves de §3.4.
- `Runtime/Menu/FirstRunFlow.cs`: el texto de devolución con las mismas condiciones que `ChallengeLine`, y la lectura de c, la elección de M y la reserva al primer toque.
- `Runtime/Rally/RallyHud.Challenge.cs`: el botón, una lectura para tests análoga a `ChallengeShareText` y el envío por `ChallengeShare.Send`.
- `Runtime/Resources/Visual/Hud.uss`: los dos botones a la mitad del ancho en la fila del reto (P3(a)).

`RallyDirector`, `ChallengeShare` y el plugin de iOS no se tocan.

## 5. Qué se prueba sin iPhone y qué necesita iPhone

- **Sin iPhone (EditMode):** textos y variantes, que el mensaje se pueda decodificar, el contenido del código devuelto, la compatibilidad de formato, la regla de M en los bordes y las claves bilingües.
- **Sin iPhone (PlayMode):** cuándo aparece el botón, el contador antes y después del toque (valor y existencia de la clave), la estabilidad ante varios toques, el ida y vuelta completo con una nueva devolución, la revancha, el abandono, el respaldo de copiar con `ChallengeShare.Copy`, la métrica y el layout en los seis teléfonos simulados, en español y en inglés.
- **Con iPhone:** la hoja nativa con el texto de devolución, el ciclo de cancelar y volver a tocar con la hoja cerrada, el envío real por WhatsApp o Mensajes, pegar en «Aceptar reto» y la lectura de los botones en el iPhone de Rafael (16 Pro). Un SE físico se usa solo si hay uno disponible; si no, vale la simulación de C12 (C18). Esto sigue pendiente también para el Reto base (roadmap, «Ver en el iPhone lo que falta»).

## 6. Reglas de AGENTS.md que aplican

- **TDD (§3):** RED válido por aserción, guardado antes de implementar, y luego GREEN con `scripts/test.sh editmode|playmode`. No se declara éxito con cero tests, XML viejo ni errores CS. `NotEvaluated`, cancelado o incompleto nunca cuenta como aprobado.
- **Lo que no se modifica para hacer pasar (§3):** tests existentes (en especial los de §1.6), la spec, los escenarios, los umbrales y los criterios. Ante un defecto o una sorpresa, se registra y se detiene (§2).
- **Zonas que no se tocan (§3, §4 y §5):** la física general, el timing, el margen de 25 ms, `BallSimulationHost`, `DefaultPreset.json`, los Defaults `207da8f2c636`, la SimulationKey `166a96e319c7`, los RallyParams (`188e3c238238`) ni ningún hash de §5.
- **Unity (§3):** un solo Unity a la vez, con el lock `/Users/rafaallendes/sc-unity.lock`.
- **Scripts (§3):** no se tocan `scripts/*.sh` ni `scripts/device.env`, y este último no se versiona.
- **Textos (§3):** bilingües, con español e inglés en cada clave. Código, identificadores y commits en inglés; documentación en español.
- **Implementación:** solo tras la aprobación literal de Rafael de §7 y §9. Según AGENTS §2, con Codex de nuevo disponible:
  - Si implementa Codex, la revisión de Claude (Opus) es independiente.
  - Si implementa un subagente de Claude, que usa Sonnet, la revisión de Claude **no es independiente**, se declara, y Codex hace la revisión cruzada en solo lectura.
- **Fusión (§2):** con las puertas completas sobre el head exacto, integrado con `main`: EditMode, PlayMode y `check-release`. AutoQA no aplica, salvo que el cambio toque timing, gesto o contrato. Las builds y su envío a TestFlight siguen §8.

## 7. Criterios de aceptación

Los marcados **[E]** se prueban en EditMode, **[P]** en PlayMode y **[i]** en el iPhone. Todos los [E] y [P] van en tests nuevos; los existentes no se tocan. Cada criterio indica la decisión de §9 de la que depende; la tabla de §9.1 dice cómo cambia con otra opción.

- **C1 [E] (P4)** Para las tres variantes (ganado, perdido y empatado según `Compare`), los dos idiomas, los tres estilos y los tres niveles, el texto de devolución es exactamente el aprobado en P4 con sus parámetros. El código va al final.
- **C2 [E] (P4)** `ChallengeCode.TryDecode` del mensaje entero devuelve el código devuelto en todas las combinaciones de C1, incluido un marcador extendido (por ejemplo, 32–30).
- **C3 [E] (P1, P5, P7)** El código devuelto:
  - tiene el nivel y el estilo del código recibido, el marcador de quien devuelve y `MatchNumber == M`, con M en 0..32767 y `Seeded`;
  - está en el formato actual: compacto con versión 1 si los marcadores caben, o extendido si no;
  - lo acepta el `TryDecode` actual de `main` sin cambios de formato.
- **C4 [E/P] (P1, P7)** Regla de M (§3.2), en el dominio 0 ≤ c ≤ 2 147 483 645.
  - **[E] El cálculo.** Con una función pura de Core que recibe c y N y devuelve M y el valor nuevo de la clave, se comprueban en cada caso el M devuelto, el valor nuevo de la clave y que M ≠ N:
    - (a) c < 32 768 y c ≠ N: M = c, y la clave queda en c+1.
    - (b) c == N y c+1 ≤ 32 767 (sin vuelta): M = c+1, y la clave queda en c+2.
    - (c) c = 32 767 y N ≠ 32 767: M = 32 767, y la clave queda en 32 768.
    - (d) c = 32 767 y N = 32 767: M = 0, y la clave queda en 32 769.
    - (e) c = 32 768 y N ≠ 0: M = 0, y la clave queda en 32 769. Con c = 32 768 y N = 0: M = 1, y la clave queda en 32 770.
    - (f) Reto recibido sin semilla, con N = c−1: M = c mod 32 768, y la clave queda en c+1. Se comprueba con N = 41 (M = 42, clave 43), N = 32 767 (M = 0, clave 32 769) y N = 40 000 (M = 7 233, clave 40 002).
    - (g) En todos los casos, M está en 0..32 767, y el código creado con `TryCreate` y M lleva semilla.
    - (h) c > 32 768 y c mod 32 768 == N: M = (c+1) mod 32 768, y la clave queda en c+2. Se comprueba con c = 32 773 y N = 5 (M = 6, clave 32 775).
    - (i) Extremo del dominio: c = 2 147 483 645 y N = 32 765 dan M = 32 766 y clave 2 147 483 647. Ni M ni la clave son negativos.
  - **[P] La persistencia.** En una tarjeta real, tras el primer toque, el código compartido lleva M, y `sc.firstRun.rivalMatches` existe y vale el valor nuevo que da el cálculo. Se comprueba en los casos (a), (d) y (f) con N = 32 767, fijando la clave antes del partido. El resto del contador (antes del toque, toques repetidos, envío omitido) está en C7.
- **C5 [P] (P2)** «Devolver el reto» (`match-result-challenge-return`) aparece en la tarjeta si y solo si aparece `match-result-challenge-line`. Se comprueba con un reto ganado, uno perdido y uno empatado según `Compare`, incluido un partido perdido con el reto ganado. No aparece tras Jugar, una etapa, la Demo o el piloto automático, el «Partido» DEV ni una tanda.
- **C6 [P]** En la tarjeta de un reto con N ≤ 32 767 (con N mayor, «Retar a un amigo» comparte sin semilla, como hoy; §1.5):
  - «Retar a un amigo» comparte la semilla N, antes y después de tocar «Devolver».
  - Tocar «Devolver» no cambia `rally.MatchSeed`, `rally.StyleCounter`, `rally.RandomStyles` ni `FirstRunFlow.MatchNumber`.
  - Los tests existentes de `ZChallengeTests`, `ChallengeCodeTests` y `ChallengeShareTests` pasan sin modificarse.
- **C7 [P] (P1)** Contador, comprobando el valor y la existencia de la clave en cada paso:
  - (a) Antes del toque, la clave está como la dejó el inicio del reto: igual que antes, con semilla (incluido el caso sin clave en una instalación nueva); más uno, sin semilla.
  - (b) Tras el primer toque, la clave existe con el valor de C4.
  - (c) Otros toques en la misma tarjeta envían el mismo texto y no cambian la clave.
  - (d) La reserva ocurre también cuando el envío se omite (Editor sin reemplazo de `Copy`).
- **C8 [P] (P1, P2, P5, P7)** Ida y vuelta completo:
  1. El amigo A reta con un código con semilla N y la persona B lo juega.
  2. B toca «Devolver», y el texto capturado con `ChallengeShare.Copy` se pega en «Aceptar reto».
  3. `ChallengePlaying` es igual al código devuelto, `rally.Level` y `rally.Style` coinciden, y `MatchSeed` sale de M y es distinto del de N.
  4. Al terminar, la línea muestra «Tu amigo:» con el marcador de B.
  5. Esa tarjeta vuelve a ofrecer «Devolver», y su toque produce un M′ ≠ M que se puede aceptar de nuevo.
- **C9 [P] (P1, P2, P7)** Revancha:
  1. En la tarjeta 1 de un reto se toca «Devolver» y se comparte, con M1 capturado.
  2. «Revancha» mantiene la semilla N y la línea.
  3. En la tarjeta 2 se toca «Devolver» y se comparte, con M2 capturado.
  4. M2 ≠ M1 (M2 es el siguiente del contador según C4), y el texto 2 lleva el marcador de la revancha.

  Los dos toques de prueba parten de contadores dentro del dominio de §3.2 (0 ≤ c ≤ 2 147 483 645).
- **C10 [P]** Sin toque no cambia nada, comparando la clave (valor y existencia) contra su valor **posterior al inicio del reto**:
  - (a) Si se abandona a mitad del partido de reto, con y sin semilla, no hay tarjeta y la clave queda igual.
  - (b) Si se sale de la tarjeta sin tocar, también queda igual.
  - (c) En los dos casos, el siguiente Jugar usa el contador propio, como hoy.
- **C11 [P]** Respaldo:
  - Con `ChallengeShare.Copy` reemplazado, «Copiado. Pégalo en WhatsApp» aparece durante `ChallengeCopiedSeconds` y luego se oculta.
  - En el Editor sin reemplazo, el envío se omite y no hay aviso, igual que en `ShareInEditorWithoutCopyOverride_DoesNotShowCopiedNotice`. La reserva sí ocurre (C7(d)).
- **C12 [P] (P3, P4)** Layout: en los seis teléfonos simulados, en español y en inglés, con la tarjeta de reto más cargada (la del test `FullResultAndCopyNotice_FitEveryPhone` más el botón nuevo):
  - los dos botones están en `match-result-challenge-row`, con «Devolver el reto» primero y el mismo ancho cada uno;
  - sus textos aprobados en P4 se leen en una línea, sin recortes;
  - la tarjeta cabe bajo el encabezado;
  - el aviso «Copiado» no se recorta.
- **C13 [P]** El toque registra `result` / `match-result-challenge-return` por la ruta existente (`RallyHud.Add`), sin otros eventos nuevos.
- **C14 [E] (P4)** Las 4 claves nuevas existen en español y en inglés, con los textos aprobados en P4.
- **C15 [puertas]** Sobre el head exacto, integrado con `main`: EditMode y PlayMode completos en verde, y `check-release` OK. No cambian los hashes de §5, `DefaultPreset.json` ni las zonas de §4.
- **C16 [i] (P4)** En el iPhone:
  1. «Devolver el reto» abre la hoja nativa con el texto de devolución.
  2. Se cancela la hoja y, **cuando ya terminó de cerrarse**, se vuelve a tocar: la hoja se abre otra vez con el mismo texto y sin aviso de «Copiado».

  Un toque durante el cierre puede copiar el texto y mostrar el aviso (`SquashChallengeShare.mm:10-11`). Es el comportamiento de #211, no un fallo.
- **C17 [i]** Se envía por WhatsApp o Mensajes, se pega el mensaje entero en «Aceptar reto» (en otro teléfono o en el mismo) y el partido arranca. La tarjeta muestra «Tu amigo:» con el marcador devuelto.
- **C18 [i] (P3, P4)** En el iPhone de Rafael (16 Pro), en español y en inglés, los dos botones del reto se leen enteros en la ubicación de P3. La verificación en un SE físico queda sujeta a que haya uno disponible; si no lo hay, vale la simulación de C12.

## 8. Fuera de los criterios

Hay un caso que no se exige, pero que se gana sin trabajo extra: que una build anterior, como la 2018, acepte un código devuelto. C3 ya lo garantiza, porque el formato no cambia.

## 9. Decisiones de producto

- **P1. De dónde sale la semilla nueva.**
  - (a) **Del contador propio** de quien devuelve, distinta de N (§3.2).

  **Recomendación: (a).** Reutiliza el mecanismo del contador y no agrega fórmulas.

  *Descartadas:*
  - (b), la misma N. Contradice el encargo («con semilla nueva») y duplica lo que ya hace «Retar a un amigo» en la misma tarjeta.
  - (c), una fórmula fija de N, sin tocar el contador (descartada en r2). La «Revancha» conserva N (§1.2), así que la fórmula da el mismo M en las dos tarjetas y no cumple C9. Agregar el marcador tampoco basta: dos tarjetas con el mismo resultado darían el mismo M. Para cumplir C9 haría falta un estado guardado que cambie en cada devolución, y eso es otra vez un contador en PlayerPrefs, sin ventaja sobre la (a).
- **P2. Cuándo se ofrece.**
  - (a) Siempre en la tarjeta de un reto, haya ganado, perdido o empatado quien devuelve.
  - (b) Solo si ganó o empató el reto según `Compare`.

  **Recomendación: (a).** Mantiene viva la conversación entre amigos y no esconde el botón con una regla que el jugador no ve.
- **P3. Dónde va el botón.**
  - (a) En la fila del reto, junto a «Retar a un amigo», cada uno con la mitad del ancho y «Devolver el reto» primero.
  - (b) En una fila propia, bajo «Retar a un amigo».

  **Recomendación: (a).** No agrega altura en el SE. Si en la fase RED los textos no caben en una línea a la mitad del ancho, se detiene y se informa; no se reduce la letra ni se cambia C12.

  *Descartada:* (c), reemplazar a «Retar a un amigo» en la tarjeta de un reto. Rompería tests existentes (§1.6).
- **P4. Textos.**
  - (a) Aprobar los textos de §3.4. La alternativa para el botón en inglés es «Send it back».
  - (b) Que el mensaje **no** mencione que el rival tendrá otras tiradas. La alternativa es agregar una frase como «Con otro sorteo del rival.» / «With a new rival draw.».

  **Recomendación: los textos de §3.4, sin la mención.** Esa frase es jerga para el jugador y alarga el mensaje.
- **P5. Límite de la cadena de devoluciones.**
  - (a) Sin límite: quien recibe una devolución puede devolverla a su vez.

  **Recomendación: (a).**

  *Descartada:* (b), con un límite. Exige un campo nuevo en el código, una versión 2 del formato, que las builds 1954 y 2018 no aceptarían, y contradice C3 y §2.
- **P6. En qué build entra.** Situación actual (roadmap, «TestFlight»):
  - La 1954 está en revisión beta.
  - La 2018 ya está subida, y entrará al grupo «Probadores externos» cuando Apple apruebe la 1954.
  - Apple admite una sola build de la versión 0.1.0 en revisión beta a la vez.

  Hay dos cosas distintas que decidir: la build interna (grupo «Equipo») y la build externa (grupo «Probadores externos»). Las opciones:
  - (a) Build interna con la función en cuanto se fusione. Los externos la reciben en la primera build **posterior a la 2018**, sin alterar la secuencia 1954 → 2018.
  - (b) Reemplazar a la 2018 por una build con la función como primera actualización externa.
  - (c) No construirla hasta tener los primeros comentarios externos de la 1954 y la 2018.

  **Recomendación: (a).** No toca lo que ya está en revisión. Subir builds y enviarlas a la revisión beta sigue siendo decisión de Rafael (AGENTS §7).
- **P7. Qué pasa si el contador no da una semilla representable:** c mayor que 32 767, o c+1 mayor que 32 767 cuando hay que saltar N. El c+1 solo se considera en ese salto (paso 2 de §3.2).
  - (a) **Envolver:** M = c mod 32 768, saltando N (§3.2). Siempre hay semilla y siempre es distinta de N. Cubre solo el dominio de §3.2 (0 ≤ c ≤ 2 147 483 645).

  **Recomendación: (a).** Cumple «semilla nueva» en todos los casos de ese dominio y es solo un paso de la regla. 32 768 es el límite que ya tiene el formato, no un valor nuevo.

  *Fuera del alcance de esta spec (desde r2):*
  - (b), mandar el código sin semilla, como hace hoy `TryCreate`. Contradice «con semilla nueva»: el receptor juega con su propio contador, que puede ser N, y si el reto recibido no tenía semilla y los marcadores coinciden, el código devuelto es **idéntico** al recibido. Además, C9 no podría exigir dos semillas distintas si las dos devoluciones salen sin semilla.
  - (c), no ofrecer «Devolver» sin semilla representable. Con la reserva al primer toque, una tarjeta puede ofrecerlo y la siguiente no. Por ejemplo, con c = 32 766 y N = 32 767, la tarjeta 1 reserva 32 766 y la revancha encuentra 32 767 ocupado por N.

  Si Rafael prefiere una de las dos, hace falta otra ronda de la spec, que resuelva antes de aprobarla sus efectos sobre C3, C4, C5, C7, C8, C9 y C11.

No hay valores numéricos nuevos. Los que se usan ya están decididos en el repo: 2,5 s del aviso (`ChallengeCopiedSeconds`, #208), 15 bits y 32 767 para el número de partido, y el objetivo 7 con diferencia 2 (`RallyParams`).

### 9.1 Qué criterios dependen de cada decisión

| Decisión (recomendación) | Criterios que la suponen | Si Rafael elige otra opción |
|---|---|---|
| P1(a) | C3, C4, C7, C8, C9 | No hay otra opción vigente: (b) y (c) están descartadas (§9, P1). |
| P2(a) | C5, C8 (paso 5), C9 | (b): C5 comprueba que el botón aparece con el reto ganado o empatado y que **no** aparece con el reto perdido. En C8, el partido del paso 4 tiene que ganar o empatar la devolución para que el paso 5 ofrezca «Devolver». C9 se prueba con dos tarjetas que ganan o empatan el reto. |
| P3(a) | C12, C18 | (b): C12 comprueba una fila propia bajo «Retar a un amigo», con la tarjeta más cargada dentro de la pantalla en los seis teléfonos. |
| P4 | C1, C2, C12, C14, C16, C18 | Se usan los textos aprobados. Con la mención de P4(b), C1 incluye esa frase. |
| P5(a) | C3, C8 (paso 5) | Las opciones con límite están descartadas (formato). |
| P6 | Ninguno | Solo cambia cuándo se verifican C16–C18. |
| P7(a) | C3, C4 (c–i), C8, C9 | No hay otra opción dentro de esta spec: (b) y (c) quedan fuera del alcance (§9, P7). Elegirlas exige otra ronda que resuelva antes sus efectos sobre C3, C4, C5, C7, C8, C9 y C11. |

## 10. Preguntas abiertas

1. **El roadmap.** Al aprobarse esta spec, `docs/roadmap.md` debe sacar «Devolver el reto» de la cola de «Después de TestFlight». Eso queda para la PR de implementación o para una de documentación.
2. **AGENTS §6.** Todavía dice «Sin Codex desde el 13 dic». La autorización de Rafael de las 17:51, según el brief de revisión, debe constar ahí con su texto literal. Eso queda fuera de esta spec.

## 11. Aprobación

**Aprobada.** Rafael aprobó la spec el 15 dic 2026, en su respuesta a la tarjeta de pregunta de SC-Lead. Texto literal de su respuesta: «Sí, apruebo C1–C18 y P1–P7 tal como están».

SC-Lead la transmitió a las 18:50 (hora de Chile) con estas palabras: «Sí, apruebo C1–C18 y P1–P7 de Devolver el reto tal como están».

Efecto:
- Quedan aprobados los criterios C1–C18 y las decisiones P1–P7, con las recomendaciones de §9 y la aclaración de Codex r3 (§12.2).
- Parten la fase RED y la implementación.
- Consta en el [registro](../../reviews/2026-11-18-po-approvals.md). Una decisión que Rafael delegue después se registrará como **DELEGADA a** quien la tome.

## 12. Correcciones de la revisión Codex r1

Codex revisó `4baf992d` con el veredicto **CAMBIOS SOLICITADOS**. Todos los hallazgos se aceptaron, tras comprobarlos en el código.

| Hallazgo | Corrección |
|---|---|
| 1 (bloqueante): contador fuera de rango | P7 nueva, con la recomendación de envolver. El dominio de M es 0..32767. Los bordes 32 767, igualdad en 32 767, 32 768 y el reto sin semilla quedan en C4 (c–g). C3 y C8 quedan alineados. |
| 2 (bloqueante): criterios atados a recomendaciones | Cada criterio indica su decisión, y la tabla de §9.1 dice cómo cambia. P1(b), P3(c) y P5(b) pasan a descartadas, con su motivo. C5 cubre ganado, perdido y empatado. C12 cubre la ubicación. C1, C12, C14 y C18 usan los textos de P4. C8 exige poder volver a devolver. |
| 3 (bloqueante): momento del contador | §3.2 fija c al primer toque. La reserva ocurre aunque el envío se omita. Sin toque no hay reserva. C6, C7, C9, C10 y C11 se ajustaron; C10 compara contra el valor posterior al inicio del reto (`FirstRunFlow.cs:997`). |
| 4 (menor): precisiones | Expresión exacta de `PickStyle`. `challengePlaying` es de `FirstRunFlow`. La marca de versión existe solo en el formato compacto. «Nueva» significa distinta de la semilla del partido que se responde, con el ejemplo de reciclaje 4 → 3 → 5 → 4. |
| 5 (menor): textos y verificación en iPhone | Textos en inglés corregidos. Los ejemplos llevan códigos reales (`3EV9HPEU`, `Y28C9MGM`, `HGZFCU9U`), verificados con la réplica. C16 exige que la hoja haya terminado de cerrarse. §5 quedó alineada con C18. |
| 6 (menor): P6 y configuración local | P6 distingue la build interna de la externa. La mención de las tiradas pasa a P4(b). §2 deja explícito que el tipo de jugador, la cancha y el saque usan la configuración local. |
| 7 (menor): uso de Codex | Encabezado y §6 actualizados, y la revisión cruzada registrada. |

### 12.1 Correcciones de la revisión Codex r2

Codex revisó `896f40cb` con el veredicto **CAMBIOS SOLICITADOS** ([comentario de la PR #235](https://github.com/rafaallendes-boop/squash-clash/pull/235#issuecomment-7749975914)). Los tres hallazgos se aceptaron, tras comprobarlos en el código (`ChallengeCode.cs:19,33-39`, `FirstRunFlow.cs:479-483,970-997`, `RallyDirector.cs:77,161-165`). Ninguna corrección cambia la intención de la spec ni sus recomendaciones.

| Hallazgo | Corrección |
|---|---|
| 1 (bloqueante): C4 incoherente en c = N = 32 767 y reto sin semilla | El paso 2 de §3.2 se calcula como (M+1) mod 32 768 y solo considera c+1 al saltar N. Se agrega la tabla de ejemplos. C4(b) se limita a c+1 ≤ 32 767. C4(c) y (e) fijan la clave, y C4(f) fija M = c mod 32 768 y la clave c+1, con tres valores de N. Nuevo C4(h) para c > 32 768 con c mod 32 768 == N. C4 separa el cálculo [E] de la persistencia [P]. §3.5 usa el módulo para el reto sin semilla. P7 precisa cuándo se considera c+1. |
| 2 (bloqueante): §9.1 permitía opciones incompatibles | P2(a) también condiciona C8 (paso 5), que indica cómo se prueba con P2(b). C8 y C9 citan las decisiones de las que dependen. P1(c) pasa a descartada: con la revancha da el mismo M, y cumplir C9 exigiría otro contador guardado. P7(b) y P7(c) quedan fuera del alcance; elegirlas exige otra ronda que resuelva antes sus efectos sobre C3, C4, C5, C7, C8, C9 y C11. |
| 3 (menor): garantías sin acotar | §1.5, §3.1, §3.2 y C6 acotan la garantía de «Retar a un amigo» a N ≤ 32 767; con N mayor comparte sin semilla, como hoy. §3.2 fija el dominio 0 ≤ c ≤ 2 147 483 645, en el que el contador nunca retrocede y no hay números negativos. Nuevo C4(i) con el extremo del dominio. El desbordamiento que ya existe en `StyleCounter++` (`RallyDirector.cs:163`) queda fuera. |

### 12.2 Aclaración de la revisión Codex r3 y registro de la aprobación

Codex revisó `978aa029` con el veredicto **APROBADO CON OBSERVACIONES** ([comentario de la PR #235](https://github.com/rafaallendes-boop/squash-clash/pull/235#issuecomment-7750212855)). Dio por resueltos los tres hallazgos de r2 y dejó uno nuevo, menor, que se aplica tal cual. No cambia la intención de la spec, sus recomendaciones ni el resto de los criterios.

| Hallazgo | Corrección |
|---|---|
| 1 (menor): P7(a) prometía una semilla «en todos los casos», y C9 pide dos devoluciones seguidas. Si la primera partiera del extremo de C4(i), guardaría `int.MaxValue` y la segunda quedaría fuera del dominio de §3.2. | P7(a) cubre solo el dominio de §3.2 (0 ≤ c ≤ 2 147 483 645). C9 fija que sus dos toques de prueba parten de contadores dentro de ese dominio. |

**Registro de la aprobación.** El encabezado y §11 registran la aprobación literal de Rafael del 15 dic 2026, transmitida por SC-Lead a las 18:50 (hora de Chile). También consta en el [registro](../../reviews/2026-11-18-po-approvals.md).
