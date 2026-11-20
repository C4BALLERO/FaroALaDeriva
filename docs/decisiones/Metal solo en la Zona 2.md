---
tipo: decision
fecha: 2026-11-20
estado: vigente
tags: [decision, recursos, crafteo]
---

# Metal solo en la Zona 2

## Contexto
F3-12 (piso 2, Taller) trae las herramientas y armas de metal, pero según el [[GDD]] el Metal es el recurso nuevo de la Zona 2 (naufragios, ruinas) y en la Zona 1 no se consigue en ningún sitio. La [[Linterna]] (F3-08) también pedía Metal (receta 52: 3 Madera + 3 Metal), así que no se podía fabricar jugando.

## Decisión
- El Metal sigue siendo solo de la Zona 2, como dice el GDD.
- El piso 2 (Taller) se construye ya en la Zona 1 con recursos de la Zona 1 (Piedra, Madera, Fibra).
- Las recetas de metal del Taller (herramientas y armas de metal) quedan bloqueadas por zona (`unlockZone` = 2) hasta llegar a la Zona 2.
- La receta de la linterna deja de llevar Metal y pasa a usar recursos de la Zona 1 (Madera, Fibra y Aceite de Luz).

## Por qué
- Descartado: poco Metal en la Zona 1 (nodo de naufragio en el Arrecife y Metal en cofres). Rompe la progresión del GDD, donde el Metal es lo que da sentido a la Zona 2.
- Descartado: Metal a veces en los restos flotantes. Mismo problema y además vuelve aleatoria una progresión clave.
- Así la Zona 1 se juega con madera, piedra y fibra, el Taller se puede construir pronto y la mejora a metal llega con la zona nueva.

## Consecuencias
- F3-12: piso 2 construible en Zona 1; recetas de metal con `unlockZone` 2.
- La linterna se puede fabricar en la Zona 1.
- La fuente de Metal (naufragios, ruinas) llega con las islas de la Zona 2 (F4-05) y las procedurales de esa zona.

← [[PROGRESS]] · [[GDD]]
