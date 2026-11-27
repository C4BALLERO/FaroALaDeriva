---
tipo: decision
fecha: 2026-11-27
estado: vigente
tags: [decision, arte, entorno, blender]
---

# Entorno realista con texturas

## Contexto
La guía [[style]] fijaba un estilo low-poly con colores planos y sin texturas realistas (regla de oro 5). Con los modelos propios de Blender ([[Modelos propios en Blender]]) ya hechos para la [[Medusa Madre]], el [[Guardafaro]] y Vela, el usuario pidió el 2026-11-27 que los árboles, las rocas, las herramientas, los nodos de recurso y el faro sean más realistas.

## Decisión
- Los modelos de **entorno y objetos** (árboles y palmeras, rocas, nodos de recurso, herramientas y armas en mano, el faro y sus pisos) pasan a un estilo **realista con texturas PBR** (color base, normal, rugosidad/AO).
- Origen **mixto**:
  - El faro y las herramientas se modelan en Blender con scripts propios, como los personajes, con texturas propias o CC0.
  - Los árboles, las palmeras y las rocas se descargan de bibliotecas **CC0** (por ejemplo, Poly Haven), con permiso del usuario para cada descarga, y se adaptan a la escala, los colliders y el presupuesto del juego.
- Los personajes, los ecos y los jefes siguen como están por ahora. El choque de estilo entre personajes estilizados y entorno realista queda **aceptado** por el usuario; si molesta, se decidirá aparte.
- Se mantienen las reglas de lectura: el amarillo y el brillo más fuerte siguen reservados al faro, y los ecos siguen oscuros y difusos.
- Los modelos nuevos sustituyen a los actuales sin cambiar los nombres de los prefabs, los colliders, los puntos hijos ni los componentes de red.

## Por qué
- El usuario eligió "realista con texturas" frente a "más detalle con el mismo estilo" y "estilizado pintado a mano".
- Mezcla en vez de solo Blender: árboles y rocas realistas son costosos de modelar a mano y hay buenos modelos CC0; el faro y las herramientas son piezas propias del juego.
- Descartado: assets de pago o generadores 3D con IA, por coste y licencias.

## Consecuencias
- [[style]] cambia: la regla de oro 5 deja de aplicarse al entorno; hay que redefinir el presupuesto de §2 (tris, tamaño de textura, mapas normales) y comprobar el rendimiento con 4 jugadores.
- Más peso en el repositorio (texturas por LFS) y en la memoria de vídeo.
- Las descargas necesitan el permiso explícito del usuario (archivo, origen y tamaño).
- Hay que reconstruir con cuidado el faro: varios builders (`LighthouseBuilder`, etc.) no deben volver a ejecutarse.

← [[PROGRESS]] · [[GDD]]
