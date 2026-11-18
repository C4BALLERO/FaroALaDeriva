---
tipo: diseño
fecha: 2026-11-06
tarea: F2-04
estado: vigente
tags: [faro, inventario, red, items, datos]
---

# Inventario

Inventario del guardafaros en red (tarea F2-04). Regla del [[GDD]] §2: **16 espacios + barra rápida de 6; los recursos se apilan hasta 50**. Los items y su pila máxima están en [[Items]]. Estado de la tarea en [[PROGRESS]].

## Layout de ranuras

Un solo `NetworkArray<ItemStack>` de 22 ranuras en `PlayerInventory` (componente del prefab `Player`):

| Índices | Zona | Notas |
| --- | --- | --- |
| 0–5 | Barra rápida | Teclas 1–6. `SelectedSlot` (en red) es una de estas |
| 6–21 | Mochila | 16 espacios |

- Cada ranura es un `ItemStack` (id + cantidad en 4 bytes). Id 0 o cantidad 0 = vacía.
- La pila máxima sale de `ItemData.MaxStack` (50 en todos los recursos actuales).
- Los tamaños (6 y 16) son constantes de código (`PlayerInventory.HotbarSize`, `BackpackSize`): el estado de red necesita una capacidad fija.

## Quién puede cambiar qué

- **Solo el host** cambia las ranuras. Todos los clientes leen el inventario de todos los jugadores.
- **Sistemas del host** (recolección, crafteo, [[Cofre compartido]], recompensas) usan la API de host.
- Las reglas de apilado (contar, hueco libre, añadir, quitar de una ranura) están en `ItemSlotOps`, común al inventario y al cofre.
- **El jugador** pide acciones (mover, partir, seleccionar). El cliente las manda por RPC al host, que las valida. Un cliente no puede pedir nada sobre el inventario de otro jugador: Fusion no deja enviar la RPC y el host además comprueba quién la manda.
- **Selección de la barra rápida:** teclas 1–6, rueda del ratón y cruceta del mando (acciones `Previous`/`Next`). Viaja en el input de red como ranura absoluta, así que el cliente la predice y no se duplica si se repite un input perdido.

## API (`FaroALaDeriva.Inventory.PlayerInventory`)

**Lectura (cualquier instancia):** `GetSlot(i)`, `SelectedSlot`, `SelectedStack`, `Count(id)`, `SpaceFor(id)`, `HasSpaceFor(id, n)`, `EmptySlotCount()`, `MaxStack(id)`, `ItemName(id)`.

**Host:**
- `TryAdd(id o ItemData, n, out remainder)`: primero rellena pilas del mismo item y luego ocupa ranuras vacías, en orden de índice (barra rápida y después mochila). Añade lo que quepa aunque no quepa todo. `remainder` = lo que no cupo. Devuelve `true` solo si cupo todo. Para "todo o nada", comprobar antes `HasSpaceFor`.
- `TryRemove(id o ItemData, n)`: todo o nada. Quita desde la última ranura hacia la primera: la mochila se vacía antes que la barra rápida.
- `TryRemoveFromSlot(ranura, id, n)` (F2-09): todo o nada, de una ranura concreta. Lo usa el [[Cofre compartido]].
- `Clear()`.

**Jugador dueño (las valida el host):**
- `RequestMove(from, to, amount = 0)`. Si `amount` es 0 o la pila entera, mueve la pila completa. Destino vacío: la mueve. Mismo item: combina hasta la pila máxima y lo que no cabe se queda en el origen. Otro item: intercambia, pero solo con la pila entera.
- `RequestSplit(from)`: parte la pila por la mitad. La mitad menor va a la primera ranura vacía. Hace falta una pila de 2 o más.
- `RequestSelectSlot(slot)`: selecciona una ranura de la barra rápida (0–5) desde UI o depuración.

**Eventos locales** (se lanzan en `Render` al cambiar el estado de red, en cada instancia): `OnInventoryChanged`, `OnSelectedSlotChanged(int)`. Al suscribirse hay que leer el estado actual: los eventos solo avisan de cambios. Para encontrar el inventario del jugador local: `PlayerInventory.Local` o el evento estático `OnLocalInventorySpawned`.

## Reglas

- **Muerte:** el inventario se **conserva** al caer como Alma y al reaparecer. El GDD no define pérdida de items y no se inventa ninguna.
- **Alma:** no puede mover ni partir pilas (el host lo rechaza con `PlayerLife.CanAct`). Sí puede cambiar la ranura seleccionada, porque eso no usa el item. Los sistemas del host sí pueden darle items (`TryAdd` no mira la vida). Quien recolecte o craftee debe comprobar `CanAct` antes.
- **Soltar items al mundo:** no existe todavía (no hay objetos de suelo).
- **Mover y partir** no se predicen en el cliente: el resultado llega con el estado del host (una ida y vuelta).

## Datos y depuración

- `Assets/_Game/Data/Inventory/InventoryConfig.asset`: invertir la rueda, registros en consola y la vista de depuración (`showDebugView`, tecla `F7`, tamaño de ranura, color de la seleccionada).
- **Vista de depuración** (OnGUI, no es la HUD): esquina superior derecha, con la mochila en 2×8 y la barra rápida debajo. La HUD real es de @ui (F2-10).
- **Comandos** para `script eval` (`FaroALaDeriva.Inventory.InventoryDebug`): `Give(id, n, playerId)`, `Remove`, `Clear`, `Dump()`, `Move(from, to, n)`, `Split(from)`, `Select(slot)`, `TryModifyOther()` y, con MPPM, `SendToClones("Move", 0, 6, 10)`.

![[inventario-debug.png]]
