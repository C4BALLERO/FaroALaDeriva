---
tipo: diseño
fecha: 2026-11-07
tarea: F2-05, F2-06, F2-07
estado: vigente
tags: [faro, recursos, recoleccion, herramientas, islas, mundo, datos, red]
---

# Nodos de recursos

Árboles, rocas y restos flotantes que se pueden recolectar (tarea F2-05). Esta tarea crea los **prefabs visuales** y los **coloca** en el mundo. La recolección en red (golpes, agotado, regeneración) es F2-06 y las herramientas (hacha, pico y red) son F2-07: ver [[#Herramientas (F2-07)]]. Recursos según el [[GDD]] §2 Recolección; items en [[Items]]; colocación sobre las islas de [[Islas procedurales]]; estado en [[PROGRESS]].

![[nodos-prefabs.png]]
*Arriba, los seis prefabs: palmera con cocos, árbol tropical, roca con vetas, roca apilada, tablones y barril. Abajo, su estado agotado: tocón y cascotes. Los restos flotantes desaparecen al agotarse.*

## Tipos de nodo

Cada tipo es un `ResourceNodeData` en `Assets/_Game/Data/ResourceNodes/`.

| Nodo | Item | Por golpe | Golpes | Total | Herramienta | A mano | Regeneración | Alcance |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Árbol (`Nodo_Arbol`) | Madera | 2 | 3 | 6 | Hacha (nivel 1) | 1 por golpe | 240 s | 2,5 m |
| Roca (`Nodo_Roca`) | Piedra | 2 | 4 | 8 | Pico (nivel 1) | No | 300 s | 2,5 m |
| Restos flotantes (`Nodo_RestosFlotantes`) | Madera | 2 | 2 | 4 | Red (nivel 1) | 1 por golpe | 180 s | 2,5 m |
| Planta de fibra (`Nodo_Fibra`, F3-11) | Fibra | 2 | 3 | 6 | Red (nivel 1) | 1 por golpe | 240 s | 2,5 m |

- **Herramienta:** `ToolType` (`None`, `Axe`, `Pickaxe`, `Net`) y el nivel mínimo (1 madera, 2 metal, 3 cristal) son datos del nodo. Las herramientas están en [[#Herramientas (F2-07)]].
- **A mano:** es una propuesta para el arranque de la partida, porque hace falta madera para fabricar la primera hacha. Sin herramienta, el árbol y los restos dan 1 por golpe y la roca no da nada. F2-06 y F2-07 pueden cambiarlo en el asset.
- **Regeneración:** el día dura 480 s, así que un nodo agotado vuelve en la mitad de un día o menos.
- **Alcance:** es la distancia del jugador al punto de golpe (`PuntoGolpe`), medida en reposo.

> [!info] Fibra (F3-11)
> Nuevo tipo `ResourceNodeType.Plant` con dos prefabs: `Nodo_Fibra_Planta` (pita en tierra, puntas y hebras beige; al agotarse quedan tallos cortados) y `Nodo_Fibra_Alga` (alga flotante con `FloatingDebrisMotion`; desaparece al agotarse). Con la red de pesca da 2 por golpe; a mano o con otra herramienta, 1. Las plantas se golpean también **nadando** (`GatherRules.CanReachWhileSwimming`), así las algas se recogen en el agua. Por ahora solo están en las [[Islas fijas de la Zona 1]]; las procedurales no tienen plantas en el `ResourceNodeLayout`. Los nodos de las islas fijas vienen colocados en su prefab y toman los primeros `NodeId`; `ResourceNodeRegistry.MaxNodes` sube de 64 a 96.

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

### Modelos realistas (2026-11-27)

Paso 1 de [[Entorno realista con texturas]]: rocas, restos flotantes y plantas de fibra pasan a modelos **CC0 de Poly Haven**, reducidos en Blender y con texturas PBR (ver [[style]] §2.1 y §2.3). Los árboles y las palmeras son el paso 2: ver [[#Árboles y palmeras (paso 2)]].

![[entorno-recursos-dia.png]]
*Arriba, roca con veta, roca apilada, planta de fibra y una roca decorativa de isla, con su estado agotado debajo (cascotes y fibra cortada). En el agua, barril, tablones con caja y alga. El guardafaros da la escala.*

![[entorno-recursos-noche.png]]
*Lo mismo de noche (perfil `LP_Noche`), con un foco como el del haz (`#FFD34D`, intensidad 6) sobre la roca de la izquierda. Los recursos se leen; el eco (Trepador) sigue siendo lo más oscuro.*

| Prefab | Modelo nuevo (Poly Haven) | Tris LOD0 / LOD1 | Materiales |
| --- | --- | --- | --- |
| `Nodo_Roca_Veta` | `namaqualand_boulder_04` con una franja de cuarzo claro (`#D2D0C8`, sin amarillo) | 1.449 / 420 | `M_Real_Penasco`, `M_Real_Veta` |
| `Nodo_Roca_Apilada` | `rock_07` de base y `stone_01` encima | 2.299 / 680 | `M_Real_Roca07`, `M_Real_Piedra01` |
| Agotado de las dos rocas | Cascotes: `stone_01` y `rock_09` | 1.398 / 450 | `M_Real_Piedra01`, `M_Real_Roca09` |
| `Nodo_Restos_Barril` | `barrel_03` tumbado (azul desaturado) y dos tablas | 923 / 284 | `M_Real_Barril`, `M_Real_Tablones` |
| `Nodo_Restos_Tablones` | Balsa de tablas con la textura `weathered_planks` y una caja `wooden_crate_02` | 722 / 272 | `M_Real_Tablones`, `M_Real_Caja` |
| `Nodo_Fibra_Planta` | Tres helechos `fern_02` | 1.798 / 599 | `M_Real_Helecho` (doble cara) |
| Agotado de la planta | La base de los mismos helechos (tallos cortados) | 329 / 61 | `M_Real_Helecho` |
| `Nodo_Fibra_Alga` | Helechos `fern_02` aplastados a ras de agua, con el color virado a pardo oliva (no hay alga en la descarga) | 1.799 / 599 | `M_Real_Alga` (doble cara) |

- **Solo cambia el visual.** Mismos prefabs, GUID y fileID; mismos `ResourceNodeView`, `PuntoGolpe`, `FloatingDebrisMotion` y datos. El tamaño es parecido al de la malla low-poly anterior.
- **LOD:** cada visual tiene un hijo `LOD1`. El `LODGroup` pasa a dos niveles: LOD0 hasta el 12 % de la pantalla (unos 15 m) y LOD1 hasta el 1,5 %, el corte de antes.
- **Collider de las rocas:** el mismo `MeshCollider` convexo, ahora sobre la malla LOD1 nueva para que encaje con el visual.
- **Islas fijas:** las rocas decorativas `Roca_*` de [[Islas fijas de la Zona 1]] usan `Roca_Deco_A/B/C` (`rock_07`, `stone_01` y el peñasco) con su collider en el LOD1.
- **Islas procedurales:** sus rocas no son estas mallas. Las crea `IslandMeshes.Rock` en tiempo de ejecución y siguen low-poly (ver Pendiente).

#### Árboles y palmeras (paso 2)

Poly Haven no tiene palmeras: los dos árboles y sus tocones se **modelan en Blender por script** (`ArtSource/Blender/Entorno/ent_palm.py` y `ent_tree.py`, paso `trees`). Las cortezas son texturas de Poly Haven ya descargadas (`palm_tree_bark` y `palm_bark`); las hojas, el coco y el corte del tocón se **pintan por script** en un atlas por especie (`ent_leaf.py`, paso `leaf`), sin descargar nada.

![[entorno-palmera-dia.png]]
*De día: palmera cocotera con su racimo de cocos y árbol tropical detrás; delante, sus tocones (el de la palmera con dos cocos caídos). El guardafaros da la escala.*

![[entorno-arboles-noche.png]]
*Lo mismo de noche (perfil `LP_Noche`, foco del haz sobre la palmera). Las hojas se leen verde azulado, sin brillos ni amarillo; el eco sigue siendo lo más oscuro.*

| Prefab | Modelo nuevo | Tris LOD0 / LOD1 | Materiales |
| --- | --- | --- | --- |
| `Nodo_Arbol_Palmera` | `Palmera`: tronco curvado con un anillo en relieve cada 0,26 m y raíces, 14 hojas pinnadas plegadas en V (erguidas arriba, caídas abajo) y 6 cocos | 2.674 / 550 | `M_Real_PalmaTronco`, `M_Real_PalmaHoja` |
| Agotado de la palmera | `Tocon_Palmera`: base del tronco con corte inclinado y astillado y dos cocos caídos | 314 / 55 | Los mismos |
| `Nodo_Arbol_Tropical` | `Arbol_Tropical`: tronco con raíces, 4 ramas y guía central, copa ancha de 175 tarjetas de ramilletes de hojas | 2.187 / 335 | `M_Real_ArbolCorteza`, `M_Real_ArbolHoja` |
| Agotado del árbol | `Tocon_Arbol`: corte inclinado con anillos y una astilla de pie | 157 / 35 | Los mismos |

- **Solo cambia el visual.** Mismos prefabs, GUID y fileID; mismo `ResourceNodeView`, `PuntoGolpe` (a 1,1 m) y datos. Las **cápsulas** del tronco y del tocón no cambian (radio, altura y centro), ni la escala 0,8 del `Visual_Agotado` de la palmera: su tocón se exporta a 1/0,8 para que se vea a su tamaño.
- **Tamaño:** la palmera mide 6,1 m (antes 5,5) y el árbol 4,3 m (antes 4,2); la copa es algo más ancha (×1,2–1,3). El tronco curva hacia +Z como el anterior y queda dentro de la cápsula en la parte baja.
- **Cocos:** solo la palmera del nodo los lleva. Las palmeras decorativas de las [[Islas fijas de la Zona 1]] (`Palmera_Deco_A/B/C`) no, para distinguir la que se tala.
- **LOD:** LOD0 hasta el 20 % de la pantalla (unos 25 m para un árbol de 6 m) y LOD1 hasta el 1,5 %, el corte de antes. El LOD1 conserva la silueta: las mismas hojas con menos tramos y la copa con menos tarjetas más grandes.
- **Hojas:** URP Lit con recorte alfa, doble cara, sin reflejos del entorno y cobertura del alfa conservada en los mipmaps ([[style]] §2.3). No hay transparencia, así que no hay problemas de orden con la niebla. Sin viento: si se añade, solo en el shader o en local.
- **Probado sin conexión** (2026-11-27, Isla_PlayaTropical): palmera a mano (con el remo-garrote seleccionado), +1 de madera por golpe y tocón al tercero; árbol tropical y otra palmera con el hacha de madera, +2 por golpe y tocón al tercero. Con `SetRegenSeconds(8)` la palmera volvió llena a los 8 s. Sin errores ni avisos en la consola. Los golpes pasan por el input de red real (`GatherDebug.Press`).
- **Reproducir:** Blender (`ArtSource/Blender/Entorno/build_entorno.py`, pasos `kit`, `models` y `tex`) y después Unity (`ArtSource/Environment/Realista/EntornoRealistaSetup.cs` y `EntornoRealistaVerify.cs`). Si se vuelve a ejecutar `ResourceNodesBuilder` o `FixedIslandsBuilder`, hay que ejecutar otra vez `EntornoRealistaSetup`.
- **Probado sin conexión** (2026-11-27): roca a mano rechazada ("Necesitas Pico de madera"); roca con veta y roca apilada con pico, +2 de piedra por golpe y agotadas a los 4 golpes; planta a mano, +1 por golpe y agotada a los 3; alga y tablones con red, +2 por golpe; barril a mano, +1. Cascotes y fibra cortada aparecen al agotarse, los restos desaparecen y todo vuelve lleno al regenerarse. Sin errores en la consola.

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

*Hecho: ver [[#Recolección en red (F2-06)]].*

- No hace falta un `NetworkObject` por nodo. Basta con un `NetworkBehaviour` del host con un `[Networked, Capacity(64)]` indexado por `NodeId`, de tamaño `ResourceNodeRegistry.MaxNodes`. Puede guardar los golpes que le quedan a cada nodo y el tick en que se regenera.
- En cada instancia, cuando cambie ese estado, se llama a `ResourceNodeRegistry.TryGet(id, out node)` y a `node.SetDepleted(bool)`. Para partículas y sonido está el evento local `DepletedChanged`.
- El host valida la distancia con `node.RestHitPosition`, que es igual en todas las instancias. `HitPosition` es solo visual: en los restos flotantes oscila con las olas.
- Para buscar con qué nodo interactúa el jugador está `ResourceNodeRegistry.FindNearest(posición)`, que no usa física ni triggers.
- Al cambiar la semilla, el registro se rehace. `ResourceNodeRegistry.Changed` avisa y el estado de red hay que reiniciarlo.
- El hueco que deja un árbol o una roca agotados en la NavMesh no se cierra. Los enemigos lo rodean igual que si el nodo siguiera allí, lo que se puede aceptar.

## Recolección en red (F2-06)

![[recolectar.png]]
*El guardafaros acaba de dar el tercer golpe a un árbol: el aviso de depuración dice "+1 Madera", el árbol ya es un tocón y la barra rápida muestra la madera.*

### Estado de red

- `ResourceNodeNetState` va en el `NetworkObject` de escena de `IslandField` (Mar.unity). Es **un solo array** `[Networked, Capacity(64)]` indexado por `NodeId`. No hay un `NetworkObject` por nodo.
- Cada entrada (`ResourceNodeNetEntry`) guarda:
  - `HitsTaken`: los golpes recibidos. Los golpes restantes son `HitsToDeplete - HitsTaken`.
  - `Depleted`: si está agotado.
  - `Regen`: un `TickTimer` con los segundos de regeneración del `ResourceNodeData`.
  - `HitCount`: un contador de golpes para la sacudida.
- Todo a cero significa que el nodo está lleno. Por eso reiniciar el estado es vaciar el array.
- `StateSeed` es la semilla de islas a la que pertenece el estado. Si el host cambia la semilla, el estado se vacía y todos los nodos vuelven llenos.
- **Solo el host** resta golpes, agota y regenera. Cuando el `TickTimer` termina, el nodo vuelve lleno y con todos sus golpes.
- **Todas las instancias** ponen el visual (`SetDepleted`) en `Render`. Lo hacen cuando cambia el estado de red (`ChangeDetector`) o cuando se rehace la lista local de nodos (`ResourceNodeRegistry.Changed`). Un cliente que entra tarde ve el estado correcto en cuanto genera las islas.
- Si sube `HitCount`, el nodo se **sacude** en todas las instancias (`ResourceNodeHitFeedback`, solo visual y local). La sacudida mueve `Visual_Lleno`, no la raíz.
- Para audio y partículas (@audio) hay eventos locales: `ResourceNodeNetState.NodeHit` y `NodeDepletedChanged`, y el `DepletedChanged` de cada nodo.

### El golpe

1. El jugador pulsa **Atacar**: clic izquierdo, botón oeste del mando o Enter. El input de red lleva `PlayerButton.Gather`.
   - El clic que vuelve a bloquear el cursor tras Escape no cuenta.
   - El bit se mantiene al menos 3 ticks. Así, si se pierde el input de un tick, el host sigue viendo la pulsación.
   - Mantener pulsado no repite golpes: el host solo cuenta el momento de pulsar.
2. El host (`PlayerGatherer`) solo acepta un golpe cada `hitCooldown` (0,5 s). El golpe sale aunque no dé nada, y `SwingCount` sube para la animación del golpe.
3. Elige el nodo **activo más cercano** que cumpla dos condiciones:
   - Está dentro de su alcance (2,5 m), medido desde el pecho del jugador (`reachHeight`, 1 m) hasta `RestHitPosition`.
   - Está delante del cuerpo o de la cámara, a menos de `facingAngle` (80°).
4. Calcula la cantidad con la herramienta de la ranura seleccionada (`PlayerTools`, F2-07). Con la herramienta del tipo del nodo y nivel suficiente da `AmountPerHit`; con otra, con nivel bajo o a mano (`ToolType.None`), `BareHandAmountPerHit`. Si da 0, rechaza el golpe con "Necesitas Pico de madera".
5. Comprueba el inventario, resta un golpe, mete el item con `TryAdd` en el inventario del que golpeó y agota el nodo si llega a 0.
6. El resultado vuelve por RPC solo al que golpeó (`PlayerGatherer.OnGatherResult`). Ahí lo recoge el aviso de depuración, que la HUD de F2-10 sustituirá.

Dos jugadores que golpean el mismo nodo no duplican nada. El host procesa los golpes uno detrás de otro, y el que llega a un nodo agotado ya no lo encuentra.

### Reglas

| Caso | Qué pasa |
| --- | --- |
| Alma | No golpea ni recolecta (`PlayerLife.CanAct`). Tampoco gasta la cadencia. |
| Nadando | Solo se golpean restos flotantes. Árboles y rocas, desde tierra. Se puede cambiar con `landNodesWhileSwimming`. |
| En tierra | Se puede golpear cualquier nodo al alcance, también un resto flotante desde la orilla. |
| Inventario lleno | Si no cabe ni una unidad, el golpe no cuenta (el nodo no pierde golpe) y sale "Inventario lleno". |
| Cabe una parte | Se da lo que cabe y el resto se pierde, porque no hay objetos en el suelo. El aviso lo dice. |
| Sin herramienta | Árbol y restos: 1 por golpe. Roca: rechazo con "Necesitas Pico de madera". |
| Herramienta correcta | Árbol con hacha, roca con pico, restos con red: 2 por golpe. |
| Herramienta equivocada o de nivel bajo | Como a mano. |
| Nada delante | El golpe no da nada y no sale aviso (solo el log del host). |

### Configuración

`Assets/_Game/Data/Gathering/GatheringConfig.asset` (`GatheringConfig`):

- **Golpe:** cadencia, altura del alcance, ángulo y si se golpea nadando.
- **Registro:** `logHits`, `logRejected` y `logStateChanges`.
- **Aviso de depuración:** `showDebugNotice` lo apaga. También se ajustan la duración y el tamaño de letra.
- **Sacudida:** `hitShake` la apaga. También se ajustan la duración, la escala, el ángulo y la frecuencia.

### Comandos de depuración

`FaroALaDeriva.Gathering.GatherDebug`, para `script eval`:

| Comando | Dónde | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Estado de red y visual de los nodos tocados. Marca DESAJUSTE si el visual no coincide. |
| `List()` | Cualquiera | Id, tipo, isla y punto de golpe de cada nodo. |
| `DepleteAll()`, `RegenAll()`, `Deplete(id)`, `Regen(id)` | Host | Agota o llena nodos sin dar items. |
| `SetRegenSeconds(s)` | Host | Regeneración de prueba solo en memoria. `-1` vuelve a la del asset. |
| `GoTo(id, playerId)` | Host | Lleva al jugador junto al nodo, mirándolo. |
| `HitNearest(playerId)` | Host | Un golpe sin input, sin cadencia y sin comprobar el frente. |
| `Press()` | Jugador local | Un golpe por el input de red real. |
| `Last()` | Jugador local | Último aviso recibido. |
| `SetSeed(n)` | Host | Cambia la semilla de islas. |
| `Tools()` | Cualquiera | Herramienta seleccionada de cada jugador (tipo y nivel), golpes e inventario. |
| `GiveTools(playerId)` | Host | Da hacha, pico y red si no los tiene. |
| `Select(slot)` | Jugador local | Elige ranura de la barra rápida (0 = tecla 1). |
| `SendToClones("Press")` | Editor principal | Lo ejecuta el jugador del clon de MPPM. También vale con `Dump`, `Last`, `Tools` y `Select` (con la ranura: `SendToClones("Select", 2)`). |

Con MPPM, al clon es mejor mandarle órdenes con `SendToClones` que con `script eval`. Cada `script eval` compila código en el clon y lo congela uno o dos segundos. Durante ese tiempo Fusion descarta sus inputs ("input buffer full") y se pierden golpes.

### Pruebas (2026-11-07)

**Sin conexión** (`StartOfflineTest`):

- Árbol: 3 golpes dan +3 de madera y el árbol queda agotado. El cuarto golpe no encuentra nodo.
- Roca a mano: "Necesitas pico".
- Restos nadando: +1 de madera por golpe y se agotan a los 2 golpes.
- Con la regeneración de prueba a 4 s, el nodo vuelve lleno.
- Inventario lleno: "Inventario lleno" y el nodo no pierde golpe. Al vaciarlo, el golpe cuenta.
- Alma: golpe rechazado.
- Al cambiar de semilla, el estado se reinicia.

**En red** (MPPM, escenario DosJugadores):

- El clon recolecta árbol y restos por su input y la madera llega a su inventario.
- Agotado y regeneración se ven igual en el host y en el clon.
- Dos jugadores en el mismo árbol: 3 golpes en total, sin duplicar.
- El clon sale y vuelve a entrar con nodos agotados: los ve agotados.
- El Alma del clon no recolecta.
- Al cambiar de semilla, las dos instancias se reinician.

## Herramientas (F2-07)

![[herramientas.png]]
*Partida en red (MPPM) vista desde el anfitrión: el anfitrión (rojo) lleva el hacha y el clon (verde), la red de pesca.*

Hacha, pico y red de **nivel madera** ([[GDD]] §2). Son items del inventario ([[Items]]): se equipan al seleccionarlos en la barra rápida, igual que las armas de [[Combate]].

### Qué saca cada herramienta

| Herramienta | Item (id) | Tipo | Nivel | Nodo | Con ella | A mano o con otra |
| --- | --- | --- | --- | --- | --- | --- |
| Hacha de madera | `HachaMadera` (100) | `Axe` | 1 | Árbol | 2 de madera por golpe (6 en 3 golpes) | 1 por golpe |
| Pico de madera | `PicoMadera` (101) | `Pickaxe` | 1 | Roca | 2 de piedra por golpe (8 en 4 golpes) | Nada: "Necesitas Pico de madera" |
| Red de pesca | `RedMadera` (102) | `Net` | 1 | Restos flotantes | 2 de madera por golpe (4 en 2 golpes) | 1 por golpe |

Las cantidades son del nodo (`ResourceNodeData`), no de la herramienta: la herramienta solo dice **tipo** y **nivel**.

### Reglas

- **Equipar:** la herramienta en uso es el item de la ranura seleccionada (teclas 1–6 o rueda). No hay otro estado: `PlayerInventory.SelectedSlot` ya está en red y todas las instancias leen lo mismo.
- **Herramienta correcta:** su tipo es el `RequiredTool` del nodo y su nivel es igual o mayor que `MinToolTier`. Da `AmountPerHit`.
- **Herramienta equivocada:** cuenta como a mano. Árbol con pico: 1 de madera. Roca con hacha: "Necesitas Pico de madera".
- **Nivel insuficiente:** cuenta como a mano. Hoy todos los nodos piden nivel 1; probado subiendo en memoria el árbol a nivel 2 (hacha de madera: 1 por golpe).
- **No son armas:** con una herramienta seleccionada el clic va siempre a la recolección, aunque haya un eco delante. Golpea el nodo al alcance o da un golpe al aire, y **no daña a los ecos**. Ver [[Combate#Qué hace cada clic]].
- **Un clic, un golpe:** el clic lo sigue leyendo solo `PlayerCombat`, que se lo pasa a `PlayerGatherer`. La cadencia es la de la recolección (`hitCooldown`, 0,5 s).
- **Alma:** no recolecta y no lleva la herramienta visible.
- **Aviso "Necesitas…":** nombra el item de la herramienta que pide el nodo (tipo y nivel mínimo). Si ese nivel aún no existe, dice el nombre genérico ("pico").

### Niveles

- Nivel **1 madera**, **2 metal**, **3 cristal**. El nivel es un dato de `ToolData` (`tier`); el código ya lo compara con `MinToolTier`.
- Solo existen las tres de madera. Metal y cristal son de F3-12: bastará con añadir sus items (ids 110–112 y 120–122, ver [[Items]]), sus `ToolData` en `ToolsBuilder` y subir `MinToolTier` en los nodos de las zonas 2 y 3.

### Datos

- `ToolData` (`Assets/_Game/Data/Tools/HachaMadera_Tool.asset`, `PicoMadera_Tool.asset` y `RedMadera_Tool.asset`): item, tipo, nivel, velocidad del clip de golpe (`attackSpeed`, 1), modelo y ajuste en la mano.
- `ToolData` y `WeaponData` heredan de `EquippableData` (item, `attackSpeed`, `visualPrefab`, `holdPosition`, `holdEuler`): lo que se lleva en la mano.
- `GatheringConfig.tools` lista las herramientas que existen. Un item es una herramienta si su id está ahí.
- **Herramientas iniciales provisionales** (hasta el crafteo, F2-08): cada jugador aparece con hacha, pico y red en las teclas 2, 3 y 4 (el remo-garrote va en la 1). Se apaga con `GatheringConfig.giveStarterTools`; la lista y la primera ranura son `starterTools` y `starterToolsFirstSlot`. El host las da una sola vez por jugador (`PlayerTools.StarterToolsGiven`, en red), así que no se duplican al reaparecer.

### En la mano

- `PlayerWeaponVisual` cuelga del `Hand_R_Socket` el arma o la herramienta de la ranura seleccionada, en todas las instancias, y la cambia al cambiar de ranura.
- El golpe usa el clip `Attack` del [[Guardafaro]] (no hay clip propio de talar o picar). Lo dispara `PlayerGatherer.OnSwing` en todas las instancias, a la velocidad de `ToolData.attackSpeed`.
- Los modelos `Assets/_Game/Prefabs/Tools/Hacha_Visual.prefab`, `Pico_Visual.prefab` y `Red_Visual.prefab` son **realistas** desde el 2026-11-27: hacha de sílex, pico de hierro forjado y red de pesca con malla de cuerda, modelados en Blender (1.120–1.300 triángulos). Detalle, capturas y cómo se rehacen en [[Combate#Modelos realistas en la mano]]. Los placeholders de `ArtSource/Tools/ToolsVisualBuilder.cs` ya no se usan: no hay que volver a ejecutarlo. Origen en la empuñadura, +Z hacia la punta y el filo hacia −Y; hijo `Tip` en la zona de golpe.

### Para la HUD, el crafteo y el audio

- **HUD (F2-10):** `PlayerTools.SelectedTool` y `OnSelectedToolChanged` (herramienta seleccionada), `PlayerWeaponVisual.OnShownItemChanged` (lo que se ve en la mano), `GatheringConfig.RequiredToolName(tipo, nivel)` (texto de "Necesitas…") y `PlayerGatherer.OnGatherResult`.
- **Crafteo (F2-08):** las recetas dan los items 100, 101 y 102. Después, apagar `giveStarterTools`.
- **Audio (@audio):** `PlayerGatherer.OnSwing` (golpe al aire o al nodo; la herramienta es `PlayerTools.SelectedTool`), `ResourceNodeNetState.NodeHit` (golpe válido en el nodo) y `PlayerAnimator.OnAttackImpact` (momento del impacto del clip).

### Pruebas (2026-11-10)

**Sin conexión** (`StartOfflineTest`), con clics por el input de red (`Press`):

- Árbol con hacha: 3 golpes, +6 de madera y agotado. El cuarto clic no encuentra nodo.
- Roca con pico: 4 golpes, +8 de piedra y agotada.
- Roca con hacha y roca a mano: "Necesitas Pico de madera".
- Árbol con pico y árbol a mano: +1 de madera.
- Árbol con hacha y el nodo subido a nivel 2 en memoria: +1 de madera.
- Restos con red, nadando: 2 golpes, +4 de madera y agotados. Con el remo-garrote en la mano: +1 (a mano, como antes).
- Hacha, eco delante y árbol delante: recolecta (+2) y el eco sigue con 30 de vida. Sin árbol: golpe al aire y el eco no pierde vida.
- Remo-garrote, eco delante y árbol delante: ataca (30 → 18) y no recolecta.
- Alma: golpe rechazado y sin herramienta visible. Al reaparecer sigue con una sola hacha, un pico y una red.

**En red** (MPPM, escenario DosJugadores, anfitrión + clon):

- Los dos jugadores aparecen con remo-garrote, hacha, pico y red en las teclas 1 a 4.
- El clon recolecta con su input y el anfitrión lo aplica: árbol con hacha +6, roca con pico +8, restos con red (nadando) +4. Roca con hacha: el clon recibe "Necesitas Pico de madera".
- Cada instancia ve la herramienta en la mano del otro jugador y la cambia al cambiar de ranura (hacha, pico, red).
- El golpe del clon llega al anfitrión como `OnSwing` de su proxy (animación de golpe).
- Clon con hacha y un eco delante: no ataca (el eco sigue con 30). Con el remo-garrote: 30 → 18.
- Alma de los dos jugadores: no recolectan y la herramienta deja de verse en las dos instancias. Al reaparecer, cada uno conserva una sola de cada.

**Sin probar:** el clic real de ratón y las teclas 1–6 (las pruebas usan `Press` y `Select`, que pasan por el mismo input y la misma petición al host), que el clon vea animarse el golpe del anfitrión (usa el mismo `SwingCount` en red que en F2-06) y un jugador que se une a mitad de partida.

## Archivos

- **Scripts:** `Assets/_Game/Scripts/World/ResourceNodes/`.
  - `ResourceNodeData`, `ResourceNodeType` y `ResourceNodeLayout`: los datos.
  - `ResourceNodeView`: el nodo.
  - `FloatingDebrisMotion`: el balanceo de los restos.
  - `ResourceNodePlacer`: la colocación determinista.
  - `ResourceNodeField`: va junto a `IslandField` y coloca los nodos en `OnGenerated`.
  - `ResourceNodeRegistry`: la lista de nodos.
- **Recolección (F2-06):** `Assets/_Game/Scripts/Gathering/`.
  - `ResourceNodeNetState`: el estado de red de los nodos.
  - `PlayerGatherer`: el golpe.
  - `GatherResult`: los resultados, `GatherNotice`, `IGatherToolProvider` y `GatherRules`.
  - `PlayerTools` (F2-07): la herramienta de la ranura seleccionada (`IGatherToolProvider`) y las herramientas iniciales.
  - `ToolData` (F2-07): tipo y nivel de cada herramienta. Su base `EquippableData` está en `Assets/_Game/Scripts/Items/`.
  - `ResourceNodeHitFeedback`: la sacudida.
  - `PlayerGatherDebugView`: el aviso OnGUI.
  - `GatheringConfig` y `GatherDebug`.
  - Builder: `ArtSource/Gameplay/Gathering/GatheringBuilder.cs`, que pone el estado en Mar. El jugador lo monta `PlayerBuilder`.
  - Herramientas (F2-07): `ArtSource/Tools/ToolsVisualBuilder.cs` (modelos) y `ArtSource/Gameplay/Gathering/ToolsBuilder.cs` (`ToolData` y `GatheringConfig`). Orden: `ItemsBuilder` → `ToolsVisualBuilder` → `CombatBuilder` → `ToolsBuilder` → `PlayerBuilder`.
- **`ToolType`:** `Assets/_Game/Scripts/Items/ToolType.cs`.
- **Arte:** `Assets/_Game/Art/Environment/ResourceNodes/` (materiales `M_Nodo_*` y mallas `Meshes/Nodo_*`). Reutiliza `M_Isla_Tronco`, `M_Isla_Palmera` y `M_Isla_Roca`.
- **Arte realista (rocas, restos, fibra, árboles y palmeras):** `Assets/_Game/Art/Environment/Realista/` (`Meshes/*.fbx` con LOD0 y LOD1, `Textures/T_*`, `Materials/M_Real_*`). Fuentes en `ArtSource/PolyHaven/` y scripts en `ArtSource/Blender/Entorno/` y `ArtSource/Environment/Realista/`.
  - Reproducir los árboles: Blender `build_entorno.py` con `--step=tex --only=PalmaTronco,ArbolCorteza`, `--step=leaf` y `--step=trees`; después `EntornoRealistaSetup.Run`, `EntornoRealistaVerify.Verify` y `EntornoRealistaVerify.CaptureTrees`.
- **Builder:** `ArtSource/Environment/ResourceNodes/ResourceNodesBuilder.cs`. Es idempotente y va después de `IslandFieldBuilder`.
- **Comprobación y capturas:** `ArtSource/Environment/ResourceNodes/ResourceNodesVerify.cs` (`Verify`, `Capture` y `CapturePrefabs`).

## Pendiente

- **Fibra en las islas procedurales:** el nodo existe desde F3-11 (ver arriba), pero solo en las [[Islas fijas de la Zona 1]]. Para las procedurales bastaría añadir los prefabs de planta al `ResourceNodeLayout`.
- **Arte definitivo:** rocas, restos, fibra, árboles y palmeras ya son realistas (ver [[#Modelos realistas (2026-11-27)]]).
- **Palmeras de las islas procedurales:** las decorativas siguen siendo las de `IslandMeshes` (low-poly) junto a los nodos de árbol, que ya son realistas. Cambiarlas toca `IslandGenerator` (consumo del `System.Random` y hash de la isla): tarea aparte, como las rocas.
- **Viento en las hojas:** no hay. Si se quiere, un Shader Graph de hoja con balanceo por vértice (solo visual).
- **Rocas de las islas procedurales:** siguen siendo icosaedros de `IslandMeshes.Rock` con `M_Isla_Roca`. Pasarlas a `Roca_Deco_*` toca `IslandGenerator` (consumo del `System.Random` y hash de la isla) y es una tarea aparte.
- **Zonas 2 y 3:** chatarra de metal en naufragios y cristal.
- **Herramientas de metal y cristal (F3-12, hecho para metal):** cada nivel abre sus nodos, da `bonusPerHit` unidades más por golpe y golpea más rápido (`hitCooldownMultiplier`). Valores en [[Pisos del faro#Niveles de herramienta]].
- **Medusas luminosas con la red** ([[GDD]] §2): cuando existan.
- **Modelos definitivos** de hacha, pico y red (@personajes).

← [[00 Inicio]] · [[GDD]] · [[Items]] · [[Islas procedurales]] · [[Islas fijas de la Zona 1]] · [[style]]
