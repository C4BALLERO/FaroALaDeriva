using System;
using System.Collections.Generic;
using FaroALaDeriva.World.Zones;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.World.Islands
{
    // Campo de islas procedurales alrededor del faro (objeto de red de escena en Mar.unity).
    // Solo se sincroniza la semilla: el host la elige al crear la partida y cada instancia genera las
    // islas en local (estáticas, sin NetworkObject). Un cliente que entra tarde recibe la semilla con el
    // estado inicial y genera igual. Si el host cambiara la semilla, todas regeneran.
    //
    // F4-04 (zonas): el host guarda además la semilla base de la partida, la zona y el centro de la zona (donde ancló
    // el faro al cruzar el borde). Seed es la semilla de las islas de la zona actual: en la Zona 1 es la base tal cual
    // (mismas islas y hashes que antes de F4-04); en las demás sale de mezclar base, zona y ZoneProfile.seedSalt.
    // Al pasar de zona cambian Seed, Zone y ZoneOrigin en el mismo tick: todas las instancias borran las islas de la
    // zona anterior y generan las nuevas con el IslandGenConfig de la zona, alrededor de ZoneOrigin. Nodos, cofres,
    // NavMesh y ecos de isla ya se rehacían al cambiar la semilla.
    public class IslandField : NetworkBehaviour
    {
        [Tooltip("Generador de la Zona 1 (y de cualquier zona sin ZoneProfile.islands).")]
        [SerializeField] private IslandGenConfig config;

        // 0 = aún sin elegir. Semilla de las islas de la zona actual.
        [Networked] public int Seed { get; private set; }
        // Semilla de la partida (la de la Zona 1).
        [Networked] public int BaseSeed { get; private set; }
        // Zona de las islas (1..) y centro de la zona en el plano XZ de mundo (la Zona 1 en el origen).
        [Networked] public int Zone { get; private set; }
        [Networked] public Vector2 ZoneOrigin { get; private set; }

        public static IslandField Instance { get; private set; }

        // Generador de las islas generadas ahora (el de su zona).
        public IslandGenConfig Config => _activeConfig != null ? _activeConfig : config;
        public IslandGenConfig BaseConfig => config;
        // Zona y centro de las islas generadas en esta instancia (pueden ir un frame detrás del estado de red).
        public int GeneratedZone => _generatedZone;
        public Vector2 GeneratedOrigin => _generatedOrigin;
        public ZoneProfile GeneratedProfile => _activeProfile;
        public bool IsGenerated => _generatedSeed != 0;
        public IReadOnlyList<ProceduralIsland> Islands => _islands;
        public ulong LayoutHash { get; private set; }

        // Se lanza en local cada vez que se generan las islas (con la semilla nueva).
        public event Action<IslandField> OnGenerated;
        // Se lanza en local justo antes de borrar las islas (cambio de semilla o Despawned).
        public event Action<IslandField> OnCleared;

        private readonly List<ProceduralIsland> _islands = new List<ProceduralIsland>();
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private Transform _root;
        private int _generatedSeed;
        private int _generatedZone;
        private Vector2 _generatedOrigin;
        private IslandGenConfig _activeConfig;
        private ZoneProfile _activeProfile;
        private ZoneDirector _zones;

        private void Awake()
        {
            _zones = GetComponent<ZoneDirector>();
        }

        public override void Spawned()
        {
            Instance = this;
            if (HasStateAuthority && Seed == 0)
            {
                BaseSeed = PickSeed();
                Zone = 1;
                ZoneOrigin = Vector2.zero;
                Seed = SeedForZone(BaseSeed, 1);
            }
            TryGenerate();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            Clear();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Solo comprueba si llegó una semilla nueva (visual/estático: no es lógica de simulación).
        public override void Render()
        {
            TryGenerate();
        }

        // Host: cambia la semilla de la partida (las islas de la zona actual se regeneran en todas las instancias).
        public void SetSeed(int seed)
        {
            if (!HasStateAuthority)
            {
                return;
            }
            BaseSeed = seed == 0 ? 1 : seed;
            Seed = SeedForZone(BaseSeed, Mathf.Max(1, Zone));
        }

        // Host (F4-04): pasa las islas a otra zona, centradas en 'origin' (donde está el faro). Lo llama ZoneDirector.
        public void HostSetZone(int zone, Vector2 origin)
        {
            if (!HasStateAuthority)
            {
                return;
            }
            zone = Mathf.Max(1, zone);
            if (BaseSeed == 0)
            {
                BaseSeed = Seed != 0 ? Seed : PickSeed();
            }
            Zone = zone;
            ZoneOrigin = origin;
            Seed = SeedForZone(BaseSeed, zone);
        }

        // Semilla de las islas de una zona. Zona 1 = la base (no cambia nada de F4-01/F3-11). Determinista.
        public int SeedForZone(int baseSeed, int zone)
        {
            if (zone <= 1)
            {
                return baseSeed;
            }
            var profile = ProfileFor(zone);
            var salt = profile != null ? profile.seedSalt : 0;
            var mixed = (int)(new IslandRandom(baseSeed).Fork(0x2A0E + zone * 7919 + salt).NextULong() & 0x7FFFFFFF);
            if (mixed == baseSeed)
            {
                mixed ^= 0x5A5A5A5;
            }
            return mixed == 0 ? 1 : mixed;
        }

        public ZoneProfile ProfileFor(int zone)
        {
            var catalog = _zones != null ? _zones.Catalog : null;
            return catalog != null ? catalog.Get(zone) : null;
        }

        private int PickSeed()
        {
            if (config != null && config.useFixedSeed)
            {
                return config.fixedSeed == 0 ? 1 : config.fixedSeed;
            }
            // Semilla nueva por partida (no UnityEngine.Random: el generador solo usa la semilla)
            var seed = Guid.NewGuid().GetHashCode();
            return seed == 0 ? 1 : seed;
        }

        private void TryGenerate()
        {
            var seed = Seed;
            var zone = Mathf.Max(1, Zone);
            var origin = ZoneOrigin;
            if (seed == 0 || (seed == _generatedSeed && zone == _generatedZone && origin == _generatedOrigin))
            {
                return;
            }
            Clear();
            var profile = ProfileFor(zone);
            var genConfig = profile != null && profile.islands != null ? profile.islands : config;
            _root = new GameObject(zone <= 1 ? "Islas" : $"Islas_Zona{zone}").transform;
            _root.SetParent(transform, false);
            // Zona 1 en el origen (como siempre); las demás alrededor del sitio donde ancló el faro.
            _root.localPosition = new Vector3(origin.x, 0f, origin.y);
            var result = IslandGenerator.Generate(seed, genConfig, _root, Application.isPlaying);
            _islands.AddRange(result.Islands);
            _meshes.AddRange(result.Meshes);
            LayoutHash = result.Hash;
            _generatedSeed = seed;
            _generatedZone = zone;
            _generatedOrigin = origin;
            _activeConfig = genConfig;
            _activeProfile = profile;
            if (genConfig == null || genConfig.logGeneration)
            {
                var peer = Runner == null ? "Local" : Runner.IsServer ? "Host" : "Client";
                Debug.Log($"[Islas][{peer}] zona={zone} seed={seed} hash=0x{result.Hash:X16} {result.Summary}");
            }
            OnGenerated?.Invoke(this);
        }

        // Borra las islas y las mallas generadas (incluidas las combinadas por static batching).
        private void Clear()
        {
            _islands.Clear();
            _generatedSeed = 0;
            _generatedZone = 0;
            if (_root == null)
            {
                return;
            }
            OnCleared?.Invoke(this);
            var meshes = new HashSet<Mesh>(_meshes);
            _meshes.Clear();
            // Solo las mallas de las piezas generadas (y las combinadas por static batching que las sustituyen):
            // lo que otros sistemas cuelguen de las islas (nodos de recurso) usa mallas de assets que no se borran.
            foreach (var piece in _root.GetComponentsInChildren<IslandPiece>(true))
            {
                if (piece.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null) meshes.Add(filter.sharedMesh);
                if (piece.TryGetComponent<MeshCollider>(out var collider) && collider.sharedMesh != null) meshes.Add(collider.sharedMesh);
            }
            // Islas fijas (F3-11): sus mallas son assets del prefab; solo se borra la combinada del static batching
            foreach (var fixedIsland in _root.GetComponentsInChildren<FixedIsland>(true))
            {
                meshes.RemoveWhere(fixedIsland.IsSourceMesh);
            }
            Destroy(_root.gameObject);
            foreach (var mesh in meshes)
            {
                Destroy(mesh);
            }
            _root = null;
        }
    }
}
