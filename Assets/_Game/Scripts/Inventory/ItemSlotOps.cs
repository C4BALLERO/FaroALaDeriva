using System;
using FaroALaDeriva.Items;
using Fusion;

namespace FaroALaDeriva.Inventory
{
    // Reglas de apilado comunes a cualquier contenedor de ranuras en red (inventario F2-04, cofre F2-09).
    // Trabajan sobre un NetworkArray<ItemStack> y solo sobre sus primeras "length" ranuras (el cofre puede usar menos
    // ranuras que la capacidad fija del array). Sin red ni autoridad: quien escribe (Add, RemoveFromSlot) debe ser
    // el host; quien solo lee (Count, SpaceFor) vale en cualquier instancia.
    public static class ItemSlotOps
    {
        // Unidades totales de un item.
        public static int Count(NetworkArray<ItemStack> slots, int length, ushort itemId)
        {
            if (itemId == ItemStack.EmptyId)
            {
                return 0;
            }
            var total = 0;
            for (var i = 0; i < length; i++)
            {
                var stack = slots[i];
                if (stack.ItemId == itemId)
                {
                    total += stack.Count;
                }
            }
            return total;
        }

        // Unidades de un item que caben ahora (huecos de pilas del mismo item + ranuras vacías).
        public static int SpaceFor(NetworkArray<ItemStack> slots, int length, ushort itemId, int maxStack)
        {
            if (maxStack <= 0 || itemId == ItemStack.EmptyId)
            {
                return 0;
            }
            var space = 0;
            for (var i = 0; i < length; i++)
            {
                var stack = slots[i];
                if (stack.IsEmpty)
                {
                    space += maxStack;
                }
                else if (stack.ItemId == itemId && stack.Count < maxStack)
                {
                    space += maxStack - stack.Count;
                }
            }
            return space;
        }

        // Añade hasta "count" unidades: primero rellena pilas del mismo item y luego ocupa ranuras vacías, en orden de
        // índice, sin pasar de maxStack. Añade lo que quepa aunque no quepa todo. Devuelve lo que no cupo.
        public static int Add(NetworkArray<ItemStack> slots, int length, ushort itemId, int count, int maxStack)
        {
            var remainder = Math.Max(count, 0);
            if (maxStack <= 0 || itemId == ItemStack.EmptyId)
            {
                return remainder;
            }
            // 1) Pilas existentes del mismo item
            for (var i = 0; i < length && remainder > 0; i++)
            {
                var stack = slots[i];
                if (stack.ItemId != itemId || stack.Count >= maxStack)
                {
                    continue;
                }
                var put = Math.Min(maxStack - stack.Count, remainder);
                slots.Set(i, stack.WithCount(stack.Count + put));
                remainder -= put;
            }
            // 2) Ranuras vacías
            for (var i = 0; i < length && remainder > 0; i++)
            {
                if (!slots[i].IsEmpty)
                {
                    continue;
                }
                var put = Math.Min(maxStack, remainder);
                slots.Set(i, new ItemStack(itemId, put));
                remainder -= put;
            }
            return remainder;
        }

        // Quita "count" unidades de una ranura concreta solo si tiene ese item y al menos esa cantidad (todo o nada).
        public static bool RemoveFromSlot(NetworkArray<ItemStack> slots, int length, int slot, ushort itemId, int count)
        {
            if (slot < 0 || slot >= length || count <= 0 || itemId == ItemStack.EmptyId)
            {
                return false;
            }
            var stack = slots[slot];
            if (stack.ItemId != itemId || stack.Count < count)
            {
                return false;
            }
            slots.Set(slot, stack.WithCount(stack.Count - count));
            return true;
        }
    }
}
