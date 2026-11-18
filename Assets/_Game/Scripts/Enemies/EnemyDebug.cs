using System.Text;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Inventory;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Herramientas de prueba para los ecos (solo host). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Enemies.EnemyDebug.List()
    //   FaroALaDeriva.Enemies.EnemyDebug.DamageAll(10)
    //   FaroALaDeriva.Enemies.EnemyDebug.StunAll(3)
    //   FaroALaDeriva.Enemies.EnemyDebug.KillNearest(new UnityEngine.Vector3(20, 0, -5))
    //   FaroALaDeriva.Enemies.EnemyDebug.KillNearestAsPlayer()     // host: golpe final de jugador (da botín)
    //   FaroALaDeriva.Enemies.EnemyDebug.KillNearestAsPlayer(2)    // host: como el jugador con PlayerId 2
    public static class EnemyDebug
    {
        // Escribe en consola los cambios de estado y el daño recibido (lo activa EnemyDirector según su config).
        public static bool LogStates;
        // Escribe en consola cada botín entregado (quién, cuánto, cuánto se perdió).
        public static bool LogLoot = true;

        public static string List()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Enemigos: {EnemyRegistry.Count} (vivos {EnemyRegistry.AliveCount})");
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || brain.Object == null || !brain.Object.IsValid) continue;
                var p = brain.transform.position;
                sb.AppendLine($"  {brain.name} id={brain.Object.Id} isla={brain.HomeIsland} {brain.State} " +
                              $"vida={brain.Health:F0}/{brain.MaxHealth:F0} botín={brain.LootDropped} pos=({p.x:F1},{p.y:F2},{p.z:F1}) objetivo={brain.TargetId}");
            }
            return sb.ToString();
        }

        public static int DamageAll(float amount)
        {
            var count = 0;
            foreach (var brain in EnemyRegistry.All.ToArraySafe())
            {
                if (brain.ApplyDamage(amount, new DamageSource(DamageKind.Debug))) count++;
            }
            return count;
        }

        public static int StunAll(float seconds = -1f)
        {
            var count = 0;
            foreach (var brain in EnemyRegistry.All.ToArraySafe())
            {
                if (brain.Stun(seconds)) count++;
            }
            return count;
        }

        public static int KillAll()
        {
            var count = 0;
            foreach (var brain in EnemyRegistry.All.ToArraySafe())
            {
                if (brain.IsDead) continue;
                brain.Kill(new DamageSource(DamageKind.Debug));
                count++;
            }
            return count;
        }

        public static string DamageNearest(Vector3 point, float amount)
        {
            var brain = Nearest(point);
            if (brain == null) return "sin enemigos";
            brain.ApplyDamage(amount, new DamageSource(DamageKind.Debug, null, brain.transform.position));
            return $"{brain.name} vida {brain.Health:F0}/{brain.MaxHealth:F0} {brain.State}";
        }

        public static string StunNearest(Vector3 point, float seconds = -1f)
        {
            var brain = Nearest(point);
            if (brain == null) return "sin enemigos";
            brain.Stun(seconds);
            return $"{brain.name} {brain.State}";
        }

        public static string KillNearest(Vector3 point)
        {
            var brain = Nearest(point);
            if (brain == null) return "sin enemigos";
            brain.Kill(new DamageSource(DamageKind.Debug));
            return $"{brain.name} {brain.State}";
        }

        // Mata al eco vivo más cercano al jugador como si le hubiera dado el golpe final (Melee con el jugador como
        // atacante): pasa por la misma regla de botín que un golpe real. playerId = PlayerRef.PlayerId; -1 = local.
        public static string KillNearestAsPlayer(int playerId = -1)
        {
            var inventory = InventoryDebug.Find(playerId);
            if (inventory == null) return playerId < 0 ? "no hay jugador local" : $"no hay jugador {playerId}";
            if (!inventory.HasStateAuthority) return "KillNearestAsPlayer solo en el host";
            var brain = Nearest(inventory.transform.position);
            if (brain == null) return "sin enemigos";
            brain.Kill(new DamageSource(DamageKind.Melee, inventory.Object, brain.transform.position));
            return $"{brain.name} {brain.State} botín={brain.LootDropped} -> {inventory.Describe()}";
        }

        public static EnemyBrain Nearest(Vector3 point)
        {
            EnemyBrain best = null;
            var bestDistance = float.MaxValue;
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || brain.IsDead) continue;
                var d = (brain.transform.position - point).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = brain;
                }
            }
            return best;
        }

        // Copia: matar o despawnear modifica el registro mientras se recorre.
        private static EnemyBrain[] ToArraySafe(this System.Collections.Generic.IReadOnlyList<EnemyBrain> list)
        {
            var copy = new EnemyBrain[list.Count];
            for (var i = 0; i < copy.Length; i++) copy[i] = list[i];
            return copy;
        }
    }
}
