---
tipo: diseño
fecha: 2026-11-17
tarea: F2-08
estado: vigente
tags: [faro, crafteo, recetas, mesa, interaccion, red, datos]
---

# Crafteo

Recetas y mesa de trabajo del piso 1 (tarea F2-08). Reglas del [[GDD]] §3 y §4: **se craftea en mesas que están en los pisos del faro** (obliga a volver a la base); unas 25 recetas en total, **desbloqueadas por zona y por piso**; categorías herramientas, armas, consumibles, trampas y piezas del faro. El piso 1 (Base) tiene la mesa de trabajo. Estado de la tarea en [[PROGRESS]].

![[mesa-de-trabajo.png]]

## Recetas iniciales

Solo con items que ya existen ([[Items]]) y recursos que ya se pueden conseguir ([[Nodos de recursos]]): **Madera y Piedra**. La **Fibra** aún no tiene nodo, así que ninguna receta la usa todavía (la red de pesca la llevará cuando exista su nodo).

| Id | Resultado | Ingredientes | Categoría | Mesa | Piso | Zona | Tiempo |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Hacha de madera (100) ×1 | 4 Madera + 2 Piedra | Herramienta | Mesa de trabajo | 1 | 1 | Instantáneo |
| 2 | Pico de madera (101) ×1 | 5 Madera | Herramienta | Mesa de trabajo | 1 | 1 | Instantáneo |
| 3 | Red de pesca (102) ×1 | 5 Madera | Herramienta | Mesa de trabajo | 1 | 1 | Instantáneo |
| 50 | Remo-garrote (150) ×1 | 6 Madera | Arma | Mesa de trabajo | 1 | 1 | Instantáneo |
| 51 | Arpón (151) ×1 | 5 Madera + 4 Piedra | Arma | Mesa de trabajo | 1 | 1 | Instantáneo |
| 52 | Linterna (152) ×1 | 4 Madera + 3 Fibra + 2 Aceite de Luz | Arma | Mesa de trabajo | 1 | 1 | Instantáneo |

- **La linterna (52, F3-08)** ya no lleva Metal (F3-12, decisión [[Metal solo en la Zona 2]]): 4 Madera + 3 Fibra + 2 Aceite de Luz. Ver [[Linterna]].
- **Trampas (Taller, piso 2, F4-09):** púas (150: 4 Piedra + 3 Metal + 2 Madera) y red (151: 6 Fibra + 2 Madera + 2 Piedra), con `unlockZone` 1. Ver [[Trampas]].
- **Recetas del Taller (piso 2, F3-12):** hacha, pico y red de metal (11–13) y espada de faro (53), en la mesa del Taller, con `unlockZone` 2. Tabla en [[Pisos del faro#Recetas del Taller]].
- **El pico no lleva Piedra:** sin pico no sale piedra ([[Nodos de recursos]]). Si llevara Piedra y se apagan las herramientas iniciales, nunca se podría hacer el primero.
- Orden natural de la partida: madera a mano → pico y red → piedra → hacha y arpón.
- Ids de receta (no cambiarlos ni reutilizarlos: viajan por RPC): **1–49** herramientas, **50–99** armas, **100–149** consumibles, **150–199** trampas, **200–249** piezas del faro. Son independientes de los ids de item.

## Datos

- `RecipeData` (`Assets/_Game/Data/Recipes/Receta_*.asset`): id, categoría (`Tool`, `Weapon`, `Consumable`, `Trap`, `LighthousePart`), resultado (`ItemData` + cantidad), ingredientes (`ItemData` + cantidad, **máx. 4**, sin repetir item), mesa (`CraftingStationType.Workbench`), piso requerido (1 = Base), zona de desbloqueo y tiempo de crafteo (0 = instantáneo; **aún no se aplica**, todas son instantáneas).
- `RecipeDatabase` (`Assets/_Game/Data/Recipes/RecipeDatabase.asset`): busca por id en O(1). Avisa en consola de huecos, ids 0 o duplicados, recetas sin resultado, ingredientes nulos, repetidos o de más, e items que no están en `ItemDatabase`. Acceso global: `NetworkLauncher.Instance.Settings.recipeDatabase`; `PlayerCrafting` también la tiene asignada.
- `CraftingConfig` (`Assets/_Game/Data/Crafting/CraftingConfig.asset`): alcance de las mesas (2,5 m), margen del host (0,75 m), margen para cerrar el panel (0,5 m), piso y zona desbloqueados (1 y 1, provisional), registro y panel de depuración.
- `InteractionConfig` (`Assets/_Game/Data/Interaction/InteractionConfig.asset`): altura del pecho (1 m), ángulo de frente (75°), ticks mínimos del bit de E, aviso de depuración.
- Todo lo crea `ArtSource/Gameplay/Crafting/CraftingBuilder.cs` (idempotente: si una receta existe solo fuerza id, categoría, resultado y mesa; los costes se ajustan en el Inspector).

## Mesa de trabajo

- Prefab `Assets/_Game/Prefabs/Lighthouse/MesaDeTrabajo.prefab` (placeholder low-poly de cubos): banco de 1,8 × 0,8 × 0,9 m con tablero de madera clara rojiza, patas y balda de madera del faro, martillo y serrucho de hierro, tablones y un tornillo de banco naranja (acento de [[style]]). Un solo `BoxCollider` sólido en la raíz; las piezas no tienen collider.
- Componente `CraftingStation`: tipo `Workbench`, piso 1, nombre "Mesa de trabajo", `PuntoInteraccion` en el borde delantero a 1 m de altura (+Z = frente).
- En `Mar.unity` va como hija de `Faro_Placeholder/Piso1_Base`: se mueve y se balancea con el faro en todas las instancias (no es objeto de red). Está en la cara diagonal a 225° (entre P1 y P2), con el fondo a 0,3 m de la barrera del borde y el frente mirando a la torre. Queda libre la puerta (−Z), la rampa (135°), el anillo de paso (2,4 m entre mesa y torre) y los puntos de aparición (~2,9 m a la esquina más cercana).
- **`LighthouseBuilder` rehace el faro entero y se lleva la mesa:** después de él hay que ejecutar `CraftingBuilder`.

## Interacción (E)

Sistema genérico y pequeño, pensado para reutilizarlo en el cofre (F2-09) y la lámpara (F2-14):

- `IInteractable`: `InteractPrompt` (texto), `InteractPoint`, `InteractRange`, `CanInteract(jugador)`, `InteractHost(jugador)` (estado de red, en el host) e `InteractLocal(jugador)` (solo en el dueño: abrir ventanas). Se registra en `InteractableRegistry` al activarse.
- `PlayerInteractor` (en el prefab `Player`): la acción `Interact` (E / botón norte del mando) viaja en el input de red como `PlayerButton.Interact` y cuenta solo al pulsar. Elige el interactuable más cercano **al alcance y delante** (cuerpo o cámara, 75°) desde el pecho del jugador. En el host llama a `InteractHost`; en el dueño, una sola vez por pulsación (ticks *forward*), a `InteractLocal`. Si hay algo "en uso" (`LocalFocus`, p. ej. la mesa con el panel abierto), E va a eso aunque ya no esté delante: E siempre cierra lo que abrió.
- El Alma no interactúa (`PlayerLife.CanAct`).
- Aviso de depuración `PlayerInteractPromptDebugView`: "[E] Mesa de trabajo" al estar cerca; "[E] Cerrar Mesa de trabajo" con el panel abierto.
- Se quitó la interacción *Hold* de la acción `Interact` en `InputSystem_Actions.inputactions`: ahora es una pulsación normal.

## Flujo en red

1. El dueño pide `PlayerCrafting.RequestCraft(recipeId)` (panel, futura UI o `CraftingDebug`). En un cliente va por RPC `InputAuthority → StateAuthority`; en el host se aplica directamente. Un cliente no puede pedir por otro: la API lo rechaza (no es el dueño), Fusion no deja enviar la RPC ("Local simulation is not allowed to send this RPC") y el host además comprueba quién la manda.
2. El host valida, en este orden: la receta existe (`UnknownRecipe`), el jugador no es Alma (`Soul`), está desbloqueada por piso y zona (`Locked`), hay una mesa del tipo de la receta en su piso o más arriba **al alcance medido en el host** (alcance 2,5 m + margen 0,75 m por latencia y balanceo; `NotAtStation`), tiene los ingredientes (`MissingIngredients`).
3. Aplica **todo o nada en el mismo tick**: copia las 22 ranuras (`PlayerInventory.CaptureSlots`), quita cada ingrediente (`TryRemove`) y añade el resultado (`TryAdd`). Si el resultado no cabe, deja las ranuras como estaban (`RestoreSlots`) y responde `NoSpace`: el estado de red no llega a cambiar.
4. **Espacio:** cuenta los huecos que dejan los ingredientes. Con el inventario lleno y, por ejemplo, 4 de Madera justas en una ranura, el hacha cabe ahí. Con la Madera en una pila de 50 (no se vacía ninguna ranura), `NoSpace`.
5. El resultado vuelve solo al que pidió por RPC `StateAuthority → InputAuthority` (`PlayerCrafting.OnCraftResult(CraftNotice)`): `Crafted`, `MissingIngredients`, `NoSpace`, `NotAtStation`, `Soul`, `Locked`, `UnknownRecipe`. El inventario se ve por su propio estado de red ([[Inventario]]).
6. Abrir y cerrar la mesa es **solo local** (`PlayerCrafting.OpenStation`, `OnStationChanged`): no es estado de red. El panel se cierra solo si el jugador se aleja (alcance + 0,5 m), cae como Alma o la mesa desaparece.

**Desbloqueo:** por ahora todas las recetas (piso 1, zona 1) están desbloqueadas. El chequeo ya existe: compara `requiredFloor`/`unlockZone` con `CraftingConfig.unlockedFloor`/`unlockedZone`. Cuando haya pisos (F3-12) y zonas, el sistema de progreso sustituirá esos dos valores.

## Panel de depuración (no es la ventana de @ui)

- `PlayerCraftingDebugView` (OnGUI, arriba a la izquierda): recetas de la mesa abierta con coste ("Madera 3/4 · Piedra 2/2"), en verde las que se pueden hacer, gris las bloqueadas, botón **Craftear** y el último resultado unos segundos.
- Se apaga con `CraftingConfig.showDebugPanel` (E sigue abriendo la mesa, pero no se dibuja nada ni se libera el cursor).
- **Cursor:** mientras el panel está abierto pide cursor libre (`UiCursor`): `ThirdPersonCamera` no lo bloquea al hacer clic y `PlayerInputProvider` no convierte clics en golpes. Al cerrarlo, la cámara vuelve a bloquear el cursor y el clic del botón "Cerrar" tampoco golpea (ya no es un clic nuevo).

## Controles

| Tecla | Acción |
| --- | --- |
| E (mando: botón norte) | Usar la mesa: abre o cierra el panel |
| Clic en "Craftear" | Pide la receta al host |
| Escape (`CraftingConfig.debugCloseKey`) o botón "Cerrar" | Cierra el panel |

## Herramientas y armas iniciales provisionales

Siguen **encendidas** (decisión del usuario cuando apagarlas). Para apagarlas:

- `Assets/_Game/Data/Gathering/GatheringConfig.asset` → `giveStarterTools = false` (hacha, pico y red en las teclas 2–4).
- `Assets/_Game/Data/Combat/CombatConfig.asset` → `giveStarterWeapon = false` (remo-garrote en la tecla 1).

Con ambas apagadas, el jugador empieza sin nada: madera a mano en árboles y restos → pico (5 Madera) → piedra.

## Comandos de depuración

Para `script eval` del Unity CLI (`FaroALaDeriva.Crafting.CraftingDebug.`):

| Comando | Dónde | Qué hace |
| --- | --- | --- |
| `List()` | Cualquiera | Recetas, coste y lo que tiene el jugador local |
| `Stations()` | Cualquiera | Mesas, su punto y la distancia de cada jugador |
| `Craft(id)` / `Craft(id, playerId)` | Dueño | Pide la receta (con otro `playerId`, debe rechazarse) |
| `TryCraftForOther(id)` | Cliente | Prueba de seguridad: API y RPC sobre el crafteo de otro |
| `GiveIngredients(id, playerId, veces)` | Host | Da los ingredientes de una receta |
| `GoToStation(playerId, distancia)` | Host | Pone al jugador delante de la mesa |
| `SetUnlocked(piso, zona)` | Host | En memoria; `-1` = lo de `CraftingConfig` |
| `Kill(playerId)` | Host | Deja al jugador como Alma |
| `PressInteract()` | Dueño | Pulsa E por el input de red real |
| `Panel()` / `Last()` | Dueño | Mesa abierta, aviso, cursor / último resultado |
| `SendToClones("Craft", id)` | Editor MPPM | Lo ejecuta el clon (`Craft`, `CraftAs`, `TryCraftForOther`, `PressInteract`, `Panel`, `Last`, `List`, `Stations`) |

## Pruebas

**Sin conexión** (`StartOfflineTest`, 2026-11-17):

- Lejos de la mesa (3,57 m): `NotAtStation`, con y sin ingredientes, sin cambios.
- E lejos: no abre nada. Junto a la mesa (0,84 m): aviso "[E] Mesa de trabajo"; E (tecla real y por input de red) abre y cierra el panel; Escape lo cierra.
- Hacha junto a la mesa: quita exactamente 4 Madera y 2 Piedra y da 1 hacha. Repetir sin ingredientes: `MissingIngredients` sin cambios.
- Inventario lleno con Madera y Piedra en pilas de 50: `NoSpace`, inventario idéntico. Lleno con 4 Madera y 2 Piedra justas: `Crafted` (el hacha ocupa el hueco).
- `Locked` con piso 0 o zona 0; `UnknownRecipe` con id 999; Alma: `Soul` y sin aviso; el panel se cierra al caer como Alma y al alejarse.
- Clic izquierdo con el panel abierto: no golpea (`AttackCount` igual) ni bloquea el cursor; con el panel cerrado, el mismo clic sí golpea (control). Cerrar el panel con el botón pulsado y soltar: no golpea.

**En red** (MPPM, escenario DosJugadores, anfitrión + clon):

- Clon lejos: `NotAtStation`. Clon junto a la mesa: E abre su panel (cursor libre en el clon) y craftea el hacha; su inventario recibe el hacha y pierde los ingredientes, visto igual en host y clon.
- Dos peticiones del clon en el mismo tick con ingredientes para un arpón: una `Crafted` y otra `MissingIngredients` (mismo tick en el host).
- El clon intenta craftear para el anfitrión (API, `CraftAs` y RPC directa): rechazado; el inventario del anfitrión no cambia.
- Clon como Alma: `Soul`. Clon con el inventario lleno: `NoSpace` sin cambios. Clon pulsa E lejos: nada.
- La mesa es hija de `Piso1_Base` en local (−3,82; 1,20; −3,82), yaw 45°, en las dos instancias; su punto de interacción en el mismo instante: (−3,55; 2,01; −3,49) en el host y (−3,53; 2,06; −3,48) en el clon (diferencia del balanceo entre tiempos de render).

## Notas para tareas siguientes

- **F2-09 (cofre):** hecho, ver [[Cofre compartido]]. Las recetas solo usan el inventario: para craftear con lo del cofre hay que sacarlo antes.
- **F2-10 (HUD/ventana de crafteo, @ui):** sustituir `PlayerCraftingDebugView` y `PlayerInteractPromptDebugView`. Datos: `PlayerCrafting.OpenStation`, `OnStationChanged`, `OnCraftResult`, `RequestCraft`, `Database`, `UnlockedFloor/Zone`, `CraftingRules.HasIngredients/IsUnlocked`; aviso con `PlayerInteractor.LocalTarget/LocalFocus` y sus eventos. Pedir cursor libre con `UiCursor.Request(this, true/false)`. Luego apagar `showDebugPanel` y `showDebugPrompt`.
- **F2-14 (lámpara):** `IInteractable` en la lámpara; el encendido es estado de red, en `InteractHost`.
- **F3-10 (bote):** el bote **no** es una receta de la mesa: no es un item de inventario. Se repone en el amarre del faro pagando 10 Madera con E. Ver [[Bote de remos]].
- **F3-12 (pisos, hecho):** ver [[Pisos del faro]]. `CraftingStationType.Workshop = 1` (Taller); mesa del Taller en el piso 2. El piso desbloqueado sale del faro (`LighthouseFloors.Floors`) y la zona es la mayor entre `CraftingConfig.unlockedZone` y `DayNightCycle.Zone`. `CraftingConfig.unlockedFloor` solo se usa si no hay faro en la escena. `CraftingBuilder` ya no borra la mesa del Taller ni quita de `RecipeDatabase` las recetas que no son suyas.
