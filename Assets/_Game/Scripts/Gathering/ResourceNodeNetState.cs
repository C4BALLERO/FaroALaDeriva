using System;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Gathering
{
    // Estado de red de un nodo de recurso. Por defecto (todo a cero) = nodo lleno: reiniciar es vaciar el array.
    public struct ResourceNodeNetEntry : INetworkStruct
    {
        // Golpes válidos recibidos desde que se llenó. Golpes restantes = HitsToDeplete - HitsTaken.
        public byte HitsTaken;
        public NetworkBool Depleted;
        // Corre mientras está agotado; al expirar el host lo llena de nuevo.
        public TickTimer Regen;
        // Contador cíclico de golpes válidos: cada instancia lo compara para la sacudida local.
        public byte HitCount;
    }

    // Estado de los nodos de recurso en red (F2-06). Va en el NetworkObject de escena de IslandField (Mar.unity).
    // Un único array [Networked] indexado por NodeId (ResourceNodeRegistry): sin un NetworkObject por nodo.
    // Autoridad: solo el host resta golpes, agota y regenera (TickTimer con ResourceNodeData.RegenSeconds).
    // Todas las instancias aplican el visual (ResourceNodeView.SetDepleted) en Render cuando cambia el estado o
    // la lista local de nodos; un cliente que entra tarde lo aplica al recibir el estado y generar los nodos.
    // StateSeed = semilla de islas a la que corresponde el array: si el host cambia la semilla, se reinicia.
    [DisallowMultipleComponent]
    public class ResourceNodeNetState : NetworkBehaviour
    {
        [SerializeField] private GatheringConfig config;

        [Networked, Capacity(ResourceNodeRegistry.MaxNodes)]
        private NetworkArray<ResourceNodeNetEntry> Nodes => default;
        // Semilla de islas del estado actual (0 = sin preparar).
        [Networked] public int StateSeed { get; private set; }

        public static ResourceNodeNetState Instance { get; private set; }

        // Visual/audio en cada instancia (se lanzan en Render). DepletedChanged del nodo sigue disponible.
        public static event Action<ResourceNodeView> NodeHit;
        public static event Action<ResourceNodeView, bool> NodeDepletedChanged;

        // Solo depuración: segundos de regeneración que sustituyen a los del asset (< 0 = usar el asset).
        public static float RegenSecondsOverride = -1f;

        public GatheringConfig Config => config;
        public bool IsReadyForHits => Object != null && Object.IsValid && StateSeed != 0
                                      && StateSeed == ResourceNodeRegistry.Seed;

        private ChangeDetector _changes;
        private IslandField _field;
        private readonly byte[] _appliedHitCount = new byte[ResourceNodeRegistry.MaxNodes];
        private int _appliedSeed;
        private bool _dirty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            NodeHit = null;
            NodeDepletedChanged = null;
            RegenSecondsOverride = -1f;
        }

        private void Awake()
        {
            _field = GetComponent<IslandField>();
        }

        public override void Spawned()
        {
            Instance = this;
            if (_field == null)
            {
                _field = IslandField.Instance;
            }
            if (HasStateAuthority)
            {
                SyncSeed();
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            ResourceNodeRegistry.Changed += OnRegistryChanged;
            _appliedSeed = 0;
            _dirty = true;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ResourceNodeRegistry.Changed -= OnRegistryChanged;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnRegistryChanged()
        {
            _dirty = true;
        }

        // ---------- Host ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            SyncSeed();
            if (!IsReadyForHits)
            {
                return;
            }
            // Regeneración: un nodo agotado vuelve lleno al expirar su TickTimer
            var count = Mathf.Min(ResourceNodeRegistry.Count, ResourceNodeRegistry.MaxNodes);
            for (var i = 0; i < count; i++)
            {
                var entry = Nodes[i];
                if (entry.Depleted && entry.Regen.Expired(Runner))
                {
                    Refill(i, "regenerado");
                }
            }
        }

        // Si la semilla de islas cambió, el estado anterior no vale: todos los nodos vuelven llenos.
        private void SyncSeed()
        {
            var seed = _field != null ? _field.Seed : 0;
            if (seed == StateSeed)
            {
                return;
            }
            Nodes.Clear();
            StateSeed = seed;
            if (config == null || config.logStateChanges)
            {
                Debug.Log($"[Recolección][Host] Estado de nodos reiniciado para la semilla {seed}.");
            }
        }

        // Lectura (todas las instancias). false si el id no existe o el estado no corresponde a los nodos locales.
        public bool TryGetEntry(int nodeId, out ResourceNodeNetEntry entry)
        {
            entry = default;
            if (!IsReadyForHits || nodeId < 0 || nodeId >= ResourceNodeRegistry.MaxNodes
                || nodeId >= ResourceNodeRegistry.Count)
            {
                return false;
            }
            entry = Nodes[nodeId];
            return true;
        }

        public bool IsDepleted(int nodeId) => TryGetEntry(nodeId, out var entry) && entry.Depleted;

        public int HitsLeft(int nodeId)
        {
            if (!TryGetEntry(nodeId, out var entry) || !ResourceNodeRegistry.TryGet(nodeId, out var node)
                || node.Data == null)
            {
                return 0;
            }
            return entry.Depleted ? 0 : Mathf.Max(0, node.Data.HitsToDeplete - entry.HitsTaken);
        }

        // Segundos hasta regenerarse (0 si no está agotado).
        public float RegenSecondsLeft(int nodeId)
        {
            if (!TryGetEntry(nodeId, out var entry) || !entry.Depleted)
            {
                return 0f;
            }
            return entry.Regen.RemainingTime(Runner) ?? 0f;
        }

        // Host: resta un golpe al nodo; a 0 lo agota y arranca la regeneración. false si no se puede golpear.
        public bool ApplyHit(int nodeId, out bool depletedNow, out int hitsLeft)
        {
            depletedNow = false;
            hitsLeft = 0;
            if (!HasStateAuthority || !TryGetEntry(nodeId, out var entry) || entry.Depleted
                || !ResourceNodeRegistry.TryGet(nodeId, out var node) || node.Data == null)
            {
                return false;
            }
            var hits = node.Data.HitsToDeplete;
            entry.HitsTaken = (byte)Mathf.Min(entry.HitsTaken + 1, byte.MaxValue);
            entry.HitCount++;
            hitsLeft = Mathf.Max(0, hits - entry.HitsTaken);
            if (hitsLeft == 0)
            {
                entry.Depleted = true;
                entry.Regen = TickTimer.CreateFromSeconds(Runner, Mathf.Max(RegenSecondsFor(node), 0.01f));
                depletedNow = true;
            }
            Nodes.Set(nodeId, entry);
            if (depletedNow && (config == null || config.logStateChanges))
            {
                Debug.Log($"[Recolección][Host] {node.name} agotado: vuelve en {RegenSecondsFor(node):F0} s.");
            }
            return true;
        }

        private static float RegenSecondsFor(ResourceNodeView node) =>
            RegenSecondsOverride >= 0f ? RegenSecondsOverride : node.Data.RegenSeconds;

        // Host (depuración): agota un nodo sin dar items.
        public bool DebugDeplete(int nodeId)
        {
            if (!HasStateAuthority || !TryGetEntry(nodeId, out var entry) || entry.Depleted
                || !ResourceNodeRegistry.TryGet(nodeId, out var node) || node.Data == null)
            {
                return false;
            }
            entry.HitsTaken = (byte)Mathf.Min(node.Data.HitsToDeplete, byte.MaxValue);
            entry.Depleted = true;
            entry.Regen = TickTimer.CreateFromSeconds(Runner, Mathf.Max(RegenSecondsFor(node), 0.01f));
            Nodes.Set(nodeId, entry);
            return true;
        }

        // Host: llena el nodo (regeneración o depuración).
        public bool Refill(int nodeId, string reason = "depuración")
        {
            if (!HasStateAuthority || !TryGetEntry(nodeId, out var entry))
            {
                return false;
            }
            var wasDepleted = entry.Depleted;
            entry.HitsTaken = 0;
            entry.Depleted = false;
            entry.Regen = default;
            Nodes.Set(nodeId, entry);
            if (wasDepleted && (config == null || config.logStateChanges)
                && ResourceNodeRegistry.TryGet(nodeId, out var node))
            {
                Debug.Log($"[Recolección][Host] {node.name} lleno de nuevo ({reason}).");
            }
            return true;
        }

        // ---------- Visual (todas las instancias) ----------

        public override void Render()
        {
            foreach (var change in _changes.DetectChanges(this))
            {
                _dirty = true;
            }
            if (_appliedSeed != (IsReadyForHits ? StateSeed : 0))
            {
                _dirty = true;
            }
            if (_dirty)
            {
                ApplyVisuals();
            }
        }

        // Pone cada nodo local lleno o agotado según el estado de red. Si es el mismo estado que ya se aplicó,
        // un HitCount distinto es un golpe nuevo: sacudida local y evento NodeHit.
        private void ApplyVisuals()
        {
            _dirty = false;
            if (!IsReadyForHits)
            {
                _appliedSeed = 0;
                return;
            }
            var fresh = _appliedSeed != StateSeed;
            var count = Mathf.Min(ResourceNodeRegistry.Count, ResourceNodeRegistry.MaxNodes);
            for (var i = 0; i < count; i++)
            {
                var entry = Nodes[i];
                var hit = !fresh && entry.HitCount != _appliedHitCount[i];
                _appliedHitCount[i] = entry.HitCount;
                if (!ResourceNodeRegistry.TryGet(i, out var node))
                {
                    continue;
                }
                var depleted = (bool)entry.Depleted;
                if (node.IsDepleted != depleted)
                {
                    node.SetDepleted(depleted);
                    NodeDepletedChanged?.Invoke(node, depleted);
                }
                if (hit)
                {
                    if (config == null || config.hitShake)
                    {
                        ResourceNodeHitFeedback.Play(node, config);
                    }
                    NodeHit?.Invoke(node);
                }
            }
            _appliedSeed = StateSeed;
        }
    }
}
