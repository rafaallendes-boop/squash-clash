# Cobre · Dirección de arte

Una tarde de torneo en un club andino. El sol se repite en el icono, en el cartel del menú y detrás del jugador que eliges. La pelota cruza esa misma silueta al arrancar la app.

[Comparar las pantallas del SE y el 16 Pro](capturas/README.md) · [Ver un peloteo](capturas/cobre/rally.mp4)

![Tres canchas de muestra con su pelota y sus cuatro tintas principales](paletas.svg)

**Elegimos Cobre.** El terracota separa la pared de los laterales oscuros y del fresno miel. El amarillo cítrico contrasta con la arcilla y el contorno de tinta lo separa de la chapa, las líneas y la camiseta clara del rival. En Basalto la cancha y Estratega compiten por el violeta. Salina obliga a bajar el brillo de buena parte del frontis para destacar el marcador y el uniforme visitante. Falta probar a pleno sol en un teléfono.

## Reglas de dibujo

- **En juego.** Frontis `#CC5D3E`, laterales `#5B4952`, fresno `#B17748`, marcas de tiza `#FFF2D7`. Reservar el amarillo luminoso para pelota y señales breves. La pelota conserva un disco visible de al menos 0,95 % de la altura de la vista a escala normal, incluso al cruzarse con un cuerpo.
- **Fuera de la cancha.** Grafito `#211C26`, tiza `#FFF3DC`, cobre `#FF7B56`, acción principal `#EAFA52`. Barlow Condensed ExtraBold Italic para títulos y puntos. Rubik para lectura y controles pequeños. El nombre se cambia en `Core/Localization/GameBrand.cs`. El cartel y los símbolos están en `Runtime/Menu/CobrePoster.cs`. Las tres entradas futuras del menú tienen espacio previsto sin botones inactivos.
- **Luz.** Sol alto de tres cuartos, sombra de contacto y luz de borde sobre los atletas. El atlas de la cancha lleva el desgaste, la luz y la oclusión. Reflejo leve en el cristal. Sin luces adicionales, sombras dinámicas ni posprocesado. Un mismo club en todas las etapas.
- **Vista.** La cámara en juego conserva la proyección del gesto y las ayudas. El retrato tiene cámara ortográfica propia, que se destruye al cerrar la ficha. La repetición baja a 3,8 m, encuadra la trayectoria al abrir y mantiene la toma fija para leer el bote.

## Cuatro siluetas

| Perfil | Color | Identidad |
| --- | --- | --- |
| Completo | Jade `#009885` | Tupé, cinta clara y pico en el pecho. Guardia relajada. |
| Fondista | Ámbar `#F59F25` | Moño alto, cinta anudada, pies separados y tronco inclinado. |
| Definidor | Bermellón `#FB462D` | Cresta clara, barba, hombros anchos y raqueta alta. |
| Estratega | Violeta `#8B54D9` | Visera, coleta baja y raqueta cruzada. |

El rival viste de visitante, con base clara. Mantener las 15 piezas del grabador. La volea acorta el gesto, el globo termina arriba y el drop amortigua. Al devolver en partido, la raqueta alcanza el punto de contacto registrado y el cuerpo se inclina para conservar el agarre. La clasificación visual nunca vuelve a la simulación. Solo la aceleración y la velocidad máxima dependen del perfil, según `PlayerTrials`.

[Recursos y licencias](CREDITS.md)
