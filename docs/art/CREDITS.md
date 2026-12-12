# Recursos de Cobre

| Recurso | Autoría y licencia | Fuente |
| --- | --- | --- |
| Modelos de los cuatro jugadores y uniformes visitantes, raquetas, poses, estelas y sombras | Arte y código originales de Squash Clash para esta entrega. Sin modelos, escaneos ni fotografías de terceros. | `Runtime/Visual/AthleteModel.cs`, `CharacterView.cs`, `VisualKit.cs` y `Runtime/App/PointReactionPose.cs` |
| Panorámica, club, público, materiales de cancha, cristal y pelota | Arte procedural original del proyecto. De la [propuesta #205 de Claude](https://github.com/rafaallendes-boop/squash-clash/pull/205) se tomó la idea de agrupar las gradas en una malla. No se importaron archivos de esa rama. | `scripts/art/make-cobre-atlas.mjs`, `Runtime/Court/`, `Runtime/Resources/Visual/Cobre*`, `Runtime/Ball/` |
| Cartel, pictogramas, sol del selector, muestras de paleta, icono y pantalla de carga | Ilustraciones vectoriales y generadores originales de Squash Clash. | `Runtime/Menu/CobrePoster.cs`, `Runtime/Menu/PlayerPicker.cs`, `docs/art/paletas.svg`, `scripts/art/make_release_art.py` |
| Barlow Condensed ExtraBold Italic y atlas SDF | Copyright 2017 The Barlow Project Authors. [SIL Open Font License 1.1](../../Assets/SquashClash/Runtime/Visual/Fonts/Barlow-OFL.txt) | [Google Fonts](https://github.com/google/fonts/tree/main/ofl/barlowcondensed) · [Proyecto Barlow](https://github.com/jpt/barlow) |
| Rubik Regular, Bold y Bold Italic y sus atlas SDF, ya incluidos | Copyright 2015 Hubert & Fischer. Caracteres hebreos de Meir Sadan, 2016. [SIL Open Font License 1.1](../../Assets/SquashClash/Runtime/Visual/Fonts/OFL.txt) | [Archivos del proyecto](../../Assets/SquashClash/Runtime/Visual/Fonts) |

Los originales pertenecen al proyecto y se distribuyen en los mismos términos que el resto de su arte propio. Las dos licencias OFL completas se incluyen también en la exportación de iOS, dentro de `Data/Raw/Licenses/`. Los archivos de `Runtime/` se encuentran bajo `Assets/SquashClash/`. Las capturas y el vídeo proceden de la escena del juego.
