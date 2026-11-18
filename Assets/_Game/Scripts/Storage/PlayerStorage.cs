using System;
using System.Collections.Generic;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Storage
{
    // Uso de cofres por el guardafaros en red (F2-09). Va en el prefab Player.
    // Flujo:
    //   1. El dueño pide RequestDeposit / RequestWithdraw / RequestDepositResources (panel de depuración, ventana de
    //      @ui o StorageDebug). En un cliente va por RPC InputAuthority -> StateAuthority (el jugador es suyo; el
    //      cofre no). En el host se aplica directamente. Así nadie puede mover items del inventario de otro.
    //   2. El host valida: el cofre existe (NoChest), el jugador no es Alma (Soul), está al alcance del cofre medido en
    //      el host con el faro moviéndose (alcance + margen; TooFar). Índices y espacio los valida SharedChest.
    //   3. SharedChest aplica en el mismo tick (quitar de un lado y poner en el otro, sin estados intermedios en red).
    //   4. El resultado vuelve solo al que pidió por RPC (OnStorageResult). El contenido se ve por el estado de red.
    // Abrir/cerrar la ventana (OpenChest) es local. Además el dueño avisa al host (OpenChestId, [Networked]) para
    // que todos vean la tapa abierta; el host lo borra si el jugador cae como Alma o se aleja.
    // Crafteo: las recetas solo usan el inventario; para craftear con lo del cofre hay que sacarlo antes (ver
    // docs/design/Cofre compartido.md).
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerStorage : NetworkBehaviour
    {
        [SerializeField] private StorageConfig config;

        // Cofre que este jugador tiene abierto según el host (tapa abierta en todas las instancias). Inválido = ninguno.
        [Networked] public NetworkBehaviourId OpenChestId { get; private set; }

        // OnStorageResult: solo en la instancia del que pidió. OnChestOpenChanged: local, al abrir o cerrar.
        public event Action<StorageNotice> OnStorageResult;
        public event Action<SharedChest> OnChestOpenChanged;

        private static readonly List<PlayerStorage> s_all = new List<PlayerStorage>();
        public static IReadOnlyList<PlayerStorage> All => s_all;
        public static PlayerStorage Local { get; private set; }

        public StorageConfig Config => config;
        public PlayerInventory Inventory => _inventory;
        public bool IsReady => Object != null && Object.IsValid;
        public StorageNotice LastNotice { get; private set; }
        public float LastNoticeTime { get; private set; } = -1f;
        public bool HasNotice => LastNoticeTime >= 0f;

        // Local (dueño): cofre abierto ahora (null = ninguno).
        public SharedChest OpenChest { get; private set; }

        private PlayerInventory _inventory;
        private PlayerLife _life;
        private PlayerInteractor _interactor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_all.Clear();
            Local = null;
        }

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _life = GetComponent<PlayerLife>();
            _interactor = GetComponent<PlayerInteractor>();
        }

        public override void Spawned()
        {
            if (!s_all.Contains(this))
            {
                s_all.Add(this);
            }
            if (HasInputAuthority)
            {
                Local = this;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            CloseChestLocal();
            s_all.Remove(this);
            if (Local == this)
            {
                Local = null;
            }
        }

        // ---------- Peticiones (dueño) ----------

        // Pasa una ranura del inventario al cofre. amount <= 0 = la pila entera.
        public bool RequestDeposit(SharedChest chest, int inventorySlot, int amount = 0) =>
            Send(StorageAction.Deposit, chest, inventorySlot, amount);

        // Pasa una ranura del cofre al inventario. amount <= 0 = la pila entera.
        public bool RequestWithdraw(SharedChest chest, int chestSlot, int amount = 0) =>
            Send(StorageAction.Withdraw, chest, chestSlot, amount);

        // Pasa al cofre todas las ranuras de recursos del inventario.
        public bool RequestDepositResources(SharedChest chest) =>
            Send(StorageAction.DepositResources, chest, 0, 0);

        // Devuelve false si no se pudo enviar (no es el dueño, sin cofre o índice imposible). El host decide el resultado.
        private bool Send(StorageAction action, SharedChest chest, int slot, int amount)
        {
            if (!IsReady || !HasInputAuthority)
            {
                Debug.LogWarning($"[Cofre] {action}: solo el dueño puede pedirlo " +
                                 $"(dueño {(IsReady ? Object.InputAuthority.ToString() : "-")}).", this);
                return false;
            }
            if (chest == null || !chest.IsReady || slot < 0 || slot > byte.MaxValue)
            {
                return false;
            }
            if (HasStateAuthority)
            {
                Apply(action, chest.Id, slot, amount);
                return true;
            }
            RPC_Request((byte)action, chest.Id, (byte)slot, Math.Max(amount, 0));
            return true;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_Request(byte action, NetworkBehaviourId chestId, byte slot, int amount, RpcInfo info = default)
        {
            if (IsFromOwner(info))
            {
                Apply((StorageAction)action, chestId, slot, amount);
            }
        }

        // ---------- Host ----------

        private StorageResult Apply(StorageAction action, NetworkBehaviourId chestId, int slot, int amount)
        {
            if (!HasStateAuthority)
            {
                return StorageResult.NoChest;
            }
            if (!Runner.TryFindBehaviour(chestId, out SharedChest chest) || chest == null)
            {
                return Finish(action, StorageResult.NoChest, ItemStack.EmptyId, 0, null);
            }
            if (_life != null && !_life.CanAct)
            {
                return Finish(action, StorageResult.Soul, ItemStack.EmptyId, 0, chest);
            }
            var distance = DistanceTo(chest);
            if (!InHostRange(chest, distance))
            {
                return Finish(action, StorageResult.TooFar, ItemStack.EmptyId, 0, chest, distance);
            }

            StorageResult result;
            ushort itemId = ItemStack.EmptyId;
            int moved;
            switch (action)
            {
                case StorageAction.Deposit:
                    result = chest.HostDeposit(_inventory, slot, amount, out itemId, out moved);
                    break;
                case StorageAction.Withdraw:
                    result = chest.HostWithdraw(_inventory, slot, amount, out itemId, out moved);
                    break;
                case StorageAction.DepositResources:
                    result = chest.HostDepositResources(_inventory, out moved);
                    break;
                default:
                    result = StorageResult.InvalidSlot;
                    moved = 0;
                    break;
            }
            return Finish(action, result, itemId, moved, chest, distance, slot);
        }

        // Solo depuración (StorageDebug.Race): aplica una petición de este jugador en el host sin pasar por la RPC,
        // para lanzar varias en el mismo tick.
        internal StorageResult DebugHostApply(StorageAction action, SharedChest chest, int slot, int amount) =>
            chest != null ? Apply(action, chest.Id, slot, amount) : StorageResult.NoChest;

        private bool InHostRange(SharedChest chest, float distance)
        {
            var tolerance = config != null ? config.hostRangeTolerance : 0.75f;
            return distance <= chest.InteractRange + tolerance;
        }

        public float DistanceTo(SharedChest chest)
        {
            if (chest == null)
            {
                return float.MaxValue;
            }
            return _interactor != null
                ? _interactor.DistanceTo(chest)
                : Vector3.Distance(transform.position + Vector3.up, chest.InteractPoint);
        }

        private StorageResult Finish(StorageAction action, StorageResult result, ushort itemId, int moved,
                                     SharedChest chest, float distance = -1f, int slot = -1)
        {
            var success = result == StorageResult.Moved || result == StorageResult.Partial;
            if (!success && (config == null || config.logRejected))
            {
                var where = distance >= 0f ? $", a {distance:F2} m" : string.Empty;
                Debug.Log($"[Cofre][Host] {Object.InputAuthority} {action} ranura {slot} rechazado: {result}" +
                          $"{where} (tick {Runner.Tick.Raw}).");
            }
            RPC_StorageResult((byte)action, (byte)result, itemId, moved);
            return result;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority, Channel = RpcChannel.Reliable)]
        private void RPC_StorageResult(byte action, byte result, ushort itemId, int moved)
        {
            var notice = new StorageNotice((StorageAction)action, (StorageResult)result, itemId, moved);
            LastNotice = notice;
            LastNoticeTime = Time.unscaledTime;
            Debug.Log($"[Cofre][Local] resultado: {notice}");
            OnStorageResult?.Invoke(notice);
        }

        // ---------- Cofre abierto (local, dueño; el host guarda OpenChestId para la tapa) ----------

        public void ToggleChestLocal(SharedChest chest)
        {
            if (!IsReady || !HasInputAuthority || chest == null)
            {
                return;
            }
            if (OpenChest == chest)
            {
                CloseChestLocal();
            }
            else
            {
                OpenChestLocal(chest);
            }
        }

        public void OpenChestLocal(SharedChest chest)
        {
            if (!IsReady || !HasInputAuthority || chest == null || OpenChest == chest)
            {
                return;
            }
            OpenChest = chest;
            if (_interactor != null)
            {
                _interactor.SetLocalFocus(chest);
            }
            SendOpen(chest.Id);
            OnChestOpenChanged?.Invoke(chest);
        }

        public void CloseChestLocal()
        {
            if (OpenChest == null)
            {
                return;
            }
            var chest = OpenChest;
            OpenChest = null;
            if (_interactor != null)
            {
                _interactor.ClearLocalFocus(chest);
            }
            if (IsReady && HasInputAuthority)
            {
                SendOpen(default);
            }
            OnChestOpenChanged?.Invoke(null);
        }

        private void SendOpen(NetworkBehaviourId chestId)
        {
            if (HasStateAuthority)
            {
                SetOpen(chestId);
            }
            else
            {
                RPC_SetOpen(chestId);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_SetOpen(NetworkBehaviourId chestId, RpcInfo info = default)
        {
            if (IsFromOwner(info))
            {
                SetOpen(chestId);
            }
        }

        // Host: marca el cofre en uso solo si el jugador puede usarlo ahora (vivo y al alcance).
        private void SetOpen(NetworkBehaviourId chestId)
        {
            if (!chestId.IsValid)
            {
                OpenChestId = default;
                return;
            }
            if (Runner.TryFindBehaviour(chestId, out SharedChest chest) && chest != null
                && (_life == null || _life.CanAct) && InHostRange(chest, DistanceTo(chest)))
            {
                OpenChestId = chestId;
            }
        }

        // Host: el "en uso" se borra si el jugador cae como Alma, se aleja o el cofre desaparece.
        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !OpenChestId.IsValid)
            {
                return;
            }
            var extra = config != null ? config.panelCloseExtraRange : 0.5f;
            if (!Runner.TryFindBehaviour(OpenChestId, out SharedChest chest) || chest == null
                || (_life != null && !_life.CanAct) || !InHostRange(chest, DistanceTo(chest) - extra))
            {
                OpenChestId = default;
            }
        }

        // La ventana local se cierra sola si el jugador se aleja, cae como Alma o el cofre desaparece.
        private void Update()
        {
            if (OpenChest == null || !IsReady || !HasInputAuthority)
            {
                return;
            }
            var extra = config != null ? config.panelCloseExtraRange : 0.5f;
            if (!OpenChest.isActiveAndEnabled || !OpenChest.IsReady || (_life != null && !_life.CanAct)
                || DistanceTo(OpenChest) > OpenChest.InteractRange + extra)
            {
                CloseChestLocal();
            }
        }

        // Defensa extra en el host: la RPC solo vale si la manda el dueño (o es local en el propio host).
        private bool IsFromOwner(RpcInfo info)
        {
            if (info.IsInvokeLocal || info.Source == Object.InputAuthority)
            {
                return true;
            }
            Debug.LogWarning($"[Cofre][Host] RPC de {info.Source} sobre el jugador {Object.InputAuthority}: ignorada.");
            return false;
        }
    }
}
