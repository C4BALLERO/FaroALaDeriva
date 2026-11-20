using System;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using FaroALaDeriva.Player;
using FaroALaDeriva.World.ResourceNodes;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Gathering
{
    // Recolección del guardafaros (F2-06): golpear un nodo de recurso y meter el item en el inventario.
    // Input: PlayerButton.Gather (acción Attack, clic izquierdo) por INetworkInput; cuenta solo al pulsar
    // (WasPressed por tick) y con una cadencia mínima (GatheringConfig.hitCooldown).
    // Autoridad: solo el host elige el nodo y valida (Alma, alcance, frente, nado, herramienta, inventario);
    // el cliente no predice el golpe. El resultado vuelve al que golpeó por RPC (OnGatherResult) y el nodo
    // se sacude en todas las instancias por ResourceNodeNetState (HitCount).
    // Herramienta: IGatherToolProvider del mismo objeto (PlayerTools, F2-07): el item de la ranura seleccionada.
    // Sin proveedor o sin herramienta seleccionada, a mano (ToolType.None).
    // Inventario lleno: si no cabe ni una unidad, el golpe no cuenta; si cabe una parte, se da lo que cabe y el
    // resto se pierde (no hay objetos de suelo).
    // F3-07: si el jugador tiene un IPrimaryActionRouter (PlayerCombat), este componente no lee el botón: el router
    // decide (arma -> ataque; sin arma o sin ecos cerca -> TryPrimaryPress) y así cada clic es un solo golpe.
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerGatherer : NetworkBehaviour
    {
        [SerializeField] private GatheringConfig config;

        [Networked] private NetworkButtons PreviousButtons { get; set; }
        // Cadencia: mientras corre, los golpes se ignoran.
        [Networked] private TickTimer Cooldown { get; set; }
        // Golpes intentados (con o sin nodo): para la animación del golpe y el audio, en todas las instancias.
        [Networked] public int SwingCount { get; private set; }

        // Visual/audio. OnSwing: en todas las instancias (Render). OnGatherResult: solo en el jugador que golpeó.
        public event Action OnSwing;
        public event Action<GatherNotice> OnGatherResult;

        public static PlayerGatherer Local { get; private set; }
        public static event Action<PlayerGatherer> OnLocalGathererSpawned;

        public GatheringConfig Config => config;
        public GatherNotice LastNotice { get; private set; }

        private PlayerInventory _inventory;
        private PlayerLife _life;
        private PlayerMovement _movement;
        private NetworkCharacterController _ncc;
        private IGatherToolProvider _toolProvider;
        private IPrimaryActionRouter _router;
        private ChangeDetector _changes;
        private PropertyReader<int> _swingReader;

        // Solo depuración (host): teletransporte pendiente para el siguiente tick.
        private bool _hasDebugTeleport;
        private Vector3 _debugTeleportPosition;
        private Quaternion _debugTeleportRotation;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Local = null;
            OnLocalGathererSpawned = null;
        }

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _life = GetComponent<PlayerLife>();
            _movement = GetComponent<PlayerMovement>();
            _ncc = GetComponent<NetworkCharacterController>();
            _toolProvider = GetComponent<IGatherToolProvider>();
            _router = GetComponent<IPrimaryActionRouter>();
        }

        public override void Spawned()
        {
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _swingReader = GetPropertyReader<int>(nameof(SwingCount));
            if (HasInputAuthority)
            {
                Local = this;
                OnLocalGathererSpawned?.Invoke(this);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Local == this)
            {
                Local = null;
            }
        }

        // ---------- Host ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            ApplyDebugTeleport();
            // El clic lo decide el router (PlayerCombat), que llama a TryPrimaryPress.
            if (_router != null || !GetInput(out PlayerInputData input))
            {
                return;
            }
            var pressed = input.Buttons.GetPressed(PreviousButtons);
            PreviousButtons = input.Buttons;
            if (!pressed.IsSet(PlayerButton.Gather) || !Cooldown.ExpiredOrNotRunning(Runner))
            {
                return;
            }
            Swing(input.ViewYaw, true);
        }

        // Host: la cadencia de recolección sigue corriendo (un golpe reciente).
        public bool IsOnCooldown => Object != null && Object.IsValid && !Cooldown.ExpiredOrNotRunning(Runner);

        // Host: pulsación de la acción principal enviada por el router (PlayerCombat). Respeta la cadencia.
        // Devuelve true si hubo golpe (con o sin nodo); false si se ignoró por la cadencia o no es el host.
        public bool TryPrimaryPress(float viewYaw)
        {
            if (!HasStateAuthority || IsOnCooldown)
            {
                return false;
            }
            Swing(viewYaw, true);
            return true;
        }

        // Host: hay un nodo que este jugador podría golpear ahora (alcance, frente, nado). Sin validar herramienta.
        public bool HasTargetInFront(float viewYaw)
        {
            var state = ResourceNodeNetState.Instance;
            return HasStateAuthority && state != null && state.IsReadyForHits && FindTarget(state, viewYaw, true) != null;
        }

        // Herramienta equipada según el proveedor (PlayerTools). Sin proveedor: a mano.
        public void GetEquippedTool(out ToolType tool, out int tier)
        {
            if (_toolProvider != null)
            {
                _toolProvider.GetEquippedTool(out tool, out tier);
                return;
            }
            tool = ToolType.None;
            tier = 0;
        }

        // Mejora del nivel de la herramienta equipada (F3-12). Sin proveedor: a mano (0 y 1).
        public void GetEquippedToolBonus(out int bonusPerHit, out float cooldownMultiplier)
        {
            if (_toolProvider != null)
            {
                _toolProvider.GetEquippedToolBonus(out bonusPerHit, out cooldownMultiplier);
                return;
            }
            bonusPerHit = 0;
            cooldownMultiplier = 1f;
        }

        // Host: un golpe. requireFacing = false solo para depuración (el nodo más cercano al alcance).
        private GatherResult Swing(float viewYaw, bool requireFacing)
        {
            if (_life != null && !_life.CanAct)
            {
                return Reject(GatherResult.Soul, null, ToolType.None);
            }
            GetEquippedTool(out var tool, out var tier);
            GetEquippedToolBonus(out var bonus, out var cooldownMultiplier);
            Cooldown = TickTimer.CreateFromSeconds(Runner, (config != null ? config.hitCooldown : 0.5f) * cooldownMultiplier);
            SwingCount++;

            var state = ResourceNodeNetState.Instance;
            if (state == null || !state.IsReadyForHits)
            {
                return Reject(GatherResult.NotReady, null, ToolType.None);
            }
            var node = FindTarget(state, viewYaw, requireFacing);
            if (node == null)
            {
                return Reject(GatherResult.NoTarget, null, ToolType.None);
            }
            var data = node.Data;
            var amount = GatherRules.AmountPerHit(data, tool, tier, bonus);
            if (amount <= 0)
            {
                return Reject(GatherResult.NeedTool, node, data.RequiredTool);
            }
            if (data.Item == null)
            {
                Debug.LogError($"[Recolección] {data.name} no tiene item.", data);
                return Reject(GatherResult.NotReady, node, ToolType.None);
            }
            var itemId = data.Item.Id;
            var space = _inventory.SpaceFor(itemId);
            if (space <= 0)
            {
                return Reject(GatherResult.InventoryFull, node, ToolType.None, itemId);
            }
            if (!state.ApplyHit(node.NodeId, out var depleted, out var hitsLeft))
            {
                return Reject(GatherResult.NoTarget, node, ToolType.None);
            }
            var give = Mathf.Min(amount, space);
            _inventory.TryAdd(itemId, give, out _);
            var lost = amount - give;
            if (config == null || config.logHits)
            {
                Debug.Log($"[Recolección][Host] {Object.InputAuthority} golpea {node.name} con {tool}: " +
                          $"+{give} {data.Item.DisplayName}{(lost > 0 ? $" (no caben {lost})" : string.Empty)}, " +
                          $"quedan {hitsLeft}/{data.HitsToDeplete} golpes{(depleted ? " -> agotado" : string.Empty)}.");
            }
            RPC_GatherResult((byte)GatherResult.Gathered, (byte)node.NodeId, itemId, (byte)give, (byte)lost, (byte)tool);
            return GatherResult.Gathered;
        }

        private GatherResult Reject(GatherResult result, ResourceNodeView node, ToolType tool, ushort itemId = 0)
        {
            if (config == null || config.logRejected)
            {
                var target = node != null ? node.name : "-";
                Debug.Log($"[Recolección][Host] {Object.InputAuthority} golpe rechazado: {result} (nodo {target}" +
                          $"{(result == GatherResult.NeedTool ? $", necesita {tool}" : string.Empty)}).");
            }
            // Solo se avisa al jugador de lo que puede corregir (sin herramienta, inventario lleno).
            if (result == GatherResult.NeedTool || result == GatherResult.InventoryFull)
            {
                RPC_GatherResult((byte)result, (byte)(node != null ? node.NodeId : byte.MaxValue), itemId, 0, 0, (byte)tool);
            }
            return result;
        }

        // Nodo activo más cercano dentro de su alcance, delante del cuerpo o de la cámara del jugador.
        // Distancias desde el pecho (reachHeight) al punto de golpe en reposo (igual en todas las instancias).
        private ResourceNodeView FindTarget(ResourceNodeNetState state, float viewYaw, bool requireFacing)
        {
            var origin = HitOrigin;
            var body = Flat(transform.forward);
            var view = Quaternion.Euler(0f, viewYaw, 0f) * Vector3.forward;
            var minDot = Mathf.Cos((config != null ? config.facingAngle : 80f) * Mathf.Deg2Rad);
            var swimming = _movement != null && _movement.IsSwimming;

            ResourceNodeView best = null;
            var bestDistance = float.MaxValue;
            var count = Mathf.Min(ResourceNodeRegistry.Count, ResourceNodeRegistry.MaxNodes);
            for (var i = 0; i < count; i++)
            {
                if (!ResourceNodeRegistry.TryGet(i, out var node) || node.Data == null || state.IsDepleted(i))
                {
                    continue;
                }
                if (swimming && !GatherRules.CanReachWhileSwimming(node, config))
                {
                    continue;
                }
                var distance = node.DistanceFromRest(origin);
                if (distance > node.InteractRange || distance >= bestDistance)
                {
                    continue;
                }
                if (requireFacing)
                {
                    var to = node.RestHitPosition - origin;
                    to.y = 0f;
                    // Encima del nodo cualquier dirección vale
                    if (to.sqrMagnitude > 0.04f)
                    {
                        to.Normalize();
                        if (Vector3.Dot(to, body) < minDot && Vector3.Dot(to, view) < minDot)
                        {
                            continue;
                        }
                    }
                }
                best = node;
                bestDistance = distance;
            }
            return best;
        }

        public Vector3 HitOrigin => transform.position + Vector3.up * (config != null ? config.reachHeight : 1f);

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority, Channel = RpcChannel.Reliable)]
        private void RPC_GatherResult(byte result, byte nodeId, ushort itemId, byte amount, byte lost, byte tool)
        {
            var notice = new GatherNotice((GatherResult)result, nodeId == byte.MaxValue ? -1 : nodeId, itemId,
                amount, lost, (ToolType)tool);
            LastNotice = notice;
            OnGatherResult?.Invoke(notice);
        }

        // ---------- Visual ----------

        public override void Render()
        {
            foreach (var change in _changes.DetectChanges(this, out var previous, out var current))
            {
                if (change != nameof(SwingCount))
                {
                    continue;
                }
                // Solo cuando sube: una corrección que lo baja no es un golpe.
                var (before, after) = _swingReader.Read(previous, current);
                if (after > before)
                {
                    OnSwing?.Invoke();
                }
            }
        }

        // ---------- Depuración (host) ----------

        // Golpe sin input ni cadencia ni comprobación de frente (el nodo más cercano al alcance).
        public GatherResult DebugSwingNearest()
        {
            if (!HasStateAuthority)
            {
                return GatherResult.NotReady;
            }
            return Swing(0f, false);
        }

        // Lleva al jugador a una pose en el siguiente tick del host.
        public void DebugTeleport(Vector3 position, Quaternion rotation)
        {
            _debugTeleportPosition = position;
            _debugTeleportRotation = rotation;
            _hasDebugTeleport = true;
        }

        private void ApplyDebugTeleport()
        {
            if (!_hasDebugTeleport || _ncc == null)
            {
                return;
            }
            _hasDebugTeleport = false;
            _ncc.Velocity = Vector3.zero;
            _ncc.Teleport(_debugTeleportPosition, _debugTeleportRotation);
            _ncc.Grounded = false;
            Debug.Log($"[Recolección][Host] {Object.InputAuthority} teletransportado a {_debugTeleportPosition:F2} (depuración).");
        }
    }
}
