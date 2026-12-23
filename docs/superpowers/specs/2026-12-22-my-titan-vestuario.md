# My Titan, incremento 2 — Vestuario y tienda

22 dic 2026 · RAL-215 · se apila sobre el [incremento 1](2026-12-22-my-titan.md), cuyos límites (§2) siguen vigentes. Diseño: Claude Opus. El incremento lo decidió el product lead, delegado por Rafael. Los detalles marcados **E-n** son **DELEGADOS a Claude**.

## 1. Qué agrega

Las monedas ya se ganan; ahora sirven. Una pantalla, **Vestuario**, reúne lo que el Titán tiene y lo que puede comprar con ellas. Todo es apariencia.

**Fuera de alcance:** dinero real, anuncios, cajas al azar, ofertas con tiempo límite, artículos por nivel o por premios (incrementos 3 y 4), y cualquier efecto en el partido.

## 2. Enfoques

| Enfoque | Veredicto |
|---|---|
| Tienda e inventario en dos pantallas | Descartado: con unos 20 artículos, obliga a ir y volver para probarse algo |
| Precios dentro del creador | Descartado: crear un jugador no debe parecer una compra |
| **Una pantalla: tocar es probarse, y comprar es un botón aparte** | **Elegido (E-1)** |

## 3. Artículos

Las opciones del incremento 1 son de partida y siguen gratis. Se agregan tres piezas nuevas y colores.

| Pieza | De partida | Por monedas |
|---|---|---|
| Polera | las 8 de hoy | `forest` 100, `rust` 120, `burgundy` 120, `black` 150 |
| Short | los 4 de hoy | `coral` 80, `ochre` 80 |
| Raqueta (`racket`) | `ember`, la de hoy | `crimson` 80, `lime` 120, `magenta` 160, `violet` 200 |
| Zapatillas (`shoes`) | `white`, las de hoy | `black` 60, `coral` 90, `yellow` 120, `violet` 120 |
| Cintas (`bands`): vincha y muñequeras | `kit`, como hoy | `chalk` 60, `yellow` 60, `coral` 60 |
| Lentes (`eyewear`) | `none` | `clear` 150, `smoke` 220, `amber` 220 |

Colores: polera `1f5a3c, a8481f, 7a1f3d, 26222f`; short `c8452f, b8742a`; raqueta `ff3b3b, d4f03c, ff4fa3, 9b5cff`; zapatillas `26222f, ff7b56, f2d63a, 8b54d9`; cintas `fff3dc, eafa52, ff7b56`; lentes: marco en `bfe3ea, 3a3444, ffb23e` (celeste, negro y ámbar), sin vidrio, con la correa en `211c26`.

- **E-2, precios.** Un partido ganado da entre 30 y 40 monedas y cada nivel 50. Lo más barato sale en dos partidos; todo, en unos sesenta. Son de partida.
- **La raqueta del rival es turquesa.** Ninguna del Titán se le acerca: distancia de tono de al menos 0,25, la misma que ya exige `ZStylizedPlayerTests`.
- Los lentes son los protectores que se usan en squash de verdad. Se dibujan con poca geometría: el Titán completo sigue bajo 5.500 triángulos.

## 4. Datos: guardado versión 2

- Misma clave, `sc.titan.v1`. `version` pasa a 2. Se agregan `owned` (lista de `pieza.id`) y las piezas `racket`, `shoes`, `bands` y `eyewear` en `look`.
- **Migración:** un guardado de versión 1 se lee tal cual, sin artículos comprados y con las piezas nuevas de partida. Se escribe como 2 la próxima vez que se guarde. No se pierde nada.
- **Vuelta atrás:** una build del incremento 1 ve la versión 2 como más nueva y no la escribe (§5.1 del incremento 1). Las cuatro pruebas que usaban 2 como «más nueva» (`TitanSaveTests`, `ZTitanDressTests`, `ZTitanRewardTests`, `ZTitanScreenTests`) pasan a usar 3, porque 2 ya existe. Solo cambia ese número; sus aserciones no.
- **E-4.** `TitanLookCatalog.Options` sigue listando solo lo de partida. `TitanShop.Items` lista todo, y `Resolve` acepta ambos.
- **Artículo puesto que no es de partida ni está en `owned`:** se dibuja el de partida.
- Un id desconocido en `owned` se conserva al guardar: puede ser de otra build.
- **Comprar** descuenta una vez: suma a `coinsSpent`, agrega a `owned` y lo pone. Con saldo insuficiente, o si ya es propio, no cambia nada.
- El tipo de artículo solo tiene pieza, id, origen y precio. No hay campo de efecto. Origen: `Starter` o `Coins`; los siguientes se agregan cuando existan.

## 5. Pantalla

Se entra desde la ficha, con el botón «Vestuario». Misma identidad: muro, jugador en vivo y pestañas del creador.

```
│ Volver          120 monedas │
│          (jugador)          │
│ Ropa Raqueta Calzado Extras │
│ Polera  ● ● ● ●             │
│         ○ ○ ○ ○             │
│        100 120 120 150      │
│ [ Comprar por 120 monedas ] │
```

- **Tocar algo propio** lo pone y lo guarda.
- **Tocar algo que no es propio** solo se lo prueba. El botón dice «Comprar por 120 monedas», o «Te faltan 40 monedas», apagado, si no alcanza.
- **Salir o cambiar de pestaña** descarta la prueba: el Titán vuelve a lo que llevaba.
- Sin nada a prueba, el botón no está, pero su espacio se conserva para que el jugador no salte.
- Un artículo sin comprar muestra su precio debajo. Uno propio, no. Lo puesto lleva el aro de tiza.
- **E-3.** Comprar no pide confirmación: hay que tocar el artículo y después un botón que dice el precio.
- El creador muestra solo las opciones de partida. Guardar ahí no quita un artículo comprado que no se tocó.
- La ficha pasa a tres botones: «Vestuario», «Editar» y «Jugadores clásicos», que puede ocupar dos líneas.

## 6. Criterios

1. Un guardado de versión 1 abre con su nombre, aspecto, XP, saldo, puntos y contadores intactos.
2. Una versión 3 no se escribe por ningún camino, tampoco comprando.
3. Comprar descuenta el precio exacto una vez, aunque se toque dos veces seguidas. Reabrir conserva la compra.
4. Sin saldo no se compra. El saldo nunca es negativo.
5. Probarse algo no se guarda, ni aparece en el partido.
6. Lo comprado y puesto se ve en la ficha, la cancha, la intro y la repetición. El rival no cambia.
7. Sin piezas nuevas puestas, la figura y la raqueta son idénticas a las del incremento 1. Los cuatro jugadores clásicos conservan sus mallas.
8. Toda polera cumple el contraste con la crema del rival; toda raqueta, la distancia de tono; todo Titán, el tope de triángulos.
9. La pantalla cabe en los seis teléfonos y en los dos idiomas, con zonas de 44 pt.
10. El partido es el mismo con cualquier artículo. No hay red, StoreKit ni precios reales.
