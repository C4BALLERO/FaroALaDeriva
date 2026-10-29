---
tipo: decision
fecha: 2026-10-29
estado: vigente
tags: [decision, proceso]
---

# Agentes por área

## Contexto
Una sola persona desarrolla el juego con ayuda de Claude Code en 6 semanas.

## Decisión
La sesión principal de Claude Code actúa como orquestador y reparte cada tarea a uno de 7 agentes: `red-gameplay`, `enemigos-ia`, `mundo`, `personajes`, `ui`, `audio-vfx` y `qa`. Toda la documentación vive en esta bóveda de Obsidian.

## Por qué
- Cada agente tiene reglas especializadas de su área y no se mezcla con otras.
- `qa` revisa cada tarea con ojos frescos antes de cerrarla.
- Solo el orquestador edita [[PROGRESS]], así el estado nunca se pierde.

## Consecuencias
- Los agentes trabajan de uno en uno, nunca en paralelo, para no pisarse en las escenas de Unity.
- Cada sesión termina con una nota en `devlog/`.

← [[PROGRESS]] · [[GDD]]
