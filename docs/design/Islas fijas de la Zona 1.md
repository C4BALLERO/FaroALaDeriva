---
tipo: diseño
fecha: 2026-11-20
tarea: F3-11
escena: Assets/_Game/Scenes/Mar.unity
estado: vigente
tags: [faro, mundo, islas, zona1, cofres, recursos, red]
---

# Islas fijas de la Zona 1

Las dos islas especiales fijas de Aguas Tranquilas (tarea F3-11): la **Playa tropical** y el **Arrecife**. El [[GDD]] pide "2 islas especiales fijas (con historia y una receta clave) más islas procedurales armadas con las mismas piezas". Aparecen siempre en el mismo sitio, junto a las [[Islas procedurales]], que las esquivan. Traen nodos de recurso (incluida la nueva Fibra, ver [[Nodos de recursos]]), un cofre de botín cada una y un sitio vacío para la historia (F5-10). Colores de la Zona 1 de [[style]].

![[isla-playa-tropical.png]]
*Playa tropical desde el agua, por el lado del faro. Arriba a la derecha, el clon (Guardafaro 2) sobre la isla.*

![[isla-arrecife.png]]
*Arrecife desde el marcador de historia: laguna con algas de fibra, coral y, al fondo, el canal que mira al faro. Abajo, el cofre ya abierto.*

![[cofre-isla.png]]
*Cofre del Arrecife abierto (tapa levantada) tras sacar el botín. En la barra rápida, la Madera y la Fibra que dio.*

## Las dos islas

Las dos están a unos 45–48 m del faro, con la orilla más cercana a 21–30 m de su borde. Se llega en el [[Bote de remos]] y también nadando desde la rampa: 25 m hasta la Playa y 30,5 m hasta el Arrecife, en línea recta, con estamina para 40 m. El giro de cada isla es el rumbo de su centro: el −Z local mira al faro.

| | Playa tropical | Arrecife |
| --- | --- | --- |
| Id (`FixedIsland.IslandId`) | `Z1_PlayaTropical` | `Z1_Arrecife` |
| Centro (XZ de mundo) | (12,4; −46,4), a 48 m del faro, rumbo 165° | (39,7; 21,1), a 45 m, rumbo 62° |
| Orilla (radio desde el centro) | 10,7–17,8 m (media 13,8) | 13–16,9 m (media 15,6) |
| Huella (con la playa sumergida) | 26 m | 24,8 m |
| Cima | 3,2 m | 1,4 m |
| Forma | Elipse de 34 × 23 m con orilla irregular. Playa ancha y casi llana; la cima tiene vegetación | Atolón en herradura: anillo bajo de arena (lomo a 13 m del centro) con laguna de 1,8 m de fondo. Un canal de 34° mira al faro y tiene 1,3 m de fondo, así que el bote entra y se cruza nadando |
| Pendiente transitable máx. | 28° | 39,6° |
| Triángulos | 2.605 de piezas + 1.901 de nodos | 5.564 de piezas + 1.702 de nodos |

- Presupuesto de [[style]] §2.1, "Isla especial completa": 50.000 triángulos y 6 materiales. Las dos quedan muy por debajo. Usan arena, vegetación, roca, tronco, palmera, coral y coral turquesa, más los materiales de los nodos y del cofre.
- **Colores de la Zona 1:**
  - arena `#E9D3A6` y palmera `#3F7F4A`;
  - coral `#F27C6B` (`M_Isla_Coral`) y turquesa arrecife `#3CC4B4` (`M_Isla_CoralTurquesa`);
  - las algas van en verde oliva `#6E8B3D` (`M_Nodo_Alga`), derivado de la vegetación y sin amarillo.
- **Rendimiento.** Las piezas (`IslandPiece`: terreno, palmeras, rocas, arbustos, coral y props) se combinan con static batching al instanciarse. No se combinan los nodos ni el cofre, que se animan en local. Las piezas pequeñas tienen un `LODGroup` que las apaga por debajo del 1 % de pantalla. Sin luces.

### Playa tropical

- **Desembarco:** la playa ancha del lado del faro (−Z).
- **Historia:** un campamento de náufrago (círculo de piedras, hoguera apagada y dos troncos) en la arena, al oeste. Al lado, el cofre, de frente a la playa.
- **Nodos (9):** 3 palmeras con cocos, 1 árbol tropical en la cima, 2 rocas con vetas y 3 plantas de fibra.
- **Ecos:** 3 marcadores `EnemySpawn`.
- **Decoración:** 9 palmeras, 7 arbustos y 5 rocas en la orilla.

### Arrecife

- **Entrada:** el canal (−Z) mira al faro. Al otro lado del anillo (+Z) está el **bote varado** con el mástil roto: es el sitio de la historia. Junto a él está el cofre, de frente a la laguna.
- **Nodos (8):** 2 palmeras, 2 rocas, 1 planta de fibra en el anillo y 3 algas flotando en la laguna.
- **Ecos:** 3 marcadores `EnemySpawn` sobre el anillo, lejos del canal.
- **Decoración:**
  - 5 palmeras;
  - coral ramificado, cerebro y abanico en las dos orillas, asomando hasta 0,6 m;
  - cabezas de coral a los lados del canal; el centro queda libre para el bote.

### Rocas realistas (2026-11-27)

Las rocas decorativas (`Roca_*`) usan ahora modelos CC0 de Poly Haven con texturas PBR (`Roca_Deco_A/B/C`), y los nodos anidados (rocas, fibra, alga) cambian con sus prefabs. El resto de la isla (terreno, palmeras, arbustos, coral) sigue low-poly. Detalles en [[Nodos de recursos#Modelos realistas (2026-11-27)]].

![[entorno-rocas-dia.png]]
*Playa tropical de día: roca decorativa en la arena y roca con veta en la hierba.*

### Palmeras realistas (2026-11-27)

Paso 2 de [[Entorno realista con texturas]]. Las palmeras decorativas (`Palmera_*`, piezas `IslandPiece` de tipo `Palm`) usan `Palmera_Deco_A/B/C`: palmeras cocoteras procedurales de Blender con la corteza `palm_tree_bark` de Poly Haven y hojas con recorte alfa, **sin cocos** (los cocos marcan la palmera que se tala). Mismo objeto, posición, inclinación y collider de cápsula; solo cambian la malla y los dos materiales (`M_Real_PalmaTronco`, `M_Real_PalmaHoja`). Los nodos anidados de palmera y árbol tropical cambian con sus prefabs. Los arbustos, el terreno y el coral siguen low-poly. Detalles en [[Nodos de recursos#Árboles y palmeras (paso 2)]].

![[entorno-isla-playa-dia.png]]
*La playa tropical vista desde el agua: las 9 palmeras decorativas y, en la cima, el árbol tropical del nodo.*

- **Triángulos:** las palmeras decorativas tienen 1.882–2.314 en el LOD0. La playa tropical suma unos 19.000 por sus 9 palmeras y el arrecife unos 10.400 por sus 5, dentro de los 50.000 de una isla especial ([[style]] §2.1). Solo usan el LOD0: el `LODGroup` de `Piezas` las apaga por debajo del 1 % de pantalla.

## Cómo encajan con el generador procedural

- **Sitios reservados.** `IslandGenConfig.fixedIslands` es una lista de `FixedIslandSlot` (prefab, centro XZ y giro). `IslandGenerator.Generate` instancia primero las fijas en su sitio y les da los índices 0 y 1. Después planifica las procedurales como antes, con dos cambios:
  - las fijas cuentan como obstáculos: entre orillas hay al menos 7 m (`minShoreGap`), medidos con el radio máximo de su orilla;
  - las fijas cuentan para el alcance a nado: una procedural vale si se llega nadando desde la rampa o desde cualquier isla ya puesta, fija o no.
- **No gastan aleatorios.** Las fijas no consumen `IslandRandom`. Cada procedural sigue usando el stream de su orden entre las procedurales. Sin islas fijas en la config, el generador da exactamente lo mismo que antes.
- **Solo viaja la semilla.** Las fijas son prefabs locales, sin `NetworkObject`, y salen igual en todas las instancias porque la config va en la build. Entran en el hash de islas (`[Islas] … hash=`) con su id, posición, giro, piezas y marcadores.
- **Mismo camino que las procedurales.** El prefab lleva `ProceduralIsland` (con `Index`, `Radius` y `HillHeight`), marcadores `IslandMarker` (`EnemySpawn` y `Chest`) y `IslandPiece`. Por eso la NavMesh por isla, el `EnemyDirector` y los nodos de recurso las usan sin cambios:
  - **NavMesh y ecos:** 3 Chispas Grises por isla fija en la prueba. No hubo que tocar nada de enemigos.
- **Al limpiar.** `IslandField.Clear` no borra las mallas de asset de las fijas (`FixedIsland.IsSourceMesh`). Sí borra la malla combinada del static batching.
- **Restos flotantes.** No caen dentro de una fija ni a menos de 2,5 m de su orilla, laguna incluida.
- **Faro fijo.** Las islas se colocan en coordenadas de mundo con el faro quieto en el origen. Ver [[#Pendiente]] para la deriva (F4-02).

**Comprobación** (`FixedIslandsVerify.Verify`, 100 semillas, ver [[#Pruebas]]):

- el hash de islas y el de nodos se repiten en todas las semillas;
- las fijas están siempre en su sitio con los índices 0 y 1;
- entre una procedural y una fija hay como mínimo 7 m de orilla a orilla;
- salen 4–6 procedurales (antes también eran 4–6);
- hay como mucho 53 nodos de 96;
- ningún resto flotante cae dentro de una fija.

## Recursos y el nodo de Fibra

- Los nodos de las fijas **vienen colocados en el prefab**: son instancias de los prefabs de [[Nodos de recursos]]. `ResourceNodePlacer` no los sortea. Les da `NodeId` en el orden de `FixedIsland.ResourceNodes`, **antes** que los de las procedurales, así que nunca se quedan fuera por el límite.
- `ResourceNodeRegistry.MaxNodes` pasa de 64 a 96: peor caso actual 44 + 17, con margen para la Zona 2.
- Se recolectan con el sistema de red de F2-06 y F2-07 sin cambios.

**Nodo de Fibra (nuevo).** Decisión:

- **Nuevo tipo `ResourceNodeType.Plant`**, con un solo `ResourceNodeData` (`Nodo_Fibra`) y dos prefabs:
  - `Nodo_Fibra_Planta`: una pita en tierra. Roseta de hojas largas con puntas y hebras secas beige, para que no se confunda con los arbustos de decoración (bolas verdes). Al agotarse quedan unos tallos cortados.
  - `Nodo_Fibra_Alga`: alga flotante con hojas a ras de agua, vejigas y tallos hacia el fondo. Sigue las olas con `FloatingDebrisMotion`, casi sin derivar, y desaparece al agotarse.
- **Herramienta:** la **red de pesca** (GDD: "Fibra en plantas, algas"; la red ya es la herramienta del agua). Da 2 de Fibra por golpe con la red y 1 a mano; cualquier otra herramienta cuenta como a mano. Son 3 golpes (6 de Fibra) y el nodo vuelve en 240 s. Alcance de 2,5 m.
- **Nadando:** `GatherRules.CanReachWhileSwimming` acepta ahora `Plant` además de los restos, así que las algas de la laguna se recogen nadando. También desde la orilla o desde el bote si están a mano.
- Las procedurales siguen sin Fibra: el `ResourceNodeLayout` no tiene plantas. Ver [[#Pendiente]].

| Nodo | Item | Por golpe | Golpes | Herramienta | A mano | Regeneración |
| --- | --- | --- | --- | --- | --- | --- |
| Planta de fibra (`Nodo_Fibra`) | Fibra | 2 | 3 | Red (nivel 1) | 1 por golpe | 240 s |

## Cofres de botín

- **`IslandChest`** (prefab `Cofre_Isla`) es un objeto local del prefab de la isla. Implementa `IInteractable`, así que se abre con **E** por `PlayerInteractor`, con su aviso "[E] Cofre de la isla". No es el `SharedChest` del faro: no guarda nada del jugador.
- **Estado de red.** `IslandChestNetState` va en el `NetworkObject` de escena de `IslandField` (`Mar.unity`), como `ResourceNodeNetState`. Guarda:
  - un array `[Networked]` de 8 cofres (estado `Closed`, `Open` o `Empty`, quién lo abrió y un contador de usos);
  - otro de 8 × 4 pilas `ItemStack` con lo que queda dentro.
  - El `ChestId` es el orden de las islas y, dentro de cada una, el de `FixedIsland.Chests`. Es igual en todas las instancias.
- **El host decide.** La primera E sobre un cofre cerrado tira el botín una sola vez por partida. Usa `IslandRandom(semilla de islas).Fork(ChestId)`, así que se puede repetir en pruebas. Después pasa al inventario de quien pulsó todo lo que quepa (`PlayerInventory.TryAdd`, con las reglas de `ItemSlotOps`).
  - Si no cabe todo, lo que sobra se queda dentro (`Open`, aviso "[E] Cofre de la isla (queda botín)") para la siguiente E, de quien sea.
  - Vacío pasa a `Empty`, sin aviso, y ya no se puede usar.
  - Dos E a la vez no duplican nada: el host las procesa una detrás de otra.
- **Lo ven todos.** Todas las instancias leen el estado de red: la tapa se abre en local en cuanto el cofre deja de estar cerrado. Un cliente que entra tarde recibe el estado con el resto.
- **Aviso en la HUD.** Solo le llega al jugador que usó el cofre (RPC dirigido, `OnLocalChestResult`). Ejemplos: "Cofre: +8 Madera, +3 Fibra, +2 Aceite de Luz", con " · el resto sigue en el cofre" si no cupo todo. Hay textos para inventario lleno, vacío, demasiado lejos y Alma (`UiTexts`, sección "Avisos: cofres de isla (F3-11)").
- **Por partida.** No se guarda: al cambiar la semilla (partida nueva) todos los cofres vuelven cerrados. Guardar los cofres abiertos es F4-13.

### Botín de la Zona 1 (`Data/World/Chests/CofreIsla_Zona1.asset`)

| Item | Cantidad | Probabilidad |
| --- | --- | --- |
| Madera | 4–8 | 100 % |
| Fibra | 3–6 | 100 % |
| Aceite de Luz | 1–2 | 75 % |
| Perla de Bruma | 1 | 20 % (rara) |

## Sitio para la historia (F5-10)

Cada isla tiene un `IslandStoryMarker` **vacío** (objeto `Historia` del prefab, `FixedIsland.Story`). Tiene un id estable, una nota de diseño y un campo `keyRecipeId` vacío. No tiene lógica, ni texto en el juego, ni red.

| Isla | `StoryId` | Sitio |
| --- | --- | --- |
| Playa tropical | `Z1_PlayaTropical_Historia` | Junto al campamento del náufrago, de cara a la playa |
| Arrecife | `Z1_Arrecife_Historia` | Junto al bote varado con el mástil roto, de cara a la laguna |

**F5-10:** colgar ahí la bitácora (un `IInteractable`) y la receta clave que desbloquea. Si hace falta, el texto puede decir quién abrió el cofre (`IslandChestNetState.OpenedBy`).

## Red

| Qué | Cómo |
| --- | --- |
| Islas fijas | Locales; las define la config. Solo viaja la semilla de [[Islas procedurales]] |
| Nodos de las fijas | Estado en el array de `ResourceNodeNetState` (F2-06) por `NodeId` |
| Cofres | `IslandChestNetState`: arrays `[Networked]` + RPC dirigido del resultado. Autoridad del host |
| Ecos | `EnemyDirector` (host), sobre los marcadores `EnemySpawn` y la NavMesh de cada isla |

## Pruebas

**En edición** (`FixedIslandsVerify.Verify`, 100 semillas): ver los resultados en [[#Cómo encajan con el generador procedural]]. Las pendientes transitables (por encima de −0,7 m) quedan por debajo de 40°: 28,4° en la Playa y 39,6° en el Arrecife.

> [!note] La transición del canal
> La primera versión del canal llegaba a 64°. La altura bajo el agua dependía de la raíz de la cresta, y la orilla saltaba cuando la cresta pasaba por 0. Ahora se mezclan dos perfiles completos, el del canal y el del anillo, a lo largo de 44°.

**Sin conexión** (`StartOfflineTest`, escenario MPPM `DosJugadores`, 2026-11-20):

- **Islas:** 7 islas, con las 2 fijas como índices 0 y 1. 9 + 8 nodos. NavMesh de 7 islas en 89 ms y 3 ecos en cada fija.
- **Cofre de la Playa:** E da +8 Madera, +3 Fibra y +2 Aceite de Luz; pasa a `Empty` y el aviso desaparece.
- **Cofre del Arrecife con la mochila llena de Piedra:**
  - "Cofre: +3 Fibra, +2 Aceite de Luz · el resto sigue en el cofre". Quedan 6 de Madera y el aviso pasa a "(queda botín)".
  - Tras hacer sitio, E da "Cofre: +6 Madera" y el cofre pasa a `Empty`.
- **Planta de fibra con la red:** 3 golpes, +6 Fibra, agotada (vuelve en 240 s).
- **Alga de la laguna, nadando y con la red:** 3 golpes, +6 Fibra, agotada.
- Consola: 0 errores y 0 warnings.

**En red** (MPPM, anfitrión + clon):

- **Mismas islas y nodos** en las dos instancias. Con la semilla 138658574, hash de islas `0xD30E4653059144A5` y de nodos `0xE0C40B09C4BD0046` en las dos.
  - En la primera pasada el hash de nodos salía distinto aunque las posiciones eran las mismas. El hash leía el giro del alga después de que `FloatingDebrisMotion` la balanceara con el agua. Se corrigió calculando el hash antes de `SetRest`.
- **El clon abre el cofre de la Playa** con su E: +5 Madera y +4 Fibra en su inventario, y su aviso en la HUD.
  - El anfitrión ve el cofre `Empty`, abierto por `[Player:2]`, y no le sale aviso: su E no hace nada.
- **Los dos pulsan E a la vez en el cofre del Arrecife:** el botín sale una sola vez (+8 Madera, +4 Fibra, +1 Aceite de Luz para el anfitrión). La E del clon llega con el cofre vacío y no da nada.
- **El clon recolecta una planta de fibra con su input:** 3 golpes con la red, +6 Fibra. Agotada en las dos instancias, sin desajustes.
- **Cambio de semilla (777):** los dos cofres vuelven a `Closed` en el anfitrión y en el clon.
- Consola del anfitrión: 0 errores y 0 warnings. El log del clon solo trae avisos de IPC del Hub, ajenos a esta tarea.

**Sin probar:**

- el clic real del ratón y la E del teclado (las pruebas usan `Press` y `PressInteract`, que pasan por el mismo input de red);
- un cliente que entra a mitad de partida con un cofre ya abierto;
- llegar remando hasta dentro de la laguna del Arrecife.

## Depuración

`FaroALaDeriva.World.Chests.IslandChestDebug`:

| Comando | Dónde | Qué hace |
| --- | --- | --- |
| `Islands()` | Cualquiera | Islas (fijas primero), centro, radio, nodos y hash |
| `Dump()` | Cualquiera | Cofres: estado, quién abrió, contenido, aviso local y último resultado |
| `GoTo(id, playerId)` | Host | Lleva al jugador delante del cofre |
| `GoToStory(n, playerId)` | Host | Lleva al jugador junto al marcador de historia de la isla fija n |
| `Reset(id)` | Host | Vuelve a cerrar un cofre (−1 = todos) |
| `Last()` | Jugador local | Último resultado de cofre |
| `SendToClones("Dump")` | Editor MPPM | Lo ejecuta el clon (`Dump`, `Islands`, `Last`) |

La E por el input real es `CraftingDebug.PressInteract()`, o `SendToClones("PressInteract")` para el clon.

## Archivos

- **Scripts:**
  - `Assets/_Game/Scripts/World/Islands/`:
    - nuevos: `FixedIsland` e `IslandStoryMarker`;
    - cambiados: `IslandGenerator` (fijas primero, esquivarlas), `IslandGenConfig` (`fixedIslands`), `IslandField` (no borrar mallas de asset), `ProceduralIsland` (`RebindMarkers`) e `IslandPiece` (`Coral`, `Prop`).
  - `Assets/_Game/Scripts/World/Chests/`: `IslandChest`, `IslandChestNetState`, `IslandChestLoot` e `IslandChestDebug`.
  - `Assets/_Game/Scripts/World/ResourceNodes/`: `ResourceNodeType` (`Plant`), `ResourceNodePlacer` (nodos de las fijas) y `ResourceNodeRegistry` (`MaxNodes` 96).
  - `Assets/_Game/Scripts/Gathering/GatherResult.cs`: `Plant` se golpea nadando.
  - HUD: `UiTexts`, `HudMessages` y `GameHud` (aviso del cofre).
- **Prefabs:**
  - `Assets/_Game/Prefabs/World/Islands/Isla_PlayaTropical.prefab`, `Isla_Arrecife.prefab` y `Cofre_Isla.prefab`;
  - `Assets/_Game/Prefabs/World/ResourceNodes/Nodo_Fibra_Planta.prefab` y `Nodo_Fibra_Alga.prefab`.
- **Datos:** `Assets/_Game/Data/ResourceNodes/Nodo_Fibra.asset`, `Assets/_Game/Data/World/Chests/CofreIsla_Zona1.asset` y `IslandGenConfig.fixedIslands`.
- **Arte:** `Assets/_Game/Art/Environment/Islands/Fixed/Meshes/` (mallas por código), `M_Isla_Coral`, `M_Isla_CoralTurquesa` y `M_Nodo_Alga`.
- **Escena:** `Mar.unity` gana `IslandChestNetState` en `IslandField` (16 líneas, sin ruido de fileIDs).
- **Builder:** `ArtSource/Environment/Islands/FixedIslandsBuilder.cs`. Es idempotente.
  - Orden: `MarBuilder` → `PlayerBuilder` → `LighthouseBuilder` → `BootstrapBuilder` → `IslandFieldBuilder` → `ResourceNodesBuilder` → `GatheringBuilder` → `ItemsBuilder` → **`FixedIslandsBuilder`**.
  - No crea prefabs de red, así que no hace falta reconstruir la tabla de Fusion.
- **Comprobación:** `ArtSource/Environment/Islands/FixedIslandsVerify.cs` (`Verify` y `Preview`).

## Pendiente

- **Arte definitivo** (@personajes / arte): sustituir las mallas por código (terreno, arbustos, coral, campamento, bote varado y cofre) por piezas realistas, como en [[Entorno realista con texturas]]; las rocas, las palmeras, la pita y el alga ya lo son. Falta un LOD1 del terreno, si hace falta, cuando haya islas más lejos.
- **Audio y VFX** (@audio):
  - al abrir el cofre: `IslandChestNetState.OnChestChanged` en todas las instancias, `OnLocalChestResult` en quien lo abre;
  - sonido de la laguna;
  - partículas al cortar la pita o el alga, con los eventos de [[Nodos de recursos]].
- **Ecos** (@ia): las fijas usan la configuración general (un grupo de 2–4 Chispas Grises). Si las islas especiales deben ser más peligrosas o tener ecos propios, es cosa de @ia.
- **F5-10:** la bitácora y la receta clave en los `IslandStoryMarker`.
- **F4-13:** guardar los cofres abiertos, por `ChestId` o por `FixedIsland.IslandId` + índice.
- **F4-02 (deriva del faro):** las fijas están en coordenadas de mundo con el faro en el origen. Si el faro deriva, el campo de islas (fijas y procedurales) tendrá que anclarse a una posición que dependa del tick, o regenerarse por zonas.
- **F4-04 (zonas):** `fixedIslands` está hoy en el `IslandGenConfig` de la Zona 1. Las Zonas 2 y 3 tendrán sus propias listas.
- **Fibra en las procedurales:** si se quiere, añadir `plantPrefabs` al `ResourceNodeLayout`.
- **Cofres en las procedurales:** las procedurales tienen marcadores `Chest` sin cofre. El sistema ya sirve: bastaría un `IslandChest` sobre esos marcadores.

← [[00 Inicio]] · [[GDD]] · [[Islas procedurales]] · [[Nodos de recursos]] · [[style]]
