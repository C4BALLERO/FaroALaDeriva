using System.Text;
using FaroALaDeriva.Combat;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Herramientas de prueba para los ecos (solo host). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Enemies.EnemyDebug.List()
    //   FaroALaDeriva.Enemies.EnemyDebug.DamageAll(10)
    //   FaroALaDeriva.Enemies.EnemyDebug.StunAll(3)
    //   FaroALaDeriva.Enemies.EnemyDebug.KillNearest(new UnityEngine.Vector3(20, 0, -5))
    public static class EnemyDebug
    {
        // Escribe en consola los cambios de estado y el daño recibido (lo activa EnemyDirector según su config).
        public static bool LogStates;

        public static string List()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Enemigos: {EnemyRegistry.Count} (vivos {EnemyRegistry.AliveCount})");
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || brain.Object == null || !brain.Object.IsValid) continue;
                var p = brain.transform.position;
                sb.AppendLine($"  {brain.name} id={brain.Object.Id} isla={brain.HomeIsland} {brain.State} " +
                              $"vida={brain.Health:F0}/{brain.MaxHealth:F0} pos=({p.x:F1},{p.y:F2},{p.z:F1}) objetivo={brain.TargetId}");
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
