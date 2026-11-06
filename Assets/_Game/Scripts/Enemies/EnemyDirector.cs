using System.Collections.Generic;
using FaroALaDeriva.World.Islands;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Host: enemigos que viven en las islas procedurales (provisional hasta las oleadas nocturnas F3-06).
    // Objeto de red de escena en Mar.unity. Cuando IslandField termina de generar (o cambia la semilla),
    // construye la NavMesh de las islas y crea con Runner.Spawn un grupo por marcador EnemySpawn, respetando
    // el límite global de enemigos activos. Los clientes (también los que entran tarde) reciben los enemigos
    // como objetos de red normales: este componente no hace nada en ellos.
    public class EnemyDirector : NetworkBehaviour
    {
        [SerializeField] private IslandEnemySpawnConfig config;

        public static EnemyDirector Instance { get; private set; }
        public IslandEnemySpawnConfig Config => config;

        private ulong _builtLayout;
        private bool _capWarned;
        // Islas con grupo creado y desde cuándo están vacías (reaparición)
        private readonly Dictionary<int, float> _emptySince = new Dictionary<int, float>();
        private readonly HashSet<int> _populatedIslands = new HashSet<int>();
        private readonly List<IslandMarker> _markers = new List<IslandMarker>();
        private readonly int[] _aliveByIsland = new int[64];

        public override void Spawned()
        {
            Instance = this;
            if (config != null)
            {
                EnemyDebug.LogStates = config.logStateChanges;
            }
            if (HasStateAuthority && (config == null || config.enemyPrefab == null))
            {
                Debug.LogError("[EnemyDirector] Falta IslandEnemySpawnConfig o su enemyPrefab.", this);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            IslandNavMesh.Clear();
            _builtLayout = 0;
            if (Instance == this) Instance = null;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || config == null || config.enemyPrefab == null)
            {
                return;
            }
            var field = IslandField.Instance;
            if (field == null || !field.IsGenerated || field.LayoutHash == 0)
            {
                return;
            }
            if (field.LayoutHash != _builtLayout)
            {
                Rebuild(field);
            }
            if (config.respawnEnabled && config.spawnEnabled)
            {
                TickRespawn(field);
            }
        }

        // Islas nuevas: NavMesh nueva y grupos nuevos (los de la semilla anterior se quitan).
        private void Rebuild(IslandField field)
        {
            _builtLayout = field.LayoutHash;
            _capWarned = false;
            DespawnAll();
            _populatedIslands.Clear();
            _emptySince.Clear();

            var ms = IslandNavMesh.Build(field.Islands, config);
            if (config.logSpawns)
            {
                Debug.Log($"[EnemyDirector] NavMesh de {IslandNavMesh.IslandCount} islas en {ms:F1} ms.");
            }
            if (!config.spawnEnabled || !IslandNavMesh.IsBuilt)
            {
                return;
            }
            var total = 0;
            foreach (var island in field.Islands)
            {
                total += SpawnIslandGroups(field, island);
            }
            if (config.logSpawns)
            {
                Debug.Log($"[EnemyDirector] {total} enemigos en {_populatedIslands.Count} islas (activos {EnemyRegistry.Count}/{config.maxActiveEnemies}).");
            }
        }

        private int SpawnIslandGroups(IslandField field, ProceduralIsland island)
        {
            if (island == null)
            {
                return 0;
            }
            _markers.Clear();
            island.GetMarkers(IslandMarkerType.EnemySpawn, _markers);
            var groups = Mathf.Min(config.groupsPerIsland, _markers.Count);
            // Aleatorio del host por semilla e isla (los enemigos no necesitan ser deterministas entre instancias)
            var rng = new System.Random(field.Seed * 31 + island.Index * 7919 + Runner.Tick.Raw);
            var spawned = 0;
            for (var g = 0; g < groups; g++)
            {
                var marker = _markers[g];
                var size = rng.Next(config.groupSize.x, Mathf.Max(config.groupSize.x, config.groupSize.y) + 1);
                var home = marker.transform.position;
                for (var j = 0; j < size; j++)
                {
                    if (EnemyRegistry.Count >= config.maxActiveEnemies)
                    {
                        if (config.logSpawns && !_capWarned) Debug.LogWarning($"[EnemyDirector] Límite de {config.maxActiveEnemies} enemigos activos: no se crean más.");
                        _capWarned = true;
                        return spawned;
                    }
                    var angle = (j + (float)rng.NextDouble() * 0.5f) * Mathf.PI * 2f / size;
                    var radius = config.groupSpread * (0.5f + 0.5f * (float)rng.NextDouble());
                    var point = home + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                    if (!IslandNavMesh.Sample(point, 1f, out var position) || IslandNavMesh.FindIsland(position) != island.Index)
                    {
                        if (!IslandNavMesh.Sample(home, 1.5f, out position)) continue;
                    }
                    var rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    var islandIndex = island.Index;
                    Runner.Spawn(config.enemyPrefab, position, rotation, PlayerRef.None,
                        (runner, obj) => obj.GetComponent<EnemyBrain>().InitSpawn(islandIndex, home));
                    spawned++;
                }
            }
            if (spawned > 0)
            {
                _populatedIslands.Add(island.Index);
                if (config.logSpawns) Debug.Log($"[EnemyDirector] Isla {island.Index}: {spawned} enemigos en {groups} grupo(s).");
            }
            return spawned;
        }

        // Reaparición opcional: una isla que tuvo grupo y se quedó sin vivos lo recupera pasado respawnDelay.
        private void TickRespawn(IslandField field)
        {
            System.Array.Clear(_aliveByIsland, 0, _aliveByIsland.Length);
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain != null && !brain.IsDead && brain.HomeIsland >= 0 && brain.HomeIsland < _aliveByIsland.Length)
                {
                    _aliveByIsland[brain.HomeIsland]++;
                }
            }
            var now = Runner.Tick.Raw * Runner.DeltaTime;
            foreach (var island in field.Islands)
            {
                if (island == null || !_populatedIslands.Contains(island.Index) || island.Index >= _aliveByIsland.Length)
                {
                    continue;
                }
                if (_aliveByIsland[island.Index] > 0)
                {
                    _emptySince.Remove(island.Index);
                    continue;
                }
                if (!_emptySince.TryGetValue(island.Index, out var since))
                {
                    _emptySince[island.Index] = now;
                    continue;
                }
                if (now - since >= config.respawnDelay)
                {
                    _emptySince.Remove(island.Index);
                    SpawnIslandGroups(field, island);
                }
            }
        }

        private void DespawnAll()
        {
            var list = new List<EnemyBrain>(EnemyRegistry.All);
            foreach (var brain in list)
            {
                if (brain != null && brain.Object != null && brain.Object.IsValid && brain.HasStateAuthority)
                {
                    Runner.Despawn(brain.Object);
                }
            }
        }
    }
}
