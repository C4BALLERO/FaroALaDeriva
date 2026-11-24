---
tipo: decision
fecha: 2026-11-24
estado: vigente
tags: [decision, arquitectura, red, navegacion]
---

# El faro se mueve por el mundo

## Contexto
F4-02 (piso 3, Timón) hace que el faro navegue hacia la isla que eligen los jugadores. Hasta entonces el faro estaba en el origen y casi todo lo asumía: islas fijas y procedurales alrededor del origen, oleadas, amarre del bote. Había dos caminos: mover el faro por el mundo o dejarlo en el origen y mover el mundo (origen flotante).

## Decisión
- El faro se mueve por el mundo. `LighthouseNavigation` guarda en red el viaje (origen, destino, tick de salida) y la posición del ancla en cada tick sale de esos datos y de un perfil de velocidad; `LighthouseFloat` le suma el oleaje.
- Las islas, nodos, cofres y ecos de isla se quedan quietos en coordenadas de mundo, generados alrededor del origen con la misma semilla.
- Solo se navega de día; al atardecer el faro echa el ancla. Ver [[Navegación del faro]].

## Por qué
- La pose del faro ya era función del tick (`EvaluatePoseAtTick`) y la usaban jugadores, enemigos, amarre, haz y Medusa: bastó con que el ancla también lo fuera.
- Descartado el origen flotante: habría que mover y sincronizar en cada tick islas, nodos, NavMesh y ecos.
- Las distancias son de decenas de metros: sin problemas de precisión. El mar ya es de mundo y sigue a la cámara.

## Consecuencias
- Los sistemas que usan el centro del faro deben leer el ancla del tick actual (ya lo hacen `EnemyDirector`, `BrumaFlood`, el bote atado).
- El paso de zona (F4-04) navega a un punto del mar (`HostSetCourseToPoint`, `ZoneEdge`) y genera allí las islas nuevas.
- El guardado (F4-13) debe guardar el viaje y colocar el faro con `HostPlaceAt`.

← [[PROGRESS]] · [[GDD]]
