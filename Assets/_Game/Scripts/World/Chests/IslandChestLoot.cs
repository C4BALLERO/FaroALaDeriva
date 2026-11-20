using System;
using FaroALaDeriva.Items;
using FaroALaDeriva.World.Islands;
using UnityEngine;

namespace FaroALaDeriva.World.Chests
{
    // Tabla de botín de un cofre de isla (F3-11). Cada entrada sale con su probabilidad y una cantidad (min, max).
    // Como mucho IslandChestNetState.SlotsPerChest entradas (una pila por entrada). Si no sale ninguna, sale la primera.
    // La tira el host una sola vez por partida y cofre, con un aleatorio derivado de la semilla de islas y el ChestId.
    [CreateAssetMenu(fileName = "IslandChestLoot", menuName = "Faro a la Deriva/World/Island Chest Loot")]
    public class IslandChestLoot : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public ItemData item;
            [Tooltip("Unidades (min, max incluidos).")]
            public Vector2Int amount;
            [Range(0f, 1f)] public float chance;
        }

        [SerializeField] private Entry[] entries = new Entry[0];

        public Entry[] Entries => entries;

        // Rellena 'ids' y 'counts' (longitud >= entradas). Devuelve cuántas pilas salieron.
        public int Roll(IslandRandom rng, ushort[] ids, int[] counts)
        {
            var n = 0;
            for (var i = 0; i < entries.Length && n < ids.Length; i++)
            {
                // Siempre las mismas dos tiradas por entrada: cambiar una no desplaza las demás
                var roll = rng.Value();
                var amountRoll = rng.Value();
                var entry = entries[i];
                if (entry.item == null || roll >= entry.chance)
                {
                    continue;
                }
                var min = Mathf.Max(1, entry.amount.x);
                var max = Mathf.Max(min, entry.amount.y);
                ids[n] = entry.item.Id;
                counts[n] = Mathf.Min(max, min + Mathf.FloorToInt(amountRoll * (max - min + 1)));
                n++;
            }
            if (n == 0 && entries.Length > 0 && entries[0].item != null && ids.Length > 0)
            {
                ids[0] = entries[0].item.Id;
                counts[0] = Mathf.Max(1, entries[0].amount.x);
                n = 1;
            }
            return n;
        }

#if UNITY_EDITOR
        public void EditorSetEntries(Entry[] newEntries)
        {
            entries = newEntries;
        }
#endif
    }
}
