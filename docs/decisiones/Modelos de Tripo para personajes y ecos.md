---
tipo: decision
fecha: 2026-11-29
estado: vigente
tags: [decision, arte, personajes, enemigos, tripo]
---

# Modelos de Tripo para personajes y ecos

## Contexto
Los personajes y ecos tenían modelos propios hechos con scripts de Blender ([[Modelos propios en Blender]]) o placeholders por código. El entorno ya pasó a realista con texturas ([[Entorno realista con texturas]]). El 2026-11-29 el usuario generó en Tripo cinco modelos texturizados (algunos con rig y animaciones) y pidió que sustituyan a los anteriores.

## Decisión
- **[[Guardafaro]]** (jugador): el náufrago de Tripo (rig humanoide de 67 huesos y animaciones). Se mantienen los 4 colores por jugador (rojo, verde, morado y crema) tiñendo solo abrigo y sombrero con una máscara, sin perder la textura PBR.
- **[[Chispa Gris]]**: el perro fantasma cíclope (sin rig): rig cuadrúpedo propio (columna, cabeza, cola, 4 patas) y clips Idle/flotar, caminar/correr y ladrido/ataque. Material translúcido fantasmal con el ojo rojo brillante.
- **[[Trepador]]**: la araña negra fantasma (31 huesos, clip walk): rig arácnido revisado, caminata sin patinar y ataque.
- **[[Medusa Madre]]** (jefe de la noche 5): la medusa rosa con espinas (115 huesos, sin animaciones): pulsación de la campana, ondulación de tentáculos y ataque con los tentáculos gruesos, por huesos o procedural.
- La medusa morada venosa queda sin uso por ahora.
- Vela sigue con su modelo de Blender.
- Todo se sustituye **sin romper el contrato**: mismos prefabs y GUIDs, mismos parámetros del Animator, puntos hijos (sockets, `WeakPoint`, `SlamTarget`, `BeamTarget`, anclajes) y componentes de red.
- Los originales se guardan en `ArtSource/Tripo/` y se adaptan con scripts de Blender reproducibles (reducción de polígonos, rig, clips) antes de pasar a `Assets/_Game/Art/Characters/`.

## Por qué
- Son modelos del propio usuario, con más detalle y coherentes con el entorno realista.
- Descartado mantener los modelos de Blender: el usuario prefiere estos.

## Consecuencias
- Cada modelo trae ~19.000–21.000 triángulos: hay que reducirlos al presupuesto de [[style]] (o actualizarlo), sobre todo la Chispa Gris, que puede haber hasta 40 a la vez.
- La textura de Tripo es un solo mapa de color horneado: el tinte por jugador necesita una máscara de abrigo y sombrero.
- Trabajo de rig y animación nuevo para el perro y para la medusa.
- La regla de [[style]] "ecos oscuros y difusos, núcleo que brilla" sigue: el perro y la araña son translúcidos y oscuros, con el ojo o el núcleo como punto de luz.

← [[PROGRESS]] · [[GDD]]
