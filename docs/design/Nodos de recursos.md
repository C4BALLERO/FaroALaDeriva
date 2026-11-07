---
tipo: diseño
fecha: 2026-11-07
tarea: F2-05
estado: vigente
tags: [faro, recursos, recoleccion, islas, mundo, datos]
---

# Nodos de recursos

Árboles, rocas y restos flotantes que se pueden recolectar (tarea F2-05). Esta tarea crea los **prefabs visuales** y los **coloca** en el mundo. La recolección en red (golpes, agotado, regeneración) es F2-06 y las herramientas son F2-07. Recursos según el [[GDD]] §2 Recolección; items en [[Items]]; colocación sobre las islas de [[Islas procedurales]]; estado en [[PROGRESS]].

![[nodos-prefabs.png]]
*Arriba, los seis prefabs: palmera con cocos, árbol tropical, roca con vetas, roca apilada, tablones y barril. Abajo, su estado agotado: tocón y cascotes. Los restos flotantes desaparecen al agotarse.*

## Tipos de nodo

Cada tipo es un `ResourceNodeData` en `Assets/_Game/Data/ResourceNodes/`.

| Nodo | Item | Por golpe | Golpes | Total | Herramienta | A mano | Regeneración | Alcance |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Árbol (`Nodo_Arbol`) | Madera | 2 | 3 | 6 | Hacha (nivel 1) | 1 por golpe | 240 s | 2,5 m |
| Roca (`Nodo_Roca`) | Piedra | 2 | 4 | 8 | Pico (nivel 1) | No | 300 s | 2,5 m |
| Restos flotantes (`Nodo_RestosFlotantes`) | Madera | 2 | 2 | 4 | Red (nivel 1) | 1 por golpe | 180 s | 2,5 m |

- **Herramienta:** `ToolType` (`None`, `Axe`, `Pickaxe`, `Net`) y el nivel mínimo (1 madera, 2 metal, 3 cristal) son solo datos. Las herramientas llegan en F2-07.
- **A mano:** es una propuesta para el arranque de la partida, porque hace falta madera para fabricar la primera hacha. Sin herramienta, el árbol y los restos dan 1 por golpe y la roca no da nada. F2-06 y F2-07 pueden cambiarlo en el asset.
- **Regeneración:** el día dura 480 s, así que un nodo agotado vuelve en la mitad de un día o menos.
- **Alcance:** es la distancia del jugador al punto de golpe (`PuntoGolpe`), medida en reposo.

## Prefabs

Están en `Assets/_Game/Prefabs/World/ResourceNodes/`. Son mallas low-poly hechas por código, con colores planos de [[style]] y entre 34 y 181 triángulos cada una.

| Prefab | Visual lleno | Agotado | Collider |
| --- | --- | --- | --- |
| `Nodo_Arbol_Palmera` | Palmera de 5,2 m con racimo de cocos (`#9A6A3C`) | Tocón | Cápsula del tronco; la del tocón es más baja |
| `Nodo_Arbol_Tropical` | Árbol de copa redonda (4 bolas de hojas) | Tocón | Cápsula del tronco; la del tocón es más baja |
| `Nodo_Roca_Veta` | Roca `#8C8478` con vetas claras (`#D3CBBC`) | Cascotes | `MeshCollider` convexo; los cascotes no tienen |
| `Nodo_Roca_Apilada` | Dos rocas apiladas con vetas | Cascotes | `MeshCollider` convexo; los cascotes no tienen |
| `Nodo_Restos_Tablones` | Balsa rota de tablones atados | Desaparece | Ninguno (se nada a través) |
| `Nodo_Restos_Barril` | Barril tumbado con flejes y dos tablas | Desaparece | Ninguno |

- Las **vetas claras** y los **cocos** distinguen los nodos de las rocas y palmeras de decoración, que no se recolectan.
- Cada prefab tiene `ResourceNodeView` (datos, `Visual_Lleno`, `Visual_Agotado` y `PuntoGolpe`) y un `LODGroup` que lo oculta cuando ocupa menos del 1,5 % de la pantalla.
- Los restos flotantes llevan además `FloatingDebrisMotion`. Es solo visual: suben, bajan y se inclinan con `SeaWaves.Height` con el mismo reloj que el agua, y derivan un poco en círculo.

![[nodos-recursos.png]]
*Isla de la semilla 45 con un árbol tropical y tres rocas con vetas. Las palmeras son de decoración.*

![[nodos-agotados.png]]
*La misma isla con la mitad de los nodos agotados (`SetDepleted(true)`): tocón y cascotes.*

![[restos-flotantes.png]]
*Barril flotando entre el faro y las islas.*

## Reglas de colocación

Datos en `Assets/_Game/Data/ResourceNodes/ResourceNodeLayout.asset`. Solo depende de la semilla de las islas: no viaja nada más por red.

**En las islas**, un nodo en cada marcador `Resource`:

- Hay de 3 a 6 marcadores por isla (`IslandGenConfig.resourcesPerIsland`, antes de 2 a 4). Cada marcador reserva 1,1 m de radio libre (`resourceMarkerRadius`), así la decoración y los marcadores de enemigos y cofres no se le meten encima.
- Los marcadores se ponen entre el 15 % y el 75 % del radio de la isla y por encima de 0,3 m. La orilla queda siempre libre para salir del agua.
- Con 2 o más marcadores, el primero es árbol y el segundo, roca. Los demás son árbol con un 55 % de probabilidad y roca en el resto.
- En la arena se pone la palmera; en la vegetación, la palmera o el árbol tropical. Cada nodo tiene un giro y una escala entre 0,9 y 1,1 aleatorios.
- Los nodos son hijos de su isla (`Isla_XX/Recursos`). Así la NavMesh de la isla cuenta sus colliders como obstáculos y se borran con ella.

**En el mar**, de 4 a 8 restos flotantes:

- Están a entre 16 y 40 m del centro del faro. Los 2 primeros quedan a entre 16 y 24 m y a menos de 22 m de nado desde la rampa.
- Ninguno está a menos de 2,5 m de la orilla de una isla, donde el agua ya cubre más de 1 m.
- Entre dos restos hay al menos 6 m.
- Se llega a cada uno con menos de 22 m de nado desde la rampa del faro o desde una orilla.

**Comprobación** (`ResourceNodesVerify.Verify`, 200 semillas y 1.007 islas):

- Repetir la colocación da el mismo hash en todas las semillas, y los `NodeId` siempre van seguidos.
- Hay como mucho 38 nodos de los 64 posibles.
- Cada isla tiene de 2 a 6 nodos. Solo 4 islas tienen menos de 3, porque no cabían los marcadores.
- Todas las islas con 2 o más nodos tienen al menos un árbol y una roca.
- Por cada isla se prueban 24 rumbos de subida, desde el agua hasta media isla. Los nodos tapan de media el 23 %, y como mucho el 58 % en la peor isla.
- Los restos están a entre 16 y 40 m del faro y ninguno queda fuera del alcance a nado.

## NodeId

Todas las instancias generan los mismos nodos en el mismo orden, así que el `NodeId` es simplemente el **índice de generación**, de 0 a N-1:

1. Primero van los nodos de isla. Las islas se recorren por `ProceduralIsland.Index` y, dentro de cada una, los marcadores `Resource` en su orden.
2. Después van los restos flotantes, en el orden en que se colocaron.

Cada nodo guarda también `IslandIndex` (-1 en el mar) y `SlotIndex` (el `IslandMarker.Index` o el orden del resto). `ResourceNodeRegistry` los lista por `NodeId` en host y clientes. Su `LayoutHash` resume el tipo, la variante, la posición, el giro y la escala de cada nodo, y se escribe en consola para comparar instancias:

```
[Recursos][Host]   seed=-1788976783 hash=0x549EF0A289757154 36 nodos: 18 árboles, 12 rocas, 6 restos
[Recursos][Client] seed=-1788976783 hash=0x549EF0A289757154 36 nodos: 18 árboles, 12 rocas, 6 restos
```

Si el host cambia la semilla, todos regeneran las islas y los nodos con el mismo hash (probado con la semilla 777: `0x8BB62B4B480597DE` en las dos instancias).

## Para F2-06 (red)

- No hace falta un `NetworkObject` por nodo. Basta con un `NetworkBehaviour` del host con un `[Networked, Capacity(64)]` indexado por `NodeId`, de tamaño `ResourceNodeRegistry.MaxNodes`. Puede guardar los golpes que le quedan a cada nodo y el tick en que se regenera.
- En cada instancia, cuando cambie ese estado, se llama a `ResourceNodeRegistry.TryGet(id, out node)` y a `node.SetDepleted(bool)`. Para partículas y sonido está el evento local `DepletedChanged`.
- El host valida la distancia con `node.RestHitPosition`, que es igual en todas las instancias. `HitPosition` es solo visual: en los restos flotantes oscila con las olas.
- Para buscar con qué nodo interactúa el jugador está `ResourceNodeRegistry.FindNearest(posición)`, que no usa física ni triggers.
- Al cambiar la semilla, el registro se rehace. `ResourceNodeRegistry.Changed` avisa y el estado de red hay que reiniciarlo.
- El hueco que deja un árbol o una roca agotados en la NavMesh no se cierra. Los enemigos lo rodean igual que si el nodo siguiera allí, lo que se puede aceptar.

## Archivos

- **Scripts:** `Assets/_Game/Scripts/World/ResourceNodes/`.
  - `ResourceNodeData`, `ResourceNodeType` y `ResourceNodeLayout`: los datos.
  - `ResourceNodeView`: el nodo.
  - `FloatingDebrisMotion`: el balanceo de los restos.
  - `ResourceNodePlacer`: la colocación determinista.
  - `ResourceNodeField`: va junto a `IslandField` y coloca los nodos en `OnGenerated`.
  - `ResourceNodeRegistry`: la lista de nodos.
- **`ToolType`:** `Assets/_Game/Scripts/Items/ToolType.cs`.
- **Arte:** `Assets/_Game/Art/Environment/ResourceNodes/` (materiales `M_Nodo_*` y mallas `Meshes/Nodo_*`). Reutiliza `M_Isla_Tronco`, `M_Isla_Palmera` y `M_Isla_Roca`.
- **Builder:** `ArtSource/Environment/ResourceNodes/ResourceNodesBuilder.cs`. Es idempotente y va después de `IslandFieldBuilder`.
- **Comprobación y capturas:** `ArtSource/Environment/ResourceNodes/ResourceNodesVerify.cs` (`Verify`, `Capture` y `CapturePrefabs`).

## Pendiente

- **Fibra:** plantas y algas (GDD §2) no entran en esta tarea. Se añaden con otro `ResourceNodeData` y otro prefab en el layout.
- **Arte definitivo:** sustituir los placeholders por modelos de un pack (F0-07) como variantes de prefab.
- **Zonas 2 y 3:** chatarra de metal en naufragios y cristal.

← [[00 Inicio]] · [[GDD]] · [[Items]] · [[Islas procedurales]] · [[style]]
