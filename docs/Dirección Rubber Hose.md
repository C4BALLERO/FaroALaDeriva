---
tipo: diseño
tags: [faro, arte, coordinacion]
---
# Dirección Rubber Hose
4 de diciembre de 2026. Aplicar a Bootstrap y Mar. Referencia disponible: descripción del usuario.
| ID | Prioridad | Estado | Responsable | Depende de | Área y entrega |
|---|---|---|---|---|---|
| RH-01 | P0 | completada | Codex | — | Inventario técnico y reglas visuales de esta nota |
| RH-02 | P0 | completada | Codex | RH-01 | UI/Hud.uss, NavigationMap.uss y menú Bootstrap: tinta, papel, estados |
| RH-03 | P1 | completada | Codex | RH-01 | UI/InventoryIcons: 17 PNG legibles y con contorno, mismos GUID |
| RH-04 | P1 | completada (materiales libres) | Codex | RH-01 | Materiales ambientales libres: vegetación, suelo, piedra y objetos interactivos |
| RH-05 | P1 | completada | Codex | RH-01 | Tripo: generar maquinaria portuaria expresiva, revisar e integrar |
| RH-06 | P1 | en progreso | Claude (`personajes`) | RH-01 | Personajes, criaturas y NPC 3D: silueta, ojos y extremidades curvas; revisar 42 clips conservando eventos y rigs |
| RH-07 | P2 | pendiente | Claude, preparada | RH-06 | VFX, lámpara y ecos: impactos, humo y bucles elásticos, legibles de noche |
| RH-08 | P1 | en progreso | Codex y Claude por área | RH-02 a RH-07 | Capturas en Unity, revisión de HUD, mapa, personajes, efectos y props en día y noche |
| RH-09 | P1 | completada | Codex | RH-04 | Cuatro prefabs de isla y generador procedural: tres palmeras, tres rocas, dos arbustos y grupos de helechos de Tripo con brisa |

## Modelo visual
Tinta berenjena casi negra #211923, papel crema #FFF0CA, bermellón #E84F38, cian #32BFB1, amarillo #FFC34C, hoja #66BA45. Un material dominante y una sombra dura por pieza. Caminos ocre y árboles verdes saturados recortan las rutas sobre el mar turquesa. Hierro azul, dientes de engranaje amarillos y mandos rojos distinguen maquinaria.
En iconos de 128 px usar un contorno de 5–7 px y reservar aire en el perímetro. Ojos ovalados, pupilas en cuña, guantes de tres dedos y articulaciones en arco para figuras expresivas. Dar cara a mecanismos con personalidad; conservar el filo y la función reconocibles en herramientas. Papel con grano discreto en superficies amplias. Texto crema sobre tinta o tinta sobre papel. Animar anticipación y recuperación en la malla visual, preservando colisiones, tiempo de ataque y autoridad de red.
## Reservas
Claude tiene cambios activos en ChispaGris, Eco_Niebla.shader, materiales de lámpara y ajustes URP. Su asignación es una propuesta registrada, pendiente de aceptación. Codex trabaja en UI, sprites de inventario y materiales ambientales libres.

## Entregas verificadas
- RH-03: 17 imágenes de 128 × 128. Vista en partida en [[rh-mar.png]] y lámina en [[rubber-hose-inventario.png]].
- RH-04: 31 materiales opacos de islas, utilería y nodos con TintaEntorno.shader. Tres materiales de follaje recortado tienen tinte vivo. Shader importado sin errores en Unity.
- RH-05: Tripo Studio generó el modelo 01a240bb-5dfc-76e5-8e1b-4275bf079ab0 y la exportación FBX 01a240bd-43a5-79c9-a95f-07815598a4b9. Material CabrestanteTinta con textura de 2048 px. Instancia bajo Amarre_Bote_Cubierta en Mar, de 1,3 m de altura. Captura [[rh-cabrestante-frente.png]].
- RH-08: comprobadas importación, cubierta, inventario y fabricación a 720p. Quedan noche, mapa, combate y animaciones de personajes.

- RH-09: Unity mostró 13 helechos en la partida de prueba. La separación usa el tamaño del arbusto. Captura de 32 fotogramas con cámara fija: [[brisa-costera.gif]].
