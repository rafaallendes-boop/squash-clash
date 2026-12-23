# Academia de golpes: cuatro tandas con estrellas

23 dic 2026. Base `main` `869e0d54`. Escribe e implementa Claude (Opus), así que su revisión no es independiente. Rafael aprobó empezar («Así es. Empieza.») con el plan «los gestos de Santi y después la Academia», porque a Francisco, probador, le costó pegarle a tiempo. **Los cuatro golpes, las zonas y las estrellas son decisiones DELEGADA a Claude.**

## 1. Qué es

Una pantalla dentro de «Entrena tu golpe» con cuatro tandas de 8 pelotas. Cada una enseña un golpe: marca en la cancha dónde tiene que caer, dice cómo te fue en cada pelota y da de 0 a 3 estrellas. «Drive», «Volea» y «Recepción» quedan como están.

| Golpe | Pelotas (`practice.launch`) | Tiene que | Pista |
|---|---|---|---|
| Dejada | 4, 4, 5, 5, 0, 0, 1, 1 | pegar en el frontis bajo la línea de saque (1,78 m) y botar a menos de 2,5 m del frontis | Bajo y suave |
| Globo | 0, 0, 1, 1, 2, 2, 3, 3 | pegar a 3 m o más y botar a más de 6,5 m | Alto y al fondo |
| Paralela | 0, 0, 1, 1, 2, 2, 3, 3 | botar detrás de la línea corta, a 1,6 m o menos de la pared de su lado | Fuerte y por tu pared |
| Cruzado | 0, 0, 1, 1, 2, 2, 3, 3 | botar detrás de la línea corta, a 2,1 m o menos de la pared contraria | Fuerte y al otro lado |

Van de lo más fácil a lo más difícil. Con las recetas de hoy se midió cada zona sobre 486 combinaciones de puntería y fuerza por pelota, con golpe a tiempo: dejada 75–127, globo 44–49, paralela 42–46, cruzado 24–40. Desde las pelotas de adelante el globo no llega nunca a su zona, por eso no las usa.

## 2. Reglas

1. **A tiempo** es lo que el juego ya juzga: `Perfect` o `Valid`. No se toca ninguna ventana.
2. **En la zona** es un golpe a tiempo que cumple la tabla y no es malo (tabla, fuera o no llega), según `PointRules`.
3. **Estrellas.** Una: 5 de 8 a tiempo, caigan donde caigan. Dos: además, 3 en la zona. Tres: 6 en la zona. La primera premia el momento del golpe, que es lo que le costó a Francisco.
4. **Después de cada pelota**, cuando bota, la nota bajo la cancha dice «¡En la zona!» o qué corregir: corta, larga, muy alta, muy baja, muy al centro, mala. Antes de pegar, muestra la pista.
5. **La zona se ve** en el piso y, si el golpe pide altura, en el frontis. Solo se dibuja durante una tanda de la Academia.
6. **Al final**: estrellas, cuántas a tiempo, cuántas en la zona y un consejo según el error que más se repitió.
7. Se guarda la mejor marca de estrellas por golpe (`sc.records.academy-<golpe>.stars`). Una tanda cortada no la cambia.

## 3. Lo que no cambia

`RallyParams`, física, timing, contrato de contacto, solver, presets, hashes, recetas de práctica y las tres tandas de hoy, con sus récords. La Academia no es parte de `ShotDrills.All`. No abre la puntería a las paredes laterales, así que «Dos paredes» queda fuera de esta entrega.

## 4. Código

- `Core/Shot/Academy.cs`: tandas, zonas, juicio del bote, estrellas y consejo. Puro.
- `ShotDrill.Stroke`, `ShotDrillRun.InZone` y `ShotDrillMode.LastLanding`: lo que se agrega a las tandas de hoy.
- `Runtime/Shot/AcademyZoneView.cs`: la zona pintada y la nota.
- `Runtime/Menu/FirstRunFlow.Academy.cs`: la pantalla y su cierre.

Choca con Mi Titán (#287) en dos puntos de `FirstRunFlow.cs`: la lista de pantallas y el cierre de las tandas. Se resuelven dejando ambas partes, como en la rama `claude/build-1.1.0`; allí una tanda de la Academia también suma para el Titán.

## 5. Criterios

1. Las cuatro tandas, sus pelotas y sus zonas son las de la tabla; `ShotDrills.All` sigue igual.
2. En cada tanda, un golpe a tiempo bien dirigido cae en la zona desde todas sus pelotas (cancha real).
3. Un golpe fuera de tiempo o malo nunca cuenta en la zona.
4. Estrellas exactas en los bordes: 4/5 a tiempo, 2/3 y 5/6 en la zona.
5. La marca solo sube y sobrevive a reabrir el juego.
6. La pantalla, el juego y el cierre caben en 375×667 y 402×874, en español e inglés, con zonas táctiles de 44 pt.
7. Fuera de la Academia no se dibuja ninguna zona y las tandas de hoy muestran los mismos textos.
