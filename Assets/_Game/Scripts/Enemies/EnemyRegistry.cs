using System.Collections.Generic;

namespace FaroALaDeriva.Enemies
{
    // Enemigos activos en esta instancia (host y clientes). Lo usan el límite de 40, la separación del grupo
    // y las herramientas de depuración. Se rellena en Spawned/Despawned de EnemyBrain.
    public static class EnemyRegistry
    {
        private static readonly List<EnemyBrain> Active = new List<EnemyBrain>();

        public static IReadOnlyList<EnemyBrain> All => Active;
        public static int Count => Active.Count;

        // Vivos (no Dead): los que cuentan para el límite.
        public static int AliveCount
        {
            get
            {
                var count = 0;
                foreach (var brain in Active)
                {
                    if (brain != null && !brain.IsDead) count++;
                }
                return count;
            }
        }

        public static void Add(EnemyBrain brain)
        {
            if (!Active.Contains(brain)) Active.Add(brain);
        }

        public static void Remove(EnemyBrain brain)
        {
            Active.Remove(brain);
        }
    }
}
