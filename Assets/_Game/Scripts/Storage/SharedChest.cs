using System;
using System.Collections.Generic;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using FaroALaDeriva.Network;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Storage
{
    // Cofre compartido del piso 1 del faro (F2-09; GDD §4: la Base desbloquea mesa de trabajo, cofre compartido y cama).
    //
    // Estado de red: [Networked] NetworkArray<ItemStack> de capacidad fija MaxSlots; se usan las primeras
    // StorageConfig.chestSlots (24). Apila hasta ItemData.MaxStack con las mismas reglas que el inventario (ItemSlotOps).
    // Vive en el propio objeto del cofre, hijo de Faro_Placeholder (objeto de red de escena): su NetworkObject lo
    // incluye al hornear la escena. Así el cofre se mueve con el faro en todas las instancias, no hace falta otro
    // NetworkObject ni spawnearlo, y un cliente que entra tarde recibe el contenido con el resto del faro.
    //
    // Autoridad: solo el host cambia las ranuras. Las peticiones de los jugadores llegan por PlayerStorage
    // (RPC InputAuthority -> StateAuthority del jugador, validadas en el host: Alma, distancia, índices) y se aplican
    // aquí en el mismo tick, una detrás de otra: dos jugadores que piden la misma ranura en el mismo tick no duplican
    // nada (el segundo la encuentra vacía o con lo que quede).
    // Con E (PlayerInteractor) abre o cierra la ventana local del jugador (PlayerStorage.ToggleChestLocal).
    public class SharedChest : NetworkBehaviour, IInteractable
    {
        // Capacidad fija del estado de red (48 ranuras x 4 bytes). StorageConfig.chestSlots elige cuántas se usan.
        public const int MaxSlots = 48;
        private const int DefaultSlots = 24;

        [SerializeField] private StorageConfig config;

        [Tooltip("Catálogo de items (pila máxima, categoría). Lo asigna StorageBuilder; si falta se usa el de " +
                 "NetworkSessionSettings.")]
        [SerializeField] private ItemDatabase itemDatabase;

        [Tooltip("Piso del faro en el que está (1 = Base).")]
        [Min(1)] [SerializeField] private int floor = 1;

        [Tooltip("Nombre visible (aviso \"[E] ...\" y título de la ventana).")]
        [SerializeField] private string displayName = "Cofre compartido";

        [Tooltip("Punto desde el que se mide el alcance (delante del cofre). Sin asignar: el propio objeto.")]
        [SerializeField] private Transform interactPoint;

        [Tooltip("Tapa (bisagra en el canto trasero). Se abre en local mientras algún jugador usa el cofre.")]
        [SerializeField] private Transform lid;

        [Networked, Capacity(MaxSlots)] private NetworkArray<ItemStack> Slots => default;

        // Visual (UI, audio): en Render cuando cambia el contenido, en cada instancia. Al suscribirse, leer GetSlot.
        public event Action OnChestChanged;
        // Visual: número de jugadores con el cofre abierto (tapa, sonido de abrir/cerrar).
        public event Action<int> OnUsersChanged;

        private static readonly List<SharedChest> s_all = new List<SharedChest>();
        public static IReadOnlyList<SharedChest> All => s_all;

        public StorageConfig Config => config;
        public int Floor => floor;
        public string DisplayName => displayName;
        public bool IsReady => Object != null && Object.IsValid;
        public int SlotCount => config != null ? Mathf.Clamp(config.chestSlots, 1, MaxSlots) : DefaultSlots;
        // Jugadores que lo tienen abierto (local, para visuales; el host también lo usa en el registro).
        public int UserCount { get; private set; }

        public ItemDatabase Database => itemDatabase != null
            ? itemDatabase
            : NetworkLauncher.Instance != null && NetworkLauncher.Instance.Settings != null
                ? NetworkLauncher.Instance.Settings.itemDatabase
                : null;

        public string InteractPrompt => displayName;
        public Vector3 InteractPoint => interactPoint != null ? interactPoint.position : transform.position;
        public float InteractRange => config != null ? config.interactRange : 2.2f;

        private ChangeDetector _changes;
        private Quaternion _lidClosed = Quaternion.identity;
        private float _lidAngle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_all.Clear();

        private void Awake()
        {
            if (lid != null)
            {
                _lidClosed = lid.localRotation;
            }
        }

        public override void Spawned()
        {
            if (Database == null)
            {
                Debug.LogError("[Cofre] Falta ItemDatabase (ni en SharedChest ni en NetworkSessionSettings).", this);
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            if (!s_all.Contains(this))
            {
                s_all.Add(this);
            }
            InteractableRegistry.Register(this);
            OnChestChanged?.Invoke();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            s_all.Remove(this);
            InteractableRegistry.Unregister(this);
        }

        private void OnDisable()
        {
            // Por si se desactiva sin Despawned (descarga de escena)
            s_all.Remove(this);
            InteractableRegistry.Unregister(this);
        }

        // ---------- IInteractable ----------

        public bool CanInteract(PlayerInteractor interactor) => IsReady && interactor != null && interactor.CanAct;

        // Abrir no cambia el contenido: cada movimiento se valida aparte (PlayerStorage). El "en uso" de la tapa lo
        // pide el dueño al abrir o cerrar su ventana (PlayerStorage.OpenChestId).
        public void InteractHost(PlayerInteractor interactor)
        {
        }

        public void InteractLocal(PlayerInteractor interactor)
        {
            var storage = interactor != null ? interactor.GetComponent<PlayerStorage>() : null;
            if (storage != null)
            {
                storage.ToggleChestLocal(this);
            }
        }

        // ---------- Lectura (todas las instancias) ----------

        public bool IsValidSlot(int index) => index >= 0 && index < SlotCount;

        public ItemStack GetSlot(int index) => IsReady && IsValidSlot(index) ? Slots[index] : ItemStack.Empty;

        public int Count(ushort itemId) => IsReady ? ItemSlotOps.Count(Slots, SlotCount, itemId) : 0;

        public int SpaceFor(ushort itemId) => IsReady ? ItemSlotOps.SpaceFor(Slots, SlotCount, itemId, MaxStack(itemId)) : 0;

        public int UsedSlotCount()
        {
            var used = 0;
            for (var i = 0; i < SlotCount && IsReady; i++)
            {
                if (!Slots[i].IsEmpty)
                {
                    used++;
                }
            }
            return used;
        }

        // ---------- API de host para otros sistemas (pruebas, guardado) ----------

        // Añade lo que quepa (pilas del mismo item y luego ranuras vacías). remainder = lo que no cupo. Solo host.
        public bool TryAdd(ushort itemId, int count, out int remainder)
        {
            remainder = Math.Max(count, 0);
            if (!CheckHost(nameof(TryAdd)) || count <= 0)
            {
                return count == 0;
            }
            var max = MaxStack(itemId);
            if (max <= 0)
            {
                Debug.LogWarning($"[Cofre] TryAdd: el item {itemId} no existe en ItemDatabase.", this);
                return false;
            }
            remainder = ItemSlotOps.Add(Slots, SlotCount, itemId, count, max);
            LogChange($"recibe {count - remainder}/{count} de {ItemName(itemId)} (sobra {remainder})");
            return remainder == 0;
        }

        // Vacía el cofre. Solo host (pruebas; más adelante, cargar partida).
        public void Clear()
        {
            if (!CheckHost(nameof(Clear)))
            {
                return;
            }
            Slots.Clear();
            LogChange("vaciado");
        }

        // ---------- Movimientos validados (los llama PlayerStorage en el host) ----------

        // Pasa "amount" unidades (<= 0 = la pila entera) de una ranura del inventario al cofre, con apilado.
        // Lo que no cabe se queda en la ranura del inventario.
        internal StorageResult HostDeposit(PlayerInventory inventory, int inventorySlot, int amount,
                                           out ushort itemId, out int moved)
        {
            itemId = ItemStack.EmptyId;
            moved = 0;
            if (!PlayerInventory.IsValidSlot(inventorySlot))
            {
                return StorageResult.InvalidSlot;
            }
            var stack = inventory.GetSlot(inventorySlot);
            if (stack.IsEmpty)
            {
                return StorageResult.EmptySlot;
            }
            itemId = stack.ItemId;
            var wanted = amount <= 0 || amount >= stack.Count ? stack.Count : amount;
            moved = Math.Min(wanted, SpaceFor(itemId));
            if (moved <= 0)
            {
                moved = 0;
                return StorageResult.ChestFull;
            }
            if (!inventory.TryRemoveFromSlot(inventorySlot, itemId, moved))
            {
                moved = 0;
                return StorageResult.EmptySlot;
            }
            var remainder = ItemSlotOps.Add(Slots, SlotCount, itemId, moved, MaxStack(itemId));
            if (remainder > 0)
            {
                // No debería pasar (se midió el hueco en este mismo tick): se devuelve a su ranura para no perderlo
                inventory.TryAddToSlot(inventorySlot, itemId, remainder);
                moved -= remainder;
            }
            LogChange($"{inventory.Object.InputAuthority} deposita {moved}/{wanted} de {ItemName(itemId)} " +
                      $"(ranura {inventorySlot} del inventario)");
            return moved < wanted ? StorageResult.Partial : StorageResult.Moved;
        }

        // Pasa "amount" unidades (<= 0 = la pila entera) de una ranura del cofre al inventario (TryAdd: pilas del mismo
        // item y luego ranuras vacías). Lo que no cabe se queda en la ranura del cofre.
        internal StorageResult HostWithdraw(PlayerInventory inventory, int chestSlot, int amount,
                                            out ushort itemId, out int moved)
        {
            itemId = ItemStack.EmptyId;
            moved = 0;
            if (!IsValidSlot(chestSlot))
            {
                return StorageResult.InvalidSlot;
            }
            var stack = Slots[chestSlot];
            if (stack.IsEmpty)
            {
                return StorageResult.EmptySlot;
            }
            itemId = stack.ItemId;
            var wanted = amount <= 0 || amount >= stack.Count ? stack.Count : amount;
            moved = Math.Min(wanted, inventory.SpaceFor(itemId));
            if (moved <= 0)
            {
                moved = 0;
                return StorageResult.InventoryFull;
            }
            Slots.Set(chestSlot, stack.WithCount(stack.Count - moved));
            inventory.TryAdd(itemId, moved, out var remainder);
            if (remainder > 0)
            {
                // No debería pasar: se devuelve a su ranura del cofre
                var current = Slots[chestSlot];
                Slots.Set(chestSlot, new ItemStack(itemId, (current.IsEmpty ? 0 : current.Count) + remainder));
                moved -= remainder;
            }
            LogChange($"{inventory.Object.InputAuthority} saca {moved}/{wanted} de {ItemName(itemId)} (ranura {chestSlot})");
            return moved < wanted ? StorageResult.Partial : StorageResult.Moved;
        }

        // Deposita todas las ranuras de recursos (ItemCategory.Resource) del inventario. Herramientas y armas se quedan.
        internal StorageResult HostDepositResources(PlayerInventory inventory, out int moved)
        {
            moved = 0;
            var db = Database;
            var found = false;
            var leftover = false;
            for (var i = 0; i < PlayerInventory.SlotCount; i++)
            {
                var stack = inventory.GetSlot(i);
                if (stack.IsEmpty || db == null || !db.TryGet(stack.ItemId, out var item)
                    || item.Category != ItemCategory.Resource)
                {
                    continue;
                }
                found = true;
                var result = HostDeposit(inventory, i, 0, out _, out var slotMoved);
                moved += slotMoved;
                if (result != StorageResult.Moved)
                {
                    leftover = true;
                }
            }
            if (!found)
            {
                return StorageResult.NothingToDeposit;
            }
            if (moved == 0)
            {
                return StorageResult.ChestFull;
            }
            return leftover ? StorageResult.Partial : StorageResult.Moved;
        }

        // ---------- Visual ----------

        public override void Render()
        {
            if (_changes != null)
            {
                foreach (var change in _changes.DetectChanges(this))
                {
                    if (change == nameof(Slots))
                    {
                        OnChestChanged?.Invoke();
                        break;
                    }
                }
            }
            UpdateUsers();
            AnimateLid();
        }

        private void UpdateUsers()
        {
            var users = 0;
            var players = PlayerStorage.All;
            for (var i = 0; i < players.Count; i++)
            {
                var player = players[i];
                // El jugador local cuenta al instante (sin esperar al host) para que la tapa responda a su E
                if (player != null && player.IsReady
                    && (player.OpenChestId == Id || (player.HasInputAuthority && player.OpenChest == this)))
                {
                    users++;
                }
            }
            if (users != UserCount)
            {
                UserCount = users;
                OnUsersChanged?.Invoke(users);
            }
        }

        private void AnimateLid()
        {
            if (lid == null)
            {
                return;
            }
            var target = UserCount > 0 && config != null ? config.lidOpenAngle : 0f;
            var speed = config != null ? config.lidSpeed : 240f;
            _lidAngle = Mathf.MoveTowards(_lidAngle, target, speed * Time.deltaTime);
            // Bisagra en el canto trasero: girar en -X levanta el frente (+Z)
            lid.localRotation = _lidClosed * Quaternion.Euler(-_lidAngle, 0f, 0f);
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
            Debug.LogWarning($"[Cofre] {operation} solo se puede llamar en el host (StateAuthority).", this);
            return false;
        }

        private void LogChange(string what)
        {
            if (config == null || config.logChanges)
            {
                Debug.Log($"[Cofre][Host] {what} (tick {Runner.Tick.Raw}). {Describe()}", this);
            }
        }

        // Resumen de las ranuras usadas (depuración).
        public string Describe()
        {
            if (!IsReady)
            {
                return "(sin spawnear)";
            }
            var sb = new System.Text.StringBuilder();
            sb.Append($"{displayName} {UsedSlotCount()}/{SlotCount} [");
            var first = true;
            for (var i = 0; i < SlotCount; i++)
            {
                var s = Slots[i];
                if (s.IsEmpty)
                {
                    continue;
                }
                if (!first)
                {
                    sb.Append(' ');
                }
                first = false;
                sb.Append($"{i}:{ItemName(s.ItemId)}x{s.Count}");
            }
            sb.Append(']');
            return sb.ToString();
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Storage/StorageBuilder.cs).
        public void EditorSetup(StorageConfig newConfig, ItemDatabase newDatabase, int newFloor, string newName,
                                Transform newInteractPoint, Transform newLid)
        {
            config = newConfig;
            itemDatabase = newDatabase;
            floor = Mathf.Max(1, newFloor);
            displayName = newName;
            interactPoint = newInteractPoint;
            lid = newLid;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.5f);
            Gizmos.DrawWireSphere(InteractPoint, InteractRange);
        }
#endif
    }
}
