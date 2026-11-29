---
tipo: decision
fecha: 2026-11-29
estado: vigente
tags: [decision, arquitectura, mundo, zonas, red, navegacion]
---

# Paso de zona dentro de la Bruma

## Contexto
F4-04 hace que el faro pase de la Zona 1 a la Zona 2. [[El faro se mueve por el mundo]] preveía navegar hasta un punto del borde (`HostSetCourseToPoint`, `ZoneEdge`) y generar allí las islas nuevas. Al probarlo, las islas de la Zona 1 con su radio libre de casco (orilla + playa sumergida + 9 m) rodean al faro: desde el centro de la zona casi nunca hay una recta libre hasta fuera, y el timón solo navega en recta. Con la primera semilla de prueba, la ruta al borde salía `Blocked` en todos los rumbos.

## Decisión
- El destino "Rumbo a la zona siguiente" lleva al faro **hacia el borde todo lo que deja el agua libre** (el rumbo de la zona u otro cercano, el que más avance) y ahí se para. Nunca responde `Blocked`.
- Al salir hacia el borde **se cierra la Bruma** (14 s, niebla a 1–16 m). Con la Bruma cerrada y el faro parado, la zona cambia **donde esté el faro**: desaparecen las islas de la zona anterior y salen las de la nueva alrededor del faro, dentro de la niebla; después la niebla se abre (14 s).
- Sigue viajando solo la semilla: `IslandField` guarda semilla base, zona y centro de la zona; la Zona 1 usa la semilla base en el origen (mismos hashes que antes).
- Las islas de una zona se borran al salir: no se vuelve atrás.
- Mientras el jefe de una zona siga vivo, las noches de más en esa zona repiten la noche del jefe.

Detalles en [[Zonas]].

## Por qué
- Descartado: buscar rutas con varios tramos entre las islas. Con el radio libre del casco el anillo de islas suele estar cerrado y no hay salida aunque se rodee.
- Descartado: dejar que el faro cruce las islas camino del borde (los jugadores atravesarían el terreno) o bajar el radio libre (el casco tocaría la playa sumergida y no garantiza salida).
- Descartado: conservar las islas de la Zona 1 al lado de las nuevas. Rompe los índices de islas que usan nodos, cofres, ecos y el timón, y la NavMesh crecería con cada zona.
- La Bruma es el tema del juego: que se trague las islas al pasar de zona es coherente y esconde el cambio.
- Repetir la noche del jefe evita quedarse sin salida si la Medusa se retira al amanecer.

## Consecuencias
- [[Navegación del faro]]: el destino `ZoneEdge` y `PlanZoneEdge`; durante el cruce no se cambia de rumbo (sí se echa el ancla, y la zona cambia donde se pare).
- Los jugadores lejos del faro al cambiar de zona vuelven a su punto del faro; el bote vacío lejos del amarre se queda atrás.
- F4-05 (islas fijas de la Zona 2) van en el generador de la Zona 2, colocadas alrededor del sitio donde entra el faro.
- El guardado (F4-13) debe guardar semilla base, zona, centro de la zona y zona desbloqueada.

← [[PROGRESS]] · [[GDD]]
