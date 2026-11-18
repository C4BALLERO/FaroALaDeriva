---
tipo: diseño
fecha: 2026-11-17
tarea: F2-09
estado: vigente
tags: [faro, cofre, inventario, red, interaccion, datos]
---

# Cofre compartido

Cofre del piso 1 del faro (tarea F2-09). Regla del [[GDD]] §4: **el piso 1 (Base) desbloquea la mesa de trabajo, el cofre compartido y la cama**. Sirve para que los jugadores se pasen recursos: la prueba de hito F2-15 es "un jugador recolecta, el otro craftea con el cofre compartido". Inventario en [[Inventario]], recetas y mesa en [[Crafteo]], items en [[Items]]. Estado de la tarea en [[PROGRESS]].

![[cofre-compartido.png]]

## Capacidad

- **24 ranuras** (`StorageConfig.chestSlots`). Cada ranura apila hasta la pila máxima del item (`ItemData.MaxStack`: 50 en los recursos, 1 en herramientas y armas).
- El estado de red tiene una capacidad fija de **48 ranuras** (`SharedChest.MaxSlots`, 48 × 4 bytes). La config elige cuántas se usan (1–48) sin tocar código. Si se baja con una partida guardada, las ranuras que sobren dejan de verse.
- Se puede guardar **cualquier item**: recursos, herramientas y armas.

## Dónde está

- Prefab `Assets/_Game/Prefabs/Lighthouse/CofreCompartido.prefab` (placeholder low-poly de cubos): baúl de 1,1 × 0,62 × 0,68 m de madera media `#5A3B26` con tablas de la tapa de madera del faro, esquineras, flejes, bisagras y asas de hierro, y cerradura de latón `#8F7650` ([[style]]: nada amarillo). Un solo `BoxCollider` sólido en la raíz. `PuntoInteraccion` delante, a 0,7 m de altura (+Z = frente). La tapa (`Visual/Tapa`) tiene la bisagra atrás.
- En `Mar.unity` va como hijo de `Faro_Placeholder/Piso1_Base`, en la **cara diagonal a 315°** (entre P2 a 270° y P3 a 0°), con el fondo a ~0,24 m de la barrera del borde y el frente mirando a la torre. La mesa está en 225°, la rampa en 135° y la puerta en −Z: no tapa nada. Los puntos de aparición P2 y P3 quedan a ~3,9 m del centro del cofre.
- Lo coloca `ArtSource/Gameplay/Storage/StorageBuilder.cs` (idempotente: borra el cofre que haya bajo el faro y lo vuelve a poner). Orden de builders: `ItemsBuilder → ToolsVisualBuilder → CombatBuilder → ToolsBuilder → CraftingBuilder → StorageBuilder → PlayerBuilder`. **`LighthouseBuilder` rehace el faro entero y se lleva la mesa y el cofre:** después de él hay que ejecutar `CraftingBuilder` y `StorageBuilder`.

## Estado en red

- `SharedChest` (`NetworkBehaviour` + `IInteractable`) en el propio objeto del cofre: `[Networked, Capacity(48)] NetworkArray<ItemStack> Slots`.
- **Por qué en el objeto del cofre y no en un objeto de red propio:** el cofre es hijo del faro, que ya es un objeto de red de escena. Al guardar la escena, Fusion mete el `SharedChest` en el `NetworkObject` del faro (el builder lo comprueba). Así el cofre se balancea con el faro en todas las instancias sin `NetworkTransform`, no hay que spawnearlo, y quien entra tarde recibe el contenido junto con el resto del faro.
- Las reglas de apilado son las mismas que las del inventario. Están en una clase común, `ItemSlotOps` (`Count`, `SpaceFor`, `Add`, `RemoveFromSlot`), que ahora usan `PlayerInventory` y `SharedChest`. La API pública de `PlayerInventory` no cambia; solo se añadió `TryRemoveFromSlot` (host).
- **Tapa:** cada jugador tiene `PlayerStorage.OpenChestId` (`[Networked]`, lo escribe el host). La tapa se abre en local (en `Render`) si algún jugador tiene el cofre abierto; el jugador local la ve abrirse al instante. El host borra la marca si el jugador cae como Alma o se aleja.

## Flujo en red

1. El dueño pide desde `PlayerStorage` (en el prefab `Player`):
   - `RequestDeposit(cofre, ranuraInventario, cantidad = 0)`
   - `RequestWithdraw(cofre, ranuraCofre, cantidad = 0)`
   - `RequestDepositResources(cofre)`

   `cantidad = 0` significa la pila entera. En un cliente la petición va por RPC `InputAuthority → StateAuthority` **del propio jugador** (el cofre no tiene dueño). En el host se aplica directamente.
2. El host valida en este orden: el cofre existe (`NoChest`), el jugador no es Alma (`Soul`), está al alcance **medido en el host** con el faro moviéndose (2,2 m + 0,75 m de margen; `TooFar`), el índice es válido (`InvalidSlot`), la ranura de origen tiene algo (`EmptySlot`).
3. Aplica en el mismo tick: mide el hueco del destino, quita del origen exactamente lo que cabe y lo pone en el destino. No hay estados intermedios en red.
4. El resultado vuelve solo al que pidió (`OnStorageResult`, `StorageNotice`): acción, resultado, item y unidades movidas. El contenido se ve en todas las instancias por el estado de red (`SharedChest.OnChestChanged`).

## Reglas

- **Espacio, al depositar:** se apila primero en las pilas del mismo item y después en ranuras vacías. Si no cabe todo, entra lo que cabe y el resto se queda en la ranura del inventario (`Partial`). Si no cabe nada, `ChestFull` y nada cambia.
- **Espacio, al sacar:** igual que al recolectar (`TryAdd`: pilas del mismo item, después ranuras vacías, barra rápida primero). Lo que no cabe se queda en la ranura del cofre (`Partial`). Si no cabe nada, `InventoryFull` y nada cambia.
- **Depositar recursos:** pasa todas las ranuras de categoría `Resource`. Herramientas y armas se quedan en el inventario. Sin recursos: `NothingToDeposit`.
- **Alma:** no abre el cofre (no aparece el aviso) y el host rechaza sus peticiones (`Soul`). Si cae con el cofre abierto, la ventana se cierra.
- **Distancia:** E solo abre el cofre al alcance y delante del jugador. La ventana local se cierra si se aleja más de 2,2 + 0,5 m. El host rechaza peticiones a más de 2,2 + 0,75 m.
- **Concurrencia:** varios jugadores pueden tener el cofre abierto a la vez y todos ven los cambios al instante. El host aplica las peticiones una detrás de otra. Si dos jugadores sacan la misma ranura en el mismo tick, el primero se la lleva y el segundo recibe `EmptySlot` (o lo que quede). Nunca se duplica ni se pierde nada.
- **Seguridad:** un cliente no puede mover items del inventario de otro. La API lo rechaza (no es el dueño), Fusion no deja enviar la RPC ("Local simulation is not allowed to send this RPC") y el host además comprueba quién la manda.
- **Crafteo desde el cofre: no, de momento.** Las recetas solo usan el inventario de quien craftea. Para craftear con lo del cofre hay que sacarlo antes. Así el flujo de F2-15 se ve claro (uno deposita, el otro saca y craftea) y no hay que decidir de qué cofre se gasta. **Puerta abierta:** `CraftingRules.HasIngredients` y `PlayerCrafting.ApplyCraft` podrían sumar `SharedChest.Count` del cofre del piso y quitar con un `TryRemove` en el cofre en el mismo tick; es una decisión de diseño pendiente, no técnica.
- **Guardado:** aún no. El cofre empieza vacío en cada partida. `SharedChest.TryAdd`/`Clear`/`GetSlot` sirven para cargar y guardar (F5).

## Controles

- **E** junto al cofre: abre o cierra la ventana. El aviso dice "[E] Cofre compartido" o "[E] Cerrar Cofre compartido".
- **Escape** o el botón "Cerrar": cierra la ventana.
- Con la ventana abierta el cursor queda libre (`UiCursor`) y los clics no golpean.
- **Panel de depuración** (OnGUI, no es la ventana real de @ui): arriba a la izquierda, con las 24 ranuras del cofre, la mochila y la barra rápida.
  - Clic en una ranura del cofre: la saca. Clic en una del inventario: la deposita. Clic derecho: la mitad.
  - Botón "Depositar recursos".
  - Debajo se ve el último resultado.
  - Se apaga con `StorageConfig.showDebugPanel`.

## Datos

`Assets/_Game/Data/Storage/StorageConfig.asset` (lo crea `StorageBuilder`; se conserva si existe):

| Campo | Valor | Para qué |
| --- | --- | --- |
| `chestSlots` | 24 | Ranuras usadas (máx. 48) |
| `interactRange` | 2,2 m | Alcance desde el pecho del jugador a `PuntoInteraccion` |
| `hostRangeTolerance` | 0,75 m | Margen del host (latencia, balanceo) |
| `panelCloseExtraRange` | 0,5 m | Margen para cerrar la ventana al alejarse |
| `lidOpenAngle` / `lidSpeed` | 70° / 240°/s | Tapa |
| `logChanges` / `logRejected` | sí / sí | Registro del host en consola |
| `showDebugPanel`, `debugCloseKey`, `debugSlotSize`, `resultNoticeSeconds` | sí, Escape, 46 px, 3 s | Panel de depuración |

## Depuración

`FaroALaDeriva.Storage.StorageDebug`, para `script eval`:

| Comando | Dónde | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Cofre, usuarios, distancia de cada jugador e inventarios |
| `Fill(itemId, n)` / `Clear()` | Host | Llena o vacía el cofre |
| `Deposit(ranura, n, playerId)` / `Withdraw(ranura, n, playerId)` / `DepositResources()` | Dueño | Peticiones reales (RPC en cliente) |
| `TryForOther(ranura)` | Cliente | Debe fallar: depositar desde el inventario de otro |
| `Race(ranura)` | Host | Todos los jugadores sacan la misma ranura en el mismo tick |
| `GoToChest(playerId, distancia)` | Host | Pone al jugador delante del cofre |
| `Open()` / `Close()` / `Panel()` / `Last()` | Dueño | Ventana local, aviso, cursor / último resultado |
| `SendToClones("Withdraw", 0)` | Editor MPPM | Lo ejecuta el clon (`Deposit`, `Withdraw`, `DepositResources`, `DepositAs`, `TryForOther`, `Open`, `Close`, `PressInteract`, `Panel`, `Last`, `Dump`, `Leave`) |
| `RejoinClones()` | Editor MPPM | El clon que salió con `Leave` vuelve a entrar (prueba de entrar tarde) |

E y Alma: `CraftingDebug.PressInteract()` y `CraftingDebug.Kill(playerId)`.

## Pruebas

**Sin conexión** (`StartOfflineTest`, 2026-11-17):

- Lejos (8,6 m): `TooFar`, sin cambios. Al lado (0,7 m): aviso "[E] Cofre compartido"; E abre la ventana (cursor libre, tapa a 70°, `OpenChestId` en el host) y Escape la cierra (cursor bloqueado, tapa cerrada).
- Depositar 30 Madera y sacarla: el inventario vuelve igual (30 en la ranura 4).
- Apilado: 50 + 25 Madera con "Depositar recursos" dan 2 ranuras (50 y 25); 4 más llenan la segunda hasta 29.
- Cofre casi lleno (23 × 50 Piedra + 46 Madera): depositar 30 Madera mete 4 (`Partial`) y deja 26 en el inventario; otra vez: `ChestFull` sin cambios; "Depositar recursos": `ChestFull`.
- Inventario casi lleno: sacar 50 Madera mete 24 (`Partial`) y deja 26 en el cofre; sacar Piedra: `InventoryFull` sin cambios.
- Ranura 30 del cofre o 25 del inventario: `InvalidSlot`.
- Alejarse con la ventana abierta la cierra. E lejos no abre nada. Caer como Alma con la ventana abierta la cierra; después, `Soul` y E no hace nada.

**En red** (MPPM, escenario DosJugadores, anfitrión + clon):

- El anfitrión deposita 30 Madera; el clon ve el cofre con 30 Madera al momento.
- Clon lejos (3,7 m): `TooFar`. Al lado: E abre su ventana (cursor libre en el clon), el anfitrión ve la tapa abierta (1 usuario) y el clon saca las 30 Madera.
- Los dos con el cofre abierto a la vez: 2 usuarios en las dos instancias.
- **Uno recolecta, el otro craftea:** el clon se va a la mesa (su ventana del cofre se cierra sola) y craftea un remo-garrote con la Madera sacada del cofre (`Crafted`, le quedan 24).
- `Race(0)` con 30 Madera: el anfitrión `Moved` y el clon `EmptySlot` en el mismo tick (6316); no se duplica.
- Petición casi simultánea por RPC (clon y anfitrión sacan la misma ranura): uno `Moved`, el otro `EmptySlot`; la Madera total se conserva.
- El clon intenta depositar desde el inventario del anfitrión (API, `DepositAs` y RPC directa): rechazado; el inventario del anfitrión no cambia.
- Clon como Alma con el cofre abierto: su ventana se cierra, la tapa baja a 1 usuario y su petición recibe `Soul`.
- **Entrar tarde:** el clon sale (`Leave`), el anfitrión llena el cofre (75 Madera, 34 Piedra, un remo-garrote) y el clon vuelve a entrar (`RejoinClones`, como `[Player:3]`): ve exactamente el mismo contenido y, cuando el anfitrión abre el cofre, 1 usuario.
- El cofre está en el mismo sitio del faro en las dos instancias: es hijo de `Piso1_Base` en local (−3,92; 1,20; 3,92), yaw 135°, cargado de la misma escena. Su punto de interacción da en el anfitrión (−3,70; 1,82; 3,63) y (−3,63; 2,07; 3,61), y en el clon (−3,66; 2,00; 3,61) y (−3,64; 2,00; 3,60). La diferencia es solo el balanceo entre tiempos de render.

## Notas para tareas siguientes

- **F2-10 (ventana del cofre, @ui):** sustituir `PlayerStorageDebugView`. Datos:
  - `PlayerStorage.Local`, `OpenChest`, `OnChestOpenChanged`, `OnStorageResult`, `RequestDeposit`/`RequestWithdraw`/`RequestDepositResources`.
  - `SharedChest.SlotCount`, `GetSlot`, `OnChestChanged`, `UserCount`/`OnUsersChanged`, `ItemName`, `Database`.
  - Pedir cursor libre con `UiCursor.Request`. Luego apagar `StorageConfig.showDebugPanel`.
  - Si la ventana quiere arrastrar a una ranura concreta o reordenar dentro del cofre, hay que añadir esas peticiones (hoy el destino es automático: apilar y primera vacía).
- **F2-15 (prueba de hito):** el flujo "uno recolecta, el otro craftea" ya funciona. Uno deposita (o "Depositar recursos") y el otro saca y craftea en la mesa a ~7,7 m.
- **Guardado (F5):** guardar `GetSlot(i)` de las `SlotCount` ranuras y cargar con `Clear` + `TryAdd` (o una carga directa por ranura) en el host antes de que entren los clientes.
- **Más cofres (islas, recompensas):** `SharedChest` sirve para cualquier cofre con estado de red. Los de islas procedurales irán sobre los marcadores `Chest` ([[Islas procedurales]]) y necesitarán su propio objeto de red o un registro por semilla.
