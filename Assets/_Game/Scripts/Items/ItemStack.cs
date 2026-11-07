using System;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Items
{
    // Un espacio de inventario: qué item y cuántas unidades. Blittable, apto para [Networked] y NetworkArray<ItemStack>.
    // Id y cantidad van empaquetados en un solo uint (4 bytes = una palabra de Fusion): el weaver de Fusion
    // alinea cada campo a 4 bytes, así que dos ushort separados ocuparían 8. ItemId 0 o Count 0 = vacío.
    // Inmutable: para cambiarlo se crea otro (constructor o WithCount).
    [Serializable]
    public struct ItemStack : INetworkStruct, IEquatable<ItemStack>
    {
        public const ushort EmptyId = 0;
        // Tope técnico de Count; el límite real de diseño es ItemData.MaxStack.
        public const int MaxCount = ushort.MaxValue;

        // Bits 0–15: ItemId. Bits 16–31: Count.
        [SerializeField] private uint packed;

        public static ItemStack Empty => default;

        public ItemStack(ushort itemId, int count)
        {
            packed = itemId == EmptyId || count <= 0
                ? 0u
                : itemId | ((uint)Math.Min(count, MaxCount) << 16);
        }

        public ushort ItemId => (ushort)(packed & 0xFFFF);
        public int Count => (int)(packed >> 16);

        public bool IsEmpty => packed == 0u;

        // Misma pila con otra cantidad (<= 0 deja el espacio vacío).
        public ItemStack WithCount(int count) => new ItemStack(ItemId, count);

        public bool Equals(ItemStack other) => packed == other.packed;
        public override bool Equals(object obj) => obj is ItemStack other && Equals(other);
        public override int GetHashCode() => (int)packed;

        public static bool operator ==(ItemStack a, ItemStack b) => a.packed == b.packed;
        public static bool operator !=(ItemStack a, ItemStack b) => a.packed != b.packed;

        public override string ToString() => IsEmpty ? "(vacío)" : $"{ItemId} x{Count}";
    }
}
