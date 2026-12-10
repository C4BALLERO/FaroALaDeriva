using FaroALaDeriva.Boat;
using FaroALaDeriva.Cameras;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Player;
using FaroALaDeriva.Storage;
using FaroALaDeriva.World.Chests;
using FaroALaDeriva.World.Zones;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // HUD provisional y ventanas del jugador local (F2-10), con UI Toolkit (Assets/_Game/UI/Hud.uxml + Hud.uss).
    // Vive en Bootstrap como hijo de NetworkLauncher (DontDestroyOnLoad): una sola por instancia del juego, sobrevive
    // a la carga de Mar y no se duplica al reaparecer (el jugador no se despawnea como Alma). Se engancha sola al
    // jugador local (PlayerInventory.Local) y se oculta sin él (menú).
    // Solo visual y local: lee estado [Networked] y eventos; las acciones van por las APIs de petición de cada sistema
    // (RequestMove, RequestCraft, RequestDeposit...), que el host valida.
    [RequireComponent(typeof(UIDocument))]
    public class GameHud : MonoBehaviour
    {
        public enum WindowMode : byte
        {
            None = 0,
            Inventory = 1, // inventario + crafteo (Tab / I, o E en una mesa)
            Chest = 2,     // cofre compartido (E en el cofre)
            Map = 3        // mapa del timón (F4-03): M, o al tomar el timón
        }

        [SerializeField] private UiTexts texts;
        [SerializeField] private HudConfig config;
        [Tooltip("Mismo asset que usa PlayerInputProvider. Acciones: Player/Inventory (Tab, I) y UI/Cancel (Escape).")]
        [SerializeField] private InputActionAsset inputActions;

        public static GameHud Instance { get; private set; }

        public WindowMode Mode { get; private set; }
        public bool IsBound => _inventory != null;
        public HudNotices Notices => _notices;
        public HudPrompt Prompt => _prompt;
        public InventoryWindow Inventory => _inventoryWindow;
        public ChestWindow ChestView => _chestWindow;
        // Tutorial de Vela (F3-15) y gancho para que Vela hable (zonas, humores). null sin VelaTutorialConfig.
        public VelaTutorial Vela => _vela;
        // Mapa del timón y tira de viaje (F4-03). null sin HudConfig.navigationMap.
        public NavigationMapWindow Map => _mapWindow;
        public HudVoyageStrip Voyage => _voyage;
        public HudConfig Config => config;
        public VisualElement Root => _root;

        private UIDocument _document;
        private VisualElement _root;
        private VisualElement _windowLayer;
        private HudVitals _vitals;
        private HudHotbar _hotbar;
        private HudNotices _notices;
        private HudPrompt _prompt;
        private ItemTooltip _tooltip;
        private DragGhost _ghost;
        private InventoryWindow _inventoryWindow;
        private ChestWindow _chestWindow;
        private VelaTutorial _vela;
        private NavigationMapWindow _mapWindow;
        private HudVoyageStrip _voyage;
        private bool _mapOpenedByHelm;
        private bool _built;
        private bool _cursorRequested;
        private bool _openedByStation;
        private bool _reportedMissing;

        private InputAction _toggleInventory;
        private InputAction _cancel;
        private InputAction _toggleMap;

        private PlayerInventory _inventory;
        private PlayerLife _life;
        private PlayerCrafting _crafting;
        private PlayerStorage _storage;
        private PlayerGatherer _gatherer;
        private PlayerCombat _combat;
        private PlayerLightWeapon _lightWeapon;
        private PlayerHelmsman _helmsman;
        private GatheringConfig _gatheringConfig;
        // Botín de ecos recibido en este frame (un golpe que abate a varios llega junto): un solo aviso con el total.
        private ushort _lootItem;
        private int _lootGiven;
        private int _lootLost;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            Build();
            if (inputActions != null)
            {
                _toggleInventory = inputActions.FindAction("Player/Inventory");
                _cancel = inputActions.FindAction("UI/Cancel");
                _toggleMap = inputActions.FindAction("Player/Map");
                _toggleInventory?.Enable();
                _toggleMap?.Enable();
                _cancel?.Enable();
            }
        }

        private void OnDisable()
        {
            Unbind();
            SetCursorRequest(false);
            // Solo Cancel: el mapa Player lo gestiona PlayerInputProvider.
            _cancel?.Disable();
            _built = false;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Build()
        {
            if (_built || _document == null)
            {
                return;
            }
            if (texts == null || config == null)
            {
                if (!_reportedMissing)
                {
                    _reportedMissing = true;
                    Debug.LogError("[HUD] Faltan UiTexts o HudConfig en GameHud (ejecuta ArtSource/UI/HudBuilder.cs).", this);
                }
                return;
            }
            // El UIDocument puede crear su árbol después de este OnEnable: se reintenta en Update.
            _root = _document.rootVisualElement?.Q("hudRoot");
            if (_root == null)
            {
                return;
            }
            _windowLayer = _root.Q("windowLayer");
            _vitals = new HudVitals(_root, texts, config);
            _hotbar = new HudHotbar(_root, texts, config);
            _notices = new HudNotices(_root, config);
            _prompt = new HudPrompt(_root, texts);
            _tooltip = new ItemTooltip(_root, texts);
            _ghost = new DragGhost(_root);
            _inventoryWindow = new InventoryWindow(_root, texts, config, _ghost, _tooltip, CloseWindows);
            _chestWindow = new ChestWindow(_root, texts, config, _ghost, _tooltip, CloseWindows);
            _vela = config.velaTutorial != null ? new VelaTutorial(_root, texts, config.velaTutorial) : null;
            if (config.navigationMap != null)
            {
                _mapWindow = new NavigationMapWindow(_root, texts, config, config.navigationMap, CloseWindows);
                _voyage = new HudVoyageStrip(_root, texts, config.navigationMap);
            }
            else
            {
                _root.Q("voyageStrip")?.AddToClassList("hud-hidden");
            }
            _built = true;
            _root.EnableInClassList("hud-hidden", true);
        }

        // ---------- Enganche al jugador local ----------

        private void Update()
        {
            if (!_built)
            {
                Build();
                if (!_built)
                {
                    return;
                }
            }
#if UNITY_EDITOR
            HudDebug.PumpMppmCommands();
#endif
            var local = PlayerInventory.Local;
            if (local != _inventory)
            {
                if (_inventory != null)
                {
                    Unbind();
                }
                if (local != null && local.IsReady)
                {
                    Bind(local);
                }
            }
            if (_inventory == null)
            {
                return;
            }
            HandleKeys();
            FlushLoot();
            _vitals.Tick();
            _hotbar.Tick();
            _notices.Tick();
            _prompt.Tick();
            if (Mode == WindowMode.Inventory)
            {
                _inventoryWindow.Tick();
            }
            else if (Mode == WindowMode.Chest)
            {
                _chestWindow.Tick();
            }
            else if (Mode == WindowMode.Map)
            {
                _mapWindow?.Tick();
            }
            _voyage?.Tick(Mode == WindowMode.Map);
            _vela?.Tick();
        }

        private void Bind(PlayerInventory inventory)
        {
            _inventory = inventory;
            var player = inventory.gameObject;
            _life = player.GetComponent<PlayerLife>();
            _crafting = player.GetComponent<PlayerCrafting>();
            _storage = player.GetComponent<PlayerStorage>();
            _gatherer = player.GetComponent<PlayerGatherer>();
            _combat = player.GetComponent<PlayerCombat>();
            _lightWeapon = player.GetComponent<PlayerLightWeapon>();
            _helmsman = player.GetComponent<PlayerHelmsman>();
            _gatheringConfig = _gatherer != null ? _gatherer.Config : null;

            _vitals.Bind(player.GetComponent<PlayerHealth>(), player.GetComponent<PlayerStamina>(), _life);
            _hotbar.Bind(inventory);
            _prompt.Bind(player.GetComponent<PlayerInteractor>());
            _inventoryWindow.Bind(inventory, _crafting);
            _chestWindow.Bind(_storage, inventory);
            _mapWindow?.Bind(_helmsman);

            _inventory.OnInventoryChanged += HandleInventoryChanged;
            _inventory.OnSelectedSlotChanged += HandleSelectedChanged;
            if (_life != null)
            {
                _life.OnLifeStateChanged += HandleLifeState;
            }
            if (_crafting != null)
            {
                _crafting.OnStationChanged += HandleStationChanged;
                _crafting.OnCraftResult += HandleCraftResult;
            }
            if (_storage != null)
            {
                _storage.OnChestOpenChanged += HandleChestOpenChanged;
                _storage.OnStorageResult += HandleStorageResult;
            }
            if (_gatherer != null)
            {
                _gatherer.OnGatherResult += HandleGatherResult;
            }
            if (_combat != null)
            {
                _combat.OnAttackResult += HandleAttackResult;
            }
            if (_lightWeapon != null)
            {
                _lightWeapon.OnLightNotice += HandleLightNotice;
            }
            if (_helmsman != null)
            {
                _helmsman.OnHelmChanged += HandleHelmChanged;
            }
            LighthouseNavigation.OnLocalNotice += HandleNavigationNotice;
            LighthouseState.OnTioPactConfirmed += HandlePact;
            LighthouseNavigation.OnCourseChanged += HandleCourseChanged;
            EnemyLoot.OnLocalLootReceived += HandleLootReceived;
            TrepadorBehaviour.OnClimbStarted += HandleClimbStarted;
            NightWaveDirector.OnWaveNotice += HandleWaveNotice;
            DayNightCycle.OnPhaseChanged += HandleCyclePhaseChanged;
            DayNightCycle.OnNightApproaching += HandleNightApproaching;
            LighthouseState.OnFuelLow += HandleFuelLow;
            LighthouseState.OnLitChanged += HandleLitChanged;
            LighthouseState.OnIntegrityZero += HandleIntegrityZero;
            BrumaFlood.OnFloodChanged += HandleFloodChanged;
            ZoneDirector.OnZoneEntered += HandleZoneEntered;
            ZoneDirector.OnZoneUnlocked += HandleZoneUnlocked;
            NightRetry.OnCollapseStarted += HandleCollapseStarted;
            NightRetry.OnNightRetried += HandleNightRetried;
            OilLamp.OnLocalLoadResult += HandleLampResult;
            BoatDock.OnLocalBuildResult += HandleBoatBuildResult;
            LighthouseFloors.OnLocalBuildResult += HandleFloorBuildResult;
            LighthouseFloors.OnFloorsChanged += HandleFloorsChanged;
            IslandChestNetState.OnLocalChestResult += HandleIslandChestResult;
            _root.RemoveFromClassList("hud-hidden");
            SetMode(WindowMode.None);
            _vela?.Bind(inventory);
            // Si ya había algo abierto al engancharse (p. ej. tras recompilar), se refleja.
            if (_crafting != null && _crafting.OpenStation != null)
            {
                HandleStationChanged(_crafting.OpenStation);
            }
            else if (_storage != null && _storage.OpenChest != null)
            {
                HandleChestOpenChanged(_storage.OpenChest);
            }
            else if (_helmsman != null && _helmsman.IsReady && _helmsman.AtHelm)
            {
                HandleHelmChanged(true);
            }
        }

        private void Unbind()
        {
            if (!_built)
            {
                return;
            }
            if (_inventory != null)
            {
                _inventory.OnInventoryChanged -= HandleInventoryChanged;
                _inventory.OnSelectedSlotChanged -= HandleSelectedChanged;
            }
            if (_life != null)
            {
                _life.OnLifeStateChanged -= HandleLifeState;
            }
            if (_crafting != null)
            {
                _crafting.OnStationChanged -= HandleStationChanged;
                _crafting.OnCraftResult -= HandleCraftResult;
            }
            if (_storage != null)
            {
                _storage.OnChestOpenChanged -= HandleChestOpenChanged;
                _storage.OnStorageResult -= HandleStorageResult;
            }
            if (_gatherer != null)
            {
                _gatherer.OnGatherResult -= HandleGatherResult;
            }
            if (_combat != null)
            {
                _combat.OnAttackResult -= HandleAttackResult;
            }
            if (_lightWeapon != null)
            {
                _lightWeapon.OnLightNotice -= HandleLightNotice;
            }
            if (_helmsman != null)
            {
                _helmsman.OnHelmChanged -= HandleHelmChanged;
            }
            LighthouseNavigation.OnLocalNotice -= HandleNavigationNotice;
            LighthouseState.OnTioPactConfirmed -= HandlePact;
            LighthouseNavigation.OnCourseChanged -= HandleCourseChanged;
            EnemyLoot.OnLocalLootReceived -= HandleLootReceived;
            TrepadorBehaviour.OnClimbStarted -= HandleClimbStarted;
            NightWaveDirector.OnWaveNotice -= HandleWaveNotice;
            DayNightCycle.OnPhaseChanged -= HandleCyclePhaseChanged;
            DayNightCycle.OnNightApproaching -= HandleNightApproaching;
            LighthouseState.OnFuelLow -= HandleFuelLow;
            LighthouseState.OnLitChanged -= HandleLitChanged;
            LighthouseState.OnIntegrityZero -= HandleIntegrityZero;
            BrumaFlood.OnFloodChanged -= HandleFloodChanged;
            ZoneDirector.OnZoneEntered -= HandleZoneEntered;
            ZoneDirector.OnZoneUnlocked -= HandleZoneUnlocked;
            NightRetry.OnCollapseStarted -= HandleCollapseStarted;
            NightRetry.OnNightRetried -= HandleNightRetried;
            OilLamp.OnLocalLoadResult -= HandleLampResult;
            BoatDock.OnLocalBuildResult -= HandleBoatBuildResult;
            LighthouseFloors.OnLocalBuildResult -= HandleFloorBuildResult;
            LighthouseFloors.OnFloorsChanged -= HandleFloorsChanged;
            IslandChestNetState.OnLocalChestResult -= HandleIslandChestResult;
            _vela?.Unbind();
            _vitals.Unbind();
            _hotbar.Unbind();
            _prompt.Unbind();
            SetMode(WindowMode.None);
            _notices.Clear();
            _lootGiven = 0;
            _lootLost = 0;
            _inventory = null;
            _life = null;
            _crafting = null;
            _storage = null;
            _gatherer = null;
            _combat = null;
            _lightWeapon = null;
            _helmsman = null;
            _mapWindow?.Bind(null);
            _voyage?.Hide();
            _root.AddToClassList("hud-hidden");
        }

        // ---------- Ventanas ----------

        private void HandleKeys()
        {
            if (_toggleInventory != null && _toggleInventory.WasPressedThisFrame())
            {
                ToggleInventory();
            }
            if (_toggleMap != null && _toggleMap.WasPressedThisFrame())
            {
                ToggleMap();
            }
            if (Mode != WindowMode.None && _cancel != null && _cancel.WasPressedThisFrame())
            {
                CloseWindows();
            }
        }

        // Tab / I: abre el inventario; con cualquier ventana abierta, la cierra.
        public void ToggleInventory()
        {
            if (Mode != WindowMode.None)
            {
                CloseWindows();
                return;
            }
            if (_life != null && !_life.CanAct)
            {
                return; // el Alma no abre ventanas
            }
            _openedByStation = false;
            SetMode(WindowMode.Inventory);
        }

        // M: abre la carta de navegación (en solo lectura si no llevas el timón); con cualquier ventana abierta, la cierra.
        public void ToggleMap()
        {
            if (Mode != WindowMode.None)
            {
                CloseWindows();
                return;
            }
            OpenMap(false);
        }

        public bool OpenMap(bool byHelm)
        {
            if (_mapWindow == null || (_life != null && !_life.CanAct))
            {
                return false;
            }
            if (Mode != WindowMode.None && Mode != WindowMode.Map)
            {
                CloseWindows();
            }
            _mapOpenedByHelm = byHelm;
            SetMode(WindowMode.Map);
            return true;
        }

        // Cierra la ventana y lo que la abrió (mesa o cofre): la interacción local deja de estar "en uso".
        public void CloseWindows()
        {
            SetMode(WindowMode.None);
            if (_crafting != null && _crafting.OpenStation != null)
            {
                _crafting.CloseStationLocal();
            }
            if (_storage != null && _storage.OpenChest != null)
            {
                _storage.CloseChestLocal();
            }
        }

        private void SetMode(WindowMode mode)
        {
            Mode = mode;
            if (mode != WindowMode.Inventory)
            {
                _inventoryWindow.Hide();
            }
            if (mode != WindowMode.Chest)
            {
                _chestWindow.Hide();
            }
            if (mode != WindowMode.Map)
            {
                _mapWindow?.Hide();
                _mapOpenedByHelm = false;
            }
            if (mode == WindowMode.Inventory)
            {
                _inventoryWindow.Show();
            }
            else if (mode == WindowMode.Chest && _storage != null && _storage.OpenChest != null)
            {
                _chestWindow.Show(_storage.OpenChest);
            }
            else if (mode == WindowMode.Map)
            {
                _mapWindow?.Show();
            }
            _ghost.End();
            _windowLayer.EnableInClassList("hud-hidden", mode == WindowMode.None);
            _prompt.SetSuppressed(mode != WindowMode.None);
            SetCursorRequest(mode != WindowMode.None);
        }

        private void SetCursorRequest(bool free)
        {
            if (_cursorRequested == free)
            {
                return;
            }
            _cursorRequested = free;
            UiCursor.Request(this, free);
        }

        private void HandleStationChanged(CraftingStation station)
        {
            if (station != null)
            {
                _openedByStation = true;
                if (Mode != WindowMode.Inventory)
                {
                    SetMode(WindowMode.Inventory);
                }
                _inventoryWindow.Crafting.Refresh();
                return;
            }
            // Se cerró la mesa (E, alejarse, Alma): si la ventana la abrió la mesa, se cierra con ella.
            if (Mode == WindowMode.Inventory && _openedByStation)
            {
                SetMode(WindowMode.None);
            }
            else if (Mode == WindowMode.Inventory)
            {
                _inventoryWindow.Crafting.Refresh();
            }
            _openedByStation = false;
        }

        private void HandleChestOpenChanged(SharedChest chest)
        {
            if (chest != null)
            {
                SetMode(WindowMode.Chest);
            }
            else if (Mode == WindowMode.Chest)
            {
                SetMode(WindowMode.None);
            }
        }

        // Timón (F4-03): al tomarlo se abre la carta; al soltarlo se cierra (si la abrió el timón o closeOnReleaseHelm).
        private void HandleHelmChanged(bool atHelm)
        {
            var map = config.navigationMap;
            if (map == null || _helmsman == null || _helmsman != PlayerHelmsman.Local)
            {
                return;
            }
            if (atHelm && map.openOnTakeHelm && Mode == WindowMode.None)
            {
                OpenMap(true);
            }
            else if (!atHelm && Mode == WindowMode.Map && (_mapOpenedByHelm || map.closeOnReleaseHelm))
            {
                SetMode(WindowMode.None);
            }
        }

        // Respuesta del host a una orden del timonel (solo en su instancia).
        private void HandlePact(bool theft) => _notices.Push(theft
            ? "Robo en la mina · +25 % de consumo esta noche"
            : "Bendición del Tío · −25 % de consumo esta noche", theft ? NoticeKind.Bad : NoticeKind.Good);

        private void HandleNavigationNotice(NavNotice notice)
        {
            var text = NavigationMessages.Local(texts, notice, LighthouseNavigation.Instance, out var kind, out var push);
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            // Con la carta abierta el resultado va en la carta (los avisos quedan detrás de la ventana)
            if (Mode == WindowMode.Map && _mapWindow != null)
            {
                _mapWindow.ShowResult(text, kind);
            }
            else if (push)
            {
                _notices.Push(text, kind);
            }
        }

        // Rumbo nuevo, ancla o llegada (todas las instancias).
        private void HandleCourseChanged(NavCourseStatus status, int destination)
        {
            if (config.navigationMap == null || !config.navigationMap.announceCourseToAll)
            {
                return;
            }
            // Con la carta abierta ya se lee en su estado
            if (Mode == WindowMode.Map)
            {
                return;
            }
            var text = NavigationMessages.Course(texts, LighthouseNavigation.Instance, out var kind);
            _notices.Push(text, kind);
        }

        private void HandleLifeState(PlayerLifeState state)
        {
            if (state == PlayerLifeState.Soul && Mode != WindowMode.None)
            {
                CloseWindows();
            }
        }

        private void HandleInventoryChanged()
        {
            if (Mode == WindowMode.Inventory)
            {
                _inventoryWindow.OnInventoryChanged();
            }
            else if (Mode == WindowMode.Chest)
            {
                _chestWindow.OnInventoryChanged();
            }
        }

        private void HandleSelectedChanged(int _)
        {
            if (Mode == WindowMode.Inventory)
            {
                _inventoryWindow.OnSelectedChanged();
            }
            else if (Mode == WindowMode.Chest)
            {
                _chestWindow.OnSelectedChanged();
            }
        }

        // ---------- Avisos ----------

        private void HandleGatherResult(GatherNotice notice)
        {
            var text = HudMessages.Gather(texts, notice, _inventory, _gatheringConfig, out var kind);
            _notices.Push(text, kind);
        }

        private void HandleAttackResult(AttackNotice notice)
        {
            if (!config.showCombatNotices)
            {
                return;
            }
            var text = HudMessages.Attack(texts, notice, out var kind);
            _notices.Push(text, kind);
        }

        // Linterna (F3-08): sin Aceite de Luz (no enciende o se apagó). Solo en la instancia del jugador de la linterna.
        private void HandleLightNotice(LightWeaponNotice notice)
        {
            var text = HudMessages.LightWeapon(texts, notice, out var kind);
            _notices.Push(text, kind);
        }

        // Botín de un eco abatido por este jugador (solo llega a su instancia). Se suma hasta el Update.
        private void HandleLootReceived(EnemyLootNotice notice)
        {
            if ((_lootGiven > 0 || _lootLost > 0) && notice.ItemId != _lootItem)
            {
                FlushLoot();
            }
            _lootItem = notice.ItemId;
            _lootGiven += notice.Given;
            _lootLost += notice.Lost;
        }

        private void FlushLoot()
        {
            if (_lootGiven <= 0 && _lootLost <= 0)
            {
                return;
            }
            var notice = new EnemyLootNotice(_lootItem, _lootGiven, _lootLost);
            _lootGiven = 0;
            _lootLost = 0;
            var text = HudMessages.Loot(texts, notice, _inventory, out var kind);
            _notices.Push(text, kind);
        }

        private void HandleCraftResult(CraftNotice notice)
        {
            var text = HudMessages.Craft(texts, notice, _crafting != null ? _crafting.Database : null, out var kind);
            _notices.Push(text, kind);
            _inventoryWindow.Crafting.ShowResult(text, kind);
        }

        // Ciclo día/noche (F2-11): un aviso por cambio de fase y otro antes de la noche. El reloj real es F6-01.
        private void HandleCyclePhaseChanged(DayNightPhase oldPhase, DayNightPhase newPhase)
        {
            var cycle = DayNightCycle.Instance;
            var day = cycle != null ? cycle.DayNumber : 0;
            switch (newPhase)
            {
                case DayNightPhase.Dawn:
                    _notices.Push(UiTexts.Format(texts.cycleDawnFormat, day), NoticeKind.Good);
                    break;
                case DayNightPhase.Day:
                    _notices.Push(texts.cycleDay, NoticeKind.Neutral);
                    break;
                case DayNightPhase.Dusk:
                    _notices.Push(texts.cycleDusk, NoticeKind.Neutral);
                    break;
                default:
                    _notices.Push(UiTexts.Format(texts.cycleNightFormat, day), NoticeKind.Bad);
                    break;
            }
        }

        private void HandleNightApproaching(int night, float secondsLeft)
        {
            _notices.Push(UiTexts.Format(texts.cycleNightWarningFormat, Mathf.CeilToInt(secondsLeft)), NoticeKind.Bad);
        }

        // Faro (F2-13): avisos mínimos. El indicador real de combustible e integridad es F6-01.
        private void HandleFuelLow(float fuel)
        {
            _notices.Push(texts.lighthouseFuelLow, NoticeKind.Bad);
        }

        private void HandleLitChanged(bool lit)
        {
            _notices.Push(lit ? texts.lighthouseRelit : texts.lighthouseOut, lit ? NoticeKind.Good : NoticeKind.Bad);
        }

        private void HandleIntegrityZero()
        {
            _notices.Push(texts.lighthouseCollapse, NoticeKind.Bad);
        }

        // Derrota (F3-09): avisos mínimos. La pantalla de derrota completa es de @ui.
        // F4-04: paso de zona. Aviso para todos y, si hay Vela, su comentario (textos en el ZoneProfile).
        private void HandleZoneEntered(ZoneProfile zone)
        {
            if (zone == null) return;
            if (!string.IsNullOrEmpty(zone.enterNotice)) _notices.Push(zone.enterNotice, NoticeKind.Good);
            if (_vela != null && !string.IsNullOrEmpty(zone.velaEnterLine)) _vela.Say(zone.velaEnterLine, 7f);
        }

        private void HandleZoneUnlocked(ZoneProfile zone)
        {
            if (zone == null) return;
            if (!string.IsNullOrEmpty(zone.unlockNotice)) _notices.Push(zone.unlockNotice, NoticeKind.Good);
            if (_vela != null && !string.IsNullOrEmpty(zone.velaUnlockLine)) _vela.Say(zone.velaUnlockLine, 7f);
        }

        private void HandleFloodChanged(bool flooding)
        {
            _notices.Push(flooding ? texts.brumaFlood : texts.brumaRetreat, flooding ? NoticeKind.Bad : NoticeKind.Good);
        }

        private void HandleCollapseStarted(int night, float pauseSeconds)
        {
            _notices.Push(UiTexts.Format(texts.nightLostFormat, night), NoticeKind.Bad);
        }

        private void HandleNightRetried(int day)
        {
            _notices.Push(UiTexts.Format(texts.nightRetryFormat, day), NoticeKind.Neutral);
        }

        // Ecos (F3-05): un Trepador empieza a subir por el faro (en todas las instancias, por RPC del host).
        private void HandleClimbStarted(EnemyBrain climber, CompassSide side)
        {
            _notices.Push(UiTexts.Format(texts.climberFormat, SideName(side)), NoticeKind.Bad);
        }

        // Oleadas nocturnas (F3-06): inicio, tandas por un lado y fin al amanecer (RPC del host).
        private void HandleWaveNotice(WaveNotice notice)
        {
            switch (notice.Kind)
            {
                case WaveNoticeKind.Start:
                    var director = NightWaveDirector.Instance;
                    var intro = director != null ? director.IntroFor(notice.Night) : null;
                    _notices.Push(string.IsNullOrEmpty(intro) ? texts.waveStartDefault : intro, NoticeKind.Bad);
                    break;
                case WaveNoticeKind.Batch:
                    _notices.Push(UiTexts.Format(texts.waveBatchFormat, SideName(notice.Side)), NoticeKind.Bad);
                    break;
                case WaveNoticeKind.AllAround:
                    _notices.Push(texts.waveAllAround, NoticeKind.Bad);
                    break;
                case WaveNoticeKind.End:
                    _notices.Push(texts.waveEnd, NoticeKind.Good);
                    break;
            }
        }

        private string SideName(CompassSide side)
        {
            switch (side)
            {
                case CompassSide.East: return texts.sideEast;
                case CompassSide.South: return texts.sideSouth;
                case CompassSide.West: return texts.sideWest;
                default: return texts.sideNorth;
            }
        }

        // Lámpara de aceite (F2-14): resultado de la carga, solo en la instancia del jugador que cargó.
        private void HandleLampResult(LampLoadNotice notice)
        {
            var text = HudMessages.Lamp(texts, notice, out var kind);
            _notices.Push(text, kind);
        }

        // Bote de remos (F3-10): resultado de botar un bote nuevo, solo en la instancia del jugador que lo intentó.
        private void HandleBoatBuildResult(BoatBuildNotice notice)
        {
            var text = HudMessages.BoatBuild(texts, notice, out var kind);
            _notices.Push(text, kind);
        }

        // Pisos del faro (F3-12): resultado de construir, solo en la instancia del jugador que lo intentó.
        private void HandleFloorBuildResult(FloorBuildNotice notice)
        {
            // El éxito ya lo anuncia HandleFloorsChanged a todos
            if (notice.Success)
            {
                return;
            }
            var text = HudMessages.FloorBuild(texts, notice, out var kind);
            _notices.Push(text, kind);
        }

        // Pisos del faro (F3-12): el faro tiene un piso nuevo (todas las instancias).
        private void HandleFloorsChanged(int oldFloors, int newFloors)
        {
            if (newFloors <= oldFloors)
            {
                return;
            }
            var floors = LighthouseFloors.Instance;
            var definition = floors != null && floors.Config != null ? floors.Config.Get(newFloors) : null;
            _notices.Push(UiTexts.Format(texts.floorBuiltFormat, newFloors,
                definition != null ? definition.displayName : string.Empty), NoticeKind.Good);
        }

        // Cofre de isla (F3-11): botín recibido, solo en la instancia del jugador que lo abrió.
        private void HandleIslandChestResult(IslandChestNotice notice)
        {
            var text = HudMessages.IslandChest(texts, notice, _inventory, out var kind);
            _notices.Push(text, kind);
        }

        private void HandleStorageResult(StorageNotice notice)
        {
            var text = HudMessages.Storage(texts, notice, _inventory, out var kind);
            _notices.Push(text, kind);
            _chestWindow.ShowResult(text, kind);
        }
    }
}
