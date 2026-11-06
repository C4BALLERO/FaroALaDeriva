using System.Collections.Generic;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Pool de instancias temporales del material de los ecos (destello, aturdido, disolución).
    // Al devolverlas se copian otra vez del original, así no arrastran valores de otro eco.
    public static class EnemyMaterialPool
    {
        private static readonly Dictionary<Material, Stack<Material>> Pools = new Dictionary<Material, Stack<Material>>();

        public static Material Get(Material source)
        {
            if (Pools.TryGetValue(source, out var pool) && pool.Count > 0)
            {
                var pooled = pool.Pop();
                if (pooled != null) return pooled;
            }
            return new Material(source) { name = source.name + " (Eco FX)" };
        }

        public static void Release(Material source, Material instance)
        {
            if (source == null || instance == null) return;
            instance.CopyPropertiesFromMaterial(source);
            if (!Pools.TryGetValue(source, out var pool))
            {
                pool = new Stack<Material>();
                Pools.Add(source, pool);
            }
            pool.Push(instance);
        }
    }
}
