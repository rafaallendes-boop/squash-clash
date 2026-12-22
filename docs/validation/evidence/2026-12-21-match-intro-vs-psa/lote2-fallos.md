# Lote 2: corrida GREEN con dos fallos (22 dic 2026)

Implementa y registra: Claude (Sonnet 5.6). Sin revisión cruzada todavía.

Corrida sobre `2678e3d9`: PlayMode filtrado a `ZMatchIntroPoseTests`, `ZMatchIntroStudioTests`, `ZPlayerPickerTests` y `ZStylizedPlayerTests`. **41 de 43 pasan y 2 fallan** (`green-2.tsv`). Lock de Unity 00:07:15–00:09:12. No se corrigió nada ni se repitió la corrida.

Los dos fallos son de `ZMatchIntroStudioTests`, escrito para este lote y guardado en el RED `a8462129`. La causa de cada uno se dedujo leyendo el código, sin volver a correr.

| Test | Fallo | Causa probable |
|---|---|---|
| `TheRivalWearsAwayKitAndTheHandsAreTheirs` | Camiseta: esperaba `(245,159,37)` y leyó `(243,157,37)` | `AthleteModel.Row` mezcla cada anillo de la camiseta hacia el color del short en los costados (`Color.Lerp`, peso `|x|³`). El test toma el color con más superficie, que es uno de esos tonos casi iguales, y lo exige exacto |
| `TheStudioIsIsolatedAndItsLensFramesTheScene` | Profundidad: esperaba 24 y leyó 32 | El código pide 24 bits (spec §4.4). En este Mac, Unity informa 32 para esa textura |

**Quedó sin evaluar**, porque cada test se detiene en su primera aserción fallida:

- Camiseta de visita del rival y raqueta en la mano correcta (zurdo y diestro) dentro del estudio. La mano sí está probada en la figura sola (`ZMatchIntroPoseTests.TheHandStaysOnTheGrip_AndItIsTheChosenHand`).
- MSAA y formato de la textura, tope de 1440 px y `StopRendering`.

**Sí pasaron:** los límites de §7 (criterio 13), el encuadre de las 12 combinaciones en las cuatro escenas (criterio 11), las 20 repeticiones sin objetos de más (criterio 14) y las suites del selector y de las figuras.

**Pendiente:** capturas de las tres poses miradas a ojo (salida del lote 2).

## Decisión y análisis posterior (22 dic 2026)

Respuesta de coordinación, después de `266b6f9b`: no se autoriza cambiar las aserciones de color ni de profundidad, ni ningún otro oráculo, umbral o criterio; eso queda para Rafael. SC-Lead está de acuerdo en mantener los tests y permite intentar cumplirlos cambiando solo la implementación. Los lotes que no dependen de estos dos fallos pueden seguir.

Conclusión: **ninguna de las dos se cumple cambiando solo la implementación.** No se cambió código para intentarlo ni se repitió la corrida.

- **Color.** El color exacto solo aparecería como dominante si se repintara la malla de la figura, se pasara al estudio un equipamiento retocado para compensar la mezcla o se cambiara `AthleteModel.cs`. Lo primero contradice §7 (las mallas siguen siendo de `CharacterView` y `AthleteModel`), lo segundo falsea el color que se ve y lo tercero es un archivo del Pase Pro 3D que cambia todas las figuras.
- **Profundidad.** Según la referencia de Unity, `GraphicsFormatUtility.GetDepthStencilFormat` devuelve un formato soportado con los bits pedidos **o más**. Pedir 24 y leer 32 indica que este Mac no ofrece 24. Forzar un formato no soportado para que `depth` informe 24 cambiaría el número y no el búfer, y podría fallar en el iPhone. No se probó.

**El lote 2 queda pendiente de Rafael.** Para decidir: aceptar que el test compruebe la presencia del color del equipamiento y una profundidad de 24 o más, o indicar otra cosa. La spec §4.4 dice 24 bits y estima 14 MB; el tamaño real en el iPhone no se ha medido.

## Tercer fallo, visto en el PlayMode completo (22 dic)

`ZMatchIntroStudioTests.TwentyIntrosLeaveNothingBehind` pasó en `green-2.tsv` y falla en `full-playmode.tsv`: su última aserción pide que no exista ninguna `CharacterView` y encuentra dos.

Son las figuras vivas del juego. Viven en el objeto de escena `Reference Players`, no en el de la app, así que siguen cargadas después de cualquier test anterior que haya arrancado la app. Las aserciones previas del mismo test (no crecen objetos, mallas, materiales, texturas ni cámaras, y la raíz queda sin hijos) pasaron en esa corrida.

Es un defecto de aislamiento del test, no del estudio. No se cambió la aserción ni se repitió la corrida. Queda pendiente de Rafael. Una corrección posible: contar solo las `CharacterView` creadas después de la primera intro.
