---
tipo: decision
fecha: 2026-11-07
estado: vigente
tags: [decision, proceso, alcance]
---

# Adelantar combate y animación de nado

## Contexto
El 7 de noviembre, con F2 a medias (F2-06 hecha, sigue F2-07), el usuario pidió:
- que el jugador pueda **atacar**,
- una **animación de nadar**.

En [[PROGRESS]]:
- El combate cuerpo a cuerpo es **F3-07** (remo-garrote y arpón; daño doble a ecos dentro del haz). El haz es F3-01, que aún no existe.
- La animación de nadar no tiene tarea propia. El nado (F1-08) se hizo sin animación: el personaje usa la de caminar en el agua.

## Decisión
Se adelanta, en este orden y una a una:
1. **Animación de nadar y de golpe** `@personajes`: estados Swim y Attack en el Animator del [[Guardafaro]]. Es un complemento visual de F1-08 y la base de la animación de golpe de F2-07 y F3-07.
2. **F3-07** `@red`: combate cuerpo a cuerpo con remo-garrote y arpón. El daño doble dentro del haz queda preparado y se activa cuando exista el haz (F3-01).

Mientras no haya crafteo (F2-08), cada jugador aparece con un remo-garrote en la barra rápida (provisional, apagable en la config).

La revisión de `qa` sigue siendo cuando el usuario la pida.

## Por qué
- Es el pedido directo del usuario: ahora mismo las Chispas Grises matan al jugador y él no puede defenderse.
- Son piezas que se conservan: la animación y el combate se usan tal cual en F2-07 y F3.

## Consecuencias
- F2-07 (herramientas) queda detrás y reutilizará la animación de golpe.
- El arma inicial es provisional hasta el crafteo (F2-08).
- Más tareas `[~]` sin revisar.

← [[PROGRESS]] · [[GDD]]
