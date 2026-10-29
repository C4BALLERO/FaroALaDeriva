---
tipo: decision
fecha: 2026-10-29
estado: vigente
tags: [decision, red]
---

# Fusion 2 en modo Host

## Contexto
El juego necesita multijugador cooperativo de 2–4 jugadores sin servidor dedicado.

## Decisión
Usar Photon Fusion 2 en **modo Host**: el jugador que crea la partida tiene la autoridad sobre faro, enemigos, recursos y ciclo día/noche.

## Por qué
- Hay muchos enemigos con IA y un estado compartido (el faro) que todos modifican. Una sola autoridad evita conflictos.
- Shared Mode es más simple de aprender, pero reparte la autoridad y complica la IA.

## Consecuencias
- Toda la lógica va en `FixedUpdateNetwork()` y la IA corre solo en el Host.
- Si el anfitrión sale, la partida termina (limitación aceptada para la entrega).

← [[PROGRESS]] · [[GDD]]
