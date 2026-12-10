# Bosque costero · Faro a la Deriva

Importa **BosqueCostero.unitypackage** en un proyecto con URP. Los 42 FBX están en **Assets/_Game/Art/Bosque/Modelos** y se pueden arrastrar por separado a una escena. La colección es modular. Los modelos tienen pivote a ras de suelo, escala métrica y UV0 para texturas repetibles. El catálogo JSON contiene las dimensiones verticales y el conteo de triángulos de cada variante.

## Apariencia

Los materiales asignados usan el shader de tinta del helecho costero original. Para reproducir su aspecto en el juego, comparte con él la luz principal, la niebla, la exposición y el perfil de volumen. El material PBR alternativo de cada superficie está en **Materiales/PBR**. Usa color en sRGB, normales tangentes, oclusión en verde y un mapa de metal/suavidad con metal cero y suavidad en alfa. Se incluye la rugosidad independiente para otros motores.

## Contenido

Tres variantes por familia: árbol grande, mediano y joven, roca grande, mediana y pequeña, roca musgosa, arbusto, césped, planta silvestre, brote enrollado, tronco caído, rama seca y tocón.

Dos variaciones por superficie: tierra, barro, césped, musgo, hojarasca, corteza, piedra, fronda y brote. Para pintar terreno usa color y normal de la misma variante. Los mapas son de 1024 × 1024 y usan repetición en ambos ejes.

Los FBX contienen geometría y referencias a texturas externas. Conserva las carpetas **Modelos** y **Texturas** como hermanas al llevar el ZIP a otro programa. Las piezas son visuales. Los colliders, los LOD y la densidad de instancias se eligen durante el montaje del nivel.
