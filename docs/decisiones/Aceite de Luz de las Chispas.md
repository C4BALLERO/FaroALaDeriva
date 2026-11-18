---
tipo: decision
fecha: 2026-11-18
estado: vigente
tags: [decision, diseño, recursos]
---

# Aceite de Luz de las Chispas

## Contexto
Con F2-13 el faro ya gasta combustible de noche (1 Aceite de Luz = 5 de combustible; una noche de la Zona 1 cuesta 10 unidades). Pero en el juego todavía no hay forma de conseguir Aceite de Luz: ningún nodo, receta ni enemigo lo da. Sin eso, F2-14 (cargar la lámpara) solo se puede probar con comandos de depuración.

El [[GDD]] dice que el Aceite de Luz sale de medusas luminosas, cristales y **enemigos derrotados**. Las Chispas Grises son el único enemigo que existe hoy.

## Decisión
El usuario eligió que las **Chispas Grises suelten Aceite de Luz al morir**. Se hace antes de F2-14, como paso propio de `enemigos-ia`, con la cantidad en los datos del enemigo para poder ajustarla.

Las medusas luminosas y los cristales llegarán con sus zonas.

## Por qué
- Es la fuente que el GDD ya prevé y la única posible con lo que existe.
- Da sentido al combate de día en las islas: matar ecos alimenta la luz.

## Consecuencias
- El balance del aceite depende de cuántas Chispas haya y de si reaparecen: se revisará en F5-11 (balance).
- Cuando lleguen las oleadas nocturnas (F3-06), las Chispas de noche también darán aceite.

← [[PROGRESS]] · [[GDD]] · [[Estado del faro]]
