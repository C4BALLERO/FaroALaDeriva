using System.Collections.Generic;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.World;
using FaroALaDeriva.World.Islands;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Host: enemigos que viven en las islas procedurales y aparición de ecos en el mar (oleadas F3-06, depuración).
    // Objeto de red de escena en Mar.unity. Cuando IslandField termina de generar (o cambia la semilla),
    // construye la NavMesh de las islas y crea con Runner.Spawn un grupo por marcador EnemySpawn, respetando
    // el límite global de enemigos activos. Los clientes (también los que entran tarde) reciben los enemigos
    // como objetos de red normales: este componente no hace nada en ellos.
    // Las oleadas nocturnas (F3-06) las programa NightWaveDirector (mismo objeto) y crea sus ecos con HostSpawnAtSea.
    // La aparición provisional de Trepadores de F3-05 se quitó en F3-06.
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
            if (!HasStateAuthority || config == null)
            {
                return;
            }
            if (config.enemyPrefab == null)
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

#if UNITY_EDITOR
        public override void Render()
        {
            // Órdenes de depuración llegadas por MPPM (EnemyDebug.SendToClones)
            EnemyDebug.PumpMppmCommands();
        }
#endif

        // ---------- Aparición en el mar (oleadas F3-06 y depuración) ----------

        public int MaxActiveEnemies => config != null ? config.maxActiveEnemies : 40;
        public bool IsFull => EnemyRegistry.Count >= MaxActiveEnemies;

        // Host: crea un Trepador en el mar a 'distance' m del faro (<= 0: la de la config) en el rumbo dado
        // (grados en el mundo: 0 = norte/+Z, 90 = este/+X). Respeta el límite de enemigos activos. Depuración.
        public EnemyBrain HostSpawnClimber(float bearingDegrees, float distance = -1f)
        {
            if (config == null || config.climberPrefab == null)
            {
                return null;
            }
            if (distance <= 0f) distance = config.climberSpawnDistance;
            var brain = HostSpawnAtSea(config.climberPrefab, bearingDegrees, distance);
            if (brain == null && HasStateAuthority && config.logSpawns && IsFull)
            {
                Debug.LogWarning($"[EnemyDirector] Límite de {config.maxActiveEnemies} enemigos activos: no sale el Trepador.");
            }
            if (config.logSpawns && brain != null)
            {
                Debug.Log($"[EnemyDirector] Trepador {brain.name} a {distance:F0} m, rumbo {Mathf.Repeat(bearingDegrees, 360f):F0}° " +
                          $"(activos {EnemyRegistry.Count}/{config.maxActiveEnemies}).");
            }
            return brain;
        }

        // Host: crea un eco de 'prefab' en la superficie del mar a 'distance' m del centro del faro en el rumbo dado,
        // mirando al faro. Sin isla de origen (HomeIsland -1). null si no es el host o el límite está lleno.
        public EnemyBrain HostSpawnAtSea(NetworkObject prefab, float bearingDegrees, float distance)
        {
            if (!HasStateAuthority || prefab == null || IsFull)
            {
                return null;
            }
            var center = LighthouseCenter;
            var direction = Quaternion.Euler(0f, bearingDegrees, 0f) * Vector3.forward;
            var position = center + direction * Mathf.Max(1f, distance);
            position.y = SeaWaves.Height(position.x, position.z, Runner.Tick.Raw * (double)Runner.DeltaTime);
            var rotation = Quaternion.LookRotation(-direction, Vector3.up);
            var spawned = Runner.Spawn(prefab, position, rotation, PlayerRef.None,
                (runner, obj) => obj.GetComponent<EnemyBrain>().InitSpawn(-1, position));
            return spawned != null ? spawned.GetComponent<EnemyBrain>() : null;
        }

        // Centro del faro en el mundo (su ancla, sin el balanceo). F4-02: el faro navega; es el ancla del tick actual.
        public static Vector3 LighthouseCenter
        {
            get
            {
                var state = LighthouseState.Instance;
                var floater = state != null ? state.GetComponent<LighthouseFloat>() : null;
                return floater != null ? floater.CurrentAnchor : Vector3.zero;
            }
        }

        // Host: vuelve a crear el grupo de cada isla que lo tuvo y se quedó sin ecos (WaveSchedule.repopulateIslandsAtDawn).
        public int HostRepopulateIslands()
        {
            var field = IslandField.Instance;
            if (!HasStateAuthority || config == null || !config.spawnEnabled || config.enemyPrefab == null
                || field == null || !field.IsGenerated || !IslandNavMesh.IsBuilt)
            {
                return 0;
            }
            CountAliveByIsland();
            var total = 0;
            foreach (var island in field.Islands)
            {
                if (island == null || !_populatedIslands.Contains(island.Index) || island.Index >= _aliveByIsland.Length
                    || _aliveByIsland[island.Index] > 0)
                {
                    continue;
                }
                _emptySince.Remove(island.Index);
                total += SpawnIslandGroups(field, island);
            }
            if (config.logSpawns)
            {
                Debug.Log($"[EnemyDirector] Islas repobladas al amanecer: {total} enemigos (activos {EnemyRegistry.Count}/{config.maxActiveEnemies}).");
            }
            return total;
        }

        private void CountAliveByIsland()
        {
            System.Array.Clear(_aliveByIsland, 0, _aliveByIsland.Length);
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain != null && !brain.IsDead && brain.HomeIsland >= 0 && brain.HomeIsland < _aliveByIsland.Length)
                {
                    _aliveByIsland[brain.HomeIsland]++;
                }
            }
        }

        private float Now => Runner.Tick.Raw * Runner.DeltaTime;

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
            CountAliveByIsland();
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
