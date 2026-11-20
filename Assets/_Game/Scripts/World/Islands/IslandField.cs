using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.World.Islands
{
    // Campo de islas procedurales alrededor del faro (objeto de red de escena en Mar.unity).
    // Solo se sincroniza la semilla: el host la elige al crear la partida y cada instancia genera las
    // islas en local (estáticas, sin NetworkObject). Un cliente que entra tarde recibe la semilla con el
    // estado inicial y genera igual. Si el host cambiara la semilla, todas regeneran.
    public class IslandField : NetworkBehaviour
    {
        [SerializeField] private IslandGenConfig config;

        // 0 = aún sin elegir.
        [Networked] public int Seed { get; private set; }

        public static IslandField Instance { get; private set; }

        public IslandGenConfig Config => config;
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

        public override void Spawned()
        {
            Instance = this;
            if (HasStateAuthority && Seed == 0)
            {
                Seed = PickSeed();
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

        // Host: cambia la semilla de la partida (las islas se regeneran en todas las instancias).
        public void SetSeed(int seed)
        {
            if (!HasStateAuthority)
            {
                return;
            }
            Seed = seed == 0 ? 1 : seed;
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
            if (seed == 0 || seed == _generatedSeed)
            {
                return;
            }
            Clear();
            _root = new GameObject("Islas").transform;
            _root.SetParent(transform, false);
            var result = IslandGenerator.Generate(seed, config, _root, Application.isPlaying);
            _islands.AddRange(result.Islands);
            _meshes.AddRange(result.Meshes);
            LayoutHash = result.Hash;
            _generatedSeed = seed;
            if (config == null || config.logGeneration)
            {
                var peer = Runner == null ? "Local" : Runner.IsServer ? "Host" : "Client";
                Debug.Log($"[Islas][{peer}] seed={seed} hash=0x{result.Hash:X16} {result.Summary}");
            }
            OnGenerated?.Invoke(this);
        }

        // Borra las islas y las mallas generadas (incluidas las combinadas por static batching).
        private void Clear()
        {
            _islands.Clear();
            _generatedSeed = 0;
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
