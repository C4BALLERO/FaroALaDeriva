---
tipo: decision
fecha: 2026-11-24
estado: vigente
tags: [decision, arte, personajes, blender]
---

# Modelos propios en Blender

## Contexto
La decisión inicial era "estilo low-poly con assets del Asset Store; sin modelado 3D propio". Los packs (F0-07) siguen pendientes, y los personajes y ecos usan placeholders hechos por código (primitivas y mallas generadas en los builders de `ArtSource/`). El 2026-11-23 se instaló Blender MCP para poder trabajar con Blender desde Claude Code.

## Decisión
- Se modelan en Blender, con Claude, los modelos propios de los personajes, empezando por la [[Medusa Madre]], el [[Guardafaro]] y Vela.
- Estilo low-poly según [[style]] (paleta, siluetas, presupuesto de tris y luces). Los modelos sustituyen a los placeholders sin cambiar los nombres de los prefabs visuales, los puntos hijos ni los parámetros del Animator que ya usan la IA, la HUD y el tutorial.
- Los modelos se generan con scripts de Python de Blender guardados en el repositorio (reproducibles), y se exportan a `Assets/_Game/Art/Characters/`.
- Los packs del Asset Store siguen siendo una opción para lo demás (entorno, props); F0-07 no se cierra con esto.

## Por qué
- Los packs no llegan y los placeholders por código limitan cómo se leen los personajes.
- Descartado: esperar a los packs, porque bloquea el arte de los personajes principales.
- Descartado: generadores 3D con IA de pago, por coste y por el control del estilo.

## Consecuencias
- El agente `personajes` trabaja también en Blender; se mantiene "un agente cada vez" porque la importación a Unity usa el mismo Editor.
- Blender MCP (complemento + servidor) o Blender en modo `--background` con scripts.
- Hay que vigilar el presupuesto de tris de [[style]] y que el rig (Generic) funcione con los Animator existentes.

← [[PROGRESS]] · [[GDD]]
