# RAL-212 · Compartir el «Mejor punto» en vertical 9:16

21 dic 2026 · base `main` `f269273a` · rama `rafaallendes-boop/feat/best-point-vertical-share`. Fase 1: arquitectura, spec y diseño visual, de Claude (`claude-opus-5-6`) con `/frontend-design`. La fase 2 la implementa `claude-sonnet-5-6` con TDD, así que una revisión de Claude no es independiente (AGENTS §2). Las decisiones de este documento son **DELEGADAS a Claude** dentro del encargo, y Rafael puede cambiarlas.

Rutas: `R/` = `Assets/SquashClash/Runtime/`, `C/` = `Assets/SquashClash/Core/`, `T/` = `Assets/SquashClash/Tests/`, `N/` = `Assets/Plugins/iOS/`.

## 1. Resumen

Al terminar un partido, la píldora del «Mejor punto» ofrece un segundo botón: **«Compartir video»**. El juego dibuja la repetición en 1080×1920 fuera de pantalla, con las cámaras de RAL-210 y la gráfica de Squash Titans. La codifica en un `.mp4` temporal y la entrega a la hoja nativa de iOS.

| Decisión | Elegido |
|---|---|
| Formato | 1080×1920, 30 cuadros por segundo, H.264, 8 Mbps, sin audio (§10, D1) |
| Duración | Como mucho 24,1 s: 20 s de punto, 2,5 s que agrega la cámara lenta y 1,6 s de cierre |
| Captura | Un cuadro del clip por cada cuadro del juego, con la cámara de la repetición apuntada a una `RenderTexture` |
| Codificación | `AVAssetWriter` en un plugin propio. Sin ReplayKit, sin Fotos, sin SDK |
| Salida | `UIActivityViewController` con **solo el video**. El texto sugerido se copia con su propio botón |
| Permisos y privacidad | Ningún permiso nuevo. El manifiesto de privacidad no cambia |

**Sería un fracaso aunque funcione si** la pelota no se distingue después de la compresión, si la gráfica tapa la jugada, si el botón nuevo se confunde con «Compartir» (#258), o si al salir a mitad de la exportación la cancha queda rota.

## 2. Punto de partida

- `ReplayRecorder.Best` guarda los cuadros del punto elegido (hasta 40 s), y `Tally` dice cuál es: `HumanWon` o `LongestRally`.
- `ReplayPlayer` oculta las figuras vivas, monta un `ReplayStage` y lo mueve con `Head`. `ReplayLens` es dueña de `Replay camera` y deja la cámara de juego con `cullingMask = 0`.
- `ReplayDirector(clip, court, aspect)` ya acepta 9:16 y da la cámara de cada segundo grabado.
- `SquashChallengeShare.mm` (#258) presenta la hoja con `PresentShareSheet` y excluye «Guardar imagen», porque esa acción exige el permiso de Fotos. `StorePrepTests.IosShareSheet_ExcludesSavingToCameraRoll` lo fija.
- La píldora (`match-result-replay-row`) vive fuera de la tarjeta, en la franja libre bajo el encabezado (203 u o más en todos los teléfonos). «Puntos por lado» se coloca debajo de ella y la sigue.
- El proyecto usa espacio de color **Gamma**, URP sin MSAA y 60 cuadros por segundo. El mínimo es iOS 15 y la app es solo para iPhone en vertical.

### Qué no cambia

Física P2, `ShotSolver`, `DefaultPreset.json`, SimulationKey, `RallyParams`, timing, contrato de contacto, relojes, E1, IA y reglas. Tampoco cambian `ReplayRecorder`, `ReplayBuffer`, `ReplayPlan`, `ReplayDirector` ni `scripts/*`. Ningún hash de AGENTS §5 cambia. «Compartir» y «Retar a un amigo» conservan texto, lugar y comportamiento.

## 3. Alternativas consideradas

| Tema | Descartado | Por qué |
|---|---|---|
| Captura | ReplayKit | Pide confirmación al usuario, graba el HUD y depende del tamaño de la pantalla |
| Captura | `camera.Render()` varias veces por cuadro | La sombra de la pelota se coloca en `LateUpdate` y quedaría atrasada. También alarga los cuadros y calienta el teléfono |
| Paso a nativo | Textura Metal compartida con `CVMetalTextureCache` | Evita una copia, pero agrega punteros de GPU y sincronización que no se pueden probar sin iPhone. A 60 cuadros por segundo la copia son unos 0,5 GB/s |
| Resolución | 720×1280 | El marcador amarillo de la pelota mide ≈ 12 px a 1080 y ≈ 8 px a 720 (§4.2), antes de que cada app vuelva a comprimir. Reels trabaja a 1080 |
| Gráfica | Dibujarla en el plugin con CoreGraphics | No se vería ni se probaría en el editor, y duplicaría tipografías y colores |
| Hoja | Video y texto juntos | Varios desarrolladores informan que Instagram desaparece de la hoja si hay más de un elemento ([foro](https://developer.apple.com/forums/thread/670873), [foro](https://developer.apple.com/forums/thread/659326)). Son fuentes de terceros: se confirma en el iPhone (§9) |
| Instagram | Esquema `instagram-stories://` | Exige un App ID de Meta y `LSApplicationQueriesSchemes`, y solo sirve para una app |

## 4. Diseño visual del clip

### 4.1 Idea

**La etiqueta es un frontis en miniatura.** Arriba, la pared de grafito con el nombre del punto. Al pie, la chapa roja del *tin* con la marca pintada encima, igual que en la Show Court. El cierre es la misma chapa a todo el ancho. Ese es el único gesto fuerte: lo demás queda quieto para que se vea la pelota.

El amarillo de la pelota (`--dot`) **no se usa en la gráfica del clip**. Así, lo único amarillo que se mueve en pantalla es la pelota.

### 4.2 Encuadre 9:16

Se usa `ReplayDirector` con aspecto 0,5625, **sin cambiar cámaras ni cortes**. Para comprobarlo se portó su encuadre a Python y se corrieron 600 planos sintéticos (200 por ángulo, 2–5 s, con golpes pegados a la pared). Es un cálculo de geometría, no una captura del juego:

| Medida en 1080×1920 | Resultado |
|---|---|
| Punto más alto de la pelota, sin globos | y = 455 px desde arriba |
| Punto más alto con un globo profundo (cima de 5 a 5,9 m) | y = 339 px |
| Línea superior del frontis | Entre 443 y 701 px; mediana entre 455 y 495 según el ángulo |
| Pies de los jugadores, el caso más bajo | 76 % de la altura; mediana entre 64 % y 67 % |
| Pelota real de 4 cm: mínimo / percentil 10 / mediana | 2,8 / 4,2 / 5,5 px |
| Marcador de la pelota (`CobreBall`), tamaño mínimo | ≈ 12 px de amarillo, ≈ 16 px con el borde de tinta |

Conclusiones:

- La franja de 270 a 446 px está libre de jugadores en los tres ángulos, y también de pelota salvo en los globos. Ahí va la etiqueta.
- **Un globo profundo sí cruza la etiqueta**: en la simulación pasó en 345 de 600 planos con globo, durante 11 a 18 cuadros de media (≈ 0,5 s). Por eso **la pelota y su estela se dibujan por delante de la etiqueta**. Nunca se pierde de vista, y la etiqueta no tiene que moverse ni apagarse.
- **El tamaño de la pelota ya está resuelto.** `CobreBall` dibuja un marcador con un mínimo de 0,95 % de la altura del cuadro, por encima de los jugadores. A 1080×1920 da los ≈ 12 px de la tabla, así que no se escala nada.
- **Falta la estela.** La repetición de hoy no la tiene, y a 30 cuadros por segundo la pelota avanza el doble entre cuadros. El clip agrega una, solo como dibujo: no toca `aids.*` ni el búfer.
- La estela usa los colores y anchos de `BallTrailLook` y los 0,15 s grabados anteriores. Se corta si la pelota está oculta o si salta a más de 80 m/s entre dos cuadros (colocación del saque).

### 4.3 Zonas seguras

| Zona | Margen | Qué se pone |
|---|---|---|
| Arriba | 14 % = 269 px | Nada propio. Encabezado de Stories y Reels |
| Abajo | 35 % = 672 px | Ningún texto. Los pies de los jugadores pueden entrar |
| Lados | 6 % = 65 px | Ningún texto |

Los porcentajes (14 / 35 / 6) son los de Reels, los más exigentes. Vienen de guías de terceros que coinciden entre sí ([Strike Social](https://strikesocial.com/blog/meta-ad-specs/), [Lilach Bullock](https://www.lilachbullock.com/instagram-reels-safe-zone/)). No se pudo confirmar la cifra en una página de Meta, así que se comprueba en el iPhone (§9).

### 4.4 Etiqueta (de 0 s hasta el cierre)

```
 y=0    ┌────────────────────────────────┐
        │   (libre: interfaz de la app)  │
 y=270  │ ┌───────────────────────────┐  │
        │ │ MEJOR PUNTO               │  │  grafito, 126 px
        │ │ Punto 10 · 17 golpes      │  │
 y=396  │ ├───────────────────────────┤  │
        │ │Squash Titans·@squashtitans│  │  chapa roja, 50 px
 y=446  │ └───────────────────────────┘  │
        │        frontis y jugada        │
 y=1248 │ - - - - - - - - - - - - - - - -│
        │ (Reels: pie, botones y texto)  │
 y=1920 └────────────────────────────────┘
```

| Elemento | Medida y estilo (px del video) |
|---|---|
| Caja | x = 65, y = 270, alto 176. El ancho lo da el contenido, máximo 950. Esquinas rectas, sin borde ni sombra |
| Pared | `--ink` `#211c26` al 94 %. Relleno 10 / 28 / 8 / 24 |
| Título | Barlow Condensed ExtraBold Italic 72, `--plaster-card` `#fff3dc`. «MEJOR PUNTO» / «BEST POINT», o «RALLY MÁS LARGO» / «LONGEST RALLY» |
| Contexto | Rubik Regular 34, `--glass-soft` `#e0c8bf`. Texto de `replay.point` |
| Chapa | `--line` `#a53624`, alto 50. «Squash Titans · @squashtitans» en Rubik Bold 32, `#fff3dc` (contraste ≈ 6,0:1) |

- Está completa desde el primer cuadro, sin animación, porque ese cuadro es la miniatura en WhatsApp y en Stories.
- «Mejor punto» solo aparece si el jugador ganó ese punto. Si no ganó ninguno, dice «Rally más largo», igual que la píldora.
- **No lleva marcador.** `BestPoint` no guarda el tanteo de ese momento, y el resultado final ya lo comparte la tarjeta de #258.
- No lleva nombre de cámara, sello de cámara lenta ni barra de progreso. Dentro de la app ayudan; en un video ajeno son ruido.
- En la Show Court, la etiqueta tapa parte del letrero sobre el frontis. Se acepta: es la misma marca.

### 4.5 Cierre (1,6 s)

El último cuadro queda congelado y la gráfica pasa de la etiqueta al cierre con un fundido de 0,25 s. Es el único movimiento de la gráfica.

| Elemento | Medida y estilo |
|---|---|
| Velo | `#211c26` al 62 % sobre todo el cuadro |
| Chapa | x = 0, y = 640, 1080×210, `#a53624`. `GameBrand.Wordmark` en Barlow 160, `#fff3dc`, centrado, dentro de 950 px |
| Cuenta | y = 850, alto 92, `#211c26` al 94 %. «@squashtitans» en Rubik Bold 48, `#fff3dc` |

La maqueta de etiqueta y cierre se probó con las tipografías reales sobre las capturas 9:16 de RAL-210. Todos los textos caben y la etiqueta no toca a los jugadores.

## 5. Diseño de la interfaz

### 5.1 Disparador: la píldora crece a dos filas

```
┌───────────────────────────────────────┐
│ Mejor punto      Punto 10 · 17 golpes │
│ ┌────────────────┐┌─────────────────┐ │
│ │ Ver repetición ││ Compartir video │ │  46 u de alto, mitades iguales
│ └────────────────┘└─────────────────┘ │
└───────────────────────────────────────┘
```

- Los dos botones son de vidrio, sin botón primario: «Revancha» sigue siendo la acción principal de la pantalla.
- «Compartir» de la tarjeta comparte el resultado. «Compartir video», en la píldora, comparte el punto. Los distinguen el objeto y el lugar.
- Aparece y se habilita con las mismas condiciones que «Ver repetición» (`ReplayState`), y además si hay codificador disponible. Sin mejor punto no hay píldora, así que no hace falta un estado vacío.
- La píldora mide ≈ 83 u, y ≈ 127 u con aviso. Con «Puntos por lado» debajo llega a ≈ 159 u, dentro de las 203 u libres.
- La capa de la repetición no cambia. Al terminar o saltarla, vuelve la píldora con el botón a mano.

### 5.2 Capa de exportación (`match-clip`)

Ocupa el sitio de la tarjeta, bajo el encabezado y dentro del área segura, con fondo `--ink` opaco. **La vista previa es el propio clip mientras se dibuja**: muestra la misma `RenderTexture`, así que la espera sirve para ver el punto.

```
 Creando                              Listo
┌─────────────────────────┐          ┌─────────────────────────┐
│      ┌───────────┐      │          │      ┌───────────┐      │
│      │  clip en  │      │          │      │  cierre   │      │
│      │ 9:16 vivo │      │          │      │ del clip  │      │
│      └───────────┘      │          │      └───────────┘      │
│ Creando video      45 % │          │ «Mi mejor punto en …»   │
│ ▬▬▬▬▬▬▬▬▬───────────    │          │ [     Compartir video ] │
│ [       Cancelar      ] │          │ [Copiar texto] [Volver] │
└─────────────────────────┘          └─────────────────────────┘
```

- La vista previa toma el alto que sobra, con proporción 9:16 fija. En un SE mide unas 258 u de ancho mientras crea y menos en «Listo».
- Barra de 4 u: fondo `--glass-edge`, avance `--line-hover`. El porcentaje es de cuadros **aceptados por el codificador**. Llega a 99 % y pasa a «Listo» cuando el archivo está cerrado.
- En «Listo», «Compartir video» es el botón primario (`--dot`) y abre la hoja. Presentarla con un toque evita que salte sola si el jugador dejó de mirar.
- «Copiar texto» cambia a «Copiado» durante 2,5 s. No se escribe en el portapapeles sin que lo pidan.
- Cerrar la hoja vuelve a «Listo». «Volver» devuelve la tarjeta. Tocar otra vez «Compartir video» en la píldora reabre «Listo» sin exportar de nuevo.
- Mientras la capa está abierta no se pide la reseña de la tienda (`TickReviewPrompt`) y la pantalla no se apaga (`Screen.sleepTimeout`, que se restaura al salir).

### 5.3 Estados y textos

| Situación | Qué ve | Español | Inglés |
|---|---|---|---|
| Píldora | Botón | Compartir video | Share video |
| Creando | Título y botón | Creando video / Cancelar | Creating video / Cancel |
| Listo | Botones | Compartir video / Copiar texto / Copiado / Volver | Share video / Copy text / Copied / Back |
| Cancelado por el jugador | Tarjeta, sin aviso | — | — |
| Disco lleno | Aviso en la píldora | No hay espacio en el iPhone para crear el video. Libera espacio y vuelve a intentarlo. | Not enough space on your iPhone to create the video. Free up space and try again. |
| App en segundo plano | Aviso en la píldora | El video se interrumpió. Vuelve a intentarlo sin salir de la app. | The video was interrupted. Try again without leaving the app. |
| Otro fallo | Aviso en la píldora | No se pudo crear el video. Vuelve a intentarlo. | The video could not be created. Try again. |
| La hoja no abre | Aviso en «Listo» | `result.shareUnavailable`, sin cambios | Igual |

El aviso (`match-clip-notice`, Rubik Regular 12) va dentro de la píldora, bajo los botones. Se borra al volver a tocar «Compartir video» o al salir del resultado.

**Texto sugerido** (`{0}` = `StrokesText`):

| Caso | Español | Inglés |
|---|---|---|
| `HumanWon` | Mi mejor punto en Squash Titans: {0}. @squashtitans | My best point in Squash Titans: {0}. @squashtitans |
| `LongestRally` | Mi rally más largo en Squash Titans: {0}. @squashtitans | My longest rally in Squash Titans: {0}. @squashtitans |

Claves nuevas en `LocStrings`: `clip.share`, `clip.creating`, `clip.cancel`, `clip.copy`, `clip.copied`, `clip.back`, `clip.best`, `clip.longest`, `clip.caption.best`, `clip.caption.longest`, `clip.error.disk`, `clip.error.interrupted`, `clip.error.other`. La marca sale de `GameBrand`, con una constante nueva `Handle = "@squashtitans"`. Ningún texto lleva años ni marcas ajenas.

## 6. Arquitectura

```
RallyHud.Clip ──► ClipExporter ──► ReplayPlayer (modo guiado) ─► ReplayStage / ReplayLens ─► RenderTexture
 (capa y botón)    │  ▲                                                                          │
                   │  └── ClipSession, ClipTimeline (Core puro)               AsyncGPUReadback ◄──┘
                   ├──► IClipEncoder ─► IosClipEncoder ─► SquashClipWriter.mm (AVAssetWriter)
                   └──► IClipSharer  ─► IosClipSharer  ─► SquashChallengeShare.mm (hoja nativa)
```

### 6.1 Core puro (`C/Rally/`, sin cámara, sin archivos, sin reloj)

| Tipo | Responsabilidad |
|---|---|
| `ClipFormat` | Constantes: 1080, 1920, 30 fps, 8 000 000 bps, un cuadro clave por segundo. Es el único lugar donde se cambia el formato |
| `ClipTimeline` | `For(ReplayBuffer, bool slow)`. Decide qué tramo entra y a qué segundo grabado corresponde cada cuadro |
| `ClipTrail` | `Points(buffer, t, seconds, Vector3[])`: puntos de la estela, sin asignar memoria |
| `ClipSession` | Máquina de estados con progreso y motivo de fallo |

**`ClipTimeline`:**

1. Fin = `Duration`. Si `Duration ≤ 20`, inicio = 0.
2. Si es más largo, inicio = el primer corte de `ReplayPlan` en `[Duration − 20, Duration − 15]`, para abrir en un plano limpio. Si no hay ninguno, `Duration − 20`.
3. Cámara lenta: la ventana de `ReplaySlowWindow.Find(buffer, AutoSlowBefore, AutoSlowMaxAfter)` a 0,5×, solo con `HumanWon`, igual que `PlayBest`.
4. `PlaySeconds` = (fin − inicio) + duración de la ventana. `ClosingSeconds` = 1,6. `FrameCount = round((PlaySeconds + ClosingSeconds) × 30)`.
5. `SourceAt(k)`: segundo grabado del cuadro `k`, en `k / 30` del video. Durante el cierre devuelve `Duration`.
6. `ClosingAt(k)` = `clamp01((k/30 − PlaySeconds) / 0,25)`.

Ejemplo hecho a mano, con el rally `Main()` de `ReplayDirectorTests` (14 s, golpe a los 12, punto a los 12,9): la ventana es [11,5; 12,9], `PlaySeconds` = 15,4 y `FrameCount` = 510. A los 13,0 s del video corresponde el segundo grabado 12,25; a los 14,3 s, el 12,9.

**`ClipSession`:** `Idle → Preparing → Rendering → Finishing → Ready ⇄ Sharing`. Desde `Preparing`, `Rendering` y `Finishing` se puede pasar a `Cancelled` o a `Failed(DiskFull | Interrupted | Other)`, y de ahí a `Idle`. Una transición no listada se ignora y devuelve `false`.

### 6.2 Runtime (`R/Visual/` y `R/Rally/`)

- **`ReplayPlayer`, modo guiado.** `OpenDriven(ReplayBuffer, RenderTexture)` hace lo mismo que `Play` (ocultar lo vivo, montar la escena, abrir la lente), pero `Update` no avanza el cabezal y los contactos no suenan. `ShowAt(float source)` coloca la escena. `Cut()` y los cortes por punto nuevo, cambio de modo o búfer vaciado siguen igual y avisan con `Ended(false)`. Así, un solo componente sigue siendo dueño de ocultar y devolver la cancha.
- **`ReplayLens`.** Parámetro opcional `RenderTexture target`: si existe, la cámara dibuja ahí y el director usa su aspecto. Sin él, nada cambia.
- **`ReplayStage`.** Sin cambios.
- **`ClipBallTrail`.** Dos `LineRenderer` con el shader `Legibility` y `BallTrailLook`.
- **`ClipOverlay`.** Construye la etiqueta y el cierre con UI Toolkit y los estilos de `Hud.uss`, en un panel propio de 1080×1920, y los hornea **una vez** en dos texturas ARGB32 transparentes. Las dibuja con dos planos hijos de la cámara del clip, a 0,1 m, ajustados al campo de visión de cada cuadro.
  - Material: `SquashClash/Fx`, que ya existe, con `_SrcBlend = One` y `_DstBlend = OneMinusSrcAlpha`, porque UI Toolkit deja el color premultiplicado sobre fondo transparente. El fundido multiplica **los cuatro canales** de `_BaseColor`.
  - Orden de dibujo: etiqueta en la cola 3005, estela del clip en la 3006, marcador de la pelota en la 3008 (la que ya tiene `CobreBall`) y cierre en la 4000. Así la pelota pasa por delante de la etiqueta y el cierre lo cubre todo, sin tocar los materiales compartidos.
  - No hace falta un shader nuevo ni un `Blit`: todo sale en el mismo dibujado de la cámara.
- **`ClipExporter`** (`MonoBehaviour`, creado en `AppBootstrap` junto a `ReplayPlayer`). Conduce la sesión:
  1. `Preparing`: purga temporales, crea las texturas, hornea la gráfica (espera 3 cuadros por textura) y abre el codificador.
  2. `Rendering`, en cada `Update`: pide la lectura (`AsyncGPUReadback`, `BGRA32`) del cuadro dibujado en el `Update` anterior y luego coloca el siguiente con `ShowAt`. **No usa `WaitForEndOfFrame`**, que no se cumple en modo batch.
  3. Contrapresión: solo pide una lectura si `inFlight < 3` y `encoder.Free > inFlight`. Si no hay lugar, repite la pose y espera. **Nunca se salta un cuadro del clip.**
  4. Al volver la lectura, copia a un único `byte[]` reservado y llama a `Append(bytes, k)`. Un `byte[]` evita activar código `unsafe` en el asmdef.
  5. `Finishing`: cierra el archivo y consulta `State` en cada cuadro.
  6. Al salir, por cualquier camino, un solo `Release()` idempotente: espera o descarta lecturas pendientes, `ReplayPlayer.Cut()`, suelta el panel, los materiales, las texturas de la gráfica y el `byte[]`, y restaura `sleepTimeout`. La cancha vuelve al terminar de dibujar, no al cerrar la capa. Solo la `RenderTexture` con el último cuadro sobrevive mientras exista el archivo, porque «Listo» la muestra; se suelta junto con él (§6.4).
  - Si no avanza ningún cuadro durante 10 s, falla con `Other`. Si `OnApplicationPause(true)` u `OnApplicationFocus(false)` llegan en `Preparing`, `Rendering` o `Finishing`, cancela con `Interrupted`. En `Ready` y `Sharing` no cancela: ir a WhatsApp es parte del flujo.
- **`RallyHud.Clip.cs`.** La capa, el botón y el aviso. Escucha a `ClipExporter`; no conoce ni el codificador ni los archivos.
- **Métrica local.** Una línea `clip` en `UserMetrics`, como `replay`: `matchId`, `kind`, `point`, `shots`, `result` (`ready`, `cancelled`, `disk`, `interrupted`, `other`), `shared` y `exportMs`. Queda en el teléfono, como las demás. No registra a qué app se compartió.

**Interfaces** (`R/App/`):

```csharp
public interface IClipEncoder : IDisposable
{
    bool Begin(ClipFormat format);           // false: Error says why
    int Free { get; }                        // frames it can take now
    bool Append(byte[] bgra, int frame);     // row 0 is the top; frames 0,1,2... in order
    void Finish();                           // asynchronous: poll State
    void Cancel();                           // asynchronous: deletes the file
    ClipEncoderState State { get; }          // Idle, Writing, Finishing, Done, Failed, Cancelled
    ClipError Error { get; }
    string Path { get; }                     // valid in Done
}
public interface IClipSharer { bool Show(string path); ClipShareState State { get; } }
```

`ClipExporter` recibe una fábrica de codificador y un `IClipSharer`. En iOS son los nativos; en el editor no hay ninguno (el botón no aparece) y las pruebas ponen dobles.

### 6.3 Plugin nativo

Dos archivos, para poder probar el codificador en el Mac sin iPhone:

**`N/SquashClipWriter.mm`** (nuevo). Solo AVFoundation, CoreMedia, CoreVideo y Foundation, sin UIKit ni cabeceras de Unity. Compila con ARC: su `.meta` lleva `CompileFlags: -fobjc-arc` y los tres frameworks, y el archivo tiene `#if !__has_feature(objc_arc) #error`. El `.meta` es solo iOS, como los demás.

```c
int  SquashClipBegin(int width, int height, int fps, int bitrate); // 1 ok, 0 failed (see Error)
int  SquashClipFree(void);                                         // free slots, 0..4
int  SquashClipAppend(const uint8_t* bgra, int bytesPerRow, int frame); // copies before returning; 1 taken
void SquashClipFinish(void);
void SquashClipCancel(void);
int  SquashClipState(void);   // 0 idle 1 writing 2 finishing 3 done 4 failed 5 cancelled
int  SquashClipError(void);   // 0 none 1 disk full 2 interrupted 3 other
int  SquashClipPath(char* buffer, int length);
void SquashClipPurge(void);
```

**`N/SquashChallengeShare.mm`** (se amplía). `PresentShareSheet` acepta un bloque de cierre opcional y se agregan `SquashClipShare(const char* path)` y `SquashClipShareState()` (0 ninguna, 1 abierta, 2 completada, 3 descartada, 4 error). Hay una sola función que presenta hojas y una sola exclusión de «Guardar en Fotos».

| Riesgo | Mitigación obligatoria |
|---|---|
| Memoria | `CVPixelBufferPool` del adaptador, cola de 4 cuadros como máximo y `@autoreleasepool` por cuadro. Presupuesto: 110 MB sobre la base, de ellos ≈ 33 de texturas, 25 de lecturas y 33 de búferes de video |
| Hilos | Una cola serie propia para todo lo que toca el escritor. `Append` copia en el hilo de Unity y encola. El estado se lee con atómicos. C# consulta; no hay llamadas de vuelta a C# |
| Escritor ocupado | Antes de agregar, la cola espera `readyForMoreMediaData` en pasos de 2 ms y hasta 5 s, mirando la cancelación. Agregar sin esa señal lanza una excepción |
| Cancelar | `cancelWriting` bloquea y no puede coincidir con un `append`: se ejecuta en la misma cola. Borra el archivo |
| Disco lleno | No se consulta el espacio libre (ver privacidad). Se detecta con `AVErrorDiskFull` (−11807) o `NSFileWriteOutOfSpaceError`, también como error subyacente, y se borra el archivo parcial |
| Segundo plano | `AVErrorOperationInterrupted` (−11847) da `interrupted`, además de la cancelación desde C# |
| Hilo principal | `SquashClipShare` devuelve 0 si `![NSThread isMainThread]`, si ya hay algo presentado o si la vista no tiene ventana. Sin `dispatch_sync` |
| iPad | Se conserva el `popover` que ya tiene `PresentShareSheet` |
| Orden de filas | El contrato dice fila 0 = arriba. La lectura en Metal puede venir invertida: lo fija una prueba (§7, B7) y se corrige en un solo lugar de C# |
| Color | El proyecto es Gamma, así que los bytes ya van codificados. El archivo se etiqueta BT.709 (primarios, transferencia y matriz) |
| Reproducción | H.264 High, `shouldOptimizeForNetworkUse = YES` y `expectsMediaDataInRealTime = NO` |

### 6.4 Archivos temporales

- Carpeta `NSTemporaryDirectory()/SquashClip/`, archivo `squash-titans.mp4`. Lo crea y lo borra el plugin.
- `SquashClipPurge` borra la carpeta al arrancar la app, antes de cada exportación, al cancelar o fallar, y al salir del resultado (`RallyStarted` o `ModeChanged`).
- El archivo se conserva mientras el resultado sigue en pantalla. No se borra al cerrar la hoja, porque la app de destino puede seguir leyéndolo y el jugador puede querer compartirlo en dos sitios.

### 6.5 Privacidad y publicación

- **Ningún permiso nuevo.** No se usan Fotos, micrófono, cámara ni ReplayKit. No hay claves `NS…UsageDescription` ni `LSApplicationQueriesSchemes`.
- **`PrivacyInfo.xcprivacy` no cambia.** Por eso el código nuevo no puede usar API de «motivo requerido»: espacio en disco (`statfs`, `NSURLVolumeAvailableCapacity…`, `NSFileSystemFreeSize`), hora de arranque (`systemUptime`, `mach_absolute_time`) ni fechas o `stat` de archivos. Tampoco desde C#: `verify-ios-export.py` falla si Unity encuentra alguna.
- Sin red. El video solo sale del teléfono por la app que elige el jugador. Sigue «Data Not Collected».
- `check-release.sh` no compila Xcode ni conoce el archivo nuevo, y `scripts/*` no se toca. La fase 2 lo cubre con los pasos de §8.

## 7. Plan TDD para la fase 2

RED válido por aserción, con stubs que compilan, y guardado en un commit antes de implementar cada lote. Evidencia en `docs/validation/evidence/2026-12-21-best-point-vertical-share/`.

### Lote A · Core (EditMode, `T/EditMode/Rally/`)

- **A1** `ClipTimelineTests`: el ejemplo de §6.1 da 510 cuadros y los segundos 12,25 y 12,9.
- **A2** Con 40 s y contactos de frontis en los segundos impares, el inicio es 21. Sin cortes en la ventana, es `Duration − 20`. Con 20 s o menos, es 0.
- **A3** `SourceAt` no retrocede, empieza en el inicio y termina en `Duration`. Con `slow = false` o sin ancla no hay ventana. Ningún clip pasa de 723 cuadros.
- **A4** `SourceAt` coincide (±1 ms) con el `Head` que da `ReplayPlayer.Tick(1/30)` con cámara lenta automática. Este va en PlayMode.
- **A5** `ClipSessionTests`: todas las transiciones válidas y todas las inválidas; el progreso no baja ni llega a 1 antes de `Ready`; cancelar dos veces es inocuo.
- **A6** `ClipTrailTests`: puntos en orden, dentro de 0,15 s, corte con pelota oculta y con salto, y sin asignar memoria.
- **A7** `ClipTextTests`: textos exactos en los dos idiomas, sin años (`\b(19|20)\d\d\b`) y sin «PSA», «Instagram» ni «WhatsApp».

### Lote B · Dibujo y exportación (PlayMode, `T/PlayMode/ZClipExportTests.cs`, codificador doble)

- **B1** `OpenDriven` no avanza solo, no suena y sigue `Director.Pose(source)` con aspecto 0,5625. Las pruebas actuales de `ReplayPlayer` y `ReplayLens` siguen verdes sin cambios.
- **B2** La exportación entrega los cuadros 0…N−1 en orden, sin huecos ni repetidos, cada uno de 1080 × 1920 × 4 bytes.
- **B3** Con un codificador lento (`Free` 0 durante 30 cuadros) no se pierde ninguno y nunca hay más de 3 lecturas pendientes.
- **B4** Después de terminar, cancelar en cada estado, fallar por disco, fallar al abrir y recibir un punto nuevo a mitad: cámara de juego, `cullingMask`, figuras, pelota, retículo, `StandIn` y `sleepTimeout` quedan como antes, y no sobra ningún objeto ni cámara. Al salir del resultado tampoco queda ninguna `RenderTexture`.
- **B5** Segundo plano: cancela con `Interrupted` en `Preparing`, `Rendering` y `Finishing`, y no en `Ready` ni `Sharing`.
- **B6** Un codificador atascado falla a los 10 s con `Other`.
- **B7** Orientación y composición, leyendo bytes: el píxel (75, 420) desde arriba es `#A53624` (±6 por canal) y su espejo vertical no. En el cierre, (20, 660) también lo es.
- **B8** Zonas seguras: la caja de la etiqueta queda en x ∈ [65; 1015] e y ∈ [269; 446], con los dos idiomas, los dos tipos y «Punto 99 · 199 golpes». El texto del cierre queda en x ∈ [65; 1015] y sobre y = 1248.
- **B9** Con un globo que cruza la etiqueta, el píxel del centro de la pelota es amarillo y no grafito. En el cierre, la chapa la tapa.
- **B10** El amarillo de la pelota mide 10 px o más de diámetro en 1080×1920, en los tres ángulos. La estela existe solo en el clip: la repetición en pantalla no cambia.

### Lote C · Interfaz (PlayMode, `T/PlayMode/ZClipShareHudTests.cs`, sobre `ZDeviceFixture`)

- **C1** «Compartir video» aparece y se habilita igual que «Ver repetición». Sin mejor punto, con autopiloto, en Demo o sin codificador, no aparece.
- **C2** En los seis teléfonos y los dos idiomas, con y sin aviso y con «Puntos por lado»: la píldora cabe (`AssertFits`) y no toca encabezado, jugadores ni tarjeta. Cada botón mide 44 u o más de alto.
- **C3** La capa cabe en los seis teléfonos en «Creando» y en «Listo», y la vista previa mantiene 9:16 (±1 %).
- **C4** Flujo completo: tocar, progreso creciente, «Listo», compartir, volver y reabrir sin exportar de nuevo.
- **C5** Cada fallo muestra su aviso exacto en los dos idiomas. Cancelar no muestra nada. El siguiente intento borra el aviso.
- **C6** «Copiar texto» copia el texto de §5.3, y nada se copia sin tocarlo.
- **C7** No hay petición de reseña con la capa abierta. «Compartir» y «Retar a un amigo» funcionan igual antes y después.
- **C8** La línea `clip` se escribe una vez por exportación, con el resultado correcto.

### Lote D · Nativo y publicación (EditMode, `T/EditMode/Diagnostics/ClipPluginTests.cs`)

- **D1** Los `.mm` de `N/` no contienen `PHPhotoLibrary`, `RPScreenRecorder`, `NSURLSession`, `statfs`, `NSURLVolumeAvailableCapacity`, `NSFileSystemFreeSize`, `systemUptime`, `mach_absolute_time`, `NSFileModificationDate` ni `NSFileCreationDate`.
- **D2** `SquashClipWriter.mm` es un plugin solo iOS, con `-fobjc-arc` y sus tres frameworks.
- **D3** Las firmas `DllImport` de C# y las `extern "C"` coinciden en nombre y número de parámetros.
- **D4** **Prueba real del codificador en el Mac.** Compila `SquashClipWriter.mm` con `xcrun clang++` para macOS junto a un programa mínimo (`T/EditMode/Native~/clip_writer_smoke.mm`, carpeta que Unity ignora) y lo ejecuta. Comprueba con AVFoundation:
  - 90 cuadros dan un H.264 de 1080×1920, 3,00 s y 30 fps, con la fila 0 arriba;
  - cancelar borra el archivo;
  - un cuadro fuera de orden se rechaza;
  - terminar sin cuadros da `failed`;
  - la purga borra la carpeta.

  Fuera de macOS, o sin Xcode, se marca como omitida y se declara.
- `StorePrepTests`, `IosReleaseLaneTests` e `IosAppStorePlistTests` siguen verdes sin cambios.

**Qué no se puede validar sin iPhone:** la hoja real, qué apps aparecen, el tiempo de exportación, la memoria y el aspecto tras la compresión de cada app. Está en §9.

### Capturas

`ZDeviceCapture.ClipLooks`, con `scripts/capture.sh clip-share <dir> SquashClash.Capture.ZDeviceCapture.ClipLooks`. No es una prueba de regresión.

| Captura | SE 375×667 | 16 Pro 402×874 |
|---|---|---|
| Píldora con los dos botones | ES, EN | ES, EN |
| Píldora con «Puntos por lado» y aviso de disco lleno | ES, EN | ES, EN |
| Capa «Creando», ≈ 45 % | ES, EN | ES, EN |
| Capa «Listo» | ES, EN | ES, EN |

Además, en 1080×1920 y sin teléfono: un cuadro de cada ángulo con la etiqueta (ES «Mejor punto», EN «Longest rally») y el cierre. Se repiten en las canchas Barrio, Cobre, Noche y Show Court, porque el fondo cambia. Una copia de cada una lleva las guías de §4.3 dibujadas encima.

## 8. Puertas

Sobre el head final exacto, con el lock de Unity:

1. `scripts/test.sh editmode` y `scripts/test.sh playmode` completos. Si una prueba existente falla por la nueva altura de la píldora, se registra y se detiene: no se ajusta el oráculo.
2. `scripts/check-release.sh` (dev y prod).
3. En las dos exportaciones hay exactamente un `SquashClipWriter.mm`, e `Info.plist` no tiene claves nuevas respecto de `main`.
4. Compilación sin firma del proyecto prod, porque la puerta anterior no compila el código nativo: `xcodebuild -project Builds/iOS-prod/Unity-iPhone.xcodeproj -scheme Unity-iPhone -sdk iphoneos CODE_SIGNING_ALLOWED=NO build`.
5. `SC_APP_STORE_RELEASE=1`: lo cubre `IosAppStorePlistTests`. No se genera un archivo firmado en esta tarea.
6. AutoQA (`scripts/autoqa.sh mvp`, PASS / 0 / nivel 1). El cambio no toca timing, gesto ni contrato, pero sí `ReplayPlayer`, y RAL-210 también la corrió.
7. Revisión cruzada de Codex, según la cuota de AGENTS §2.

## 9. Verificación en el iPhone

En una ventana coordinada con Rafael (AGENTS §8). Cada punto se anota como pasa, no pasa o no evaluado.

**Exportación**

- [ ] Un punto corto y uno de más de 20 s terminan en «Listo». El `.mp4`, enviado por AirDrop al Mac, es H.264, 1080×1920, 30 fps, dura 24,1 s o menos y pesa 26 MB o menos.
- [ ] Tarda como mucho lo que dura el clip. El límite teórico a 60 cuadros por segundo es la mitad.
- [ ] La memoria sube como mucho 150 MB y vuelve a la base al salir del resultado. Tres exportaciones seguidas no la dejan creciendo.
- [ ] El movimiento es fluido, los cortes caen bien y los colores se ven como en el juego.

**Interrupciones**

- [ ] Cancelar al 10 %, al 50 % y al 95 %. La cancha y la tarjeta vuelven bien.
- [ ] Ir al inicio, bloquear el teléfono, abrir el Centro de control y recibir una llamada a mitad: aviso de interrupción y ningún bloqueo.
- [ ] Un punto con globo: la pelota se ve por delante de la etiqueta.
- [ ] Con el almacenamiento casi lleno: aviso de espacio y sin archivo parcial.

**Compartir**

- [ ] La hoja abre y no aparece **ningún permiso** en todo el recorrido. No se ofrece «Guardar video».
- [ ] WhatsApp, a un chat y a un estado: llega el video, se reproduce y la pelota se distingue.
- [ ] Instagram aparece en la hoja. En Stories y en Reels, la etiqueta y el cierre no quedan tapados.
- [ ] «Copiar texto» y pegar en Instagram y en WhatsApp.
- [ ] «Guardar en Archivos» y AirDrop funcionan. Volver a la app muestra «Listo».
- [ ] Todo lo anterior en español y en inglés, al menos una vez cada uno.

**Si Instagram no aparece o rechaza el archivo**, se registra y se detiene. La salida conocida es guardar primero en Fotos, y eso exige un permiso nuevo: lo decide Rafael.

**Si la exportación tarda o calienta demasiado**, la primera medida es bajar `ClipFormat` a 720×1280 y 5 Mbps. Requiere otra mirada a la pelota (§4.2) y el visto bueno de quien coordine.

## 10. Decisiones abiertas

- **D1. Sonido.** El encargo no lo menciona, y esta versión sale **muda**. Recomendación: agregar después una pista con los contactos de la pelota (los mismos que suenan en la repetición), mezclada en Core desde los eventos del búfer. No se empieza sin un sí.
- **D2. Cuenta.** La spec usa `@squashtitans`, como dice el encargo. Antes de publicar una build con el clip, Rafael confirma que la cuenta existe y es suya.
- **D3. Letrero.** Tapar en parte el letrero de la Show Court (§4.4) se decide mirando las capturas.

## 11. Orden de la fase 2

A → B → C → D, con un commit RED y uno GREEN por lote, y al final capturas, puertas e informe. El lote D no depende de B ni de C, así que puede adelantarse si conviene descubrir pronto un problema del codificador.
