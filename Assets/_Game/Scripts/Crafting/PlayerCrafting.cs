using System;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.Network;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Crafting
{
    // Crafteo del guardafaros en red (F2-08, GDD §3: se craftea en las mesas de los pisos del faro).
    // Flujo:
    //   1. El dueño pide RequestCraft(recipeId) (panel de depuración, UI de @ui o CraftingDebug). En un cliente va por
    //      RPC InputAuthority -> StateAuthority; en el host se aplica directamente.
    //   2. El host valida en este orden: receta existe, CanAct (el Alma no craftea), desbloqueada (piso/zona),
    //      al alcance de una mesa del tipo y piso de la receta (distancia medida en el host, con el faro moviéndose),
    //      ingredientes (Count) y espacio para el resultado.
    //   3. Aplica en el mismo tick, todo o nada: copia las ranuras, TryRemove de cada ingrediente y TryAdd del
    //      resultado; si algo falla, RestoreSlots (el estado de red no llega a cambiar).
    //      Espacio: cuenta los huecos que dejan los ingredientes (p. ej. con 4 de madera justas en una ranura, el
    //      hacha cabe ahí aunque el inventario esté lleno).
    //   4. El resultado vuelve solo al que pidió por RPC (OnCraftResult). El inventario se ve por su propio estado de red.
    // Abrir/cerrar la mesa (OpenStation) es solo local: no es estado de red.
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerCrafting : NetworkBehaviour
    {
        [Tooltip("Catálogo de recetas. Lo asigna PlayerBuilder; si falta se usa el de NetworkSessionSettings.")]
        [SerializeField] private RecipeDatabase recipeDatabase;
        [SerializeField] private CraftingConfig config;

        // OnCraftResult: solo en la instancia del jugador que pidió. OnStationChanged: local, al abrir o cerrar una mesa.
        public event Action<CraftNotice> OnCraftResult;
        public event Action<CraftingStation> OnStationChanged;

        public static PlayerCrafting Local { get; private set; }

        // Solo depuración (en memoria, en cada instancia): sustituye el piso del faro / la zona si es >= 0.
        public static int DebugUnlockedFloorOverride = -1;
        public static int DebugUnlockedZoneOverride = -1;

        public RecipeDatabase Database => recipeDatabase != null
            ? recipeDatabase
            : NetworkLauncher.Instance != null && NetworkLauncher.Instance.Settings != null
                ? NetworkLauncher.Instance.Settings.recipeDatabase
                : null;

        public CraftingConfig Config => config;
        public PlayerInventory Inventory => _inventory;
        public bool IsReady => Object != null && Object.IsValid;
        public CraftNotice LastNotice { get; private set; }
        public float LastNoticeTime { get; private set; } = -1f;
        public bool HasNotice => LastNoticeTime >= 0f;

        // Local (dueño): mesa abierta ahora (null = ninguna).
        public CraftingStation OpenStation { get; private set; }

        // Piso desbloqueado = pisos construidos del faro (LighthouseFloors, [Networked], F3-12). Sin faro en la escena
        // (pruebas sueltas): CraftingConfig.unlockedFloor.
        public int UnlockedFloor
        {
            get
            {
                if (DebugUnlockedFloorOverride >= 0) return DebugUnlockedFloorOverride;
                var floors = LighthouseFloors.Instance;
                if (floors != null && floors.IsReady) return floors.Floors;
                return config != null ? config.unlockedFloor : 1;
            }
        }

        // Zona desbloqueada = la mayor entre CraftingConfig.unlockedZone y la zona del mar en la que está el faro
        // (F4-04, ZoneDirector). Sin director (escena sin zonas) se usa la zona del ciclo (DayNightCycle.Zone, 5 noches).
        public int UnlockedZone
        {
            get
            {
                if (DebugUnlockedZoneOverride >= 0) return DebugUnlockedZoneOverride;
                var zone = config != null ? config.unlockedZone : 1;
                var cycle = DayNightCycle.Instance;
                var cycleZone = cycle != null && cycle.IsReady ? cycle.Zone : 1;
                return Mathf.Max(zone, World.Zones.ZoneDirector.CurrentZoneOr(cycleZone));
            }
        }

        private PlayerInventory _inventory;
        private PlayerLife _life;
        private PlayerInteractor _interactor;
        private readonly ItemStack[] _snapshot = new ItemStack[PlayerInventory.SlotCount];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Local = null;
            DebugUnlockedFloorOverride = -1;
            DebugUnlockedZoneOverride = -1;
        }

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _life = GetComponent<PlayerLife>();
            _interactor = GetComponent<PlayerInteractor>();
        }

        public override void Spawned()
        {
            if (Database == null)
            {
                Debug.LogError("[Crafteo] Falta RecipeDatabase (ni en PlayerCrafting ni en NetworkSessionSettings).", this);
            }
            if (HasInputAuthority)
            {
                Local = this;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            CloseStationLocal();
            if (Local == this)
            {
                Local = null;
            }
        }

        // ---------- Petición (dueño) ----------

        // Pide craftear una receta. Devuelve false si no se pudo enviar (no es el dueño). El host decide el resultado.
        public bool RequestCraft(ushort recipeId)
        {
            if (!IsReady || !HasInputAuthority)
            {
                Debug.LogWarning($"[Crafteo] RequestCraft: solo el dueño puede pedirlo " +
                                 $"(dueño {(IsReady ? Object.InputAuthority.ToString() : "-")}).", this);
                return false;
            }
            if (HasStateAuthority)
            {
                ApplyCraft(recipeId);
                return true;
            }
            RPC_RequestCraft(recipeId);
            return true;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestCraft(ushort recipeId, RpcInfo info = default)
        {
            // Defensa extra: la RPC solo vale si la manda el dueño (o es local en el propio host).
            if (!info.IsInvokeLocal && info.Source != Object.InputAuthority)
            {
                Debug.LogWarning($"[Crafteo][Host] RPC de {info.Source} sobre el crafteo de {Object.InputAuthority}: ignorada.");
                return;
            }
            ApplyCraft(recipeId);
        }

        // ---------- Host ----------

        // Valida y aplica una receta para este jugador. Solo host.
        private CraftResult ApplyCraft(ushort recipeId)
        {
            if (!HasStateAuthority)
            {
                return CraftResult.UnknownRecipe;
            }
            var db = Database;
            if (db == null || !db.TryGet(recipeId, out var recipe) || recipe.Result == null)
            {
                return Finish(CraftResult.UnknownRecipe, recipeId, null);
            }
            if (_life != null && !_life.CanAct)
            {
                return Finish(CraftResult.Soul, recipeId, recipe);
            }
            if (!CraftingRules.IsUnlocked(recipe, UnlockedFloor, UnlockedZone))
            {
                return Finish(CraftResult.Locked, recipeId, recipe);
            }
            var station = FindStationInRange(recipe, out var distance);
            if (station == null)
            {
                return Finish(CraftResult.NotAtStation, recipeId, recipe, distance);
            }
            if (!CraftingRules.HasIngredients(recipe, _inventory))
            {
                return Finish(CraftResult.MissingIngredients, recipeId, recipe);
            }

            // Todo o nada en este tick
            _inventory.CaptureSlots(_snapshot);
            var ok = true;
            foreach (var ingredient in recipe.Ingredients)
            {
                if (!_inventory.TryRemove(ingredient.item.Id, ingredient.amount))
                {
                    ok = false;
                    break;
                }
            }
            if (!ok)
            {
                _inventory.RestoreSlots(_snapshot);
                return Finish(CraftResult.MissingIngredients, recipeId, recipe);
            }
            if (!_inventory.TryAdd(recipe.Result.Id, recipe.ResultAmount, out _))
            {
                _inventory.RestoreSlots(_snapshot);
                return Finish(CraftResult.NoSpace, recipeId, recipe);
            }
            return Finish(CraftResult.Crafted, recipeId, recipe, distance, station);
        }

        // Mesa válida para la receta más cercana al alcance (host). distance = la de la mesa válida más cercana,
        // esté o no al alcance (para el registro).
        private CraftingStation FindStationInRange(RecipeData recipe, out float distance)
        {
            distance = float.MaxValue;
            CraftingStation best = null;
            var tolerance = config != null ? config.hostRangeTolerance : 0f;
            var stations = CraftingStation.All;
            for (var i = 0; i < stations.Count; i++)
            {
                var station = stations[i];
                if (!CraftingRules.StationFits(recipe, station))
                {
                    continue;
                }
                var d = DistanceTo(station);
                if (d >= distance)
                {
                    continue;
                }
                distance = d;
                best = d <= station.InteractRange + tolerance ? station : null;
            }
            return best;
        }

        public float DistanceTo(CraftingStation station)
        {
            if (station == null)
            {
                return float.MaxValue;
            }
            return _interactor != null
                ? _interactor.DistanceTo(station)
                : Vector3.Distance(transform.position + Vector3.up, station.InteractPoint);
        }

        private CraftResult Finish(CraftResult result, ushort recipeId, RecipeData recipe, float distance = -1f,
                                   CraftingStation station = null)
        {
            var name = recipe != null ? recipe.DisplayName : $"#{recipeId}";
            if (result == CraftResult.Crafted)
            {
                if (config == null || config.logCrafts)
                {
                    Debug.Log($"[Crafteo][Host] {Object.InputAuthority} craftea {recipe.ResultAmount} {name} en " +
                              $"{station.DisplayName} (piso {station.Floor}, a {distance:F2} m; tick {Runner.Tick.Raw}). " +
                              _inventory.Describe());
                }
            }
            else if (config == null || config.logRejected)
            {
                var extra = result == CraftResult.NotAtStation
                    ? distance < float.MaxValue ? $", mesa más cercana a {distance:F2} m" : ", no hay mesa válida"
                    : string.Empty;
                Debug.Log($"[Crafteo][Host] {Object.InputAuthority} rechazado: {result} ({name}{extra}; tick {Runner.Tick.Raw}).");
            }
            RPC_CraftResult((byte)result, recipeId);
            return result;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority, Channel = RpcChannel.Reliable)]
        private void RPC_CraftResult(byte result, ushort recipeId)
        {
            var notice = new CraftNotice((CraftResult)result, recipeId);
            LastNotice = notice;
            LastNoticeTime = Time.unscaledTime;
            Debug.Log($"[Crafteo][Local] resultado: {notice}");
            OnCraftResult?.Invoke(notice);
        }

        // ---------- Mesa abierta (local, dueño) ----------

        public void ToggleStationLocal(CraftingStation station)
        {
            if (!IsReady || !HasInputAuthority || station == null)
            {
                return;
            }
            if (OpenStation == station)
            {
                CloseStationLocal();
            }
            else
            {
                OpenStationLocal(station);
            }
        }

        public void OpenStationLocal(CraftingStation station)
        {
            if (!IsReady || !HasInputAuthority || station == null || OpenStation == station)
            {
                return;
            }
            OpenStation = station;
            if (_interactor != null)
            {
                _interactor.SetLocalFocus(station);
            }
            OnStationChanged?.Invoke(station);
        }

        public void CloseStationLocal()
        {
            if (OpenStation == null)
            {
                return;
            }
            var station = OpenStation;
            OpenStation = null;
            if (_interactor != null)
            {
                _interactor.ClearLocalFocus(station);
            }
            OnStationChanged?.Invoke(null);
        }

        // La mesa abierta se cierra sola si el jugador se aleja, cae como Alma o la mesa desaparece.
        private void Update()
        {
            if (OpenStation == null || !IsReady || !HasInputAuthority)
            {
                return;
            }
            var extra = config != null ? config.panelCloseExtraRange : 0.5f;
            if (!OpenStation.isActiveAndEnabled || (_life != null && !_life.CanAct)
                || DistanceTo(OpenStation) > OpenStation.InteractRange + extra)
            {
                CloseStationLocal();
            }
        }
    }
}
