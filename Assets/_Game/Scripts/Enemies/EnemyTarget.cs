using System.Collections.Generic;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Un posible objetivo de los ecos (por ahora, los guardafaros). Solo se usa en el host.
    public readonly struct EnemyTarget
    {
        public readonly NetworkObject Object;
        public readonly PlayerHealth Health;
        public readonly PlayerMovement Movement;

        public EnemyTarget(NetworkObject obj, PlayerHealth health, PlayerMovement movement)
        {
            Object = obj;
            Health = health;
            Movement = movement;
        }

        public bool IsValid => Object != null && Object.IsValid && Health != null;
        public NetworkId Id => IsValid ? Object.Id : default;
        public Vector3 Position => Object.transform.position;
        // Punto al que mirar / golpear (pecho del guardafaros).
        public Vector3 AimPoint => Position + Vector3.up * 0.9f;
        // Vivo y fuera del estado Alma (F2-02): un Alma no es objetivo y los que lo perseguían lo sueltan.
        public bool IsAlive => IsValid && Health.IsAlive;
        public bool IsSwimming => Movement != null && Movement.IsSwimming;
        public IDamageable Damageable => Health;
    }

    // Lista de objetivos del tick actual, compartida por todos los enemigos (se rehace una vez por tick).
    public static class EnemyTargeting
    {
        private static readonly List<EnemyTarget> Targets = new List<EnemyTarget>();
        private static NetworkRunner _runner;
        private static int _tick = -1;

        public static IReadOnlyList<EnemyTarget> Get(NetworkRunner runner)
        {
            var tick = runner.Tick.Raw;
            if (runner == _runner && tick == _tick)
            {
                return Targets;
            }
            _runner = runner;
            _tick = tick;
            Targets.Clear();
            foreach (var player in runner.ActivePlayers)
            {
                if (!runner.TryGetPlayerObject(player, out var obj) || obj == null)
                {
                    continue;
                }
                var health = obj.GetComponent<PlayerHealth>();
                if (health == null)
                {
                    continue;
                }
                Targets.Add(new EnemyTarget(obj, health, obj.GetComponent<PlayerMovement>()));
            }
            return Targets;
        }

        public static EnemyTarget Find(NetworkRunner runner, NetworkId id)
        {
            if (!id.IsValid)
            {
                return default;
            }
            foreach (var target in Get(runner))
            {
                if (target.Id == id) return target;
            }
            return default;
        }

        // Objetivo a partir de quien hizo daño (si es un guardafaros).
        public static EnemyTarget FromAttacker(NetworkRunner runner, NetworkObject attacker)
        {
            return attacker != null && attacker.IsValid ? Find(runner, attacker.Id) : default;
        }
    }
}
