using System;
using System.Collections.Generic;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using FaroALaDeriva.World.Islands;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.World.Chests
{
    public enum IslandChestState : byte
    {
        Closed = 0, // nadie lo ha abierto en esta partida (todo a cero = cerrado)
        Open = 1,   // abierto y con botín dentro (no cupo en el inventario de quien lo abrió)
        Empty = 2   // abierto y vacío: ya no se puede usar
    }

    public enum IslandChestResult : byte
    {
        Taken = 0,    // entró todo el botín
        Partial = 1,  // entró una parte; el resto sigue en el cofre
        Full = 2,     // inventario lleno: no entró nada
        Empty = 3,
        TooFar = 4,
        Soul = 5,
        NotReady = 6
    }

    // Estado de cofre por entrada del array de red. Todo a cero = cerrado (reiniciar es vaciar el array).
    public struct IslandChestEntry : INetworkStruct
    {
        public byte State;
        // Quien lo abrió primero (registro y futuros textos).
        public PlayerRef OpenedBy;
        // Veces que alguien sacó algo (para sonido/VFX locales).
        public byte TakeCount;
    }

    // Aviso para el jugador que usó el cofre (solo en su instancia).
    public readonly struct IslandChestNotice
    {
        public readonly IslandChestResult Result;
        public readonly int ChestId;
        public readonly bool FirstOpen;
        public readonly ushort[] ItemIds;
        public readonly int[] Given;

        public IslandChestNotice(IslandChestResult result, int chestId, bool firstOpen, ushort[] itemIds, int[] given)
        {
            Result = result;
            ChestId = chestId;
            FirstOpen = firstOpen;
            ItemIds = itemIds;
            Given = given;
        }

        public bool Success => Result == IslandChestResult.Taken || Result == IslandChestResult.Partial;

        public override string ToString()
        {
            var items = string.Empty;
            for (var i = 0; i < ItemIds.Length; i++)
            {
                if (Given[i] > 0) items += $" {ItemIds[i]}x{Given[i]}";
            }
            return $"cofre {ChestId}: {Result}{(FirstOpen ? " (primera vez)" : string.Empty)}{items}";
        }
    }

    // Estado de red de los cofres de las islas fijas (F3-11). Va en el NetworkObject de escena de IslandField (Mar.unity),
    // como ResourceNodeNetState: un array [Networked] indexado por ChestId, sin un NetworkObject por cofre.
    // ChestId: islas por índice (las fijas van primero) y, en cada una, FixedIsland.Chests en orden. Igual en todas las
    // instancias porque las islas salen de la misma semilla y config.
    // Autoridad: solo el host tira el botín (una vez por partida y cofre, con IslandRandom(semilla, ChestId)) y lo pasa
    // al inventario de quien pulsó E. Si cambia la semilla de islas, todos los cofres vuelven cerrados.
    // Por partida: no se guarda (el guardado de cofres abiertos es F4-13).
    [DisallowMultipleComponent]
    public class IslandChestNetState : NetworkBehaviour
    {
        public const int MaxChests = 8;
        public const int SlotsPerChest = 4;
        private const int LootSalt = 0xC0F0;

        [Tooltip("Escribe en consola aperturas y botín (host).")]
        [SerializeField] private bool logChests = true;

        [Networked, Capacity(MaxChests)] private NetworkArray<IslandChestEntry> Entries => default;
        [Networked, Capacity(MaxChests * SlotsPerChest)] private NetworkArray<ItemStack> Contents => default;
        // Semilla de islas a la que corresponde el estado (0 = sin preparar).
        [Networked] public int StateSeed { get; private set; }

        public static IslandChestNetState Instance { get; private set; }

        // Solo en la instancia del jugador que usó el cofre (RPC dirigido). Para la HUD.
        public static event Action<IslandChestNotice> OnLocalChestResult;
        // Todas las instancias (Render): un cofre cambió de estado o alguien sacó algo. Para audio/VFX.
        public static event Action<IslandChest, IslandChestState> OnChestChanged;

        public IReadOnlyList<IslandChest> Chests => _chests;

        private readonly List<IslandChest> _chests = new List<IslandChest>();
        private readonly byte[] _appliedState = new byte[MaxChests];
        private readonly byte[] _appliedTakes = new byte[MaxChests];
        private readonly ushort[] _rollIds = new ushort[SlotsPerChest];
        private readonly int[] _rollCounts = new int[SlotsPerChest];
        private IslandField _field;
        private ulong _boundLayout;
        private bool _visualsFresh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnLocalChestResult = null;
            OnChestChanged = null;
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
            _visualsFresh = true;
            Rebind();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            UnbindAll();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------- Enlace con los cofres locales ----------

        // Vuelve a numerar los cofres cuando cambian las islas (semilla nueva). Local y determinista.
        private void Rebind()
        {
            var layout = _field != null && _field.IsGenerated ? _field.LayoutHash : 0UL;
            if (layout == _boundLayout)
            {
                return;
            }
            UnbindAll();
            _boundLayout = layout;
            if (layout == 0)
            {
                return;
            }
            foreach (var island in _field.Islands)
            {
                if (island == null || !island.TryGetComponent<FixedIsland>(out var fixedIsland))
                {
                    continue;
                }
                foreach (var chest in fixedIsland.Chests)
                {
                    if (chest == null) continue;
                    if (_chests.Count >= MaxChests)
                    {
                        Debug.LogWarning($"[CofreIsla] Más de {MaxChests} cofres de isla: {chest.name} queda sin estado.", chest);
                        break;
                    }
                    chest.Bind(this, _chests.Count);
                    _chests.Add(chest);
                }
            }
            _visualsFresh = true;
        }

        private void UnbindAll()
        {
            foreach (var chest in _chests)
            {
                if (chest != null) chest.Unbind(this);
            }
            _chests.Clear();
            _boundLayout = 0;
        }

        public bool IsReady => Object != null && Object.IsValid && StateSeed != 0 && _field != null
                               && StateSeed == _field.Seed && _boundLayout != 0;

        public bool IsReadyFor(int chestId) => IsReady && chestId >= 0 && chestId < _chests.Count;

        public IslandChestState GetState(int chestId)
        {
            if (!IsReadyFor(chestId))
            {
                return IslandChestState.Closed;
            }
            return (IslandChestState)Entries[chestId].State;
        }

        // Contenido que queda en un cofre (cualquier instancia; vacío si está cerrado o no existe).
        public ItemStack GetContent(int chestId, int slot)
        {
            if (!IsReadyFor(chestId) || slot < 0 || slot >= SlotsPerChest)
            {
                return ItemStack.Empty;
            }
            return Contents[chestId * SlotsPerChest + slot];
        }

        public PlayerRef OpenedBy(int chestId) => IsReadyFor(chestId) ? Entries[chestId].OpenedBy : PlayerRef.None;

        // ---------- Host ----------

        public override void FixedUpdateNetwork()
        {
            Rebind();
            if (HasStateAuthority)
            {
                SyncSeed();
            }
        }

        // Semilla nueva = partida de islas nueva: todos los cofres cerrados y vacíos.
        private void SyncSeed()
        {
            var seed = _field != null ? _field.Seed : 0;
            if (seed == StateSeed)
            {
                return;
            }
            Entries.Clear();
            Contents.Clear();
            StateSeed = seed;
            if (logChests)
            {
                Debug.Log($"[CofreIsla][Host] Cofres de isla cerrados para la semilla {seed}.");
            }
        }

        // Host: E sobre el cofre. La primera vez tira el botín; cada vez pasa al inventario lo que quepa.
        internal void HostTake(IslandChest chest, PlayerInteractor interactor)
        {
            if (!HasStateAuthority || chest == null || interactor == null || interactor.Object == null)
            {
                return;
            }
            var who = interactor.Object.InputAuthority;
            var id = chest.ChestId;
            if (!IsReadyFor(id) || _chests[id] != chest)
            {
                Finish(who, id, IslandChestResult.NotReady, false);
                return;
            }
            if (!interactor.CanAct)
            {
                Finish(who, id, IslandChestResult.Soul, false);
                return;
            }
            // El frente ya lo comprobó PlayerInteractor; aquí solo la distancia (con margen por la latencia)
            if (interactor.DistanceTo(chest) > chest.InteractRange + 0.5f)
            {
                Finish(who, id, IslandChestResult.TooFar, false);
                return;
            }
            var entry = Entries[id];
            if ((IslandChestState)entry.State == IslandChestState.Empty)
            {
                Finish(who, id, IslandChestResult.Empty, false);
                return;
            }
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory == null || !inventory.IsReady)
            {
                Finish(who, id, IslandChestResult.NotReady, false);
                return;
            }

            var firstOpen = (IslandChestState)entry.State == IslandChestState.Closed;
            if (firstOpen)
            {
                RollLoot(chest, id);
                entry.State = (byte)IslandChestState.Open;
                entry.OpenedBy = who;
            }

            // Pasa cada pila al inventario; lo que no cabe se queda en el cofre
            var given = new int[SlotsPerChest];
            var ids = new ushort[SlotsPerChest];
            var left = false;
            var any = false;
            for (var k = 0; k < SlotsPerChest; k++)
            {
                var index = id * SlotsPerChest + k;
                var stack = Contents[index];
                if (stack.IsEmpty)
                {
                    continue;
                }
                inventory.TryAdd(stack.ItemId, stack.Count, out var remainder);
                ids[k] = stack.ItemId;
                given[k] = stack.Count - remainder;
                any |= given[k] > 0;
                left |= remainder > 0;
                Contents.Set(index, remainder > 0 ? stack.WithCount(remainder) : ItemStack.Empty);
            }
            if (!left)
            {
                entry.State = (byte)IslandChestState.Empty;
            }
            if (any)
            {
                entry.TakeCount++;
            }
            Entries.Set(id, entry);

            var result = !any ? IslandChestResult.Full : left ? IslandChestResult.Partial : IslandChestResult.Taken;
            if (logChests)
            {
                Debug.Log($"[CofreIsla][Host] {who} usa {chest.name} (id {id}): {result}" +
                          $"{(firstOpen ? " (primera apertura)" : string.Empty)} -> {(IslandChestState)entry.State}. " +
                          $"Inventario: {inventory.Describe()}");
            }
            Finish(who, id, result, firstOpen, ids, given);
        }

        // Botín de la zona: aleatorio del host derivado de la semilla de islas y del ChestId (repetible en pruebas).
        private void RollLoot(IslandChest chest, int id)
        {
            Array.Clear(_rollIds, 0, _rollIds.Length);
            Array.Clear(_rollCounts, 0, _rollCounts.Length);
            var n = chest.Loot != null
                ? chest.Loot.Roll(new IslandRandom(StateSeed).Fork(LootSalt + id), _rollIds, _rollCounts)
                : 0;
            var text = string.Empty;
            for (var k = 0; k < SlotsPerChest; k++)
            {
                var stack = k < n && _rollIds[k] != ItemStack.EmptyId && _rollCounts[k] > 0
                    ? new ItemStack(_rollIds[k], _rollCounts[k])
                    : ItemStack.Empty;
                Contents.Set(id * SlotsPerChest + k, stack);
                if (!stack.IsEmpty) text += $" {stack}";
            }
            if (logChests)
            {
                Debug.Log($"[CofreIsla][Host] Botín de {chest.name} (id {id}, semilla {StateSeed}):{text}");
            }
        }

        private void Finish(PlayerRef who, int id, IslandChestResult result, bool firstOpen,
            ushort[] ids = null, int[] given = null)
        {
            ushort Id(int k) => ids != null ? ids[k] : (ushort)0;
            byte N(int k) => given != null ? (byte)Mathf.Clamp(given[k], 0, byte.MaxValue) : (byte)0;
            RPC_Result(who, (byte)result, (byte)Mathf.Clamp(id, 0, byte.MaxValue), firstOpen,
                Id(0), N(0), Id(1), N(1), Id(2), N(2), Id(3), N(3));
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_Result([RpcTarget] PlayerRef player, byte result, byte chestId, NetworkBool firstOpen,
            ushort id0, byte n0, ushort id1, byte n1, ushort id2, byte n2, ushort id3, byte n3)
        {
            var notice = new IslandChestNotice((IslandChestResult)result, chestId, firstOpen,
                new[] { id0, id1, id2, id3 }, new int[] { n0, n1, n2, n3 });
            Debug.Log($"[CofreIsla][Local] resultado: {notice}");
            LastLocalNotice = notice.ToString();
            OnLocalChestResult?.Invoke(notice);
        }

        // Último resultado recibido en esta instancia (depuración).
        public static string LastLocalNotice { get; private set; } = "-";

        // Host (depuración): vuelve a cerrar un cofre con el botín sin tirar (-1 = todos).
        public bool DebugReset(int chestId)
        {
            if (!HasStateAuthority)
            {
                return false;
            }
            for (var i = 0; i < MaxChests; i++)
            {
                if (chestId >= 0 && i != chestId) continue;
                Entries.Set(i, default);
                for (var k = 0; k < SlotsPerChest; k++) Contents.Set(i * SlotsPerChest + k, ItemStack.Empty);
            }
            return true;
        }

        // ---------- Visual (todas las instancias) ----------

        public override void Render()
        {
#if UNITY_EDITOR
            // Órdenes de depuración llegadas por MPPM (IslandChestDebug.SendToClones)
            IslandChestDebug.PumpMppmCommands();
#endif
            Rebind();
            if (!IsReady)
            {
                return;
            }
            for (var i = 0; i < _chests.Count; i++)
            {
                var entry = Entries[i];
                if (!_visualsFresh && entry.State == _appliedState[i] && entry.TakeCount == _appliedTakes[i])
                {
                    continue;
                }
                var changed = !_visualsFresh;
                _appliedState[i] = entry.State;
                _appliedTakes[i] = entry.TakeCount;
                if (changed)
                {
                    OnChestChanged?.Invoke(_chests[i], (IslandChestState)entry.State);
                }
            }
            _visualsFresh = false;
        }
    }
}
