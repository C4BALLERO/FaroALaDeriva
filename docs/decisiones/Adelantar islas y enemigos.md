---
tipo: decision
fecha: 2026-11-05
estado: vigente
tags: [decision, proceso, alcance]
---

# Adelantar islas y enemigos

## Contexto
El 5 de noviembre, con F1 casi terminada (falta la revisión de F1-08 y la prueba de hito F1-09), el usuario pidió una versión jugable con:
- islas generadas por semilla alrededor del faro,
- nado (ya hecho en F1-08),
- enemigos en las islas.

En [[PROGRESS]] esas piezas están en fases futuras:
- **Islas procedurales:** F4-01.
- **Vida del jugador:** F2-01, necesaria para que un enemigo haga daño.
- **Enemigos:** F3-02 (visual), F3-03 (IA base) y F3-04 (Chispa Gris).

La regla de [[PROGRESS]] es no saltar tareas ni fases.

## Decisión
Se adelantan, en este orden y una a una:
1. **F4-01** `@mundo`: generador de islas por semilla (solo se sincroniza la semilla), versión mínima con islas pisables alrededor del faro.
2. **F2-01** `@red`: vida del jugador en red. La estamina ya existe desde F1-08.
3. **F3-02** `@personajes`: visual placeholder de la Chispa Gris.
4. **F3-03 + F3-04** `@ia`: IA base en el host y Chispa Gris colocada en las islas.

Además, el usuario decide cuándo se hace la revisión de `qa`: las tareas quedan `[~]` con "qa pendiente" hasta que la pida. F1-09 queda para cuando el usuario pida qa.

## Por qué
- Es el pedido directo del usuario: quiere probar el juego con islas y enemigos cuanto antes.
- Son piezas que se conservan. El generador, la vida y la IA base se usan tal cual en las fases donde estaban.
- Se hace la versión mínima de cada tarea; lo que falte se completa cuando llegue su fase.

## Consecuencias
- F2 (recursos, inventario, crafteo, ciclo día/noche) queda detrás de estas tareas.
- Sin muerte (F2-02): si la vida llega a 0, de momento el jugador vuelve a su punto del faro.
- Los enemigos de día en las islas no están en el [[GDD]] (los ecos atacan de noche). Se tratan como provisionales hasta el ciclo día/noche (F2-11) y las oleadas (F3-06).
- Riesgo de deuda: más tareas `[~]` sin revisar. Hay que pedir qa antes de F2.

← [[PROGRESS]] · [[GDD]]
