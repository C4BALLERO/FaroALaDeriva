using System;
using System.Collections.Generic;
using FaroALaDeriva.Items;
using FaroALaDeriva.Network;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Inventory
{
    // Inventario del guardafaros en red (F2-04, GDD §2: 16 espacios + barra rápida de 6, recursos apilados hasta 50).
    //
    // Layout (22 ranuras en un solo NetworkArray<ItemStack>):
    //   0–5   barra rápida (teclas 1–6 / rueda; SelectedSlot es una de estas)
    //   6–21  mochila (16)
    //
    // Autoridad: solo el host (StateAuthority) cambia las ranuras. Todos los clientes las leen (GetSlot, Count...).
    //   - API de host para otros sistemas: TryAdd, TryRemove, Clear. Sin comprobar vida: un Alma puede recibir
    //     items de sistemas del host; quien recolecta o craftea debe comprobar PlayerLife.CanAct antes.
    //   - Acciones del jugador (mover, intercambiar, combinar, partir, seleccionar): Request* desde el dueño;
    //     en el cliente van por RPC InputAuthority -> StateAuthority y el host las valida. El Alma no puede mover
    //     ni partir pilas (PlayerLife.CanAct); seleccionar ranura sí puede (no usa el item).
    //   - La selección por teclado/rueda viaja en el input de red (PlayerInputData.HotbarSlot) y se predice.
    // Muerte: el inventario se conserva al caer como Alma y al reaparecer (el GDD no define pérdida de items).
    public class PlayerInventory : NetworkBehaviour
    {
        // Tamaños fijos (GDD §2). El estado de red necesita una capacidad constante.
        public const int HotbarSize = 6;
        public const int BackpackSize = 16;
        public const int SlotCount = HotbarSize + BackpackSize;
        public const int BackpackStart = HotbarSize;

        [Tooltip("Catálogo de items (pila máxima, nombres). Lo asigna PlayerBuilder; si falta se usa el de NetworkSessionSettings.")]
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private InventoryConfig config;

        [Networked, Capacity(SlotCount)] private NetworkArray<ItemStack> Slots => default;
        // Ranura seleccionada de la barra rápida (0–5).
        [Networked] public int SelectedSlot { get; private set; }

        // Visual (HUD, audio). Se lanzan en Render cuando cambia el estado de red, en cada instancia.
        // Al suscribirse, leer el estado actual (GetSlot, SelectedSlot): el evento solo avisa de cambios.
        public event Action OnInventoryChanged;
        public event Action<int> OnSelectedSlotChanged;

        // Inventarios vivos en esta instancia y el del jugador local (para HUD y depuración).
        private static readonly List<PlayerInventory> s_all = new List<PlayerInventory>();
        public static IReadOnlyList<PlayerInventory> All => s_all;
        public static PlayerInventory Local { get; private set; }
        public static event Action<PlayerInventory> OnLocalInventorySpawned;

        public ItemDatabase Database => itemDatabase != null
            ? itemDatabase
            : NetworkLauncher.Instance != null && NetworkLauncher.Instance.Settings != null
                ? NetworkLauncher.Instance.Settings.itemDatabase
                : null;

        public InventoryConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid;
        public ItemStack SelectedStack => IsReady ? Slots[SelectedSlot] : ItemStack.Empty;

        private PlayerLife _life;
        private ChangeDetector _changes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_all.Clear();
            Local = null;
            OnLocalInventorySpawned = null;
        }

        private void Awake()
        {
            _life = GetComponent<PlayerLife>();
        }

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                Slots.Clear();
                SelectedSlot = 0;
            }
            if (Database == null)
            {
                Debug.LogError("[Inventory] Falta ItemDatabase (ni en PlayerInventory ni en NetworkSessionSettings).", this);
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            s_all.Add(this);
            if (HasInputAuthority)
            {
                Local = this;
                OnLocalInventorySpawned?.Invoke(this);
            }
            OnInventoryChanged?.Invoke();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            s_all.Remove(this);
            if (Local == this)
            {
                Local = null;
            }
        }

        // ---------- Lectura (todas las instancias) ----------

        public static bool IsValidSlot(int index) => index >= 0 && index < SlotCount;
        public static bool IsHotbarSlot(int index) => index >= 0 && index < HotbarSize;

        public ItemStack GetSlot(int index) => IsReady && IsValidSlot(index) ? Slots[index] : ItemStack.Empty;

        // Unidades totales de un item en todas las ranuras.
        public int Count(ushort itemId)
        {
            if (!IsReady || itemId == ItemStack.EmptyId)
            {
                return 0;
            }
            var total = 0;
            for (var i = 0; i < SlotCount; i++)
            {
                var stack = Slots[i];
                if (stack.ItemId == itemId)
                {
                    total += stack.Count;
                }
            }
            return total;
        }

        public int Count(ItemData item) => item != null ? Count(item.Id) : 0;

        // Unidades de un item que caben ahora (huecos de pilas existentes + ranuras vacías).
        public int SpaceFor(ushort itemId)
        {
            var max = MaxStack(itemId);
            if (!IsReady || max <= 0)
            {
                return 0;
            }
            var space = 0;
            for (var i = 0; i < SlotCount; i++)
            {
                var stack = Slots[i];
                if (stack.IsEmpty)
                {
                    space += max;
                }
                else if (stack.ItemId == itemId && stack.Count < max)
                {
                    space += max - stack.Count;
                }
            }
            return space;
        }

        public bool HasSpaceFor(ushort itemId, int count) => count <= 0 || SpaceFor(itemId) >= count;
        public bool HasSpaceFor(ItemData item, int count) => item != null && HasSpaceFor(item.Id, count);

        public int EmptySlotCount()
        {
            var empty = 0;
            for (var i = 0; i < SlotCount && IsReady; i++)
            {
                if (Slots[i].IsEmpty)
                {
                    empty++;
                }
            }
            return empty;
        }

        // ---------- API de host para otros sistemas ----------

        // Añade hasta "count" unidades: primero rellena pilas del mismo item, luego ocupa ranuras vacías
        // (en orden de índice: barra rápida y después mochila), sin pasar de la pila máxima del item.
        // Lo que cabe se añade aunque no quepa todo. remainder = lo que no cupo.
        // Devuelve true solo si cupo todo (remainder == 0). Solo host.
        public bool TryAdd(ushort itemId, int count, out int remainder)
        {
            remainder = Math.Max(count, 0);
            if (!CheckHost(nameof(TryAdd)) || count < 0)
            {
                return false;
            }
            if (count == 0)
            {
                return true;
            }
            var max = MaxStack(itemId);
            if (max <= 0)
            {
                Debug.LogWarning($"[Inventory] TryAdd: el item {itemId} no existe en ItemDatabase.", this);
                return false;
            }

            // 1) Pilas existentes del mismo item
            for (var i = 0; i < SlotCount && remainder > 0; i++)
            {
                var stack = Slots[i];
                if (stack.ItemId != itemId || stack.Count >= max)
                {
                    continue;
                }
                var put = Math.Min(max - stack.Count, remainder);
                Slots.Set(i, stack.WithCount(stack.Count + put));
                remainder -= put;
            }
            // 2) Ranuras vacías
            for (var i = 0; i < SlotCount && remainder > 0; i++)
            {
                if (!Slots[i].IsEmpty)
                {
                    continue;
                }
                var put = Math.Min(max, remainder);
                Slots.Set(i, new ItemStack(itemId, put));
                remainder -= put;
            }

            LogChange($"añade {count - remainder}/{count} de {ItemName(itemId)} (sobra {remainder})");
            return remainder == 0;
        }

        public bool TryAdd(ItemData item, int count, out int remainder)
        {
            if (item == null)
            {
                remainder = Math.Max(count, 0);
                return false;
            }
            return TryAdd(item.Id, count, out remainder);
        }

        // Añade "count" unidades en una ranura concreta: solo si está vacía o tiene el mismo item con sitio para todo
        // (todo o nada). Para colocar items fijos (arma inicial, F3-07). Solo host.
        public bool TryAddToSlot(int slot, ushort itemId, int count)
        {
            if (!CheckHost(nameof(TryAddToSlot)) || !IsValidSlot(slot) || count <= 0 || itemId == ItemStack.EmptyId)
            {
                return false;
            }
            var max = MaxStack(itemId);
            var stack = Slots[slot];
            var current = stack.IsEmpty ? 0 : stack.ItemId == itemId ? stack.Count : -1;
            if (max <= 0 || current < 0 || current + count > max)
            {
                return false;
            }
            Slots.Set(slot, new ItemStack(itemId, current + count));
            LogChange($"añade {count} de {ItemName(itemId)} en la ranura {slot}");
            return true;
        }

        // Quita "count" unidades solo si las hay todas (todo o nada). Quita desde la última ranura hacia la
        // primera: la mochila se vacía antes que la barra rápida. Solo host.
        public bool TryRemove(ushort itemId, int count)
        {
            if (!CheckHost(nameof(TryRemove)) || count < 0 || itemId == ItemStack.EmptyId)
            {
                return false;
            }
            if (count == 0)
            {
                return true;
            }
            if (Count(itemId) < count)
            {
                return false;
            }
            var left = count;
            for (var i = SlotCount - 1; i >= 0 && left > 0; i--)
            {
                var stack = Slots[i];
                if (stack.ItemId != itemId)
                {
                    continue;
                }
                var take = Math.Min(stack.Count, left);
                Slots.Set(i, stack.WithCount(stack.Count - take));
                left -= take;
            }
            LogChange($"quita {count} de {ItemName(itemId)}");
            return true;
        }

        public bool TryRemove(ItemData item, int count) => item != null && TryRemove(item.Id, count);

        // F2-08: copia las 22 ranuras en buffer (largo >= SlotCount). Cualquier instancia.
        // Con RestoreSlots permite operaciones de varios pasos todo o nada (crafteo; más adelante, cofre).
        public void CaptureSlots(ItemStack[] buffer)
        {
            if (!IsReady || buffer == null || buffer.Length < SlotCount)
            {
                return;
            }
            for (var i = 0; i < SlotCount; i++)
            {
                buffer[i] = Slots[i];
            }
        }

        // Deja las ranuras exactamente como en buffer (copiado antes con CaptureSlots en el mismo tick). Solo host.
        public void RestoreSlots(ItemStack[] buffer)
        {
            if (!CheckHost(nameof(RestoreSlots)) || buffer == null || buffer.Length < SlotCount)
            {
                return;
            }
            for (var i = 0; i < SlotCount; i++)
            {
                Slots.Set(i, buffer[i]);
            }
            LogChange("restaurado (operación deshecha)");
        }

        // Vacía todas las ranuras. Solo host (pruebas; más adelante, cargar partida).
        public void Clear()
        {
            if (!CheckHost(nameof(Clear)))
            {
                return;
            }
            Slots.Clear();
            LogChange("vaciado");
        }

        // ---------- Acciones del jugador (las pide el dueño, las valida el host) ----------

        // Mueve "amount" unidades de la ranura "from" a "to" (amount <= 0 o >= pila = la pila entera):
        //   destino vacío     -> mueve
        //   mismo item        -> combina hasta la pila máxima; lo que no cabe se queda en el origen
        //   otro item         -> intercambia (solo con la pila entera; con parte se rechaza)
        // Devuelve false si no se pudo enviar (no es el dueño o ranuras inválidas). El host decide el resultado.
        public bool RequestMove(int from, int to, int amount = 0)
        {
            if (!CanRequest(nameof(RequestMove)) || !IsValidSlot(from) || !IsValidSlot(to) || from == to)
            {
                return false;
            }
            if (HasStateAuthority)
            {
                return ApplyMove(from, to, amount);
            }
            RPC_RequestMove((byte)from, (byte)to, Math.Max(amount, 0));
            return true;
        }

        // Parte la pila de "from" por la mitad (la mitad menor va a la primera ranura vacía). Pila >= 2.
        public bool RequestSplit(int from)
        {
            if (!CanRequest(nameof(RequestSplit)) || !IsValidSlot(from))
            {
                return false;
            }
            if (HasStateAuthority)
            {
                return ApplySplit(from);
            }
            RPC_RequestSplit((byte)from);
            return true;
        }

        // Selecciona una ranura de la barra rápida (0–5) desde UI o depuración. Las teclas 1–6 y la rueda
        // no pasan por aquí: viajan en el input de red (PlayerInputData.HotbarSlot).
        public bool RequestSelectSlot(int slot)
        {
            if (!CanRequest(nameof(RequestSelectSlot)) || !IsHotbarSlot(slot))
            {
                return false;
            }
            if (HasStateAuthority)
            {
                SelectedSlot = slot;
                return true;
            }
            RPC_RequestSelect((byte)slot);
            return true;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestMove(byte from, byte to, int amount, RpcInfo info = default)
        {
            if (IsFromOwner(info))
            {
                ApplyMove(from, to, amount);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestSplit(byte from, RpcInfo info = default)
        {
            if (IsFromOwner(info))
            {
                ApplySplit(from);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestSelect(byte slot, RpcInfo info = default)
        {
            if (IsFromOwner(info) && IsHotbarSlot(slot))
            {
                SelectedSlot = slot;
            }
        }

        // Host: valida y aplica un movimiento pedido por el jugador.
        private bool ApplyMove(int from, int to, int amount)
        {
            if (!ValidatePlayerAction("mover", from, to))
            {
                return false;
            }
            var src = Slots[from];
            var dst = Slots[to];
            if (src.IsEmpty)
            {
                return Reject($"mover {from}->{to}: origen vacío");
            }
            var whole = amount <= 0 || amount >= src.Count;
            var moving = whole ? src.Count : amount;

            if (dst.IsEmpty)
            {
                Slots.Set(to, src.WithCount(moving));
                Slots.Set(from, src.WithCount(src.Count - moving));
                LogChange($"mueve {moving} de {ItemName(src.ItemId)} {from}->{to}");
                return true;
            }
            if (dst.ItemId == src.ItemId)
            {
                var max = MaxStack(src.ItemId);
                var put = Math.Min(moving, Math.Max(max - dst.Count, 0));
                if (put <= 0)
                {
                    return Reject($"combinar {from}->{to}: destino lleno");
                }
                Slots.Set(to, dst.WithCount(dst.Count + put));
                Slots.Set(from, src.WithCount(src.Count - put));
                LogChange($"combina {put} de {ItemName(src.ItemId)} {from}->{to}");
                return true;
            }
            if (!whole)
            {
                return Reject($"mover parte {from}->{to}: el destino tiene otro item");
            }
            Slots.Set(to, src);
            Slots.Set(from, dst);
            LogChange($"intercambia {from}<->{to}");
            return true;
        }

        // Host: valida y parte una pila.
        private bool ApplySplit(int from)
        {
            if (!ValidatePlayerAction("partir", from, from))
            {
                return false;
            }
            var src = Slots[from];
            if (src.Count < 2)
            {
                return Reject($"partir {from}: hace falta una pila de 2 o más");
            }
            var to = -1;
            for (var i = 0; i < SlotCount; i++)
            {
                if (Slots[i].IsEmpty)
                {
                    to = i;
                    break;
                }
            }
            if (to < 0)
            {
                return Reject($"partir {from}: no hay ranura vacía");
            }
            var half = src.Count / 2;
            Slots.Set(to, src.WithCount(half));
            Slots.Set(from, src.WithCount(src.Count - half));
            LogChange($"parte {from}: {src.Count - half} se quedan, {half} -> {to}");
            return true;
        }

        // ---------- Selección por input (predicha en el cliente dueño) ----------

        public override void FixedUpdateNetwork()
        {
            if (!GetInput(out PlayerInputData input) || input.HotbarSlot == 0)
            {
                return;
            }
            var slot = input.HotbarSlot - 1;
            if (IsHotbarSlot(slot) && slot != SelectedSlot)
            {
                SelectedSlot = slot;
            }
        }

        // ---------- Visual ----------

        public override void Render()
        {
            var slotsChanged = false;
            var selectedChanged = false;
            foreach (var change in _changes.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(Slots):
                        slotsChanged = true;
                        break;
                    case nameof(SelectedSlot):
                        selectedChanged = true;
                        break;
                }
            }
            if (slotsChanged)
            {
                OnInventoryChanged?.Invoke();
            }
            if (selectedChanged)
            {
                OnSelectedSlotChanged?.Invoke(SelectedSlot);
            }
        }

        // ---------- Utilidades ----------

        public int MaxStack(ushort itemId)
        {
            var db = Database;
            return db != null ? db.GetMaxStack(itemId) : 0;
        }

        public string ItemName(ushort itemId)
        {
            var db = Database;
            return db != null && db.TryGet(itemId, out var item) ? item.DisplayName : $"#{itemId}";
        }

        private bool CheckHost(string operation)
        {
            if (IsReady && HasStateAuthority)
            {
                return true;
            }
            Debug.LogWarning($"[Inventory] {operation} solo se puede llamar en el host (StateAuthority).", this);
            return false;
        }

        // Solo el jugador dueño de este inventario puede pedir acciones.
        private bool CanRequest(string operation)
        {
            if (IsReady && HasInputAuthority)
            {
                return true;
            }
            Debug.LogWarning($"[Inventory] {operation}: solo el dueño de este inventario puede pedirlo " +
                             $"(dueño {(IsReady ? Object.InputAuthority.ToString() : "-")}).", this);
            return false;
        }

        // Defensa extra en el host: la RPC solo vale si la manda el dueño (o es local en el propio host).
        private bool IsFromOwner(RpcInfo info)
        {
            if (info.IsInvokeLocal || info.Source == Object.InputAuthority)
            {
                return true;
            }
            return Reject($"RPC de {info.Source} sobre el inventario de {Object.InputAuthority}");
        }

        private bool ValidatePlayerAction(string action, int from, int to)
        {
            if (!HasStateAuthority)
            {
                return false;
            }
            if (!IsValidSlot(from) || !IsValidSlot(to))
            {
                return Reject($"{action}: ranura inválida ({from}, {to})");
            }
            if (_life != null && !_life.CanAct)
            {
                return Reject($"{action}: es Alma");
            }
            return true;
        }

        private bool Reject(string reason)
        {
            if (config == null || config.logRejected)
            {
                Debug.Log($"[Inventory] {Object.InputAuthority} rechazado: {reason}", this);
            }
            return false;
        }

        private void LogChange(string what)
        {
            if (config != null && config.logChanges)
            {
                Debug.Log($"[Inventory] {Object.InputAuthority} {what} (tick {Runner.Tick.Raw}).", this);
            }
        }

        // Resumen de las 22 ranuras (depuración).
        public string Describe()
        {
            if (!IsReady)
            {
                return "(sin spawnear)";
            }
            var sb = new System.Text.StringBuilder();
            sb.Append($"{Object.InputAuthority} sel={SelectedSlot} barra=[");
            for (var i = 0; i < SlotCount; i++)
            {
                if (i == BackpackStart)
                {
                    sb.Append("] mochila=[");
                }
                else if (i > 0)
                {
                    sb.Append(' ');
                }
                var s = Slots[i];
                sb.Append(s.IsEmpty ? "-" : $"{ItemName(s.ItemId)}x{s.Count}");
            }
            sb.Append(']');
            return sb.ToString();
        }
    }
}
